using System;
using System.Collections.Generic;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private const uint Anvil = 23182;

        private static BuildingDesign Windmill()
        {
            var p = new List<BuildingPiece> { StoneFloor(0f, Floor, 0f, 2f) };
            // Tall masonry mill house and a lower attached packing room, connected at ground level.
            ReplaceShell(p, 0f, 0f, Floor, 2, 2, 2.95f, 2.95f, 2.95f, 2.95f,
                1.04f, 2, 0f, 3, true, 36f);
            p.RemoveAll(piece => piece.PrefabHash == BrickWall && Math.Abs(piece.Offset.x + 2.95f) < 0.02f &&
                piece.Offset.y < Floor + 0.2f);
            var doorway = new List<BuildingPiece>();
            ClearPortal(doorway, 2, Floor, 0f);
            RotateAppend(p, doorway, -2.95f, 0f, 0f, -90f);

            var annex = new List<BuildingPiece>();
            foreach (float z in new[] { -1.5f, 1.5f }) annex.Add(StoneFloor(0f, Floor, z, 1.001f));
            ReplaceShell(annex, 0f, 0f, Floor, 1, 2, 1.45f, 2.95f, 1.45f, 2.95f,
                0.58f, 3, 0f, 1, true, 28f);
            // The tower's doorway is the shared wall. Do not put the annex wall across it.
            annex.RemoveAll(piece => piece.PrefabHash == BrickWall && Math.Abs(piece.Offset.x - 1.45f) < 0.02f);
            annex.Add(Table(0f, Floor, -1.6f, 90f));
            annex.Add(Decor(ShortShelf, -0.75f, Floor, 1.7f, 90f));
            annex.Add(Decor(RedwoodCrate, -0.7f, Floor + 0.04f, -2.15f, 0f, 0.75f));
            annex.Add(Decor(CeilingLantern, 0f, 3.65f, 0f));
            Translate(p, annex, -4.45f, 0f, 0f);

            // Four real wooden deck sails around a solid masonry hub. They are a static architectural windmill.
            const float hubY = 8.65f;
            const float front = 4.0f;
            p.Add(StoneWall(0f, hubY, 3.66f, 0.50f, 0f));
            p.Add(StoneWall(0f, hubY, front, 0.36f, 0f));
            const float sailScale = 0.82f;
            const float radius = 2.04f;
            foreach (float angle in new[] { 35f, 125f, 215f, 305f })
            {
                float radians = angle * (float)Math.PI / 180f;
                float cosine = (float)Math.Cos(radians);
                float sine = (float)Math.Sin(radians);
                // Rotate the native horizontal deck upright so its planks face the village.
                float centerX = radius * cosine;
                float centerY = hubY + radius * sine;
                float pivotX = sailScale * (1.95f * cosine + 1.015f * sine);
                float pivotY = sailScale * (1.95f * sine - 1.015f * cosine);
                p.Add(new BuildingPiece(WoodenDeck, "Ground", new Vector3(centerX - pivotX,
                    centerY - pivotY, front - sailScale), sailScale, pitch: 90f, roll: angle));
            }

            p.Add(Stairs(0f, 0f, 5.15f, 1f));
            p.Add(Table(1.65f, Floor, -1.8f, 90f));
            p.Add(Decor(WoodenBarrel, 1.95f, Floor + 0.53f, 1.75f));
            p.Add(Decor(Bookshelf, -0.85f, Floor, -2.05f));
            p.Add(Decor(CeilingLantern, 0.4f, 4.3f, -0.8f));
            // The mill's interior loft ceiling supplies a real beam above the workroom lamp.
            p.Add(WoodDeck(0f, 4.1f, -1.35f, 1.25f, WoodenDeck));
            StaggerFloorSeams(p);
            return new BuildingDesign("windmill", "Township", "Tall four-sail windmill, enclosed mill room and connected packing annex", p,
                6.75f, 4.75f, 13.4f, 1.35f, 1.4f, revision: 1);
        }

        private static BuildingDesign Hillhouse()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 3, 2, 3f, 1.001f, Floor);
            ReplaceShell(p, 0f, 0f, Floor, 3, 2, 4.45f, 2.95f, 4.45f, 2.95f,
                0.95f, 3, 90f, 1, true, 32f);

            // A front living room and two connected rear rooms. The large central doorway leaves sightlines open.
            InteriorDivider(p, Floor, 0f, -4.35f, 4.35f, new[] { 0f }, 1.8f);
            PartitionSegment(p, 0f, -2f, 1.8f, Floor, 90f);
            p.Add(WoodDeck(0f, Floor, 3.75f, 1f, WoodenDeck));
            p.Add(Stairs(0f, 0f, 6.8f, 1f));
            Chimney(p, -4.52f, -1.8f, 5, 90f);
            p.Add(Table(-2.6f, Floor, 1.55f));
            p.Add(Bench(-2.6f, Floor, 0.4f));
            p.Add(Decor(Bookshelf, 2.6f, Floor, -2.05f));
            p.Add(Decor(ShortShelf, -2.7f, Floor, -2.22f));
            p.Add(Table(2.5f, Floor, -1.15f, 90f));
            p.Add(Decor(RedwoodCrate, -3.15f, Floor + 0.04f, -1.3f, 90f, 0.8f));
            p.Add(Decor(CeilingLantern, -2.45f, 4.0f, 1.1f));
            p.Add(Decor(CeilingLantern, -2.3f, 3.9f, -1.45f));
            p.Add(Decor(CeilingLantern, 2.25f, 3.9f, -1.4f));
            StaggerFloorSeams(p);
            return new BuildingDesign("hillhouse", "Township", "Steep-roofed raised village cottage with separate rear rooms, entrance veranda and masonry chimney", p,
                6f, 3.75f, 7.1f, 3.35f, 2.15f, revision: 1);
        }

        private static BuildingDesign RiversideInn()
        {
            var p = new List<BuildingPiece>();
            FloorGrid(p, 4, 3, 3f, 1.001f, Floor);
            ReplaceShell(p, 0f, 0f, Floor, 4, 3, 5.95f, 4.45f, 5.95f, 4.45f,
                1.5f, 2, 90f, 1, true, 35f);

            // Open common hall at the front, with two private rooms behind separate wide doorways.
            InteriorDivider(p, Floor, -0.45f, -5.85f, 5.85f, new[] { -3.1f, 3.1f }, 1.8f);
            PartitionSegment(p, 0f, -2.43f, 3.95f, Floor, 90f);
            Porch(p, 4.35f, Floor);
            Chimney(p, -5.98f, -2.35f, 6, 90f);
            foreach (float x in new[] { -3.4f, 3.4f })
            {
                p.Add(Table(x, Floor, 1.8f, 90f));
                p.Add(Bench(x - 1.1f, Floor, 1.8f, 90f));
                p.Add(Bench(x + 1.1f, Floor, 1.8f, 90f));
                p.Add(Table(x, Floor, -2.45f));
                p.Add(Decor(Bookshelf, x, Floor, -3.6f));
                p.Add(Decor(WoodenBarrel, x + 0.9f, Floor + 0.53f, -2.9f));
                p.Add(Decor(CeilingLantern, x, 4.4f, 1.65f));
                p.Add(Decor(CeilingLantern, x, 4.2f, -2.4f));
            }
            StaggerFloorSeams(p);
            return new BuildingDesign("riversideinn", "Township", "Enclosed inn with an open social hall, two private guest rooms, long porch and chimney", p,
                7f, 5.25f, 8.3f, 5.25f, 4.5f, revision: 1, entranceHeight: 5f);
        }

        private static BuildingDesign Workshop()
        {
            var p = new List<BuildingPiece>();
            const float floor = 0.08f;
            FloorGrid(p, 3, 2, 3f, 1.001f, floor);
            ReplaceShell(p, 0f, 0f, floor, 3, 2, 4.45f, 2.95f, 4.45f, 2.95f,
                0.95f, 3, 90f, 1, true, 33f);
            InteriorDivider(p, floor, -0.65f, -4.35f, 4.35f, new[] { 0f }, 2.05f);
            Chimney(p, 4.52f, -1.75f, 5, -90f);
            // Open-front covered work apron, with the enclosed material room at the rear.
            p.Add(WoodDeck(0f, 3.0f, 3.55f, 1.25f, WoodenDeck));
            foreach (float x in new[] { -1.75f, 1.75f })
                p.Add(new BuildingPiece(TimberSupports, "Wall", new Vector3(x - 0.84f, floor, 3.2f), 0.81f));
            p.Add(Decor(Anvil, 2.6f, floor, 1.4f, 90f));
            p.Add(Table(-2.7f, floor, 0.85f, 90f));
            p.Add(Decor(ShortShelf, -3.4f, floor, -1.7f, 90f));
            p.Add(Decor(Bookshelf, 2.8f, floor, -2.05f));
            foreach (float x in new[] { -1.7f, 1.7f })
            {
                p.Add(Decor(RedwoodCrate, x, floor + 0.04f, -1.65f, 0f, 0.8f));
                p.Add(Decor(CeilingLantern, x, 3.2f, 1.3f));
            }
            p.Add(Decor(CeilingLantern, 0f, 3.15f, -1.8f));
            p.Add(Decor(CeilingLantern, 0f, 2.9f, 3.55f));
            StaggerFloorSeams(p);
            return new BuildingDesign("workshop", "Township", "Artisan smithy with enclosed workroom, separate storage, stone chimney and outdoor covered apron", p,
                6f, 3.75f, 6.5f, 1.9f, 2.7f, revision: 1);
        }

        private static BuildingDesign Towerhouse()
        {
            var p = new List<BuildingPiece>();
            // A lower gabled residence joins the taller study tower through a single shared doorway.
            var hall = new List<BuildingPiece>();
            FloorGrid(hall, 3, 2, 3f, 1.001f, Floor);
            ReplaceShell(hall, 0f, 0f, Floor, 3, 2, 4.45f, 2.95f, 4.45f, 2.95f,
                0.95f, 3, 90f, 1, true, 34f);
            hall.RemoveAll(piece => piece.PrefabHash == BrickWall && Math.Abs(piece.Offset.z + 2.95f) < 0.03f);
            // Only close the two exposed rear shoulders. The tower provides the rest of the shared wall.
            foreach (float x in new[] { -3.7f, 3.7f }) PartitionSegment(hall, x, -2.95f, 1.5f, Floor, 0f);
            hall.Add(Table(-2.6f, Floor, 0.65f, 90f));
            hall.Add(Bench(-3.75f, Floor, 0.65f, 90f));
            hall.Add(Bench(-1.45f, Floor, 0.65f, 90f));
            hall.Add(Decor(ShortShelf, 3.6f, Floor, -1.8f, -90f));
            hall.Add(Decor(CeilingLantern, -2.4f, 4.1f, 0.8f));
            hall.Add(Decor(CeilingLantern, 2.5f, 4.1f, 0.8f));
            Translate(p, hall, 0f, 0f, 3f);

            var tower = new List<BuildingPiece> { StoneFloor(0f, Floor, 0f, 2f) };
            ReplaceShell(tower, 0f, 0f, Floor, 2, 2, 2.95f, 2.95f, 2.95f, 2.95f,
                1.08f, 2, 0f, 2, true, 40f);
            tower.Add(Table(1.35f, Floor, -1.5f));
            tower.Add(Decor(Bookshelf, -1.5f, Floor, -2.05f));
            tower.Add(Decor(Lectern, 1.7f, Floor, 0f, -90f));
            tower.Add(Decor(CeilingLantern, 0f, 4.25f, -1.5f));
            tower.Add(WoodDeck(0f, 4.1f, -1.15f, 1.25f, WoodenDeck));
            Translate(p, tower, 0f, 0f, -3f);

            p.Add(WoodDeck(0f, Floor, 6.65f, 1f, WoodenDeck));
            p.Add(Stairs(0f, 0f, 9.8f, 1f));
            Chimney(p, 4.55f, 1.7f, 5, -90f);
            StaggerFloorSeams(p);
            return new BuildingDesign("towerhouse", "Township", "Tall timber-framed study tower attached to a furnished residence and covered entry", p,
                6f, 7.25f, 10.2f, 2.8f, 2.2f, revision: 1);
        }

        private static void RotateAppend(List<BuildingPiece> destination, List<BuildingPiece> source,
            float x, float y, float z, float yaw)
        {
            foreach (BuildingPiece piece in source)
            {
                Vector3 offset = Turn(piece.Offset.x, piece.Offset.y, piece.Offset.z, yaw);
                destination.Add(new BuildingPiece(piece.PrefabHash, piece.CollisionLayer,
                    new Vector3(offset.x + x, offset.y + y, offset.z + z), piece.Scale,
                    piece.Yaw + yaw, piece.Pitch, piece.Roll, piece.Decoration, piece.Disabled));
            }
        }

        private static void InteriorDivider(List<BuildingPiece> p, float floor, float z, float left, float right,
            float[] doors, float opening)
        {
            float start = left;
            foreach (float center in doors)
            {
                float end = center - opening / 2f;
                PartitionSegment(p, (start + end) / 2f, z, end - start, floor, 0f);
                // Lintels sit above the 2.15m passage, leaving the opening clear of native wall collision.
                int count = (int)Math.Ceiling(opening / 0.6f);
                float width = opening / count;
                for (int i = 0; i < count; i++)
                    p.Add(Wall(center + (i - (count - 1) / 2f) * width, floor + 2.15f, z, width / 3.08f));
                start = center + opening / 2f;
            }
            PartitionSegment(p, (start + right) / 2f, z, right - start, floor, 0f);
        }

        private static void PartitionSegment(List<BuildingPiece> p, float x, float z, float length, float floor, float yaw)
        {
            if (length <= 0.05f) return;
            int columns = (int)Math.Ceiling(length / 2.7f);
            float width = length / columns;
            float scale = width / 3.08f;
            float height = scale * WallHeight;
            for (int column = 0; column < columns; column++)
            {
                float along = (column - (columns - 1) / 2f) * width;
                Vector3 position = Turn(along, 0f, 0f, yaw);
                float bottom = floor;
                while (bottom - floor + height <= WallHeight + 0.03f)
                {
                    p.Add(Wall(x + position.x, bottom, z + position.z, scale, yaw));
                    bottom += height;
                }
                float remaining = floor + WallHeight - bottom;
                if (remaining < 0.20f) continue;
                int caps = (int)Math.Ceiling(height / remaining);
                if (caps > 5) continue;
                for (int cap = 0; cap < caps; cap++)
                {
                    float offset = along + (cap - (caps - 1) / 2f) * width / caps;
                    Vector3 pos = Turn(offset, 0f, 0f, yaw);
                    p.Add(Wall(x + pos.x, bottom, z + pos.z, scale / caps, yaw));
                }
            }
        }

        private static void Chimney(List<BuildingPiece> p, float x, float z, int courses, float yaw)
        {
            // Native masonry panels form a narrow, ground-supported chimney silhouette with a stone cap.
            const float scale = 0.38f;
            const float height = 3.02f * scale;
            for (int level = 0; level < courses; level++)
                p.Add(StoneWall(x, (level + 0.5f) * height, z, scale, yaw));
            p.Add(StoneFloor(x, courses * height + 0.10f, z, 0.43f));
        }
    }
}
