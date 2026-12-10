using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Core.Actors.Modules;
using Core.Audio;
using Core.Calendar;
using Core.Grids;
using Core.Level;
using Core.Maintenance;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Sim;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Pool;
using CellKey = Core.Sim.Systems.MaintenanceSystem.InstData.MaintenanceCellKey;
using InstData = Core.Sim.Systems.MaintenanceSystem.InstData;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States {
    // Maintenance (terrain dirt / damage): the MaintenanceSystem sim system, its per-level cell data and the
    // MaintenanceSplatPool that shows dirt/damage decals on visible terrain cells.
    //
    // MaintenanceSystem is one of the [SerializeReference] systems of the SimConfig asset; Unity runs its
    // default ctor while loading the asset, and that ctor is what assigns MaintenanceSystem.Instance and
    // IMaintenanceSystem.Get. SimManager.Init (RestoredWorldInit) registers it and creates its InstData,
    // SimManager.OnGamePreStart calls OnGameReadyInternal, SimManager.DoUpdate ticks it.
    //
    // Not restored (placeholders): MaintenanceSystem.TickInternal and everything below it (decay, mounds,
    // cleaning, repair props, distribution patches, dirty-cell bookkeeping, network sends), ValidateCells,
    // PruneOrphanedActorData, UpdateActorPosition and the serializers. Cells therefore never leave CLEAN yet.
    public static class RestoredMaintenance {
        const string MS = "Core.Sim.Systems.MaintenanceSystem";
        const string ID = "Core.Sim.Systems.MaintenanceSystem/InstData";
        const string KEY = "Core.Sim.Systems.MaintenanceSystem/InstData/MaintenanceCellKey";
        const string POOL = "MaintenanceSplatPool";

        const BindingFlags AnyField = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static InstData Inst(MaintenanceSystem self) => SimSystem<InstData>.__f_m_instanceData(self);

        // ================================================================ Sim framework (creation / tick path)

        // Field initialisers; every system's instance data derives from this and chains here.
        [Restores("Core.Sim.Systems.SimSystem/InstanceData", ".ctor")]
        public static void InstanceData_Ctor(SimSystem.InstanceData self) {
            self.ActorCache = new List<int>();
            self.LocalTime = new TimeManager.LocalTimeTicker();
        }

        [Restores("Core.Sim.Systems.SimSystem`1", "get_Data")]
        public static SimSystem.InstanceData SimSystemT_get_Data<T>(SimSystem<T> self) where T : SimSystem.InstanceData, new() =>
            SimSystem<T>.__f_m_instanceData(self);

        [Restores("Core.Sim.SimManager", "OnGamePreStart")]
        public static void SimManager_OnGamePreStart(SimManager self, bool a_isNewGame) {
            self.__base_OnGamePreStart(a_isNewGame);
            CustomPlayerLoopSystem.OnBeforeEverythingUpdate.AddListenerInsert(new Action(self.OnEarlyUpdate));
            CustomPlayerLoopSystem.OnPostLateUpdate.AddListener(new Action(self.OnPreLateUpdate));
            foreach (var system in SimManager.__bf_Systems(self)) {
                if (system.m_enabled) system.OnGameReadyInternal(a_isNewGame);
            }
        }

        [Restores("Core.Sim.SimManager", "DoUpdate")]
        public static void SimManager_DoUpdate(SimManager self, float a_deltaTime) {
            self.m_dtUpdate = a_deltaTime;
            self.DoUpdateInternal(a_deltaTime, false);
        }

        // Ticks every system whose CanRunOnThread matches a_inThread (the sim thread calls this with true).
        [Restores("Core.Sim.SimManager", "DoUpdateInternal")]
        public static void SimManager_DoUpdateInternal(SimManager self, float a_deltaTime, bool a_inThread) {
            self.__base_DoUpdate(a_deltaTime);
            var systems = SimManager.__bf_Systems(self);
            int maxGroupTickIndex = -1;
            if (NetworkState.IsHostMachine) {
                foreach (var system in systems) {
                    if (system.m_tickRateGroupIndex > maxGroupTickIndex) maxGroupTickIndex = system.m_tickRateGroupIndex;
                }
            }
            foreach (var system in systems) {
                if (system.CanRunOnThread != a_inThread) continue;
                if (system.CanTick(maxGroupTickIndex)) {
                    using (system.ProfileMarker.Auto()) {
                        if (SimManager.StoreTimings) self.m_stopwatch.Restart();
                        system.Tick();
                        if (SimManager.StoreTimings) {
                            self.m_stopwatch.Stop();
                            self.AddTiming(system, self.m_stopwatch.ElapsedMilliseconds);
                        }
                    }
                } else if (SimManager.StoreTimings) {
                    self.AddTiming(system, 0L);
                }
            }
        }

        // The group index argument is unused natively.
        [Restores("Core.Sim.Systems.SimSystem", "CanTick")]
        public static bool SimSystem_CanTick(SimSystem self, int a_maxGroupTickIndex) {
            if (self.Data == null || !self.m_enabled) return false;
            self.Data.TimeUntilNextTick--;
            if (self.Data.TimeUntilNextTick > 0) return false;
            self.Data.TimeUntilNextTick = self.m_tickRate;
            return true;
        }

        [Restores("Core.Sim.Systems.SimSystem", "Tick")]
        public static void SimSystem_Tick(SimSystem self) {
            self.Data.LocalTime.UpdateTime(); // inlined in native
            self.TickInternal();
        }

        // The systems that natively tick on the sim thread (SimManager.OnPreLateUpdate / ThreadExecute, not
        // restored). Their placeholder getters returned false, which would move them onto the main-thread pass above.
        [Restores("Core.Actors.Makers.MakerSystem", "get_CanRunOnThread")]
        public static bool MakerSystem_get_CanRunOnThread(Core.Actors.Makers.MakerSystem self) => true;

        [Restores("Core.Sim.Systems.ActorEventSystem", "get_CanRunOnThread")]
        public static bool ActorEventSystem_get_CanRunOnThread(ActorEventSystem self) => true;

        [Restores("Core.Sim.Systems.ForageSystem", "get_CanRunOnThread")]
        public static bool ForageSystem_get_CanRunOnThread(ForageSystem self) => true;

        [Restores("Core.Sim.Systems.MoveSystem", "get_CanRunOnThread")]
        public static bool MoveSystem_get_CanRunOnThread(MoveSystem self) => true;

        [Restores("Core.Sim.Systems.RoutingSystem", "get_CanRunOnThread")]
        public static bool RoutingSystem_get_CanRunOnThread(RoutingSystem self) => true;

        [Restores("Core.Sim.Systems.ScheduleSystem", "get_CanRunOnThread")]
        public static bool ScheduleSystem_get_CanRunOnThread(ScheduleSystem self) => true;

        [Restores("Core.Sim.Systems.StatSystem", "get_CanRunOnThread")]
        public static bool StatSystem_get_CanRunOnThread(StatSystem self) => true;

        [Restores("Core.Sim.Systems.VehicleSystem", "get_CanRunOnThread")]
        public static bool VehicleSystem_get_CanRunOnThread(VehicleSystem self) => true;

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "UpdateTime")]
        public static void LocalTimeTicker_UpdateTime(TimeManager.LocalTimeTicker self) =>
            LocalTimeTicker_UpdateTimeTo(self, SingletonManager<CalendarManager>.Instance.m_time.TotalTimeInSeconds);

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "UpdateTime")]
        public static void LocalTimeTicker_UpdateTimeTo(TimeManager.LocalTimeTicker self, double a_calendarTimeInSeconds) {
            var data = SingletonManager<CalendarManager>.Instance.m_data;
            ref var time = ref TimeManager.LocalTimeTicker.__f_m_calendarTime(self);
            double previous = time.TotalTimeInSeconds;
            time.TotalTimeInSeconds = a_calendarTimeInSeconds;
            float deltaMinutes;
            if (previous == 0.0) {
                time.LastDeltaSeconds = 0f;
                deltaMinutes = 0f;
            } else {
                time.LastDeltaSeconds = (float)(a_calendarTimeInSeconds - previous);
                deltaMinutes = time.LastDeltaSeconds / data.SecondsPerMinute;
            }
            time.LastDeltaMinutes = deltaMinutes;
            time.Refresh(data);
        }

        // ================================================================ MaintenanceSystem

        [Restores(MS, ".cctor")]
        public static void MaintenanceSystem_Cctor() {
            var t = typeof(MaintenanceSystem);
            // static readonly: only writable through reflection from outside the real .cctor
            t.GetField("TimeDecayNumCellsPerFrame", AnyField).SetValue(null, 10);
            t.GetField("DistributionNumCellsToSearchPerFrame", AnyField).SetValue(null, 100);
            t.GetField("NumDirtyCellUpdates", AnyField).SetValue(null, 100);
            MaintenanceSystem.__f_RepairRepositionThresholdSqr() = 0.01f;
            MaintenanceSystem.__f_s_timeDecay() = new ProfilerMarker("TimeDecay");
            MaintenanceSystem.__f_s_moundProcessing() = new ProfilerMarker("MoundProcessing");
            MaintenanceSystem.__f_s_calculateDirtyCells() = new ProfilerMarker("CalcDirtyCells");
            MaintenanceSystem.__f_s_validateDirtyCells() = new ProfilerMarker("ValidateDirtyCells");
        }

        [Restores(MS, ".ctor")]
        public static void MaintenanceSystem_Ctor(MaintenanceSystem self) {
            MaintenanceSystem.__f_m_grids(self) = new Dictionary<LevelData.Level, MaintenanceSystem.MaintenanceGrid>();
            self.m_levelList = new List<LevelData.Level>();
            // base("Maintenance"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Maintenance";
            self.ProfileMarker = new ProfilerMarker("Maintenance System");
            MaintenanceSystem.Instance = self;
            IMaintenanceSystem.Get = self;
        }

        [Restores(MS, "get_DataCleanFX")]
        public static AssetReference get_DataCleanFX(MaintenanceSystem self) => self.CleanFX;

        [Restores(MS, "get_DataCleanSFX")]
        public static SoundData get_DataCleanSFX(MaintenanceSystem self) => self.CleanSFX;

        [Restores(MS, "get_DataRepairFX")]
        public static AssetReference get_DataRepairFX(MaintenanceSystem self) => self.RepairFX;

        [Restores(MS, "get_DataRepairSFX")]
        public static SoundData get_DataRepairSFX(MaintenanceSystem self) => self.RepairSFX;

        [Restores(MS, "get_Grids")]
        public static Dictionary<LevelData.Level, MaintenanceSystem.MaintenanceGrid> get_Grids(MaintenanceSystem self) =>
            MaintenanceSystem.__f_m_grids(self);

        [Restores(MS, "OnGameReadyInternal")]
        public static void OnGameReadyInternal(MaintenanceSystem self, bool a_isNewGame) {
            MaintenanceSystem.Instance = self;
            IMaintenanceSystem.Get = self;
            self.m_levelList = MaintenanceSystem.__f_m_grids(self).Keys.ToList();
            self.InitDistributionTime();
            self.ValidateCells();            // placeholder
            self.PruneOrphanedActorData();   // placeholder
        }

        [Restores(MS, "Clear")]
        public static void Clear(MaintenanceSystem self) {
            MaintenanceSystem.__f_m_grids(self).Clear();
            self.m_levelList.Clear();
            Inst(self)?.Clear(); // inlined in native
            self.InitDistributionTime();
        }

        [Restores(MS, "GetMaintenanceCellState")]
        public static MaintenanceState GetMaintenanceCellState(MaintenanceSystem self, GridManager.Grid a_grid, int a_cellIndex) {
            var cell = self.GetMaintenanceCell(a_grid, a_cellIndex);
            if (cell == null) return MaintenanceState.CLEAN;
            // Cells outside a revealed distribution patch read as clean while distribution is on (uses Instance's data).
            if (!cell.Visible && MaintenanceSystem.Instance.IsDistributionOn()) return MaintenanceState.CLEAN;
            return cell.Terrain.State;
        }

        [Restores(MS, "GetMaintenanceCell")]
        public static MaintenanceSystem.MaintenanceCell GetMaintenanceCell(MaintenanceSystem self, GridManager.Grid a_grid, int a_cellIndex) {
            var grids = MaintenanceSystem.__f_m_grids(self);
            if (grids == null || !grids.TryGetValue(Grid2D.__f_m_level(a_grid), out var grid)) return null;
            return grid.Cells[a_cellIndex];
        }

        [Restores(MS, "GetActorState")]
        public static MaintenanceState GetActorState(int a_actorId) {
            var system = IMaintenanceSystem.Get;
            return system != null ? system.GetActorStateForVisual(a_actorId) : MaintenanceState.CLEAN;
        }

        [Restores(MS, "GetActorStateForVisual")]
        public static MaintenanceState GetActorStateForVisual(MaintenanceSystem self, int a_actorId) {
            if (!MaintenanceModule.Component.Components.TryGet(a_actorId, out var maintenanceC)) return MaintenanceState.CLEAN;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var posC)) return MaintenanceState.CLEAN;
            var grid = GridManager.Instance.m_indexToGrid[posC.Level.LevelIndex];
            if (grid == null) return MaintenanceState.CLEAN;
            if (!GridManager.Instance.TryGetCellForActor(a_actorId, out var gridCell)) return MaintenanceState.CLEAN;
            var cell = self.GetMaintenanceCell(grid, gridCell.Index);
            if (cell == null) return MaintenanceState.CLEAN;
            if (!cell.Visible && self.IsDistributionOn()) return MaintenanceState.CLEAN;
            return maintenanceC.MaintenanceInfo.State;
        }

        [Restores(MS, "GetMaintenanceGrid")]
        public static MaintenanceSystem.MaintenanceGrid GetMaintenanceGrid(MaintenanceSystem self, GridManager.Grid a_grid) {
            var grids = MaintenanceSystem.__f_m_grids(self);
            if (grids == null) return null;
            grids.TryGetValue(Grid2D.__f_m_level(a_grid), out var grid);
            return grid;
        }

        [Restores(MS, "AddGrid")]
        public static void AddGrid(MaintenanceSystem self, GridManager.Grid a_grid) {
            var grids = MaintenanceSystem.__f_m_grids(self);
            var level = Grid2D.__f_m_level(a_grid);
            if (grids.ContainsKey(level)) return;
            var gridCells = Grid2D<GridCell>.__f_m_cells(a_grid);
            var grid = new MaintenanceSystem.MaintenanceGrid { Cells = new MaintenanceSystem.MaintenanceCell[gridCells.Length] };
            for (int i = 0; i < gridCells.Length; i++) grid.Cells[i] = new MaintenanceSystem.MaintenanceCell();
            grids.Add(level, grid);
        }

        [Restores(MS, "RemoveGrid")]
        public static void RemoveGrid(MaintenanceSystem self, GridManager.Grid a_grid) {
            MaintenanceSystem.__f_m_grids(self).Remove(Grid2D.__f_m_level(a_grid));
            self.m_levelList.Remove(Grid2D.__f_m_level(a_grid));
        }

        [Restores(MS, "RemoveActor")]
        public static void RemoveActor(MaintenanceSystem self, int a_actorId, GridManager.Grid a_grid) {
            var data = Inst(self);
            if (data == null) return;
            InstData.__f_m_actorToCells(data).Remove(a_actorId);
            InstData.__f_m_actorSendCache(data).Remove(a_actorId);
        }

        [Restores(MS, "AddTerrainStateChangeListener")]
        public static void AddTerrainStateChangeListener(MaintenanceSystem self, Action<GridManager.Grid, int, MaintenanceState> a_callback) =>
            Inst(self).TerrainStateChanged.AddListener(a_callback);

        [Restores(MS, "RemoveTerrainStateChangeListener")]
        public static void RemoveTerrainStateChangeListener(MaintenanceSystem self, Action<GridManager.Grid, int, MaintenanceState> a_callback) =>
            Inst(self).TerrainStateChanged.RemoveListener(a_callback);

        // Picks the countdown and the random start cell of the next "distribution patch" search.
        [Restores(MS, "InitDistributionTime")]
        public static void InitDistributionTime(MaintenanceSystem self) {
            var data = Inst(self);
            if (data == null) return;
            var so = self.MaintenanceData;
            data.CurrentDistributionCountDown = Rando.global.Next(so.MinShowDistributionPatch, so.MaxShowDistributionPatch);
            var levels = self.m_levelList;
            if (levels != null && levels.Count != 0) {
                int gridIndex = Rando.global.Next(levels.Count);
                var grid = GridManager.Instance.m_indexToGrid[levels[gridIndex].LevelIndex];
                data.SearchingForDistributionGridIndex = gridIndex;
                data.SearchingForDistributionCellIndex = Rando.global.Next(Grid2D<GridCell>.__f_m_cells(grid).Length);
            } else {
                data.SearchingForDistributionGridIndex = 0;
                data.SearchingForDistributionCellIndex = 0;
            }
            data.StartingSearchingForDistributionGridIndex = data.SearchingForDistributionGridIndex;
            data.StartingSearchingForDistributionCellIndex = data.SearchingForDistributionCellIndex;
            data.DistributionSearchCount = 0;
            data.BestDistributionCellIndex = -1;
            data.BestDistributionGridIndex = -1;
            data.BestPercentageDirtyOrDamaged = 0f;
        }

        [Restores(MS, "IsDistributionOn")]
        public static bool IsDistributionOn(MaintenanceSystem self) {
            var so = self.MaintenanceData;
            return so.MinShowDistributionPatch >= 0 && so.MaxShowDistributionPatch > 0 && so.DistributionPatchCellRadius > 0;
        }

        // ---------------------------------------------------------------- nested data types

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceCell", ".ctor")]
        public static void MaintenanceCell_Ctor(MaintenanceSystem.MaintenanceCell self) {
            self.Terrain = new MaintenanceSystem.MaintenanceInfo();
        }

        [Restores(ID, ".ctor")]
        public static void InstData_Ctor(InstData self) {
            self.PendingCleans = new Dictionary<LevelData.Level, HashSet<int>>();
            InstData.__f_m_dirtyCells(self) = new Dictionary<LevelData.Level, HashSet<int>>();
            InstData.__f_m_actorToCells(self) = new Dictionary<int, HashSet<int>>();
            InstData.__f_m_mounds(self) = new List<int>();
            self.Enabled = true;
            // public readonly field: no accessor
            typeof(InstData).GetField("TerrainStateChanged", AnyField)
                .SetValue(self, new Callback<GridManager.Grid, int, MaintenanceState>());
            InstData.__f_m_sendCache(self) = new Dictionary<CellKey, MaintenanceState>();
            InstData.__f_m_actorSendCache(self) = new Dictionary<int, MaintenanceState>();
        }

        [Restores(ID, "get_DirtyCells")]
        public static Dictionary<LevelData.Level, HashSet<int>> InstData_get_DirtyCells(InstData self) => InstData.__f_m_dirtyCells(self);

        [Restores(ID, "get_ActorToFootprintCells")]
        public static Dictionary<int, HashSet<int>> InstData_get_ActorToFootprintCells(InstData self) => InstData.__f_m_actorToCells(self);

        [Restores(ID, "get_Mounds")]
        public static List<int> InstData_get_Mounds(InstData self) => InstData.__f_m_mounds(self);

        [Restores(ID, "get_SendCache")]
        public static Dictionary<CellKey, MaintenanceState> InstData_get_SendCache(InstData self) => InstData.__f_m_sendCache(self);

        [Restores(ID, "get_ActorSendCache")]
        public static Dictionary<int, MaintenanceState> InstData_get_ActorSendCache(InstData self) => InstData.__f_m_actorSendCache(self);

        [Restores(ID, "Clear")]
        public static void InstData_Clear(InstData self) {
            self.PendingCleans.Clear();
            InstData.__f_m_actorToCells(self).Clear();
            InstData.__f_m_mounds(self).Clear();
            InstData.__f_m_dirtyCells(self).Clear();
            self.m_currentTimeUpdateGridIndex = 0;
            self.m_currentTimeUpdateCellIndex = 0;
            InstData.__f_m_sendCache(self).Clear();
            InstData.__f_m_actorSendCache(self).Clear();
        }

        [Restores(KEY, "Equals")]
        public static bool CellKey_Equals(ref CellKey self, CellKey other) =>
            object.Equals(self.Grid, other.Grid) && self.CellIndex == other.CellIndex;

        [Restores(KEY, "Equals")]
        public static bool CellKey_EqualsObj(ref CellKey self, object obj) =>
            obj is CellKey other && object.Equals(self.Grid, other.Grid) && self.CellIndex == other.CellIndex;

        [Restores(KEY, "GetHashCode")]
        public static int CellKey_GetHashCode(ref CellKey self) => HashCode.Combine(self.Grid, self.CellIndex);

        // ================================================================ MaintenanceSplatPool

        // Queue<> members of DWC.Core do not compile from this assembly (same as Stack<>): go through FieldInfo.
        static readonly FieldInfo s_pendingMaterialise = typeof(MaintenanceSplatPool).GetField("m_pendingMaterialise", AnyField);
        static readonly FieldInfo s_pendingRelease = typeof(MaintenanceSplatPool).GetField("m_pendingRelease", AnyField);

        static Queue<CellKey> PendingMaterialise(MaintenanceSplatPool self) => (Queue<CellKey>)s_pendingMaterialise.GetValue(self);
        static Queue<CellKey> PendingRelease(MaintenanceSplatPool self) => (Queue<CellKey>)s_pendingRelease.GetValue(self);

        [Restores(POOL, "get_Instance")]
        public static MaintenanceSplatPool Pool_get_Instance() => MaintenanceSplatPool.__f_s_instance();

        [Restores(POOL, ".ctor")]
        public static void Pool_Ctor(MaintenanceSplatPool self, MaintenanceSO a_data) {
            MaintenanceSplatPool.__f_m_dirtyCells(self) = new Dictionary<CellKey, MaintenanceState>();
            MaintenanceSplatPool.__f_m_activeSplats(self) = new Dictionary<CellKey, MaintenanceSplatPool.ActiveSplat>();
            MaintenanceSplatPool.__f_m_cachedRenderers(self) = new Dictionary<GameObject, Renderer[]>();
            s_pendingMaterialise.SetValue(self, new Queue<CellKey>());
            s_pendingRelease.SetValue(self, new Queue<CellKey>());
            MaintenanceSplatPool.__f_m_gridsPendingInitialSync(self) = new HashSet<GridManager.Grid>();
            MaintenanceSplatPool.__f_m_data(self) = a_data;
            MaintenanceSplatPool.__f_m_poolRoot(self) = new GameObject("MaintenanceSplatPool").transform;
            // ObjectPool(create, onGet: none, onRelease: hide, onDestroy, collectionCheck, defaultCapacity, maxSize)
            MaintenanceSplatPool.__f_m_dirtyPool(self) = new ObjectPool<GameObject>(
                () => self.CreateSplat(MaintenanceSplatPool.__f_m_data(self).DirtySplatPrefabs),
                null,
                go => self.SetRenderingOff(go, true),
                go => Pool_DestroySplat(self, go),
                true, 10, 10000);
            MaintenanceSplatPool.__f_m_damagedPool(self) = new ObjectPool<GameObject>(
                () => self.CreateSplat(MaintenanceSplatPool.__f_m_data(self).DamagedSplatPrefabs),
                null,
                go => self.SetRenderingOff(go, true),
                go => Pool_DestroySplat(self, go),
                true, 10, 10000);
            MaintenanceSplatPool.__f_s_instance() = self;
        }

        // <.ctor>b__15_2 / b__15_5
        static void Pool_DestroySplat(MaintenanceSplatPool self, GameObject a_go) {
            MaintenanceSplatPool.__f_m_cachedRenderers(self).Remove(a_go);
            Object.Destroy(a_go);
        }

        [Restores(POOL, "Register")]
        public static void Pool_Register(MaintenanceSplatPool self) {
            IMaintenanceSystem.Get?.AddTerrainStateChangeListener(new Action<GridManager.Grid, int, MaintenanceState>(self.OnTerrainStateChanged));
            if (VisualManager.Instance.TryGetModule<TerrainVisuals>(out var terrain)) {
                foreach (var pair in terrain.m_data) self.PopulateDirtyCellsForGrid(pair.Value.Source);
            }
            TerrainVisuals.OnGridPopulated.AddListener(new Action<GridManager.Grid>(self.OnGridPopulated));
        }

        [Restores(POOL, "OnGridPopulated")]
        public static void Pool_OnGridPopulated(MaintenanceSplatPool self, GridManager.Grid a_grid) => self.PopulateDirtyCellsForGrid(a_grid);

        // Replays the current state of every non-clean cell of a grid whose terrain was just built, then
        // queues the grid for the visibility sync in UpdateVisibility.
        [Restores(POOL, "PopulateDirtyCellsForGrid")]
        public static void Pool_PopulateDirtyCellsForGrid(MaintenanceSplatPool self, GridManager.Grid a_grid) {
            if (MaintenanceSystem.Instance == null) return;
            if (!MaintenanceSystem.__f_m_grids(MaintenanceSystem.Instance).TryGetValue(Grid2D.__f_m_level(a_grid), out var grid)) return;
            for (int i = 0; i < grid.Cells.Length; i++) {
                var state = IMaintenanceSystem.Get.GetMaintenanceCellState(a_grid, i);
                if (state != MaintenanceState.CLEAN) self.OnTerrainStateChanged(a_grid, i, state);
            }
            MaintenanceSplatPool.__f_m_gridsPendingInitialSync(self).Add(a_grid);
        }

        [Restores(POOL, "DeRegister")]
        public static void Pool_DeRegister(MaintenanceSplatPool self) {
            IMaintenanceSystem.Get?.RemoveTerrainStateChangeListener(new Action<GridManager.Grid, int, MaintenanceState>(self.OnTerrainStateChanged));
            TerrainVisuals.OnGridPopulated.RemoveListener(new Action<GridManager.Grid>(self.OnGridPopulated));
        }

        [Restores(POOL, "Clear")]
        public static void Pool_Clear(MaintenanceSplatPool self) {
            var active = MaintenanceSplatPool.__f_m_activeSplats(self);
            foreach (var pair in active) self.GetPoolForState(pair.Value.State).Release(pair.Value.GO);
            active.Clear();
            MaintenanceSplatPool.__f_m_dirtyCells(self).Clear();
            PendingMaterialise(self).Clear();
            PendingRelease(self).Clear();
            MaintenanceSplatPool.__f_m_gridsPendingInitialSync(self).Clear();
        }

        [Restores(POOL, "Dispose")]
        public static void Pool_Dispose(MaintenanceSplatPool self) {
            self.Clear();
            IMaintenanceSystem.Get?.RemoveTerrainStateChangeListener(new Action<GridManager.Grid, int, MaintenanceState>(self.OnTerrainStateChanged));
            TerrainVisuals.OnGridPopulated.RemoveListener(new Action<GridManager.Grid>(self.OnGridPopulated));
            MaintenanceSplatPool.__f_m_dirtyPool(self).Dispose();
            MaintenanceSplatPool.__f_m_damagedPool(self).Dispose();
            MaintenanceSplatPool.__f_m_cachedRenderers(self).Clear();
            var root = MaintenanceSplatPool.__f_m_poolRoot(self);
            if (root != null) Object.Destroy(root.gameObject);
            if (MaintenanceSplatPool.__f_s_instance() == self) MaintenanceSplatPool.__f_s_instance() = null;
        }

        // Per frame: queue splats for cells that became visible / hidden, then materialise or release at most
        // k_budgetPerFrame (10) of them.
        [Restores(POOL, "UpdateVisibility")]
        public static void Pool_UpdateVisibility(MaintenanceSplatPool self) {
            var dirty = MaintenanceSplatPool.__f_m_dirtyCells(self);
            var active = MaintenanceSplatPool.__f_m_activeSplats(self);
            var pendingSync = MaintenanceSplatPool.__f_m_gridsPendingInitialSync(self);
            var pendingMaterialise = PendingMaterialise(self);
            var pendingRelease = PendingRelease(self);

            if (pendingSync.Count > 0) {
                foreach (var pair in dirty) {
                    var key = pair.Key;
                    if (!pendingSync.Contains(key.Grid)) continue;
                    if (active.ContainsKey(key)) continue;
                    if (!TerrainVisibility.IsVisible(key.Grid, key.CellIndex)) continue;
                    pendingMaterialise.Enqueue(key);
                }
                pendingSync.Clear();
            }

            var becameVisible = TerrainVisibility.__f_s_becameVisible();
            for (int i = 0; i < becameVisible.Count; i++) {
                var change = becameVisible[i];
                var key = new CellKey { Grid = change.Grid, CellIndex = change.CellIndex };
                if (dirty.ContainsKey(key) && !active.ContainsKey(key)) pendingMaterialise.Enqueue(key);
            }

            var becameHidden = TerrainVisibility.__f_s_becameHidden();
            for (int i = 0; i < becameHidden.Count; i++) {
                var change = becameHidden[i];
                var key = new CellKey { Grid = change.Grid, CellIndex = change.CellIndex };
                if (active.ContainsKey(key)) pendingRelease.Enqueue(key);
            }

            int budget = 10;
            while (pendingMaterialise.Count > 0) {
                var key = pendingMaterialise.Dequeue();
                if (dirty.TryGetValue(key, out var state) && !active.ContainsKey(key)) {
                    self.MaterialiseSplat(key, key.Grid, key.CellIndex, state);
                    budget--;
                }
                if (budget <= 0) return;
            }
            while (budget > 0 && pendingRelease.Count > 0) {
                var key = pendingRelease.Dequeue();
                if (!active.TryGetValue(key, out var splat)) continue;
                self.GetPoolForState(splat.State).Release(splat.GO);
                active.Remove(key);
                budget--;
            }
        }

        [Restores(POOL, "OnTerrainStateChanged")]
        public static void Pool_OnTerrainStateChanged(MaintenanceSplatPool self, GridManager.Grid a_grid, int a_cellIndex, MaintenanceState a_state) {
            var dirty = MaintenanceSplatPool.__f_m_dirtyCells(self);
            var active = MaintenanceSplatPool.__f_m_activeSplats(self);
            var key = new CellKey { Grid = a_grid, CellIndex = a_cellIndex };

            if (a_state == MaintenanceState.CLEAN) {
                dirty.Remove(key);
                if (!active.TryGetValue(key, out var cleaned)) return;
                self.TrySpawnCleanFX(cleaned.State, a_grid, a_cellIndex);
                self.GetPoolForState(cleaned.State).Release(cleaned.GO);
                active.Remove(key);
                return;
            }

            if (!MaintenanceSplatPool.IsValidFloorTile(a_grid, a_cellIndex)) return; // inlined in native
            if (active.TryGetValue(key, out var existing)) {
                if (existing.State == a_state) return;
                self.GetPoolForState(existing.State).Release(existing.GO);
                active.Remove(key);
            }
            dirty[key] = a_state;
            if (TerrainVisibility.IsVisible(a_grid, a_cellIndex)) self.MaterialiseSplat(key, a_grid, a_cellIndex, a_state);
        }

        [Restores(POOL, "MaterialiseSplat")]
        public static void Pool_MaterialiseSplat(MaintenanceSplatPool self, CellKey a_key, GridManager.Grid a_grid, int a_cellIndex, MaintenanceState a_state) {
            var go = self.GetPoolForState(a_state).Get();
            MaintenanceSplatPool.PositionSplat(go, a_grid, a_cellIndex);
            var renderers = self.GetCachedRenderers(go);
            for (int i = 0; i < renderers.Length; i++) renderers[i].forceRenderingOff = false;
            MaintenanceSplatPool.__f_m_activeSplats(self)[a_key] =
                new MaintenanceSplatPool.ActiveSplat { GO = go, Renderers = renderers, State = a_state };
        }

        [Restores(POOL, "GetPoolForState")]
        public static ObjectPool<GameObject> Pool_GetPoolForState(MaintenanceSplatPool self, MaintenanceState a_state) =>
            a_state == MaintenanceState.DIRTY ? MaintenanceSplatPool.__f_m_dirtyPool(self) : MaintenanceSplatPool.__f_m_damagedPool(self);

        [Restores(POOL, "GetCachedRenderers")]
        public static Renderer[] Pool_GetCachedRenderers(MaintenanceSplatPool self, GameObject a_go) {
            var cache = MaintenanceSplatPool.__f_m_cachedRenderers(self);
            if (!cache.TryGetValue(a_go, out var renderers)) {
                renderers = a_go.GetComponentsInChildren<Renderer>(true);
                cache[a_go] = renderers;
            }
            return renderers;
        }

        [Restores(POOL, "SetRenderingOff")]
        public static void Pool_SetRenderingOff(MaintenanceSplatPool self, GameObject a_go, bool a_off) {
            var renderers = self.GetCachedRenderers(a_go);
            for (int i = 0; i < renderers.Length; i++) renderers[i].forceRenderingOff = a_off;
        }

        // Splats only go on damageable terrain whose collider tile is one of the flat floor shapes.
        [Restores(POOL, "IsValidFloorTile")]
        public static bool Pool_IsValidFloorTile(GridManager.Grid a_grid, int a_cellIndex) {
            if (!a_grid.TryGetCellAtIndex(a_cellIndex, out var cell)) return false;
            if (!cell.Terrain.CanDamage) return false;
            var def = cell.TerrainColliderVisDef;
            return def == TileVisGroupSO.TileVisDef.FLOOR || def == TileVisGroupSO.TileVisDef.FLOOR_FLAT
                || def == TileVisGroupSO.TileVisDef.FLOOR_RIM;
        }

        // Cell centre (cell origin + 0.5) at the sampled floor height, in grid space.
        static Vector3 CellCentreOnFloor(GridManager.Grid a_grid, int a_cellIndex) {
            var world = Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].WorldPosition;
            float x = world.x + 0.5f, z = world.z + 0.5f;
            float height = GridManager.Instance.SampleFloorHeight(Grid2D.__f_m_level(a_grid), new Vector3(x, world.y, z));
            return new Vector3(x, height, z);
        }

        [Restores(POOL, "PositionSplat")]
        public static void Pool_PositionSplat(GameObject a_go, GridManager.Grid a_grid, int a_cellIndex) {
            var position = CellCentreOnFloor(a_grid, a_cellIndex);
            a_go.transform.position = GridHelper.GridToUnityWorldSpace(a_grid, position);
        }

        [Restores(POOL, "TrySpawnCleanFX")]
        public static void Pool_TrySpawnCleanFX(MaintenanceSplatPool self, MaintenanceState a_previousState, GridManager.Grid a_grid, int a_cellIndex) {
            var system = IMaintenanceSystem.Get;
            if (system == null) return;
            var position = CellCentreOnFloor(a_grid, a_cellIndex);
            if (a_previousState == MaintenanceState.DIRTY)
                PFXHelper.TriggerAtGridPosition(system.DataCleanFX, a_grid, position, false);
            else if (a_previousState == MaintenanceState.DAMAGED)
                PFXHelper.TriggerAtGridPosition(system.DataRepairFX, a_grid, position, false);
            var world = GridHelper.GridToUnityWorldSpace(a_grid, position);
            if (a_previousState == MaintenanceState.DIRTY)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(world, system.DataCleanSFX, true, false);
            else if (a_previousState == MaintenanceState.DAMAGED)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(world, system.DataRepairSFX, true, false);
        }

        [Restores(POOL, "CreateSplat")]
        public static GameObject Pool_CreateSplat(MaintenanceSplatPool self, GameObject[] a_prefabs) {
            var go = Object.Instantiate(a_prefabs.Random(), MaintenanceSplatPool.__f_m_poolRoot(self));
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            MaintenanceSplatPool.__f_m_cachedRenderers(self)[go] = renderers;
            for (int i = 0; i < renderers.Length; i++) renderers[i].forceRenderingOff = true;
            return go;
        }
    }
}
