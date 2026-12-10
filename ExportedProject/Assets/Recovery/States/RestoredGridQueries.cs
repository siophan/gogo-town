using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Tools.Extensions;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Grid cell lookups, grid<->world conversions, actor cell queries and actor Y sampling.
    public static class RestoredGridQueries {
        // ================= Grid2D / Grid2D<T> =================
        [Restores("Core.Grids.Grid2D", "get_Level")]
        public static LevelData.Level Grid2D_get_Level(Grid2D self) => Grid2D.__f_m_level(self);

        [Restores("Core.Grids.Grid2D", "get_CentreOffset")]
        public static Vector3 Grid2D_get_CentreOffset(Grid2D self) => GridCell.s_cellAABBHalfExtentV3;

        [Restores("Core.Grids.Grid2D`1", "get_Cells")]
        public static T[] Grid2DT_get_Cells<T>(Grid2D<T> self) => Grid2D<T>.__f_m_cells(self);

        [Restores("Core.Grids.Grid2D`1", "VerifyCoordinates")]
        public static bool Grid2DT_VerifyCoordinates<T>(Grid2D<T> self, int a_x, int a_y) =>
            a_x >= 0 && a_x < self.Width && a_y >= 0 && a_y < self.Height;

        [Restores("Core.Grids.Grid2D`1", "UnsafeGetCellAtIndex")]
        public static T Grid2DT_UnsafeGetCellAtIndex<T>(Grid2D<T> self, int a_index) => Grid2D<T>.__f_m_cells(self)[a_index];

        [Restores("Core.Grids.Grid2D`1", "TryGetCellAtIndex")]
        public static bool Grid2DT_TryGetCellAtIndex<T>(Grid2D<T> self, int a_index, out T a_cell) {
            if (a_index >= 0 && a_index < self.TotalCells) {
                a_cell = Grid2D<T>.__f_m_cells(self)[a_index];
                return true;
            }
            a_cell = default;
            return false;
        }

        [Restores("Core.Grids.Grid2D`1", "TryGetCellAtWorldPos")]
        public static bool Grid2DT_TryGetCellAtWorldPos<T>(Grid2D<T> self, Vector3 a_pos, out T a_cell) =>
            self.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(a_pos.x), Mathf.FloorToInt(a_pos.z)), out a_cell);

        [Restores("Core.Grids.Grid2D`1", "TryGetCellAtCoord")]
        public static bool Grid2DT_TryGetCellAtCoordXY<T>(Grid2D<T> self, int a_x, int a_y, out T a_cell) =>
            self.TryGetCellAtCoord(new Vector2Int(a_x, a_y), out a_cell);

        [Restores("Core.Grids.Grid2D`1", "TryGetCellAtCoord")]
        public static bool Grid2DT_TryGetCellAtCoord<T>(Grid2D<T> self, Vector2Int a_coordinate, out T a_cell) {
            // Inlined GridHelper.GetIndexForCoordinates(x, y, Width, Height, TotalCells, out index).
            if (GridHelper.GetIndexForCoordinates(a_coordinate.x, a_coordinate.y, self.Width, self.Height, self.TotalCells, out int index)) {
                a_cell = Grid2D<T>.__f_m_cells(self)[index];
                return true;
            }
            a_cell = default;
            return false;
        }

        [Restores("Core.Grids.Grid2D`1", "SetCellDirty")]
        public static void Grid2DT_SetCellDirty<T>(Grid2D<T> self, T a_cell, int a_index, Grid2D<T>.UpdateCellMode a_updateMode) =>
            self.DirtyCells.Add(new Grid2D<T>.CellUpdateInfo { Index = a_index, UpdateMode = a_updateMode });

        [Restores("Core.Grids.Grid2D`1", "GetIndexOffset")]
        public static int Grid2DT_GetIndexOffset<T>(Grid2D<T> self, int a_index, int a_xOffset, int a_yOffset) =>
            a_index + a_yOffset * self.Width + a_xOffset;

        static int SafeIndex(Grid2D grid, int a_index, int a_xOffset, int a_yOffset) {
            int w = grid.Width;
            int x = Mathf.Clamp(a_index % w + a_xOffset, 0, w - 1);
            int y = Mathf.Clamp(a_index / w + a_yOffset, 0, grid.Height - 1);
            return y * w + x;
        }

        [Restores("Core.Grids.Grid2D`1", "GetIndexOffsetSafe")]
        public static int Grid2DT_GetIndexOffsetSafe<T>(Grid2D<T> self, int a_index, int a_xOffset, int a_yOffset) =>
            SafeIndex(self, a_index, a_xOffset, a_yOffset);

        [Restores("Core.Grids.Grid2D`1", "GetCellOffset")]
        public static T Grid2DT_GetCellOffset<T>(Grid2D<T> self, int a_index, int a_xOffset, int a_yOffset) =>
            Grid2D<T>.__f_m_cells(self)[a_yOffset * self.Width + a_index + a_xOffset];

        [Restores("Core.Grids.Grid2D`1", "GetCellOffsetSafe")]
        public static T Grid2DT_GetCellOffsetSafe<T>(Grid2D<T> self, int a_index, int a_xOffset, int a_yOffset) =>
            Grid2D<T>.__f_m_cells(self)[SafeIndex(self, a_index, a_xOffset, a_yOffset)];

        [Restores("Core.Grids.Grid2D`1", "GetSurroundingCells")]
        public static void Grid2DT_GetSurroundingCells<T>(Grid2D<T> self, Vector3 a_worldPosition, ref List<Vector2Int> a_cellsOut) {
            int x = Mathf.Clamp(Mathf.FloorToInt(a_worldPosition.x), 0, self.Width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(a_worldPosition.z), 0, self.Height - 1);
            a_cellsOut.Add(new Vector2Int(x, y));
            foreach (var dir in GridHelper.Directions) {
                int cx = x + dir.x, cy = y + dir.y;
                if (cx >= 0 && cx < self.Width && cy >= 0 && cy < self.Height) a_cellsOut.Add(new Vector2Int(cx, cy));
            }
        }

        // ================= GridCell =================
        [Restores("Core.Grids.GridCell", "RequiresFlatTerrainVisual")]
        public static bool GridCell_RequiresFlatTerrainVisual(ref GridCell self) {
            var actors = self.Actors;
            if (actors == null) return false;
            var all = ActorManager.Instance.m_actors;
            foreach (int id in actors) {
                if (!all.TryGetValue(id, out _)) continue;
                if (!FootprintModule.Component.Components.TryGet(id, out var footprint)) continue;
                if (FootprintModule.Component.__f_m_flattenTerrain(ref footprint)) return true;
            }
            return false;
        }

        // ================= GridHelper =================
        [Restores("Core.Grids.GridHelper", "TryGetGrid")]
        public static bool GridHelper_TryGetGrid(int a_actorId, out GridManager.Grid a_grid) {
            a_grid = null;
            if (!PosC.Components.TryGet(a_actorId, out var pos)) return false;
            a_grid = GridManager.Instance.m_indexToGrid[pos.Level.LevelIndex];
            return a_grid != null;
        }

        [Restores("Core.Grids.GridHelper", "GetGridCoordinatesAtIndex")]
        public static bool GridHelper_GetGridCoordinatesAtIndex(Grid2D a_grid, int a_index, out Vector2Int a_coordinates) {
            if (a_index >= 0 && a_index < a_grid.TotalCells) {
                int y = Mathf.FloorToInt((float)a_index / a_grid.Width);
                a_coordinates = new Vector2Int(a_index - y * a_grid.Width, y);
                return true;
            }
            a_coordinates = Vector2Int.zero;
            return false;
        }

        [Restores("Core.Grids.GridHelper", "GetCoordinatesAtIndex")]
        public static bool GridHelper_GetCoordinatesAtIndex(int a_index, int a_totalCells, int a_width, out Vector2Int a_coordinates) {
            if (a_index >= 0 && a_index < a_totalCells) {
                int y = Mathf.FloorToInt((float)a_index / a_width);
                a_coordinates = new Vector2Int(a_index - y * a_width, y);
                return true;
            }
            a_coordinates = Vector2Int.zero;
            return false;
        }

        [Restores("Core.Grids.GridHelper", "GetIndexForCoordinates")]
        public static bool GridHelper_GetIndexForCoordinates(Grid2D a_grid, Vector2Int a_gridPosition, out int a_index) =>
            GridHelper.GetIndexForCoordinates(a_gridPosition.x, a_gridPosition.y, a_grid.Width, a_grid.Height, a_grid.TotalCells, out a_index);

        [Restores("Core.Grids.GridHelper", "GetIndexForCoordinates")]
        public static bool GridHelper_GetIndexForCoordinatesRaw(int a_x, int a_y, int a_width, int a_height, int a_totalCells, out int a_index) {
            a_index = -1;
            if (a_x < 0 || a_y < 0 || a_x >= a_width || a_y >= a_height) return false;
            a_index = a_y * a_width + a_x;
            return a_index >= 0 && a_index < a_totalCells;
        }

        [Restores("Core.Grids.GridHelper", "WorldToGrid2DSpace")]
        public static Vector2 GridHelper_WorldToGrid2DSpace(Vector3 a_world) => new Vector2(a_world.x, a_world.z);

        [Restores("Core.Grids.GridHelper", "Grid2DToWorld")]
        public static Vector3 GridHelper_Grid2DToWorld(Vector2Int a_gridCoordinates) => new Vector3(a_gridCoordinates.x, 0f, a_gridCoordinates.y);

        [Restores("Core.Grids.GridHelper", "GetWorldPositionForCoordinates")]
        public static Vector3 GridHelper_GetWorldPositionForCoordinates(Grid2D a_grid, Vector2Int a_coordinates) =>
            new Vector3(a_coordinates.x, 0f, a_coordinates.y);

        [Restores("Core.Grids.GridHelper", "IsOnGrid")]
        public static bool GridHelper_IsOnGridCoords(Grid2D a_grid, Vector2Int a_coordinates) =>
            a_coordinates.x >= 0 && a_coordinates.x < a_grid.Width && a_coordinates.y >= 0 && a_coordinates.y < a_grid.Height;

        [Restores("Core.Grids.GridHelper", "IsOnGrid")]
        public static bool GridHelper_IsOnGridWorld(Grid2D a_grid, Vector3 a_worldPosition) {
            int x = Mathf.FloorToInt(a_worldPosition.x), y = Mathf.FloorToInt(a_worldPosition.z);
            return x >= 0 && x < a_grid.Width && y >= 0 && y < a_grid.Height;
        }

        static Vector3 WorldOffsetOrThrow(GridManager.Grid a_grid) {
            if (GridManager.Instance.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(a_grid), out var offset)) return offset;
            throw new Exception(string.Format("Unable to find world offset for {0}", a_grid));
        }

        [Restores("Core.Grids.GridHelper", "UnityWorldToGridSpace")]
        public static Vector3 GridHelper_UnityWorldToGridSpace(GridManager.Grid a_grid, Vector3 a_pos) => a_pos - WorldOffsetOrThrow(a_grid);

        [Restores("Core.Grids.GridHelper", "GridToUnityWorldSpace")]
        public static Vector3 GridHelper_GridToUnityWorldSpace(GridManager.Grid a_grid, Vector3 a_pos) => a_pos + WorldOffsetOrThrow(a_grid);

        static bool CoordsFromGridSpace(Grid2D a_grid, Vector3 a_pos, bool a_clamp, out Vector2Int a_coordinates) {
            a_coordinates = new Vector2Int(Mathf.FloorToInt(a_pos.x), Mathf.FloorToInt(a_pos.z));
            if (!a_clamp) return GridHelper.IsOnGrid(a_grid, a_coordinates);
            a_coordinates.x = Mathf.Clamp(a_coordinates.x, 0, a_grid.Width - 1);
            a_coordinates.y = Mathf.Clamp(a_coordinates.y, 0, a_grid.Height - 1);
            return true;
        }

        [Restores("Core.Grids.GridHelper", "UnityWorldToGridCoordinates")]
        public static bool GridHelper_UnityWorldToGridCoordinates(GridManager.Grid a_grid, Vector3 a_visualPosition, bool a_clamp, out Vector2Int a_coordinates) =>
            CoordsFromGridSpace(a_grid, GridHelper.UnityWorldToGridSpace(a_grid, a_visualPosition), a_clamp, out a_coordinates);

        [Restores("Core.Grids.GridHelper", "WorldToGridCoordinates")]
        public static bool GridHelper_WorldToGridCoordinates(Grid2D a_grid, Vector3 a_worldPosition, bool a_clamp, out Vector2Int a_coordinates) =>
            CoordsFromGridSpace(a_grid, a_worldPosition, a_clamp, out a_coordinates);

        [Restores("Core.Grids.GridHelper", "GetClosestIndexAtLevelPosition")]
        public static bool GridHelper_GetClosestIndexAtLevelPosition(LevelPosition a_levelPosition, out int a_index) {
            a_index = -1;
            var grid = GridManager.Instance.m_indexToGrid[a_levelPosition.Level.LevelIndex];
            if (grid == null) return false;
            Vector3 wp = a_levelPosition.WorldPosition;
            float x = Mathf.Clamp(wp.x, 0f, grid.Width - 1);
            float z = Mathf.Clamp(wp.z, 0f, grid.Height - 1);
            a_index = (int)z * grid.Width + (int)x;
            return a_index >= 0 && a_index < grid.TotalCells;
        }

        [Restores("Core.Grids.GridHelper", "GetClosestIndexAtWorldPosition")]
        public static bool GridHelper_GetClosestIndexAtWorldPosition(Grid2D a_grid, Vector3 a_worldPosition, bool a_clamp, out int a_index) =>
            GridHelper.GetClosestIndexAtGridPosition(a_grid, new Vector2(a_worldPosition.x, a_worldPosition.z), a_clamp, out a_index);

        [Restores("Core.Grids.GridHelper", "GetClosestIndexAtGridPosition")]
        public static bool GridHelper_GetClosestIndexAtGridPosition(Grid2D a_grid, Vector2 a_gridPosition, bool a_clamp, out int a_index) {
            float x = a_gridPosition.x, y = a_gridPosition.y;
            if (!a_clamp) {
                if (0f > x || x >= a_grid.Width || 0f > y || y >= a_grid.Height) { a_index = -1; return false; }
            } else {
                x = Mathf.Clamp(x, 0f, a_grid.Width - 1);
                y = Mathf.Clamp(y, 0f, a_grid.Height - 1);
            }
            a_index = (int)y * a_grid.Width + (int)x;
            return a_index >= 0 && a_index < a_grid.TotalCells;
        }

        // ================= GridManager =================
        [Restores("Core.Grids.GridManager", "HasActiveGrids")]
        public static bool GM_HasActiveGrids(GridManager self) {
            foreach (var kv in self.m_activeGrids) if (kv.Value != null) return true;
            return false;
        }

        [Restores("Core.Grids.GridManager", "GetGridUnityOffset")]
        public static Vector3 GM_GetGridUnityOffset(GridManager self, GridManager.Grid a_grid) {
            if (self.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(a_grid), out var offset)) return offset;
            throw new Exception(string.Format("Unable to find world offset for {0}", a_grid));
        }

        [Restores("Core.Grids.GridManager", "GetGridUnityOffset")]
        public static Vector3 GM_GetGridUnityOffsetPlayer(GridManager self, ELocalPlayerId a_playerId) {
            var grid = self.GetActiveGrid(a_playerId);
            if (self.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(grid), out var offset)) return offset;
            throw new Exception(string.Format("Unable to find world offset for {0}", grid));
        }

        [Restores("Core.Grids.GridManager", "GridToUnityWorldSpace")]
        public static Vector3 GM_GridToUnityWorldSpace(GridManager self, LevelData.Level a_level, Vector3 a_worldPosition) {
            self.m_worldOffsets.TryGetValue(a_level, out var offset);
            return a_worldPosition + offset;
        }

        [Restores("Core.Grids.GridManager", "TryGetActiveGrid")]
        public static bool GM_TryGetActiveGrid(GridManager self, ELocalPlayerId a_playerId, out GridManager.Grid a_grid) =>
            self.m_activeGrids.TryGetValue(a_playerId, out a_grid);

        [Restores("Core.Grids.GridManager", "GetActiveGrid")]
        public static GridManager.Grid GM_GetActiveGrid(GridManager self, ELocalPlayerId a_playerId) {
            if (self.m_activeGrids.TryGetValue(a_playerId, out var grid)) return grid;
            throw new Exception(string.Format("No grid for {0}", a_playerId));
        }

        [Restores("Core.Grids.GridManager", "GetLevelGrid")]
        public static GridManager.Grid GM_GetLevelGrid(GridManager self, int a_levelIndex) => self.m_indexToGrid[a_levelIndex];

        [Restores("Core.Grids.GridManager", "TryGetLevelGrid")]
        public static bool GM_TryGetLevelGrid(GridManager self, LevelData.Level a_level, out GridManager.Grid a_grid) {
            a_grid = self.m_indexToGrid[a_level.LevelIndex];
            return a_grid != null;
        }

        [Restores("Core.Grids.GridManager", "HasLevelGrid")]
        public static bool GM_HasLevelGrid(GridManager self, ref LevelData.Level a_level) => self.m_indexToGrid[a_level.LevelIndex] != null;

        [Restores("Core.Grids.GridManager", "IsActiveLevel")]
        public static bool GM_IsActiveLevel(GridManager self, LevelData.Level a_level) {
            foreach (var kv in self.m_activeLevels) if (kv.Value.LevelIndex == a_level.LevelIndex) return true;
            return false;
        }

        [Restores("Core.Grids.GridManager", "ClearActiveLevel")]
        public static void GM_ClearActiveLevel(GridManager self, ELocalPlayerId a_playerId) {
            self.m_activeLevels.Remove(a_playerId);
            self.m_activeGrids.Remove(a_playerId);
            self.m_canEditLevel.Remove(a_playerId);
        }

        [Restores("Core.Grids.GridManager", "TryGetCellForActor")]
        public static bool GM_TryGetCellForActor(GridManager self, int a_actor, out GridCell a_cell) {
            PosC.Components.TryGet(a_actor, out var pos);
            return self.TryGetCellForActor(self.m_indexToGrid[pos.Level.LevelIndex], a_actor, out a_cell);
        }

        [Restores("Core.Grids.GridManager", "TryGetCellForActor")]
        public static bool GM_TryGetCellForActorLevel(GridManager self, LevelData.Level a_level, int a_actor, out GridCell a_cell) =>
            self.TryGetCellForActor(self.m_indexToGrid[a_level.LevelIndex], a_actor, out a_cell);

        [Restores("Core.Grids.GridManager", "TryGetCellForActor")]
        public static bool GM_TryGetCellForActorGrid(GridManager self, GridManager.Grid a_grid, int a_actor, out GridCell a_cell) {
            PosC.Components.TryGet(a_actor, out var pos);
            Vector3 wp = PosC.__f_m_levelPosition(ref pos).WorldPosition;
            var coords = new Vector2Int(Mathf.FloorToInt(wp.x), Mathf.FloorToInt(wp.z));
            if (GridHelper.IsOnGrid(a_grid, coords) && a_grid.TryGetCellAtCoord(coords, out a_cell)) return true;
            var cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            for (int i = 0; i < cells.Length; i++) {
                if (cells[i].Actors.Contains(a_actor)) { a_cell = cells[i]; return true; }
            }
            a_cell = default;
            return false;
        }

        [Restores("Core.Grids.GridManager", "TryGetCellForWorldPosition")]
        public static bool GM_TryGetCellForWorldPositionLevel(GridManager self, LevelData.Level a_level, Vector3 a_position, out GridCell a_cell) {
            var grid = self.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) { a_cell = default; return false; }
            return self.TryGetCellForWorldPosition(grid, a_position, out a_cell);
        }

        [Restores("Core.Grids.GridManager", "TryGetCellForWorldPosition")]
        public static bool GM_TryGetCellForWorldPosition(GridManager self, GridManager.Grid a_grid, Vector3 a_position, out GridCell a_cell) {
            var coords = new Vector2Int(Mathf.FloorToInt(a_position.x), Mathf.FloorToInt(a_position.z));
            if (GridHelper.IsOnGrid(a_grid, coords) && a_grid.TryGetCellAtCoord(coords, out a_cell)) return true;
            a_cell = default;
            return false;
        }

        // Bilinear (smoothstepped) blend of the 2x2 cell terrain heights around the sample point; cells
        // whose terrain differs in solidity from the sampled cell's use the sampled cell's height.
        [Restores("Core.Grids.GridManager", "SampleFloorHeight")]
        public static float GM_SampleFloorHeight(GridManager self, LevelData.Level a_level, Vector3 a_worldPosition) {
            var grid = self.m_indexToGrid[a_level.LevelIndex];
            if (grid == null || !self.TryGetCellForWorldPosition(grid, a_worldPosition, out var refCell)) return a_worldPosition.y;
            float px = a_worldPosition.x - 0.5f, pz = a_worldPosition.z - 0.5f;
            int x = Mathf.Clamp(Mathf.FloorToInt(px), 0, grid.Width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(pz), 0, grid.Height - 1);
            float fx = Mathf.Clamp01((px - x) * 2f - 0.5f);
            float fz = Mathf.Clamp01((pz - z) * 2f - 0.5f);
            float sx = (3f - 2f * fx) * (fx * fx);
            float sz = (3f - 2f * fz) * (fz * fz);
            if (!GridHelper.GetIndexForCoordinates(x, z, grid.Width, grid.Height, grid.TotalCells, out int index)) return a_worldPosition.y;
            var refTerrain = refCell.Terrain;
            float refHeight = refTerrain.m_heightBasis;
            bool refSolid = refTerrain.m_isSolidCollision;
            float H(GridCell c) => c.Terrain.m_isSolidCollision == refSolid ? c.Terrain.m_heightBasis : refHeight;
            float h00 = H(Grid2D<GridCell>.__f_m_cells(grid)[index]);
            float h01 = H(grid.GetCellOffsetSafe(index, 0, 1));
            float h10 = H(grid.GetCellOffsetSafe(index, 1, 0));
            float h11 = H(grid.GetCellOffsetSafe(index, 1, 1));
            float a = (1f - sz) * h00 + h01 * sz;
            float b = (1f - sz) * h10 + h11 * sz;
            return a * (1f - sx) + b * sx;
        }

        [Restores("Core.Grids.GridManager", "GetActorCellIndexes")]
        public static void GM_GetActorCellIndexes(GridManager self, int a_actorId, ref List<int> a_indexes) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out var cells)) return;
            foreach (var cell in cells) a_indexes.Add(cell.Index);
        }

        [Restores("Core.Grids.GridManager", "IsActorInAnyOfCells")]
        public static bool GM_IsActorInAnyOfCells(GridManager self, int a_actorId, HashSet<int> a_cellIndexes) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out var cells)) return false;
            foreach (var cell in cells) if (a_cellIndexes.Contains(cell.Index)) return true;
            return false;
        }

        [Restores("Core.Grids.GridManager", "TryGetActorCellBounds")]
        public static bool GM_TryGetActorCellBounds(GridManager self, int a_actorId, out Vector2Int a_min, out Vector2Int a_max) {
            if (self.m_actorCellBounds.TryGetValue(a_actorId, out var bounds)) {
                a_min = bounds.Min; a_max = bounds.Max;
                return true;
            }
            if (self.m_actorCells.TryGetValue(a_actorId, out var cells) && cells.Count != 0) {
                int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                foreach (var cell in cells) {
                    var c = cell.Coordinates;
                    if (c.x < minX) minX = c.x;
                    if (c.y < minY) minY = c.y;
                    if (c.x > maxX) maxX = c.x;
                    if (c.y > maxY) maxY = c.y;
                }
                a_min = new Vector2Int(minX, minY);
                a_max = new Vector2Int(maxX, maxY);
                self.m_actorCellBounds[a_actorId] = new GridManager.ActorCellBounds { Min = a_min, Max = a_max };
                return true;
            }
            a_min = default; a_max = default;
            return false;
        }

        // ================= ActorManager / ComponentCollection =================
        [Restores("Core.Actors.ActorManager", "GetActorType")]
        public static ActorType AM_GetActorType(ActorManager self, int a_actorId) =>
            ActorManager.Instance.m_actors.TryGetValue(a_actorId, out var actor) ? Actor.__f_m_actorType(actor) : null;

        [Restores("Core.Actors.ComponentCollection`1", "GetActors")]
        public static void CC_GetActorsList<T>(ComponentCollection<T> self, List<int> a_actors) where T : struct, IActorComponent {
            foreach (int id in self.Actors.Keys) a_actors.Add(id);
        }

        [Restores("Core.Actors.ComponentCollection`1", "GetActors")]
        public static void CC_GetActorsSet<T>(ComponentCollection<T> self, HashSet<int> a_actors) where T : struct, IActorComponent {
            foreach (int id in self.Actors.Keys) a_actors.Add(id);
        }

        // ================= Vector2Extensions =================
        [Restores("Core.Tools.Extensions.Vector2Extensions", "RotateAroundPoint")]
        public static Vector2 V2_RotateAroundPoint(Vector2 v, Vector2 origin, float theta) {
            float s = Mathf.Sin(theta * Mathf.Deg2Rad);
            float c = Mathf.Cos(theta * Mathf.Deg2Rad);
            float dx = v.x - origin.x, dy = v.y - origin.y;
            return new Vector2(dx * c + dy * s + origin.x, -dx * s + dy * c + origin.y);
        }

        // ================= PositionModule.Component.LevelPosition =================
        const string LP = "Core.Actors.Modules.PositionModule/Component/LevelPosition";

        [Restores(LP, "get_LocalOffsets")] public static Vector3 LP_get_LocalOffsets(ref LevelPosition self) => LevelPosition.__f_m_localOffsets(ref self);
        [Restores(LP, "get_Level")] public static LevelData.Level LP_get_Level(ref LevelPosition self) => LevelPosition.__f_m_level(ref self);
        [Restores(LP, "get_RawWorldPosition")] public static Vector3 LP_get_Raw(ref LevelPosition self) => LevelPosition.__bf_RawWorldPosition(ref self);
        [Restores(LP, "set_RawWorldPosition")] public static void LP_set_Raw(ref LevelPosition self, Vector3 value) => LevelPosition.__bf_RawWorldPosition(ref self) = value;
        [Restores(LP, "get_RotatedWorldPosition")] public static Vector3 LP_get_Rotated(ref LevelPosition self) => LevelPosition.__bf_RotatedWorldPosition(ref self);
        [Restores(LP, "set_RotatedWorldPosition")] public static void LP_set_Rotated(ref LevelPosition self, Vector3 value) => LevelPosition.__bf_RotatedWorldPosition(ref self) = value;
        [Restores(LP, "get_Position")] public static Vector3 LP_get_Position(ref LevelPosition self) => LevelPosition.__f_m_position(ref self);

        [Restores(LP, "get_WorldPosition")]
        public static Vector3 LP_get_WorldPosition(ref LevelPosition self) =>
            LevelPosition.__f_m_localOffsetRotation(ref self) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref self)
                : LevelPosition.__bf_RotatedWorldPosition(ref self);

        static void LPInit(ref LevelPosition self, Vector3 a_position, Vector3 a_offsets, LevelData.Level a_level) {
            LevelPosition.__f_m_position(ref self) = a_position;
            LevelPosition.__f_m_localOffsets(ref self) = a_offsets;
            LevelPosition.__f_m_level(ref self) = a_level;
            LevelPosition.__f_m_localOffsetRotation(ref self) = 0;
            LevelPosition.__bf_RawWorldPosition(ref self) = a_position + a_offsets;
            LevelPosition.__bf_RotatedWorldPosition(ref self) = a_position + a_offsets;
        }

        [Restores(LP, ".ctor")]
        public static void LP_CtorCopy(ref LevelPosition self, LevelPosition a_position) =>
            LPInit(ref self, a_position.WorldPosition, Vector3.zero, LevelPosition.__f_m_level(ref a_position));

        [Restores(LP, ".ctor")]
        public static void LP_CtorOffsets(ref LevelPosition self, Vector3 a_position, Vector3 a_localOffsets, LevelData.Level a_level) =>
            LPInit(ref self, a_position, a_localOffsets, a_level);

        static void LPRefreshRotated(ref LevelPosition self) =>
            LevelPosition.__bf_RotatedWorldPosition(ref self) = self.GetRotatedWorldPosition();

        [Restores(LP, "Rotate")]
        public static void LP_Rotate(ref LevelPosition self, int a_rotation) {
            ref int rot = ref LevelPosition.__f_m_localOffsetRotation(ref self);
            if (a_rotation == 0) rot = 0;
            else if (a_rotation == 90) rot = 1;
            else if (a_rotation == 180) rot = 2;
            else if (a_rotation == 270) rot = 3;
            LPRefreshRotated(ref self);
        }

        [Restores(LP, "GetRotatedWorldPosition")]
        public static Vector3 LP_GetRotatedWorldPosition(ref LevelPosition self) {
            int rot = LevelPosition.__f_m_localOffsetRotation(ref self);
            if (rot == 0) return LevelPosition.__bf_RawWorldPosition(ref self);
            Vector3 p = LevelPosition.__f_m_position(ref self);
            Vector3 o = LevelPosition.__f_m_localOffsets(ref self);
            Vector2 r = new Vector2(o.x, o.z).RotateAroundPoint(Vector2.zero, rot * 90);
            return new Vector3(p.x + r.x, p.y + o.y, p.z + r.y);
        }

        [Restores(LP, "SetRawWorldPosition")]
        public static void LP_SetRawWorldPosition(ref LevelPosition self, Vector3 a_value) {
            LevelPosition.__bf_RawWorldPosition(ref self) = a_value;
            LPRefreshRotated(ref self);
        }

        [Restores(LP, "Set")]
        public static void LP_Set(ref LevelPosition self, Vector3 a_position) {
            LevelPosition.__f_m_position(ref self) = a_position;
            LevelPosition.__bf_RawWorldPosition(ref self) = a_position + LevelPosition.__f_m_localOffsets(ref self);
            LPRefreshRotated(ref self);
        }

        [Restores(LP, "Set")]
        public static void LP_SetOffsets(ref LevelPosition self, Vector3 a_position, Vector3 a_localOffsets) {
            LevelPosition.__f_m_position(ref self) = a_position;
            LevelPosition.__f_m_localOffsets(ref self) = a_localOffsets;
            LevelPosition.__bf_RawWorldPosition(ref self) = a_position + a_localOffsets;
            LPRefreshRotated(ref self);
        }

        [Restores(LP, "SetLocalOffsets")]
        public static void LP_SetLocalOffsets(ref LevelPosition self, Vector3 a_localPos) {
            LevelPosition.__f_m_localOffsets(ref self) = a_localPos;
            LevelPosition.__bf_RawWorldPosition(ref self) = LevelPosition.__f_m_position(ref self) + a_localPos;
            LPRefreshRotated(ref self);
        }

        [Restores(LP, "Set")]
        public static void LP_SetAll(ref LevelPosition self, Vector3 a_position, Vector3 a_localOffsets, LevelData.Level a_level) {
            LP_SetOffsets(ref self, a_position, a_localOffsets);
            LevelPosition.__f_m_level(ref self) = a_level;
        }

        [Restores(LP, "Set")]
        public static void LP_SetLevel(ref LevelPosition self, LevelData.Level a_level) => LevelPosition.__f_m_level(ref self) = a_level;

        [Restores(LP, "SetY")]
        public static void LP_SetY(ref LevelPosition self, float a_floorHeight) {
            LevelPosition.__f_m_position(ref self).y = a_floorHeight;
            LevelPosition.__bf_RawWorldPosition(ref self) = LevelPosition.__f_m_position(ref self) + LevelPosition.__f_m_localOffsets(ref self);
            LPRefreshRotated(ref self);
        }

        // Native floors the *squared* distance (no sqrt in the ISIL).
        [Restores(LP, "GetDistance")]
        public static int LP_GetDistance(LevelPosition a_positionA, LevelPosition a_positionB) =>
            Mathf.FloorToInt((a_positionA.WorldPosition - a_positionB.WorldPosition).sqrMagnitude);

        [Restores(LP, "Equals")]
        public static bool LP_Equals(ref LevelPosition self, LevelPosition other) =>
            LevelPosition.__f_m_level(ref self).LevelIndex == LevelPosition.__f_m_level(ref other).LevelIndex
            && LP_get_WorldPosition(ref self) == RawEq(other);

        static Vector3 RawEq(LevelPosition p) => LP_get_WorldPosition(ref p);

        [Restores(LP, "Equals")]
        public static bool LP_EqualsObj(ref LevelPosition self, object obj) => obj is LevelPosition other && LP_Equals(ref self, other);

        [Restores(LP, "GetHashCode")]
        public static int LP_GetHashCode(ref LevelPosition self) =>
            HashCode.Combine(LevelPosition.__f_m_level(ref self), LP_get_WorldPosition(ref self));

        // ================= PositionModule.Component =================
        const string PC = "Core.Actors.Modules.PositionModule/Component";

        [Restores(PC, "get_CellOffset")]
        public static Vector2Int PC_get_CellOffset(ref PosC self) {
            Vector3 o = LevelPosition.__f_m_localOffsets(ref PosC.__f_m_levelPosition(ref self));
            return new Vector2Int((int)o.x, (int)o.z);
        }

        [Restores(PC, "get_GridWorldPosition")]
        public static Vector3 PC_get_GridWorldPosition(ref PosC self) => LP_get_WorldPosition(ref PosC.__f_m_levelPosition(ref self));

        [Restores(PC, "get_UnityWorldPosition")]
        public static Vector3 PC_get_UnityWorldPosition(ref PosC self) {
            ref var lp = ref PosC.__f_m_levelPosition(ref self);
            return GridManager.Instance.GridToUnityWorldSpace(LevelPosition.__f_m_level(ref lp), LP_get_WorldPosition(ref lp));
        }

        [Restores(PC, "ToUnitySpace")]
        public static Vector3 PC_ToUnitySpace(ref PosC self, Vector3 a_position) =>
            GridManager.Instance.GridToUnityWorldSpace(LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref self)), a_position);

        [Restores(PC, "ToGridSpace")]
        public static Vector3 PC_ToGridSpace(ref PosC self, Vector3 a_position) {
            var level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref self));
            return GridHelper.UnityWorldToGridSpace(GridManager.Instance.m_indexToGrid[level.LevelIndex], a_position);
        }

        [Restores(PC, ".ctor")]
        public static void PC_Ctor(ref PosC self, LevelPosition a_position) {
            self.ActorId = 0;
            PosC.__f_m_levelPosition(ref self) = a_position;
        }

        [Restores(PC, "GetGridRef")]
        public static GridManager.Grid PC_GetGridRef(ref PosC self) =>
            GridManager.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref self)).LevelIndex];

        [Restores(PC, "TryGetGridPosition")]
        public static bool PC_TryGetGridPositionActor(int a_actorId, out Vector2Int a_gridPosition, out LevelData.Level a_level) {
            if (!PosC.Components.TryGet(a_actorId, out var pos)) {
                a_gridPosition = Vector2Int.zero;
                a_level = default;
                return false;
            }
            ref var lp = ref PosC.__f_m_levelPosition(ref pos);
            a_level = LevelPosition.__f_m_level(ref lp);
            return PosC.TryGetGridPosition(LP_get_WorldPosition(ref lp), a_level, out a_gridPosition);
        }

        [Restores(PC, "TryGetGridPosition")]
        public static bool PC_TryGetGridPositionWorld(Vector3 a_worldPosition, LevelData.Level a_level, out Vector2Int a_gridPosition) {
            a_gridPosition = default;
            var gm = GridManager.Instance;
            if (gm == null) return false;
            var grid = gm.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return false;
            a_gridPosition = new Vector2Int(
                Mathf.Clamp(Mathf.FloorToInt(a_worldPosition.x), 0, grid.Width - 1),
                Mathf.Clamp(Mathf.FloorToInt(a_worldPosition.z), 0, grid.Height - 1));
            return true;
        }

        [Restores(PC, "SetY")]
        public static void PC_SetY(ref PosC self, float a_y) => LP_SetY(ref PosC.__f_m_levelPosition(ref self), a_y);

        [Restores(PC, "SetWorldPosition")]
        public static void PC_SetWorldPosition(ref PosC self, Vector3 a_worldPosition) {
            ref var lp = ref PosC.__f_m_levelPosition(ref self);
            LevelPosition.__f_m_position(ref lp) = a_worldPosition;
            LevelPosition.__f_m_localOffsets(ref lp) = Vector3.zero;
            LevelPosition.__bf_RawWorldPosition(ref lp) = a_worldPosition + Vector3.zero;
            LPRefreshRotated(ref lp);
        }

        [Restores(PC, "ForceResampleY")]
        public static void PC_ForceResampleY(int a_actorId) {
            if (!PosC.Components.TryGet(a_actorId, out var pos)) return;
            pos.ResampleY(true);
            pos.Commit(true);
        }

        [Restores(PC, "RotateLocalOffset")]
        public static void PC_RotateLocalOffset(int a_actorId, int a_rotation) {
            if (!PosC.Components.TryGet(a_actorId, out var pos)) return;
            PosC.__f_m_levelPosition(ref pos).Rotate(a_rotation);
            pos.Commit(true);
        }

        // Shared body of the three SampleY overloads (native inlines the same switch into each).
        static float SampleWithOffset(ActorType a_type, bool a_hasFootprint, Vector3 a_footprintCenter, LevelData.Level a_level, Vector3 a_worldPosition) {
            Vector3 offset;
            switch (a_type.SampleYPosition) {
                case ActorType.SampleYPositionType.FOOTPRINT_CENTER:
                    if (!a_hasFootprint) return 0f;
                    offset = a_footprintCenter;
                    break;
                case (ActorType.SampleYPositionType)1: {
                    Vector2 pivot = a_type.Pivot;
                    offset = new Vector3(pivot.x, 0f, pivot.y);
                    break;
                }
                case (ActorType.SampleYPositionType)2:
                    return 0f;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return GridManager.Instance.SampleFloorHeight(a_level, a_worldPosition + offset);
        }

        static float SampleActor(Actor a_actor, LevelData.Level a_level, Vector3 a_worldPosition) {
            var type = Actor.__f_m_actorType(a_actor);
            bool hasFootprint = false;
            Vector3 center = default;
            if (type.SampleYPosition == ActorType.SampleYPositionType.FOOTPRINT_CENTER
                && FootprintModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out var footprint)) {
                hasFootprint = true;
                center = footprint.GetFootprintCenter();
            }
            return SampleWithOffset(type, hasFootprint, center, a_level, a_worldPosition);
        }

        [Restores(PC, "SampleY")]
        public static float PC_SampleYId(int a_actorId, LevelData.Level a_level, Vector3 a_worldPosition) =>
            ActorManager.Instance.m_actors.TryGetValue(a_actorId, out var actor) ? SampleActor(actor, a_level, a_worldPosition) : 0f;

        [Restores(PC, "SampleY")]
        public static float PC_SampleYActor(Actor a_actor, LevelData.Level a_level, Vector3 a_worldPosition) =>
            SampleActor(a_actor, a_level, a_worldPosition);

        [Restores(PC, "SampleY")]
        public static float PC_SampleYType(ActorType a_type, Vector3 a_footprintCenter, LevelData.Level a_level, Vector3 a_worldPosition) =>
            SampleWithOffset(a_type, true, a_footprintCenter, a_level, a_worldPosition);

        [Restores(PC, "ResampleY")]
        public static void PC_ResampleY(ref PosC self, bool a_force) {
            if (!ActorManager.Instance.m_actors.TryGetValue(self.ActorId, out var actor)) return;
            bool sample = false;
            if (Actor.__f_m_parentId(actor) <= 0 && !MoveableModule.Component.Components.Has(self.ActorId))
                sample = Actor.__f_m_actorType(actor).SampleY;
            if (!(a_force || sample)) return;
            ref var lp = ref PosC.__f_m_levelPosition(ref self);
            float oldY = LevelPosition.__f_m_position(ref lp).y;
            float y = SampleActor(actor, LevelPosition.__f_m_level(ref lp), LP_get_WorldPosition(ref lp));
            PC_SetY(ref self, y);
            float newY = LevelPosition.__f_m_position(ref lp).y;
            if (Mathf.Approximately(oldY, newY)) return;
            var children = Actor.__f_m_children(actor);
            if (children == null) return;
            foreach (int child in children) PosC.SetChildYFromResample(child, newY);
        }

        [Restores(PC, "SetChildYFromResample")]
        public static void PC_SetChildYFromResample(int a_actorId, float a_y) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_actorId, out var actor)) return;
            var type = Actor.__f_m_actorType(actor);
            if (type == null) return;
            bool eligible = (type is PropActorType && !(type is ZonedPropActorType)) || type is ModuleActorType;
            if (!eligible) return;
            if (MoveableModule.Component.Components.Has(a_actorId)) return;
            if (!PosC.Components.TryGet(a_actorId, out var pos)) return;
            PC_SetY(ref pos, a_y);
            pos.Commit(true);
            var children = Actor.__f_m_children(actor);
            if (children == null) return;
            foreach (int child in children) PosC.SetChildYFromResample(child, a_y);
        }
    }
}
