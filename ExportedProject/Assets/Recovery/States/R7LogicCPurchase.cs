using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Common.Data;
using Core.Feelings;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Items;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_Purchase (ISIL LogicElement_Purchase.txt). The generic bodies read are the
    // LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCPurchase {
        const string PU = "Core.GameLogic.Logic.Elements.LogicElement_Purchase";

        [Restores(PU, ".ctor")]
        public static void Ctor(LogicElement_Purchase self) {
            LogicElement_Purchase.__f_m_purchasedActor(self) = new VariableActor.Ref();
            LogicElement_Purchase.__f_m_purchasedActorType(self) = new VariableItemActorType.Ref();
        }

        [Restores(PU, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_Purchase self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(PU, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_Purchase self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            HoldModule.Component.TerminateHold(a_owner.Agent, false);
        }

        // The storage the owner's inventory (recipe inventory first, else item inventory) outputs into.
        [Restores(PU, "GetOutputStorage")]
        public static bool GetOutputStorage<T>(T a_owner, out StorageModule.Component a_storage) where T : ILogicOwner {
            a_storage = default;
            bool hasRecipes = InventoryModuleBase<Recipe>.Components.TryGet(a_owner.Owner, out InventoryModuleBase<Recipe>.Component recipeC);
            bool hasItems = InventoryModuleBase<ItemActorType>.Components.TryGet(a_owner.Owner, out InventoryModuleBase<ItemActorType>.Component itemC);
            Actor storage;
            if (hasRecipes) {
                storage = recipeC.GetOutputStorage();
            } else {
                if (!hasItems) return false;
                storage = itemC.GetOutputStorage();
            }
            if (storage == null) return false;
            a_storage = StorageModule.Component.Components.Get(Actor.__f_m_id(storage));
            return true;
        }

        [Restores(PU, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Purchase self, T a_owner) where T : ILogicOwner => self.GetPurchase(a_owner);

        // The agent has a wallet and can afford something the owner sells or produces.
        [Restores(PU, "GetPurchase")]
        public static bool GetPurchase<T>(LogicElement_Purchase self, T a_owner) where T : ILogicOwner {
            if (!WalletModule.Component.Components.TryGet(a_owner.Agent, out WalletModule.Component walletC)) return false;
            using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> outputs)) {
                InventoryModuleHelper.GetPotentialOutputs(a_owner.Owner, ref outputs, true);
                LogicElement_Purchase.GetOutputStorage(a_owner, out StorageModule.Component storageC);
                return self.CanPurchaseAny(walletC, ref storageC, ref outputs, a_owner.Agent);
            }
        }

        // The item to buy: the top of the output storage if affordable, else the first affordable stored item.
        [Restores(PU, "GetPurchaseItem")]
        public static bool GetPurchaseItem<T>(LogicElement_Purchase self, T a_owner, out int a_itemId) where T : ILogicOwner {
            a_itemId = -1;
            if (!WalletModule.Component.Components.TryGet(a_owner.Agent, out WalletModule.Component walletC)) return false;
            if (!LogicElement_Purchase.GetOutputStorage(a_owner, out StorageModule.Component storageC)) return false;
            List<ItemStorage<ItemActorType>.Item> items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
            if (items == null || items.Count == 0) return false;
            if (self.CanPurchase(walletC, a_owner.Agent, storageC.Top)) {
                a_itemId = storageC.Top;
                return true;
            }
            foreach (int itemId in storageC.StoredItems.Values) {
                if (self.CanPurchase(walletC, a_owner.Agent, itemId)) {
                    a_itemId = itemId;
                    return true;
                }
            }
            return false;
        }

        // Something affordable and consumable by the agent is stored, or (when the storage has room or already holds
        // it) is among the owner's potential outputs.
        [Restores(PU, "CanPurchaseAny")]
        public static bool CanPurchaseAny(LogicElement_Purchase self, WalletModule.Component a_walletC, ref StorageModule.Component a_outputStorageC,
            ref List<ActorType> a_outputs, int a_agentId) {
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> stored)) {
                a_outputStorageC.StoredItems.GetStoredTypes(ref stored);
                foreach (ItemActorType type in stored) {
                    if (WalletModule.Component.__f_m_count(ref a_walletC) < type.PurchaseCost) continue;
                    if (ItemActorType.CanConsume(a_agentId, type)) return true;
                }
                if (a_outputStorageC.IsFull) return false;
                foreach (ActorType output in a_outputs) {
                    if (!(output is ItemActorType type)) continue;
                    if (WalletModule.Component.__f_m_count(ref a_walletC) < type.PurchaseCost) continue;
                    if (!ItemActorType.CanConsume(a_agentId, type)) continue;
                    if (!a_outputStorageC.IsFull || a_outputStorageC.Contains(type)) return true;
                }
                return false;
            }
        }

        // Affordable, consumable by the agent, and its consume logic (if any) can run.
        [Restores(PU, "CanPurchase")]
        public static bool CanPurchase(LogicElement_Purchase self, WalletModule.Component a_walletC, int a_agentId, int a_itemId) {
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_itemId) is ItemActorType type)) return false;
            if (WalletModule.Component.__f_m_count(ref a_walletC) < type.PurchaseCost) return false;
            if (!ItemActorType.CanConsume(a_agentId, type)) return false;
            VariableGroupSO action = type.GetConsumeAction(a_agentId, false);
            if (action && !LogicSystem.CanExecute(-1, a_itemId, a_agentId, action.VariableGroup)) return false;
            return true;
        }

        // Buys the item (coins to the town, the agent pays, the item is dropped from the storage and held by the
        // agent, blackboard outputs set). With nothing to buy the agent waits: patience running out adds the
        // Patience feeling and fails, a full output storage fails, otherwise keep waiting.
        [Restores(PU, "Execute")]
        public static bool Execute<T>(LogicElement_Purchase self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (self.GetPurchaseItem(a_owner, out int itemId)) {
                LogicElement_Purchase.GetOutputStorage(a_owner, out StorageModule.Component storageC);
                ItemActorType type = (ItemActorType)SingletonManager<ActorManager>.Instance.GetActorType(itemId);
                GameData_Coins.AddCoins(type.PurchaseCost);
                WalletModule.Component.Purchase(a_owner.Agent, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).DayCount, type, a_owner.Owner);
                StorageModule.Component.DropItem(storageC.ActorId, itemId, false);
                HoldModule.Component.HoldActor(a_owner.Agent, itemId);
                a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_Purchase.__f_m_purchasedActor(self)), itemId);
                a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_Purchase.__f_m_purchasedActorType(self)), type);
                a_success = true;
                return true;
            }
            if (!LogicElement_PurchaseOnDemand.TickPatience(a_owner, a_time)) {
                LogicElement_Purchase.GetOutputStorage(a_owner, out StorageModule.Component storageC);
                if (!storageC.IsFull) {
                    a_success = true;
                    return false;
                }
                a_success = false;
                return true;
            }
            FeelingsDataSource source = GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>();
            FeelingsModule.Component.AddFeeling(a_owner.Agent, a_owner.Owner, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time),
                source.FeelingRef_Patience);
            a_success = false;
            return true;
        }
    }
}
