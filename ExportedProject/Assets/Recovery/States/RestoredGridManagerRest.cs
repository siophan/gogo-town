using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Actors.Vehicles;
using Core.Assets;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Grids.Roads;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using GR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using GR_PosC = Core.Actors.Modules.PositionModule.Component;
using GR_FootC = Core.Actors.Modules.FootprintModule.Component;
using GR_TransC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States {
    // The rest of Core.Grids.GridManager: zone/cell bookkeeping, look-ahead travel reservations, collider refresh,
    // footprint queries, grid collision (restitution, ray cast, overlap-disabled pairs), level transitions links,
    // booting actors off a footprint, game start/exit.
    public static class RestoredGridManagerRest {
        const string GM = "Core.Grids.GridManager";

        // ---------------------------------------------------------------- shared inlines

        static int LevelIndexOf(ref GR_LevelPosition a_pos) => GR_LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        // Inlined GridHelper.IsOnGrid + GetIndexForCoordinates on a grid-space position.
        static bool TryIndexOnGrid(GridManager.Grid a_grid, float a_x, float a_z, out int a_index) {
            a_index = -1;
            if (0f > a_x || a_x >= a_grid.Width || 0f > a_z || a_z >= a_grid.Height) return false;
            a_index = (int)a_z * a_grid.Width + (int)a_x;
            return a_index >= 0 && a_index < a_grid.TotalCells;
        }

        // Inlined GridHelper.GetClosestIndexAtWorldPosition(grid, pos, clamp: true) without its range check.
        static int ClosestIndex(GridManager.Grid a_grid, float a_x, float a_z) {
            if (0f > a_x) a_x = 0f;
            else { float max = a_grid.Width - 1; if (a_x > max) a_x = max; }
            if (0f > a_z) a_z = 0f;
            else { float max = a_grid.Height - 1; if (a_z > max) a_z = max; }
            return (int)a_z * a_grid.Width + (int)a_x;
        }

        // ---------------------------------------------------------------- zone / cell bookkeeping

        [Restores(GM, "InsertZoneIntoCell")]
        public static void InsertZoneIntoCell(GridManager self, GridManager.Grid a_grid, int a_actorId, ref GridCell a_cell) {
            GridCell.__bf_Actors(ref a_cell).Add(a_actorId);
            self.m_actorCells.TryAdd(a_actorId, new List<GridCell>());
            self.m_actorCells[a_actorId].Add(a_cell);
            self.m_actorCellBounds.Remove(a_actorId);
        }

        [Restores(GM, "RemoveZoneFromCell")]
        public static void RemoveZoneFromCell(GridManager self, GridManager.Grid a_grid, int a_actorId, ref GridCell a_cell) {
            a_cell.Remove(a_actorId);
            if (!self.m_actorCells.TryGetValue(a_actorId, out List<GridCell> cells)) return;
            for (int i = cells.Count - 1; i >= 0; i--) {
                GridCell cell = cells[i];
                if (GridCell.__bf_Index(ref cell) == GridCell.__bf_Index(ref a_cell)) cells.RemoveAt(i);
            }
            self.m_actorCellBounds.Remove(a_actorId);
        }

        // ---------------------------------------------------------------- look-ahead travel reservations

        static bool TryGetTravelInfo(GridManager self, ref GR_LevelPosition a_pos, out GridManager.TravelInfo a_info) {
            a_info = default;
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref a_pos)];
            if (grid == null) return false;
            Vector3 world = a_pos.WorldPosition;
            if (!TryIndexOnGrid(grid, world.x, world.z, out int index)) return false;
            a_info.Level = GR_LevelPosition.__f_m_level(ref a_pos);
            a_info.CellIndex = index;
            return true;
        }

        [Restores(GM, "HasLookAheadTravelBlocker")]
        public static bool HasLookAheadTravelBlocker(GridManager self, GR_LevelPosition pos, int actorId) {
            if (!TryGetTravelInfo(self, ref pos, out GridManager.TravelInfo info)) return false;
            if (!self.m_lookAheadTravelInfo.TryGetValue(info, out int owner)) return false;
            return owner != actorId;
        }

        [Restores(GM, "RemoveLookAheadTravelPos")]
        public static void RemoveLookAheadTravelPos(GridManager self, GR_LevelPosition pos, int actorId) {
            if (!TryGetTravelInfo(self, ref pos, out GridManager.TravelInfo info)) return;
            self.m_lookAheadTravelInfo.Remove(info);
        }

        [Restores(GM, "UpdateLookAheadTravelPos")]
        public static void UpdateLookAheadTravelPos(GridManager self, GR_LevelPosition pos, int actorId) {
            if (!TryGetTravelInfo(self, ref pos, out GridManager.TravelInfo info)) return;
            if (self.m_lookAheadTravelInfo.TryGetValue(info, out _)) return;
            self.m_lookAheadTravelInfo[info] = actorId;
        }

        // ---------------------------------------------------------------- collider definitions

        [Restores(GM, "HasColliderShapes")]
        public static bool HasColliderShapes(GridManager self, int a_actorId) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out List<GridCell> cells)) return false;
            foreach (GridCell c in cells) {
                GridCell cell = c;
                if (cell.HasColliderForActor(a_actorId)) return true;
            }
            return false;
        }

        [Restores(GM, "HasFootprintColliderShapes")]
        public static bool HasFootprintColliderShapes(GridManager self, int a_actorId) {
            if (!self.m_actorCells.TryGetValue(a_actorId, out List<GridCell> cells)) return false;
            foreach (GridCell c in cells) {
                GridCell cell = c;
                // Inlined GridCell.HasFootprintColliderForActor.
                GridCell.CollisionDef def = GridCell.__f_m_colliderDef(ref cell);
                if (def == null) continue;
                if (GridCell.CollisionDef.__f_m_footprintColliders(def).ContainsKey(a_actorId)) return true;
            }
            return false;
        }

        [Restores(GM, "RefreshColliderDefinitions")]
        public static void RefreshColliderDefinitions(GridManager self, int a_actorId) {
            if (!GR_PosC.Components.TryGet(a_actorId, out GR_PosC posC)) return;
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref GR_PosC.__f_m_levelPosition(ref posC))];
            if (grid == null) return;
            if (!self.m_actorCells.TryGetValue(a_actorId, out List<GridCell> cells)) return;
            if (!GR_FootC.Components.TryGet(a_actorId, out GR_FootC footC)) return;
            foreach (GridCell c in cells) {
                GridCell cell = c;
                cell.RemoveActorColliderDefinitions(a_actorId);
                cell.AddActorColliderDefinitions(a_actorId, ref posC, ref footC, grid);
            }
        }

        [Restores(GM, "EVENT_OnCollisionModified")]
        public static void EVENT_OnCollisionModified(GridManager self, int a_actorId) {
            if ((int)RuntimeManager.__bf_RuntimeState(SingletonManager<RuntimeManager>.Instance) != 2) return;
            SingletonManager<GridManager>.Instance.RefreshColliderDefinitions(a_actorId);
        }

        // ---------------------------------------------------------------- game start / exit

        [Restores(GM, "OnGameStart")]
        public static void OnGameStart(GridManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            SingletonManager<ActorManager>.Instance.m_components.Events
                .AddEventListener<FootprintCollisionModifierModule.Component>(self.EVENT_OnCollisionModified);
        }

        [Restores(GM, "OnGameExitInternal")]
        public static void OnGameExitInternal(GridManager self) {
            GridManager.__bf_Limbo(self) = default;
            GridManager.__bf_Customisation(self) = default;
            self.m_activeLevels.Clear();
            self.m_activeGrids.Clear();
            self.m_canEditLevel.Clear();
            self.m_grids.Clear();
            for (int i = 0; i < self.m_indexToGrid.Length; i++) self.m_indexToGrid[i] = null;
            self.m_toFootprintCellsScratch.Clear();
            self.m_actorCells.Clear();
            self.m_actorCellBounds.Clear();
            GridManager.m_actorsCache.Clear();
            self.m_cachedGridLinks.Clear();
            PathFindingManager.CancelAllRequests();
            PathFindingManager.__f_s_pathRequestsAfterRebuild().Clear();
            PathingUtils.__f_s_pathingThreadPathData()?.ClearAll();
            PathingUtils.__f_s_mainThreadPathData()?.ClearAll();
            self.m_nextWorldspaceOffset = Vector3.zero;
            self.m_worldOffsets.Clear();
            RoadNetwork.Clear();
            SingletonManager<ActorManager>.Instance.m_components.Events
                .RemoveEventListener<FootprintCollisionModifierModule.Component>(self.EVENT_OnCollisionModified);
        }

        // ---------------------------------------------------------------- grids / levels

        [Restores(GM, "DestroyGrid")]
        public static void DestroyGrid(GridManager self, GridManager.Grid a_grid) {
            if (PathGrid.__f_m_gridLinks(a_grid.PathGrid).Count != 0)
                throw new Exception("Unable to destroy grid, still has remaining path links");
            foreach (int actorId in new List<int>(a_grid.Actors))
                SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
            // Inlined MaintenanceSystem level removal.
            MaintenanceSystem maintenance = MaintenanceSystem.Instance;
            MaintenanceSystem.__f_m_grids(maintenance).Remove(Grid2D.__f_m_level(a_grid));
            maintenance.m_levelList.Remove(Grid2D.__f_m_level(a_grid));
            self.m_grids.Remove(Grid2D.__f_m_level(a_grid));
            self.m_indexToGrid[Grid2D.__f_m_level(a_grid).LevelIndex] = null;
        }

        [Restores(GM, "TryGetFirstInstanceOfLevel")]
        public static bool TryGetFirstInstanceOfLevel(GridManager self, LevelData a_data, out GridManager.Grid a_grid) {
            a_grid = self.m_indexToGrid[a_data.LevelIndex];
            return a_grid != null;
        }

        [Restores(GM, "GetDefaultEnviro")]
        public static EnviroDataSO GetDefaultEnviro(GridManager self, ELocalPlayerId a_playerId) {
            GridManager.Grid grid = self.GetActiveGrid(a_playerId);
            AssetManager assets = SingletonManager<AssetManager>.Instance;
            return assets.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid).LevelIndex, null).m_enviro;
        }

        [Restores(GM, "CanEditLevel")]
        public static bool CanEditLevel(GridManager self, ELocalPlayerId a_playerId) =>
            self.m_canEditLevel.GetValueOrDefault(a_playerId);

        [Restores(GM, "CanEditLevel")]
        public static bool CanEditLevel(GridManager self, int a_actorId) {
            if (SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_actorId, out PlayerWrapper_Local wrapper))
                return self.m_canEditLevel.GetValueOrDefault(wrapper.LocalId);
            if (!GridHelper.TryGetGrid(a_actorId, out GridManager.Grid grid)) return false;
            int levelIndex = Grid2D.__f_m_level(grid).LevelIndex;
            return SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(levelIndex, null).m_canEdit;
        }

        // ---------------------------------------------------------------- transitions between grids

        [Restores(GM, "LinkTransition")]
        public static void LinkTransition(GridManager self, int a_transitionActorId) {
            if (!DisabledActors.IsActionsModuleActive(a_transitionActorId, true)) return;
            if (!GR_TransC.Components.TryGet(a_transitionActorId, out GR_TransC transC)) return;
            if (!GR_PosC.Components.TryGet(a_transitionActorId, out GR_PosC posC)) return;
            if (!transC.IsLinked) return;
            if (!transC.TryGetLevel(out LevelData.Level toLevel)) return;

            ref GR_LevelPosition fromPos = ref GR_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid fromGrid = self.m_indexToGrid[LevelIndexOf(ref fromPos)];
            GridManager.Grid toGrid = self.m_indexToGrid[toLevel.LevelIndex];
            int fromIndex = 0;
            bool valid = fromGrid != null && toGrid != null && fromGrid != toGrid;
            if (valid) {
                Vector3 world = fromPos.WorldPosition;
                if (transC.TryGetCustomEnterPosition(out GR_LevelPosition customPos)) world = customPos.WorldPosition;
                fromIndex = ClosestIndex(fromGrid, world.x, world.z);
                valid = fromIndex >= 0 && fromIndex < fromGrid.TotalCells;
            }
            if (!valid) {
                Log.Error(LogFilters.PathFinding, string.Format(
                    "Path Gen: can't create neighbour for Transition id:{0} - from grid:{1} to grid:{2}",
                    a_transitionActorId, fromGrid, toGrid), null);
                return;
            }

            ref LevelData.LevelRef levelRef = ref GR_TransC.__f_m_levelRef(ref transC);
            int targetId = levelRef.HasTarget
                ? SingletonManager<ActorManager>.Instance.GetActorWithStaticID(levelRef.StaticTarget)
                : GR_TransC.__f_m_targetId(ref transC);
            if (!DisabledActors.IsActionsModuleActive(targetId, true)) return;
            if (!transC.TryGetTargetPositionAndHeading(out GR_LevelPosition targetPos, out Quaternion _)) return;
            Vector3 targetWorld = targetPos.WorldPosition;
            int toIndex = ClosestIndex(toGrid, targetWorld.x, targetWorld.z);
            PathNode from = PathGrid.__f_m_nodes(fromGrid.PathGrid)[fromIndex];
            PathNode to = PathGrid.__f_m_nodes(toGrid.PathGrid)[toIndex];
            fromGrid.PathGrid.AddPathGridLink(from, to);
        }

        [Restores(GM, "GenerateTransitionPathNodes")]
        public static void GenerateTransitionPathNodes(GridManager self) {
            using (GridManager.generateTransitionPathNodes_Clear.Auto()) {
                foreach (KeyValuePair<LevelData.Level, GridManager.Grid> kv in self.m_grids) kv.Value.PathGrid.ClearLinks();
            }
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                using (GridManager.generateTransitionPathNodes_GetActors.Auto()) {
                    GR_TransC.Components.GetActors(actors);
                }
                using (GridManager.generateTransitionPathNodes_LinkTransition.Auto()) {
                    foreach (int actorId in actors) self.LinkTransition(actorId);
                }
            }
        }

        // ---------------------------------------------------------------- grid collision

        [Restores(GM, "DisableCollisionWhileOverlapped")]
        public static void DisableCollisionWhileOverlapped(GridManager self, int a_sourceActorId, int a_destActorId) {
            int min = a_sourceActorId < a_destActorId ? a_sourceActorId : a_destActorId;
            int max = a_sourceActorId > a_destActorId ? a_sourceActorId : a_destActorId;
            self.m_ignoreCollisionPairs.Add(new KeyValuePair<int, int>(min, max));
        }

        [Restores(GM, "UpdateDisabledWhileOverlapped")]
        public static void UpdateDisabledWhileOverlapped(GridManager self) {
            using (ThreadSafeListPool<KeyValuePair<int, int>>.Get(out List<KeyValuePair<int, int>> toRemove)) {
                foreach (KeyValuePair<int, int> pair in self.m_ignoreCollisionPairs) {
                    if (!GR_PosC.Components.TryGet(pair.Key, out GR_PosC posC)) {
                        toRemove.Add(pair);
                        continue;
                    }
                    ref GR_LevelPosition levelPos = ref GR_PosC.__f_m_levelPosition(ref posC);
                    GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref levelPos)];
                    GridColliderShape_2DCircle circle = new GridColliderShape_2DCircle();
                    circle.radius = 0.3f;
                    Vector3 world = levelPos.WorldPosition;
                    circle.pos = new Vector2(world.x, world.z);

                    float reach = circle.radius + 1f;
                    int maxX = Mathf.CeilToInt(reach + circle.pos.x);
                    int maxY = Mathf.CeilToInt(reach + circle.pos.y);
                    int minX = Mathf.FloorToInt(circle.pos.x - reach);
                    int minY = Mathf.FloorToInt(circle.pos.y - reach);
                    float sqReach = reach * reach;
                    bool overlapping = false;
                    for (int x = minX; x < maxX && !overlapping; x++) {
                        for (int y = minY; y < maxY; y++) {
                            Vector2Int coord = new Vector2Int(x, y);
                            if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                            if (!CollideOperations.OverlapOp_CircleToCell(circle.pos, sqReach, new Vector2(x, y))) continue;
                            if (!GridCell.__f_m_colliderDef(ref cell).HasColliders() && !cell.IsSolidCell()) continue;
                            if (!cell.HasOverlappingCollider(pair.Key, pair.Value, circle)) continue;
                            overlapping = true;
                            break;
                        }
                    }
                    if (!overlapping) toRemove.Add(pair);
                }
                foreach (KeyValuePair<int, int> pair in toRemove) self.m_ignoreCollisionPairs.Remove(pair);
            }
        }

        [Restores(GM, "GetRestitution")]
        public static bool GetRestitution(GridManager self, int a_sourceActorId, LevelData.Level a_level,
            GridColliderShape_2DCircle a_actorCircle, out Vector2 a_restitutionDir, List<GridManager.ResponseInfo> m_hits) {
            GridManager.Grid grid = self.m_indexToGrid[a_level.LevelIndex];
            a_restitutionDir = Vector2.zero;
            float reach = a_actorCircle.radius + 1f;
            int maxX = Mathf.CeilToInt(reach + a_actorCircle.pos.x);
            int maxY = Mathf.CeilToInt(reach + a_actorCircle.pos.y);
            float sqReach = reach * reach;
            int hits = 0;
            for (int x = Mathf.FloorToInt(a_actorCircle.pos.x - reach); x < maxX; x++) {
                for (int y = Mathf.FloorToInt(a_actorCircle.pos.y - reach); y < maxY; y++) {
                    Vector2Int coord = new Vector2Int(x, y);
                    if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                    if (!CollideOperations.OverlapOp_CircleToCell(a_actorCircle.pos, sqReach, new Vector2(x, y))) continue;
                    if (!GridCell.__f_m_colliderDef(ref cell).HasColliders() && !cell.IsSolidCell()) continue;
                    GridShapeHitInfo hit = default;
                    hit.restitutionVec = Vector2.zero;
                    if (!cell.ResolveShapeCollision(a_sourceActorId, a_actorCircle, self.m_ignoreCollisionPairs, ref hit)) continue;
                    GridManager.ResponseInfo info = default;
                    info.Actors = GridCell.__bf_Actors(ref cell);
                    info.RestitutionDir = hit.restitutionVec;
                    m_hits.Add(info);
                    if (hit.restitutionVec.x * hit.restitutionVec.x > a_restitutionDir.x * a_restitutionDir.x)
                        a_restitutionDir.x = hit.restitutionVec.x;
                    if (hit.restitutionVec.y * hit.restitutionVec.y > a_restitutionDir.y * a_restitutionDir.y)
                        a_restitutionDir.y = hit.restitutionVec.y;
                    hits++;
                }
            }
            return hits > 0;
        }

        // Grid ray cast (DDA walk over the cells the ray crosses).
        [Restores(GM, "CollideCastPoint")]
        public static bool CollideCastPoint(GridManager self, int a_sourceActorId, LevelData.Level a_level, GridRay a_ray,
            out GridRayHitInfo a_collideOut) {
            a_collideOut = default;
            GridManager.Grid grid = self.m_indexToGrid[a_level.LevelIndex];
            int cellX = Mathf.FloorToInt(a_ray.origin.x);
            int cellY = Mathf.FloorToInt(a_ray.origin.y);
            Vector2Int coord = new Vector2Int(cellX, cellY);
            if (grid.TryGetCellAtCoord(coord, out GridCell startCell) && GridCell.__f_m_colliderDef(ref startCell).HasColliders()) {
                a_collideOut.gridHitPos = a_ray.origin;
                a_collideOut.cellCoord = coord;
                a_collideOut.hitNormal = new Vector2(-a_ray.dir.x, -a_ray.dir.y);
                if (startCell.ResolveRaycast(a_sourceActorId, a_ray, ref a_collideOut)) return true;
            }

            float deltaX = Mathf.Abs(1f / a_ray.dir.x);
            float deltaY = Mathf.Abs(1f / a_ray.dir.y);
            int stepX, stepY;
            float nextX, nextY;
            if (0f > a_ray.dir.x) { stepX = -1; nextX = deltaX * (a_ray.origin.x - cellX); }
            else { stepX = 1; nextX = deltaX * ((cellX + 1) - a_ray.origin.x); }
            if (0f > a_ray.dir.y) { stepY = -1; nextY = deltaY * (a_ray.origin.y - cellY); }
            else { stepY = 1; nextY = deltaY * ((cellY + 1) - a_ray.origin.y); }

            float travelled = 0f;
            while (a_ray.length > travelled) {
                bool steppedX = nextY > nextX;
                if (steppedX) {
                    cellX += stepX;
                    travelled = nextX;
                    nextX += deltaX;
                } else {
                    cellY += stepY;
                    travelled = nextY;
                    nextY += deltaY;
                }
                if (travelled >= a_ray.length) break;
                coord = new Vector2Int(cellX, cellY);
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                a_collideOut.cellCoord = coord;
                a_collideOut.gridHitPos = new Vector2(a_ray.dir.x * travelled + a_ray.origin.x, a_ray.dir.y * travelled + a_ray.origin.y);
                if (steppedX) a_collideOut.hitNormal = stepX > 0 ? new Vector2(-1f, 0f) : new Vector2(1f, 0f);
                else a_collideOut.hitNormal = stepY > 0 ? new Vector2(0f, -1f) : new Vector2(0f, 1f);
                if (cell.IsSolidCell()) return true;
                if (!GridCell.__f_m_colliderDef(ref cell).HasColliders()) continue;
                if (cell.ResolveRaycast(a_sourceActorId, a_ray, ref a_collideOut)) return true;
            }

            a_collideOut.cellCoord = Vector2Int.zero;
            a_collideOut.gridHitPos = new Vector2(a_ray.dir.x * a_ray.length + a_ray.origin.x, a_ray.dir.y * a_ray.length + a_ray.origin.y);
            a_collideOut.hitNormal = new Vector2(-a_ray.dir.x, -a_ray.dir.y);
            return false;
        }

        // Leaf outside the area (Core.Grids.CollideOperations belongs to no area of this pass): squared distance from
        // the circle centre to the closest point of the unit cell at a_cellPos, against the squared radius.
        [Restores("Core.Grids.CollideOperations", "OverlapOp_CircleToCell")]
        public static bool CollideOperations_OverlapOp_CircleToCell(Vector2 a_circleCenter, float a_sqRadius, Vector2 a_cellPos) {
            Vector2 half = GridCell.s_cellAABBHalfExtentV2;
            float centreX = a_cellPos.x + half.x, centreY = a_cellPos.y + half.y;
            float dx = a_circleCenter.x - centreX, dy = a_circleCenter.y - centreY;
            if (-half.x > dx) dx = -half.x; else if (dx > half.x) dx = half.x;
            if (-half.y > dy) dy = -half.y; else if (dy > half.y) dy = half.y;
            float offX = centreX + dx - a_circleCenter.x;
            float offY = centreY + dy - a_circleCenter.y;
            return a_sqRadius > offY * offY + offX * offX;
        }

        // ---------------------------------------------------------------- footprint / position queries

        [Restores(GM, "HasTerrainTypesAtFootprint")]
        public static bool HasTerrainTypesAtFootprint(GridManager self, GR_LevelPosition pos, List<Vector2Int> a_footprint,
            TerrainType[] a_terrainTypes) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return false;
            self.m_toFootprintCellsScratch.Clear();
            if (!self.TryGetActorFootprintCells(grid, pos.WorldPosition, a_footprint, self.m_toFootprintCellsScratch)) return false;
            foreach (GridCell c in self.m_toFootprintCellsScratch) {
                GridCell cell = c;
                if (a_terrainTypes.Contains(GridCell.__bf_Terrain(ref cell))) return true;
            }
            return false;
        }

        [Restores(GM, "HasActorTypesAtFootprint")]
        public static bool HasActorTypesAtFootprint(GridManager self, GR_LevelPosition pos, List<Vector2Int> a_footprint,
            ActorType[] a_actorTypes) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return false;
            self.m_toFootprintCellsScratch.Clear();
            if (!self.TryGetActorFootprintCells(grid, pos.WorldPosition, a_footprint, self.m_toFootprintCellsScratch)) return false;
            foreach (GridCell c in self.m_toFootprintCellsScratch) {
                GridCell cell = c;
                foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                    SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                    for (int i = 0; i < a_actorTypes.Length; i++)
                        if (a_actorTypes[i] == Actor.__f_m_actorType(actor)) return true;
                }
            }
            return false;
        }

        [Restores(GM, "GetActorsAtFootprint")]
        public static void GetActorsAtFootprint(GridManager self, GR_LevelPosition pos, List<Vector2Int> a_footprint,
            ref List<int> a_returnList) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return;
            self.m_toFootprintCellsScratch.Clear();
            if (!self.TryGetActorFootprintCells(grid, pos.WorldPosition, a_footprint, self.m_toFootprintCellsScratch)) return;
            foreach (GridCell c in self.m_toFootprintCellsScratch) {
                GridCell cell = c;
                foreach (int actorId in GridCell.__bf_Actors(ref cell)) a_returnList.AddUnique(actorId);
            }
        }

        [Restores(GM, "GetActorsAtFootprint")]
        public static void GetActorsAtFootprint(GridManager self, GR_LevelPosition pos, List<Vector2Int> a_footprint,
            ActorType[] a_actorTypes, ref List<int> a_returnList) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return;
            self.m_toFootprintCellsScratch.Clear();
            if (!self.TryGetActorFootprintCells(grid, pos.WorldPosition, a_footprint, self.m_toFootprintCellsScratch)) return;
            foreach (GridCell c in self.m_toFootprintCellsScratch) {
                GridCell cell = c;
                foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                    SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                    if (!a_actorTypes.Contains(Actor.__f_m_actorType(actor))) continue;
                    a_returnList.AddUnique(actorId);
                }
            }
        }

        [Restores(GM, "GetActorsAtFootprint")]
        public static bool GetActorsAtFootprint(GridManager self, GR_LevelPosition pos, List<Vector2Int> a_footprint,
            List<int> a_returnList, Type a_componentType) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return false;
            self.m_toFootprintCellsScratch.Clear();
            if (!self.TryGetActorFootprintCells(grid, pos.WorldPosition, a_footprint, self.m_toFootprintCellsScratch)) return false;
            foreach (GridCell c in self.m_toFootprintCellsScratch) {
                GridCell cell = c;
                foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                    SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                    if (!actor.HasComponent(a_componentType)) continue;
                    a_returnList.Add(actorId);
                }
            }
            return true;
        }

        [Restores(GM, "GetActorsAtPos")]
        public static HashSet<int> GetActorsAtPos(GridManager self, Vector3 a_worldPos, GridManager.Grid a_grid) {
            if (!TryIndexOnGrid(a_grid, a_worldPos.x, a_worldPos.z, out int index)) return null;
            return GridCell.__bf_Actors(ref Grid2D<GridCell>.__f_m_cells(a_grid)[index]);
        }

        [Restores(GM, "GetActorsAtPos")]
        public static bool GetActorsAtPos(GridManager self, GR_LevelPosition pos, List<int> a_returnList, Type a_componentType) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return false;
            Vector3 world = pos.WorldPosition;
            if (!TryIndexOnGrid(grid, world.x, world.z, out int index)) return false;
            if (!grid.TryGetCellAtIndex(index, out GridCell cell)) return false;
            foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                if (a_componentType != null && !actor.HasComponent(a_componentType)) continue;
                a_returnList.Add(actorId);
            }
            return true;
        }

        // ---------------------------------------------------------------- booting actors off a footprint

        [Restores(GM, "BootActors")]
        public static void BootActors(GridManager self) {
            if (self.m_bootFootprintActorId <= 0) return;
            if (GR_FootC.Components.TryGet(self.m_bootFootprintActorId, out GR_FootC footC)
                && GR_PosC.Components.TryGet(self.m_bootFootprintActorId, out GR_PosC posC)) {
                List<Vector2Int> footprint = footC.Footprint;
                self.GetActorsAtFootprint(GR_PosC.__f_m_levelPosition(ref posC), footprint, ref GridManager.m_bootActorsScratch);
                foreach (int actorId in GridManager.m_bootActorsScratch) {
                    if (GridManager.CanBootActor(actorId, self.m_bootFootprintActorId))
                        self.TryBootActor(actorId, self.m_bootFootprintActorId);
                }
                GridManager.m_bootActorsScratch.Clear();
                LogicSystem.TerminateAbsolutelyEverything(self.m_bootFootprintActorId);
            }
            self.m_bootFootprintActorId = 0;
        }

        [Restores(GM, "CanBootActor")]
        public static bool CanBootActor(int a_actorId, int a_footprintId) {
            if (TreasureProxyActorType.Component.Components.TryGet(a_actorId, out TreasureProxyActorType.Component treasure)
                && !treasure.IsPresenting) return true;
            if (Actor.GetRootActor(a_actorId) == Actor.GetRootActor(a_footprintId)) return false;
            ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId);
            if ((object)type == null) return false;
            if (!(type is PlayerActorType) && !(type is AgentActorType) && !(type is VehicleActorType)) return false;
            EActorTag[] tags = type.m_tags;
            for (int i = 0; i < tags.Length; i++)
                if (tags[i] == EActorTag.BuildDrone) return false;
            if (!(type is VehicleActorType)) return true;
            if (GarageModule.Component.Components.TryGetInChildren(a_footprintId, out GarageModule.Component garage, out int _)) {
                if (garage.VehicleActorId == a_actorId) return false;
                if (garage.ReservedVehicleActorId == a_actorId) return false;
            }
            return !VehicleSystem.Instance.IsVehicleMovingInBuildMode(a_actorId);
        }

        [Restores(GM, "TryBootActor")]
        public static bool TryBootActor(GridManager self, int a_actorToBoot, int a_footprintActorId) {
            ActorType footprintType = SingletonManager<ActorManager>.Instance.GetActorType(a_footprintActorId);
            if (!footprintType.CanBoot) return false;
            if (VehicleDockUtils.IsDockedAt(a_actorToBoot, a_footprintActorId)) return false;
            if (!LogicSystem.CanInterrupt(a_actorToBoot)) return false;
            GR_PosC posC = GR_PosC.Components.Get(a_actorToBoot);
            PathFilter filter = PathFilter.WALKABLE;
            if (VehicleModule.Component.Components.TryGet(a_actorToBoot, out VehicleModule.Component vehicleC)
                && vehicleC.Source.CanParkInGarage) filter = PathFilter.ROAD;
            ref GR_LevelPosition levelPos = ref GR_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelIndexOf(ref levelPos)];
            if (!grid.TryGetNearestPathablePos(levelPos, out GR_LevelPosition posOut, filter, a_footprintActorId, null, false, -1,
                true, Array.Empty<Type>())) return false;
            LogicSystem.TerminateAll(a_actorToBoot, true, true);
            if (MoveableModule.Component.Components.TryGet(a_actorToBoot, out MoveableModule.Component moveC)) {
                moveC.ClearMovement();
                MoveableModule.Component.Components.Commit(moveC, true);
            }
            FluxOp_Jump.Create(a_actorToBoot);
            GR_PosC.SetPosition(a_actorToBoot, posOut, true, false, false);
            return true;
        }
    }
}
