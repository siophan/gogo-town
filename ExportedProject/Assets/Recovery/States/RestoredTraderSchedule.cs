using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Debugging;
using Core.Grids;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Trader;
using Core.Utils;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using TSM_Instance = Core.Trader.TraderScheduleManager.Instance;

namespace GGT.Recovery.States
{
    // Native: TraderScheduleManager.txt (get_SortOrder, GetManagerInstance, .ctor),
    // TraderScheduleManager_NestedType_Instance.txt (0x180830a80..0x180831b40).
    public static class RestoredTraderSchedule
    {
        const string SM = "Core.Trader.TraderScheduleManager";
        const string SMI = "Core.Trader.TraderScheduleManager/Instance";

        // ================================================================ TraderScheduleManager (SO side)

        [Restores(SM, ".ctor")]
        public static void Sm_Ctor(TraderScheduleManager self) { }

        [Restores(SM, "get_SortOrder")]
        public static int Sm_get_SortOrder(TraderScheduleManager self) => 0;

        [Restores(SM, "GetManagerInstance")]
        public static IScheduleManagerInstance Sm_GetManagerInstance(TraderScheduleManager self) => self.CreateInstance();

        // ================================================================ TraderScheduleManager.Instance

        [Restores(SMI, ".ctor")]
        public static void Inst_Ctor(TSM_Instance self)
        {
            TSM_Instance.__f_m_state(self) = new TraderState();
            TSM_Instance.__f_m_validActions(self) = new List<ActionLink>();
        }

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the slot points at IScheduleManagerInstance.SetOwnerId itself): Name, OwnerId, then InitInternal.
        [Restores(SMI, "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId")]
        public static void Inst_SetOwnerId(TSM_Instance self, string a_name, int a_ownerId)
        {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        [Restores(SMI, "OnCreatedInternal")]
        public static void Inst_OnCreatedInternal(TSM_Instance self) { }

        [Restores(SMI, "OnDisposeInternal")]
        public static void Inst_OnDisposeInternal(TSM_Instance self) { }

        [Restores(SMI, "InitInternal")]
        public static void Inst_InitInternal(TSM_Instance self) { }

        [Restores(SMI, "Tick")]
        public static void Inst_Tick(TSM_Instance self, TimeManager.LocalTimeTicker a_time) { }

        // Always handles the trader; the trader component is committed when ProcessTrader changed it.
        [Restores(SMI, "TryGetAction")]
        public static bool Inst_TryGetAction(TSM_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref ScheduleModule.Component a_scheduleC,
            ref ActionMapModule.Component a_actionMapC, out bool a_continueNextFrame)
        {
            a_continueNextFrame = false;
            TraderModule.Component.Components.TryGet(a_actorId, out TraderModule.Component traderC); // result unused natively
            if (self.ProcessTrader(ref traderC, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC))
                traderC.Commit(true);
            return true;
        }

        // Trader state machine: None -> (area assigned) Travelling -> (stall opened by the system) Opening/Active/Closing
        // -> Leaving -> leaves town (or is removed).
        [Restores(SMI, "ProcessTrader")]
        public static bool Inst_ProcessTrader(TSM_Instance self, ref TraderModule.Component a_traderC, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC,
            ref ActionMapModule.Component a_actionMapC)
        {
            TraderState state = TSM_Instance.__f_m_state(self);
            state.FromTraderId(a_traderC.ActorId);
            switch (a_traderC.TraderState)
            {
                case TraderModule.Component.ETraderState.None:
                    a_traderC.TraderState = self.TryAssignArea(ref a_traderC, a_time)
                        ? TraderModule.Component.ETraderState.Travelling
                        : TraderModule.Component.ETraderState.Leaving;
                    return true;
                case TraderModule.Component.ETraderState.Travelling:
                    return self.TryBeginTravel(ref a_traderC, a_time, ref a_scheduleC, ref a_actionMapC);
                case TraderModule.Component.ETraderState.Opening:
                case TraderModule.Component.ETraderState.Active:
                case TraderModule.Component.ETraderState.Closing:
                {
                    if (TSM_Instance.__f_m_state(self).TraderStallId <= 0 || TSM_Instance.__f_m_state(self).TraderAreaId <= 0)
                    {
                        a_traderC.TraderState = TraderModule.Component.ETraderState.Leaving;
                        return true;
                    }
                    if (a_traderC.TraderState != TraderModule.Component.ETraderState.Active) return true;
                    int traderId = a_traderC.ActorId;
                    int stallId = TSM_Instance.__f_m_state(self).TraderStallId;
                    ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
                    if (self.CanPerform(traderId, stallId, idle))
                        idle.TryExecute(traderId, stallId, a_time, ref a_scheduleC, ref a_actionMapC, false, true);
                    return false;
                }
                case TraderModule.Component.ETraderState.Leaving:
                    if (!TouristScheduleManager.Instance.LeaveTown(a_traderC.ActorId, ref a_scheduleC, ref a_actionMapC))
                        ActorManager.Instance.DestroyActorDeferred(a_traderC.ActorId);
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(SMI, "TryDefaultActions")]
        public static void Inst_TryDefaultActions(TSM_Instance self, int a_actorId, int a_stallId, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC,
            ref ActionMapModule.Component a_actionMapC)
        {
            ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
            if (!self.CanPerform(a_actorId, a_stallId, idle)) return;
            idle.TryExecute(a_actorId, a_stallId, a_time, ref a_scheduleC, ref a_actionMapC, false, true);
        }

        // Sends the trader to its assigned area with the manager's BeginTraderArchetype. A vanished area clears the assignment.
        [Restores(SMI, "TryBeginTravel")]
        public static bool Inst_TryBeginTravel(TSM_Instance self, ref TraderModule.Component a_traderC, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC,
            ref ActionMapModule.Component a_actionMapC)
        {
            // inlined ActorManager.TryGetActor
            if (!ActorManager.Instance.m_actors.TryGetValue(a_traderC.TraderAreaId, out Actor area))
            {
                a_traderC.TraderAreaId = 0;
                return true;
            }
            if (!DisabledActors.IsActionsModuleActive(a_traderC.TraderAreaId, false)) return false;
            ActionArchetype archetype = self.Source.BeginTraderArchetype;
            if (!archetype.TryExecute(a_traderC.ActorId, area.Id, a_time, ref a_scheduleC, ref a_actionMapC, false, true))
                Log.Error(LogFilters.Traders, string.Format("Unable to execute trader archetype for {0} on {1}", a_traderC.ActorId, area));
            return false;
        }

        [Restores(SMI, "TryIdle")]
        public static bool Inst_TryIdle(TSM_Instance self, ref TraderModule.Component a_traderC, CalendarTime a_time) => false;

        // Nearest trading area (by distance) the trader can path to and that accepts it.
        [Restores(SMI, "TryAssignArea")]
        public static bool Inst_TryAssignArea(TSM_Instance self, ref TraderModule.Component a_traderC, CalendarTime a_time)
        {
            // inlined CalendarTime.GetTotalTimeInMinutes
            CalendarData calendarData = CalendarManager.Instance.m_data;
            int nowMinutes = (int)Math.Floor(a_time.TotalTimeInSeconds / (double)calendarData.SecondsPerMinute);
            using (ThreadSafeListPool<int>.Get(out List<int> areas))
            {
                TraderAreaModule.Component.Components.GetActors(areas);
                ActorUtils.SortByDistance(a_traderC.ActorId, ref areas);
                PositionModule.Component traderPosC = PositionModule.Component.Components.Get(a_traderC.ActorId);
                LevelPosition from = PositionModule.Component.__f_m_levelPosition(ref traderPosC);
                foreach (int areaId in areas)
                {
                    PositionModule.Component areaPosC = PositionModule.Component.Components.Get(areaId);
                    LevelPosition to = PositionModule.Component.__f_m_levelPosition(ref areaPosC);
                    GridManager gridManager = GridManager.Instance;
                    int maxDistance = RoutingSystem.GetPartialPathMaxDistance(a_traderC.ActorId);
                    if (!gridManager.CanPathTo(ref from, ref to, 0, maxDistance, out int _)) continue;
                    if (!TraderHelper.AssignTrader(ref a_traderC, areaId, nowMinutes)) continue;
                    return true;
                }
                return false;
            }
        }
            // ================================================================ Condition_CanShowTraderMenu / LogicElement_Trader_OpenStall

        // The owner is a trader at an area whose stall has stock listed.
        [Restores("Core.Trader.Condition_CanShowTraderMenu", ".ctor")]
        public static void CanShowMenu_Ctor(Condition_CanShowTraderMenu self) { }

        [Restores("Core.Trader.Condition_CanShowTraderMenu", "EvaluateInternal")]
        public static bool CanShowMenu_EvaluateInternal(Condition_CanShowTraderMenu self, Core.Conditions.ConditionElement.StateData a_stateData)
        {
            if (!TraderModule.Component.Components.TryGet(a_stateData.Owner, out TraderModule.Component traderC)) return false;
            if (traderC.TraderAreaId <= 0) return false;
            if (!TraderAreaModule.Component.Components.TryGet(traderC.TraderAreaId, out TraderAreaModule.Component areaC)) return false;
            if (areaC.CurrentStallId <= 0) return false;
            if (!TraderStallModule.Component.Components.TryGet(areaC.CurrentStallId, out TraderStallModule.Component stallC)) return false;
            if (stallC.AvailableStock == null) return false;
            return stallC.AvailableStock.Count > 0;
        }

        [Restores("Core.Trader.LogicElement_Trader_OpenStall", ".ctor")]
        public static void OpenStall_Ctor(LogicElement_Trader_OpenStall self) { }

        [Restores("Core.Trader.LogicElement_Trader_OpenStall", "CanExecute")]
        public static bool OpenStall_CanExecute<T>(LogicElement_Trader_OpenStall self, T a_owner) where T : Core.GameLogic.ILogicOwner =>
            TraderHelper.IsAreaFreeOrUsedBy(a_owner.Agent, a_owner.Owner);

        // Agent = the trader, Owner = the trading area: builds the stall and marks the trader as opening.
        [Restores("Core.Trader.LogicElement_Trader_OpenStall", "Execute")]
        public static bool OpenStall_Execute<T>(LogicElement_Trader_OpenStall self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : Core.GameLogic.ILogicOwner
        {
            a_success = TraderHelper.CreateStall(a_owner.Agent, a_owner.Owner);
            if (!a_success) return true;
            if (TraderModule.Component.Components.TryGet(a_owner.Agent, out TraderModule.Component traderC))
            {
                traderC.TraderState = TraderModule.Component.ETraderState.Opening;
                traderC.Commit(true);
            }
            return true;
        }
    }
}
