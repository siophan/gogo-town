using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic.Logic.Comparisons;
using Core.InputOutput;
using Core.Managers;
using Core.NPC;
using Core.Progression;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/Condition_<Name>.txt for each condition below (Core.Conditions.Logic / .Common).
    public static class R7ConditionsLogicD
    {
        const string L = "Core.Conditions.Logic.";
        const string C = "Core.Conditions.Common.";

        // ---- LeaderboardPosition
        [Restores(C + "Condition_LeaderboardPosition", "EvaluateInternal")]
        public static bool LeaderboardPosition_Eval(Condition_LeaderboardPosition self, State a_stateData)
        {
            LeaderboardSO.Instance leaderboard = SingletonManager<GameDataManager>.Instance.m_leaderboard as LeaderboardSO.Instance;
            if (leaderboard == null)
            {
                switch (self.Type)
                {
                    case Condition_LeaderboardPosition.EComparisonType.Rank:
                    case Condition_LeaderboardPosition.EComparisonType.Bracket:
                        return true;
                    case Condition_LeaderboardPosition.EComparisonType.ReadyForChallenge:
                    case Condition_LeaderboardPosition.EComparisonType.ChallengeActive:
                        return false;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            switch (self.Type)
            {
                case Condition_LeaderboardPosition.EComparisonType.Rank:
                    // LeaderboardSO.Instance.Rank, inlined natively.
                    return self.Comparison.Evaluate(leaderboard.Rank);
                case Condition_LeaderboardPosition.EComparisonType.Bracket:
                    return self.Comparison.Evaluate(LeaderboardSO.Instance.__f_m_currentBracket(leaderboard));
                case Condition_LeaderboardPosition.EComparisonType.ReadyForChallenge:
                    // LeaderboardSO.Instance.IsAtEndOfBracket, inlined natively.
                    return leaderboard.IsAtEndOfBracket;
                case Condition_LeaderboardPosition.EComparisonType.ChallengeActive:
                    return LeaderboardSO.Instance.__f_m_currentChallengeState(leaderboard) == (LeaderboardSO.Instance.EChallengeState)2;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(C + "Condition_LeaderboardPosition", ".ctor")]
        public static void LeaderboardPosition_Ctor(Condition_LeaderboardPosition self) { }

        // ---- ManagedOutputDisabled
        [Restores(C + "Condition_ManagedOutputDisabled", "EvaluateInternal")]
        public static bool ManagedOutputDisabled_Eval(Condition_ManagedOutputDisabled self, State a_stateData)
        {
            if (!ManagedOutputModule.Component.Components.TryGet(a_stateData.Owner, out ManagedOutputModule.Component outputC))
                return false;
            OutputSO output = outputC.Source.OutputData;
            if (!output.DisableAtZero)
                return false;
            return output.GetValue(outputC.ActorId, ref outputC.Data) == 0;
        }

        [Restores(C + "Condition_ManagedOutputDisabled", ".ctor")]
        public static void ManagedOutputDisabled_Ctor(Condition_ManagedOutputDisabled self) { }

        // ---- NeverLeaveTown
        [Restores(C + "Condition_NeverLeaveTown", "EvaluateInternal")]
        public static bool NeverLeaveTown_Eval(Condition_NeverLeaveTown self, State a_stateData)
        {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_stateData.Agent, out NPCDefinitionModule.Component defC))
                return false;
            NPCDefSO def = defC.m_npcDef;
            if (!def)
                return false;
            return defC.m_npcDef.m_neverLeaveTown;
        }

        [Restores(C + "Condition_NeverLeaveTown", ".ctor")]
        public static void NeverLeaveTown_Ctor(Condition_NeverLeaveTown self) { }

        // ---- OwnerHasActiveScheduleGoal
        [Restores(L + "Condition_OwnerHasActiveScheduleGoal", "EvaluateInternal")]
        public static bool OwnerHasActiveScheduleGoal_Eval(Condition_OwnerHasActiveScheduleGoal self, int a_target, State a_stateData)
        {
            if (!ScheduleModule.Component.Components.TryGet(a_target, out ScheduleModule.Component scheduleC))
                return false;
            if (scheduleC.ActiveLogicId <= 0)
                return false;
            ScheduleGoal[] goals = self.Goals;
            for (int i = 0; i < goals.Length; i++)
            {
                if (goals[i].IsIn(scheduleC.ActiveGoalMatch.UniqueGoalsMatched))
                {
                    if (!self.RequireAll)
                        return true;
                }
                else if (self.RequireAll)
                {
                    return false;
                }
            }
            return self.RequireAll;
        }

        [Restores(L + "Condition_OwnerHasActiveScheduleGoal", ".ctor")]
        public static void OwnerHasActiveScheduleGoal_Ctor(Condition_OwnerHasActiveScheduleGoal self) { }

        // ---- OwnerHasPendingRecipeOrder
        [Restores(L + "Condition_OwnerHasPendingRecipeOrder", "EvaluateInternal")]
        public static bool OwnerHasPendingRecipeOrder_Eval(Condition_OwnerHasPendingRecipeOrder self, int a_target, State a_stateData) =>
            Core.Actors.Modules.Inventories.InventoryModuleHelper.HasPendingOrder(a_stateData.Agent, a_stateData.Owner, false);

        [Restores(L + "Condition_OwnerHasPendingRecipeOrder", ".ctor")]
        public static void OwnerHasPendingRecipeOrder_Ctor(Condition_OwnerHasPendingRecipeOrder self) { }

        // ---- OwnerHasSchedule
        [Restores(L + "Condition_OwnerHasSchedule", "EvaluateInternal")]
        public static bool OwnerHasSchedule_Eval(Condition_OwnerHasSchedule self, int a_target, State a_stateData)
        {
            if (!ActorSchedule.Component.Components.TryGet(a_target, out ActorSchedule.Component scheduleC))
                return false;
            ActorSchedule[] schedules = self.Schedules;
            for (int i = 0; i < schedules.Length; i++)
            {
                ActorSchedule schedule = schedules[i];
                // ActorSchedule.Component.UniqueSchedules, inlined natively.
                if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC) == null)
                    scheduleC.RefreshUniqueSchedules();
                if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC).Contains(schedule))
                {
                    if (!self.RequireAll)
                        return true;
                }
                else if (self.RequireAll)
                {
                    return false;
                }
            }
            return self.RequireAll;
        }

        [Restores(L + "Condition_OwnerHasSchedule", ".ctor")]
        public static void OwnerHasSchedule_Ctor(Condition_OwnerHasSchedule self) { }

        // ---- OwnerOutputPrice
        [Restores(C + "Condition_OwnerOutputPrice", "EvaluateInternal")]
        public static bool OwnerOutputPrice_Eval(Condition_OwnerOutputPrice self, State a_stateData)
        {
            InputOutputData ioData = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            if (!ioData.Summaries.TryGetValue(a_stateData.Owner, out IOSummary summary))
                return true;
            foreach (ItemActorType item in summary.OutputPotential.Keys)
            {
                var categories = self.ItemCategory;
                int i = 0;
                for (; i < categories.Length; i++)
                {
                    if (categories[i].Equals(item.ItemCategory))
                        break;
                }
                if (i >= categories.Length)
                    return false;
                if (!item.ItemCategory.TryResolve(out var category))
                    return false;
                bool result;
                switch (Condition_OwnerOutputPrice.__f_m_cost(self))
                {
                    case Condition_OwnerOutputPrice.ECost.Specific:
                        result = self.Comparison.Evaluate(item.PurchaseCost);
                        break;
                    case Condition_OwnerOutputPrice.ECost.Cheap:
                        result = item.PurchaseCost <= category.CheapCost;
                        break;
                    case Condition_OwnerOutputPrice.ECost.Expensive:
                        result = item.PurchaseCost >= category.ExpensiveCost;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
                if (result)
                    return true;
            }
            return true;
        }

        [Restores(C + "Condition_OwnerOutputPrice", ".ctor")]
        public static void OwnerOutputPrice_Ctor(Condition_OwnerOutputPrice self) { }

        // ---- OwnerStatCapReached / IsEmpty / Threshold
        [Restores(L + "Condition_OwnerStatCapReached", "EvaluateInternal")]
        public static bool OwnerStatCapReached_Eval(Condition_OwnerStatCapReached self, int a_target, State a_stateData)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC))
                return false;
            int value = statC.GetRawStatValue(self.Stat, false);
            // StatModule.Component.GetCap(Stat, true), inlined natively.
            int cap = statC.GetCap(self.Stat, true);
            if (value >= cap)
                return true;
            return Math.Abs(value - cap) <= self.Threshold;
        }

        [Restores(L + "Condition_OwnerStatCapReached", ".ctor")]
        public static void OwnerStatCapReached_Ctor(Condition_OwnerStatCapReached self) => self.Threshold = 1000;

        [Restores(L + "Condition_OwnerStatIsEmpty", "EvaluateInternal")]
        public static bool OwnerStatIsEmpty_Eval(Condition_OwnerStatIsEmpty self, int a_target, State a_stateData)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC))
                return false;
            return statC.GetRawStatValue(self.Stat, false) <= 0;
        }

        [Restores(L + "Condition_OwnerStatIsEmpty", ".ctor")]
        public static void OwnerStatIsEmpty_Ctor(Condition_OwnerStatIsEmpty self) { }

        [Restores(L + "Condition_OwnerStatThreshold", "EvaluateInternal")]
        public static bool OwnerStatThreshold_Eval(Condition_OwnerStatThreshold self, int a_target, State a_stateData)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC))
                return false;
            int value = statC.GetRawStatValue(self.Stat, false);
            // StatModule.Component.GetCap(Stat, true), inlined natively.
            int cap = statC.GetCap(self.Stat, true);
            int threshold = Mathf.FloorToInt(cap * self.Percent.Target);
            if (!FloatComparison.Compare(self.Percent.ComparisonType, value, threshold))
                return false;
            switch (self.Direction)
            {
                case Condition_OwnerStatThreshold.EDirection.Any:
                    return true;
                case Condition_OwnerStatThreshold.EDirection.Increasing:
                {
                    int raw = statC.GetRawStatValue(self.Stat, false);
                    return raw - statC.GetPrevRawStatValue(self.Stat) > 0;
                }
                case Condition_OwnerStatThreshold.EDirection.Decreasing:
                {
                    int raw = statC.GetRawStatValue(self.Stat, false);
                    return raw - statC.GetPrevRawStatValue(self.Stat) < 0;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(L + "Condition_OwnerStatThreshold", ".ctor")]
        public static void OwnerStatThreshold_Ctor(Condition_OwnerStatThreshold self) { }

        // ---- StatValue
        [Restores(L + "Condition_StatValue", "EvaluateInternal")]
        public static bool StatValue_Eval(Condition_StatValue self, int a_target, State a_stateData)
        {
            using (Condition_StatValue.__f_s_marker_Condition_StatValue().Auto())
            {
                if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC))
                    return false;
                int value = self.RawValue ? statC.GetRawStatValue(self.Stat, false) : statC.GetStatValue(self.Stat, false);
                return self.Comparison.Evaluate(value);
            }
        }

        [Restores(L + "Condition_StatValue", ".ctor")]
        public static void StatValue_Ctor(Condition_StatValue self) { }

        [Restores(L + "Condition_StatValue", ".cctor")]
        public static void StatValue_Cctor() => Condition_StatValue.__f_s_marker_Condition_StatValue() = new ProfilerMarker("Condition_StatValue");

        // ---- PlayerHasHeardDialogue
        [Restores(L + "Condition_PlayerHasHeardDialogue", "EvaluateInternal")]
        public static bool PlayerHasHeardDialogue_Eval(Condition_PlayerHasHeardDialogue self, State a_stateData)
        {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ConversationHistory history);
            return history.HasSeen(Condition_PlayerHasHeardDialogue.__f_m_dialogue(self));
        }

        [Restores(L + "Condition_PlayerHasHeardDialogue", ".ctor")]
        public static void PlayerHasHeardDialogue_Ctor(Condition_PlayerHasHeardDialogue self) { }

        // ---- ResidentTally
        [Restores(L + "Condition_ResidentTally", "EvaluateInternal")]
        public static bool ResidentTally_Eval(Condition_ResidentTally self, State a_stateData) =>
            self.Comparison.Evaluate(NPCUtils.GetCurrentTownieCount());

        [Restores(L + "Condition_ResidentTally", ".ctor")]
        public static void ResidentTally_Ctor(Condition_ResidentTally self) { }

        // ---- TimeWindow
        [Restores(C + "Condition_TimeWindow", "EvaluateInternal")]
        public static bool TimeWindow_Eval(Condition_TimeWindow self, CalendarTime a_time, CalendarData a_data)
        {
            // TimeWindow.IsInTimeWindow(CalendarData, CalendarTime), inlined natively.
            return Condition_TimeWindow.__f_m_timeWindow(self).IsInTimeWindow(a_data, a_time);
        }

        [Restores(C + "Condition_TimeWindow", ".ctor")]
        public static void TimeWindow_Ctor(Condition_TimeWindow self) { }

        // ---- ToolState
        [Restores(L + "Condition_ToolState", "EvaluateInternal")]
        public static bool ToolState_Eval(Condition_ToolState self, int a_target, State a_stateData)
        {
            if (!ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC))
                return false;
            return self.State == toolC.State;
        }

        [Restores(L + "Condition_ToolState", ".ctor")]
        public static void ToolState_Ctor(Condition_ToolState self) { }

        // ---- VehicleIsInGarage
        [Restores(L + "Condition_VehicleIsInGarage", "EvaluateInternal")]
        public static bool VehicleIsInGarage_Eval(Condition_VehicleIsInGarage self, int a_target, State a_stateData)
        {
            if (VehicleModule.Component.Components.TryGet(a_target, out VehicleModule.Component vehicleC))
                return vehicleC.GarageId > 0;
            if (!VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC))
                return false;
            if (driverC.ReservedVehicleId <= 0)
                return false;
            if (!VehicleModule.Component.Components.TryGet(driverC.ReservedVehicleId, out vehicleC))
                return false;
            if (vehicleC.GarageId <= 0)
                return false;
            return VehicleSystem.Instance.GetVehicleAtGarageOrDriveway(vehicleC.GarageId, false) > 0;
        }

        [Restores(L + "Condition_VehicleIsInGarage", ".ctor")]
        public static void VehicleIsInGarage_Ctor(Condition_VehicleIsInGarage self) { }
    }
}
