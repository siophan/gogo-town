using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Events;
using Core.GameData;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.SpawnZoning;
using Core.SpawnZoning.Rules;
using Core.Tools.Extensions;
using Core.Utils;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.SpawnZoning.RuntimeSpawnZoneData, translated from isil-annotated/RuntimeSpawnZoneData.txt.
    // The .ctor is deliberately NOT restored: its only native caller (SpawnZoneSystem.OnGameStartInternal) inlines it and
    // R7SimBSpawnZone already replicates the inlined body (fields + CacheRules + AddEventListeners + AddExisting).
    public static class R8SpawnZoneRuntime {
        const string T = "Core.SpawnZoning.RuntimeSpawnZoneData";

        [Restores(T, ".cctor")]
        public static void Cctor() {
            RuntimeSpawnZoneData.__f_s_runtimeDataCache() = new Unity.Profiling.ProfilerMarker("RuntimeSpawnData.GetRuntimeData");
            RuntimeSpawnZoneData.__f_s_tryCache() = new Unity.Profiling.ProfilerMarker("Try Cache");
            RuntimeSpawnZoneData.__f_s_isTimeForSpawn() = new Unity.Profiling.ProfilerMarker("IsTimeForSpawn");
            RuntimeSpawnZoneData.__f_s_doSpawn() = new Unity.Profiling.ProfilerMarker("DoSpawn");
        }

        [Restores(T, "CacheRules")]
        public static void CacheRules(RuntimeSpawnZoneData self) {
            SpawnZoneRuleCollection collection = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData).m_gameDataSetup.SpawnZoneCollection;
            if (collection == null) return;
            RuntimeSpawnZoneData.__bf_HasData(self) = true;
            using (RuntimeSpawnZoneData.__f_s_runtimeDataCache().Auto()) {
                var data = new SpawnZoneRuleCollection.Data();
                data.Build(collection);
                RuntimeSpawnZoneData.__f_m_rules(self) = data;
            }
        }

        [Restores(T, "Dispose")]
        public static void Dispose(RuntimeSpawnZoneData self) {
            RuntimeSpawnZoneData.__f_m_rules(self) = null;
            foreach (KeyValuePair<int, SpawnZoneCache> kv in self.Cache)
                SpawnZoneCache.Pool.__f_s_pool().Release(kv.Value); // inlined Pool.Return
            self.Cache.Clear();
            self.RemoveEventListeners();
        }

        [Restores(T, "AddEventListeners")]
        public static void AddEventListeners(RuntimeSpawnZoneData self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropMoved.AddListener(self.EVENT_OnPropMoved);
            GlobalEvents.OnPropZonesChanged.AddListener(self.EVENT_OnPropZonesChanged);
            SingletonManager<GridManager>.Instance.OnCellUpdated.AddListener(self.EVENT_OnCellUpdated);
            GlobalEvents.OnZoneCellModified.AddListener(self.EVENT_OnZoneChanged);
        }

        [Restores(T, "RemoveEventListeners")]
        public static void RemoveEventListeners(RuntimeSpawnZoneData self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_OnPropMoved);
            GlobalEvents.OnPropZonesChanged.RemoveListener(self.EVENT_OnPropZonesChanged);
            SingletonManager<GridManager>.Instance.OnCellUpdated.RemoveListener(self.EVENT_OnCellUpdated);
            GlobalEvents.OnZoneCellModified.RemoveListener(self.EVENT_OnZoneChanged);
        }

        [Restores(T, "EVENT_OnPropZonesChanged")]
        public static void EVENT_OnPropZonesChanged(RuntimeSpawnZoneData self, int a_actorId, HashSet<int> a_prevZones, HashSet<int> a_newZones) => self.SetDirty(a_actorId);

        [Restores(T, "EVENT_OnZoneChanged")]
        public static void EVENT_OnZoneChanged(RuntimeSpawnZoneData self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) => self.SetDirty(a_zoneId);

        [Restores(T, "EVENT_OnPropMoved")]
        public static void EVENT_OnPropMoved(RuntimeSpawnZoneData self, int a_actorId, LevelPosition a_levelPosition) => self.SetDirty(a_actorId);

        [Restores(T, "EVENT_OnCellUpdated")]
        public static void EVENT_OnCellUpdated(RuntimeSpawnZoneData self, LevelData.Level a_level, int a_cellIndex) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[a_cellIndex];
            foreach (int actorId in cell.Actors) self.SetDirty(actorId);
            foreach (SpawnZoneCache cache in self.Cache.Values) {
                if (cache.Level.LevelIndex != a_level.LevelIndex) continue;
                if (!cache.OwnedCells.Contains(a_cellIndex)) continue;
                self.SetDirty(cache.Owner);
            }
        }

        [Restores(T, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(RuntimeSpawnZoneData self, Actor a_actor) {
            if (Actor.__f_m_actorType(a_actor) is PropActorType) self.TryAddSpawnZone(Actor.__f_m_id(a_actor));
        }

        [Restores(T, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(RuntimeSpawnZoneData self, int a_actorId) {
            if (!self.Cache.TryGetValue(a_actorId, out SpawnZoneCache cache)) return;
            SpawnZoneCache.Pool.Return(cache);
            self.Cache.Remove(a_actorId);
        }

        [Restores(T, "AddExisting")]
        public static void AddExisting(RuntimeSpawnZoneData self) {
            if (!self.HasData) return;
            // inlined Data.get_PropTypes
            foreach (PropActorType propType in SpawnZoneRuleCollection.Data.__f_m_data(RuntimeSpawnZoneData.__f_m_rules(self)).Keys) {
                if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(propType, out HashSet<int> actors)) continue;
                foreach (int actorId in actors) self.TryAddSpawnZone(actorId);
            }
        }

        [Restores(T, "TryAddSpawnZone")]
        public static void TryAddSpawnZone(RuntimeSpawnZoneData self, int a_actorId) {
            if (!self.HasData) return;
            if (SpawnZoneModule.Component.Components.Has(a_actorId)) return;
            using (ThreadSafeListPool<SpawnZoneData>.Get(out List<SpawnZoneData> rules)) {
                if (!RuntimeSpawnZoneData.__f_m_rules(self).TryGetRulesForActor(a_actorId, ref rules)) return;
                if (!DynamicSpawnZoneComponent.Components.Has(a_actorId))
                    DynamicSpawnZoneComponent.Components.Add(a_actorId, default(DynamicSpawnZoneComponent), false, false);
                self.TryCache(a_actorId, rules);
            }
        }

        [Restores(T, "TryCache", IsStatic = false)]
        public static void TryCache(RuntimeSpawnZoneData self, int a_actorId) {
            if (self.Cache.ContainsKey(a_actorId)) return;
            using (RuntimeSpawnZoneData.__f_s_tryCache().Auto())
                self.TryAddSpawnZone(a_actorId);
        }

        [Restores(T, "TryCache", IsStatic = false)]
        public static void TryCacheData(RuntimeSpawnZoneData self, int a_actorId, List<SpawnZoneData> a_data) {
            if (self.Cache.ContainsKey(a_actorId)) return;
            SpawnZoneCache cache = SpawnZoneCache.Pool.__f_s_pool().Get(); // inlined Pool.Get
            // inlined SpawnZoneCache.Set
            cache.Owner = a_actorId;
            if (cache.Data == null) cache.Data = new List<SpawnZoneData>();
            cache.Data.Clear();
            cache.Data.AddRange(a_data);
            cache.CacheOwnedCells();
            self.Cache.Add(a_actorId, cache);
        }

        [Restores(T, "SetDirty")]
        public static void SetDirty(RuntimeSpawnZoneData self, int a_actorId) {
            if (!self.Cache.ContainsKey(a_actorId)) return;
            RuntimeSpawnZoneData.__f_m_dirtyActors(self).Add(a_actorId);
        }

        [Restores(T, "RefreshDirty")]
        public static void RefreshDirty(RuntimeSpawnZoneData self) {
            HashSet<int> dirty = RuntimeSpawnZoneData.__f_m_dirtyActors(self);
            if (dirty.Count == 0) return;
            using (ThreadSafeListPool<int>.Get(out List<int> keep)) {
                foreach (int actorId in dirty) {
                    if (!DisabledActors.IsActionsModuleActive(actorId, true)) {
                        keep.Add(actorId);
                        continue;
                    }
                    if (!self.Cache.TryGetValue(actorId, out SpawnZoneCache cache)) continue;
                    // inlined SpawnZoneCache.RefreshDirty
                    cache.Clear();
                    cache.CacheOwnedCells();
                }
                dirty.Clear();
                dirty.AddAll(keep);
            }
        }

        [Restores(T, "TrySpawn")]
        public static void TrySpawn(RuntimeSpawnZoneData self, int a_actorId, int a_currentMinute, ref CalendarTime a_time) {
            if (!self.Cache.TryGetValue(a_actorId, out SpawnZoneCache cache)) return;
            bool changed = false;
            DynamicSpawnZoneComponent spawnZoneC = DynamicSpawnZoneComponent.Components.Get(a_actorId);
            for (int i = 0; i < cache.Data.Count; i++) {
                SpawnZoneData data = cache.Data[i];
                // inlined SpawnZoneData.get_IsValid
                if (data.Disabled || data.Timing == null || data.SpawnTable == null || data.SpawnTable.NumOptions == 0) continue;
                int nextSpawnMinute = 0;
                if (spawnZoneC.NextSpawnMinute != null)
                    nextSpawnMinute = CollectionExtensions.GetValueOrDefault(spawnZoneC.NextSpawnMinute, SpawnZoneData.__f_m_uid(data));
                using (RuntimeSpawnZoneData.__f_s_isTimeForSpawn().Auto()) {
                    // inlined SpawnZoneTimingRule.IsTimeForSpawn(int, int, ref CalendarTime)
                    SpawnZoneTimingRule timing = data.Timing;
                    if (nextSpawnMinute > a_currentMinute || !timing.IsTimeForSpawn(ref a_time)) continue;
                }
                using (RuntimeSpawnZoneData.__f_s_doSpawn().Auto()) {
                    if (nextSpawnMinute > 0
                        || (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor) && Actor.__f_m_staticUID(actor).IsValid()))
                        data.DoSpawn(ref cache, ref spawnZoneC, a_currentMinute, ref a_time);
                }
                if (spawnZoneC.NextSpawnMinute == null) spawnZoneC.NextSpawnMinute = new Dictionary<UID, int>();
                spawnZoneC.NextSpawnMinute[SpawnZoneData.__f_m_uid(data)] = SpawnZoneTimingRule.__f_m_spawnTick(data.Timing) + a_currentMinute;
                changed = true;
            }
            if (changed) DynamicSpawnZoneComponent.Components.Commit(spawnZoneC, true);
        }
    }
}
