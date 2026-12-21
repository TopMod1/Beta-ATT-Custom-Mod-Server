using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private static BuildingDesign MountDecorations(BuildingDesign original, int revision, bool preserveIndexes)
        {
            var pieces = new List<BuildingPiece>();
            foreach (BuildingPiece piece in original.Pieces)
            {
                if (piece.PrefabHash == WallSign || piece.PrefabHash == 57248) // Street Post
                {
                    // Never recreate unreliable signs, including when a previous placement reloads.
                    if (preserveIndexes) pieces.Add(DisabledDecoration(piece));
                    continue;
                }

                if (piece.PrefabHash == CeilingLantern)
                {
                    if (TryLanternMount(original.Pieces, piece, out Vector3 mount))
                        pieces.Add(Copy(piece, mount));
                    else if (preserveIndexes) pieces.Add(DisabledDecoration(piece));
                    continue;
                }
                pieces.Add(piece);
            }

            return WithDecorations(original, pieces, revision);
        }

        private static BuildingDesign ReduceDecorativeLights(BuildingDesign original)
        {
            var pieces = original.Pieces.ToList();
            var lanterns = Enumerable.Range(0, pieces.Count)
                .Where(index => !pieces[index].Disabled && pieces[index].PrefabHash == CeilingLantern).ToList();
            int limit = LanternBudget(original.Id);
            if (lanterns.Count > limit)
            {
                // Start near the main entrance and spread the remaining lights across distant
                // rooms/floors. Disabled slots preserve every saved decoration index.
                float front = Math.Min(2f, original.Site[0].HalfExtents.z * 0.35f);
                var selected = new List<int>();
                selected.Add(lanterns.OrderBy(index =>
                {
                    Vector3 point = pieces[index].Offset;
                    return point.x * point.x + (point.z - front) * (point.z - front) + 0.1f * point.y * point.y;
                }).First());
                while (selected.Count < limit)
                {
                    int next = lanterns.Where(index => !selected.Contains(index))
                        .OrderByDescending(index => selected.Min(kept =>
                            (pieces[index].Offset - pieces[kept].Offset).sqrMagnitude)).First();
                    selected.Add(next);
                }
                foreach (int index in lanterns)
                    if (!selected.Contains(index)) pieces[index] = DisabledDecoration(pieces[index]);
            }

            // Keep a single functioning fire in each design, prioritizing a lookout signal fire.
            var fires = Enumerable.Range(0, pieces.Count)
                .Where(index => !pieces[index].Disabled && pieces[index].PrefabHash == Campfire)
                .OrderByDescending(index => pieces[index].Offset.y);
            foreach (int index in fires.Skip(1).ToArray())
                pieces[index] = DisabledDecoration(pieces[index]);

            return WithDecorations(original, pieces, original.Revision);
        }

        private static int LanternBudget(string id)
        {
            switch (id)
            {
                case "townhall":
                case "outpost":
                    return 3;
                case "manor":
                case "tavern":
                case "market":
                case "windmill":
                case "hillhouse":
                case "riversideinn":
                case "workshop":
                case "towerhouse":
                case "bighall":
                case "crystalspire":
                    return 2;
                default:
                    return 1;
            }
        }

        private static BuildingDesign WithDecorations(BuildingDesign original, List<BuildingPiece> pieces, int revision)
        {
            SiteArea main = original.Site[0];
            SiteArea entrance = original.Site.Length > 1 ? original.Site[1] : null;
            return new BuildingDesign(original.Id, original.Category, original.Description, pieces,
                main.HalfExtents.x, main.HalfExtents.z, main.Center.y + main.HalfExtents.y,
                entrance == null ? 0f : entrance.HalfExtents.z * 2f,
                entrance == null ? 0f : entrance.HalfExtents.x,
                revision, entrance == null ? 0f : entrance.Center.y + entrance.HalfExtents.y);
        }

        private static BuildingPiece DisabledDecoration(BuildingPiece piece) =>
            new BuildingPiece(piece.PrefabHash, piece.CollisionLayer, piece.Offset, piece.Scale,
                piece.Yaw, piece.Pitch, piece.Roll, decoration: true, disabled: true);

        private static bool TryLanternMount(BuildingPiece[] pieces, BuildingPiece lamp, out Vector3 bestMount)
        {
            bestMount = lamp.Offset;
            float bestScore = float.MaxValue;
            foreach (BuildingPiece support in pieces)
            {
                if (support.Decoration || support.Disabled || !TryUnderside(support, lamp.Offset, out Vector3 point)) continue;
                float dx = point.x - lamp.Offset.x;
                float dz = point.z - lamp.Offset.z;
                float horizontalDistance = (float)Math.Sqrt(dx * dx + dz * dz);
                // Only adjust a hanging lamp within its own room and preserve a walkable head clearance.
                if (horizontalDistance > 0.35f || point.y < lamp.Offset.y - 1.4f) continue;
                float floor = FloorBelow(pieces, point);
                if (point.y - 0.73f * lamp.Scale - floor < 1.95f) continue;

                float score = Math.Abs(point.y - lamp.Offset.y) + horizontalDistance * 3f;
                if (score >= bestScore) continue;
                bestScore = score;
                bestMount = new Vector3(point.x, point.y + 0.018f, point.z);
            }
            return bestScore < float.MaxValue;
        }

        private static bool TryUnderside(BuildingPiece support, Vector3 point, out Vector3 mount)
        {
            mount = point;
            Vector3 local = Turn(point.x - support.Offset.x, 0f, point.z - support.Offset.z, -support.Yaw);
            float scale = support.Scale;

            if (support.PrefabHash == StonePlatform && support.Pitch == -90f)
            {
                // Native stone slab projects below its walking face by about 0.81m at scale one.
                float x = Clamp(local.x / scale, -1.45f, 1.30f);
                float z = Clamp(local.z / scale, -1.45f, 1.30f);
                mount = Turn(x * scale, support.Offset.y - 0.805f * scale, z * scale, support.Yaw);
                mount = new Vector3(mount.x + support.Offset.x, mount.y, mount.z + support.Offset.z);
                return true;
            }

            if ((support.PrefabHash != WoodenPlatform && support.PrefabHash != WoodenDeck) || support.Pitch != 0f) return false;
            // The native wooden deck underside is a measured plane in its own local coordinates.
            // Account for the roof's roll rather than using a fixed guessed world height.
            bool square = support.PrefabHash == WoodenPlatform;
            float underside = square ? 0.73f : 0.75f;
            float radians = support.Roll * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            float localX = Clamp((local.x / scale + underside * sine) / cosine, 0.2f, square ? 3.84f : 3.75f);
            float localZ = Clamp(local.z / scale, 0.2f, square ? 3.8f : 1.82f);
            float slopeX = scale * (localX * cosine - underside * sine);
            float y = support.Offset.y + scale * (localX * sine + underside * cosine);
            Vector3 rotated = Turn(slopeX, y, localZ * scale, support.Yaw);
            mount = new Vector3(rotated.x + support.Offset.x, rotated.y, rotated.z + support.Offset.z);
            return true;
        }

        private static float FloorBelow(BuildingPiece[] pieces, Vector3 point)
        {
            float highest = 0f;
            foreach (BuildingPiece piece in pieces)
            {
                if (piece.Decoration || piece.Disabled || piece.Roll != 0f) continue;
                Vector3 local = Turn(point.x - piece.Offset.x, 0f, point.z - piece.Offset.z, -piece.Yaw);
                float top;
                if (piece.PrefabHash == StonePlatform && piece.Pitch == -90f)
                {
                    if (local.x < -1.60f * piece.Scale || local.x > 1.43f * piece.Scale ||
                        local.z < -1.59f * piece.Scale || local.z > 1.43f * piece.Scale) continue;
                    top = piece.Offset.y + 0.01f * piece.Scale;
                }
                else if ((piece.PrefabHash == WoodenPlatform || piece.PrefabHash == WoodenDeck) && piece.Pitch == 0f)
                {
                    bool square = piece.PrefabHash == WoodenPlatform;
                    if (local.x < 0f || local.x > (square ? 4.01f : 3.9f) * piece.Scale ||
                        local.z < 0f || local.z > (square ? 3.97f : 1.99f) * piece.Scale) continue;
                    top = piece.Offset.y + (square ? 0.98f : 1f) * piece.Scale;
                }
                else continue;
                if (top < point.y - 0.5f) highest = Math.Max(highest, top);
            }
            return highest;
        }

        private static float Clamp(float value, float minimum, float maximum) => Math.Max(minimum, Math.Min(maximum, value));
    }
}
