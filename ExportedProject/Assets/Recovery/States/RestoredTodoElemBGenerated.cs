using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Localization;
using Core.Recipes;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using UnityEngine;
using TodoInstance = Core.Todo.TodoList.Instance;
using InputGroup = Core.Todo.Elements.TodoElement_Generated_GetInputIngredients.Group;
using RecipeInventoryC = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;
using ItemInventoryC = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 5: the generated elements.
    // - TodoElement_Generated_ConstructBuilding: per ingredient of the construction cost of the list owner one group
    //   "craft -> collect -> store" built from the item tasks of RestoredTodoTasksItems.
    // - TodoElement_Generated_GetInputIngredients: a group that holds one RuntimeTodoTask_GetRecipeItem per input of
    //   the recipes (or per managed item slot) equipped on the list owner and rebuilds itself when they change.
    // ISIL TodoElement_Generated*.txt.
    public static class RestoredTodoElemBGenerated {
        const string GEN = "Core.Todo.Elements.TodoElement_Generated";
        const string CB = "Core.Todo.Elements.TodoElement_Generated_ConstructBuilding";
        const string GI = "Core.Todo.Elements.TodoElement_Generated_GetInputIngredients";
        const string GG = "Core.Todo.Elements.TodoElement_Generated_GetInputIngredients/Group";

        [Restores(GEN, ".ctor")]
        public static void Generated_Ctor(TodoElement_Generated self) { }

        // =====================================================================================
        // TodoElement_Generated_ConstructBuilding
        // =====================================================================================

        [Restores(CB, ".ctor")]
        public static void ConstructBuilding_Ctor(TodoElement_Generated_ConstructBuilding self) { }

        [Restores(CB, "CreateItems")]
        public static bool ConstructBuilding_CreateItems(TodoElement_Generated_ConstructBuilding self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            if (!ConstructionActorType.Component.Components.TryGet(a_parent.Owner, out ConstructionActorType.Component constructionC)) return false;
            bool created = false;
            Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++)
                created |= self.CreateItem(a_parent, a_parentGroup, cost[i], a_isLoad);
            return created;
        }

        // One sub group named after the item. The group itself is not initialised here; its tasks are
        // (the constructors of the three item tasks are inlined in native).
        [Restores(CB, "CreateItem")]
        public static bool ConstructBuilding_CreateItem(TodoElement_Generated_ConstructBuilding self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup,
            Recipe.Ingredient a_ingredient, bool a_isLoad) {
            if (!StorageModule.Component.Components.TryGetInChildren(a_parent.Owner, out StorageModule.Component storageC, out int _)) {
                Debug.LogError(string.Format("Unable to find storage actor on {0}", a_parent.Owner));
                Debug.LogException(new Exception("Unable to find storage on construction actor.  Do you have debug free build turned on?"));
                return false;
            }
            RuntimeTodoTask_Group group = new RuntimeTodoTask_Group(a_parentGroup, a_ingredient.Item.m_displayName, a_parent, self);
            RuntimeTodoTask_CollectItem collect = new RuntimeTodoTask_CollectItem(a_ingredient.Item, storageC, group,
                TodoElement_Generated_ConstructBuilding.__f_m_collectString(self), a_parent, self);
            RuntimeTodoTask_StoreItem store = new RuntimeTodoTask_StoreItem(a_ingredient.Item, group,
                TodoElement_Generated_ConstructBuilding.__f_m_storeString(self), a_parent, self);
            if (!TodoElement_Generated_ConstructBuilding.__f_m_ignoreCraftStep(self)) {
                RuntimeTodoTask_CraftItem craft = new RuntimeTodoTask_CraftItem(a_ingredient.Item, storageC, group,
                    TodoElement_Generated_ConstructBuilding.__f_m_createString(self), a_parent, self);
                craft.Init(a_isLoad);
                RuntimeTodoTask_Group.__f_m_tasks(group).Add(craft);       // inlined AddTask
            }
            collect.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(group).Add(collect);         // inlined AddTask
            store.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(group).Add(store);           // inlined AddTask
            RuntimeTodoTask_Group.__f_m_tasks(a_parentGroup).Add(group);   // inlined AddTask
            return true;
        }

        [Restores(CB, "IsConstructionComplete")]
        public static bool ConstructBuilding_IsConstructionComplete(RuntimeTodoTask a_task) =>
            TodoElement_Generated_ConstructBuilding.IsConstruction(a_task, out ConstructionActorType.Component constructionC)
            && constructionC.State > ConstructionActorType.Component.EState.CollectResources;

        // =====================================================================================
        // TodoElement_Generated_GetInputIngredients
        // =====================================================================================

        [Restores(GI, ".ctor")]
        public static void GetInputIngredients_Ctor(TodoElement_Generated_GetInputIngredients self) {
            TodoElement_Generated_GetInputIngredients.__f_m_quantity(self) = 1;
        }

        [Restores(GI, "CreateItems")]
        public static bool GetInputIngredients_CreateItems(TodoElement_Generated_GetInputIngredients self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            InputGroup group = new InputGroup(a_parentGroup, LocalizedString.Empty, a_parent, self);
            group.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(a_parentGroup).Add(group);   // inlined AddTask
            return true;
        }

        // ---------------------------------------------------------------- Group

        // The placeholder chains to RuntimeTodoTask_Group(), which creates the task list.
        [Restores(GG, ".ctor")]
        public static void GetInputIngredients_Group_Ctor(InputGroup self) { }

        [Restores(GG, ".ctor")]
        public static void GetInputIngredients_Group_Ctor(InputGroup self, RuntimeTodoTask_Group a_parentGroup, LocalizedString a_empty,
            TodoInstance a_parent, TodoElementBase a_base) {
            RuntimeTodoTask_Group.__f_m_tasks(self) = new List<RuntimeTodoTask>();
            RestoredTodoTasks.BaseCtor4(self, a_parentGroup, a_empty, a_parent, a_base);
        }

        [Restores(GG, "get_Element")]
        public static TodoElement_Generated_GetInputIngredients GetInputIngredients_Group_get_Element(InputGroup self) =>
            (TodoElement_Generated_GetInputIngredients)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(GG, "InitInternal")]
        public static void GetInputIngredients_Group_InitInternal(InputGroup self) => self.BuildItems(false);

        [Restores(GG, "LoadInternal")]
        public static void GetInputIngredients_Group_LoadInternal(InputGroup self) => self.BuildItems(true);

        // Listens to the owner's recipe inventory, else to its item inventory.
        [Restores(GG, "RegisterEventsInternal")]
        public static void GetInputIngredients_Group_RegisterEventsInternal(InputGroup self) {
            if (InventoryModuleHelper.TryGetRecipeInventory(self.Owner, out RecipeInventoryC recipeC)) {
                ComponentManagerEvents events = ComponentManager.Instance.Events;
                events.AddEventListener<RecipeInventoryC>(recipeC.ActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnChanged));
            } else if (InventoryModuleHelper.TryGetItemInventory(self.Owner, out ItemInventoryC itemC)) {
                ComponentManagerEvents events = ComponentManager.Instance.Events;
                events.AddEventListener<ItemInventoryC>(itemC.ActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnChanged));
            }
        }

        [Restores(GG, "DeregisterEventsInternal")]
        public static void GetInputIngredients_Group_DeregisterEventsInternal(InputGroup self) {
            if (InventoryModuleHelper.TryGetRecipeInventory(self.Owner, out RecipeInventoryC recipeC)) {
                ComponentManagerEvents events = ComponentManager.Instance.Events;
                events.RemoveEventListener<RecipeInventoryC>(recipeC.ActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnChanged));
            } else if (InventoryModuleHelper.TryGetItemInventory(self.Owner, out ItemInventoryC itemC)) {
                ComponentManagerEvents events = ComponentManager.Instance.Events;
                events.RemoveEventListener<ItemInventoryC>(itemC.ActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnChanged));
            }
        }

        // The inventory changed: drop every task (after an inlined DeregisterEvents) and build them again.
        [Restores(GG, "OnChanged")]
        public static void GetInputIngredients_Group_OnChanged(InputGroup self, int a_actorId) {
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(self)) {
                if (!RuntimeTodoTask.__f_m_isRegistered(task)) continue;
                RuntimeTodoTask.__f_m_isRegistered(task) = false;
                task.DeregisterEventsInternal();
            }
            RuntimeTodoTask_Group.__f_m_tasks(self).Clear();
            self.BuildItems(false);
            self.TriggerTaskUpdate();
        }

        [Restores(GG, "BuildItems")]
        public static void GetInputIngredients_Group_BuildItems(InputGroup self, bool a_isLoad) {
            if (InventoryModuleHelper.TryGetRecipeInventory(self.Owner, out RecipeInventoryC recipeC)) self.BuildItems(recipeC, a_isLoad);
            else if (InventoryModuleHelper.TryGetItemInventory(self.Owner, out ItemInventoryC itemC)) self.BuildItems(itemC, a_isLoad);
        }

        // One task per managed item slot (no recipe).
        [Restores(GG, "BuildItems")]
        public static void GetInputIngredients_Group_BuildItems(InputGroup self, ItemInventoryC a_recipeValue, bool a_isLoad) {
            foreach (KeyValuePair<int, ItemActorType> slot in ItemInventoryC.__f_m_slots(ref a_recipeValue)) {
                if (!a_recipeValue.IsSlotManaged(slot.Key)) continue;
                LocalizedString storeString = TodoElement_Generated_GetInputIngredients.__f_m_storeString(self.Element);
                int quantity = TodoElement_Generated_GetInputIngredients.__f_m_quantity(self.Element);
                RuntimeTodoTask_GetRecipeItem task = new RuntimeTodoTask_GetRecipeItem(slot.Value, null, self, storeString, quantity,
                    RuntimeTodoTask.__f_m_source(self), RuntimeTodoTask.__f_m_sourceElement(self));
                task.Init(a_isLoad);
                self.AddTask(task);
            }
        }

        [Restores(GG, "BuildItems")]
        public static void GetInputIngredients_Group_BuildItems(InputGroup self, RecipeInventoryC a_recipeC, bool a_isLoad) {
            foreach (KeyValuePair<int, Recipe> slot in RecipeInventoryC.__f_m_slots(ref a_recipeC)) {
                if (slot.Value != null) self.BuildItems(slot.Value, a_isLoad);
            }
        }

        // One task per input of the recipe; the wanted quantity is the element's m_quantity, not the ingredient's.
        [Restores(GG, "BuildItems")]
        public static void GetInputIngredients_Group_BuildItems(InputGroup self, Recipe a_recipeValue, bool a_isLoad) {
            Recipe.Ingredient[] inputs = a_recipeValue.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                Recipe.Ingredient ingredient = inputs[i];
                TodoElement_Generated_GetInputIngredients element = (TodoElement_Generated_GetInputIngredients)RuntimeTodoTask.__f_m_sourceElement(self);
                LocalizedString storeString = TodoElement_Generated_GetInputIngredients.__f_m_storeString(element);
                element = (TodoElement_Generated_GetInputIngredients)RuntimeTodoTask.__f_m_sourceElement(self);
                RuntimeTodoTask_GetRecipeItem task = new RuntimeTodoTask_GetRecipeItem(ingredient.Item, a_recipeValue, self, storeString,
                    TodoElement_Generated_GetInputIngredients.__f_m_quantity(element), RuntimeTodoTask.__f_m_source(self), element);
                task.Init(a_isLoad);
                RuntimeTodoTask_Group.__f_m_tasks(self).Add(task);   // inlined AddTask
            }
        }
    }
}
