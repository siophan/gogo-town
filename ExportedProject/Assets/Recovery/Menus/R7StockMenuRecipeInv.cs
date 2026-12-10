using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Modules.Types;
using Core.Actors.Types;
using Core.Assets;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.Stats;
using Core.Tools.Extensions;
using Core.UI.Menus.Manage;
using UnityEngine;
using RecipeComp = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;

namespace GGT.Recovery.Menus
{
    // Native: RecipeInventoryModule.txt (objdis 0x180e4b380..0x180e4e040, generic overloads 0x1812eef70 / 0x1812ef870).
    public static class R7StockMenuRecipeInv
    {
        const string RIM = "Core.Actors.Modules.Inventories.RecipeInventoryModule";

        static Dictionary<int, Recipe> Slots(ref RecipeComp a_component) => RecipeComp.__f_m_slots(ref a_component);

        [Restores(RIM, "IsSet")]
        public static bool IsSet(RecipeInventoryModule self, Recipe a_value) => a_value != null;

        [Restores(RIM, "OnItemSwappedInternal")]
        public static void OnItemSwappedInternal(RecipeInventoryModule self, RecipeComp a_component, int a_agent, int a_guid,
            Recipe a_oldValue, Recipe a_newValue)
        {
            if (a_newValue != null)
                GameEvent_SOAction.Trigger("EQUIP_RECIPE", a_agent, a_component.ActorId, a_newValue);
        }

        [Restores(RIM, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(RecipeInventoryModule self, RecipeComp a_component, ref List<IManageItem> a_results)
        {
            if (self.ValidRecipes == null)
            {
                foreach (Recipe recipe in SingletonManager<AssetManager>.Instance.GetAssetsOfType<Recipe>())
                {
                    if (self.HasManagedItem(a_component, recipe)) continue;
                    a_results.Add(new InventoryModuleBase<Recipe>.DisplayItem(recipe, -1));
                }
                return;
            }
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Recipes>(out GameData_Inventory_Recipes data);
            Recipe[] recipes = self.ValidRecipes.m_collection;
            for (int i = 0; i < recipes.Length; i++)
            {
                Recipe recipe = recipes[i];
                if (!data.IsDiscovered(recipe)) continue; // inlined natively
                if (self.HasManagedItem(a_component, recipe)) continue;
                a_results.Add(new InventoryModuleBase<Recipe>.DisplayItem(recipe, -1));
            }
        }

        [Restores(RIM, "FindRecipeThatProduces")]
        public static Recipe FindRecipeThatProduces(RecipeInventoryModule self, RecipeComp a_component, ActorType a_type)
        {
            foreach (KeyValuePair<int, Recipe> pair in Slots(ref a_component))
            {
                Recipe recipe = pair.Value;
                if (recipe == null) continue;
                if (recipe.m_output == a_type) return recipe;
            }
            return null;
        }

        [Restores(RIM, "CreateOutput")]
        public static void CreateOutput(int a_ownerId, Recipe a_recipe)
        {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_ownerId, out RecipeComp inventory)) return;
            if (!(inventory.Source is RecipeInventoryModule module)) return;
            Actor storageActor = module.StorageOut.GetActor(a_ownerId);
            if (storageActor == null) return;
            if (!StorageModule.Component.Components.TryGet(Actor.__f_m_id(storageActor), out StorageModule.Component storage)) return;
            a_recipe.CreateOutput(storage.ActorId, true, true);
        }

        [Restores(RIM, "GetHeaderLabel")]
        public static LocalizedString GetHeaderLabel(RecipeInventoryModule self, int a_guid) =>
            new LocalizedString("UI/Manage/Slots/Recipe");

        [Restores(RIM, "TryGetSource")]
        public static bool TryGetSource<T>(T a_owner, VariableStorageComponent.Ref a_source, ChildRef a_fallback,
            out StorageModule.Component a_result) where T : ILogicOwner
        {
            if (a_source != null)
            {
                ActorComponentGroup<StorageModule.Component> group = a_source.GetValue(a_owner);
                if (group.Actor > 0)
                {
                    a_result = group.Component;
                    return true;
                }
            }
            return RecipeInventoryModule.TryGetSource(a_owner.Owner, a_fallback, out a_result);
        }

        [Restores(RIM, "TryGetSource")]
        public static bool TryGetSource(int a_ownerId, ChildRef a_fallback, out StorageModule.Component a_result)
        {
            Actor actor = a_fallback.GetActor(a_ownerId);
            if (actor != null && StorageModule.Component.Components.TryGet(Actor.__f_m_id(actor), out a_result)) return true;
            a_result = default;
            return false;
        }

        [Restores(RIM, "IsOutput")]
        public static bool IsOutput(RecipeInventoryModule self, Recipe a_slotItem, ItemActorType a_item) =>
            a_slotItem.m_output == a_item;

        [Restores(RIM, "IsInput")]
        public static bool IsInput(RecipeInventoryModule self, Recipe a_slotItem, ItemActorType a_item)
        {
            Recipe.Ingredient[] inputs = a_slotItem.m_inputs;
            for (int i = 0; i < inputs.Length; i++)
            {
                if (inputs[i].Item == a_item) return true;
            }
            return false;
        }

        [Restores(RIM, "GetItemOutputs")]
        public static void GetItemOutputs(RecipeInventoryModule self, RecipeComp a_component, ref HashSet<ItemActorType> a_items)
        {
            Dictionary<int, Recipe> slots = Slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, Recipe> pair in slots)
            {
                Recipe recipe = pair.Value;
                if (recipe == null) continue;
                if (recipe.m_output is ItemActorType item) a_items.Add(item);
            }
        }

        [Restores(RIM, "GetOutputs")]
        public static void GetOutputs(RecipeInventoryModule self, RecipeComp a_component, ref List<ActorType> a_items, bool a_unique)
        {
            Dictionary<int, Recipe> slots = Slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, Recipe> pair in slots)
            {
                Recipe recipe = pair.Value;
                if (recipe == null) continue;
                if (!a_unique) a_items.AddMultiple(recipe.m_output, recipe.m_quantity);
                else a_items.AddUnique(recipe.m_output);
            }
        }

        [Restores(RIM, "GetInputs")]
        public static void GetInputs(RecipeInventoryModule self, RecipeComp a_component, ref List<ActorType> a_items, bool a_unique)
        {
            Dictionary<int, Recipe> slots = Slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, Recipe> pair in slots)
            {
                Recipe recipe = pair.Value;
                if (recipe == null) continue;
                Recipe.Ingredient[] inputs = recipe.m_inputs;
                if (!a_unique)
                {
                    for (int i = 0; i < inputs.Length; i++) a_items.AddMultiple(inputs[i].Item, inputs[i].Quantity);
                }
                else
                {
                    for (int i = 0; i < inputs.Length; i++) a_items.AddUnique(inputs[i].Item);
                }
            }
        }

        // First desire stat found in the consume values of any valid recipe's output item.
        [Restores(RIM, "GetDominantDesire")]
        public static StatType_Desire GetDominantDesire(RecipeInventoryModule self)
        {
            Recipe[] recipes = self.ValidRecipes.m_collection;
            for (int i = 0; i < recipes.Length; i++)
            {
                ItemActorType item = recipes[i].m_output as ItemActorType;
                if (item == null) continue;
                if (!item.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)) continue;
                StatValueCollection.ApplyValue[] values = category.GetOnConsumeValues(0);
                if (values == null) continue;
                for (int j = 0; j < values.Length; j++)
                {
                    if (values[j].Stat is StatType_Desire desire) return desire;
                }
            }
            return null;
        }

        [Restores(RIM, "GetAllowedItems")]
        public static void GetAllowedItems(RecipeInventoryModule self, RecipeComp a_recipeComponent, StorageModule.EStorageType a_sourceStorageType,
            List<ItemActorType> a_items, out bool a_allowAnything)
        {
            a_allowAnything = false;
            foreach (KeyValuePair<int, Recipe> pair in Slots(ref a_recipeComponent))
            {
                if (!a_recipeComponent.IsSlotManaged(pair.Key)) continue;
                if (a_sourceStorageType == StorageModule.EStorageType.Inventory_Input)
                {
                    Recipe.Ingredient[] inputs = pair.Value.m_inputs;
                    for (int i = 0; i < inputs.Length; i++) a_items.Add(inputs[i].Item);
                }
                else if (a_sourceStorageType == StorageModule.EStorageType.Inventory_Output)
                {
                    if (pair.Value.m_output is ItemActorType item) a_items.Add(item);
                }
                else
                {
                    throw new Exception("Should only call this with types of Inventory_Input / Inventory_Output");
                }
            }
        }

        [Restores(RIM, "GetFirstValidRecipe")]
        public static Recipe GetFirstValidRecipe<T>(T a_owner, VariableStorageComponent.Ref a_optionalInputSource,
            VariableStorageComponent.Ref a_optionalOutputSource) where T : ILogicOwner
        {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_owner.Owner, out RecipeComp inventory)) return null;
            if (!(inventory.Source is RecipeInventoryModule module)) return null;
            if (!RecipeInventoryModule.TryGetSource(a_owner, a_optionalInputSource, module.StorageIn, out StorageModule.Component input))
                return null;
            if (!RecipeInventoryModule.TryGetSource(a_owner, a_optionalOutputSource, module.StorageOut, out StorageModule.Component output))
                return null;
            return RecipeInventoryModule.GetFirstValidRecipe(a_owner.Agent, a_owner.Owner, ref input, ref output);
        }

        // TryGetSource(int, ...) is inlined twice natively.
        [Restores(RIM, "GetFirstValidRecipe")]
        public static Recipe GetFirstValidRecipe(int a_agentId, int a_ownerId)
        {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_ownerId, out RecipeComp inventory)) return null;
            if (!(inventory.Source is RecipeInventoryModule module)) return null;
            if (!RecipeInventoryModule.TryGetSource(a_ownerId, module.StorageIn, out StorageModule.Component input)) return null;
            if (!RecipeInventoryModule.TryGetSource(a_ownerId, module.StorageOut, out StorageModule.Component output)) return null;
            return RecipeInventoryModule.GetFirstValidRecipe(a_agentId, a_ownerId, ref input, ref output);
        }

        // Round robin: starts at the slot after the last completed recipe.
        [Restores(RIM, "GetFirstValidRecipe")]
        public static Recipe GetFirstValidRecipe(int agentId, int a_ownerId, ref StorageModule.Component a_inputStorage,
            ref StorageModule.Component a_outputStorage)
        {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_ownerId, out RecipeComp inventory)) return null;
            if (!(inventory.Source is RecipeInventoryModule)) return null;
            if (Slots(ref inventory).Count == 0) return null;

            int start = 0;
            if (RecipeProgressComponent.Components.TryGet(a_ownerId, out RecipeProgressComponent progress)
                && progress.LastCompletedRecipe != null)
                start = inventory.TryGetIndexForItem(progress.LastCompletedRecipe);
            start++;
            if (start < 0 || start > InventoryModuleBase<Recipe>.__f_m_slots(inventory.Source).Length) start = 0;

            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> outputs))
            {
                inventory.Source.GetItemOutputs(inventory, ref outputs);
                using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> totals))
                {
                    StorageUtils.CalculateOptimalLockedStorage(StorageModule.__f_m_storageSize(a_outputStorage.Source), outputs, ref totals);
                    for (int i = 0; i < InventoryModuleBase<Recipe>.__f_m_slots(inventory.Source).Length; i++)
                    {
                        InventoryModuleBase<Recipe>.Slot[] moduleSlots = InventoryModuleBase<Recipe>.__f_m_slots(inventory.Source);
                        int guid = moduleSlots[(i + start) % moduleSlots.Length].GUID;
                        if (!inventory.Source.IsSet(Slots(ref inventory)[guid])) continue;
                        Recipe recipe = Slots(ref inventory)[guid];
                        if (RecipeInventoryModule.CanProcessRecipe(agentId, totals, recipe, ref a_inputStorage, ref a_outputStorage))
                            return recipe;
                    }
                    return null;
                }
            }
        }

        [Restores(RIM, "CanProcessRecipe")]
        public static bool CanProcessRecipe(int a_agentId, Dictionary<ItemActorType, int> a_totalOutputs, Recipe a_recipe,
            ref StorageModule.Component a_inputSource, ref StorageModule.Component a_outputSource)
        {
            if (!a_recipe.HasIngredients(a_inputSource.ActorId, a_agentId)) return false;
            ItemActorType output = (ItemActorType)a_recipe.m_output;
            if (!a_outputSource.CanAdd(output, out StorageModule.Component.EAddStatus _, true)) return false;
            if (a_totalOutputs.TryGetValue(output, out int target) && a_outputSource.GetQuantity(output) >= target) return false;
            return true;
        }
    }
}
