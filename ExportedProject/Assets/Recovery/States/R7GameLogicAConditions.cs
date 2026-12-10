using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Schedules;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.GameLogic.Logic.Comparisons;
using Core.GameLogic.Logic.Conditions;
using Core.Managers;
using Core.Sim.Systems;
using Core.Story;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Native: Recovery/isil-annotated/LogicCondition*.txt, Comparison*.txt, FloatComparison.txt, IntComparison.txt.
    // CreateNew builds the matching Core.Conditions element and copies the settings; GetNew (restored) adds id/invert.
    public static class R7GameLogicAConditions
    {
        const string NS = "Core.GameLogic.Logic.Conditions.";
        const string CMP = "Core.GameLogic.Logic.Comparisons.";

        // ================================================================ comparisons

        [Restores(CMP + "Comparison", ".ctor")]
        public static void Comparison_Ctor(Comparison self) { }

        [Restores(CMP + "Comparison`1", ".ctor")]
        public static void ComparisonT_Ctor<T>(Core.GameLogic.Logic.Comparisons.Comparison<T> self) { }

        [Restores(CMP + "FloatComparison", ".ctor")]
        public static void FloatComparison_Ctor(FloatComparison self) { }

        // Equal uses an epsilon test here, unlike the static Compare.
        [Restores(CMP + "FloatComparison", "Evaluate")]
        public static bool FloatComparison_Evaluate(FloatComparison self, float a_value)
        {
            switch (self.ComparisonType)
            {
                case Comparison.EComparison.GreaterThan: return a_value > self.Target;
                case Comparison.EComparison.LessThan: return self.Target > a_value;
                case Comparison.EComparison.GreaterThanOrEqualTo: return a_value >= self.Target;
                case Comparison.EComparison.LessThanOrEqualTo: return self.Target >= a_value;
                case Comparison.EComparison.Equal: return Mathf.Epsilon > Math.Abs(a_value - self.Target);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(CMP + "FloatComparison", "Compare")]
        public static bool FloatComparison_Compare(Comparison.EComparison a_comparisonType, float a_value, float a_target)
        {
            switch (a_comparisonType)
            {
                case Comparison.EComparison.GreaterThan: return a_value > a_target;
                case Comparison.EComparison.LessThan: return a_target > a_value;
                case Comparison.EComparison.GreaterThanOrEqualTo: return a_value >= a_target;
                case Comparison.EComparison.LessThanOrEqualTo: return a_target >= a_value;
                case Comparison.EComparison.Equal: return a_value == a_target;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(CMP + "IntComparison", ".ctor")]
        public static void IntComparison_Ctor(IntComparison self) { }

        [Restores(CMP + "IntComparison", "Evaluate")]
        public static bool IntComparison_Evaluate(IntComparison self, int a_value) =>
            IntComparison.Compare(self.ComparisonType, a_value, self.Target);

        [Restores(CMP + "IntComparison", "Compare")]
        public static bool IntComparison_Compare(Comparison.EComparison a_comparisonType, int a_value, int a_target)
        {
            switch (a_comparisonType)
            {
                case Comparison.EComparison.GreaterThan: return a_value > a_target;
                case Comparison.EComparison.LessThan: return a_value < a_target;
                case Comparison.EComparison.GreaterThanOrEqualTo: return a_value >= a_target;
                case Comparison.EComparison.LessThanOrEqualTo: return a_value <= a_target;
                case Comparison.EComparison.Equal: return a_value == a_target;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ LogicCondition / SO

        [Restores(NS + "LogicCondition", ".ctor")]
        public static void LogicCondition_Ctor(LogicCondition self) { }

        [Restores(NS + "LogicConditionSO", ".ctor")]
        public static void LogicConditionSO_Ctor(LogicConditionSO self)
        {
            self.Condition = new LogicCondition();
        }

        [Restores(NS + "LogicConditionSO", "Evaluate")]
        public static bool LogicConditionSO_Evaluate(LogicConditionSO self, int a_targetId) =>
            self.Condition.Group.Evaluate(a_targetId, a_targetId);

        [Restores(NS + "LogicConditionSO", "Evaluate")]
        public static bool LogicConditionSO_Evaluate(LogicConditionSO self, int a_agentId, int a_ownerId) =>
            self.Condition.Group.Evaluate(a_agentId, a_ownerId);

        // ================================================================ elements

        [Restores(NS + "LogicCondition_ActorExists", ".ctor")]
        public static void ActorExists_Ctor(LogicCondition_ActorExists self) { }

        [Restores(NS + "LogicCondition_ActorExists", "CreateNew")]
        public static ConditionElement ActorExists_CreateNew(LogicCondition_ActorExists self) => new Condition_ActorExists();

        [Restores(NS + "LogicCondition_ActorExists", "EvaluateInternal")]
        public static bool ActorExists_EvaluateInternal(LogicCondition_ActorExists self, int a_target) =>
            SingletonManager<ActorManager>.Instance.HasActor(a_target, true);

        [Restores(NS + "LogicCondition_ActorState", ".ctor")]
        public static void ActorState_Ctor(LogicCondition_ActorState self) { }

        [Restores(NS + "LogicCondition_ActorState", "CreateNew")]
        public static ConditionElement ActorState_CreateNew(LogicCondition_ActorState self)
        {
            Condition_ActorState created = new Condition_ActorState();
            created.State = LogicCondition_ActorState.__f_m_state(self);
            return created;
        }

        [Restores(NS + "LogicCondition_ActorState", "EvaluateInternal")]
        public static bool ActorState_EvaluateInternal(LogicCondition_ActorState self, int a_target)
        {
            if (!ActorStateModule.Component.Components.TryGet(a_target, out ActorStateModule.Component stateC)) return false;
            return stateC.States.Contains(LogicCondition_ActorState.__f_m_state(self));
        }

        [Restores(NS + "LogicCondition_ArrivingAtGarage", ".ctor")]
        public static void ArrivingAtGarage_Ctor(LogicCondition_ArrivingAtGarage self) { }

        [Restores(NS + "LogicCondition_ArrivingAtGarage", "CreateNew")]
        public static ConditionElement ArrivingAtGarage_CreateNew(LogicCondition_ArrivingAtGarage self) => new Condition_ArrivingAtGarage();

        [Restores(NS + "LogicCondition_ArrivingAtGarage", "EvaluateInternal")]
        public static bool ArrivingAtGarage_EvaluateInternal(LogicCondition_ArrivingAtGarage self, int a_target)
        {
            if (!VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC)) return false;
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) return false;
            VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(driverC.VehicleActorId);
            if (!vehicleC.IsArrivingAtGarage) return false;
            return VehicleSystem.Instance.IsMyGarageNearby(vehicleC.ActorId, out int _);
        }

        [Restores(NS + "LogicCondition_CanUseTool", ".ctor")]
        public static void CanUseTool_Ctor(LogicCondition_CanUseTool self) { }

        [Restores(NS + "LogicCondition_CanUseTool", "CreateNew")]
        public static ConditionElement CanUseTool_CreateNew(LogicCondition_CanUseTool self) => new Condition_CanUseTool();

        [Restores(NS + "LogicCondition_CanUseTool", "EvaluateInternal")]
        public static bool CanUseTool_EvaluateInternal(LogicCondition_CanUseTool self, int a_agent, int a_owner)
        {
            int target = self.GetTarget(a_agent, a_owner);
            if (!self.HasBattery(target)) return false;
            return self.HasPendingActions(target, a_owner);
        }

        // The tool itself, else the tool its interactor holds; no tool found: false.
        [Restores(NS + "LogicCondition_CanUseTool", "HasBattery")]
        public static bool CanUseTool_HasBattery(LogicCondition_CanUseTool self, int a_target)
        {
            if (ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC)) return toolC.BatteryProgress > 0f;
            if (!ToolInteractorModule.Component.Components.TryGet(a_target, out ToolInteractorModule.Component interactorC)) return false;
            if (interactorC.ToolActorId <= 0) return false;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component heldC)) return false;
            return heldC.BatteryProgress > 0f;
        }

        [Restores(NS + "LogicCondition_CanUseTool", "HasPendingActions")]
        public static bool CanUseTool_HasPendingActions(LogicCondition_CanUseTool self, int a_target, int a_owner)
        {
            throw new Exception("Nothing should be using this");
        }

        [Restores(NS + "LogicCondition_GameFlag", ".ctor")]
        public static void GameFlag_Ctor(LogicCondition_GameFlag self) { }

        [Restores(NS + "LogicCondition_GameFlag", "CreateNew")]
        public static ConditionElement GameFlag_CreateNew(LogicCondition_GameFlag self)
        {
            Condition_GameFlag created = new Condition_GameFlag();
            created.Flag = LogicCondition_GameFlag.__f_m_flag(self);
            created.Value = LogicCondition_GameFlag.__f_m_value(self);
            return created;
        }

        [Restores(NS + "LogicCondition_GameFlag", "EvaluateInternal")]
        public static bool GameFlag_EvaluateInternal(LogicCondition_GameFlag self, int a_target) =>
            SingletonManager<StoryManager>.Instance.IsFlag(LogicCondition_GameFlag.__f_m_flag(self), LogicCondition_GameFlag.__f_m_value(self));

        [Restores(NS + "LogicCondition_GarageHasVehicle", ".ctor")]
        public static void GarageHasVehicle_Ctor(LogicCondition_GarageHasVehicle self) { }

        [Restores(NS + "LogicCondition_GarageHasVehicle", "CreateNew")]
        public static ConditionElement GarageHasVehicle_CreateNew(LogicCondition_GarageHasVehicle self) => new Condition_GarageHasVehicle();

        [Restores(NS + "LogicCondition_GarageHasVehicle", "EvaluateInternal")]
        public static bool GarageHasVehicle_EvaluateInternal(LogicCondition_GarageHasVehicle self, int a_target)
        {
            if (!GarageModule.Component.Components.TryGet(a_target, out GarageModule.Component garageC)) return false;
            return garageC.VehicleActorId > 0;
        }

        [Restores(NS + "LogicCondition_GoalMet", ".ctor")]
        public static void GoalMet_Ctor(LogicCondition_GoalMet self) { }

        [Restores(NS + "LogicCondition_GoalMet", "CreateNew")]
        public static ConditionElement GoalMet_CreateNew(LogicCondition_GoalMet self)
        {
            Condition_GoalMet created = new Condition_GoalMet();
            created.When = (Condition_GoalMet.EWhen)(int)LogicCondition_GoalMet.__f_m_when(self);
            created.Goal = LogicCondition_GoalMet.__f_m_goal(self);
            return created;
        }

        [Restores(NS + "LogicCondition_GoalMet", "EvaluateInternal")]
        public static bool GoalMet_EvaluateInternal(LogicCondition_GoalMet self, int a_target)
        {
            if (!ActorSchedule.Component.Components.TryGet(a_target, out ActorSchedule.Component scheduleC)) return false;
            switch (LogicCondition_GoalMet.__f_m_when(self))
            {
                case LogicCondition_GoalMet.EWhen.Today: return scheduleC.GoalMetToday(LogicCondition_GoalMet.__f_m_goal(self));
                case LogicCondition_GoalMet.EWhen.Yesterday: return scheduleC.GoalMetYesterday(LogicCondition_GoalMet.__f_m_goal(self));
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(NS + "LogicCondition_HasActiveActionMap", ".ctor")]
        public static void HasActiveActionMap_Ctor(LogicCondition_HasActiveActionMap self) { }

        [Restores(NS + "LogicCondition_HasActiveActionMap", "CreateNew")]
        public static ConditionElement HasActiveActionMap_CreateNew(LogicCondition_HasActiveActionMap self)
        {
            Condition_HasActiveActionMap created = new Condition_HasActiveActionMap();
            created.ActionMap = LogicCondition_HasActiveActionMap.__f_m_actionMap(self);
            return created;
        }

        [Restores(NS + "LogicCondition_HasActiveActionMap", "EvaluateInternal")]
        public static bool HasActiveActionMap_EvaluateInternal(LogicCondition_HasActiveActionMap self, int a_target)
        {
            ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(a_target);
            return ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map == LogicCondition_HasActiveActionMap.__f_m_actionMap(self);
        }

        [Restores(NS + "LogicCondition_HasBattery", ".ctor")]
        public static void HasBattery_Ctor(LogicCondition_HasBattery self) { }

        [Restores(NS + "LogicCondition_HasBattery", "CreateNew")]
        public static ConditionElement HasBattery_CreateNew(LogicCondition_HasBattery self)
        {
            Condition_HasBattery created = new Condition_HasBattery();
            created.Choice = (Condition_HasBattery.EChoice)(int)LogicCondition_HasBattery.__f_m_choice(self);
            return created;
        }

        // The tool itself, else the tool its interactor holds; no tool found: true.
        [Restores(NS + "LogicCondition_HasBattery", "EvaluateInternal")]
        public static bool HasBattery_EvaluateInternal(LogicCondition_HasBattery self, int a_target)
        {
            if (ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC)) return self.GetValue(toolC);
            if (!ToolInteractorModule.Component.Components.TryGet(a_target, out ToolInteractorModule.Component interactorC)) return true;
            if (interactorC.ToolActorId <= 0) return true;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component heldC)) return true;
            return self.GetValue(heldC);
        }

        [Restores(NS + "LogicCondition_HasBattery", "GetValue")]
        public static bool HasBattery_GetValue(LogicCondition_HasBattery self, ToolModule.Component a_toolC)
        {
            switch (LogicCondition_HasBattery.__f_m_choice(self))
            {
                case LogicCondition_HasBattery.EChoice.HasFullBattery: return a_toolC.BatteryProgress >= 1f;
                case LogicCondition_HasBattery.EChoice.HasSomeBattery: return a_toolC.BatteryProgress > 0f;
                case LogicCondition_HasBattery.EChoice.HasNoBattery: return a_toolC.BatteryProgress <= 0f;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(NS + "LogicCondition_HasItemInStorage", ".ctor")]
        public static void HasItemInStorage_Ctor(LogicCondition_HasItemInStorage self) { }

        [Restores(NS + "LogicCondition_HasItemInStorage", "CreateNew")]
        public static ConditionElement HasItemInStorage_CreateNew(LogicCondition_HasItemInStorage self)
        {
            Condition_HasItemInStorage created = new Condition_HasItemInStorage();
            created.ItemActorType = LogicCondition_HasItemInStorage.__f_m_itemActorType(self);
            return created;
        }

        [Restores(NS + "LogicCondition_HasItemInStorage", "EvaluateInternal")]
        public static bool HasItemInStorage_EvaluateInternal(LogicCondition_HasItemInStorage self, int a_target)
        {
            if (StorageModule.Component.Components.TryGet(a_target, out StorageModule.Component storageC)) return self.CheckStorage(storageC);
            if (!StorageModule.Component.Components.TryGetInChildren(a_target, out StorageModule.Component childC, out int _)) return false;
            return self.CheckStorage(childC);
        }

        // A set item type: any of it stored. No item type: anything stored.
        [Restores(NS + "LogicCondition_HasItemInStorage", "CheckStorage")]
        public static bool HasItemInStorage_CheckStorage(LogicCondition_HasItemInStorage self, StorageModule.Component a_storage)
        {
            if (LogicCondition_HasItemInStorage.__f_m_itemActorType(self) != null) return a_storage.StoredItems.GetQuantity(LogicCondition_HasItemInStorage.__f_m_itemActorType(self)) > 0;
            return a_storage.StoredItems.Count != 0;
        }

        [Restores(NS + "LogicCondition_HasOtherInteractors", ".ctor")]
        public static void HasOtherInteractors_Ctor(LogicCondition_HasOtherInteractors self) { }

        [Restores(NS + "LogicCondition_HasOtherInteractors", "CreateNew")]
        public static ConditionElement HasOtherInteractors_CreateNew(LogicCondition_HasOtherInteractors self) => new Condition_HasOtherInteractors();

        // Another non-player actor (not the agent) is actively using the target's actions.
        [Restores(NS + "LogicCondition_HasOtherInteractors", "EvaluateInternal")]
        public static bool HasOtherInteractors_EvaluateInternal(LogicCondition_HasOtherInteractors self, int a_agent, int a_owner)
        {
            int target = self.GetTarget(a_agent, a_owner);
            ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(target);
            HashSet<int> actors = actionsC.CurrentActiveActors;
            if (actors == null) return false;
            foreach (int actor in actors)
            {
                if (actor == a_agent) continue;
                if (actor >= 1 && actor <= 4) continue;
                return true;
            }
            return false;
        }

        [Restores(NS + "LogicCondition_HasParent", ".ctor")]
        public static void HasParent_Ctor(LogicCondition_HasParent self) { }

        [Restores(NS + "LogicCondition_HasParent", "CreateNew")]
        public static ConditionElement HasParent_CreateNew(LogicCondition_HasParent self) => new Condition_HasParent();

        [Restores(NS + "LogicCondition_HasParent", "EvaluateInternal")]
        public static bool HasParent_EvaluateInternal(LogicCondition_HasParent self, int a_target) => Actor.ActorHasParent(a_target);

        [Restores(NS + "LogicCondition_HasPendingRecipeOrder", ".ctor")]
        public static void HasPendingRecipeOrder_Ctor(LogicCondition_HasPendingRecipeOrder self) { }

        [Restores(NS + "LogicCondition_HasPendingRecipeOrder", "CreateNew")]
        public static ConditionElement HasPendingRecipeOrder_CreateNew(LogicCondition_HasPendingRecipeOrder self) => new Condition_OwnerHasPendingRecipeOrder();

        [Restores(NS + "LogicCondition_HasPendingRecipeOrder", "EvaluateInternal")]
        public static bool HasPendingRecipeOrder_EvaluateInternal(LogicCondition_HasPendingRecipeOrder self, int a_agent, int a_owner) => false;

        [Restores(NS + "LogicCondition_InventoryStorageState", ".ctor")]
        public static void InventoryStorageState_Ctor(LogicCondition_InventoryStorageState self) { }

        [Restores(NS + "LogicCondition_InventoryStorageState", "EvaluateInternal")]
        public static bool InventoryStorageState_EvaluateInternal(LogicCondition_InventoryStorageState self, int a_target, ConditionElement.StateData a_stateData)
        {
            int storage;
            switch (LogicCondition_InventoryStorageState.__f_m_type(self))
            {
                case LogicCondition_InventoryStorageState.EType.Input: storage = InventoryModuleHelper.GetInputStorage(a_target); break;
                case LogicCondition_InventoryStorageState.EType.Output: storage = InventoryModuleHelper.GetOutputStorage(a_target); break;
                default: throw new ArgumentOutOfRangeException();
            }
            return self.__base_EvaluateInternal(storage, a_stateData);
        }

        [Restores(NS + "LogicCondition_IsActiveActor", ".ctor")]
        public static void IsActiveActor_Ctor(LogicCondition_IsActiveActor self) { }

        [Restores(NS + "LogicCondition_IsActiveActor", "CreateNew")]
        public static ConditionElement IsActiveActor_CreateNew(LogicCondition_IsActiveActor self) => new Condition_IsActiveActor();

        [Restores(NS + "LogicCondition_IsActiveActor", "EvaluateInternal")]
        public static bool IsActiveActor_EvaluateInternal(LogicCondition_IsActiveActor self, int a_agent, int a_owner)
        {
            if (!ActionsModule.Component.Components.TryGet(a_owner, out ActionsModule.Component actionsC)) return false;
            return actionsC.Map.IsActivelyUsedBy(self.GetTarget(a_agent, a_owner));
        }

        [Restores(NS + "LogicCondition_IsChildOf", ".ctor")]
        public static void IsChildOf_Ctor(LogicCondition_IsChildOf self) { }

        [Restores(NS + "LogicCondition_IsChildOf", "CreateNew")]
        public static ConditionElement IsChildOf_CreateNew(LogicCondition_IsChildOf self) => new Condition_IsChildOf();

        // The target is tested against the other of agent / owner.
        [Restores(NS + "LogicCondition_IsChildOf", "EvaluateInternal")]
        public static bool IsChildOf_EvaluateInternal(LogicCondition_IsChildOf self, int a_agent, int a_owner)
        {
            int target = self.GetTarget(a_agent, a_owner);
            int parent = target == a_agent ? a_owner : a_agent;
            return Actor.IsChildOf(target, parent);
        }

        [Restores(NS + "LogicCondition_IsPlantDead", ".ctor")]
        public static void IsPlantDead_Ctor(LogicCondition_IsPlantDead self) { }

        [Restores(NS + "LogicCondition_IsPlayer", ".ctor")]
        public static void IsPlayer_Ctor(LogicCondition_IsPlayer self) { }

        [Restores(NS + "LogicCondition_IsPlayer", "CreateNew")]
        public static ConditionElement IsPlayer_CreateNew(LogicCondition_IsPlayer self) => new Condition_IsPlayer();

        [Restores(NS + "LogicCondition_IsPlayer", "EvaluateInternal")]
        public static bool IsPlayer_EvaluateInternal(LogicCondition_IsPlayer self, int a_target) => a_target >= 1 && a_target <= 4;

        [Restores(NS + "LogicCondition_IsToolDocked", ".ctor")]
        public static void IsToolDocked_Ctor(LogicCondition_IsToolDocked self) { }

        [Restores(NS + "LogicCondition_IsToolDocked", "CreateNew")]
        public static ConditionElement IsToolDocked_CreateNew(LogicCondition_IsToolDocked self) => new Condition_IsToolDocked();

        [Restores(NS + "LogicCondition_IsToolDocked", "EvaluateInternal")]
        public static bool IsToolDocked_EvaluateInternal(LogicCondition_IsToolDocked self, int a_target)
        {
            if (!ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC)) return false;
            return toolC.ToolStationId != 0;
        }

        // Shared any / all loop of the schedule conditions.
        [Restores(NS + "LogicCondition_O_HasActiveScheduleGoal", ".ctor")]
        public static void O_HasActiveScheduleGoal_Ctor(LogicCondition_O_HasActiveScheduleGoal self) { }

        [Restores(NS + "LogicCondition_O_HasActiveScheduleGoal", "CreateNew")]
        public static ConditionElement O_HasActiveScheduleGoal_CreateNew(LogicCondition_O_HasActiveScheduleGoal self)
        {
            Condition_OwnerHasActiveScheduleGoal created = new Condition_OwnerHasActiveScheduleGoal();
            created.Goals = LogicCondition_O_HasActiveScheduleGoal.__f_m_goals(self);
            created.RequireAll = LogicCondition_O_HasActiveScheduleGoal.__f_m_requireAll(self);
            return created;
        }

        [Restores(NS + "LogicCondition_O_HasActiveScheduleGoal", "EvaluateInternal")]
        public static bool O_HasActiveScheduleGoal_EvaluateInternal(LogicCondition_O_HasActiveScheduleGoal self, int a_target)
        {
            if (!ScheduleModule.Component.Components.TryGet(a_target, out ScheduleModule.Component scheduleC)) return false;
            if (scheduleC.ActiveLogicId <= 0) return false;
            foreach (ScheduleGoal goal in LogicCondition_O_HasActiveScheduleGoal.__f_m_goals(self))
            {
                if (goal.IsIn(scheduleC.ActiveGoalMatch.UniqueGoalsMatched))
                {
                    if (!LogicCondition_O_HasActiveScheduleGoal.__f_m_requireAll(self)) return true;
                }
                else if (LogicCondition_O_HasActiveScheduleGoal.__f_m_requireAll(self)) return false;
            }
            return LogicCondition_O_HasActiveScheduleGoal.__f_m_requireAll(self);
        }

        [Restores(NS + "LogicCondition_O_HasSchedule", ".ctor")]
        public static void O_HasSchedule_Ctor(LogicCondition_O_HasSchedule self) { }

        [Restores(NS + "LogicCondition_O_HasSchedule", "CreateNew")]
        public static ConditionElement O_HasSchedule_CreateNew(LogicCondition_O_HasSchedule self)
        {
            Condition_OwnerHasSchedule created = new Condition_OwnerHasSchedule();
            created.Schedules = LogicCondition_O_HasSchedule.__f_m_schedules(self);
            created.RequireAll = LogicCondition_O_HasSchedule.__f_m_requireAll(self);
            return created;
        }

        [Restores(NS + "LogicCondition_O_HasSchedule", "EvaluateInternal")]
        public static bool O_HasSchedule_EvaluateInternal(LogicCondition_O_HasSchedule self, int a_target)
        {
            if (!ActorSchedule.Component.Components.TryGet(a_target, out ActorSchedule.Component scheduleC)) return false;
            foreach (ActorSchedule schedule in LogicCondition_O_HasSchedule.__f_m_schedules(self))
            {
                // inlined ActorSchedule.Component.UniqueSchedules
                if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC) == null) scheduleC.RefreshUniqueSchedules();
                if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC).Contains(schedule))
                {
                    if (!LogicCondition_O_HasSchedule.__f_m_requireAll(self)) return true;
                }
                else if (LogicCondition_O_HasSchedule.__f_m_requireAll(self)) return false;
            }
            return LogicCondition_O_HasSchedule.__f_m_requireAll(self);
        }

        [Restores(NS + "LogicCondition_O_StatIsEmpty", ".ctor")]
        public static void O_StatIsEmpty_Ctor(LogicCondition_O_StatIsEmpty self) { }

        [Restores(NS + "LogicCondition_O_StatIsEmpty", "CreateNew")]
        public static ConditionElement O_StatIsEmpty_CreateNew(LogicCondition_O_StatIsEmpty self)
        {
            Condition_OwnerStatIsEmpty created = new Condition_OwnerStatIsEmpty();
            created.Stat = self.Stat;
            return created;
        }

        [Restores(NS + "LogicCondition_O_StatIsEmpty", "EvaluateInternal")]
        public static bool O_StatIsEmpty_EvaluateInternal(LogicCondition_O_StatIsEmpty self, int a_target)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC)) return false;
            return statC.GetRawStatValue(self.Stat, false) <= 0;
        }

        [Restores(NS + "LogicCondition_O_StatThreshold", ".ctor")]
        public static void O_StatThreshold_Ctor(LogicCondition_O_StatThreshold self) { }

        [Restores(NS + "LogicCondition_O_StatThreshold", "CreateNew")]
        public static ConditionElement O_StatThreshold_CreateNew(LogicCondition_O_StatThreshold self)
        {
            Condition_OwnerStatThreshold created = new Condition_OwnerStatThreshold();
            created.Stat = self.Stat;
            created.Direction = (Condition_OwnerStatThreshold.EDirection)(int)self.Direction;
            created.Percent = self.Percent;
            return created;
        }

        // Raw value against the percentage of the raw cap, then the direction of the last change.
        [Restores(NS + "LogicCondition_O_StatThreshold", "EvaluateInternal")]
        public static bool O_StatThreshold_EvaluateInternal(LogicCondition_O_StatThreshold self, int a_target)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC)) return false;
            int raw = statC.GetRawStatValue(self.Stat, false);
            int cap = statC.GetCap(self.Stat, true); // inlined natively
            int threshold = Mathf.FloorToInt(cap * self.Percent.Target);
            if (!IntComparison.Compare(self.Percent.ComparisonType, raw, threshold)) return false;
            switch (self.Direction)
            {
                case LogicCondition_O_StatThreshold.EDirection.Any: return true;
                case LogicCondition_O_StatThreshold.EDirection.Increasing:
                    return statC.GetRawStatValue(self.Stat, false) - statC.GetPrevRawStatValue(self.Stat) > 0;
                case LogicCondition_O_StatThreshold.EDirection.Decreasing:
                    return statC.GetRawStatValue(self.Stat, false) - statC.GetPrevRawStatValue(self.Stat) < 0;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(NS + "LogicCondition_StatCapReached", ".ctor")]
        public static void StatCapReached_Ctor(LogicCondition_StatCapReached self)
        {
            self.Threshold = 1000;
        }

        [Restores(NS + "LogicCondition_StatCapReached", "CreateNew")]
        public static ConditionElement StatCapReached_CreateNew(LogicCondition_StatCapReached self)
        {
            Condition_OwnerStatCapReached created = new Condition_OwnerStatCapReached();
            created.Stat = self.Stat;
            created.Threshold = self.Threshold;
            return created;
        }

        [Restores(NS + "LogicCondition_StatCapReached", "EvaluateInternal")]
        public static bool StatCapReached_EvaluateInternal(LogicCondition_StatCapReached self, int a_target)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC)) return false;
            int raw = statC.GetRawStatValue(self.Stat, false);
            int cap = statC.GetCap(self.Stat, true); // inlined natively
            return Math.Abs(raw - cap) <= self.Threshold;
        }

        [Restores(NS + "LogicCondition_StatValue", ".ctor")]
        public static void StatValue_Ctor(LogicCondition_StatValue self) { }

        [Restores(NS + "LogicCondition_StatValue", "CreateNew")]
        public static ConditionElement StatValue_CreateNew(LogicCondition_StatValue self)
        {
            Condition_StatValue created = new Condition_StatValue();
            created.Stat = self.Stat;
            created.Comparison = self.Comparison;
            return created;
        }

        [Restores(NS + "LogicCondition_StatValue", "EvaluateInternal")]
        public static bool StatValue_EvaluateInternal(LogicCondition_StatValue self, int a_target)
        {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component statC)) return false;
            int value = statC.GetStatValue(self.Stat, false);
            return self.Comparison.Evaluate(value);
        }

        [Restores(NS + "LogicCondition_StorageState", ".ctor")]
        public static void StorageState_Ctor(LogicCondition_StorageState self) { }

        [Restores(NS + "LogicCondition_StorageState", "CreateNew")]
        public static ConditionElement StorageState_CreateNew(LogicCondition_StorageState self)
        {
            Condition_StorageState created = new Condition_StorageState();
            created.State = (Condition_StorageState.EState)(int)LogicCondition_StorageState.__f_m_state(self);
            return created;
        }

        [Restores(NS + "LogicCondition_StorageState", "EvaluateInternal")]
        public static bool StorageState_EvaluateInternal(LogicCondition_StorageState self, int a_target)
        {
            if (!StorageModule.Component.Components.TryGet(a_target, out StorageModule.Component storageC)) return false;
            switch (LogicCondition_StorageState.__f_m_state(self))
            {
                case LogicCondition_StorageState.State.EMPTY: return storageC.StoredItems.Count == 0;
                case LogicCondition_StorageState.State.HAS_ITEM: return storageC.StoredItems.Count != 0;
                case LogicCondition_StorageState.State.FULL: return storageC.IsFull;
                default: return false;
            }
        }

        [Restores(NS + "LogicCondition_ToolState", ".ctor")]
        public static void ToolState_Ctor(LogicCondition_ToolState self) { }

        [Restores(NS + "LogicCondition_ToolState", "CreateNew")]
        public static ConditionElement ToolState_CreateNew(LogicCondition_ToolState self)
        {
            Condition_ToolState created = new Condition_ToolState();
            created.State = LogicCondition_ToolState.__f_m_state(self);
            return created;
        }

        [Restores(NS + "LogicCondition_ToolState", "EvaluateInternal")]
        public static bool ToolState_EvaluateInternal(LogicCondition_ToolState self, int a_target)
        {
            if (!ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC)) return false;
            return LogicCondition_ToolState.__f_m_state(self) == toolC.State;
        }

        [Restores(NS + "LogicCondition_VehicleIsInGarage", ".ctor")]
        public static void VehicleIsInGarage_Ctor(LogicCondition_VehicleIsInGarage self) { }

        [Restores(NS + "LogicCondition_VehicleIsInGarage", "CreateNew")]
        public static ConditionElement VehicleIsInGarage_CreateNew(LogicCondition_VehicleIsInGarage self) => new Condition_VehicleIsInGarage();

        [Restores(NS + "LogicCondition_VehicleIsInGarage", "EvaluateInternal")]
        public static bool VehicleIsInGarage_EvaluateInternal(LogicCondition_VehicleIsInGarage self, int a_target)
        {
            if (!VehicleModule.Component.Components.TryGet(a_target, out VehicleModule.Component vehicleC)) return false;
            return vehicleC.GarageId > 0;
        }
    }
}
