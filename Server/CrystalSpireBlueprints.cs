using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        internal const uint GreenCrystal = 23836; // Green_Crystal_cluster_03

        private static void AddOutpostGallery(List<BuildingPiece> p, float floor, float outer, float tower, float gallery)
        {
            // A complete stone ring, supported by the original fortress walls and crossed by the keep's passage.
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            {
                if (Math.Abs(x) == 2 || Math.Abs(z) == 2)
                    p.Add(StoneFloor(x * 3f, gallery, z * 3f, 1.001f));
            }
            OpenGalleryDoor(p, floor, gallery, -tower, 3.025f);
            p.Add(WoodDeck(-3.65f, gallery, 2.85f, 0.68f, WoodenDeck));

            // Complete the battlement's low barrier between the original separated merlons.
            foreach (float side in new[] { -1f, 1f })
            foreach (float at in new[] { -4.8f, -2.4f, 0f, 2.4f, 4.8f })
            {
                p.Add(StoneWall(side * outer, gallery + 0.46f, at, 0.39f, 90f));
                p.Add(StoneWall(at, gallery + 0.46f, side * outer, 0.39f, 0f));
            }

            // Tapered masonry ribs break up the keep's broad facade.
            foreach (float x in new[] { -2.65f, 2.65f })
            foreach (float z in new[] { -tower - 0.28f, tower + 0.28f })
            {
                OutpostPier(p, x, z, floor, 6, 0.40f, 0f);
                OutpostPier(p, x, z, floor + 6f * 3.02f * 0.40f, 5, 0.28f, 0f);
            }
            foreach (float x in new[] { -6f, 6f })
            {
                p.Add(Bench(x, gallery, -2.75f, 90f));
                p.Add(Decor(RedwoodCrate, x, gallery + 0.04f, 3.25f, scale: 0.65f));
                p.Add(Decor(CeilingLantern, x, gallery - 0.8f, 0f));
            }
        }

        private static void OpenGalleryDoor(List<BuildingPiece> p, float floor, float gallery, float x, float z)
        {
            float oldBottom = floor + WallHeight;
            float oldTop = floor + 3f * WallHeight;
            p.RemoveAll(piece => piece.PrefabHash == BrickWall &&
                Math.Abs(piece.Offset.x - x) < 0.02f && Math.Abs(piece.Offset.z - z) < 0.02f &&
                (Math.Abs(piece.Offset.y - oldBottom) < 0.02f || Math.Abs(piece.Offset.y - (floor + 2f * WallHeight)) < 0.02f));

            // Replace the wall beneath the opening at the exact gallery-floor elevation.
            for (int row = 0; row < 2; row++)
            foreach (float offset in new[] { -1f, 0f, 1f })
                p.Add(Wall(x, oldBottom + row * WallHeight / 3f, z + offset, 1f / 3f, -90f));
            float lowerCap = oldBottom + 2f * WallHeight / 3f;
            foreach (float offset in new[] { -1.125f, -0.375f, 0.375f, 1.125f })
                p.Add(Wall(x, lowerCap, z + offset, 0.24f, -90f));

            var doorway = new List<BuildingPiece>();
            ClearPortal(doorway, 1, gallery, 0f);
            RotateAppend(p, doorway, x, 0f, z, -90f);
            // Fill the narrow band between the portal lintel and the original story above it.
            float cap = gallery + WallHeight;
            if (oldTop > cap + 0.05f)
                for (int i = 0; i < 10; i++)
                    p.Add(Wall(x, cap, z + (i - 4.5f) * 0.30f, 0.10f, -90f));
        }

        private static BuildingDesign CrystalSpire()
        {
            const float floor = 0.08f;
            const float baseHalf = 6.0f;
            const float keepHalf = 4.45f;
            const float upperHalf = 2.95f;
            const float lowerScale = 1.20f;
            const float upperScale = 0.80f;
            float transition = floor + 8f * 1.07f * lowerScale;
            float summit = transition + 16f * 1.07f * upperScale;
            var p = new List<BuildingPiece>();
            FloorGrid(p, 4, 4, 3f, 1.001f, floor);

            // Broad angular foundation and two flanking entrances.
            foreach (float x in new[] { -baseHalf, baseHalf })
            foreach (float z in new[] { -4.5f, -1.5f, 1.5f, 4.5f })
                p.Add(StoneWall(x, floor + 1.48f, z, 0.96f, 90f));
            foreach (float z in new[] { -baseHalf, baseHalf })
            foreach (float x in new[] { -4.5f, 4.5f })
                p.Add(StoneWall(x, floor + 1.48f, z, 0.96f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                p.Add(StoneWall(side * 2.85f, floor + 1.65f, baseHalf, 0.6f, 0f));
                p.Add(StoneWall(side * 2.85f, floor + 1.65f, -baseHalf, 0.6f, 0f));
            }

            // Main keep: four stories, then a narrower five-story shaft.
            for (int story = 0; story < 4; story++)
                SpireStory(p, keepHalf, 3, floor + story * WallHeight, story == 0, story % 2 == 1);
            for (int story = 0; story < 5; story++)
                SpireStory(p, upperHalf, 2, transition + story * WallHeight, false, story % 2 == 1);

            // Six connected stair circuits use full native stairways and turning landings.
            for (int cycle = 0; cycle < 2; cycle++)
                SpireCircuit(p, floor + cycle * 4f * 1.07f * lowerScale, 2.55f, 1.35f, lowerScale);
            p.Add(WoodDeck(-1.9f, transition, 1.95f, 0.74f, WoodenPlatform));
            for (int cycle = 0; cycle < 4; cycle++)
                SpireCircuit(p, transition + cycle * 4f * 1.07f * upperScale, 1.68f, 0.84f, upperScale);

            // Lower buttresses form an angular stone skirt that grows slimmer up the shaft.
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                OutpostPier(p, sx * 5.65f, sz * 5.65f, floor, 3, 0.82f, 0f);
                OutpostPier(p, sx * 5.65f, sz * 5.65f, floor, 3, 0.82f, 90f);
                OutpostPier(p, sx * 4.53f, sz * 4.53f, floor, 8, 0.45f, 0f);
                OutpostPier(p, sx * 4.53f, sz * 4.53f, floor, 8, 0.45f, 90f);
                // Leaning stone facets give the broad plinth a rocky, buttressed silhouette.
                p.Add(new BuildingPiece(StonePlatform, "Ground",
                    new Vector3(sx * 5.65f, floor + 3.45f, sz * 5.75f), 0.85f, roll: sx * 23f));
                p.Add(new BuildingPiece(StonePlatform, "Ground",
                    new Vector3(sx * 4.95f, floor + 6.0f, sz * 5.25f), 0.68f, roll: sx * 18f));
                OutpostPier(p, sx * 3.12f, sz * 3.12f, transition, 11, 0.41f, 0f);
                HourglassCrown(p, sx, sz, summit);
            }

            // Narrow horizontal cornices mark the stepped silhouette without filling the stairwell.
            foreach (float level in new[] { floor + 5.38f, transition, transition + 5.38f, transition + 10.76f })
            {
                float half = level < transition ? keepHalf : upperHalf;
                foreach (float side in new[] { -1f, 1f })
                foreach (float at in new[] { -1.4f, 0f, 1.4f })
                {
                    p.Add(StoneWall(side * (half + 0.19f), level + 0.2f, at, 0.44f, 90f));
                    p.Add(StoneWall(at, level + 0.2f, side * (half + 0.19f), 0.44f, 0f));
                }
            }

            // Summit viewing deck only over the low side of the final circuit.
            foreach (float z in new[] { -1.8f, 0f, 1.8f })
                p.Add(WoodDeck(-1.77f, summit, z, 0.45f, WoodenPlatform));
            foreach (float z in new[] { -1.85f, -0.95f, -0.05f })
                p.Add(StoneWall(-0.86f, summit + 0.45f, z, 0.29f, 90f));
            p.Add(Decor(CeilingLantern, -1.70f, summit - 0.12f, 0f));

            // The actual green crystal cluster stands on a solid stone pedestal at the crown.
            float socket = summit + 2.60f;
            // The raised east crown pier supports the cantilevered stone ledge and crystal plinth.
            OutpostPier(p, upperHalf, -0.50f, summit - 0.18f, 2, 0.39f, 90f);
            p.Add(StoneFloor(2.35f, socket - 0.08f, -0.50f, 0.80f));
            p.Add(StoneFloor(0.30f, socket, -0.50f, 1.10f));
            // Measured cluster lower extent is -0.304 m. The larger crystal fills the flared crown.
            p.Add(Decor(GreenCrystal, 0.30f, socket + 0.304f * 3.1f, -0.50f, scale: 3.1f));
            p.Add(Decor(CeilingLantern, -2.55f, transition - 0.2f, 2.55f));
            foreach (float x in new[] { -5.15f, 5.15f })
            {
                p.Add(Decor(RedwoodCrate, x, floor + 0.04f, 2.85f, scale: 0.65f));
                p.Add(Decor(Campfire, x, floor + 0.07f, -2.85f));
            }

            StaggerFloorSeams(p);
            return new BuildingDesign("crystalspire", "Landmark",
                "Tapered fortified spire with a green crystal crown, masonry ribs and twenty-four interior stair flights",
                p, 7.75f, 7.35f, 31.0f, revision: 1);
        }

        private static void HourglassCrown(List<BuildingPiece> p, float sx, float sz, float summit)
        {
            // Curved, faceted masonry ribs contract toward a neck, then flare outward.
            // Two perpendicular sets form an hourglass silhouette from every side.
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 2.72f, summit + 0.70f, sz * 3.05f), 0.51f, roll: sx * 24f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 1.99f, summit + 0.70f, sz * 2.72f), 0.51f, yaw: 90f, roll: -sz * 24f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 3.12f, summit + 2.60f, sz * 2.72f), 0.86f, roll: -sx * 28f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 2.72f, summit + 2.60f, sz * 3.12f), 0.86f, yaw: 90f, roll: sz * 28f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 3.90f, summit + 4.35f, sz * 3.70f), 0.58f, roll: -sx * 25f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 3.70f, summit + 4.35f, sz * 3.90f), 0.58f, yaw: 90f, roll: sz * 25f));
            p.Add(new BuildingPiece(StonePlatform, "Ground",
                new Vector3(sx * 4.24f, summit + 5.30f, sz * 4.05f), 0.26f, roll: -sx * 23f));
        }

        private static void SpireStory(List<BuildingPiece> p, float half, int bays, float y, bool entrance, bool windows)
        {
            foreach (float z in new[] { -half, half })
            {
                if (entrance) ClearPortal(p, bays, y, z);
                else SolidRow(p, bays, y, z);
            }
            foreach (float x in new[] { -half, half })
            for (int i = 0; i < bays; i++)
            {
                float z = (i - (bays - 1) * 0.5f) * 3.025f;
                if (windows && i == bays / 2)
                {
                    foreach (float offset in new[] { -1f, 0f, 1f })
                    {
                        p.Add(Wall(x, y, z + offset, 1f / 3f, 90f));
                        p.Add(Wall(x, y + WallHeight * 2f / 3f, z + offset, 1f / 3f, 90f));
                    }
                }
                else p.Add(Wall(x, y, z, 1f, 90f));
            }
        }

        private static void SpireCircuit(List<BuildingPiece> p, float level, float corner, float start, float scale)
        {
            float rise = 1.07f * scale;
            float landingScale = 0.5084f * scale;
            AddFlight(p, -corner, level, start, scale, 90f);
            AddFlight(p, -start, level + rise, -corner, scale, 0f);
            AddFlight(p, corner, level + 2f * rise, -start, scale, -90f);
            AddFlight(p, start, level + 3f * rise, corner, scale, 180f);
            p.Add(WoodDeck(-corner, level + rise, -corner, landingScale, WoodenPlatform));
            p.Add(WoodDeck(corner, level + 2f * rise, -corner, landingScale, WoodenPlatform));
            p.Add(WoodDeck(corner, level + 3f * rise, corner, landingScale, WoodenPlatform));
            p.Add(WoodDeck(-corner, level + 4f * rise, corner, landingScale, WoodenPlatform));
        }
    }
}
