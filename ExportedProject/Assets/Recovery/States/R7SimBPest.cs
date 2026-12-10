using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Assets;
using Core.Calendar;
using Core.Common;
using Core.Data;
using Core.Events;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.Items;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Sim;
using Core.Sim.Systems;
using Core.Story;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.PestSystem (garbird spawning) + PestModule.Component leftovers, translated from isil-annotated/PestSystem*.txt,
    // PestModule_NestedType_Component.txt and the objdis output of PestSystem::SpawnPest (cell search bounds +-2f, width 4f).
    public static class R7SimBPest {
        const string T = "Core.Sim.Systems.PestSystem";
        const string TD = "Core.Sim.Systems.PestSystem/PestSystemData";
        const string PM = "Core.Actors.Modules.PestModule/Component";

        static PestSystem.PestSystemData Data(PestSystem self) => SimSystem<PestSystem.PestSystemData>.__f_m_instanceData(self);

        // Inlined GridManager.Instance.m_indexToGrid[GameDataManager.Instance.m_worldInstanceData.m_primaryLevelData.LevelIndex].
        static GridManager.Grid PrimaryGrid() {
            LevelData primary = GameModeData.Instance.__f_m_primaryLevelData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            return SingletonManager<GridManager>.Instance.m_indexToGrid[primary.LevelIndex];
        }

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(PestSystem self) {
            self.NumGarbageOnFloor = 3;
            self.TimeSpendOnFloorInHours = 1;
            self.NumMaintSplats = 3;
            self.HoursBetweenSpawns = 4;
            self.ThresholdMetRequiredCount = 1;
            // base("Pests"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Pests";
            self.ProfileMarker = new ProfilerMarker("Pests System");
        }

        // Native: InstanceData..ctor() only.
        [Restores(TD, ".ctor")]
        public static void Data_Ctor(PestSystem.PestSystemData self) { }

        // ---------------- lifecycle ----------------

        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(PestSystem self, bool a_isNewGame) {
            self.__base_OnGameStartInternal(a_isNewGame);
            LogicSystem.OnScheduledLogicTerminated.AddListener(self.EVENT_OnTerminated);
            GlobalEvents.OnHitByVehicle.AddListener(self.EVENT_OnHitByVehicle);
        }

        // No base call natively.
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(PestSystem self) {
            LogicSystem.OnScheduledLogicTerminated.RemoveListener(self.EVENT_OnTerminated);
            GlobalEvents.OnHitByVehicle.RemoveListener(self.EVENT_OnHitByVehicle);
        }

        [Restores(T, "EVENT_OnTerminated")]
        public static void EVENT_OnTerminated(PestSystem self, int a_agentId, int a_logicId) => self.TryIncrementShooCount(a_agentId);

        [Restores(T, "EVENT_OnHitByVehicle")]
        public static void EVENT_OnHitByVehicle(PestSystem self, int a_agentId) => self.TryIncrementShooCount(a_agentId);

        [Restores(T, "TryIncrementShooCount")]
        public static void TryIncrementShooCount(PestSystem self, int a_actorId) {
            if (PestModule.Component.Components.TryGet(a_actorId, out PestModule.Component pestC)) {
                pestC.ShooCount++;
                pestC.Commit(true);
            }
        }

        // ---------------- hourly tick ----------------

        // No base call natively. IsValidSpawnTime and IsAtPestCap are inlined.
        [Restores(T, "OnNewHourInternal")]
        public static void OnNewHourInternal(PestSystem self, int a_old, int a_new, CalendarTime a_newTime) {
            if (!SingletonManager<StoryManager>.Instance.IsFlagActive(self.EnableFlag)) return;
            self.TryDespawnPests(a_new);
            PestSystem.PestSystemData data = Data(self);
            if (a_new - self.HoursBetweenSpawns < data.LastSpawnTimeInHours) return;
            if (SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(self.GarbirdActorType, out HashSet<int> garbirds)
                && garbirds.Count >= self.MaxGarbirds)
                return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> pooled)) {
                HashSet<int> floorGarbage = pooled;
                int hours = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).HourCount;
                if (!self.IsStaleGarbageCountOverThreshold(hours, self.NumGarbageOnFloor, self.TimeSpendOnFloorInHours, ref floorGarbage)
                    && !self.AreDirtyCellsOverThreshold(self.NumMaintSplats)) {
                    Data(self).FilthThresholdMetCount = 0;
                    return;
                }
                if (!self.PlayerIsOnPestCheckLevel()) return;
                Data(self).FilthThresholdMetCount++;
                if (Data(self).FilthThresholdMetCount < self.ThresholdMetRequiredCount) return;
                self.SpawnPest(a_new, ref floorGarbage);
                Data(self).LastSpawnTimeInHours = a_new;
                Data(self).FilthThresholdMetCount = 0;
            }
        }

        [Restores(T, "PlayerIsOnPestCheckLevel")]
        public static bool PlayerIsOnPestCheckLevel(PestSystem self) {
            foreach (int actorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                PositionModule.Component posC = PositionModule.Component.Components.Get(actorId);
                LevelData.Level level = LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC));
                LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(level.LevelIndex, null);
                if (levelData.m_checkForPests || levelData.LevelCategory == ELevelDataCategory.DEBUG) return true;
            }
            return false;
        }

        [Restores(T, "TryDespawnPests")]
        public static void TryDespawnPests(PestSystem self, int a_new) {
            using (ThreadSafeListPool<int>.Get(out List<int> pests)) {
                PestModule.Component.Components.GetActors(pests);
                foreach (int actorId in pests) {
                    if (!PestModule.Component.Components.TryGet(actorId, out PestModule.Component pestC)) continue;
                    if (pestC.Source.DespawnTimeInHours <= 0) continue;
                    int spawnHour = pestC.SpawnHour;
                    if (spawnHour == 0) pestC.SpawnHour = a_new;
                    if (pestC.SpawnHour + pestC.Source.DespawnTimeInHours <= a_new)
                        pestC.ShooCount = pestC.Source.NumShoosUntilLeaveTown;
                    else if (spawnHour != 0)
                        continue;
                    pestC.Commit(true);
                }
            }
        }

        [Restores(T, "IsValidSpawnTime")]
        public static bool IsValidSpawnTime(PestSystem self, int a_hour) => a_hour - self.HoursBetweenSpawns >= Data(self).LastSpawnTimeInHours;

        [Restores(T, "IsAtPestCap")]
        public static bool IsAtPestCap(PestSystem self) {
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(self.GarbirdActorType, out HashSet<int> garbirds)) return false;
            return garbirds.Count >= self.MaxGarbirds;
        }

        [Restores(T, "MeetsPestSpawnRequirements")]
        public static bool MeetsPestSpawnRequirements(PestSystem self, ref HashSet<int> a_floorGarbageActors) {
            int hours = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).HourCount;
            if (self.IsStaleGarbageCountOverThreshold(hours, self.NumGarbageOnFloor, self.TimeSpendOnFloorInHours, ref a_floorGarbageActors)) return true;
            return self.AreDirtyCellsOverThreshold(self.NumMaintSplats);
        }

        [Restores(T, "IsStaleGarbageCountOverThreshold")]
        public static bool IsStaleGarbageCountOverThreshold(PestSystem self, int a_currentTimeInHours, int a_threshold, int a_floorTime, ref HashSet<int> a_floorGarbageActors) {
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(self.GarbageActorType, out HashSet<int> garbage)) return false;
            GameData_ItemDropTime dropTimes = SingletonManager<GameDataManager>.Instance.GetData<GameData_ItemDropTime>();
            if (dropTimes == null) return false;
            foreach (int actorId in garbage) {
                if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component posC)) continue;
                LevelData primary = GameModeData.Instance.__f_m_primaryLevelData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
                if (primary.LevelIndex != LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)).LevelIndex) continue;
                int droppedTime = dropTimes.GetDroppedTime(actorId);
                if (droppedTime <= 0) continue;
                if (a_currentTimeInHours - droppedTime <= a_floorTime) continue;
                a_floorGarbageActors.Add(actorId);
            }
            return a_floorGarbageActors.Count >= a_threshold;
        }

        [Restores(T, "AreDirtyCellsOverThreshold")]
        public static bool AreDirtyCellsOverThreshold(PestSystem self, int a_threshold) {
            if (MaintenanceSystem.Instance == null) return false;
            GridManager.Grid grid = PrimaryGrid();
            if (grid == null) return false;
            if (!(MaintenanceSystem.Instance.Data is MaintenanceSystem.InstData maintData)) return false;
            if (!MaintenanceSystem.InstData.__f_m_dirtyCells(maintData).TryGetValue(Grid2D.__f_m_level(grid), out HashSet<int> _)) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> pooled)) {
                HashSet<int> dirtyCells = pooled;
                maintData.FilteredDirtyCells(1, Grid2D.__f_m_level(grid), ref dirtyCells);
                return dirtyCells.Count > a_threshold;
            }
        }

        [Restores(T, "SpawnPest")]
        public static bool SpawnPest(PestSystem self, int a_hour, ref HashSet<int> a_floorGarbageActors) {
            using (ThreadSafeListPool<int>.Get(out List<int> candidates)) {
                GarbageBinModule.Component.Components.GetActors(candidates);
                candidates.AddRange(a_floorGarbageActors);
                candidates.Shuffle();
                GridManager.Grid grid = PrimaryGrid();
                if (grid == null) return false;
                using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                    foreach (int candidateId in candidates) {
                        if (!PositionModule.Component.Components.TryGet(candidateId, out PositionModule.Component posC)) continue;
                        ref LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                        if (LevelPosition.__f_m_level(ref levelPos) != Grid2D.__f_m_level(grid)) continue;
                        cells.Clear();
                        Vector3 pos = levelPos.WorldPosition; // inlined: m_localOffsetRotation == 0 ? Raw : Rotated
                        float xMin = pos.x - 2f;
                        float zMin = pos.z - 2f;
                        int minX = Mathf.FloorToInt(xMin);
                        int minZ = Mathf.FloorToInt(zMin);
                        int maxX = Mathf.CeilToInt(xMin + 4f);
                        int maxZ = Mathf.CeilToInt(zMin + 4f);
                        for (int z = minZ; z < maxZ; z++) {
                            if (z < 0 || z >= grid.Height) continue;
                            for (int x = minX; x < maxX; x++) {
                                if (x < 0 || x >= grid.Width) continue;
                                // Inlined GridHelper.GetIndexForCoordinates.
                                if (GridHelper.GetIndexForCoordinates(grid, new Vector2Int(x, z), out int index))
                                    cells.Add(index);
                            }
                        }
                        cells.Shuffle();
                        foreach (int cellIndex in cells) {
                            GridCell cell = grid.UnsafeGetCellAtIndex(cellIndex);
                            TerrainType terrain = cell.Terrain;
                            if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) continue;
                            if ((int)terrain.m_allowedPathingAgents <= 1) continue;
                            if (!cell.IsFreeFromProps()) continue;
                            var spawnPos = new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid));
                            Actor pest = self.GarbirdActorType.Spawn(spawnPos);
                            if (PestModule.Component.Components.TryGet(pest.Id, out PestModule.Component pestC)) {
                                pestC.SpawnHour = a_hour;
                                pestC.Commit(true);
                            }
                            GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(pest.Id);
                            if (self.SpawnInNotification.Override) {
                                NotificationStyleSO.TextNotification notification = OverrideValue<NotificationStyleSO.TextNotification>.__f_m_value(ref self.SpawnInNotification);
                                NotificationStyleSO.TextNotification.__bf_TriggerTime(ref notification) =
                                    TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime).MinuteCount;
                                NotificationData.Add(notification);
                            }
                            return true;
                        }
                    }
                    return false;
                }
            }
        }

        // ---------------- PestModule.Component ----------------

        [Restores(PM, "SetDefaultValues")]
        public static void PestC_SetDefaultValues(ref PestModule.Component self) { }

        // Native (shared generic default): returns a_default.
        [Restores(PM, "GetValue")]
        public static T1 PestC_GetValue<T1>(ref PestModule.Component self, string a_command, T1 a_default) => a_default;
    }
}
