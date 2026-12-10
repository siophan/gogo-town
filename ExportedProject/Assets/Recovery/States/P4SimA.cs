using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.GameLogic;
using Core.Grids;
using Core.Level;
using Core.Maintenance;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.Sim.Systems;
using Core.Sim.Systems.Agenda;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using CellKey = Core.Sim.Systems.MaintenanceSystem.InstData.MaintenanceCellKey;

namespace GGT.Recovery.States {
    // Core.Sim framework leftovers (SimSystem, SimSystem`1, RequestedSimSystem`1, CalendarTimeSystem`1, SimManager,
    // SimConfig), the client agenda system, the client maintenance system and the constructors of the small systems.
    // Sources: Recovery/isil-annotated/<Type>.txt, objdis for the float / struct-copy parts.
    public static class P4SimA {
        const string SS = "Core.Sim.Systems.SimSystem";
        const string SSD = "Core.Sim.Systems.SimSystem/InstanceData";
        const string SST = "Core.Sim.Systems.SimSystem`1";
        const string RQ = "Core.Sim.Systems.RequestedSimSystem`1";
        const string RQD = "Core.Sim.Systems.RequestedSimSystemData";
        const string CT = "Core.Sim.Systems.CalendarTimeSystem`1";
        const string ABD = "Core.Sim.Systems.Agenda.AgendaSystemBaseData";
        const string AB = "Core.Sim.Systems.Agenda.AgendaSystemBase`1";
        const string AC = "Core.Sim.Systems.Agenda.AgendaSystem_Client";
        const string ACD = "Core.Sim.Systems.Agenda.AgendaSystem_Client/_Data";
        const string SM = "Core.Sim.SimManager";
        const string SC = "Core.Sim.SimConfig";
        const string MC = "Core.Sim.Systems.MaintenanceClientSystem";

        // What SimSystem..ctor derives from its id: the placeholder constructor chain passes a null id to the base, so
        // every derived constructor helper redoes it with the id native passes.
        static void BaseCtor(SimSystem self, string a_id) {
            SimSystem.__bf_Id(self) = a_id;
            self.ProfileMarker = new ProfilerMarker(a_id + " System");
        }

        // ================================================================== SimSystem

        [Restores(SS, "get_CanRunOnThread")]
        public static bool SimSystem_get_CanRunOnThread(SimSystem self) => false;

        [Restores(SS, "OnCreated")]
        public static void SimSystem_OnCreated(SimSystem self) => self.OnCreatedInternal();

        [Restores(SS, "OnCreatedInternal")]
        public static void SimSystem_OnCreatedInternal(SimSystem self) { }

        [Restores(SS, "OnGamePreStart")]
        public static void SimSystem_OnGamePreStart(SimSystem self, bool a_isNewGame) {
            if (self.m_enabled) self.OnGameReadyInternal(a_isNewGame);
        }

        [Restores(SS, "OnGameReadyInternal")]
        public static void SimSystem_OnGameReadyInternal(SimSystem self, bool a_isNewGame) { }

        [Restores(SS, "OnGameStartInternal")]
        public static void SimSystem_OnGameStartInternal(SimSystem self, bool a_isNewGame) { }

        // Same body as ResetSystem (InstanceData.Reset inlined).
        [Restores(SS, "Dispose")]
        public static void SimSystem_Dispose(SimSystem self) {
            if (!self.m_enabled) return;
            SimSystem.InstanceData data = self.Data;
            data.TimeUntilNextTick = self.m_tickRate;
            data.LocalTime = new TimeManager.LocalTimeTicker();
            data.ActorCache.Clear();
            data.ResetInternal();
            self.ResetSystemInternal();
        }

        [Restores(SS, "ResetSystemInternal")]
        public static void SimSystem_ResetSystemInternal(SimSystem self) { }

        [Restores(SSD, "ResetInternal")]
        public static void InstanceData_ResetInternal(SimSystem.InstanceData self) { }

        [Restores(SSD, "SetDefaultValues")]
        public static void InstanceData_SetDefaultValues(SimSystem.InstanceData self) { }

        [Restores(SST, ".ctor")]
        public static void SimSystemT_Ctor<T>(SimSystem<T> self, string a_id) where T : SimSystem.InstanceData, new() =>
            BaseCtor(self, a_id);

        // ================================================================== RequestedSimSystem<T>

        [Restores(RQ, ".ctor")]
        public static void Requested_Ctor<T>(RequestedSimSystem<T> self, string a_id) where T : RequestedSimSystemData, new() {
            self.UpdatesPerTick = 1;
            BaseCtor(self, a_id);
        }

        [Restores(RQ, "TickInternal")]
        public static void Requested_TickInternal<T>(RequestedSimSystem<T> self) where T : RequestedSimSystemData, new() {
            List<int> pending = SimSystem<T>.__f_m_instanceData(self).PendingUpdates;
            if (pending.Count == 0) return;
            int count = pending.Count;
            if (self.UpdatesPerTick > 0 && count >= self.UpdatesPerTick) count = self.UpdatesPerTick;
            for (int i = 0; i < count; i++) {
                int actorId = SimSystem<T>.__f_m_instanceData(self).PendingUpdates[0];
                SimSystem<T>.__f_m_instanceData(self).PendingUpdates.RemoveAt(0);
                if (!self.ProcessActor(actorId)) SimSystem<T>.__f_m_instanceData(self).PendingUpdates.Add(actorId);
            }
        }

        [Restores(RQ, "OnCreated")]
        public static void Requested_OnCreated<T>(RequestedSimSystem<T> self, int a_actorId) where T : RequestedSimSystemData, new() =>
            self.OnCreatedInternal(a_actorId);

        [Restores(RQ, "OnCreatedInternal")]
        public static void Requested_OnCreatedInternal<T>(RequestedSimSystem<T> self, int a_actorId) where T : RequestedSimSystemData, new() { }

        [Restores(RQ, "OnDestroyed")]
        public static void Requested_OnDestroyed<T>(RequestedSimSystem<T> self, int a_actorId) where T : RequestedSimSystemData, new() {
            SimSystem<T>.__f_m_instanceData(self).PendingUpdates.Remove(a_actorId);
            self.OnDestroyedInternal(a_actorId);
        }

        [Restores(RQ, "OnDestroyedInternal")]
        public static void Requested_OnDestroyedInternal<T>(RequestedSimSystem<T> self, int a_actorId) where T : RequestedSimSystemData, new() { }

        [Restores(RQD, ".ctor")]
        public static void RequestedData_Ctor(RequestedSimSystemData self) => self.PendingUpdates = new List<int>();

        [Restores(RQD, "ResetInternal")]
        public static void RequestedData_ResetInternal(RequestedSimSystemData self) => self.PendingUpdates.Clear();

        // ================================================================== CalendarTimeSystem<T>

        [Restores(CT, ".ctor")]
        public static void Calendar_Ctor<T>(CalendarTimeSystem<T> self, string a_id) where T : CalendarTimeSystemData, new() =>
            BaseCtor(self, a_id);

        [Restores(CT, "OnNewMinuteInternal")]
        public static void Calendar_OnNewMinuteInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewHourInternal")]
        public static void Calendar_OnNewHourInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewDayInternal")]
        public static void Calendar_OnNewDayInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewWeekInternal")]
        public static void Calendar_OnNewWeekInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewMonthInternal")]
        public static void Calendar_OnNewMonthInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewSeasonInternal")]
        public static void Calendar_OnNewSeasonInternal<T>(CalendarTimeSystem<T> self, SeasonData a_old, SeasonData a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        [Restores(CT, "OnNewYearInternal")]
        public static void Calendar_OnNewYearInternal<T>(CalendarTimeSystem<T> self, int a_old, int a_new, CalendarTime a_newTime) where T : CalendarTimeSystemData, new() { }

        // ================================================================== Agenda (base data, base, client)

        [Restores(ABD, "ClearInternal")]
        public static void AgendaBaseData_ClearInternal(AgendaSystemBaseData self) { }

        [Restores(ABD, "OnActiveItemStarted")]
        public static void AgendaBaseData_OnActiveItemStarted(AgendaSystemBaseData self, AgendaItem a_item) { }

        [Restores(ABD, "OnActiveItemEnded")]
        public static void AgendaBaseData_OnActiveItemEnded(AgendaSystemBaseData self, AgendaItem a_item) { }

        [Restores(AB, "GetSchedulableEventTotal")]
        public static int AgendaBase_GetSchedulableEventTotal<TData>() where TData : AgendaSystemBaseData, new() => 0;

        [Restores(AB, "GetSchedulableEvents")]
        public static void AgendaBase_GetSchedulableEvents<TData>(AgendaSystemBase<TData> self, ref List<AgendaEventSO> a_events) where TData : AgendaSystemBaseData, new() { }

        [Restores(AC, ".ctor")]
        public static void AgendaClient_Ctor(AgendaSystem_Client self) => BaseCtor(self, "Agenda");

        [Restores(AC, "OnGameStartInternal")]
        public static void AgendaClient_OnGameStartInternal(AgendaSystem_Client self, bool a_isNewGame) {
            self.__base_OnGameStartInternal(a_isNewGame);
            AgendaSystem_Client._Data data = SimSystem<AgendaSystem_Client._Data>.__f_m_instanceData(self);
            if (data.ActiveAgenda == null) return;
            foreach (AgendaItem item in data.ActiveAgenda) {
                if (item.Event == null) continue;
                item.Event.OnLoad_Client();
            }
        }

        // No stepping on clients: the previous time is only re-derived from its own total seconds.
        [Restores(AC, "TickInternal")]
        public static void AgendaClient_TickInternal(AgendaSystem_Client self) {
            if (!self.CanPerformCalendarTick()) {
                AgendaSystem_Client._Data d = SimSystem<AgendaSystem_Client._Data>.__f_m_instanceData(self);
                d.PrevTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(d.LocalTime);
                return;
            }
            CalendarData calendar = CalendarManager.Instance.m_data;
            var time = new CalendarTime { TotalTimeInSeconds = SimSystem<AgendaSystem_Client._Data>.__f_m_instanceData(self).PrevTime.TotalTimeInSeconds };
            time.Refresh(calendar);
            SimSystem<AgendaSystem_Client._Data>.__f_m_instanceData(self).PrevTime = time;
            SimSystem<AgendaSystem_Client._Data>.__f_m_instanceData(self).FirstTickComplete = true;
        }

        [Restores(ACD, "OnActiveItemStarted")]
        public static void AgendaClientData_OnActiveItemStarted(AgendaSystem_Client._Data self, AgendaItem a_item) =>
            a_item.Event.OnBegin_Client();

        [Restores(ACD, "OnActiveItemEnded")]
        public static void AgendaClientData_OnActiveItemEnded(AgendaSystem_Client._Data self, AgendaItem a_item) =>
            a_item.Event.OnEnd_Client();

        // ================================================================== SimManager / SimConfig

        [Restores(SM, "OnPostGameExitInternal")]
        public static void SimManager_OnPostGameExitInternal(SimManager self) => Blackboard.Instance.FlushDelayedPool();

        [Restores(SM, "AddTiming")]
        public static void SimManager_AddTiming(SimManager self, SimSystem a_system, long a_timing) {
            if (!self.m_timings.TryGetValue(a_system, out _)) self.m_timings[a_system] = new List<long>();
            self.m_timings[a_system].Add(a_timing);
            if (self.m_timings[a_system].Count > SimManager.TIMING_HISTORY) self.m_timings[a_system].RemoveAt(0);
        }

        [Restores(SM, "AddSystem")]
        public static void SimManager_AddSystem<T>(SimManager self, T a_system) where T : SimSystem {
            SimManager.__bf_Systems(self).Add(a_system);
            a_system.Data = a_system.CreateData();
            a_system.OnCreatedInternal(); // SimSystem.OnCreated, inlined natively
        }

        [Restores(SC, ".ctor")]
        public static void SimConfig_Ctor(SimConfig self, SimSystem[] a_systems) {
            self.m_systems = new SimSystem[a_systems.Length];
            for (int i = 0; i < a_systems.Length; i++) self.m_systems[i] = a_systems[i];
        }

        // SimManager.AddSystem<SimSystem> is inlined natively for every entry.
        [Restores(SC, "AddSystems")]
        public static void SimConfig_AddSystems(SimConfig self, SimManager a_manager) {
            if (self.m_systems == null) return;
            SimSystem[] systems = self.m_systems;
            for (int i = 0; i < systems.Length; i++) {
                SimSystem system = systems[i];
                SimManager.__bf_Systems(a_manager).Add(system);
                system.Data = system.CreateData();
                system.OnCreatedInternal();
            }
        }

        [Restores(SC, "TryGetSystem")]
        public static bool SimConfig_TryGetSystem<T>(SimConfig self, out T a_system) {
            SimSystem[] systems = self.m_systems;
            for (int i = 0; i < systems.Length; i++) {
                if (systems[i] is T) {
                    a_system = (T)(object)systems[i];
                    return true;
                }
            }
            a_system = default(T);
            return false;
        }

        // ================================================================== small systems: constructors / empty ticks

        [Restores("Core.Sim.Systems.ActionsSystem", ".ctor")]
        public static void ActionsSystem_Ctor(ActionsSystem self) => BaseCtor(self, "Actions");

        [Restores("Core.Sim.Systems.ActionsSystem", "TickInternal")]
        public static void ActionsSystem_TickInternal(ActionsSystem self) { }

        [Restores("Core.Sim.Systems.InputOutputSystem", ".ctor")]
        public static void InputOutputSystem_Ctor(InputOutputSystem self) => BaseCtor(self, "Input/Output");

        [Restores("Core.Sim.Systems.InputOutputSystem", "TickInternal")]
        public static void InputOutputSystem_TickInternal(InputOutputSystem self) { }

        [Restores("Core.Sim.Systems.DialogueSystem", "TickInternal")]
        public static void DialogueSystem_TickInternal(DialogueSystem self) { }

        [Restores("Core.Sim.Systems.GarbageSystem", ".ctor")]
        public static void GarbageSystem_Ctor(GarbageSystem self) => BaseCtor(self, "Garbage");

        [Restores("Core.Sim.Systems.PipeTechSystem", ".ctor")]
        public static void PipeTechSystem_Ctor(PipeTechSystem self) => BaseCtor(self, "PipeTech");

        [Restores("Core.Sim.Systems.ReplenishSystem", ".ctor")]
        public static void ReplenishSystem_Ctor(ReplenishSystem self) => BaseCtor(self, "Replenish");

        [Restores("Core.Sim.Systems.StatSystem", ".ctor")]
        public static void StatSystem_Ctor(StatSystem self) => BaseCtor(self, "Stat System");

        [Restores("Core.Sim.Systems.GarageSystem", ".ctor")]
        public static void GarageSystem_Ctor(GarageSystem self) => BaseCtor(self, "Garage");

        [Restores("Core.Sim.Systems.GarageSystem", "TickInternal")]
        public static void GarageSystem_TickInternal(GarageSystem self) => self.TickGarages();

        [Restores("Core.Sim.Systems.GarageSystem/IData", ".ctor")]
        public static void GarageData_Ctor(GarageSystem.IData self) => self.GarageVehiclesScratch = new List<int>();

        [Restores("Core.Sim.Systems.GarageSystem/IData", "ResetInternal")]
        public static void GarageData_ResetInternal(GarageSystem.IData self) => self.GarageVehiclesScratch.Clear();

        [Restores("Core.Sim.Systems.EmergencyExitModule", ".ctor")]
        public static void EmergencyExitModule_Ctor(EmergencyExitModule self) => self.Name = "Emergency Exit";

        [Restores("Core.Sim.Systems.ActionKnowledgeSystem/ActionKnowledgeData", "Dispose")]
        public static void ActionKnowledgeData_Dispose(ActionKnowledgeSystem.ActionKnowledgeData self) { }

        // ================================================================== MaintenanceClientSystem

        [Restores(MC, ".ctor")]
        public static void MaintClient_Ctor(MaintenanceClientSystem self) {
            MaintenanceClientSystem.__f_m_stateCache(self) = new Dictionary<CellKey, MaintenanceState>();
            // public readonly field (no accessor in the publicized assembly)
            typeof(MaintenanceClientSystem).GetField("TerrainStateChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .SetValue(self, new Callback<GridManager.Grid, int, MaintenanceState>());
            BaseCtor(self, "MaintenanceClient");
        }

        [Restores(MC, "OnCreatedInternal")]
        public static void MaintClient_OnCreatedInternal(MaintenanceClientSystem self) => IMaintenanceSystem.Get = self;

        [Restores(MC, "TickInternal")]
        public static void MaintClient_TickInternal(MaintenanceClientSystem self) => self.MoundDecay();

        [Restores(MC, "OnStateChange")]
        public static void MaintClient_OnStateChange(MaintenanceClientSystem self, LevelData.Level a_level, int a_cellIndex, MaintenanceState a_state) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return;
            var key = new CellKey { Grid = grid, CellIndex = a_cellIndex };
            if (MaintenanceClientSystem.__f_m_stateCache(self).TryGetValue(key, out MaintenanceState cached) && cached == a_state) return;
            MaintenanceClientSystem.__f_m_stateCache(self)[key] = a_state;
            self.TerrainStateChanged.Invoke(grid, a_cellIndex, a_state);
        }

        [Restores(MC, "GetMaintenanceCellState")]
        public static MaintenanceState MaintClient_GetMaintenanceCellState(MaintenanceClientSystem self, GridManager.Grid a_grid, int a_cellIndex) {
            var key = new CellKey { Grid = a_grid, CellIndex = a_cellIndex };
            return MaintenanceClientSystem.__f_m_stateCache(self).GetValueOrDefault(key);
        }

        [Restores(MC, "GetActorStateForVisual")]
        public static MaintenanceState MaintClient_GetActorStateForVisual(MaintenanceClientSystem self, int a_actorId) {
            if (MaintenanceModule.Component.Components.TryGet(a_actorId, out MaintenanceModule.Component comp))
                return comp.MaintenanceInfo.State;
            return MaintenanceState.CLEAN;
        }

        [Restores(MC, "OnActorStateChange")]
        public static void MaintClient_OnActorStateChange(MaintenanceClientSystem self, int a_actorId, MaintenanceState a_state) {
            if (a_actorId <= 0) return;
            if (!MaintenanceModule.Component.Components.TryGet(a_actorId, out MaintenanceModule.Component comp)) return;
            comp.MaintenanceInfo.State = a_state;
            comp.Commit(true);
        }

        [Restores(MC, "AddTerrainStateChangeListener")]
        public static void MaintClient_AddTerrainStateChangeListener(MaintenanceClientSystem self, Action<GridManager.Grid, int, MaintenanceState> a_callback) =>
            self.TerrainStateChanged.AddListener(a_callback);

        // CallbackBase.RemoveListener is inlined natively (null list = nothing to do).
        [Restores(MC, "RemoveTerrainStateChangeListener")]
        public static void MaintClient_RemoveTerrainStateChangeListener(MaintenanceClientSystem self, Action<GridManager.Grid, int, MaintenanceState> a_callback) {
            List<Action<GridManager.Grid, int, MaintenanceState>> listeners =
                CallbackBase<Action<GridManager.Grid, int, MaintenanceState>>.__f_m_listeners(self.TerrainStateChanged);
            if (listeners != null) listeners.Remove(a_callback);
        }

        // Bubble mounds ease towards the growth the host last sent.
        [Restores(MC, "MoundDecay")]
        public static void MaintClient_MoundDecay(MaintenanceClientSystem self) {
            float delta = TimeManager.Instance.AppTime_LastDelta;
            self.Data.ActorCache.Clear();
            BubbleMoundModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                if (!BubbleMoundModule.Component.Components.TryGet(actorId, out BubbleMoundModule.Component mound)) continue;
                float before = mound.GrowthPercentage;
                mound.GrowthPercentage = Mathf.MoveTowards(mound.GrowthPercentage, mound.ClientTargetGrowthPercentage, delta / mound.Source.MinDecayDelay);
                if (Mathf.Approximately(before, mound.GrowthPercentage)) continue;
                mound.Commit(true);
            }
        }
    }
}
