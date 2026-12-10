using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.Grids;
using Core.Managers;
using Core.Sim.Systems;
using Core.Story;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/Condition_<Name>.txt for each condition below (Core.Conditions.Logic / .Common).
    public static class R7ConditionsLogicA
    {
        const string L = "Core.Conditions.Logic.";
        const string C = "Core.Conditions.Common.";

        // ---- ActorComponentIsActive
        [Restores(L + "Condition_ActorComponentIsActive", "EvaluateInternal")]
        public static bool ActorComponentIsActive_Eval(Condition_ActorComponentIsActive self, int a_target, State a_stateData)
        {
            return ActorComponent.Components.TryGet(a_target, out ActorComponent actorC) && actorC.IsActive;
        }

        [Restores(L + "Condition_ActorComponentIsActive", ".ctor")]
        public static void ActorComponentIsActive_Ctor(Condition_ActorComponentIsActive self) { }

        // ---- ActorEventState
        [Restores(L + "Condition_ActorEventState", "EvaluateInternal")]
        public static bool ActorEventState_Eval(Condition_ActorEventState self, int a_target, State a_stateData)
        {
            if (!ActorEventModule.Component.Components.TryGet(a_target, out ActorEventModule.Component eventC))
                return false;
            switch (self.State)
            {
                case Condition_ActorEventState.EState.NONE:
                    if (eventC.Events.Count > 0) return false;
                    return eventC.QueuedEvents.Count <= 0;
                case Condition_ActorEventState.EState.ANY_EVENT_PLAYING:
                    if (eventC.Events.Count > 0) return true;
                    return eventC.QueuedEvents.Count > 0;
                default:
                    return false;
            }
        }

        [Restores(L + "Condition_ActorEventState", ".ctor")]
        public static void ActorEventState_Ctor(Condition_ActorEventState self) { }

        // ---- ActorExists
        [Restores(L + "Condition_ActorExists", "EvaluateInternal")]
        public static bool ActorExists_Eval(Condition_ActorExists self, int a_target, State a_stateData)
        {
            return SingletonManager<ActorManager>.Instance.HasActor(a_target, true);
        }

        [Restores(L + "Condition_ActorExists", ".ctor")]
        public static void ActorExists_Ctor(Condition_ActorExists self) { }

        // ---- ActorState
        [Restores(L + "Condition_ActorState", "EvaluateInternal")]
        public static bool ActorState_Eval(Condition_ActorState self, int a_target, State a_stateData)
        {
            if (!ActorStateModule.Component.Components.TryGet(a_target, out ActorStateModule.Component stateC))
                return false;
            return stateC.States.Contains(self.State);
        }

        [Restores(L + "Condition_ActorState", ".ctor")]
        public static void ActorState_Ctor(Condition_ActorState self) { }

        // ---- ArrivingAtGarage
        [Restores(L + "Condition_ArrivingAtGarage", "EvaluateInternal")]
        public static bool ArrivingAtGarage_Eval(Condition_ArrivingAtGarage self, int a_target, State a_stateData)
        {
            if (!VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC))
                return false;
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driverC))
                return false;
            VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(driverC.VehicleActorId);
            if (vehicleC.IsArrivingAtGarage)
            {
                if (VehicleSystem.Instance.IsMyGarageNearby(vehicleC.ActorId, out int _))
                    return true;
            }
            int garageId = vehicleC.GarageId;
            if (garageId <= 0)
                return false;
            GarageModule.Component garageC = GarageModule.Component.Components.Get(garageId);
            return garageC.GarageState != GarageModule.GarageState.CLOSED;
        }

        [Restores(L + "Condition_ArrivingAtGarage", ".ctor")]
        public static void ArrivingAtGarage_Ctor(Condition_ArrivingAtGarage self) { }

        // ---- AutoForagerExhausted
        [Restores(L + "Condition_AutoForagerExhausted", "EvaluateInternal")]
        public static bool AutoForagerExhausted_Eval(Condition_AutoForagerExhausted self, int a_target, State a_stateData)
        {
            if (!AutoForagerModule.Component.Components.TryGet(a_target, out AutoForagerModule.Component foragerC))
                return false;
            return foragerC.State == AutoForagerModule.Component.EState.NoForageTarget;
        }

        [Restores(L + "Condition_AutoForagerExhausted", ".ctor")]
        public static void AutoForagerExhausted_Ctor(Condition_AutoForagerExhausted self) { }

        // ---- CanBuildInLevel
        [Restores(C + "Condition_CanBuildInLevel", "EvaluateInternal")]
        public static bool CanBuildInLevel_Eval(Condition_CanBuildInLevel self, State a_stateData)
        {
            int agent = a_stateData.Agent;
            if (agent < 1 || agent > 4)
                return false;
            return SingletonManager<GridManager>.Instance.CanEditLevel(a_stateData.Agent);
        }

        [Restores(C + "Condition_CanBuildInLevel", ".ctor")]
        public static void CanBuildInLevel_Ctor(Condition_CanBuildInLevel self) { }

        // ---- CanForage
        [Restores(L + "Condition_CanForage", "EvaluateInternal")]
        public static bool CanForage_Eval(Condition_CanForage self, int a_target, State a_stateData)
        {
            if (!ForageModule.Component.Components.TryGet(a_target, out ForageModule.Component forageC))
                return false;
            // ForageModule.Component.CanForage, inlined natively.
            if (forageC.Count < forageC.Total)
                return true;
            return forageC.Total == 0;
        }

        [Restores(L + "Condition_CanForage", ".ctor")]
        public static void CanForage_Ctor(Condition_CanForage self) { }

        // ---- CanManage
        [Restores(C + "Condition_CanManage", "EvaluateInternal")]
        public static bool CanManage_Eval(Condition_CanManage self, State a_stateData) => Core.Actors.Modules.ManagerModule.CanManage(a_stateData.Owner);

        [Restores(C + "Condition_CanManage", ".ctor")]
        public static void CanManage_Ctor(Condition_CanManage self) { }

        // ---- CanUseTool
        [Restores(L + "Condition_CanUseTool", "EvaluateInternal")]
        public static bool CanUseTool_Eval(Condition_CanUseTool self, int a_target, State a_stateData)
        {
            if (!CanUseTool_HasBattery(self, a_target))
                return false;
            int owner = a_stateData.Owner;
            // HasPendingActions, inlined natively.
            AutoActionSystem system = AutoActionSystem.Instance;
            if (system == null)
                return false;
            return system.HasAutoActions(a_target, owner);
        }

        [Restores(L + "Condition_CanUseTool", "HasBattery")]
        public static bool CanUseTool_HasBattery(Condition_CanUseTool self, int a_target)
        {
            if (ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC))
                return toolC.BatteryProgress > 0f;
            if (!ToolInteractorModule.Component.Components.TryGet(a_target, out ToolInteractorModule.Component interactorC))
                return false;
            if (interactorC.ToolActorId <= 0)
                return false;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component heldToolC))
                return false;
            return heldToolC.BatteryProgress > 0f;
        }

        [Restores(L + "Condition_CanUseTool", "HasPendingActions")]
        public static bool CanUseTool_HasPendingActions(Condition_CanUseTool self, int a_target, int a_owner)
        {
            AutoActionSystem system = AutoActionSystem.Instance;
            if (system == null)
                return false;
            // AutoActionSystem.HasAutoActions, inlined natively.
            return system.HasAutoActions(a_target, a_owner);
        }

        [Restores(L + "Condition_CanUseTool", ".ctor")]
        public static void CanUseTool_Ctor(Condition_CanUseTool self) { }

        // ---- CanWave
        [Restores(L + "Condition_CanWave", "EvaluateInternal")]
        public static bool CanWave_Eval(Condition_CanWave self, int a_target, State a_stateData)
        {
            if (!ActorEventModule.Component.Components.TryGet(a_target, out ActorEventModule.Component eventC))
                return false;
            List<ActorEventSO.Instance> events = eventC.Events;
            if (events != null)
            {
                foreach (ActorEventSO.Instance instance in events)
                {
                    if (!instance.eventRef.AllowWave)
                        return false;
                }
            }
            return !ActorStateModule.Component.Is(a_target, (ActorStateModule.EState)1, false);
        }

        [Restores(L + "Condition_CanWave", ".ctor")]
        public static void CanWave_Ctor(Condition_CanWave self) { }

        // ---- ConsumedItemPrice
        [Restores(C + "Condition_ConsumedItemPrice", "EvaluateInternal")]
        public static bool ConsumedItemPrice_Eval(Condition_ConsumedItemPrice self, State a_stateData)
        {
            if (!WalletModule.Component.Components.TryGet(a_stateData.Agent, out WalletModule.Component walletC))
                return false;
            List<ItemActorType> history = walletC.PurchaseHistory;
            ItemActorType item = history != null ? history[history.Count - 1] : null;
            if (!item)
                return false;
            var categories = self.ItemCategory;
            for (int i = 0; i < categories.Length; i++)
            {
                if (!categories[i].Equals(item.ItemCategory))
                    continue;
                if (!item.ItemCategory.TryResolve(out var category))
                    return false;
                switch (Condition_ConsumedItemPrice.__f_m_cost(self))
                {
                    case Condition_ConsumedItemPrice.ECost.Specific:
                        return self.Comparison.Evaluate(item.PurchaseCost);
                    case Condition_ConsumedItemPrice.ECost.Cheap:
                        return item.PurchaseCost <= category.CheapCost;
                    case Condition_ConsumedItemPrice.ECost.Expensive:
                        return item.PurchaseCost >= category.ExpensiveCost;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            return false;
        }

        [Restores(C + "Condition_ConsumedItemPrice", ".ctor")]
        public static void ConsumedItemPrice_Ctor(Condition_ConsumedItemPrice self) { }

        // ---- GameFlag
        [Restores(C + "Condition_GameFlag", "EvaluateInternal")]
        public static bool GameFlag_Eval(Condition_GameFlag self, State a_stateData)
        {
            return SingletonManager<StoryManager>.Instance.IsFlag(self.Flag, self.Value);
        }

        [Restores(C + "Condition_GameFlag", ".ctor")]
        public static void GameFlag_Ctor(Condition_GameFlag self) { }

        // ---- GarageHasVehicle
        [Restores(L + "Condition_GarageHasVehicle", "EvaluateInternal")]
        public static bool GarageHasVehicle_Eval(Condition_GarageHasVehicle self, int a_target, State a_stateData)
        {
            if (!GarageModule.Component.Components.TryGet(a_target, out GarageModule.Component garageC))
                return false;
            return garageC.VehicleActorId > 0;
        }

        [Restores(L + "Condition_GarageHasVehicle", ".ctor")]
        public static void GarageHasVehicle_Ctor(Condition_GarageHasVehicle self) { }
    }
}
