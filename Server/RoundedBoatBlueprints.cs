using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private static void RoundedDeckSection(List<BuildingPiece> p, float width, float length, float z, float deck)
        {
            int columns = Math.Max(1, (int)Math.Ceiling(width / 1.36f));
            float tileScale = width / (4f * columns);
            int rows = Math.Max(1, (int)Math.Ceiling(length / (4f * tileScale)));
            float along = length / rows;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                float x = (column - (columns - 1) * 0.5f) * width / columns;
                float centerZ = z + (row - (rows - 1) * 0.5f) * along;
                p.Add(WoodDeck(x, deck + ((row + column) % 2) * 0.006f, centerZ, tileScale, WoodenPlatform));
            }
        }

        private static void RoundedHull(List<BuildingPiece> p, float scale, float middleHalf,
            float joint, float end, float deck)
        {
            // Closed gunwale outline. Successive plank bands taper both across the beam
            // and along the length, producing a rounded bilge and a narrower keel.
            var outline = new List<Vector3>();
            foreach (float side in new[] { 1f, -1f })
            {
                var line = new List<Vector3>
                {
                    new Vector3(side * 0.72f * scale, 0f, end),
                    new Vector3(side * 1.44f * scale, 0f, joint),
                    new Vector3(side * 2.04f * scale, 0f, middleHalf),
                    new Vector3(side * 2.05f * scale, 0f, 0f),
                    new Vector3(side * 2.04f * scale, 0f, -middleHalf),
                    new Vector3(side * 1.44f * scale, 0f, -joint),
                    new Vector3(side * 0.72f * scale, 0f, -end)
                };
                if (side < 0f) line.Reverse();
                outline.AddRange(line);
            }

            float[] beam = { 1f, 0.94f, 0.65f, 0.16f };
            float[] length = { 1f, 0.99f, 0.96f, 0.87f };
            float[] heights = { deck + 0.42f, deck - 0.12f, deck * 0.38f, 0.10f };
            for (int band = 0; band < beam.Length - 1; band++)
            {
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector3 a = outline[i];
                    Vector3 b = outline[(i + 1) % outline.Count];
                    Vector3 topA = HullRingPoint(a, beam[band], length[band], heights[band]);
                    Vector3 topB = HullRingPoint(b, beam[band], length[band], heights[band]);
                    Vector3 bottomA = HullRingPoint(a, beam[band + 1], length[band + 1], heights[band + 1]);
                    Vector3 bottomB = HullRingPoint(b, beam[band + 1], length[band + 1], heights[band + 1]);
                    AddHullBand(p, topA, topB, bottomA, bottomB);
                }
            }

            // Close the bottom between the two innermost bands with a continuous timber keel.
            float keelScale = 0.36f * scale;
            float keelHalf = 0.87f * end;
            int sections = (int)Math.Ceiling(2f * keelHalf / (3.96f * keelScale));
            float spacing = 2f * keelHalf / sections;
            for (int i = 0; i < sections; i++)
            {
                float z = -keelHalf + (i + 0.5f) * spacing;
                Vector3 pivot = Turn(1.95f * keelScale, 0.98f * keelScale, 1.015f * keelScale, 90f);
                p.Add(new BuildingPiece(WoodenDeck, "Ground",
                    new Vector3(-pivot.x, 0.10f - pivot.y + (i % 2) * 0.004f, z - pivot.z), keelScale, 90f));
            }
        }

        private static Vector3 HullRingPoint(Vector3 point, float beam, float length, float height) =>
            new Vector3(point.x * beam, height, point.z * length);

        private static void AddHullBand(List<BuildingPiece> p, Vector3 topA, Vector3 topB, Vector3 bottomA, Vector3 bottomB)
        {
            Vector3 a = (topA + bottomA) * 0.5f;
            Vector3 b = (topB + bottomB) * 0.5f;
            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            float yaw = (float)(Math.Atan2(-dz, dx) * 180f / Math.PI);
            float radians = yaw * (float)Math.PI / 180f;
            float nx = (float)Math.Sin(radians);
            float nz = (float)Math.Cos(radians);
            Vector3 down = (bottomA + bottomB - topA - topB) * 0.5f;
            float inset = -(down.x * nx + down.z * nz);
            float bandWidth = (float)Math.Sqrt(down.y * down.y + inset * inset);
            float pitch = 90f + (float)(Math.Atan2(inset, -down.y) * 180f / Math.PI);
            int count = Math.Max(1, (int)Math.Round(distance / (bandWidth * 1.98f)));
            float scale = Math.Max(bandWidth / 1.99f, distance / (count * 3.96f));

            // Transform the measured plank-face center, with the native frame pointing inward.
            float angle = pitch * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(angle);
            float sine = (float)Math.Sin(angle);
            Vector3 pivot = Turn(1.95f * scale, (0.98f * cosine - 1.015f * sine) * scale,
                (0.98f * sine + 1.015f * cosine) * scale, yaw);
            for (int i = 0; i < count; i++)
            {
                Vector3 center = a + (b - a) * ((i + 0.5f) / count);
                // Avoid coincident surfaces where adjacent plank sections meet.
                center.x += nx * (i % 2) * 0.005f;
                center.z += nz * (i % 2) * 0.005f;
                p.Add(new BuildingPiece(WoodenDeck, "Ground", center - pivot, scale, yaw, pitch));
            }
        }

        private static void CommandDeckRamp(List<BuildingPiece> p, float deck)
        {
            const float scale = 0.82f;
            float slope = (float)(Math.Asin(1.07f / (3.96f * scale)) * 180f / Math.PI);
            float angle = slope * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(angle);
            float sine = (float)Math.Sin(angle);
            Vector3 pivot = Turn((1.95f * cosine - 0.98f * sine) * scale,
                (1.95f * sine + 0.98f * cosine) * scale, 1.015f * scale, -90f);
            p.Add(new BuildingPiece(WoodenDeck, "Ground",
                new Vector3(0f, deck + 0.535f, 2.61f) - pivot, scale, -90f, roll: slope));
        }
    }
}
