using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Calendar;
using Core.Data;
using Core.Feelings;
using Core.GameData.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Stats;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_PurchaseOnDemand (ISIL LogicElement_PurchaseOnDemand.txt). The generic bodies
    // read are the LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32).
    public static class R7LogicCPurchaseOnDemand {
        const string POD = "Core.GameLogic.Logic.Elements.LogicElement_PurchaseOnDemand";

        [Restores(POD, ".ctor")]
        public static void Ctor(LogicElement_PurchaseOnDemand self) {
            LogicElement_PurchaseOnDemand.__f_m_purchasedActor(self) = new VariableActor.Ref();
        }

        [Restores(POD, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_PurchaseOnDemand self, T a_owner) where T : ILogicOwner => true;

        [Restores(POD, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_PurchaseOnDemand self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner =>
            a_state != R7C_ExecState.Executing;

        [Restores(POD, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_PurchaseOnDemand self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            HoldModule.Component.TerminateHold(a_owner.Agent, false);
        }

        // Follows the agent's order at the owner: while requested the agent waits (running out of patience adds the
        // Patience feeling and closes the order); when ready the result is bought, launched to and held by the agent;
        // a failed order is closed.
        [Restores(POD, "Execute")]
        public static bool Execute<T>(LogicElement_PurchaseOnDemand self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!InventoryModuleHelper.TryGetOrder(a_owner.Agent, a_owner.Owner, out RecipeOrder order)) {
                a_success = false;
                return true;
            }
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (order.Status == RecipeOrder.EStatus.Requested) {
                if (!LogicElement_PurchaseOnDemand.TickPatience(a_owner, a_time)) {
                    a_success = true;
                    return false;
                }
                FeelingsModule.Component.AddFeeling(a_owner.Agent, a_owner.Owner, time, FeelingsDataSource.DataSource.FeelingRef_Patience);
                InventoryModuleHelper.CloseOrder(a_owner.Agent, a_owner.Owner);
                a_success = false;
                return true;
            }
            if (order.Status == RecipeOrder.EStatus.Failed) {
                InventoryModuleHelper.CloseOrder(a_owner.Agent, a_owner.Owner);
                a_success = false;
                return true;
            }
            if (order.Status != RecipeOrder.EStatus.Ready) {
                a_success = true;
                return false;
            }
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(order.ResultId, out Actor result)) {
                InventoryModuleHelper.CloseOrder(a_owner.Agent, a_owner.Owner);
                a_success = false;
                return false;
            }
            ItemActorType type = (ItemActorType)Actor.__f_m_actorType(result);
            GameData_Coins.AddCoins(type.PurchaseCost);
            WalletModule.Component.Purchase(a_owner.Agent, time.DayCount, type, a_owner.Owner);
            if (Actor.__f_m_parentId(result) > 0) {
                StorageModule.Component.DropItem(Actor.__f_m_parentId(result), Actor.__f_m_id(result), false);
            }
            FluxOp_ItemLaunch.From(Actor.__f_m_id(result), a_owner.Owner, a_owner.Agent, true);
            HoldModule.Component.HoldActor(a_owner.Agent, Actor.__f_m_id(result));
            InventoryModuleHelper.CloseOrder(a_owner.Agent, a_owner.Owner);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_PurchaseOnDemand.__f_m_purchasedActor(self)), Actor.__f_m_id(result));
            a_success = true;
            return true;
        }

        // Applies the queue patience stat over time to the agent; true once it reached its cap.
        [Restores(POD, "TickPatience")]
        public static bool TickPatience<T>(T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner {
            GlobalVariableManager.TryGet(out GlobalVars_Stats stats);
            StatModule.Component statC = StatModule.Component.Components.Get(a_owner.Agent);
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            StatCalculator.AddValueOverTime(ref statC, a_owner.Agent, time, stats.QueuePatience_Default, Mathf.Max(0f, time.LastDeltaMinutes));
            StatModule.Component.Components.Commit(statC, true);
            int value = statC.GetStatValue(stats.QueuePatience_Default.Stat, false);
            return value >= statC.GetCap(stats.QueuePatience_Default.Stat, false); // GetCap inlined in native
        }
    }
}
