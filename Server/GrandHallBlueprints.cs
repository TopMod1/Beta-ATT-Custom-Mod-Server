using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private static BuildingDesign ImproveDesign(BuildingDesign original)
        {
            if (original.Id == "watchtower") return MountDecorations(InteriorWatchtower(), 5, false);

            var p = original.Pieces.ToList();
            float width = original.Site[0].HalfExtents.x;
            float depth = original.Site[0].HalfExtents.z;
            float height = original.Site[0].Center.y + original.Site[0].HalfExtents.y;
            SiteArea entrance = original.Site.Length > 1 ? original.Site[1] : null;
            float approach = entrance == null ? 0f : entrance.HalfExtents.z * 2f;
            float approachWidth = entrance == null ? 0f : entrance.HalfExtents.x;
            float approachHeight = entrance == null ? 0f : entrance.Center.y + entrance.HalfExtents.y;
            switch (original.Id)
            {
                case "cottage": EntranceMasonry(p, 4.45f, Floor, 2.05f); break;
                case "manor": EntranceMasonry(p, 5.95f, Floor, 2.25f); break;
                case "castle":
                    foreach (float side in new[] { -1f, 1f })
                        p.Add(Bench(side * 7.55f, 0.06f, 1.05f, 90f));
                    break;
                case "tavern":
                    EntranceMasonry(p, 4.45f, Floor, 2.30f);
                    // Move the counter forward to leave a service aisle between it and the barrel stands.
                    Move(p, piece => piece.PrefabHash == PlacedTable && piece.Yaw == 0f, 0f, 0f, 0.40f);
                    break;
                case "market":
                    foreach (float side in new[] { -1f, 1f })
                        p.Add(Bench(side * 4.5f, Floor, 2.25f));
                    break;
                case "townhall": EntranceMasonry(p, 5.95f, Floor, 2.30f); break;
                case "windmill":
                    // Shift the full sail assembly and outer hub clear of the wall, and extend the solid axle.
                    Move(p, piece => piece.PrefabHash == WoodenDeck && piece.Pitch == 90f ||
                        piece.PrefabHash == StonePlatform && piece.Pitch == 0f && piece.Offset.y > 8f, 0f, 0f, 1.20f);
                    foreach (float z in new[] { 3.65f, 4.00f, 4.35f, 4.70f })
                        p.Add(StoneWall(0f, 8.65f, z, 0.50f, 0f));
                    depth = 5.85f;
                    EntranceMasonry(p, 2.95f, Floor, 2.10f);
                    break;
                case "hillhouse": EntranceMasonry(p, 2.95f, Floor, 2.05f); break;
                case "riversideinn": EntranceMasonry(p, 4.45f, Floor, 2.25f); break;
                case "workshop":
                    EntranceMasonry(p, 2.95f, 0.08f, 3.75f);
                    break;
                case "towerhouse": EntranceMasonry(p, 5.95f, Floor, 2.05f); break;
            }

            StandBarrels(p, original.Id);
            var result = new BuildingDesign(original.Id, original.Category, original.Description, p,
                width, depth, height, approach, approachWidth, original.Revision + 1, approachHeight);
            return MountDecorations(result, result.Revision, false);
        }

        private static void EntranceMasonry(List<BuildingPiece> p, float front, float floor, float spacing)
        {
            // Narrow stone door surrounds stand proud of the native facade, outside the walking opening.
            const float scale = 0.26f;
            const float course = 3.02f * scale;
            foreach (float x in new[] { -spacing, spacing })
            {
                for (int level = 0; level < 3; level++)
                    p.Add(StoneWall(x, floor + (level + 0.5f) * course, front + 0.51f, scale, 0f));
            }
        }

        private static void StandBarrels(List<BuildingPiece> p, string design)
        {
            // The barrel's native longitudinal axis is +Z (the liquid's local up vector).
            // Rotate it upright and put its closed lower end directly onto a native wooden stand.
            const float scale = 0.82f;
            const float standScale = 0.32f;
            float standTop = Floor + 0.27f;
            int count = p.Count;
            for (int i = 0; i < count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash != WoodenBarrel) continue;
                float x = piece.Offset.x;
                float z = piece.Offset.z;
                if (design == "tavern") z = -3.45f;
                if (design == "windmill") { x = 1.60f; z = 1.55f; }
                if (design == "riversideinn") { x = Math.Sign(x) * 5.0f; z = -1.7f; }
                float yaw = design == "tavern" ? 180f : x > 0f ? 90f : -90f;
                p[i] = new BuildingPiece(WoodenBarrel, piece.CollisionLayer,
                    new Vector3(x, standTop + 0.35f * scale, z), scale, yaw, pitch: -90f, decoration: true);
                p.Add(WoodDeck(x, standTop, z, standScale, WoodenPlatform));
            }
            // Spawn the solid stands before their contents.
            BuildingPiece[] ordered = p.OrderBy(piece => piece.Decoration).ToArray();
            p.Clear();
            p.AddRange(ordered);
        }

        private static BuildingDesign InteriorWatchtower()
        {
            const float floor = 0.08f;
            const float half = 4.45f;
            const float corner = 2.55f;
            const float scale = 1.20f;
            const float rise = 1.07f * scale;
            const float start = 1.35f;
            float top = floor + 4f * rise;
            var p = new List<BuildingPiece>();
            FloorGrid(p, 3, 3, 3f, 1.001f, floor);
            for (int story = 0; story < 2; story++)
            {
                float y = floor + story * WallHeight;
                SolidRow(p, 3, y, -half);
                if (story == 0) ClearPortal(p, 3, y, half);
                else SolidRow(p, 3, y, half);
                foreach (float x in new[] { -half, half })
                foreach (float z in new[] { -3.025f, 0f, 3.025f })
                    p.Add(Wall(x, y, z, 1f, x < 0f ? -90f : 90f));
            }

            // Four quarter-turn flights around the interior, with three full-footprint turning landings.
            AddFlight(p, -corner, floor, start, scale, 90f);
            AddFlight(p, -start, floor + rise, -corner, scale, 0f);
            AddFlight(p, corner, floor + rise * 2f, -start, scale, -90f);
            AddFlight(p, start, floor + rise * 3f, corner, scale, 180f);
            p.Add(WoodDeck(-corner, floor + rise, -corner, 0.61f, WoodenPlatform));
            p.Add(WoodDeck(corner, floor + rise * 2f, -corner, 0.61f, WoodenPlatform));
            p.Add(WoodDeck(corner, floor + rise * 3f, corner, 0.61f, WoodenPlatform));

            // The watch platform stays over the first flight. The higher flights remain open overhead.
            foreach (float z in new[] { -2.75f, 0f, 2.75f })
                p.Add(WoodDeck(-2.65f, top, z, 0.69f, WoodenPlatform));
            foreach (float z in new[] { -3.4f, -2.35f, -1.30f, -0.25f, 0.80f })
                p.Add(StoneWall(-1.19f, top + 0.48f, z, 0.34f, 90f));
            foreach (float z in new[] { -3.7f, -2.45f, -1.2f, 0.05f, 1.3f, 2.55f, 3.8f })
                p.Add(StoneWall(-4.07f, top + 0.48f, z, 0.40f, 90f));
            foreach (float z in new[] { -4.06f, 4.06f })
            foreach (float x in new[] { -3.55f, -2.45f, -1.35f })
                p.Add(StoneWall(x, top + 0.48f, z, 0.35f, 0f));

            p.Add(Decor(Campfire, -2.65f, top + 0.07f, -2.65f));
            p.Add(Bench(-2.7f, top, 0f, 90f));
            p.Add(Decor(Bookshelf, 0f, floor, -3.60f));
            p.Add(Decor(CeilingLantern, -2.60f, top - 0.25f, 0f));
            p.Add(Decor(Lectern, 0f, floor, -0.65f));
            EntranceMasonry(p, half, floor, 2.05f);
            StaggerFloorSeams(p);
            return new BuildingDesign("watchtower", "Medieval",
                "Enclosed square watchtower with four interior wraparound flights, landings and signal-fire lookout",
                p, 5.15f, 5.15f, 6.6f, revision: 5);
        }

        private static void AddFlight(List<BuildingPiece> p, float x, float y, float z, float scale, float yaw)
        {
            Vector3 pivot = Turn(0f, 0f, -0.99f * scale, yaw);
            p.Add(new BuildingPiece(WoodenStairs, "Ground", new Vector3(x + pivot.x, y, z + pivot.z), scale, yaw));
        }

        private static BuildingDesign BigHall()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 4, 6, 3f, 1.001f, Floor);
            ReplaceShell(p, 0f, 0f, Floor, 4, 6, 5.95f, 8.95f, 5.95f, 8.95f,
                2.35f, 2, 0f, 2, true, 40f);
            Porch(p, 8.95f, Floor);
            EntranceMasonry(p, 8.95f, Floor, 2.30f);

            // Three monumental timber bays frame the uninterrupted ceremonial aisle.
            foreach (float z in new[] { -3.6f, 1.35f, 6.3f })
            {
                foreach (float x in new[] { -3.9f, 3.9f })
                    p.Add(new BuildingPiece(TimberSupports, "Wall",
                        new Vector3(x - 1.73f, Floor, z - 1.65f), 1.65f));
                p.Add(WoodDeck(0f, Floor + 5.6f, z, 1.25f, WoodenDeck));
                p.Add(Decor(CeilingLantern, 0f, Floor + 5.3f, z, scale: 1.35f));
            }

            // A raised stone dais, short access steps and a central lectern form the ceremonial focal point.
            const float dais = Floor + 0.54f;
            foreach (float x in new[] { -2.25f, 2.25f })
                p.Add(StoneFloor(x, dais, -6.65f, 1.50f));
            foreach (float x in new[] { -0.55f, 0.55f })
                p.Add(Stairs(x, Floor, -3.25f, 0.50f));
            p.Add(Decor(Lectern, 0f, dais, -6.6f, 180f));
            foreach (float x in new[] { -2.9f, 2.9f })
            {
                p.Add(Bench(x, dais, -5.45f));
                p.Add(Decor(Bookshelf, x, dais, -8.12f));
            }

            // Furnish the side bays, preserving the wide central path to the raised end.
            foreach (float x in new[] { -3.9f, 3.9f })
            foreach (float z in new[] { -1.1f, 3.85f })
            {
                p.Add(Table(x, Floor, z, 90f));
                p.Add(Bench(x - 1.12f, Floor, z, 90f));
                p.Add(Bench(x + 1.12f, Floor, z, 90f));
            }
            StaggerFloorSeams(p);
            return new BuildingDesign("bighall", "Landmark",
                "Grand steep-roofed ceremonial hall with timber bays, central aisle, raised dais and covered entry",
                p, 8.2f, 9.75f, 13.2f, 5.7f, 4.6f, revision: 1, entranceHeight: 5f);
        }
    }
}
