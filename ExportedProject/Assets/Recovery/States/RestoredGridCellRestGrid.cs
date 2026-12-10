using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Utils;
using UnityEngine;
using GCR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // GridManager.Grid position searches: line walk, treasure spawn cells, empty cells around a position and
    // positions on the same pathing island (ISIL Core/Grids/GridManager_NestedType_Grid.txt).
    // 0x1805A68A0 = Mathf.FloorToInt, 0x1805BFD50 = Mathf.RoundToInt, 0x18076EF00 = Mathf.Abs(int),
    // 0x180571BB0 = floorf, 0x180018A00 = Grid2D<GridCell>.TryGetCellAtCoord(Vector2Int, out GridCell).
    public static class RestoredGridCellRestGrid {
        const string GRID = "Core.Grids.GridManager/Grid";

        [Restores(GRID, "SetDefaultValues")]
        public static void SetDefaultValues(GridManager.Grid self) { }

        // ================================================================ shared inlined pieces

        // GridHelper.WorldToGridCoordinates without clamping, inlined natively: false when off the grid.
        static bool TryGetCoords(GridManager.Grid a_grid, Vector3 a_world, out int a_x, out int a_z) {
            a_x = Mathf.FloorToInt(a_world.x);
            a_z = Mathf.FloorToInt(a_world.z);
            return a_x >= 0 && a_x < a_grid.Width && a_z >= 0 && a_z < a_grid.Height;
        }

        // One step of the square spiral every search below walks: +x, +y, -x, -y with a growing ring. The centre
        // cell itself is never visited.
        static void SpiralStep(ref int a_dir, ref int a_dx, ref int a_dy, ref int a_ring) {
            switch (a_dir) {
                case 0:
                    a_dx++;
                    if (a_dx == a_ring) a_dir = 1;
                    break;
                case 1:
                    a_dy++;
                    if (a_dy == a_ring) a_dir = 2;
                    break;
                case 2:
                    a_dx--;
                    if (-a_dx == a_ring) a_dir = 3;
                    break;
                case 3:
                    a_dy--;
                    if (-a_dy == a_ring) {
                        a_dir = 0;
                        a_ring++;
                    }
                    break;
            }
        }

        // TerrainType.IsWalkable(PathFilter.WALKABLE), inlined natively.
        static bool IsWalkable(TerrainType a_terrain) =>
            (a_terrain.m_category == TerrainType.ECategory.Land || a_terrain.m_category == TerrainType.ECategory.Road)
            && (a_terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;

        // ================================================================ line walk

        // Visits the cells on the straight line from start to destination (at most a_maxSteps steps past the start)
        // until a_cellOperation returns true.
        [Restores(GRID, "LineWalkSimple")]
        public static bool LineWalkSimple(GridManager.Grid self, Vector2Int a_startGridCoord, Vector2Int a_destGridCoord, int a_maxSteps,
            Func<GridManager.Grid, GridCell, int, bool> a_cellOperation) {
            int steps = Mathf.Max(Mathf.Abs(a_destGridCoord.x - a_startGridCoord.x), Mathf.Abs(a_destGridCoord.y - a_startGridCoord.y));
            if (a_maxSteps < steps) steps = a_maxSteps;
            float startX = a_startGridCoord.x;
            float startY = a_startGridCoord.y;
            float deltaX = a_destGridCoord.x - startX;
            float deltaY = a_destGridCoord.y - startY;
            for (int step = 0; step <= steps; step++) {
                float t = steps == 0 ? 0f : (float)step / steps;
                Vector2Int coord = new Vector2Int(Mathf.RoundToInt(deltaX * t + startX), Mathf.RoundToInt(deltaY * t + startY));
                if (!self.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                if (a_cellOperation(self, cell, step)) return true;
            }
            return false;
        }

        [Restores(GRID, "DiagonalDistance")]
        public static int DiagonalDistance(GridManager.Grid self, Vector2Int p0, Vector2Int p1) =>
            Mathf.Max(Mathf.Abs(p1.x - p0.x), Mathf.Abs(p1.y - p0.y));

        // ================================================================ cell searches around a position

        // Collects the indices of empty cells around a_pos (spiral, radius in cells) whose terrain is one of the given
        // types (any walkable terrain when the array is empty; nothing when it is null). Water cells only count
        // when a walkable cell touches them.
        [Restores(GRID, "TryGetTreasureSpawns")]
        public static void TryGetTreasureSpawns(GridManager.Grid self, GCR_LevelPosition a_pos, TerrainType[] a_specificTerrainTypes,
            int a_cellSearchRadius, ref List<int> a_cells) {
            if (!TryGetCoords(self, a_pos.WorldPosition, out int x, out int z)) return;
            int side = a_cellSearchRadius * 2 + 1;
            int total = side * side;
            int dx = 0, dy = 0, dir = 0, ring = 1;
            for (int i = 0; i < total; i++) {
                SpiralStep(ref dir, ref dx, ref dy, ref ring);
                if (!self.TryGetCellAtCoord(new Vector2Int(x + dx, z + dy), out GridCell cell)) continue;
                if (a_specificTerrainTypes == null) continue;
                if (a_specificTerrainTypes.Length == 0 && !IsWalkable(cell.Terrain)) continue;
                if (!cell.IsSpecificTerrainType(a_specificTerrainTypes)) continue;
                if (!cell.IsEmptyCell(true)) continue;
                if (cell.Terrain.m_category == TerrainType.ECategory.Water && !self.CellHasWalkableNeighbour(ref cell)) continue;
                a_cells.Add(cell.Index);
            }
        }

        [Restores(GRID, "CellHasWalkableNeighbour")]
        public static bool CellHasWalkableNeighbour(GridManager.Grid self, ref GridCell a_cell) {
            Vector2Int[] directions = GridHelper.Directions;
            for (int i = 0; i < directions.Length; i++) {
                Vector2Int direction = directions[i];
                Vector2Int coords = a_cell.Coordinates;
                if (!self.TryGetCellAtCoord(new Vector2Int(coords.x + direction.x, coords.y + direction.y), out GridCell cell)) continue;
                if (IsWalkable(cell.Terrain)) return true;
            }
            return false;
        }

        // Native stops at the first match: adds the nearest empty (zones ignored) cell NPCs may idle on and returns true.
        [Restores(GRID, "TryGetNearbyEmptyPositions")]
        public static bool TryGetNearbyEmptyPositions(GridManager.Grid self, GCR_LevelPosition a_pos, ref List<GCR_LevelPosition> a_positions,
            int a_cellSearchRadius) {
            if (!TryGetCoords(self, a_pos.WorldPosition, out int x, out int z)) return false;
            int side = a_cellSearchRadius * 2 + 1;
            int total = side * side;
            int dx = 0, dy = 0, dir = 0, ring = 1;
            for (int i = 0; i < total; i++) {
                SpiralStep(ref dir, ref dx, ref dy, ref ring);
                if (!self.TryGetCellAtCoord(new Vector2Int(x + dx, z + dy), out GridCell cell)) continue;
                if (!cell.IsEmptyCell(true)) continue;
                if (!cell.Terrain.m_NPCCanIdle) continue;
                a_positions.Add(new GCR_LevelPosition(cell.WorldPosition, GCR_LevelPosition.__f_m_level(ref a_pos)));
                return true;
            }
            return false;
        }

        [Restores(GRID, "TryGetNearestEmptyPos")]
        public static bool TryGetNearestEmptyPos(GridManager.Grid self, GCR_LevelPosition a_pos, out GCR_LevelPosition posOut, int a_cellSearchRadius,
            bool a_checkCanNpcIdle, bool a_ignoreZones) {
            posOut = a_pos;
            if (!TryGetCoords(self, a_pos.WorldPosition, out int x, out int z)) return false;
            int side = a_cellSearchRadius * 2 + 1;
            int total = side * side;
            int dx = 0, dy = 0, dir = 0, ring = 1;
            for (int i = 0; i < total; i++) {
                SpiralStep(ref dir, ref dx, ref dy, ref ring);
                if (!self.TryGetCellAtCoord(new Vector2Int(x + dx, z + dy), out GridCell cell)) continue;
                if (!cell.IsEmptyCell(a_ignoreZones)) continue;
                if (a_checkCanNpcIdle && !cell.Terrain.m_NPCCanIdle) continue;
                posOut.Set(cell.WorldPosition);
                return true;
            }
            return false;
        }

        // ================================================================ same pathing island

        // a_pos + a random offset (each axis in [min, max], rotated by a random angle), retried at 8 rotations of 45
        // degrees until the cell (clamped onto the grid) is the start cell or one on the same pathing island that
        // has no collision with it.
        [Restores(GRID, "GetRandomPosWithSamePathingIslandInRadius")]
        public static bool GetRandomPosWithSamePathingIslandInRadius(GridManager.Grid self, GCR_LevelPosition a_pos, float a_minRadius,
            float a_maxRadius, out GCR_LevelPosition a_posOut) {
            a_posOut = a_pos;
            Vector3 world = a_pos.WorldPosition;
            if (GridManager.Grid.__f_s_rando() == null) GridManager.Grid.__f_s_rando() = new Rando();
            float a = GridManager.Grid.__f_s_rando().NextFloat(a_minRadius, a_maxRadius);
            float b = GridManager.Grid.__f_s_rando().NextFloat(a_minRadius, a_maxRadius);
            if (!TryGetCoords(self, world, out int x, out int z)) return false;
            if (!GridHelper.GetIndexForCoordinates(x, z, self.Width, self.Height, self.TotalCells, out int index)) return false;
            PathNode startNode = PathGrid.__f_m_nodes(self.PathGrid)[index];
            float angle = GridManager.Grid.__f_s_rando().NextFloat(0f, 6.2831855f);
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            float offX = cos * a - b * sin;
            float offZ = b * cos + sin * a;
            for (int i = 0; i < 8; i++) {
                world = a_pos.WorldPosition;
                float px = offX + world.x;
                float pz = offZ + world.z;
                float py = world.y + 0f;
                int cx = Mathf.Clamp(Mathf.FloorToInt(px), 0, self.Width - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt(pz), 0, self.Height - 1);
                if (!GridHelper.GetIndexForCoordinates(self, new Vector2Int(cx, cz), out int cellIndex)) return false;
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[cellIndex];
                if (startNode == node || (startNode.PathIslandId == node.PathIslandId && !startNode.HasCollision(node))) {
                    a_posOut = new GCR_LevelPosition(new Vector3(px, py, pz), GCR_LevelPosition.__f_m_level(ref a_pos));
                    return true;
                }
                float stepCos = Mathf.Cos(0.7853982f);
                float stepSin = Mathf.Sin(0.7853982f);
                float newOffZ = offX * stepSin + offZ * stepCos;
                offX = offX * stepCos - offZ * stepSin;
                offZ = newOffZ;
            }
            return false;
        }

        // a_pos pushed along a_normal when that lands on the same pathing island without a collision between the two
        // nodes; a_posOut = a_pos otherwise. True whenever a_pos is on the grid. (Native repeats the same test eight
        // times: the offset never changes between iterations.)
        [Restores(GRID, "TryGetBestHitPos")]
        public static bool TryGetBestHitPos(GridManager.Grid self, GCR_LevelPosition a_pos, out GCR_LevelPosition a_posOut, Vector2 a_normal) {
            a_posOut = a_pos;
            if (!TryGetCoords(self, a_pos.WorldPosition, out int x, out int z)) return false;
            // PathGrid.GetNode(coord), inlined natively.
            PathGrid pathGrid = self.PathGrid;
            PathNode startNode = x >= 0 && x < pathGrid.Width && z < pathGrid.Height ? PathGrid.__f_m_nodes(pathGrid)[z * pathGrid.Width + x] : null;
            float bestDistSq = float.MinValue;
            for (int i = 0; i < 8; i++) {
                Vector3 world = a_pos.WorldPosition;
                float px = world.x + a_normal.x;
                float py = world.y + 0f;
                float pz = world.z + a_normal.y;
                if (!TryGetCoords(self, new Vector3(px, py, pz), out int cx, out int cz)) continue;
                if (!GridHelper.GetIndexForCoordinates(self, new Vector2Int(cx, cz), out int cellIndex)) continue;
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[cellIndex];
                if (startNode.PathIslandId != node.PathIslandId) continue;
                if (startNode.HasCollision(node)) continue;
                float distSq = a_normal.y * a_normal.y + a_normal.x * a_normal.x;
                if (!(distSq > bestDistSq)) continue;
                bestDistSq = distSq;
                a_posOut = new GCR_LevelPosition(new Vector3(px, py, pz), GCR_LevelPosition.__f_m_level(ref a_pos));
            }
            return true;
        }

        // First tries a_pos + a_normalizedDir when that is a neighbouring cell on the same pathing island (no
        // collision with the start node, a_ignoreActor not in it); otherwise the centre of the first such cell on the
        // spiral around a_pos.
        [Restores(GRID, "GetNearestPosWithSamePathingIsland")]
        public static bool GetNearestPosWithSamePathingIsland(GridManager.Grid self, GCR_LevelPosition a_pos, out GCR_LevelPosition a_posOut,
            Vector3 a_normalizedDir, int a_ignoreActor, int a_radius) {
            a_posOut = a_pos;
            Vector3 world = a_pos.WorldPosition;
            if (!TryGetCoords(self, world, out int x, out int z)) return false;
            if (!GridHelper.GetIndexForCoordinates(x, z, self.Width, self.Height, self.TotalCells, out int index)) return false;
            int islandId = PathGrid.__f_m_nodes(self.PathGrid)[index].PathIslandId;
            if (a_normalizedDir.x * a_normalizedDir.x + a_normalizedDir.y * a_normalizedDir.y + a_normalizedDir.z * a_normalizedDir.z > 0.001f) {
                float px = world.x + a_normalizedDir.x;
                float py = world.y + a_normalizedDir.y;
                float pz = world.z + a_normalizedDir.z;
                if (TryGetCoords(self, new Vector3(px, py, pz), out int cx, out int cz)
                    && Mathf.Abs(cx - x) <= 1 && Mathf.Abs(cz - z) <= 1
                    && self.TryGetCellAtCoord(new Vector2Int(cx, cz), out GridCell dirCell)) {
                    PathNode startNode = PathGrid.__f_m_nodes(self.PathGrid)[index];
                    PathNode dirNode = PathGrid.__f_m_nodes(self.PathGrid)[dirCell.Index];
                    if (dirNode.PathIslandId == islandId
                        && !(a_ignoreActor > 0 && dirCell.Actors.Contains(a_ignoreActor))
                        && !startNode.HasCollision(dirNode)) {
                        a_posOut.Set(new Vector3(px, py, pz));
                        return true;
                    }
                }
            }
            int side = a_radius * 2 + 1;
            int total = side * side;
            int dx = 0, dy = 0, dir = 0, ring = 1;
            for (int i = 0; i < total; i++) {
                SpiralStep(ref dir, ref dx, ref dy, ref ring);
                if (!self.TryGetCellAtCoord(new Vector2Int(x + dx, z + dy), out GridCell cell)) continue;
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[cell.Index];
                if (node.PathIslandId != islandId) continue;
                if (a_ignoreActor > 0 && cell.Actors.Contains(a_ignoreActor)) continue;
                if (PathGrid.__f_m_nodes(self.PathGrid)[index].HasCollision(node)) continue;
                Vector3 cellWorld = cell.WorldPosition;
                a_posOut.Set(new Vector3(Mathf.Floor(cellWorld.x) + 0.5f, cellWorld.y, Mathf.Floor(cellWorld.z) + 0.5f));
                return true;
            }
            return false;
        }
    }
}
