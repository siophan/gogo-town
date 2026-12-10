using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.GameData;
using Core.GameLogic.Logic.Comparisons;
using Core.InputOutput;
using Core.Items;
using Core.Managers;
using Core.NPC.Traits;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/Condition_<Name>.txt for each condition below (Core.Conditions.Logic / .Common).
    public static class R7ConditionsLogicB
    {
        const string L = "Core.Conditions.Logic.";
        const string C = "Core.Conditions.Common.";

        // ---- GoalMet
        [Restores(L + "Condition_GoalMet", "EvaluateInternal")]
        public static bool GoalMet_Eval(Condition_GoalMet self, int a_target, State a_stateData)
        {
            if (!ActorSchedule.Component.Components.TryGet(a_target, out ActorSchedule.Component scheduleC))
                return false;
            switch (self.When)
            {
                case Condition_GoalMet.EWhen.Today: return scheduleC.GoalMetToday(self.Goal);
                case Condition_GoalMet.EWhen.Yesterday: return scheduleC.GoalMetYesterday(self.Goal);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(L + "Condition_GoalMet", ".ctor")]
        public static void GoalMet_Ctor(Condition_GoalMet self) { }

        // ---- GoalTally
        [Restores(L + "Condition_GoalTally", "EvaluateInternal")]
        public static bool GoalTally_Eval(Condition_GoalTally self, int a_target, State a_stateData)
        {
            if (!ActorSchedule.Component.Components.TryGet(a_target, out ActorSchedule.Component scheduleC))
                return false;
            Dictionary<ScheduleGoal, int> tally = ActorSchedule.Component.__f_m_goalTally(ref scheduleC);
            int a = tally != null ? tally.GetValueOrDefault(self.GoalA) : 0;
            tally = ActorSchedule.Component.__f_m_goalTally(ref scheduleC);
            int b = tally != null ? tally.GetValueOrDefault(self.GoalB) : 0;
            return IntComparison.Compare(self.Comparison, a, b);
        }

        [Restores(L + "Condition_GoalTally", ".ctor")]
        public static void GoalTally_Ctor(Condition_GoalTally self) { }

        // ---- HasActiveActionMap
        [Restores(L + "Condition_HasActiveActionMap", "EvaluateInternal")]
        public static bool HasActiveActionMap_Eval(Condition_HasActiveActionMap self, int a_target, State a_stateData)
        {
            ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(a_target);
            // ActionMapModule.Component.ActiveActionMap, inlined natively.
            return ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map == self.ActionMap;
        }

        [Restores(L + "Condition_HasActiveActionMap", ".ctor")]
        public static void HasActiveActionMap_Ctor(Condition_HasActiveActionMap self) { }

        // ---- HasBattery
        [Restores(L + "Condition_HasBattery", "EvaluateInternal")]
        public static bool HasBattery_Eval(Condition_HasBattery self, int a_target, State a_stateData)
        {
            if (ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC))
                return HasBattery_GetValue(self, toolC);
            if (!ToolInteractorModule.Component.Components.TryGet(a_target, out ToolInteractorModule.Component interactorC))
                return true;
            if (interactorC.ToolActorId <= 0)
                return true;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component heldToolC))
                return true;
            return HasBattery_GetValue(self, heldToolC);
        }

        [Restores(L + "Condition_HasBattery", "GetValue")]
        public static bool HasBattery_GetValue(Condition_HasBattery self, ToolModule.Component a_toolC)
        {
            switch (self.Choice)
            {
                case Condition_HasBattery.EChoice.HasFullBattery: return a_toolC.BatteryProgress >= 1f;
                case Condition_HasBattery.EChoice.HasSomeBattery: return a_toolC.BatteryProgress > 0f;
                case Condition_HasBattery.EChoice.HasNoBattery: return !(a_toolC.BatteryProgress > 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(L + "Condition_HasBattery", ".ctor")]
        public static void HasBattery_Ctor(Condition_HasBattery self) { }

        // ---- HasEmptySlotWithPermission / HasPermissionsHolder (m_checkRoot is not read natively)
        [Restores(C + "Condition_HasEmptySlotWithPermission", "EvaluateInternal")]
        public static bool HasEmptySlot_Eval(Condition_HasEmptySlotWithPermission self, State a_stateData)
        {
            if (!OwnerModule.Component.Components.TryGet(a_stateData.Owner, out OwnerModule.Component ownerC))
            {
                int root = Actor.GetRootActor(a_stateData.Owner);
                if (root == a_stateData.Owner)
                    return false;
                if (!OwnerModule.Component.Components.TryGet(root, out ownerC))
                    return false;
            }
            return ownerC.HasEmptySlotWithPermission(Condition_HasEmptySlotWithPermission.__f_m_permission(self));
        }

        [Restores(C + "Condition_HasEmptySlotWithPermission", ".ctor")]
        public static void HasEmptySlot_Ctor(Condition_HasEmptySlotWithPermission self) { }

        [Restores(C + "Condition_HasPermissionsHolder", "EvaluateInternal")]
        public static bool HasPermissionsHolder_Eval(Condition_HasPermissionsHolder self, State a_stateData)
        {
            if (!OwnerModule.Component.Components.TryGet(a_stateData.Owner, out OwnerModule.Component ownerC))
            {
                int root = Actor.GetRootActor(a_stateData.Owner);
                if (root == a_stateData.Owner)
                    return false;
                if (!OwnerModule.Component.Components.TryGet(root, out ownerC))
                    return false;
            }
            return ownerC.HasFilledSlotWithPermission(Condition_HasPermissionsHolder.__f_m_permission(self));
        }

        [Restores(C + "Condition_HasPermissionsHolder", ".ctor")]
        public static void HasPermissionsHolder_Ctor(Condition_HasPermissionsHolder self) { }

        // ---- HasFitout
        [Restores(C + "Condition_HasFitout", "EvaluateInternal")]
        public static bool HasFitout_Eval(Condition_HasFitout self, State a_stateData)
        {
            if (!FitoutModule.Component.Components.TryGet(a_stateData.Owner, out FitoutModule.Component fitoutC))
                return false;
            return fitoutC.HasFitout;
        }

        [Restores(C + "Condition_HasFitout", ".ctor")]
        public static void HasFitout_Ctor(Condition_HasFitout self) { }

        // ---- HasHeldItem
        [Restores(L + "Condition_HasHeldItem", "EvaluateInternal")]
        public static bool HasHeldItem_Eval(Condition_HasHeldItem self, State a_stateData)
        {
            int agent = a_stateData.Agent;
            if (!HoldModule.Component.Components.TryGetInChildren(agent, out HoldModule.Component holdC, out int _))
                return false;
            int held = holdC.HeldActorId;
            if (held <= 0)
                return false;
            if (!Condition_HasHeldItem.__f_m_checkConsumable(self))
                return true;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(held) is ItemActorType item))
                return false;
            return item.GetConsumeAction(a_stateData.Agent, false);
        }

        [Restores(L + "Condition_HasHeldItem", ".ctor")]
        public static void HasHeldItem_Ctor(Condition_HasHeldItem self) { }

        // ---- HasHoldableItem
        [Restores(L + "Condition_HasHoldableItem", "EvaluateInternal")]
        public static bool HasHoldableItem_Eval(Condition_HasHoldableItem self, State a_stateData)
        {
            if (!StorageModule.Component.Components.TryGet(a_stateData.Agent, out StorageModule.Component storageC))
                return false;
            if (!HoldModule.Component.Components.TryGetInChildren(a_stateData.Agent, out HoldModule.Component holdC, out int _))
                return false;
            var items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
            if (items != null && items.Count != 0)
                return true;
            return holdC.HeldActorId > 0;
        }

        [Restores(L + "Condition_HasHoldableItem", ".ctor")]
        public static void HasHoldableItem_Ctor(Condition_HasHoldableItem self) { }

        // ---- HasIngredientsForRecipe
        [Restores(C + "Condition_HasIngredientsForRecipe", "EvaluateInternal")]
        public static bool HasIngredients_Eval(Condition_HasIngredientsForRecipe self, State a_stateData) =>
            InventoryModuleHelper.HasIngredientsForRecipe(a_stateData.Owner);

        [Restores(C + "Condition_HasIngredientsForRecipe", ".ctor")]
        public static void HasIngredients_Ctor(Condition_HasIngredientsForRecipe self) { }

        // ---- HasItemInStorage
        [Restores(L + "Condition_HasItemInStorage", "EvaluateInternal")]
        public static bool HasItemInStorage_Eval(Condition_HasItemInStorage self, int a_target, State a_stateData)
        {
            if (StorageModule.Component.Components.TryGet(a_target, out StorageModule.Component storageC))
                return HasItemInStorage_CheckStorage(self, storageC);
            if (!StorageModule.Component.Components.TryGetInChildren(a_target, out StorageModule.Component childC, out int _))
                return false;
            return HasItemInStorage_CheckStorage(self, childC);
        }

        [Restores(L + "Condition_HasItemInStorage", "CheckStorage")]
        public static bool HasItemInStorage_CheckStorage(Condition_HasItemInStorage self, StorageModule.Component a_storage)
        {
            if (self.ItemActorType)
                return a_storage.StoredItems.GetQuantity(self.ItemActorType) > 0;
            var items = ItemStorage<ItemActorType>.__f_m_items(a_storage.StoredItems);
            return items != null && items.Count != 0;
        }

        [Restores(L + "Condition_HasItemInStorage", ".ctor")]
        public static void HasItemInStorage_Ctor(Condition_HasItemInStorage self) { }

        // ---- HasOtherInteractors
        [Restores(L + "Condition_HasOtherInteractors", "EvaluateInternal")]
        public static bool HasOtherInteractors_Eval(Condition_HasOtherInteractors self, int a_target, State a_stateData)
        {
            ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(a_target);
            HashSet<int> active = actionsC.CurrentActiveActors;
            if (active == null)
                return false;
            foreach (int id in active)
            {
                if (id == a_stateData.Agent)
                    continue;
                if (id >= 1 && id <= 4)
                    continue;
                return true;
            }
            return false;
        }

        [Restores(L + "Condition_HasOtherInteractors", ".ctor")]
        public static void HasOtherInteractors_Ctor(Condition_HasOtherInteractors self) { }

        // ---- HasParent
        [Restores(L + "Condition_HasParent", "EvaluateInternal")]
        public static bool HasParent_Eval(Condition_HasParent self, int a_target, State a_stateData) => Actor.ActorHasParent(a_target);

        [Restores(L + "Condition_HasParent", ".ctor")]
        public static void HasParent_Ctor(Condition_HasParent self) { }

        // ---- HasPreferredItem
        [Restores(C + "Condition_HasPreferredItem", "EvaluateInternal")]
        public static bool HasPreferredItem_Eval(Condition_HasPreferredItem self, State a_stateData)
        {
            InputOutputData ioData = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            if (!ioData.Summaries.TryGetValue(a_stateData.Owner, out IOSummary summary))
                return true;
            return Trait_ItemPriority.CanAcceptItem(a_stateData.Agent, summary.OutputPotential.Keys);
        }

        [Restores(C + "Condition_HasPreferredItem", ".ctor")]
        public static void HasPreferredItem_Ctor(Condition_HasPreferredItem self) { }

        // ---- HasRecentlyExecutedAction
        [Restores(C + "Condition_HasRecentlyExecutedAction", "EvaluateInternal")]
        public static bool HasRecentlyExecuted_Eval(Condition_HasRecentlyExecutedAction self, State a_stateData)
        {
            if (!ScheduleModule.Component.Components.TryGet(a_stateData.Agent, out ScheduleModule.Component scheduleC))
                return false;
            double seconds = a_stateData.Time.HasValue
                ? a_stateData.Time.Value.TotalTimeInSeconds
                : SingletonManager<CalendarManager>.Instance.m_time.TotalTimeInSeconds;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            int owner = a_stateData.Owner;
            int minutes = (int)Math.Floor(seconds / data.SecondsPerMinute);
            return scheduleC.HasRecentlyExecuted(owner, minutes - Condition_HasRecentlyExecutedAction.__f_m_time(self));
        }

        [Restores(C + "Condition_HasRecentlyExecutedAction", ".ctor")]
        public static void HasRecentlyExecuted_Ctor(Condition_HasRecentlyExecutedAction self) { }

        // ---- HasReservedVehicle
        [Restores(L + "Condition_HasReservedVehicle", "EvaluateInternal")]
        public static bool HasReservedVehicle_Eval(Condition_HasReservedVehicle self, int a_target, State a_stateData)
        {
            if (!VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC))
                return false;
            return driverC.ReservedVehicleId > 0;
        }

        [Restores(L + "Condition_HasReservedVehicle", ".ctor")]
        public static void HasReservedVehicle_Ctor(Condition_HasReservedVehicle self) { }
    }
}
