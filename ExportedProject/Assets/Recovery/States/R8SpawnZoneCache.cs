using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.SpawnZoning;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using UnityEngine.Pool;

namespace GGT.Recovery.States {
    // Core.SpawnZoning.SpawnZoneCache (+Pool) and AsyncSpawnZoneCalculation (+Data), translated from isil-annotated.
    // Native AsyncCacheCells runs the calculation synchronously on the calling thread (no queue); ProcessRequest is the
    // unreferenced worker loop over s_cacheCellsRequest and keeps its native shape.
    public static class R8SpawnZoneCache {
        const string C = "Core.SpawnZoning.SpawnZoneCache";
        const string P = "Core.SpawnZoning.SpawnZoneCache/Pool";
        const string A = "Core.SpawnZoning.AsyncSpawnZoneCalculation";
        const string AD = "Core.SpawnZoning.AsyncSpawnZoneCalculation/Data";

        // ---------------------------------------------------------------- SpawnZoneCache

        [Restores(C, ".ctor")]
        public static void Ctor(SpawnZoneCache self) { }

        [Restores(C, "OnReturn")]
        public static void OnReturn(SpawnZoneCache self) {
            self.Owner = -1;
            self.Data?.Clear();
            self.Clear();
        }

        [Restores(C, "Set")]
        public static void Set(SpawnZoneCache self, int a_actorId, List<SpawnZoneData> a_data) {
            self.Owner = a_actorId;
            if (self.Data == null) self.Data = new List<SpawnZoneData>();
            self.Data.Clear();
            self.Data.AddRange(a_data);
            self.CacheOwnedCells();
        }

        [Restores(C, "Clear")]
        public static void Clear(SpawnZoneCache self) {
            self.PotentialCells?.Clear();
            self.RuleCells?.Clear();
            self.OwnedCells?.Clear();
            self.DirtyRules?.Clear();
        }

        [Restores(C, "RefreshDirty")]
        public static void RefreshDirty(SpawnZoneCache self) {
            self.Clear();
            self.CacheOwnedCells();
        }

        [Restores(C, "CacheOwnedCells")]
        public static void CacheOwnedCells(SpawnZoneCache self) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.Owner);
            self.Level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC));
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.Owner);
            posC = PositionModule.Component.Components.Get(self.Owner);
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return;
            GridHelper.WorldToGridCoordinates(grid, levelPos.WorldPosition, true, out Vector2Int origin); // inlined
            self.OwnedCells = new HashSet<int>();
            foreach (Vector2Int point in footprintC.Footprint) {
                Vector2Int coord = new Vector2Int(point.x + origin.x, point.y + origin.y);
                // inlined Grid2D.TryGetCellAtCoord (GetIndexForCoordinates + m_cells[index])
                if (!GridHelper.GetIndexForCoordinates(grid, coord, out int index)) continue;
                GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[index];
                self.OwnedCells.Add(cell.Index);
            }
            foreach (SpawnZoneData data in self.Data) {
                // inlined SpawnZoneData.get_IsValid
                if (data.Disabled || data.Timing == null || data.SpawnTable == null || data.SpawnTable.NumOptions == 0) continue;
                if (data.FootprintOverride == null || data.FootprintOverride.Length == 0) continue;
                foreach (Vector2Int point in data.FootprintOverride) {
                    Vector2Int coord = new Vector2Int(point.x + origin.x, point.y + origin.y);
                    if (!GridHelper.GetIndexForCoordinates(grid, coord, out int index)) continue;
                    GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[index];
                    self.OwnedCells.Add(cell.Index);
                }
            }
            for (int i = 0; i < self.Data.Count; i++) self.CacheRuleCells(self.Data[i]);
        }

        [Restores(C, "CacheRuleCells", IsStatic = false)]
        public static void CacheRuleCellsId(SpawnZoneCache self, UID a_id) {
            if (self.TryGetData(a_id, out SpawnZoneData data)) self.CacheRuleCells(data);
        }

        [Restores(C, "CacheRuleCells", IsStatic = false)]
        public static void CacheRuleCellsData(SpawnZoneCache self, SpawnZoneData a_data) {
            if (!a_data.IsValid) return;
            if (self.RuleCells == null) self.RuleCells = new Dictionary<UID, HashSet<int>>();
            if (self.PotentialCells == null) self.PotentialCells = new Dictionary<UID, HashSet<int>>();
            if (self.DirtyRules == null) self.DirtyRules = new HashSet<UID>();
            self.DirtyRules.Remove(SpawnZoneData.__f_m_uid(a_data));
            AsyncSpawnZoneCalculation.AsyncCacheCells(self.Owner, a_data, ref self.Level, self.OwnedCells, self.OnRuleCacheComplete);
        }

        [Restores(C, "TryGetData")]
        public static bool TryGetData(SpawnZoneCache self, UID a_id, out SpawnZoneData a_data) {
            foreach (SpawnZoneData data in self.Data) {
                if (SpawnZoneData.__f_m_uid(data) == a_id) {
                    a_data = data;
                    return true;
                }
            }
            a_data = null;
            return false;
        }

        [Restores(C, "OnRuleCacheComplete")]
        public static void OnRuleCacheComplete(SpawnZoneCache self, AsyncSpawnZoneCalculation.Data a_data) {
            UID id = SpawnZoneData.__f_m_uid(a_data.SpawnZoneData);
            if (!self.TryGetData(id, out _)) return;
            if (self.DirtyRules.Contains(id)) {
                if (self.TryGetData(id, out SpawnZoneData data)) self.CacheRuleCells(data);
                return;
            }
            self.RuleCells[id] = a_data.ValidCells;
            self.PotentialCells[id] = a_data.PotentialCells;
        }

        // ---------------------------------------------------------------- SpawnZoneCache.Pool

        [Restores(P, ".cctor")]
        public static void Pool_Cctor() {
            SpawnZoneCache.Pool.__f_s_pool() = new ObjectPool<SpawnZoneCache>(SpawnZoneCache.Pool.Pool_OnCreate, SpawnZoneCache.Pool.Pool_OnGet,
                SpawnZoneCache.Pool.Pool_OnRelease, SpawnZoneCache.Pool.Pool_OnDestroy, true, 10, 10000);
        }

        [Restores(P, "Pool_OnCreate")]
        public static SpawnZoneCache Pool_OnCreate() => new SpawnZoneCache();

        [Restores(P, "Pool_OnGet")]
        public static void Pool_OnGet(SpawnZoneCache a_value) { }

        [Restores(P, "Pool_OnRelease")]
        public static void Pool_OnRelease(SpawnZoneCache a_value) => a_value.OnReturn(); // inlined

        [Restores(P, "Pool_OnDestroy")]
        public static void Pool_OnDestroy(SpawnZoneCache a_value) { }

        [Restores(P, "Get", IsStatic = true)]
        public static SpawnZoneCache Pool_Get() => SpawnZoneCache.Pool.__f_s_pool().Get();

        [Restores(P, "Return")]
        public static void Pool_Return(SpawnZoneCache a_value) => SpawnZoneCache.Pool.__f_s_pool().Release(a_value);

        [Restores(P, "Get", IsStatic = true)]
        public static PooledObject<SpawnZoneCache> Pool_GetOut(out SpawnZoneCache a_value) => SpawnZoneCache.Pool.__f_s_pool().Get(out a_value);

        // ---------------------------------------------------------------- AsyncSpawnZoneCalculation

        [Restores(A, ".ctor")]
        public static void Async_Ctor(AsyncSpawnZoneCalculation self) { }

        [Restores(A, "AsyncCacheCells")]
        public static void AsyncCacheCells(int a_owner, SpawnZoneData a_spawnZoneData, ref LevelData.Level a_level, HashSet<int> a_ownedCells,
            Action<AsyncSpawnZoneCalculation.Data> a_callback) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return;
            var data = new AsyncSpawnZoneCalculation.Data(a_owner, a_spawnZoneData);
            data.OnComplete = a_callback;
            data.SpatialCells = new SpatialCells(a_ownedCells, grid.Width, grid.Height, grid);
            AsyncSpawnZoneCalculation.Calculate(ref data);
            data.OnComplete?.Invoke(data);
        }

        [Restores(A, "CancelAllRequests")]
        public static void CancelAllRequests() {
            ConcurrentQueue<AsyncSpawnZoneCalculation.Data> queue = AsyncSpawnZoneCalculation.__f_s_cacheCellsRequest();
            if (queue == null) return;
            AsyncSpawnZoneCalculation.__f_s_cancelRequests() = true;
            while (!AsyncSpawnZoneCalculation.__f_s_cacheCellsRequest().IsEmpty) {
                if (AsyncSpawnZoneCalculation.__f_s_cacheCellsRequest().TryDequeue(out _))
                    AsyncSpawnZoneCalculation.__f_s_activeRequest()--;
            }
            while (Interlocked.CompareExchange(ref AsyncSpawnZoneCalculation.__f_s_activeRequest(), 0, 0) >= 1)
                Thread.Sleep(1); // native inlines the runtime sleep (WaitSleepJoin flag + 1 ms sleep)
            AsyncSpawnZoneCalculation.__f_s_cancelRequests() = false;
        }

        [Restores(A, "ProcessRequest")]
        public static void ProcessRequest(object o) {
            while (true) {
                if (!AsyncSpawnZoneCalculation.__f_s_cacheCellsRequest().TryDequeue(out AsyncSpawnZoneCalculation.Data data)) {
                    Thread.Sleep(1);
                    continue;
                }
                try {
                    AsyncSpawnZoneCalculation.Calculate(ref data);
                    data.OnComplete?.Invoke(data);
                } catch (Exception e) {
                    Log.Error((object)"Error while calculating spawn zones");
                    Debug.LogException(e);
                } finally {
                    AsyncSpawnZoneCalculation.__f_s_activeRequest()--;
                }
            }
        }

        static bool IsWalkableTerrain(TerrainType a_terrain) =>
            (a_terrain.m_category == TerrainType.ECategory.Land || a_terrain.m_category == TerrainType.ECategory.Road)
            && (a_terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;

        [Restores(A, "Calculate")]
        public static void Calculate(ref AsyncSpawnZoneCalculation.Data a_result) {
            a_result.PotentialCells.Clear();
            foreach (GridCell cell in a_result.SpatialCells.Cells) {
                if (!AsyncSpawnZoneCalculation.DoesCellMatchTerrainRules(a_result, cell)) continue;
                if (!IsWalkableTerrain(cell.Terrain) && !AsyncSpawnZoneCalculation.IsAdjacentWalkable(a_result, cell.Index)) continue;
                a_result.PotentialCells.Add(cell.Index);
                if (!cell.IsFreeFromProps()) continue;
                if (a_result.SpawnZoneData.FreeSpace.Override) {
                    if (!a_result.SpatialCells.HasFreeSpace(a_result.PointCache, cell.Index, OverrideValue<int>.__f_m_value(ref a_result.SpawnZoneData.FreeSpace))) continue;
                }
                a_result.ValidCells.Add(cell.Index);
            }
        }

        [Restores(A, "IsAdjacentWalkable")]
        public static bool IsAdjacentWalkable(AsyncSpawnZoneCalculation.Data a_result, int a_cellIndex) {
            GridCell origin = a_result.SpatialCells[a_cellIndex];
            foreach (Vector2Int dir in GridHelper.Directions) {
                if (!a_result.SpatialCells.TryGetCellAtPosition(origin.Coordinates.x + dir.x, origin.Coordinates.y + dir.y, out int index, out _)) continue;
                if (IsWalkableTerrain(a_result.SpatialCells[index].Terrain)) return true;
            }
            return false;
        }

        [Restores(A, "DoesCellMatchTerrainRules")]
        public static bool DoesCellMatchTerrainRules(AsyncSpawnZoneCalculation.Data a_rules, GridCell a_cell) {
            SpawnZoneData data = a_rules.SpawnZoneData;
            if (!data.TerrainCategories.Override && !data.TerrainRestriction.Override) return true;
            TerrainType terrain = a_cell.Terrain;
            if (data.TerrainCategories.Override) {
                if (!OverrideValue<TerrainType.ECategory[]>.__f_m_value(ref data.TerrainCategories).Contains(terrain.m_category)) return false;
            }
            if (data.TerrainRestriction.Override) {
                if (!OverrideValue<TerrainType[]>.__f_m_value(ref data.TerrainRestriction).Contains(terrain)) return false;
            }
            if (!data.ZoneRestrictions.Override) return true;
            a_rules.PropCache.Clear();
            ZonedPropActorType.GetZoneTypesInCell(a_cell, ref a_rules.PropCache);
            ZonedPropActorType[] zones = OverrideValue<ZonedPropActorType[]>.__f_m_value(ref data.ZoneRestrictions);
            if (zones.Length == 0 && a_rules.PropCache.Count > 0) return false;
            return a_rules.PropCache.ContainsAny(zones);
        }

        [Restores(AD, ".ctor")]
        public static void Data_Ctor(AsyncSpawnZoneCalculation.Data self, int a_owner, SpawnZoneData a_data) {
            self.PropCache = new HashSet<ZonedPropActorType>();
            self.PointCache = new List<Vector2Int>();
            self.PotentialCells = new HashSet<int>();
            self.ValidCells = new HashSet<int>();
            self.Owner = a_owner;
            self.SpawnZoneData = a_data;
        }
    }
}
