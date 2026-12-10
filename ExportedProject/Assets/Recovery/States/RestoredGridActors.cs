using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameData;
using Core.Grids;
using Core.Level;
using Core.Networking;
using Core.Sim.Systems;
using Core.States;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Actor <-> grid-cell registration: GridManager add/remove/move bookkeeping (m_actorCells,
    // GridCell.Actors, Grid.Actors, OnActorMoved), the GridCell helpers it uses, footprint getters
    // and the GridHelper direction tables.
    public static class RestoredGridActors {
        // ======================= GridManager =======================
        [Restores("Core.Grids.GridManager", "MoveActor")]
        public static void MoveActor(GridManager self, ActorType a_type, LevelData.Level a_fromLevel, LevelData.Level a_toLevel,
            int a_actorId, ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, bool a_force) {
            var grids = self.m_indexToGrid;
            var fromGrid = grids[a_fromLevel.LevelIndex];
            var toGrid = grids[a_toLevel.LevelIndex];
            if (fromGrid == null) throw new Exception(string.Format("Unable to resolve fromLevel:{0}", a_fromLevel));
            if (toGrid == null) throw new Exception(string.Format("Unable to resolve toLevel:{0}", a_toLevel));
            self.MoveActor(a_type, fromGrid, toGrid, a_actorId, ref a_posC, ref a_footprintC, a_force);
        }

        [Restores("Core.Grids.GridManager", "MoveActor")]
        public static void MoveActor(GridManager self, ActorType a_type, GridManager.Grid a_fromGrid, GridManager.Grid a_toGrid,
            int a_actorId, ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, bool a_force) {
            var scratch = self.m_toFootprintCellsScratch;
            scratch.Clear();
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref a_posC).WorldPosition;
            var footprint = a_footprintC.Footprint;
            if (!self.TryGetActorFootprintCells(a_toGrid, world, footprint, scratch)) return;
            if (!a_force && self.ContainsActor(a_actorId, scratch)) return;
            bool dirty = a_type.DirtyCells;
            if (!self.RemoveActor(a_fromGrid, a_actorId, dirty))
                throw new Exception(string.Format("Attempting to move actor ({0}) that wasn't in the grid", a_actorId));
            self.AddActor(a_toGrid, a_actorId, ref a_posC, ref a_footprintC, scratch, dirty);
            if ((!NetworkState.IsOnlineCoop || NetworkState.IsHostMachine) && MaintenanceSystem.Instance != null)
                MaintenanceSystem.Instance.UpdateActorPosition(a_actorId, a_toGrid, scratch);
            self.OnActorMoved?.Invoke(a_actorId, a_fromGrid, a_toGrid);
            if (a_fromGrid == a_toGrid) return;
            self.OnActorLevelChanged?.Invoke(a_actorId, a_fromGrid, a_toGrid);
            if (a_actorId >= 1 && a_actorId <= 4)
                PlayerLocationHistoryModule.Component.OnEnterLevel(a_actorId, Grid2D.__f_m_level(a_toGrid),
                    Grid2D.__bf_LevelAchievementCode(a_toGrid));
        }

        [Restores("Core.Grids.GridManager", "AddActor")]
        public static void AddActor(GridManager self, LevelData.Level a_level, int a_actorId,
            ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, bool a_dirtyCell) =>
            self.AddActor(self.m_indexToGrid[a_level.LevelIndex], a_actorId, ref a_posC, ref a_footprintC, a_dirtyCell);

        // Inlined GridHelper.WorldToGridCoordinates(clamp) + GetCoordinatesAtIndex for the actor origin.
        static bool TryGetOrigin(GridManager.Grid a_grid, Vector3 a_world, bool a_clamp, out Vector2Int a_origin) {
            a_origin = default;
            float x = a_world.x, z = a_world.z;
            if (a_clamp) {
                float maxX = a_grid.Width - 1, maxY = a_grid.Height - 1;
                x = 0f > x ? 0f : (x > maxX ? maxX : x);
                z = 0f > z ? 0f : (z > maxY ? maxY : z);
            } else if (0f > x || x >= a_grid.Width || 0f > z || z >= a_grid.Height) return false;
            int index = a_grid.Width * (int)z + (int)x;
            if (index < 0 || index >= a_grid.TotalCells) return false;
            int y = Mathf.FloorToInt((float)index / a_grid.Width);
            a_origin = new Vector2Int(index - y * a_grid.Width, y);
            return true;
        }

        [Restores("Core.Grids.GridManager", "AddActor")]
        public static void AddActor(GridManager self, GridManager.Grid a_grid, int a_actorId,
            ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, bool a_dirtyCell) {
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref a_posC).WorldPosition;
            if (!TryGetOrigin(a_grid, world, true, out var origin)) return;
            if (!self.m_actorCells.TryGetValue(a_actorId, out var list)) {
                list = new List<GridCell>();
                self.m_actorCells[a_actorId] = list;
            }
            self.m_actorCellBounds.Remove(a_actorId);
            var mode = a_dirtyCell ? self.ActorRequiresFullDirtyPathUpdate(a_actorId) : Grid2D<GridCell>.UpdateCellMode.NONE;
            var cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            foreach (var offset in a_footprintC.Footprint) {
                Vector2Int coord = origin + offset;
                float maxX = a_grid.Width - 1, maxY = a_grid.Height - 1;
                float fx = coord.x, fy = coord.y;
                fx = 0f > fx ? 0f : (fx > maxX ? maxX : fx);
                fy = 0f > fy ? 0f : (fy > maxY ? maxY : fy);
                int index = (int)fy * a_grid.Width + (int)fx;
                if (index < 0) index = 0;
                else if (index >= cells.Length) index = cells.Length - 1;
                if (index < 0)
                    throw new Exception(string.Format("Cell Index {0} was out of bounds for coord: {1} ({2} + {3}) - {4}",
                        index, coord, origin, offset, a_actorId));
                var cell = cells[index];
                cell.Add(a_actorId);
                list.Add(cell);
                if (a_dirtyCell) a_grid.SetCellDirty(cell, GridCell.__bf_Index(ref cell), mode);
                cell.AddActorColliderDefinitions(a_actorId, ref a_posC, ref a_footprintC, a_grid);
            }
            a_grid.Actors.Add(a_actorId);
        }

        [Restores("Core.Grids.GridManager", "AddActor")]
        public static void AddActor(GridManager self, GridManager.Grid a_grid, int a_actorId,
            ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, List<GridCell> a_footprintCells, bool a_dirtyCell) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out var list)) {
                list = new List<GridCell>();
                self.m_actorCells[a_actorId] = list;
            }
            self.m_actorCellBounds.Remove(a_actorId);
            var mode = a_dirtyCell ? self.ActorRequiresFullDirtyPathUpdate(a_actorId) : Grid2D<GridCell>.UpdateCellMode.NONE;
            foreach (var c in a_footprintCells) {
                var cell = c;
                cell.Add(a_actorId);
                list.Add(cell);
                if (a_dirtyCell) a_grid.SetCellDirty(cell, GridCell.__bf_Index(ref cell), mode);
                cell.AddActorColliderDefinitions(a_actorId, ref a_posC, ref a_footprintC, a_grid);
            }
            a_grid.Actors.Add(a_actorId);
        }

        [Restores("Core.Grids.GridManager", "ActorRequiresFullDirtyPathUpdate")]
        public static Grid2D<GridCell>.UpdateCellMode ActorRequiresFullDirtyPathUpdate(GridManager self, int a_actorId) {
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprint))
                return Grid2D<GridCell>.UpdateCellMode.FULL_UPDATE;
            foreach (var cost in footprint.Source.Costs)
                if (cost.Data > 0) return Grid2D<GridCell>.UpdateCellMode.FULL_UPDATE;
            if (PathCollisionModule.Component.Components.TryGet(a_actorId, out PathCollisionModule.Component pathC)
                && pathC.Source != null && pathC.Source.OverridePathCosts > 0)
                return Grid2D<GridCell>.UpdateCellMode.FULL_UPDATE;
            var colliders = footprint.Colliders;
            if (colliders != null && colliders.Count != 0)
                foreach (var collider in colliders)
                    if ((collider.Data & FootprintModule.FootprintColliderFlag.ALL) != 0)
                        return Grid2D<GridCell>.UpdateCellMode.FULL_UPDATE;
            return Grid2D<GridCell>.UpdateCellMode.NO_PATHING;
        }

        [Restores("Core.Grids.GridManager", "TryGetActorFootprintCells")]
        public static bool TryGetActorFootprintCells(GridManager self, GridManager.Grid a_grid, Vector3 a_worldPosition,
            List<Vector2Int> a_footprint, List<GridCell> footPrintCellsOut) {
            if (!TryGetOrigin(a_grid, a_worldPosition, false, out var origin)) return false;
            foreach (var offset in a_footprint) {
                Vector2Int coord = origin + offset;
                float maxX = a_grid.Width - 1, maxY = a_grid.Height - 1;
                float fx = coord.x, fy = coord.y;
                fx = 0f > fx ? 0f : (fx > maxX ? maxX : fx);
                fy = 0f > fy ? 0f : (fy > maxY ? maxY : fy);
                int index = (int)fy * a_grid.Width + (int)fx;
                if (index < 0 || index >= a_grid.TotalCells) return false;
                a_grid.TryGetCellAtIndex(index, out GridCell cell);
                footPrintCellsOut.Add(cell);
            }
            return true;
        }

        [Restores("Core.Grids.GridManager", "ContainsActor")]
        public static bool ContainsActor(GridManager self, int a_actorId, List<GridCell> footPrintCells) {
            foreach (var c in footPrintCells) {
                var cell = c;
                if (!GridCell.__bf_Actors(ref cell).Contains(a_actorId)) return false;
            }
            return true;
        }

        [Restores("Core.Grids.GridManager", "RemoveActor")]
        public static bool RemoveActor(GridManager self, Actor a_actor, bool a_dirtyCell) {
            if (!PositionModule.Component.Components.TryGet(a_actor.Id, out PositionModule.Component pos)) return false;
            var level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref pos));
            var grid = self.m_indexToGrid[level.LevelIndex];
            if (grid == null) return false;
            return self.RemoveActor(grid, a_actor.Id, a_dirtyCell);
        }

        [Restores("Core.Grids.GridManager", "RemoveActor")]
        public static bool RemoveActor(GridManager self, GridManager.Grid a_grid, int a_actorId, bool a_dirtyCell) {
            a_grid.Actors.Remove(a_actorId);
            self.m_actorCellBounds.Remove(a_actorId);
            if (!self.m_actorCells.TryGetValue(a_actorId, out var list)) return false;
            var mode = a_dirtyCell ? self.ActorRequiresFullDirtyPathUpdate(a_actorId) : Grid2D<GridCell>.UpdateCellMode.NONE;
            foreach (var c in list) {
                var cell = c;
                cell.Remove(a_actorId);
                if (a_dirtyCell) a_grid.SetCellDirty(cell, GridCell.__bf_Index(ref cell), mode);
                cell.RemoveActorColliderDefinitions(a_actorId);
            }
            if (list.Count <= 0) return false;
            list.Clear();
            return true;
        }

        [Restores("Core.Grids.GridManager", "DestroyActor")]
        public static void DestroyActor(GridManager self, GridManager.Grid a_grid, int a_actorId, bool a_dirtyCell) {
            self.RemoveActor(a_grid, a_actorId, a_dirtyCell);
            self.m_actorCells.Remove(a_actorId);
        }

        [Restores("Core.Grids.GridManager", "DirtyActorCells")]
        public static void DirtyActorCells(GridManager self, GridManager.Grid a_grid, int a_actorId) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out var list)) return;
            var mode = self.ActorRequiresFullDirtyPathUpdate(a_actorId);
            foreach (var c in list) {
                var cell = c;
                a_grid.SetCellDirty(cell, GridCell.__bf_Index(ref cell), mode);
            }
        }

        [Restores("Core.Grids.GridManager", "TryGetMainGrid")]
        public static bool TryGetMainGrid(GridManager self, out GridManager.Grid a_grid) {
            a_grid = null;
            var world = GameModeData.Instance.__f_m_activeWorldData(GameDataManager.Instance.m_worldInstanceData);
            if (world == null) return false;
            var primary = GameModeData.Instance.__f_m_primaryLevelData(GameState_Run_In.GetActiveGameMode());
            foreach (var kv in self.m_grids) {
                if (kv.Key.LevelIndex != primary.LevelIndex) continue;
                a_grid = kv.Value;
                return true;
            }
            return false;
        }

        [Restores("Core.Grids.GridManager", "GetGridAtUnityWorldPos")]
        public static GridManager.Grid GetGridAtUnityWorldPos(GridManager self, Vector3 a_visualPos) {
            foreach (var grid in self.m_grids.Values) {
                Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, a_visualPos);
                if (!grid.IsActiveGrid()) continue;
                int x = Mathf.FloorToInt(gridPos.x);
                int z = Mathf.FloorToInt(gridPos.z);
                if (x < 0 || x >= grid.Width || z < 0 || z >= grid.Height) continue;
                return grid;
            }
            return null;
        }

        // ======================= GridCell (struct) =======================
        [Restores("Core.Grids.GridCell", ".cctor")]
        public static void GridCell_Cctor() {
            var half = Vector2.one * 0.5f;
            SetStatic(typeof(GridCell), "s_cellAABBHalfExtentV2", half);
            SetStatic(typeof(GridCell), "s_cellAABBHalfExtentV3", new Vector3(half.x, 0f, half.y));
            GridCell.__f_m_actorScratch() = new List<Actor>();
            GridCell.s_commonCellAABB = new GridColliderShape_AABB { extents = Vector2.one * 0.5f, pos = Vector2.zero };
        }

        [Restores("Core.Grids.GridCell", "get_Index")]
        public static int GridCell_get_Index(ref GridCell self) => GridCell.__bf_Index(ref self);
        [Restores("Core.Grids.GridCell", "get_Coordinates")]
        public static Vector2Int GridCell_get_Coordinates(ref GridCell self) => GridCell.__bf_Coordinates(ref self);
        [Restores("Core.Grids.GridCell", "set_Coordinates")]
        public static void GridCell_set_Coordinates(ref GridCell self, Vector2Int value) => GridCell.__bf_Coordinates(ref self) = value;
        [Restores("Core.Grids.GridCell", "get_WorldPosition")]
        public static Vector3 GridCell_get_WorldPosition(ref GridCell self) => GridCell.__bf_WorldPosition(ref self);
        [Restores("Core.Grids.GridCell", "set_WorldPosition")]
        public static void GridCell_set_WorldPosition(ref GridCell self, Vector3 value) => GridCell.__bf_WorldPosition(ref self) = value;
        [Restores("Core.Grids.GridCell", "get_Actors")]
        public static HashSet<int> GridCell_get_Actors(ref GridCell self) => GridCell.__bf_Actors(ref self);
        [Restores("Core.Grids.GridCell", "set_Actors")]
        public static void GridCell_set_Actors(ref GridCell self, HashSet<int> value) => GridCell.__bf_Actors(ref self) = value;
        [Restores("Core.Grids.GridCell", "get_Agents")]
        public static HashSet<int> GridCell_get_Agents(ref GridCell self) => GridCell.__bf_Agents(ref self);
        [Restores("Core.Grids.GridCell", "set_Agents")]
        public static void GridCell_set_Agents(ref GridCell self, HashSet<int> value) => GridCell.__bf_Agents(ref self) = value;
        [Restores("Core.Grids.GridCell", "get_Terrain")]
        public static TerrainType GridCell_get_Terrain(ref GridCell self) => GridCell.__bf_Terrain(ref self);
        [Restores("Core.Grids.GridCell", "set_Terrain")]
        public static void GridCell_set_Terrain(ref GridCell self, TerrainType value) => GridCell.__bf_Terrain(ref self) = value;

        [Restores("Core.Grids.GridCell", "Add")]
        public static void GridCell_Add(ref GridCell self, int a_actor) {
            GridCell.__bf_Actors(ref self).Add(a_actor);
            if (ActorManager.Instance.m_agents.Contains(a_actor)) GridCell.__bf_Agents(ref self).Add(a_actor);
        }

        [Restores("Core.Grids.GridCell", "Remove")]
        public static void GridCell_Remove(ref GridCell self, int a_actor) {
            GridCell.__bf_Actors(ref self).Remove(a_actor);
            GridCell.__bf_Agents(ref self).Remove(a_actor);
        }

        [Restores("Core.Grids.GridCell", "RemoveActorColliderDefinitions")]
        public static void GridCell_RemoveActorColliderDefinitions(ref GridCell self, int a_actorId) {
            var def = GridCell.__f_m_colliderDef(ref self);
            if (def == null) return;
            def.m_collideActorIDs.Remove(a_actorId);
            GridCell.CollisionDef.__f_m_footprintColliders(def).Remove(a_actorId);
        }

        [Restores("Core.Grids.GridCell", "HasColliderForActor")]
        public static bool GridCell_HasColliderForActor(ref GridCell self, int a_actorId) {
            var def = GridCell.__f_m_colliderDef(ref self);
            if (def == null) return false;
            var ids = def.m_collideActorIDs;
            if (ids.Count == 0) return false;
            return ids.Contains(a_actorId);
        }

        [Restores("Core.Grids.GridCell", "HasFootprintColliderForActor")]
        public static bool GridCell_HasFootprintColliderForActor(ref GridCell self, int a_actorId) {
            var def = GridCell.__f_m_colliderDef(ref self);
            if (def == null) return false;
            return GridCell.CollisionDef.__f_m_footprintColliders(def).ContainsKey(a_actorId);
        }

        [Restores("Core.Grids.GridCell", "CellHasColliders")]
        public static bool GridCell_CellHasColliders(ref GridCell self) {
            var def = GridCell.__f_m_colliderDef(ref self);
            return def != null && def.HasColliders();
        }

        [Restores("Core.Grids.GridCell", "IsSolidCell")]
        public static bool GridCell_IsSolidCell(ref GridCell self) {
            var terrain = GridCell.__bf_Terrain(ref self);
            var kind = (int)terrain.m_category;
            if (kind != 2 && kind != 4) return true;
            return terrain.m_isSolidCollision;
        }

        [Restores("Core.Grids.GridCell", "GetFloorHeightOfCell")]
        public static float GridCell_GetFloorHeightOfCell(ref GridCell self) => GridCell.__bf_Terrain(ref self).m_heightBasis;

        [Restores("Core.Grids.GridCell", "AddActorColliderDefinitions")]
        public static void GridCell_AddActorColliderDefinitions(ref GridCell self, int a_actorId,
            ref PositionModule.Component a_posC, ref FootprintModule.Component a_footprintC, GridManager.Grid a_grid) {
            // Inlined FootprintModule.Component.CollisionShapes.
            var shapes = FootprintModule.Component.__f_m_rotatedCollisionShapes(ref a_footprintC)
                ?? a_footprintC.Source?.CollisionShapes;
            if (shapes != null && shapes.Count > 0) GridCell.__f_m_colliderDef(ref self).m_collideActorIDs.Add(a_actorId);

            var colliders = a_footprintC.Colliders;
            if (colliders == null || colliders.Count == 0) return;
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref a_posC).WorldPosition;
            int ox = Mathf.FloorToInt(world.x);
            int oz = Mathf.FloorToInt(world.z);
            if (ox < 0 || ox >= a_grid.Width || oz < 0 || oz >= a_grid.Height) return;
            var coords = GridCell.__bf_Coordinates(ref self);
            for (int i = 0; i < colliders.Count; i++) {
                var collider = colliders[i];
                if (collider.Coordinate.x + ox != coords.x || collider.Coordinate.y + oz != coords.y) continue;
                var flags = collider.Data;
                if ((flags & FootprintModule.FootprintColliderFlag.ALL) == 0) return;
                if ((flags & FootprintModule.FootprintColliderFlag.IGNORE_PLAYER) != 0) return;
                GridCell.__f_m_colliderDef(ref self).AddFootprintCollider(a_actorId,
                    GridColliderShape_CardinalDirection.GetCollisionShapeTemplate(flags));
                return;
            }
        }

        // ======================= GridHelper =======================
        [Restores("Core.Grids.GridHelper", ".cctor")]
        public static void GridHelper_Cctor() {
            var t = typeof(GridHelper);
            var TL = new Vector2Int(-1, 1); var TC = new Vector2Int(0, 1); var TR = new Vector2Int(1, 1);
            var ML = new Vector2Int(-1, 0); var MR = new Vector2Int(1, 0);
            var BL = new Vector2Int(-1, -1); var BC = new Vector2Int(0, -1); var BR = new Vector2Int(1, -1);
            SetStatic(t, "TL", TL); SetStatic(t, "TC", TC); SetStatic(t, "TR", TR);
            SetStatic(t, "ML", ML); SetStatic(t, "MR", MR);
            SetStatic(t, "BL", BL); SetStatic(t, "BC", BC); SetStatic(t, "BR", BR);
            GridHelper.Directions = new[] { TL, TC, TR, ML, MR, BL, BC, BR };
            GridHelper.Directions_NoDiagonal = new[] { TC, ML, MR, BC };
            SetStatic(t, "s_isContiguous", new ProfilerMarker("GridHelper.IsContiguous"));
            SetStatic(t, "s_isContiguousWithoutPoint", new ProfilerMarker("GridHelper.IsContiguousWithoutPoint"));
        }

        // static readonly fields can only be written from outside their .cctor via reflection.
        static void SetStatic(Type a_type, string a_field, object a_value) =>
            a_type.GetField(a_field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(null, a_value);
    }
}
