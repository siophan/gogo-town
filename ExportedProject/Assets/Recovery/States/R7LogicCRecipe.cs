using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers.Common;
using Core.Recipes;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_ProcessRecipe (ISIL LogicElement_ProcessRecipe.txt). The generic bodies read
    // are the LogicComponent instantiations (Owner +44, Agent +48).
    // approx (whole file): module-level static `Components` getters (ActorStateModule.Components) are replaced by the
    // component's own static `Components` field: the getters return that same object.
    public static class R7LogicCRecipe {
        const string PR = "Core.GameLogic.Logic.Elements.LogicElement_ProcessRecipe";

        [Restores(PR, ".ctor")]
        public static void Ctor(LogicElement_ProcessRecipe self) {
            LogicElement_ProcessRecipe.__f_m_optionalInputSource(self) = new VariableStorageComponent.Ref();
            LogicElement_ProcessRecipe.__f_m_optionalOutputSource(self) = new VariableStorageComponent.Ref();
        }

        // A recipe already in progress, or a valid one to start.
        [Restores(PR, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_ProcessRecipe self, T a_owner) where T : ILogicOwner {
            RecipeProgressComponent progress = RecipeProgressComponent.Components.Get(a_owner.Owner);
            if (progress.CurrentRecipe) return true;
            Recipe recipe = self.GetFirstValidRecipe(a_owner);
            return recipe;
        }

        [Restores(PR, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_ProcessRecipe self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner =>
            a_state != (R7C_ExecState)2;

        // Starts (or resumes) the owner's recipe, waits until it is complete and then produces the output. If the
        // output cannot be stored the recipe is suspended and the element ends.
        [Restores(PR, "Execute")]
        public static bool Execute<T>(LogicElement_ProcessRecipe self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            if (self.BeginRecipe(a_owner, out a_success)) {
                RecipeProgressComponent progress = RecipeProgressComponent.Components.Get(a_owner.Owner);
                Recipe recipe = progress.CurrentRecipe;
                if (self.CanStoreOutput(a_owner, recipe)) {
                    if (!RecipeProgressComponent.IsComplete(a_owner.Owner, recipe, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time))) return false;
                    return self.TryEndRecipe(a_owner, ref progress);
                }
                RecipeProgressComponent.SuspendRecipe(a_owner.Owner, recipe);
            }
            self.EndWork(a_owner);
            return true;
        }

        // The owner is marked Working.
        [Restores(PR, "BeginWork")]
        public static void BeginWork<T>(LogicElement_ProcessRecipe self, T a_owner) where T : ILogicOwner {
            if (!ActorStateModule.Component.Components.TryGet(a_owner.Owner, out ActorStateModule.Component stateC)) return;
            stateC.States.Add(ActorStateModule.EState.Working);
            ActorStateModule.Component.Components.Commit(stateC, true);
        }

        // Keeps a recipe already in progress; otherwise begins the first valid one (consuming its ingredients).
        [Restores(PR, "BeginRecipe")]
        public static bool BeginRecipe<T>(LogicElement_ProcessRecipe self, T a_owner, out bool a_success) where T : ILogicOwner {
            a_success = true;
            RecipeProgressComponent progress = RecipeProgressComponent.Components.Get(a_owner.Owner);
            if (progress.CurrentRecipe) return true;
            Recipe recipe = self.GetFirstValidRecipe(a_owner);
            if (!recipe) {
                a_success = false;
                return false;
            }
            RecipeProgressComponent.BeginRecipe(a_owner.Agent, a_owner.Owner, recipe, true);
            self.BeginWork(a_owner); // inlined in native
            return true;
        }

        [Restores(PR, "GetFirstValidRecipe")]
        public static Recipe GetFirstValidRecipe<T>(LogicElement_ProcessRecipe self, T a_owner) where T : ILogicOwner =>
            RecipeInventoryModule.GetFirstValidRecipe(a_owner, LogicElement_ProcessRecipe.__f_m_optionalInputSource(self),
                LogicElement_ProcessRecipe.__f_m_optionalOutputSource(self));

        // Creates the output in the output storage, ends the recipe (native passes a_suspendRecipe = true) and, if
        // that worked, ends the work state.
        [Restores(PR, "TryEndRecipe")]
        public static bool TryEndRecipe<T>(LogicElement_ProcessRecipe self, T a_owner, ref RecipeProgressComponent a_progress) where T : ILogicOwner {
            Recipe recipe = a_progress.CurrentRecipe;
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_owner.Owner);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            RecipeInventoryModule.TryGetSource(a_owner, LogicElement_ProcessRecipe.__f_m_optionalOutputSource(self), module.StorageOut,
                out StorageModule.Component storageC);
            recipe.CreateOutput(storageC.ActorId, true, true);
            if (!RecipeProgressComponent.EndRecipe(a_owner.Owner, a_progress.CurrentRecipe, true)) return false;
            return self.EndWork(a_owner);
        }

        // Clears the owner's Working state.
        [Restores(PR, "EndWork")]
        public static bool EndWork<T>(LogicElement_ProcessRecipe self, T a_owner) where T : ILogicOwner {
            if (ActorStateModule.Component.Components.TryGet(a_owner.Owner, out ActorStateModule.Component stateC)) {
                stateC.States.Remove(ActorStateModule.EState.Working);
                ActorStateModule.Component.Components.Commit(stateC, true);
            }
            return true;
        }

        [Restores(PR, "ProduceOutputs")]
        public static void ProduceOutputs<T>(LogicElement_ProcessRecipe self, T a_owner, Recipe a_recipe) where T : ILogicOwner {
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_owner.Owner);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            RecipeInventoryModule.TryGetSource(a_owner, LogicElement_ProcessRecipe.__f_m_optionalOutputSource(self), module.StorageOut,
                out StorageModule.Component storageC);
            a_recipe.CreateOutput(storageC.ActorId, true, true);
        }

        // The output storage (optional source or the recipe module's StorageOut) accepts the recipe's output item.
        [Restores(PR, "CanStoreOutput")]
        public static bool CanStoreOutput<T>(LogicElement_ProcessRecipe self, T a_owner, Recipe a_recipe) where T : ILogicOwner {
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_owner.Owner);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            if (!RecipeInventoryModule.TryGetSource(a_owner, LogicElement_ProcessRecipe.__f_m_optionalOutputSource(self), module.StorageOut,
                    out StorageModule.Component storageC)) return false;
            ItemActorType output = (ItemActorType)a_recipe.m_output;
            return storageC.CanAdd(output, out _, true);
        }
    }
}
