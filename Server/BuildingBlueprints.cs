using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal sealed class BuildingPiece
    {
        public readonly uint PrefabHash;
        public readonly string CollisionLayer;
        public readonly Vector3 Offset;
        public readonly float Scale;
        public readonly float Yaw;
        public readonly float Pitch;
        public readonly float Roll;
        public readonly bool Decoration;
        public readonly bool Disabled;

        public BuildingPiece(uint prefabHash, string collisionLayer, Vector3 offset, float scale,
            float yaw = 0f, float pitch = 0f, float roll = 0f, bool decoration = false, bool disabled = false)
        {
            PrefabHash = prefabHash;
            CollisionLayer = collisionLayer;
            Offset = offset;
            Scale = scale;
            Yaw = yaw;
            Pitch = pitch;
            Roll = roll;
            Decoration = decoration;
            Disabled = disabled;
        }

        public Quaternion Rotation => Quaternion.Euler(0f, Yaw, 0f) *
            Quaternion.Euler(0f, 0f, Roll) * Quaternion.Euler(Pitch, 0f, 0f);
    }

    internal sealed class SiteArea
    {
        public readonly Vector3 Center;
        public readonly Vector3 HalfExtents;

        public SiteArea(float halfWidth, float halfDepth, float height, float centerZ = 0f)
        {
            // Ignore the bottom 40cm when checking for obstructions so the foundation can meet the ground.
            Center = new Vector3(0f, (height + 0.4f) / 2f, centerZ);
            HalfExtents = new Vector3(halfWidth, (height - 0.4f) / 2f, halfDepth);
        }
    }

    internal sealed class BuildingDesign
    {
        public readonly string Id;
        public readonly string Category;
        public readonly string Description;
        public readonly BuildingPiece[] Pieces;
        public readonly int ActivePieceCount;
        public readonly SiteArea[] Site;
        public readonly float PasteDistance;
        public readonly int Revision;
        public string StorageId => Id + "@" + Revision;

        public BuildingDesign(string id, string category, string description, List<BuildingPiece> pieces,
            float halfWidth, float halfDepth, float height, float entranceLength = 0f, float entranceHalfWidth = 0f,
            int revision = 1, float entranceHeight = 0f)
        {
            Id = id;
            Category = category;
            Description = description;
            Revision = revision;
            Pieces = pieces.ToArray();
            ActivePieceCount = Pieces.Count(piece => !piece.Disabled);
            Site = entranceLength > 0f
                ? new[] { new SiteArea(halfWidth, halfDepth, height), new SiteArea(entranceHalfWidth,
                    entranceLength / 2f, entranceHeight > 0f ? entranceHeight : Math.Min(height, 4f), halfDepth + entranceLength / 2f) }
                : new[] { new SiteArea(halfWidth, halfDepth, height) };
            PasteDistance = halfDepth + entranceLength + 4.5f;
        }
    }

    internal static partial class BuildingBlueprints
    {
        // Stock, collidable network prefabs from the installed ATT resources and spawn catalog.
        public const uint BrickWall = 31628;       // Temp Dynamic Wall
        public const uint StonePlatform = 4192;    // Ruins Elevator Puzzle Square Large Variant
        public const uint WoodenStairs = 50940;    // woodenPlatform_Stairs_02
        public const uint WoodenPlatform = 50932;  // woodenPlatform_W2x2
        public const uint WoodenDeck = 50950;      // woodenPlatform_1x2
        public const uint TimberSupports = 5682;   // Tall Support Beams

        private const float Floor = 1.04f;
        private static readonly BuildingDesign[] ClassicDesigns = { Cottage(), Manor(), Castle(), Watchtower(), Tavern(), Market() };
        private static readonly BuildingDesign[] RoleplayDesigns = { RoleplayCottage(), RoleplayManor(), RoleplayCastle(), RoleplayWatchtower(), RoleplayTavern(), RoleplayMarket(), TownHall() };
        private static readonly BuildingDesign[] RefinedDesigns = RoleplayDesigns.Select(Refine).ToArray();
        private static readonly BuildingDesign[] PreviousDesigns = RefinedDesigns.Select(design => MountDecorations(design, 4, false))
            .Concat(new[] { Windmill(), Hillhouse(), RiversideInn(), Workshop(), Towerhouse() }
                .Select(design => MountDecorations(design, design.Revision, false))).ToArray();
        private static readonly BuildingDesign[] PreviousBoats = new[] { VikingBoat(), SamuraiBoat(), VillageBoat(), WarBoat() }
            .Select(design => MountDecorations(design, 1, false)).ToArray();
        private static readonly BuildingDesign[] SavedOldDesigns = ClassicDesigns.Concat(RoleplayDesigns).Concat(RefinedDesigns)
            .Select(design => MountDecorations(design, design.Revision, true)).Concat(PreviousDesigns).Concat(PreviousBoats)
            .Concat(new[] { MountDecorations(TallOutpost(), 1, false), MountDecorations(CrystalSpire(), 1, false) })
            .Select(ReduceDecorativeLights).ToArray();
        public static readonly BuildingDesign[] Designs = PreviousDesigns.Select(ImproveDesign)
            .Concat(new[] { BigHall(), VikingBoat(true), SamuraiBoat(true), VillageBoat(true), WarBoat(true), TallOutpost(true), RoleplayCrystalSpire() }
                .Select(design => MountDecorations(design, design.Revision, false))).Select(ReduceDecorativeLights).ToArray();

        public static BuildingDesign Find(string id) => Designs.FirstOrDefault(design =>
            string.Equals(design.Id, id, StringComparison.OrdinalIgnoreCase));

        public static BuildingDesign FindClassic(string id) => SavedOldDesigns.FirstOrDefault(design =>
            design.Revision == 1 && string.Equals(design.Id, id, StringComparison.OrdinalIgnoreCase));

        public static BuildingDesign FindSaved(string storageId) => SavedOldDesigns.Concat(Designs).FirstOrDefault(design =>
            string.Equals(design.StorageId, storageId, StringComparison.OrdinalIgnoreCase));

        private static BuildingDesign Cottage()
        {
            var p = new List<BuildingPiece> { StoneFloor(0f, Floor, 0f, 2f) };
            foreach (float x in new[] { -1.5f, 1.5f }) p.Add(Wall(x, Floor, -2.8f, 1f));
            FrontEntrance(p, Floor, 2.8f, 1.8f, 0.8f, 0.4f);
            foreach (int side in new[] { -1, 1 }) SideWindow(p, side * 2.8f, Floor, 1.8f, 0.8f, 0.4f, side * 90f);
            p.Add(Stairs(0f, 0f, 5.15f, 1f));
            PitchedRoof(p, 0.9f, 2, 3.74f);
            // Keep gable infill beneath the roof face, including the sloped outer corners.
            p.Add(Wall(0f, 4.05f, 2.8f, 0.23f));
            p.Add(Wall(0f, 3.68f, -2.8f, 0.36f));
            return new BuildingDesign("cottage", "Housing", "Raised 6m cottage with two windows and a fitted plank roof", p, 3.65f, 3.65f, 5.3f, 1.9f, 1.2f);
        }

        private static BuildingDesign Manor()
        {
            var p = new List<BuildingPiece>();
            foreach (float x in new[] { -2.25f, 2.25f })
            foreach (float z in new[] { -2.25f, 2.25f }) p.Add(StoneFloor(x, Floor, z, 1.5f));
            foreach (float x in new[] { -3f, 0f, 3f }) p.Add(Wall(x, Floor, -4.25f, 1f));
            FrontEntrance(p, Floor, 4.25f, 3f, 1f, 0.5f, 2);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 4.25f;
                foreach (float z in new[] { -3f, 3f }) p.Add(Wall(x, Floor, z, 1f, side * 90f));
                foreach (float z in new[] { -0.75f, 0.75f })
                    p.Add(Wall(x, Floor, z, 0.5f, side * 90f));
                foreach (float z in new[] { -1f, 0f, 1f })
                    p.Add(Wall(x, Floor + 2.05f, z, 1f / 3f, side * 90f));
            }
            foreach (float x in new[] { -0.78f, 0.78f }) p.Add(Stairs(x, 0f, 6.4f, 1f));
            PitchedRoof(p, 1.25f, 2, 4.05f);
            // Covered entrance portico and brick gable centers.
            p.Add(WoodDeck(0f, 3.65f, 4.95f, 1f, WoodenDeck));
            p.Add(Wall(0f, 4.35f, -4.25f, 0.32f));
            p.Add(Wall(0f, 4.35f, 4.25f, 0.32f));
            return new BuildingDesign("manor", "Housing", "Grand 9m manor with panoramic windows, double stairs and covered entrance", p, 5.0f, 5.05f, 6.1f, 1.75f, 2.2f);
        }

        private static BuildingDesign Castle()
        {
            var p = new List<BuildingPiece>();
            // An elevated stone court, laid as four large native slabs.
            foreach (float x in new[] { -3f, 3f })
            foreach (float z in new[] { -3f, 3f }) p.Add(StoneFloor(x, 0.06f, z, 2f));

            // Curtain walls, with the front centre left open as the gate.
            foreach (float position in new[] { -3f, 0f, 3f })
            {
                FortWall(p, position, -6.75f, 0f);
                FortWall(p, -6.75f, position, 90f);
                FortWall(p, 6.75f, position, -90f);
                if (position != 0f) FortWall(p, position, 6.75f, 180f);
            }
            foreach (float x in new[] { -0.76f, 0.76f }) p.Add(StoneWall(x, 3.5f, 6.75f, 0.52f, 180f));

            // Crenellations across all four curtain walls, including the gate's lintel.
            foreach (float position in new[] { -3.75f, -2.25f, -0.75f, 0.75f, 2.25f, 3.75f })
            {
                p.Add(StoneWall(position, 3.43f, -6.75f, 0.25f, 0f));
                p.Add(StoneWall(-6.75f, 3.43f, position, 0.25f, 90f));
                p.Add(StoneWall(6.75f, 3.43f, position, 0.25f, -90f));
                p.Add(StoneWall(position, Math.Abs(position) < 1.5f ? 4.61f : 3.43f, 6.75f, 0.25f, 180f));
            }

            foreach (float x in new[] { -6f, 6f })
            foreach (float z in new[] { -6f, 6f })
            {
                // Two stone courses per corner tower with a broad crenellated cap.
                FortWall(p, x, z - 1.5f, 0f);
                FortWall(p, x, z + 1.5f, 180f);
                FortWall(p, x - 1.5f, z, 90f);
                FortWall(p, x + 1.5f, z, -90f);
                p.Add(StoneWall(x, 4.55f, z - 1.5f, 1.001f, 0f));
                p.Add(StoneWall(x, 4.55f, z + 1.5f, 1.001f, 180f));
                p.Add(StoneWall(x - 1.5f, 4.55f, z, 1.001f, 90f));
                p.Add(StoneWall(x + 1.5f, 4.55f, z, 1.001f, -90f));
                p.Add(StoneFloor(x, 6.04f, z, 1.23f));
                Battlements(p, x, 6.04f, z, 1.64f, false);
            }
            return new BuildingDesign("castle", "Medieval", "Fortified stone castle with four towers, open gate and paved courtyard", p, 8.55f, 8.55f, 7f);
        }

        private static BuildingDesign Watchtower()
        {
            var p = new List<BuildingPiece>();
            p.Add(Wall(0f, 0f, -1.5f, 1f));
            p.Add(Wall(0f, 0f, 1.5f, 1f));
            p.Add(Wall(-1.5f, 0f, 0f, 1f, -90f));
            p.Add(Wall(1.5f, 0f, 0f, 1f, 90f));
            p.Add(StoneFloor(0f, 2.75f, 0f, 1.22f));
            Battlements(p, 0f, 2.75f, 0f, 1.65f, true);
            // Two continuous native stair flights reach the observation deck.
            const float stairScale = 1.28f;
            const float rise = 1.07f * stairScale;
            const float upperStart = 1.85f + 2.26f * stairScale;
            const float lowerStart = upperStart + (2.26f - 0.12f) * stairScale;
            p.Add(Stairs(0f, rise, upperStart, stairScale));
            p.Add(Stairs(0f, 0f, lowerStart, stairScale));
            return new BuildingDesign("watchtower", "Medieval", "Defensible watchtower with external stair flights and accessible lookout", p, 2.12f, 2.12f, 3.7f, 5.7f, 1.55f);
        }

        private static BuildingDesign Tavern()
        {
            var p = new List<BuildingPiece>();
            foreach (float x in new[] { -3f, 0f, 3f })
            foreach (float z in new[] { -1.5f, 1.5f }) p.Add(StoneFloor(x, Floor, z, 1.001f));
            foreach (float x in new[] { -3f, 0f, 3f }) p.Add(Wall(x, Floor, -2.8f, 1f));
            FrontEntrance(p, Floor, 2.8f, 3f, 1f, 0.25f, 4);
            foreach (int side in new[] { -1, 1 }) SideWindow(p, side * 4.25f, Floor, 1.8f, 0.8f, 0.4f, side * 90f);
            foreach (float x in new[] { -0.78f, 0.78f }) p.Add(Stairs(x, 0f, 5.15f, 1f));
            // Long ridge runs across the wide great room; porch projects over the stair entry.
            PitchedRoof(p, 0.85f, 3, 3.95f, 90f);
            p.Add(WoodDeck(0f, 3.65f, 3.7f, 1.1f, WoodenDeck));
            // A low timber-framed serving counter leaves an aisle behind it.
            foreach (float x in new[] { -2.7f, -1.5f, -0.3f }) p.Add(Wall(x, Floor, -1.25f, 0.4f));
            return new BuildingDesign("tavern", "Village", "Wide village hall with a covered entrance and serving counter", p, 5.25f, 3.7f, 5.25f, 1.85f, 2.4f);
        }

        private static BuildingDesign Market()
        {
            var p = new List<BuildingPiece>();
            foreach (float x in new[] { -1.98f, 1.98f })
            {
                p.Add(WoodDeck(x, Floor, 0f, 1f, WoodenPlatform));
                p.Add(WoodDeck(x, 4.05f, 0f, 1.04f, WoodenPlatform));
            }
            // Four genuine timber support frames hold the open-sided canopy.
            foreach (float x in new[] { -3.05f, 3.05f })
            foreach (float z in new[] { -1.15f, 1.15f })
                p.Add(new BuildingPiece(TimberSupports, "Wall", new Vector3(x - 0.945f, Floor, z - 0.9f), 0.9f));
            foreach (float x in new[] { -2.64f, 0f, 2.64f }) p.Add(Wall(x, Floor, -1.9f, 0.88f));
            // Three stalls with separate counters and clear aisles between them.
            foreach (float center in new[] { -2.6f, 0f, 2.6f })
            foreach (float x in new[] { -0.54f, 0.54f }) p.Add(Wall(center + x, Floor, 0.05f, 0.36f));
            p.Add(Stairs(0f, 0f, 4.15f, 1f));
            return new BuildingDesign("market", "Village", "Open timber market pavilion with three stall counters and a walkable platform", p, 4.35f, 2.25f, 4.6f, 2.25f, 1.2f);
        }

        private static BuildingPiece Wall(float x, float y, float z, float scale, float yaw = 0f) =>
            new BuildingPiece(BrickWall, "Wall", new Vector3(x, y, z), scale, yaw);

        private static BuildingPiece StoneFloor(float x, float y, float z, float scale) =>
            new BuildingPiece(StonePlatform, "Ground", new Vector3(x + 0.08337f * scale, y, z + 0.07857f * scale), scale, pitch: -90f);

        private static BuildingPiece StoneWall(float x, float y, float z, float scale, float yaw)
        {
            // Ruins slab's central collider is centered at local (-0.08337, 0.07857, 0).
            float angle = yaw * (float)Math.PI / 180f;
            return new BuildingPiece(StonePlatform, "Ground", new Vector3(
                x + 0.08337f * scale * (float)Math.Cos(angle), y - 0.07857f * scale,
                z - 0.08337f * scale * (float)Math.Sin(angle)), scale, yaw);
        }

        private static void FortWall(List<BuildingPiece> p, float x, float z, float yaw)
        {
            // Exterior stone and an interior timber-brick wall provide both native Ground and Wall collision layers.
            p.Add(StoneWall(x, 1.58f, z, 1.001f, yaw));
            float angle = yaw * (float)Math.PI / 180f;
            p.Add(Wall(x + 0.17f * (float)Math.Sin(angle), 0.06f,
                z + 0.17f * (float)Math.Cos(angle), 1f, yaw));
        }

        private static BuildingPiece WoodDeck(float x, float y, float z, float scale, uint hash)
        {
            // W2x2 and 1x2 have a corner pivot, a top face near 1m, and distinct depths.
            bool square = hash == WoodenPlatform;
            return new BuildingPiece(hash, "Ground", new Vector3(x - (square ? 2.04f : 1.95f) * scale,
                y - (square ? 0.98f : 1f) * scale, z - (square ? 1.985f : 1.015f) * scale), scale);
        }

        private static BuildingPiece Stairs(float x, float y, float z, float scale) =>
            new BuildingPiece(WoodenStairs, "Ground", new Vector3(x - 0.99f * scale, y, z), scale, yaw: 90f);

        private static void FrontEntrance(List<BuildingPiece> p, float floor, float z, float sideCenter, float wallScale, float lintelScale, int lintelCount = 1)
        {
            foreach (int side in new[] { -1, 1 }) p.Add(Wall(side * sideCenter, floor, z, wallScale));
            for (int i = 0; i < lintelCount; i++)
                p.Add(Wall((i - (lintelCount - 1) / 2f) * 3f * lintelScale, floor + 2.12f, z, lintelScale));
        }

        private static void SideWindow(List<BuildingPiece> p, float x, float floor, float sideCenter, float wallScale, float windowScale, float yaw)
        {
            foreach (int sign in new[] { -1, 1 }) p.Add(Wall(x, floor, sign * sideCenter, wallScale, yaw));
            p.Add(Wall(x, floor, 0f, windowScale, yaw));
            // Two half-size panels span the window without rising through the eaves.
            foreach (int sign in new[] { -1, 1 })
                p.Add(Wall(x, floor + 2.05f, sign * 3f * windowScale / 4f, windowScale / 2f, yaw));
        }

        private static void PitchedRoof(List<BuildingPiece> p, float scale, int rows, float eaveHeight, float yaw = 0f)
        {
            // Use the measured top-face dimensions. Adjacent panels have a tiny seam overlap
            // and the previous roof's 30cm coplanar overlap is removed.
            const float slope = 20f;
            float radians = slope * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            float sideCenter = (3.94f * scale * cosine - 0.025f) / 2f;
            float centerY = eaveHeight + sideCenter * sine / cosine;
            float spacing = 3.97f * scale - 0.025f;
            float yawRadians = yaw * (float)Math.PI / 180f;
            float cy = (float)Math.Cos(yawRadians);
            float sy = (float)Math.Sin(yawRadians);
            foreach (int side in new[] { -1, 1 })
            for (int row = 0; row < rows; row++)
            {
                float roll = -side * slope;
                float signedSine = -side * sine;
                float anchorX = scale * (2.04f * cosine - 0.98f * signedSine);
                float anchorY = scale * (2.04f * signedSine + 0.98f * cosine);
                float x = side * sideCenter - anchorX;
                float z = (row - (rows - 1) / 2f) * spacing - 1.985f * scale;
                p.Add(new BuildingPiece(WoodenPlatform, "Ground", new Vector3(x * cy + z * sy,
                    centerY - anchorY, -x * sy + z * cy), scale, yaw: yaw, roll: roll));
            }
        }

        private static void Battlements(List<BuildingPiece> p, float x, float y, float z, float edge, bool entrance)
        {
            foreach (float offset in new[] { -1.0f, 1.0f })
            {
                p.Add(StoneWall(x + offset, y + 0.42f, z - edge, 0.27f, 0f));
                if (!entrance) p.Add(StoneWall(x + offset, y + 0.42f, z + edge, 0.27f, 180f));
                p.Add(StoneWall(x - edge, y + 0.42f, z + offset, 0.27f, 90f));
                p.Add(StoneWall(x + edge, y + 0.42f, z + offset, 0.27f, -90f));
            }
        }
    }
}
