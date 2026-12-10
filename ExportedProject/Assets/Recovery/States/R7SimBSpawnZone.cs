using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.Sim.Systems;
using Core.SpawnZoning;
using Core.Story;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.SpawnZoneSystem (legacy SpawnZoneModule spawning + dynamic spawn zones + despawn), translated from
    // isil-annotated/SpawnZoneSystem.txt. The dynamic path forwards to Core.SpawnZoning.RuntimeSpawnZoneData (still placeholders).
    public static class R7SimBSpawnZone {
        const string T = "Core.Sim.Systems.SpawnZoneSystem";

        [Restores(T, ".ctor")]
        public static void Ctor(SpawnZoneSystem self) {
            SpawnZoneSystem.__f_m_coordinateCache(self) = new List<Vector2Int>();
            // base("Spawn Zones"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Spawn Zones";
            self.ProfileMarker = new ProfilerMarker("Spawn Zones System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            SpawnZoneSystem.__f_s_dynamic() = new ProfilerMarker("Dynamic");
            SpawnZoneSystem.__f_s_despawn() = new ProfilerMarker("Despawn");
        }

        // No base call natively. RuntimeSpawnZoneData..ctor is inlined (m_dirtyActors, Cache, LastDespawnIndex = -1).
        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(SpawnZoneSystem self, bool a_isNewGame) {
            var data = new RuntimeSpawnZoneData();
            RuntimeSpawnZoneData.__f_m_dirtyActors(data) = new HashSet<int>();
            data.Cache = new Dictionary<int, SpawnZoneCache>();
            data.LastDespawnIndex = -1;
            data.CacheRules();
            data.AddEventListeners();
            data.AddExisting();
            SingletonManager<RuntimeDataManager>.Instance.AddData(data);
        }

        [Restores(T, "TickInternal")]
        public static void TickInternal(SpawnZoneSystem self) {
            double totalSeconds = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).TotalTimeInSeconds;
            int currentMinute = (int)Math.Floor(totalSeconds / (double)SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute);
            CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data;
            int currentHour = (int)Math.Floor(totalSeconds / (double)(calendar.MinutesPerHour * calendar.SecondsPerMinute));
            self.TickLegacy(currentHour);
            using (SpawnZoneSystem.__f_s_dynamic().Auto())
                self.TickDynamicSpawnZones(currentMinute);
            using (SpawnZoneSystem.__f_s_despawn().Auto())
                self.TickDespawn(currentMinute);
        }

        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(SpawnZoneSystem self) => AsyncSpawnZoneCalculation.CancelAllRequests();

        [Restores(T, "TickLegacy")]
        public static void TickLegacy(SpawnZoneSystem self, int a_currentHour) {
            self.Data.ActorCache.Clear();
            SpawnZoneModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                SpawnZoneModule.Component zoneC = SpawnZoneModule.Component.Components.Get(actorId);
                bool changed = false;
                SpawnZoneModule source = zoneC.Source;
                List<int> lastSpawnHour = zoneC.LastSpawnHour;
                SpawnZoneModule.SpawnInfo[] infos = SpawnZoneModule.__f_m_spawnInfos(source);
                for (int i = 0; i < infos.Length; i++) {
                    if (i > lastSpawnHour.Count - 1) {
                        lastSpawnHour.Insert(i, 0);
                        changed = true;
                    }
                    int lastHour = lastSpawnHour[i];
                    SpawnZoneModule.SpawnInfo info = infos[i];
                    if (info.RequiresFlag && !SingletonManager<StoryManager>.Instance.IsFlagActive(info.Flag)) continue;
                    // Inlined SpawnInfo.IsValidTime(a_currentHour, lastHour).
                    int rate = SpawnZoneModule.SpawnInfo.__f_m_spawnRateInHours(ref info);
                    if (rate == 0 || a_currentHour - lastHour < rate) continue;
                    self.DoSpawn(actorId, info);
                    lastSpawnHour[i] = a_currentHour;
                    changed = true;
                }
                if (changed) SpawnZoneModule.Component.Components.Commit(zoneC, true);
            }
        }

        [Restores(T, "DoSpawn")]
        public static void DoSpawn(SpawnZoneSystem self, int a_actorId, SpawnZoneModule.SpawnInfo a_spawnInfo) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(a_actorId);
            LevelPosition spawnerPos = PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref spawnerPos).LevelIndex];
            int toSpawn = a_spawnInfo.MaxSpawnedPerIteration;
            List<Vector2Int> coords = SpawnZoneSystem.__f_m_coordinateCache(self);
            coords.Clear();
            coords.AddRange(footprintC.Footprint); // inlined get_Footprint
            if (a_spawnInfo.MaxPerZone > 0) {
                int active = self.CalculateActiveSpawns(a_actorId, a_spawnInfo, grid, coords);
                int remaining = a_spawnInfo.MaxPerZone - active;
                if (remaining < 0) remaining = 0;
                if (toSpawn >= remaining) toSpawn = remaining;
            }
            if (toSpawn <= 0) return;
            Rando.transitory.RandomizeList(coords); // inlined
            foreach (Vector2Int coord in coords) {
                if (Rando.transitory.Next(0, a_spawnInfo.SpawnChance.y) + 1 > a_spawnInfo.SpawnChance.x) continue;
                ActorType[] types = a_spawnInfo.ActorsToSpawn;
                if (types == null) continue;
                ActorType type = types[Rando.transitory.Next(0, types.Length)];
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                var proxy = new PotentialActorProxy(type, 0, new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid)), -1);
                if (!ActorUtils.CanPlaceActorInCell(ref proxy, cell, false, false, -1, null)) continue;
                LevelPosition spawnPos = spawnerPos;
                spawnPos.Set(new Vector3(coord.x, 0f, coord.y)); // inlined LevelPosition.Set
                // Inlined ActorManager.CreateActorWithPosition(type, spawnPos) with its default arguments.
                SingletonManager<ActorManager>.Instance.CreateActorWithPosition(type, spawnPos);
                toSpawn--;
                if (toSpawn <= 0) return;
            }
        }

        [Restores(T, "CalculateActiveSpawns")]
        public static int CalculateActiveSpawns(SpawnZoneSystem self, int a_actorId, SpawnZoneModule.SpawnInfo a_spawnInfo, GridManager.Grid a_grid, List<Vector2Int> a_coordinateCache) {
            int count = 0;
            foreach (Vector2Int coord in a_coordinateCache) {
                if (!a_grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                foreach (int actorId in cell.Actors) {
                    if (a_spawnInfo.ActorsToSpawn == null) continue;
                    if (a_spawnInfo.ActorsToSpawn.Contains(SingletonManager<ActorManager>.Instance.GetActorType(actorId))) count++;
                }
            }
            return count;
        }

        [Restores(T, "TickDynamicSpawnZones")]
        public static void TickDynamicSpawnZones(SpawnZoneSystem self, int a_currentMinute) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out RuntimeSpawnZoneData data)) return;
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);
            data.RefreshDirty();
            self.Data.ActorCache.Clear();
            DynamicSpawnZoneComponent.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                if (!DisabledActors.IsActionsModuleActive(actorId, true)) continue;
                data.TryCache(actorId);
                data.TrySpawn(actorId, a_currentMinute, ref time);
            }
        }

        // Native inlines TryDespawn (same body).
        [Restores(T, "TickDespawn")]
        public static void TickDespawn(SpawnZoneSystem self, int a_currentMinute) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out RuntimeSpawnZoneData data)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> outputs)) {
                SpawnZoneOutputComponent.Components.GetActors(outputs);
                if (outputs.Count == 0) return;
                if (data.LastDespawnIndex < 0) data.LastDespawnIndex = outputs.Count - 1;
                int max = outputs.Count - 1;
                int index = data.LastDespawnIndex;
                data.LastDespawnIndex = index < 0 ? 0 : (index > max ? max : index);
                bool despawned = false;
                while (data.LastDespawnIndex >= 0 && !despawned) {
                    int actorId = outputs[data.LastDespawnIndex];
                    SpawnZoneOutputComponent outputC = SpawnZoneOutputComponent.Components.Get(actorId);
                    despawned = self.TryDespawn(actorId, a_currentMinute, ref outputC);
                    data.LastDespawnIndex--;
                }
            }
        }

        // ---------------- leaf outside the area (rule 4) ----------------

        [Restores("Core.Actors.Modules.SpawnZoneModule/SpawnInfo", "IsValidTime")]
        public static bool SpawnInfo_IsValidTime(ref SpawnZoneModule.SpawnInfo self, int a_currentHours, int a_lastSpawnTime) {
            int rate = SpawnZoneModule.SpawnInfo.__f_m_spawnRateInHours(ref self);
            if (rate == 0) return false;
            return a_currentHours - a_lastSpawnTime >= rate;
        }

        [Restores(T, "TryDespawn")]
        public static bool TryDespawn(SpawnZoneSystem self, int a_actorId, int a_currentMinute, ref SpawnZoneOutputComponent a_component) {
            if (!a_component.ResolveRuleData(out SpawnZoneData ruleData)) return false;
            if (!ruleData.MaxLifeInMinutes.Override) return false;
            if (a_currentMinute < OverrideValue<int>.__f_m_value(ref ruleData.MaxLifeInMinutes) + a_component.SpawnTimeInMinutes) return false;
            if (LogicSystem.IsAnythingInteractingWith(a_actorId)) return false;
            if (!DisabledActors.CanProcessActions(a_actorId, false)) return false;
            SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
            return true;
        }
    }
}
