using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static partial class BuildingBlueprints
    {
        private const float WallHeight = 2.69f;
        private const float RoofAngle = 20f;

        // Keep the older layouts available for saved placements. These revisions correct the
        // current roleplay designs without moving previously saved buildings into their neighbors.
        private static BuildingDesign Refine(BuildingDesign original)
        {
            var pieces = original.Pieces.ToList();
            float halfWidth = original.Site[0].HalfExtents.x;
            float halfDepth = original.Site[0].HalfExtents.z;
            float height = original.Site[0].Center.y + original.Site[0].HalfExtents.y;
            float approach = original.Site.Length > 1 ? original.Site[1].HalfExtents.z * 2f : 0f;
            float approachWidth = original.Site.Length > 1 ? original.Site[1].HalfExtents.x : 0f;
            float approachHeight = original.Site.Length > 1 ? original.Site[1].Center.y + original.Site[1].HalfExtents.y : 0f;

            switch (original.Id)
            {
                case "cottage":
                    ReplaceShell(pieces, 0f, 0f, Floor, 3, 3, 4.25f, 4.25f, 4.45f, 4.45f, 1.25f, 2, 0f, 1, true);
                    FaceShelves(pieces, 0f, 0f, 4.45f, 4.45f);
                    Move(pieces, piece => piece.PrefabHash == PlacedTable && piece.Offset.x > 0f, 0f, 0f, 0.6f);
                    SpreadDiningBenches(pieces, -2.6f, 0.25f);
                    ReplaceEntranceStairs(pieces, 6.4f, false);
                    break;
                case "manor":
                    ReplaceShell(pieces, 0f, 0f, Floor, 4, 4, 5.75f, 5.75f, 5.95f, 5.95f, 1.68f, 2, 0f, 1, true);
                    MoveManorShelvesToSolidBays(pieces);
                    FaceShelves(pieces, 0f, 0f, 5.95f, 5.95f);
                    SpreadDiningBenches(pieces, -2.7f, 0.24f);
                    Move(pieces, piece => piece.PrefabHash == Lectern, -0.35f, 0f, 0f);
                    ReplaceEntranceStairs(pieces, 11.56f, true);
                    break;
                case "castle":
                    RefineCastle(pieces);
                    break;
                case "watchtower":
                    RefineWatchtower(pieces);
                    approach += 1.8f;
                    break;
                case "tavern":
                    ReplaceShell(pieces, 0f, 0f, Floor, 4, 3, 5.75f, 4.25f, 5.95f, 4.45f, 1.25f, 3, 90f, 1, true);
                    FaceShelves(pieces, 0f, 0f, 5.95f, 4.45f);
                    RefineTavernFurniture(pieces);
                    ReplaceEntranceStairs(pieces, 10.06f, true);
                    break;
                case "market":
                    RefineMarket(pieces);
                    ReplaceEntranceStairs(pieces, 6.1f, false);
                    break;
                case "townhall":
                    ReplaceShell(pieces, 0f, 0f, Floor, 6, 4, 8.75f, 5.75f, 8.95f, 5.95f, 1.68f, 3, 90f, 2, true);
                    FaceShelves(pieces, 0f, 0f, 8.95f, 5.95f);
                    ReplaceEntranceStairs(pieces, 11.56f, true);
                    // The dais keeps its own short stair; it is separate from the exterior approach.
                    pieces.RemoveAll(piece => piece.PrefabHash == WoodenStairs && piece.Offset.z < 0f);
                    foreach (float x in new[] { -0.52f, 0.52f }) pieces.Add(Stairs(x, Floor, -1.7f, 0.5f));
                    height += 0.35f;
                    break;
            }

            StaggerFloorSeams(pieces);
            // Keep decoration spawning after the building's structure and walkable approaches.
            pieces = pieces.Where(piece => !piece.Decoration).Concat(pieces.Where(piece => piece.Decoration)).ToList();
            return new BuildingDesign(original.Id, original.Category, original.Description, pieces,
                halfWidth + 0.20f, halfDepth + 0.20f, height, approach, approachWidth, revision: 3, entranceHeight: approachHeight);
        }

        private static void ReplaceShell(List<BuildingPiece> p, float centerX, float centerZ, float floor,
            int widthBays, int depthBays, float oldHalfWidth, float oldHalfDepth, float halfWidth, float halfDepth,
            float roofScale, int roofRows, float roofYaw, int stories, bool windows, float roofSlope = RoofAngle)
        {
            p.RemoveAll(piece => !piece.Decoration && (piece.PrefabHash == WoodenPlatform && Math.Abs(piece.Roll) > 1f ||
                piece.PrefabHash == BrickWall &&
                ((Math.Abs(Math.Abs(piece.Offset.x - centerX) - oldHalfWidth) < 0.06f && Math.Abs(piece.Offset.z - centerZ) <= oldHalfDepth + 0.4f) ||
                 (Math.Abs(Math.Abs(piece.Offset.z - centerZ) - oldHalfDepth) < 0.06f && Math.Abs(piece.Offset.x - centerX) <= oldHalfWidth + 0.4f))));

            var shell = new List<BuildingPiece>();
            for (int story = 0; story < stories; story++)
            {
                float y = floor + story * WallHeight;
                SolidRow(shell, widthBays, y, -halfDepth);
                if (story == 0) ClearPortal(shell, widthBays, y, halfDepth);
                else SolidRow(shell, widthBays, y, halfDepth);
                foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < depthBays; i++)
                {
                    float z = (i - (depthBays - 1) / 2f) * 3.025f;
                    float x = side * halfWidth;
                    if (windows && i > 0 && i < depthBays - 1)
                    {
                        foreach (float offset in new[] { -1f, 0f, 1f })
                        {
                            // Both sill and lintel sit below the common top of the main wall.
                            shell.Add(Wall(x, y, z + offset, 1f / 3f, side * 90f));
                            shell.Add(Wall(x, y + WallHeight * 2f / 3f, z + offset, 1f / 3f, side * 90f));
                        }
                    }
                    else shell.Add(Wall(x, y, z, 1f, side * 90f));
                }
            }

            float wallTop = floor + stories * WallHeight;
            float acrossWall = roofYaw == 0f ? halfWidth : halfDepth;
            float endWall = roofYaw == 0f ? halfDepth : halfWidth;
            float eave = RoofEaveForWall(wallTop, acrossWall, roofScale, roofSlope);
            FittedRoof(shell, roofScale, roofRows, eave, roofYaw, roofSlope);
            ClosedGables(shell, acrossWall, endWall, wallTop, roofScale, eave, roofYaw, roofSlope);
            Translate(p, shell, centerX, 0f, centerZ);
            LowerLanterns(p, centerX, centerZ, roofScale, roofRows, eave, roofYaw);
        }

        private static void SolidRow(List<BuildingPiece> p, int count, float floor, float z)
        {
            // A 25mm gap in the 3m collider span avoids coincident decorative timber ends.
            for (int i = 0; i < count; i++) p.Add(Wall((i - (count - 1) / 2f) * 3.025f, floor, z, 1f));
        }

        private static void ClearPortal(List<BuildingPiece> p, int count, float floor, float z)
        {
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * 3.025f;
                if (Math.Abs(x) > 1.53f) p.Add(Wall(x, floor, z, 1f));
            }
            if (count % 2 == 0)
            {
                foreach (float x in new[] { -2.25f, 2.25f })
                {
                    p.Add(Wall(x, floor, z, 0.5f));
                    p.Add(Wall(x, floor + WallHeight / 2f, z, 0.5f));
                }
            }
            else
            {
                // Four short pieces per jamb: the opening is 1.8m wide and 2.15m tall.
                foreach (float x in new[] { -1.2f, 1.2f })
                for (int level = 0; level < 4; level++) p.Add(Wall(x, floor + level * WallHeight / 5f, z, 0.2f));
            }
            for (int i = -2; i <= 2; i++) p.Add(Wall(i * 0.6f, floor + WallHeight * 4f / 5f, z, 0.2f));
        }

        private static float RoofHalfSpan(float scale, float slope = RoofAngle) => (3.96f * scale * (float)Math.Cos(slope * Math.PI / 180) - 0.01f);

        private static float RoofEaveForWall(float wallTop, float acrossWall, float scale, float slope = RoofAngle)
        {
            float radians = slope * (float)Math.PI / 180f;
            return wallTop + 0.25f * scale * (float)Math.Cos(radians) -
                (RoofHalfSpan(scale, slope) - acrossWall) * (float)Math.Tan(radians) + 0.025f;
        }

        private static float RoofUnderside(float cross, float scale, float eave, float slope = RoofAngle)
        {
            float radians = slope * (float)Math.PI / 180f;
            return eave + (RoofHalfSpan(scale, slope) - Math.Abs(cross)) * (float)Math.Tan(radians) -
                0.25f * scale * (float)Math.Cos(radians);
        }

        private static void FittedRoof(List<BuildingPiece> p, float scale, int rows, float eave, float yaw, float slope = RoofAngle)
        {
            // The visible deck is 3.96 x 4.00m, slightly larger than its Ground collider.
            // Use its actual mesh dimensions instead of overlapping the smaller collider bounds.
            float radians = slope * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            float sideCenter = RoofHalfSpan(scale, slope) / 2f;
            float centerY = eave + sideCenter * sine / cosine;
            float spacing = 4f * scale - 0.005f;
            foreach (int side in new[] { -1, 1 })
            for (int row = 0; row < rows; row++)
            {
                float roll = -side * slope;
                float signedSine = -side * sine;
                float anchorX = scale * (2.04f * cosine - 0.98f * signedSine);
                float anchorY = scale * (2.04f * signedSine + 0.98f * cosine);
                float x = side * sideCenter - anchorX;
                float z = (row - (rows - 1) / 2f) * spacing - 1.985f * scale;
                Vector3 offset = Turn(x, centerY - anchorY + (row % 2) * 0.004f, z, yaw);
                p.Add(new BuildingPiece(WoodenPlatform, "Ground", offset, scale, yaw: yaw, roll: roll));
            }
        }

        private static void ClosedGables(List<BuildingPiece> p, float acrossWall, float endWall, float wallTop, float roofScale, float eave, float roofYaw, float slope = RoofAngle)
        {
            // Each column stops at the lowest roof point over its width. Use smaller caps to
            // follow the pitch and keep every panel underneath the visible roof surface.
            int columns = (int)Math.Ceiling(acrossWall * 2f / 1.45f);
            float width = acrossWall * 2f / columns;
            float course = width / 3.08f * WallHeight;
            foreach (int end in new[] { -1, 1 })
            for (int column = 0; column < columns; column++)
            {
                float x = -acrossWall + (column + 0.5f) * width;
                float ceiling = RoofUnderside(Math.Abs(x) + width / 2f, roofScale, eave, slope) + 0.035f;
                float bottom = wallTop - 0.015f;
                while (ceiling - bottom >= course - 0.001f)
                {
                    GablePanel(p, x, bottom, end * (endWall - 0.012f), width, roofYaw, end);
                    bottom += course;
                }
                float remainder = ceiling - bottom;
                if (remainder < 0.20f) continue;
                int caps = (int)Math.Ceiling(course / remainder);
                if (caps > 5) continue;
                float capWidth = width / caps;
                for (int cap = 0; cap < caps; cap++)
                    GablePanel(p, x + (cap - (caps - 1) / 2f) * capWidth, bottom,
                        end * (endWall - 0.012f), capWidth, roofYaw, end);
            }
        }

        private static void GablePanel(List<BuildingPiece> p, float x, float y, float z, float width, float roofYaw, int end)
        {
            Vector3 position = Turn(x, y, z, roofYaw);
            float wallYaw = roofYaw == 0f ? 0f : end > 0 ? roofYaw : roofYaw + 180f;
            p.Add(new BuildingPiece(BrickWall, "Wall", position, width / 3.08f, yaw: wallYaw));
        }

        private static Vector3 Turn(float x, float y, float z, float yaw)
        {
            float radians = yaw * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            return new Vector3(x * cosine + z * sine, y, -x * sine + z * cosine);
        }

        private static void LowerLanterns(List<BuildingPiece> p, float centerX, float centerZ, float scale, int rows, float eave, float yaw)
        {
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash != CeilingLantern) continue;
                Vector3 local = Turn(piece.Offset.x - centerX, piece.Offset.y, piece.Offset.z - centerZ, -yaw);
                if (Math.Abs(local.x) >= RoofHalfSpan(scale) || Math.Abs(local.z) >= 2f * scale * rows) continue;
                float maximum = RoofUnderside(local.x, scale, eave) - 0.08f;
                if (piece.Offset.y > maximum) p[i] = Copy(piece, new Vector3(piece.Offset.x, maximum, piece.Offset.z));
            }
        }

        private static void FaceShelves(List<BuildingPiece> p, float centerX, float centerZ, float halfWidth, float halfDepth, bool rearOnly = false)
        {
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash != Bookshelf && piece.PrefabHash != WallShelf && piece.PrefabHash != ShortShelf) continue;

                // Actual Bookshelf backboard occupies local -Z, and its docks open toward +Z.
                // Front-support geometry in the short shelf follows the same convention.
                // Keep the complete back panel outside the wall collider; wall shelves mount higher on the wall face.
                float offset = piece.PrefabHash == Bookshelf ? 0.90f : piece.PrefabHash == ShortShelf ? 0.68f : 0.53f;
                float x = piece.Offset.x - centerX;
                float z = piece.Offset.z - centerZ;
                bool againstSide = !rearOnly && halfWidth - Math.Abs(x) < halfDepth - Math.Abs(z);
                float yaw;
                if (againstSide)
                {
                    yaw = x < 0f ? 90f : -90f;
                    x = Math.Sign(x) * (halfWidth - offset);
                }
                else
                {
                    yaw = z <= 0f || rearOnly ? 0f : 180f;
                    z = (yaw == 0f ? -1f : 1f) * (halfDepth - offset);
                }
                p[i] = Copy(piece, new Vector3(centerX + x, piece.Offset.y, centerZ + z), yaw: yaw);
            }
        }

        private static void MoveManorShelvesToSolidBays(List<BuildingPiece> p)
        {
            float[] bays = { -5.05f, -3.65f, 3.65f, 5.05f };
            int next = 0;
            for (int i = 0; i < p.Count; i++)
                if (p[i].PrefabHash == WallShelf && next < bays.Length)
                    p[i] = Copy(p[i], new Vector3(p[i].Offset.x, p[i].Offset.y, bays[next++]));
        }

        private static void SpreadDiningBenches(List<BuildingPiece> p, float centerX, float clearance)
        {
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash != WoodenDeck || !piece.Decoration) continue;
                float benchCenter = piece.Offset.x + 1.015f * piece.Scale;
                p[i] = Copy(piece, piece.Offset + new Vector3(Math.Sign(benchCenter - centerX) * clearance, 0f, 0f));
            }
        }

        private static void ReplaceEntranceStairs(List<BuildingPiece> p, float frontZ, bool doubleStairs)
        {
            p.RemoveAll(piece => piece.PrefabHash == WoodenStairs && piece.Offset.z > 3f);
            if (doubleStairs)
            {
                p.Add(Stairs(-1.01f, 0f, frontZ, 1f));
                p.Add(Stairs(1.01f, 0f, frontZ, 1f));
            }
            else p.Add(Stairs(0f, 0f, frontZ, 1f));
        }

        private static void RefineCastle(List<BuildingPiece> p)
        {
            // The keep sits flush with the existing courtyard. Remove the small, awkward stair flights.
            p.RemoveAll(piece => piece.PrefabHash == WoodenStairs ||
                piece.PrefabHash == StonePlatform && piece.Pitch == -90f && Math.Abs(piece.Offset.y - 0.58f) < 0.01f);
            Move(p, piece => piece.Decoration && Math.Abs(piece.Offset.x) < 4.5f && piece.Offset.z > -6.1f && piece.Offset.z < 0.4f, 0f, -0.52f, 0f);
            ReplaceShell(p, 0f, -2.8f, 0.06f, 3, 2, 4.25f, 2.8f, 4.45f, 2.95f, 0.85f, 3, 90f, 1, false);

            var keepShelves = p.Where(piece => piece.PrefabHash == Bookshelf).ToList();
            p.RemoveAll(piece => piece.PrefabHash == Bookshelf);
            FaceShelves(keepShelves, 0f, -2.8f, 4.45f, 2.95f);
            p.AddRange(keepShelves);
            Move(p, piece => piece.Decoration && piece.PrefabHash == WoodenDeck && Math.Abs(piece.Offset.x) < 4.5f && piece.Offset.z < 0.4f,
                0f, 0f, 1.35f);

            // Separate the native brick interior surface from the stone exterior to avoid coplanar flashing.
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash == BrickWall && piece.Offset.y < 0.1f &&
                    (Math.Abs(piece.Offset.x) > 7.5f || Math.Abs(piece.Offset.z) > 7.5f))
                    p[i] = Copy(piece, piece.Offset + Turn(0f, 0f, 0.14f, piece.Yaw));
            }
        }

        private static void RefineWatchtower(List<BuildingPiece> p)
        {
            FaceShelves(p, 0f, 0f, 2.8f, 2.8f);
            // Widen the guardroom side entry and clear the lip at the observation-deck landing.
            p.RemoveAll(piece => piece.PrefabHash == BrickWall && Math.Abs(piece.Offset.x + 2.8f) < 0.01f && piece.Offset.y < 2.6f);
            foreach (int side in new[] { -1, 1 })
            {
                p.Add(Wall(-2.8f, 0.08f, side * 1.95f, 0.7f, -90f));
                foreach (float offset in new[] { -0.7f, 0f, 0.7f }) p.Add(Wall(-2.8f, 1.96f, side * 1.95f + offset, 0.7f / 3f, -90f));
            }
            foreach (float z in new[] { -0.6f, 0f, 0.6f }) p.Add(Wall(-2.8f, 2.13f, z, 0.2f, -90f));
            Move(p, piece => piece.PrefabHash == BrickWall && Math.Abs(piece.Offset.z - 2.8f) < 0.01f && piece.Offset.y > 2.0f, 0f, -0.12f, 0.015f);

            p.RemoveAll(piece => piece.PrefabHash == WoodenStairs);
            const float scale = 1.63f;
            const float rise = 1.07f * scale;
            const float first = 3.17f + 2.26f * scale;
            const float flightSpacing = 2.62f * scale;
            for (int level = 2; level >= 0; level--)
            {
                float start = first + (2 - level) * flightSpacing;
                p.Add(Stairs(0f, level * rise, start, scale));
                if (level > 0)
                {
                    float upperLow = start - 0.12f * scale;
                    float lowerHigh = start + flightSpacing - 2.26f * scale;
                    p.Add(WoodDeck(0f, level * rise - 0.008f, (upperLow + lowerHigh) / 2f, 0.7f, WoodenDeck));
                }
            }
        }

        private static void RefineTavernFurniture(List<BuildingPiece> p)
        {
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash == PlacedTable && piece.Yaw == 0f)
                    p[i] = Copy(piece, piece.Offset + new Vector3(0f, 0f, 0.6f));
                else if (piece.PrefabHash == PlacedTable && piece.Yaw == 90f)
                {
                    float x = piece.Offset.x + 0.5f;
                    float z = piece.Offset.z < 1.5f ? 0.6f : 2.9f;
                    const float scale = 0.85f;
                    p[i] = Copy(piece, new Vector3(x - 0.5f * scale, Floor + 0.59f * scale, z), scale: scale);
                }
                else if (piece.PrefabHash == WoodenDeck && piece.Decoration && piece.Yaw == 90f)
                {
                    float x = piece.Offset.x + 1.015f * piece.Scale;
                    float center = x < 0f ? -3.3f : 3.3f;
                    float z = piece.Offset.z - 1.95f * piece.Scale < 1.5f ? 0.6f : 2.9f;
                    const float scale = 0.42f;
                    float newX = center + Math.Sign(x - center) * 1.15f;
                    p[i] = Copy(piece, new Vector3(newX - 1.015f * scale, Floor, z + 1.95f * scale), scale: scale);
                }
                else if (piece.PrefabHash == WoodenBarrel)
                    p[i] = Copy(piece, new Vector3(piece.Offset.x, piece.Offset.y, -3.8f));
            }
        }

        private static void RefineMarket(List<BuildingPiece> p)
        {
            p.RemoveAll(piece => piece.PrefabHash == WoodenPlatform && Math.Abs(piece.Roll) > 1f);
            FittedRoof(p, 1.11f, 3, 4.05f, 90f);
            ClosedGables(p, 4.05f, 6f, 4.15f, 1.11f, 4.05f, 90f);
            LowerLanterns(p, 0f, 0f, 1.11f, 3, 4.05f, 90f);
            FaceShelves(p, 0f, 0f, 6f, 3.8f, rearOnly: true);
            for (int i = 0; i < p.Count; i++)
            {
                BuildingPiece piece = p[i];
                if (piece.PrefabHash != RedwoodCrate) continue;
                // Leave the approach from every merchant counter to its shelf unobstructed.
                p[i] = Copy(piece, new Vector3(piece.Offset.x + 0.42f, piece.Offset.y, -2.4f), scale: 0.62f);
            }
        }

        private static void StaggerFloorSeams(List<BuildingPiece> p)
        {
            // Neighboring floor meshes have slightly wider decorative borders than their walking surfaces.
            // A 12mm height difference at alternating seams prevents coplanar flicker without a meaningful step.
            var groups = Enumerable.Range(0, p.Count).Where(i => !p[i].Decoration && p[i].Offset.y < 2f &&
                (p[i].PrefabHash == StonePlatform && p[i].Pitch == -90f || p[i].PrefabHash == WoodenPlatform && p[i].Roll == 0f))
                .GroupBy(i => new { p[i].PrefabHash, p[i].Scale, Height = Math.Round(p[i].Offset.y, 2) });
            foreach (var group in groups)
            {
                var xs = group.Select(i => Math.Round(p[i].Offset.x, 2)).Distinct().OrderBy(x => x).ToList();
                var zs = group.Select(i => Math.Round(p[i].Offset.z, 2)).Distinct().OrderBy(z => z).ToList();
                foreach (int i in group)
                {
                    BuildingPiece piece = p[i];
                    if ((xs.IndexOf(Math.Round(piece.Offset.x, 2)) + zs.IndexOf(Math.Round(piece.Offset.z, 2))) % 2 != 0)
                        p[i] = Copy(piece, piece.Offset + new Vector3(0f, 0.012f, 0f));
                }
            }
        }

        private static void Move(List<BuildingPiece> p, Func<BuildingPiece, bool> match, float x, float y, float z)
        {
            for (int i = 0; i < p.Count; i++) if (match(p[i])) p[i] = Copy(p[i], p[i].Offset + new Vector3(x, y, z));
        }

        private static BuildingPiece Copy(BuildingPiece piece, Vector3 offset, float? yaw = null, float? scale = null) =>
            new BuildingPiece(piece.PrefabHash, piece.CollisionLayer, offset, scale ?? piece.Scale,
                yaw ?? piece.Yaw, piece.Pitch, piece.Roll, piece.Decoration, piece.Disabled);
    }
}
