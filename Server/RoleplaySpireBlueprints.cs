using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private static BuildingDesign RoleplayCrystalSpire()
        {
            const float floor = 0.08f;
            const float halfWidth = 8.95f;
            const float halfDepth = 7.45f;
            const float wingScale = 0.90f;
            const float towerScale = 1.20f;
            float upper = floor + 4f * 1.07f * wingScale;
            float roof = floor + 8f * 1.07f * wingScale;
            float lookout = roof + 8f * 1.07f * towerScale;
            float crown = roof + 4f * WallHeight + 2f * WallHeight;
            var p = new List<BuildingPiece>();

            // Three wide levels, including two furnished roleplay floors and a roof terrace.
            // Larger native stone slabs cover the broad floor with twelve pieces instead of thirty.
            foreach (float x in new[] { -6.75f, -2.25f, 2.25f, 6.75f })
            foreach (float z in new[] { -4.8f, 0f, 4.8f })
                p.Add(StoneFloor(x, floor, z, 1.60f));
            for (int level = 1; level <= 2; level++)
            {
                float y = level == 1 ? upper : roof;
                // Larger pieces on the east wing reduce entity count; smaller west tiles keep the stairwell opening precise.
                for (int x = 0; x < 3; x++)
                for (int z = 0; z < 5; z++)
                {
                    // Leave the west stairwell open through both upper slabs.
                    if (x < 2 && z < 2) continue;
                    p.Add(StoneFloor((x - 2.5f) * 3f, y + ((x + z) % 2) * 0.008f, (z - 2f) * 3f, 1.001f));
                }
                for (int x = 0; x < 2; x++)
                for (int z = 0; z < 3; z++)
                    p.Add(StoneFloor(2.25f + 4.5f * x, y + ((x + z) % 2) * 0.008f,
                        (z - 1) * 4.8f, 1.60f));
                // Rail the exposed stairwell, leaving the southwest landing's doorway clear.
                foreach (float z in new[] { -6.4f, -5.25f, -4.1f, -2.95f, -1.8f })
                    p.Add(StoneWall(-3f, y + 0.45f, z, 0.35f, 90f));
                foreach (float x in new[] { -5.2f, -4.05f })
                    p.Add(StoneWall(x, y + 0.45f, -1.48f, 0.35f, 0f));
            }

            // Broad masonry shell. Both front and rear gates are usable from the main hall.
            for (int story = 0; story < 3; story++)
            {
                float y = floor + story * WallHeight;
                foreach (float z in new[] { -halfDepth, halfDepth })
                {
                    if (story == 0) ClearPortal(p, 6, y, z);
                    else SolidRow(p, 6, y, z);
                }
                foreach (float x in new[] { -halfWidth, halfWidth })
                for (int i = 0; i < 5; i++)
                {
                    float z = (i - 2) * 3.025f;
                    if (story == 1 && i % 2 == 1)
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

            // Stair access hugs the west service wing, preserving the central ceremonial aisle.
            for (int cycle = 0; cycle < 2; cycle++)
            {
                var flights = new List<BuildingPiece>();
                SpireCircuit(flights, floor + cycle * 4f * 1.07f * wingScale, 1.89f, 0.945f, wingScale);
                Translate(p, flights, -5.1f, 0f, -4.1f);
            }

            AddSpireRooms(p, floor, upper);
            // Furnished upper meeting hall with a clear corridor toward the stair landing.
            foreach (float z in new[] { -3.4f, 2.8f })
            {
                p.Add(Table(1.1f, upper, z, 90f));
                p.Add(Bench(-0.10f, upper, z, 90f));
                p.Add(Bench(2.30f, upper, z, 90f));
            }
            p.Add(Decor(Bookshelf, 7.85f, upper, -3.6f, -90f));
            p.Add(Decor(ShortShelf, 7.85f, upper, 3.4f, -90f));
            p.Add(Decor(CeilingLantern, -1.5f, upper + 2.65f, 0f));
            p.Add(Decor(CeilingLantern, -1.5f, floor + 3.2f, 2.8f));

            // The roof terrace supports a tall nine-metre keep and a narrower decorative shaft.
            for (int story = 0; story < 4; story++)
                SpireStory(p, 4.45f, 3, roof + story * WallHeight, story == 0, story == 2);
            for (int cycle = 0; cycle < 2; cycle++)
                SpireCircuit(p, roof + cycle * 4f * 1.07f * towerScale, 2.55f, 1.35f, towerScale);
            foreach (float z in new[] { -2.75f, 0f, 2.75f })
                p.Add(WoodDeck(-2.65f, lookout, z, 0.69f, WoodenPlatform));
            foreach (float z in new[] { -3.4f, -2.35f, -1.30f, -0.25f, 0.8f })
                p.Add(StoneWall(-1.19f, lookout + 0.48f, z, 0.34f, 90f));
            p.Add(Bench(-2.65f, lookout, -2.65f, 90f));
            p.Add(Decor(CeilingLantern, -2.60f, lookout - 0.20f, 0f));

            float shaft = roof + 4f * WallHeight;
            for (int story = 0; story < 2; story++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    p.Add(Wall(side * 1.5f, shaft + story * WallHeight, 0f, 1f, 90f));
                    p.Add(Wall(0f, shaft + story * WallHeight, side * 1.5f, 1f, 0f));
                }
            }
            p.Add(StoneFloor(0f, crown, 0f, 1.80f));

            // Sparse, large masonry ribs and stepped upper crown reduce the number of networked details.
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                p.Add(new BuildingPiece(StonePlatform, "Ground",
                    new Vector3(sx * 7.0f, floor + 1.9f, sz * 6.0f), 1.05f, roll: sx * 20f));
                p.Add(new BuildingPiece(StonePlatform, "Ground",
                    new Vector3(sx * 6.0f, floor + 4.95f, sz * 5.1f), 0.9f, roll: sx * 20f));
                OutpostPier(p, sx * 4.60f, sz * 4.60f, roof, 5, 0.70f, 0f);
                OutpostPier(p, sx * 1.58f, sz * 1.58f, shaft, 3, 0.60f, 90f);
                HourglassCrown(p, sx, sz, crown);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -6f, -3f, 0f, 3f, 6f })
                    p.Add(StoneWall(side * halfWidth, roof + 0.70f, z, 0.34f, 90f));
                foreach (float x in new[] { -7.5f, -4.5f, -1.5f, 1.5f, 4.5f, 7.5f })
                    p.Add(StoneWall(x, roof + 0.70f, side * halfDepth, 0.34f, 0f));
            }

            // A solid stone pedestal supports the rounded formation of native green crystal clusters.
            float socket = crown + 2.25f;
            OutpostPier(p, 0f, 0f, crown, 2, 0.39f, 0f);
            OutpostPier(p, 0f, 0f, crown, 2, 0.39f, 90f);
            p.Add(StoneFloor(0f, socket, 0f, 1.00f));
            AddRoundedGreenCrystal(p, socket);
            StaggerFloorSeams(p);
            return new BuildingDesign("crystalspire", "Landmark",
                "Spacious crystal fortress with two furnished roleplay floors, rooftop terrace, tower lookout and a glowing green sphere",
                p, 10.0f, 8.55f, 31.0f, revision: 2);
        }

        private static void AddRoundedGreenCrystal(List<BuildingPiece> p, float pedestal)
        {
            // The native green cluster has no rigidbody. Six mutually overlapping clusters point
            // outward along the principal axes to form a compact, faceted glow without a loose orb.
            const float scale = 1.30f;
            const float radius = 0.36f;
            float center = pedestal + radius + 0.749f * scale;
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(0f, center + radius, 0f), scale, decoration: true));
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(0f, center - radius, 0f), scale, roll: 180f, decoration: true));
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(radius, center, 0f), scale, roll: -90f, decoration: true));
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(-radius, center, 0f), scale, roll: 90f, decoration: true));
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(0f, center, radius), scale, pitch: 90f, decoration: true));
            p.Add(new BuildingPiece(GreenCrystal, null, new Vector3(0f, center, -radius), scale, pitch: -90f, decoration: true));
        }

        private static void AddSpireRooms(List<BuildingPiece> p, float floor, float upper)
        {
            // Two enclosed east-side rooms, with wide openings into the central hall.
            foreach (float y in new[] { floor, upper })
            {
                RoomWall(p, 4.4f, -5.9f, 2.3f, y, 90f);
                RoomWall(p, 4.4f, -1.65f, 2.1f, y, 90f);
                RoomWall(p, 4.4f, 0.5f, 2.2f, y, 90f);
                RoomWall(p, 4.4f, 5.5f, 3.0f, y, 90f);
                RoomWall(p, 6.55f, -0.6f, 4.30f, y, 0f);
            }
            RoomWall(p, -4.4f, 5.5f, 3.0f, floor, 90f);
            RoomWall(p, -6.55f, -0.6f, 4.30f, floor, 0f);

            // Central council chamber, two side studies and a supply room.
            foreach (float x in new[] { -2.4f, 2.4f })
            {
                p.Add(Table(x, floor, 2.8f, 90f));
                p.Add(Bench(x - 1.1f, floor, 2.8f, 90f));
                p.Add(Bench(x + 1.1f, floor, 2.8f, 90f));
            }
            foreach (float x in new[] { -1.5f, 1.5f })
                p.Add(StoneFloor(x, floor + 0.45f, -5.65f, 1.001f));
            p.Add(Stairs(0f, floor, -3.10f, 0.42f));
            p.Add(Decor(Lectern, 0f, floor + 0.45f, -5.6f, 180f));
            p.Add(Table(6.65f, floor, -3.9f, 90f));
            p.Add(Decor(Bookshelf, 7.7f, floor, -6.45f));
            p.Add(Table(6.65f, floor, 3.1f));
            p.Add(Bench(6.65f, floor, 4.25f));
            p.Add(Decor(ShortShelf, 7.65f, floor, 6.0f, -90f));
            p.Add(Decor(RedwoodCrate, -7.4f, floor + 0.04f, 4.65f, scale: 0.8f));
            BoatBarrel(p, -6.2f, floor, 5.85f);
            p.Add(Decor(ShortShelf, -7.7f, floor, 2.3f, 90f));
        }

        private static void RoomWall(List<BuildingPiece> p, float x, float z, float length, float floor, float yaw)
        {
            int count = (int)Math.Ceiling(length / 3.0f);
            float width = length / count;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Turn((i - (count - 1) * 0.5f) * width, 0f, 0f, yaw);
                p.Add(Wall(x + offset.x, floor, z + offset.z, width / 3.08f, yaw));
            }
        }
    }
}
