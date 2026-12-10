using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Calendar;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Serialization;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.MiniGames;
using Core.UI.PlayerModules;
using Core.Utils;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7C_PROState = Core.GameLogic.Logic.Elements.LogicElement_ProcessRecipeOrder.LogicStateData;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_ProcessRecipeOrder (+LogicStateData) (ISIL LogicElement_ProcessRecipeOrder*.txt).
    // The generic bodies read are the LogicComponent instantiations (Owner +44, Agent +48).
    // approx (whole file): the compiler closure <>c__DisplayClass7_0`1 is replaced by a C# lambda; module-level static
    // `Components` getters (ActorStateModule.Components) are replaced by the component's own static field.
    public static class R7LogicCRecipeOrder {
        const string PRO = "Core.GameLogic.Logic.Elements.LogicElement_ProcessRecipeOrder";
        const string PROSD = PRO + "/LogicStateData";

        // Native constructor only chains to LogicElementBase..ctor.
        [Restores(PRO, ".ctor")]
        public static void Ctor(LogicElement_ProcessRecipeOrder self) { }

        [Restores(PRO, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_ProcessRecipeOrder self, T a_owner) where T : ILogicOwner => true;

        [Restores(PRO, "TrySetup")]
        public static bool TrySetup<T>(LogicElement_ProcessRecipeOrder self, T a_owner) where T : ILogicOwner =>
            self.LocateNextOrder(a_owner, out RecipeOrder _, out Recipe _);

        [Restores(PRO, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_ProcessRecipeOrder self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(PRO, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_ProcessRecipeOrder self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            self.ClearCurrentOrder(a_owner, false);
        }

        // Drops the active recipe's progress and closes (or clears) its order.
        [Restores(PRO, "ClearCurrentOrder")]
        public static void ClearCurrentOrder<T>(LogicElement_ProcessRecipeOrder self, T a_owner, bool a_clearInsteadOfClose) where T : ILogicOwner {
            ref R7C_PROState state = ref a_owner.Blackboard.GetStateDataRef<R7C_PROState>(LogicElementBase.__f_m_id(self));
            if (!state.ActiveRecipe) return;
            RecipeProgressComponent.RemoveRecipe(a_owner.Owner, state.ActiveRecipe);
            int orderId = state.ActiveOrderId;
            if (!a_clearInsteadOfClose) {
                InventoryModuleHelper.CloseOrder(orderId, a_owner.Owner);
            } else {
                InventoryModuleHelper.ClearOrder(orderId, a_owner.Owner);
            }
        }

        // Picks up the next pending order the owner can make (accepting it and, for a player, opening the mini game),
        // then waits for the recipe to complete: the output is produced, the order marked ready and the mini game
        // closed. A player who closed the mini game abandons the order.
        [Restores(PRO, "Execute")]
        public static bool Execute<T>(LogicElement_ProcessRecipeOrder self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            T owner = a_owner; // native: <>c__DisplayClass7_0`1.a_owner
            ref R7C_PROState state = ref owner.Blackboard.GetStateDataRef<R7C_PROState>(LogicElementBase.__f_m_id(self));
            if (!state.ActiveRecipe) {
                if (LogicElement_ProcessRecipeOrder.__f_m_consumeOnSite(self) && !self.HasFreeConsumeLocation(owner)) {
                    a_success = false;
                    return true;
                }
                if (!self.LocateNextOrder(owner, out RecipeOrder order, out Recipe recipe)) {
                    a_success = false;
                    return true;
                }
                self.TryStartRecipe(owner, recipe);
                state.ActiveOrderId = order.AgentId;
                state.ActiveRecipe = recipe;
                InventoryModuleHelper.AcceptOrder(owner.Owner, state.ActiveOrderId, owner.Agent);
                if (owner.Agent >= 1 && owner.Agent <= 4) {
                    SingletonManager<UIManager>.Instance.Open<UIMenu_MiniGames>(m => {
                        if (m is UIMenu_ActorBind bind) bind.Bind(owner.Owner);
                    }, owner.Agent);
                }
            }
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            bool complete;
            if (owner.Agent >= 1 && owner.Agent <= 4) {
                if (!IUIStack.IsActive(typeof(UIMenu_MiniGames), owner.Agent, true)) {
                    self.ClearCurrentOrder(owner, true);
                    a_success = true;
                    return true;
                }
                RecipeProgressComponent progress = RecipeProgressComponent.Components.Get(owner.Owner);
                if (!progress.TryGetRecipeProgress(progress.CurrentRecipe, out RecipeProgressComponent.RecipeProgress _)) {
                    a_success = true;
                    return false;
                }
                complete = progress.ProgressCounter.IsComplete(time);
            } else {
                complete = RecipeProgressComponent.IsComplete(owner.Owner, state.ActiveRecipe, time);
            }
            if (!complete) {
                a_success = true;
                return false;
            }
            Actor output = RecipeHelper.ProduceOutputs(owner.Owner, state.ActiveRecipe, false);
            RecipeProgressComponent.EndRecipe(owner.Owner, state.ActiveRecipe, false);
            InventoryModuleHelper.SetOrderReady(owner.Owner, state.ActiveOrderId, Actor.__f_m_id(output));
            if (owner.Agent >= 1 && owner.Agent <= 4) {
                SingletonManager<UIManager>.Instance.CloseTopInstance<UIMenu_MiniGames>(owner.Agent);
            }
            a_success = true;
            return true;
        }

        // Some child of the owner with a ConsumeModule whose consume action still has a valid position for the agent.
        [Restores(PRO, "HasFreeConsumeLocation")]
        public static bool HasFreeConsumeLocation<T>(LogicElement_ProcessRecipeOrder self, T a_owner) where T : ILogicOwner {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor _); // result unused in native
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> consumers)) {
                Actor.GetActorsWithModule<ConsumeModule>(a_owner.Owner, true, ref consumers);
                if (consumers.Count == 0) return false;
                foreach (int id in consumers) {
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(id);
                    if (!type.HasModule(out ActionsModule actions)) continue;
                    ConsumeModule consume = type.GetModule<ConsumeModule>();
                    // ActionsModule.TryGetActionWithGUID, inlined in native
                    ActionsModule.ActionDefinition[] defs = ActionsModule.__f_m_actions(actions);
                    ActionsModule.ActionDefinition found = null;
                    for (int i = 0; i < defs.Length; i++) {
                        if (defs[i].GUID == consume.ActionRef) {
                            found = defs[i];
                            break;
                        }
                    }
                    if (found == null) continue;
                    if (LogicElementGroup_Interact.HasValidPosition(found.GUID, a_owner.Agent, id)) return true;
                }
                return false;
            }
        }

        [Restores(PRO, "TryStartRecipe")]
        public static bool TryStartRecipe<T>(LogicElement_ProcessRecipeOrder self, T a_owner, Recipe a_recipe) where T : ILogicOwner {
            if (!RecipeProgressComponent.BeginRecipe(a_owner.Agent, a_owner.Owner, a_recipe, false)) return false;
            RecipeProgressComponent.TryConsumeRecipeIngredients(a_owner.Agent, a_owner.Owner, a_recipe);
            if (ActorStateModule.Component.Components.TryGet(a_owner.Owner, out ActorStateModule.Component stateC)) {
                stateC.States.Add(ActorStateModule.EState.Working);
                ActorStateModule.Component.Components.Commit(stateC, true);
            }
            return true;
        }

        // The first pending order of the owner that some recipe of the agent can make.
        [Restores(PRO, "LocateNextOrder")]
        public static bool LocateNextOrder<T>(LogicElement_ProcessRecipeOrder self, T a_owner, out RecipeOrder a_order, out Recipe a_recipe)
            where T : ILogicOwner {
            foreach (RecipeOrder order in InventoryModuleHelper.GetPendingOrders(a_owner.Owner)) {
                Recipe recipe = InventoryModuleHelper.FindRecipeForOrder(a_owner.Agent, a_owner.Owner, order);
                if (recipe) {
                    a_recipe = recipe;
                    a_order = order;
                    return true;
                }
            }
            a_recipe = null;
            a_order = default;
            return false;
        }

        // ---------------------------------------------------------------- LogicStateData

        [Restores(PROSD, "Serialize")]
        public static void State_Serialize(ref R7C_PROState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(PROSD, "SerializeChild")]
        public static void State_SerializeChild(ref R7C_PROState self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ActiveOrderId, 0);
            a_serializer.AddSO(14, ref self.ActiveRecipe, null);
        }

        [Restores(PROSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref R7C_PROState self) { }
    }
}
