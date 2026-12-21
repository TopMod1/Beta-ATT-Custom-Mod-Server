using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        // Stock decorative prefabs checked against the server's serialized assets.
        private const uint PlacedTable = 8520;
        private const uint ShortShelf = 62404;
        private const uint Bookshelf = 64316;
        private const uint WallShelf = 15548;
        private const uint CeilingLantern = 32476;
        private const uint Lectern = 45828;
        private const uint WoodenBarrel = 5890;
        private const uint RedwoodCrate = 59594;
        private const uint WallSign = 50078;
        private const uint Campfire = 63034;

        private static BuildingDesign RoleplayCottage()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 2, 2, 4.5f, 1.5f, Floor);
            WallRow(p, 3, Floor, -4.25f);
            FrontPortal(p, 3, Floor, 4.25f);
            SideBays(p, 3, 4.25f, Floor, true);
            p.Add(Stairs(-0.78f, 0f, 6.4f, 1f));
            p.Add(Stairs(0.78f, 0f, 6.4f, 1f));
            PitchedRoof(p, 1.25f, 2, 4.18f);
            GableCenters(p, 4.25f, 4.35f, 0.36f);
            p.Add(WoodDeck(0f, 3.9f, 4.95f, 1f, WoodenDeck));

            // Furnished sitting and dining spaces with a clear route through the entrance.
            p.Add(Table(-2.6f, Floor, -1.15f, 90f));
            p.Add(Bench(-3.55f, Floor, -1.15f, 90f));
            p.Add(Bench(-1.65f, Floor, -1.15f, 90f));
            p.Add(Table(2.65f, Floor, -2.1f));
            p.Add(Decor(ShortShelf, 2.9f, Floor, -3.75f));
            p.Add(Decor(Bookshelf, -2.7f, Floor, -4.02f, 180f));
            p.Add(Decor(WallShelf, 0f, Floor + 0.35f, -4.03f, 180f));
            p.Add(Decor(RedwoodCrate, 3.1f, Floor + 0.04f, 2.6f, 90f, 0.85f));
            p.Add(Decor(CeilingLantern, -2.5f, 4.2f, 0f));
            p.Add(Decor(CeilingLantern, 2.5f, 4.2f, 0f));
            p.Add(Decor(WallSign, 2.5f, Floor + 1.45f, 4.45f, 180f));
            return new BuildingDesign("cottage", "Housing", "Furnished 9m cottage, timber-brick facade, dining nook and covered stairs", p,
                5.05f, 5.05f, 6.15f, 1.8f, 2.75f, revision: 2);
        }

        private static BuildingDesign RoleplayManor()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 2, 2, 6f, 2f, Floor);
            WallRow(p, 4, Floor, -5.75f);
            FrontPortal(p, 4, Floor, 5.75f);
            SideBays(p, 4, 5.75f, Floor, true);
            PitchedRoof(p, 1.68f, 2, 4.25f);
            GableCenters(p, 5.75f, 4.6f, 0.5f);
            Porch(p, 5.75f, Floor);

            // Grand dining room and two study alcoves. The center remains a broad circulation aisle.
            foreach (float z in new[] { -3.2f, -1.15f, 0.9f })
            {
                p.Add(Table(-2.7f, Floor, z, 90f));
                p.Add(Bench(-3.72f, Floor, z, 90f));
                p.Add(Bench(-1.68f, Floor, z, 90f));
            }
            foreach (float z in new[] { -3.6f, 2.2f })
            {
                p.Add(Table(3.5f, Floor, z));
                p.Add(Decor(Lectern, 4.6f, Floor, z + 0.95f, -90f));
            }
            foreach (float x in new[] { -4.4f, -2.9f, 2.9f, 4.4f })
                p.Add(Decor(Bookshelf, x, Floor, -5.52f, 180f));
            foreach (float z in new[] { -3.9f, -0.6f, 2.6f, 4.7f })
                p.Add(Decor(WallShelf, 5.52f, Floor + 0.25f, z, -90f));
            p.Add(Decor(ShortShelf, 4.2f, Floor, 4.75f));
            p.Add(Decor(RedwoodCrate, -4.65f, Floor + 0.04f, 4.5f, 90f));
            foreach (float x in new[] { -3f, 3f })
            foreach (float z in new[] { -2.5f, 2.5f }) p.Add(Decor(CeilingLantern, x, 4.55f, z));
            p.Add(Decor(WallSign, 3.2f, Floor + 1.55f, 6f, 180f));
            return new BuildingDesign("manor", "Housing", "12m grand manor with furnished dining hall, studies and a timber portico", p,
                6.65f, 6.75f, 7.4f, 5.1f, 4.5f, revision: 2, entranceHeight: 5f);
        }

        private static BuildingDesign RoleplayCastle()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 3, 3, 6f, 2f, 0.06f);

            // Expanded stone fort enclosing an 18m paved courtyard, with an open gateway.
            foreach (float i in new[] { -6f, -3f, 0f, 3f, 6f })
            {
                FortWall(p, i, -9.75f, 0f);
                FortWall(p, -9.75f, i, 90f);
                FortWall(p, 9.75f, i, -90f);
                if (i != 0f) FortWall(p, i, 9.75f, 180f);
            }
            foreach (float x in new[] { -0.76f, 0.76f }) p.Add(StoneWall(x, 3.5f, 9.75f, 0.52f, 180f));
            for (float i = -6.75f; i <= 6.75f; i += 1.5f)
            {
                p.Add(StoneWall(i, 3.43f, -9.75f, 0.25f, 0f));
                p.Add(StoneWall(-9.75f, 3.43f, i, 0.25f, 90f));
                p.Add(StoneWall(9.75f, 3.43f, i, 0.25f, -90f));
                p.Add(StoneWall(i, Math.Abs(i) < 1.5f ? 4.61f : 3.43f, 9.75f, 0.25f, 180f));
            }

            // Broad, two-storey towers with real wall colliders inside each stone facade.
            foreach (float x in new[] { -9f, 9f })
            foreach (float z in new[] { -9f, 9f })
            {
                CastleTowerFace(p, x, z - 1.8f, 0f);
                CastleTowerFace(p, x, z + 1.8f, 180f);
                CastleTowerFace(p, x - 1.8f, z, 90f);
                CastleTowerFace(p, x + 1.8f, z, -90f);
                p.Add(StoneFloor(x, 7.2f, z, 1.45f));
                Battlements(p, x, 7.2f, z, 1.95f, false);
            }

            // A furnished castle keep, facing the gate. Its entrance sits clear of the courtyard.
            var keep = new List<BuildingPiece>();
            FloorGrid(keep, 3, 2, 3f, 1.001f, 0.58f);
            WallRow(keep, 3, 0.58f, -2.8f);
            FrontPortal(keep, 3, 0.58f, 2.8f);
            SideBays(keep, 2, 4.25f, 0.58f, false);
            PitchedRoof(keep, 0.85f, 3, 3.72f, 90f);
            foreach (float x in new[] { -0.38f, 0.38f }) keep.Add(Stairs(x, 0.06f, 3.95f, 0.5f));
            keep.Add(Table(0f, 0.58f, -1.35f));
            foreach (float x in new[] { -2.1f, 2.1f })
            {
                keep.Add(Bench(x, 0.58f, -0.75f, 90f));
                keep.Add(Decor(Bookshelf, x, 0.58f, -2.55f, 180f));
                keep.Add(Decor(CeilingLantern, x, 3.85f, 0f));
            }
            keep.Add(Decor(Lectern, 0f, 0.58f, -2.25f, 180f));
            Translate(p, keep, 0f, 0f, -2.8f);

            // Guard stations and courtyard gathering points, all outside the main gate path.
            foreach (float x in new[] { -6.4f, 6.4f })
            {
                p.Add(Decor(Campfire, x, 0.13f, 3.3f));
                p.Add(Bench(x, 0.06f, 4.55f));
                p.Add(Table(x, 0.06f, -3.8f, 90f));
                p.Add(Decor(RedwoodCrate, x, 0.1f, -5.25f, 90f));
                p.Add(Decor(WallSign, x, 1.75f, 9.9f, 180f));
            }
            return new BuildingDesign("castle", "Medieval", "Expanded four-tower stone fortress, furnished keep, guard stations and a large paved courtyard", p,
                12.05f, 12.05f, 8.4f, revision: 2);
        }

        private static BuildingDesign RoleplayWatchtower()
        {
            var p = new List<BuildingPiece>();
            p.Add(StoneFloor(0f, 0.08f, 0f, 2f));
            // Tall square guardroom; its side entrance remains accessible beneath the lookout.
            foreach (float y in new[] { 0.08f, 2.61f })
            {
                WallRow(p, 2, y, -2.8f);
                WallRow(p, 2, y, 2.8f);
                foreach (float z in new[] { -1.5f, 1.5f }) p.Add(Wall(2.8f, y, z, 1f, 90f));
                if (y > 1f)
                    foreach (float z in new[] { -1.5f, 1.5f }) p.Add(Wall(-2.8f, y, z, 1f, -90f));
            }
            foreach (float z in new[] { -1.8f, 1.8f }) p.Add(Wall(-2.8f, 0.08f, z, 0.8f, -90f));
            foreach (float z in new[] { -0.3f, 0.3f }) p.Add(Wall(-2.8f, 2.13f, z, 0.2f, -90f));

            p.Add(StoneFloor(0f, 5.25f, 0f, 2.1f));
            foreach (float i in new[] { -2.25f, -0.75f, 0.75f, 2.25f })
            {
                p.Add(StoneWall(i, 5.68f, -3.05f, 0.27f, 0f));
                p.Add(StoneWall(-3.05f, 5.68f, i, 0.27f, 90f));
                p.Add(StoneWall(3.05f, 5.68f, i, 0.27f, -90f));
                if (Math.Abs(i) > 1.5f) p.Add(StoneWall(i, 5.68f, 3.05f, 0.27f, 180f));
            }
            const float stairScale = 1.63f;
            const float rise = 1.07f * stairScale;
            const float topStart = 3.17f + 2.26f * stairScale;
            for (int level = 2; level >= 0; level--)
                p.Add(Stairs(0f, level * rise, topStart + (2 - level) * 2.14f * stairScale, stairScale));

            p.Add(Table(-1.25f, 0.08f, -1.25f));
            p.Add(Decor(Bookshelf, 1.9f, 0.08f, -2.55f, 180f));
            p.Add(Decor(ShortShelf, 2.0f, 0.08f, 1.65f));
            p.Add(Decor(CeilingLantern, 0f, 4.55f, 0f));
            p.Add(Decor(Campfire, 0f, 5.32f, -1.25f));
            p.Add(Bench(1.8f, 5.25f, 0f, 90f));
            p.Add(Decor(WallSign, -2.95f, 1.65f, -1.75f, -90f));
            return new BuildingDesign("watchtower", "Medieval", "Two-storey furnished guard tower with long access stairs and signal-fire lookout", p,
                3.65f, 3.65f, 6.4f, 10.7f, 1.85f, revision: 2, entranceHeight: 6.4f);
        }

        private static BuildingDesign RoleplayTavern()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 4, 3, 3f, 1.001f, Floor);
            WallRow(p, 4, Floor, -4.25f);
            FrontPortal(p, 4, Floor, 4.25f);
            SideBays(p, 3, 5.75f, Floor, true);
            PitchedRoof(p, 1.25f, 3, 4.2f, 90f);
            Porch(p, 4.25f, Floor);

            // Native tables form the bar counter, with barrels and shelves behind it.
            foreach (float x in new[] { -3f, -1f, 1f, 3f }) p.Add(Table(x, Floor, -2.25f));
            foreach (float x in new[] { -3.9f, -1.3f, 1.3f, 3.9f })
            {
                p.Add(Decor(WoodenBarrel, x, Floor + 0.53f, -3.45f));
                p.Add(Decor(WallShelf, x, Floor + 1.15f, -4.04f, 180f));
            }
            // Social seating on both sides of the main aisle; use wooden decks as benches.
            foreach (float x in new[] { -3.3f, 3.3f })
            foreach (float z in new[] { 0.1f, 2.6f })
            {
                p.Add(Table(x, Floor, z, 90f));
                p.Add(Bench(x - 0.95f, Floor, z, 90f));
                p.Add(Bench(x + 0.95f, Floor, z, 90f));
                p.Add(Decor(CeilingLantern, x, 4.45f, z));
            }
            p.Add(Decor(RedwoodCrate, 4.95f, Floor + 0.04f, -2.9f, 90f));
            p.Add(Decor(ShortShelf, -5.0f, Floor, -2.7f, -90f));
            p.Add(Decor(WallSign, 3.0f, Floor + 1.55f, 4.5f, 180f));
            return new BuildingDesign("tavern", "Village", "Large decorated tavern with an oak bar, barrels, four seating groups and a covered entry", p,
                7.65f, 4.85f, 6.4f, 5.5f, 4.5f, revision: 2, entranceHeight: 5f);
        }

        private static BuildingDesign RoleplayMarket()
        {
            var p = new List<BuildingPiece>();
            foreach (float x in new[] { -3.96f, 0f, 3.96f })
            foreach (float z in new[] { -1.985f, 1.985f })
                p.Add(WoodDeck(x, Floor, z, 1f, WoodenPlatform));
            PitchedRoof(p, 1.11f, 3, 4.15f, 90f);
            foreach (float x in new[] { -5.1f, -1.9f, 1.9f, 5.1f })
            foreach (float z in new[] { -3.0f, 3.0f })
                p.Add(new BuildingPiece(TimberSupports, "Wall", new Vector3(x - 0.998f, Floor, z - 0.95f), 0.95f));
            WallRow(p, 4, Floor, -3.8f);
            p.Add(Stairs(-0.78f, 0f, 6.1f, 1f));
            p.Add(Stairs(0.78f, 0f, 6.1f, 1f));

            // Four separate merchant stalls, each with a table, display shelf and light.
            foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f })
            {
                p.Add(Table(x, Floor, -0.55f));
                p.Add(Decor(ShortShelf, x, Floor, -2.7f));
                p.Add(Decor(RedwoodCrate, x + 0.68f, Floor + 0.04f, -1.8f, 90f, 0.75f));
                p.Add(Decor(CeilingLantern, x, 4.45f, -0.55f));
                p.Add(Decor(WallSign, x, Floor + 1.7f, -3.47f, 180f));
            }
            return new BuildingDesign("market", "Village", "Covered 12m merchant pavilion with four furnished and illuminated stalls", p,
                6.9f, 4.45f, 6.0f, 1.9f, 1.9f, revision: 2);
        }

        private static BuildingDesign TownHall()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 3, 2, 6f, 2f, Floor);
            WallRow(p, 6, Floor, -5.75f);
            WallRow(p, 6, Floor + 2.55f, -5.75f);
            FrontPortal(p, 6, Floor, 5.75f);
            WallRow(p, 6, Floor + 2.55f, 5.75f);
            SideBays(p, 4, 8.75f, Floor, true);
            SideBays(p, 4, 8.75f, Floor + 2.55f, true);
            PitchedRoof(p, 1.68f, 3, 6.55f, 90f);
            Porch(p, 5.75f, Floor);

            // Raised council dais with a central lectern and a long council table.
            const float dais = Floor + 0.53f;
            foreach (float x in new[] { -2.7f, 0f, 2.7f }) p.Add(StoneFloor(x, dais, -4.25f, 0.9f));
            p.Add(Stairs(0f, Floor, -1.7f, 0.5f));
            foreach (float x in new[] { -2f, 0f, 2f }) p.Add(Table(x, dais, -4.65f));
            p.Add(Decor(Lectern, 0f, dais, -3.5f, 180f, 1.15f));
            foreach (float x in new[] { -4.1f, 4.1f }) p.Add(Decor(Bookshelf, x, Floor, -5.5f, 180f));

            // Public rows of seating leave a central aisle for roleplay gatherings and ceremonies.
            foreach (float z in new[] { -1.25f, 1.0f, 3.25f })
            foreach (float x in new[] { -5.1f, -2.9f, 2.9f, 5.1f }) p.Add(Bench(x, Floor, z));
            foreach (float x in new[] { -7.15f, 7.15f })
            {
                p.Add(Table(x, Floor, -2.5f, 90f));
                p.Add(Decor(ShortShelf, x, Floor, 3.25f, 90f));
                p.Add(Decor(RedwoodCrate, x, Floor + 0.04f, 4.5f));
            }
            foreach (float x in new[] { -5.7f, 0f, 5.7f })
            foreach (float z in new[] { -2.8f, 2.8f }) p.Add(Decor(CeilingLantern, x, 5.9f, z, scale: 1.2f));
            foreach (float x in new[] { -3.6f, 3.6f }) p.Add(Decor(WallSign, x, Floor + 2.05f, 6f, 180f));
            return new BuildingDesign("townhall", "Landmark", "Grand 18m x 12m township hall with council dais, furnished seating, high roof and illuminated portico", p,
                10.2f, 6.65f, 9.2f, 5.2f, 4.5f, revision: 2, entranceHeight: 5f);
        }

        private static void FloorGrid(List<BuildingPiece> p, int columns, int rows, float spacing, float scale, float y)
        {
            for (int x = 0; x < columns; x++)
            for (int z = 0; z < rows; z++)
                p.Add(StoneFloor((x - (columns - 1) / 2f) * spacing, y, (z - (rows - 1) / 2f) * spacing, scale));
        }

        private static void WallRow(List<BuildingPiece> p, int count, float floor, float z)
        {
            for (int i = 0; i < count; i++) p.Add(Wall((i - (count - 1) / 2f) * 3f, floor, z, 1f));
        }

        private static void FrontPortal(List<BuildingPiece> p, int count, float floor, float z)
        {
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * 3f;
                if (Math.Abs(x) > 1.51f) p.Add(Wall(x, floor, z, 1f));
            }
            if (count % 2 == 0)
            {
                foreach (float x in new[] { -2.25f, 2.25f })
                {
                    p.Add(Wall(x, floor, z, 0.5f));
                    p.Add(Wall(x, floor + 1.33f, z, 0.5f));
                }
            }
            else
            {
                foreach (float x in new[] { -1.05f, 1.05f })
                for (int level = 0; level < 3; level++) p.Add(Wall(x, floor + level * 0.79f, z, 0.3f));
            }
            foreach (float x in new[] { -1.125f, -0.375f, 0.375f, 1.125f }) p.Add(Wall(x, floor + 2.25f, z, 0.25f));
        }

        private static void SideBays(List<BuildingPiece> p, int count, float halfWidth, float floor, bool windows)
        {
            foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < count; i++)
            {
                float x = side * halfWidth;
                float z = (i - (count - 1) / 2f) * 3f;
                if (windows && i > 0 && i < count - 1)
                {
                    foreach (float offset in new[] { -1f, 0f, 1f })
                    {
                        p.Add(Wall(x, floor, z + offset, 1f / 3f, side * 90f));
                        p.Add(Wall(x, floor + 2.04f, z + offset, 1f / 3f, side * 90f));
                    }
                }
                else p.Add(Wall(x, floor, z, 1f, side * 90f));
            }
        }

        private static void GableCenters(List<BuildingPiece> p, float z, float y, float scale)
        {
            p.Add(Wall(0f, y, -z, scale));
            p.Add(Wall(0f, y, z, scale));
        }

        private static void Porch(List<BuildingPiece> p, float frontZ, float floor)
        {
            // A covered wood veranda, with solid native deck/stair collision and support frames.
            float porchCenter = frontZ + 1.65f;
            foreach (float x in new[] { -1.98f, 1.98f })
            {
                p.Add(WoodDeck(x, floor, porchCenter, 1f, WoodenPlatform));
                p.Add(WoodDeck(x, floor + 3.5f, porchCenter, 1.02f, WoodenPlatform));
            }
            foreach (float x in new[] { -3.1f, 3.1f })
            foreach (float z in new[] { porchCenter - 1.22f, porchCenter + 1.22f })
                p.Add(new BuildingPiece(TimberSupports, "Wall", new Vector3(x - 1.05f, floor, z - 1f), 1f));
            foreach (float x in new[] { -0.78f, 0.78f })
                p.Add(Stairs(x, 0f, porchCenter + 4.16f, 1f));
            p.Add(Decor(CeilingLantern, 0f, floor + 3.15f, porchCenter));
        }

        private static void CastleTowerFace(List<BuildingPiece> p, float x, float z, float yaw)
        {
            p.Add(StoneWall(x, 1.86f, z, 1.2f, yaw));
            p.Add(StoneWall(x, 5.45f, z, 1.2f, yaw));
            float radians = yaw * (float)Math.PI / 180f;
            p.Add(Wall(x + 0.18f * (float)Math.Sin(radians), 0.06f,
                z + 0.18f * (float)Math.Cos(radians), 1.2f, yaw));
        }

        private static void Translate(List<BuildingPiece> destination, List<BuildingPiece> source, float x, float y, float z)
        {
            foreach (BuildingPiece piece in source)
                destination.Add(new BuildingPiece(piece.PrefabHash, piece.CollisionLayer,
                    new Vector3(piece.Offset.x + x, piece.Offset.y + y, piece.Offset.z + z), piece.Scale,
                    piece.Yaw, piece.Pitch, piece.Roll, piece.Decoration, piece.Disabled));
        }

        private static BuildingPiece Decor(uint hash, float x, float y, float z, float yaw = 0f, float scale = 1f) =>
            new BuildingPiece(hash, null, new Vector3(x, y, z), scale, yaw, decoration: true);

        private static BuildingPiece Table(float x, float floor, float z, float yaw = 0f)
        {
            float angle = yaw * (float)Math.PI / 180f;
            return Decor(PlacedTable, x - 0.5f * (float)Math.Sin(angle), floor + 0.59f,
                z - 0.5f * (float)Math.Cos(angle), yaw);
        }

        private static BuildingPiece Bench(float x, float floor, float z, float yaw = 0f)
        {
            const float scale = 0.5f;
            float angle = yaw * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(angle);
            float sine = (float)Math.Sin(angle);
            // The low native timber deck provides a real seat-sized top and solid walking collision.
            return new BuildingPiece(WoodenDeck, "Ground", new Vector3(
                x - scale * (1.95f * cosine + 1.015f * sine), floor,
                z - scale * (-1.95f * sine + 1.015f * cosine)), scale, yaw, decoration: true);
        }
    }
}
