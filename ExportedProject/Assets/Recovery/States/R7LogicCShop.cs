using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Data;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Items;
using Core.Managers.Common;
using Core.Recipes;
using Core.Stats;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_PlaceDemandOrder, LogicElement_PlayerPurchase, LogicElement_RPSAction. The
    // generic bodies read are the LogicComponent instantiations (Owner +44, Agent +48).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCShop {
        const string NS = "Core.GameLogic.Logic.Elements.";
        const string PDO = NS + "LogicElement_PlaceDemandOrder";
        const string PP = NS + "LogicElement_PlayerPurchase";
        const string RPS = NS + "LogicElement_RPSAction";

        // ---------------------------------------------------------------- PlaceDemandOrder

        [Restores(PDO, ".cctor")]
        public static void PlaceDemandOrder_Cctor() {
            LogicElement_PlaceDemandOrder.__f_s_scratchList() = new List<ActorType>();
        }

        [Restores(PDO, ".ctor")]
        public static void PlaceDemandOrder_Ctor(LogicElement_PlaceDemandOrder self) { }

        // No open order yet, the agent can afford the dearest of the owner's recipe outputs, has a storage and can
        // consume one of them.
        [Restores(PDO, "CanExecute")]
        public static bool PlaceDemandOrder_CanExecute<T>(LogicElement_PlaceDemandOrder self, T a_owner) where T : ILogicOwner {
            if (InventoryModuleHelper.TryGetOrder(a_owner.Agent, a_owner.Owner, out RecipeOrder _)) return false;
            if (!WalletModule.Component.Components.TryGet(a_owner.Agent, out WalletModule.Component walletC)) return false;
            ref List<ActorType> outputs = ref LogicElement_PlaceDemandOrder.__f_s_scratchList();
            outputs.Clear();
            if (!InventoryModuleHelper.GetPotentialRecipeOutputs(a_owner.Owner, ref LogicElement_PlaceDemandOrder.__f_s_scratchList())) return false;
            if (LogicElement_PlaceDemandOrder.__f_s_scratchList().Count == 0) return false;
            int coins = WalletModule.Component.__f_m_count(ref walletC);
            if (coins < InventoryModuleHelper.GetPriceRange(LogicElement_PlaceDemandOrder.__f_s_scratchList()).y) return false;
            if (!StorageModule.Component.Components.TryGet(a_owner.Agent, out StorageModule.Component _)) return false;
            foreach (ActorType output in LogicElement_PlaceDemandOrder.__f_s_scratchList()) {
                if (output is ItemActorType itemType && ItemActorType.CanConsume(a_owner.Agent, itemType)) return true;
            }
            return false;
        }

        [Restores(PDO, "CanTerminateInternal")]
        public static bool PlaceDemandOrder_CanTerminateInternal<T>(LogicElement_PlaceDemandOrder self, T a_owner, R7C_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(PDO, "Execute")]
        public static bool PlaceDemandOrder_Execute<T>(LogicElement_PlaceDemandOrder self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            LogicElement_PlaceDemandOrder.__f_s_scratchList().Clear();
            InventoryModuleHelper.GetPotentialRecipeOutputs(a_owner.Owner, ref LogicElement_PlaceDemandOrder.__f_s_scratchList());
            a_success = InventoryModuleHelper.SetOrder(a_owner.Agent, a_owner.Owner);
            self.ResetPatience(a_owner);
            return true;
        }

        // Clears the agent's queue patience stat.
        [Restores(PDO, "ResetPatience")]
        public static void PlaceDemandOrder_ResetPatience<T>(LogicElement_PlaceDemandOrder self, T a_owner) where T : ILogicOwner {
            GlobalVariableManager.TryGet(out GlobalVars_Stats stats);
            StatModule.Component statC = StatModule.Component.Components.Get(a_owner.Agent);
            statC.ClearStat(stats.QueuePatience_Default.Stat);
            StatModule.Component.Components.Commit(statC, true);
        }

        // ---------------------------------------------------------------- PlayerPurchase

        [Restores(PP, ".ctor")]
        public static void PlayerPurchase_Ctor(LogicElement_PlayerPurchase self) { }

        // Hands free and the owner's recipe output storage holds something.
        [Restores(PP, "CanExecute")]
        public static bool PlayerPurchase_CanExecute<T>(LogicElement_PlayerPurchase self, T a_owner) where T : ILogicOwner {
            if (HoldModule.Component.HasHeldItem(a_owner.Agent)) return false;
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_owner.Owner, out InventoryModuleBase<Recipe>.Component recipeC)) return false;
            Actor storage = recipeC.GetOutputStorage();
            if (!StorageModule.Component.Components.TryGet(Actor.__f_m_id(storage), out StorageModule.Component storageC)) return false;
            List<ItemStorage<ItemActorType>.Item> items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
            return items != null && items.Count != 0;
        }

        // Takes the bottom item of the output storage into the agent's hands.
        [Restores(PP, "Execute")]
        public static bool PlayerPurchase_Execute<T>(LogicElement_PlayerPurchase self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            a_success = false;
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_owner.Owner, out InventoryModuleBase<Recipe>.Component recipeC)) return true;
            Actor storage = recipeC.GetOutputStorage();
            if (!StorageModule.Component.Components.TryGet(Actor.__f_m_id(storage), out StorageModule.Component storageC)) return true;
            List<ItemStorage<ItemActorType>.Item> items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
            if (items == null || items.Count == 0) return true;
            if (!HoldModule.Component.CanHold(a_owner.Agent, storageC.Bottom)) return true;
            int item = storageC.Bottom;
            StorageModule.Component.DropItem(Actor.__f_m_id(storage), item, true);
            HoldModule.Component.HoldActor(a_owner.Agent, item);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- RPSAction

        [Restores(RPS, ".ctor")]
        public static void RPSAction_Ctor(LogicElement_RPSAction self) { }

        [Restores(RPS, "CanExecute")]
        public static bool RPSAction_CanExecute<T>(LogicElement_RPSAction self, T a_owner) where T : ILogicOwner => true;

        // Drives the rock-paper-scissors stage provided by m_proxyProviderSource.
        [Restores(RPS, "Execute")]
        public static bool RPSAction_Execute<T>(LogicElement_RPSAction self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!((ILogicOwner)a_owner).TryGetLogicAgent(LogicElement_RPSAction.__f_m_proxyProviderSource(self), out int stage)
                || !RPSStageModule.Component.Components.TryGet(stage, out RPSStageModule.Component stageC)) {
                Log.Error((object)"ERROR: Could not find stage module component", (UnityEngine.Object)null);
                a_success = false;
                return true;
            }
            switch (LogicElement_RPSAction.__f_m_actionType(self)) {
                case LogicElement_RPSAction.RPS_ActionType.EnableBeatAudio:
                    // ComponentEnableBeatLoop, inlined in native
                    stageC.m_beatLoopActive = true;
                    stageC.Source.EnableBeatLoop(stageC.ActorId);
                    break;
                case LogicElement_RPSAction.RPS_ActionType.DisableBeatAudio:
                    // ComponentDisableBeatLoop, inlined in native
                    stageC.m_beatLoopActive = false;
                    stageC.Source.DisableBeatLoop(stageC.ActorId);
                    break;
                case LogicElement_RPSAction.RPS_ActionType.Shoot:
                    stageC.ComponentShoot();
                    break;
            }
            stageC.Commit(true);
            a_success = true;
            return true;
        }
    }
}
