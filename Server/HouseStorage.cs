using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MelonLoader.Utils;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static class HouseStorage
    {
        private const string Header = "ATTCustomMod.buildings.v4";
        private const string PreviousHeader = "ATTCustomMod.buildings.v3";
        private const string CottageHeader = "ATTCustomMod.cottage.v2";
        private const string LegacyHeader = "ATTCustomMod.cottage.v1";
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        public static string ForServer(int serverId) => Path.Combine(
            MelonEnvironment.UserDataDirectory, "ATTCustomMod", "houses-" + serverId + ".txt");

        public static string ForLocalSave(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory) || !Path.IsPathRooted(saveDirectory) || !Directory.Exists(saveDirectory))
                return null;
            return Path.Combine(Path.GetFullPath(saveDirectory), "ATTCustomMod", "houses.txt");
        }

        public static string ForWorld(int serverId, string saveDirectory)
        {
            string localPath = ForLocalSave(saveDirectory);
            if (serverId <= 0) return localPath;
            string identifiedPath = ForServer(serverId);
            // Retain records saved locally before a stable server ID became available.
            return !File.Exists(identifiedPath) && localPath != null && File.Exists(localPath) ? localPath : identifiedPath;
        }

        public static IEnumerable<HouseBuilder.PlacedHouse> Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) yield break;
            string[] lines = File.ReadAllLines(path);
            if (lines.Length == 0 || (lines[0] != Header && lines[0] != PreviousHeader && lines[0] != CottageHeader && lines[0] != LegacyHeader) ||
                lines.Length > HouseBuilder.MaximumHouses + 1)
                throw new InvalidDataException("Unrecognized house storage format or too many houses.");
            bool oldFormat = lines[0] == LegacyHeader;
            bool versioned = lines[0] == Header;

            foreach (string line in lines.Skip(1))
            {
                string[] fields = line.Split('|');
                if (fields.Length != (oldFormat ? 5 : versioned ? 7 : 6) || !HouseBuilder.IsValidName(fields[0]))
                    throw new InvalidDataException("Invalid house placement.");
                string designId = oldFormat ? "legacy" : fields[5];
                if (lines[0] == CottageHeader && designId == "native") designId = "cottage";
                BuildingDesign design = designId == "legacy" ? null : versioned ?
                    BuildingBlueprints.FindSaved(designId) : BuildingBlueprints.FindClassic(designId);
                if (design == null && designId != "legacy") throw new InvalidDataException("Unknown building design: " + designId);
                float x = Parse(fields[1]);
                float y = Parse(fields[2]);
                float z = Parse(fields[3]);
                float yaw = Parse(fields[4]);
                var house = new HouseBuilder.PlacedHouse(fields[0], new Vector3(x, y, z), yaw, design);
                if (versioned && fields[6].Length > 0)
                {
                    foreach (string text in fields[6].Split(','))
                    {
                        if (!int.TryParse(text, NumberStyles.None, Culture, out int index) || index < 0 ||
                            index >= house.Pieces.Length || !design.Pieces[index].Decoration)
                            throw new InvalidDataException("Invalid destroyed decoration index.");
                        house.RemovedDecorations.Add(index);
                    }
                }
                yield return house;
            }
        }

        public static void Save(string path, IEnumerable<HouseBuilder.PlacedHouse> houses)
        {
            // Avoid sharing records if neither a stable ID nor the current server's real save path is available.
            if (string.IsNullOrEmpty(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllLines(temporary, new[] { Header }.Concat(houses.Select(house => string.Join("|",
                    house.Name, Format(house.Origin.x), Format(house.Origin.y), Format(house.Origin.z), Format(house.Yaw),
                    house.Design?.StorageId ?? "legacy", string.Join(",", house.RemovedDecorations.OrderBy(index => index).Select(index => index.ToString(Culture)))))));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static float Parse(string text)
        {
            float value = float.Parse(text, NumberStyles.Float, Culture);
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("Invalid placement coordinate.");
            return value;
        }

        private static string Format(float value) => value.ToString("R", Culture);
    }
}
