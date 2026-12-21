using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private const string Boats = "Boats";

        private static BuildingDesign VikingBoat(bool rounded = false)
        {
            var p = new List<BuildingPiece>();
            const float deck = 1.20f;
            float end = BoatHull(p, 1.15f, 5, deck, rounded);
            AddShipSail(p, deck, -0.7f, 0.95f);
            AddProw(p, deck, end, 0.52f);
            foreach (float z in new[] { -4.05f, -2.45f, 1.0f, 2.6f, 4.2f })
                p.Add(WoodDeck(0f, deck + 0.36f, z, 0.36f, WoodenDeck));
            p.Add(Decor(RedwoodCrate, 0f, deck + 0.04f, 5.9f, scale: 0.75f));
            return BoatDesign("vikingboat", "Longboat with a tall prow, fixed timber sail and rowing benches", p, 1.15f, end, deck, 6.2f, rounded);
        }

        private static BuildingDesign SamuraiBoat(bool rounded = false)
        {
            var p = new List<BuildingPiece>();
            const float deck = 1.26f;
            float end = BoatHull(p, 1.30f, 5, deck, rounded);
            // An open-sided gabled pavilion inspired by covered coastal craft.
            foreach (float z in new[] { -3.1f, 0.45f })
                p.Add(new BuildingPiece(TimberSupports, "Wall", new Vector3(-0.96f, deck, z - 0.92f), 0.92f));
            var canopy = new List<BuildingPiece>();
            FittedRoof(canopy, 0.76f, 2, deck + 3.15f, 0f, 32f);
            Translate(p, canopy, 0f, 0f, -1.35f);
            p.Add(Table(0f, deck, -1.3f));
            p.Add(Bench(0f, deck, -3.9f));
            p.Add(Decor(CeilingLantern, 0f, deck + 3.45f, -1.3f));
            p.Add(Decor(RedwoodCrate, -0.9f, deck + 0.04f, 3.8f, scale: 0.75f));
            p.Add(Decor(RedwoodCrate, 0.9f, deck + 0.04f, 3.8f, scale: 0.75f));
            AddProw(p, deck, end, 0.40f);
            return BoatDesign("samuraiboat", "Covered wooden coastal craft with a gabled passenger pavilion and cargo deck", p, 1.30f, end, deck, 7.1f, rounded);
        }

        private static BuildingDesign VillageBoat(bool rounded = false)
        {
            var p = new List<BuildingPiece>();
            const float deck = 1.10f;
            float end = BoatHull(p, 0.90f, 3, deck, rounded);
            p.Add(Bench(0f, deck, 1.75f));
            p.Add(Decor(RedwoodCrate, 0f, deck + 0.04f, -2.6f, scale: 0.68f));
            BoatBarrel(p, -0.8f, deck, -1.0f);
            BoatBarrel(p, 0.8f, deck, 0.35f);
            AddProw(p, deck, end, 0.28f);
            return BoatDesign("villageboat", "Small working boat with a rowing bench, cargo crates and upright barrels", p, 0.90f, end, deck, 3.6f, rounded);
        }

        private static BuildingDesign WarBoat(bool rounded = false)
        {
            var p = new List<BuildingPiece>();
            const float deck = 1.42f;
            float end = BoatHull(p, 1.72f, 5, deck, rounded);
            AddShipSail(p, deck, -5.1f, 1.30f);
            AddShipSail(p, deck, -0.65f, 1.15f);
            AddProw(p, deck, end, 0.75f);

            const float upper = deck + 1.07f;
            p.Add(WoodDeck(0f, upper, 6.6f, 1.25f, WoodenPlatform));
            if (rounded) CommandDeckRamp(p, deck);
            else AddFlight(p, 0f, deck, 1.9f, 1f, -90f);
            foreach (float x in new[] { -2.3f, 2.3f })
                UprightPanel(p, x, upper - 0.15f, 6.6f, x > 0f ? 90f : -90f, 1.20f);
            UprightPanel(p, 0f, upper - 0.15f, 8.95f, 0f, 1.20f);
            p.Add(Decor(Lectern, 0f, upper, 7.6f, 180f));
            foreach (float x in new[] { -1.4f, 1.4f })
            {
                p.Add(Bench(x, deck, -7.8f, 90f));
                p.Add(Decor(RedwoodCrate, x, deck + 0.04f, 1.65f, scale: 0.85f));
            }
            p.Add(Decor(CeilingLantern, 0f, upper - 0.35f, 7.2f));
            return BoatDesign("warboat", "Large warship with two fixed timber sails, a raised command deck and enclosed hull sides", p, 1.72f, end, deck, 8.4f, rounded);
        }

        private static float BoatHull(List<BuildingPiece> p, float scale, int rows, float deck, bool rounded)
        {
            float spacing = 1.99f * scale;
            float middleHalf = (rows - 1) * spacing / 2f + 1.015f * scale;
            float middleTaper = 0.72f * scale;
            float tip = 0.40f * scale;
            float joint = middleHalf + 2.03f * middleTaper;
            float end = joint + 2.03f * tip;

            if (rounded)
            {
                // Small square deck panels have much shallower frames than the old full-width decks.
                // This keeps their legs inside the curved hull rather than sticking down to the keel.
                RoundedDeckSection(p, 3.68f * scale, 2f * middleHalf, 0f, deck);
                foreach (float sign in new[] { -1f, 1f })
                {
                    RoundedDeckSection(p, 2.66f * scale, 2.03f * middleTaper,
                        sign * (middleHalf + 1.015f * middleTaper), deck);
                    RoundedDeckSection(p, 1.42f * scale, 2.03f * tip,
                        sign * (joint + 1.015f * tip), deck);
                }
                RoundedHull(p, scale, middleHalf, joint, end, deck);
                return end;
            }

            for (int i = 0; i < rows; i++)
                p.Add(WoodDeck(0f, deck, (i - (rows - 1) / 2f) * spacing, scale, WoodenDeck));
            foreach (float sign in new[] { -1f, 1f })
            {
                p.Add(WoodDeck(0f, deck, sign * (middleHalf + 1.015f * middleTaper), middleTaper, WoodenDeck));
                p.Add(WoodDeck(0f, deck, sign * (joint + 1.015f * tip), tip, WoodenDeck));
            }

            // Continuous faceted wooden hull sides, wider amidships and tapered at both ends.
            int sections = rows == 3 ? 2 : 3;
            foreach (float side in new[] { -1f, 1f })
            {
                var outline = new List<Vector3>
                {
                    new Vector3(side * 0.75f * scale, 0f, end),
                    new Vector3(side * 1.40f * scale, 0f, joint),
                    new Vector3(side * 1.96f * scale, 0f, middleHalf)
                };
                for (int i = 1; i <= sections; i++)
                    outline.Add(new Vector3(side * 1.96f * scale, 0f,
                        middleHalf - 2f * middleHalf * i / sections));
                outline.Add(new Vector3(side * 1.40f * scale, 0f, -joint));
                outline.Add(new Vector3(side * 0.75f * scale, 0f, -end));
                if (side < 0f) outline.Reverse();
                for (int i = 1; i < outline.Count; i++)
                    HullSegment(p, outline[i - 1], outline[i], deck);
            }

            float stairScale = deck / 1.07f;
            p.Add(Stairs(0f, 0f, end + 2.26f * stairScale, stairScale));
            return end;
        }

        private static void HullSegment(List<BuildingPiece> p, Vector3 a, Vector3 b, float deck)
        {
            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float scale = (float)Math.Sqrt(dx * dx + dz * dz) / 3.96f;
            float yaw = (float)(Math.Atan2(-dz, dx) * 180f / Math.PI);
            float top = deck + Math.Min(0.65f, 0.9f * scale);
            UprightPanel(p, (a.x + b.x) / 2f, top - 1.015f * scale,
                (a.z + b.z) / 2f, yaw, scale);
        }

        private static void UprightPanel(List<BuildingPiece> p, float x, float y, float z, float yaw, float scale)
        {
            // Local plank face (1.95, 0.98, 1.015) becomes upright, with the frame behind the face.
            Vector3 pivot = Turn(1.95f * scale, -1.015f * scale, 0.98f * scale, yaw);
            p.Add(new BuildingPiece(WoodenDeck, "Ground",
                new Vector3(x - pivot.x, y - pivot.y, z - pivot.z), scale, yaw, pitch: 90f));
        }

        private static void AddShipSail(List<BuildingPiece> p, float deck, float z, float scale)
        {
            // Native timber support frames and a visibly fixed plank sail, leaving the deck walkable.
            p.Add(new BuildingPiece(TimberSupports, "Wall",
                new Vector3(-1.05f * scale, deck, z - scale), scale));
            UprightPanel(p, 0f, deck + 3.0f * scale, z + 0.6f * scale, 0f, scale);
        }

        private static void AddProw(List<BuildingPiece> p, float deck, float end, float scale)
        {
            // Tall, narrow stem mounted at the bow and terminating above the hull.
            p.Add(new BuildingPiece(WoodenDeck, "Ground",
                new Vector3(1.015f * scale, deck - 0.35f, -end + 0.15f), scale,
                yaw: 180f, pitch: 90f, roll: 90f));
        }

        private static void BoatBarrel(List<BuildingPiece> p, float x, float deck, float z)
        {
            const float scale = 0.68f;
            p.Add(WoodDeck(x, deck + 0.21f, z, 0.26f, WoodenPlatform));
            p.Add(new BuildingPiece(WoodenBarrel, null, new Vector3(x, deck + 0.21f + 0.35f * scale, z),
                scale, x > 0f ? 90f : -90f, pitch: -90f, decoration: true));
        }

        private static BuildingDesign BoatDesign(string id, string description, List<BuildingPiece> p,
            float scale, float end, float deck, float height, bool rounded)
        {
            if (rounded)
                return new BuildingDesign(id, Boats, description + ", rounded plank hull", p,
                    2.6f * scale + 0.6f, end + 0.90f, height, revision: 2);
            float stairScale = deck / 1.07f;
            return new BuildingDesign(id, Boats, description, p, 2.45f * scale + 0.6f, end + 0.75f,
                height, 2.26f * stairScale + 0.4f, 1.3f * stairScale + 0.25f, revision: 1);
        }
    }
}
