using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private static BuildingDesign TallOutpost(bool upgraded = false)
        {
            const float floor = 0.08f;
            const float outer = 7.45f;
            const float tower = 4.45f;
            const float corner = 2.55f;
            const float stairScale = 1.20f;
            const float rise = 1.07f * stairScale;
            const float start = 1.35f;
            const int circuits = 3;
            float lookout = floor + circuits * 4f * rise;
            var p = new List<BuildingPiece>();
            FloorGrid(p, 5, 5, 3f, 1.001f, floor);

            // Open front and rear gates lead into a fortified supply courtyard.
            foreach (float z in new[] { -outer, outer })
            {
                foreach (float x in new[] { -6.05f, -3.65f, 3.65f, 6.05f })
                {
                    p.Add(Wall(x, floor, z, 0.80f));
                    p.Add(Wall(x, floor + 2.15f, z, 0.80f));
                    foreach (float offset in new[] { -0.60f, 0.60f })
                        p.Add(Wall(x + offset, floor + 4.30f, z, 0.40f));
                }
                foreach (float x in new[] { -1.10f, 1.10f })
                    p.Add(Wall(x, floor + 3.22f, z, 0.75f));
                p.Add(WoodDeck(0f, floor + 3.73f, z - Math.Sign(z) * 0.90f, 1.20f, WoodenDeck));
                p.Add(Decor(CeilingLantern, 0f, floor + 3.45f, z - Math.Sign(z) * 0.85f));
                foreach (float x in new[] { -2.35f, 2.35f })
                    OutpostPier(p, x, z + Math.Sign(z) * 0.40f, floor, 3, 0.36f, 0f);
            }
            foreach (float x in new[] { -outer, outer })
            foreach (float z in new[] { -6.05f, -3.025f, 0f, 3.025f, 6.05f })
            {
                p.Add(Wall(x, floor, z, 1f, x < 0f ? -90f : 90f));
                p.Add(Wall(x, floor + WallHeight, z, 1f, x < 0f ? -90f : 90f));
            }

            // Tall central keep. Both faces retain an open, ground-level passage.
            for (int story = 0; story < 6; story++)
            {
                float y = floor + story * WallHeight;
                foreach (float z in new[] { -tower, tower })
                {
                    if (story == 0)
                    {
                        foreach (float x in new[] { -3f, 3f }) p.Add(Wall(x, y, z, 0.95f));
                        foreach (float x in new[] { -0.96f, -0.32f, 0.32f, 0.96f })
                            p.Add(Wall(x, y + 2.15f, z, 0.21f));
                    }
                    else SolidRow(p, 3, y, z);
                }
                foreach (float x in new[] { -tower, tower })
                foreach (float z in new[] { -3.025f, 0f, 3.025f })
                {
                    if (story > 0 && story < 5 && z == 0f)
                    {
                        // Narrow elevated window bays bring light into the stairwell.
                        foreach (float offset in new[] { -1f, 0f, 1f })
                        {
                            p.Add(Wall(x, y, z + offset, 1f / 3f, 90f));
                            p.Add(Wall(x, y + WallHeight * 2f / 3f, z + offset, 1f / 3f, 90f));
                        }
                    }
                    else p.Add(Wall(x, y, z, 1f, 90f));
                }
            }

            // Three continuous four-flight circuits share the same turning footprint.
            // The fourth flight lands at the next circuit's southwest starting platform.
            for (int cycle = 0; cycle < circuits; cycle++)
            {
                float level = floor + cycle * 4f * rise;
                AddFlight(p, -corner, level, start, stairScale, 90f);
                AddFlight(p, -start, level + rise, -corner, stairScale, 0f);
                AddFlight(p, corner, level + rise * 2f, -start, stairScale, -90f);
                AddFlight(p, start, level + rise * 3f, corner, stairScale, 180f);
                p.Add(WoodDeck(-corner, level + rise, -corner, 0.61f, WoodenPlatform));
                p.Add(WoodDeck(corner, level + rise * 2f, -corner, 0.61f, WoodenPlatform));
                p.Add(WoodDeck(corner, level + rise * 3f, corner, 0.61f, WoodenPlatform));
                if (cycle < circuits - 1)
                    p.Add(WoodDeck(-corner, level + rise * 4f, corner, 0.61f, WoodenPlatform));
                if (cycle < circuits - 1)
                    p.Add(Decor(CeilingLantern, -corner, level + 4f * rise - 0.2f, corner));
                else p.Add(Decor(CeilingLantern, -2.65f, lookout - 0.25f, 0f));
            }

            // Observation platform above the low western flight, leaving the final staircase clear.
            foreach (float z in new[] { -2.75f, 0f, 2.75f })
                p.Add(WoodDeck(-2.65f, lookout, z, 0.69f, WoodenPlatform));
            foreach (float z in new[] { -3.40f, -2.35f, -1.30f, -0.25f, 0.80f })
                p.Add(StoneWall(-1.19f, lookout + 0.48f, z, 0.34f, 90f));
            foreach (float z in new[] { -4.06f, 4.06f })
            foreach (float x in new[] { -3.55f, -2.45f, -1.35f })
                p.Add(StoneWall(x, lookout + 0.48f, z, 0.35f, 0f));
            p.Add(Decor(Campfire, -2.65f, lookout + 0.07f, -2.65f));
            p.Add(Bench(-2.7f, lookout, 0f, 90f));

            // Masonry piers emphasize the rising tower silhouette, with narrower pinnacles at the crown.
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float x = sx * 4.57f;
                float z = sz * 4.57f;
                OutpostPier(p, x, z, floor, 12, 0.45f, 0f);
                OutpostPier(p, x, z, floor, 12, 0.45f, 90f);
                float crown = floor + 12f * 3.02f * 0.45f;
                OutpostPier(p, x, z, crown, 3, 0.32f, 0f);
                OutpostPier(p, x, z, crown, 3, 0.32f, 90f);
                p.Add(StoneFloor(x, crown + 3f * 3.02f * 0.32f + 0.08f, z, 0.40f));

                OutpostPier(p, sx * 7.38f, sz * 7.38f, floor, 5, 0.45f, 0f);
                OutpostPier(p, sx * 7.38f, sz * 7.38f, floor, 5, 0.45f, 90f);
                p.Add(StoneFloor(sx * 7.38f, floor + 5f * 3.02f * 0.45f, sz * 7.38f, 0.56f));
            }

            // The outer and inner crowns have alternating battlements.
            foreach (float at in new[] { -6f, -3.6f, -1.2f, 1.2f, 3.6f, 6f })
            foreach (float side in new[] { -1f, 1f })
            {
                p.Add(StoneWall(side * outer, floor + 5.38f + 0.42f, at, 0.29f, 90f));
                p.Add(StoneWall(at, floor + 5.38f + 0.42f, side * outer, 0.29f, 0f));
            }
            foreach (float at in new[] { -3.0f, -1.0f, 1.0f, 3.0f })
            foreach (float side in new[] { -1f, 1f })
            {
                p.Add(StoneWall(side * tower, floor + 6f * WallHeight + 0.43f, at, 0.30f, 90f));
                p.Add(StoneWall(at, floor + 6f * WallHeight + 0.43f, side * tower, 0.30f, 0f));
            }

            // Stock furnishings hug the courtyard walls and keep the two gate routes open.
            foreach (float x in new[] { -6.25f, 6.25f })
            {
                p.Add(Bench(x, floor, -2.25f, 90f));
                p.Add(Decor(RedwoodCrate, x, floor + 0.04f, 3.0f, scale: 0.77f));
                BoatBarrel(p, x, floor, 5.55f);
                p.Add(Decor(Campfire, x, floor + 0.07f, -5.45f));
            }
            p.Add(Decor(Lectern, 0f, floor, 0f));
            if (upgraded) AddOutpostGallery(p, floor, outer, tower, floor + 4f * rise);
            StaggerFloorSeams(p);

            return new BuildingDesign("outpost", "Medieval",
                upgraded ? "Tall fortified outpost with two open gates, an accessible surrounding gallery, courtyard and crowned lookout" :
                    "Tall fortified outpost, two open gates, decorated courtyard, twelve internal stair flights and a crowned lookout",
                p, 8.55f, 8.55f, 20.0f, revision: upgraded ? 2 : 1);
        }

        private static void OutpostPier(List<BuildingPiece> p, float x, float z, float floor, int courses, float scale, float yaw)
        {
            float height = 3.02f * scale;
            for (int level = 0; level < courses; level++)
                p.Add(StoneWall(x, floor + (level + 0.5f) * height, z, scale, yaw));
        }
    }
}
