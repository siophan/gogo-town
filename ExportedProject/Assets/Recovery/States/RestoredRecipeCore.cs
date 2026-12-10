using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Modules.Types;
using Core.Actors.Types;
using Core.Assets;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Level;
using Core.Localization;
using Core.Lookups;
using Core.Managers;
using Core.Recipes;
using Core.RuntimeData;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // Data lookups (ISIL DataLookup.txt, DataLookupManager.txt, DataLookup_Recipe.txt): per-world lookup tables
    // created by GameDataManager.SetWorldData from DataLookupManager.m_types.
    public static class RestoredRecipeCoreLookups {
        const string DL = "Core.Lookups.DataLookup";
        const string DLM = "Core.Lookups.DataLookupManager";
        const string DLR = "Core.Lookups.DataLookup_Recipe";

        [Restores(DL, ".ctor")]
        public static void DataLookup_Ctor(DataLookup self) { }

        [Restores(DLM, ".ctor")]
        public static void Manager_Ctor(DataLookupManager self) => self.m_data = new List<DataLookup>();

        [Restores(DLM, "SetWorldData")]
        public static void Manager_SetWorldData(DataLookupManager self, WorldData a_data) {
            TypeRef[] types = self.m_types;
            for (int i = 0; i < types.Length; i++) {
                DataLookup lookup = (DataLookup)Activator.CreateInstance(types[i].Type);
                self.m_data.Add(lookup);
                lookup.Create(a_data);
            }
        }

        [Restores(DLM, "OnGameExitInternal")]
        public static void Manager_OnGameExitInternal(DataLookupManager self) => self.m_data.Clear();

        [Restores(DLM, "Get")]
        public static T Manager_Get<T>(DataLookupManager self) where T : DataLookup {
            foreach (DataLookup lookup in self.m_data) {
                if (lookup is T) return (T)lookup;
            }
            throw new Exception(string.Format("No data registered with type {0}", typeof(T)));
        }

        [Restores(DLR, ".ctor")]
        public static void Recipe_Ctor(DataLookup_Recipe self) =>
            self.RecipesWithOutput = new Dictionary<ActorType, List<Recipe>>();

        [Restores(DLR, "Create")]
        public static void Recipe_Create(DataLookup_Recipe self, WorldData a_data) => self.CreateRecipesWithOutput();

        [Restores(DLR, "CreateRecipesWithOutput")]
        public static void Recipe_CreateRecipesWithOutput(DataLookup_Recipe self) {
            using (ThreadSafeListPool<Recipe>.Get(out List<Recipe> recipes)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref recipes);
                foreach (Recipe recipe in recipes) {
                    self.RecipesWithOutput.TryAdd(recipe.m_output, new List<Recipe>());
                    self.RecipesWithOutput[recipe.m_output].Add(recipe);
                }
            }
        }
    }

    // Recipe asset (ISIL Recipe.txt), RecipeCollection and RecipeOrder.
    public static class RestoredRecipeCore {
        const string R = "Core.Recipes.Recipe";
        const string RO = "Core.Recipes.RecipeOrder";

        [Restores(R, ".ctor")]
        public static void Recipe_Ctor(Recipe self) => self.m_showInCollections = true;

        [Restores("Core.Recipes.RecipeCollection", ".ctor")]
        public static void RecipeCollection_Ctor(RecipeCollection self) { }

        [Restores(R, "get_DisplayCategory")]
        public static LocalizedString Recipe_get_DisplayCategory(Recipe self) => new LocalizedString("UI/DisplayCategory/Recipe");

        [Restores(R, "get_Icon")]
        public static AssetReferenceSprite Recipe_get_Icon(Recipe self) => self.m_output.GetModule<IconModule>()?.m_iconSprite;

        [Restores(R, "GetSpriteRef")]
        public static AssetReferenceSprite Recipe_GetSpriteRef(Recipe self) => self.m_output.GetModule<IconModule>()?.m_iconSprite;

        [Restores(R, "TryGetSprite")]
        public static bool Recipe_TryGetSprite(Recipe self, out AssetReferenceSprite a_sprite) {
            a_sprite = self.m_output.GetModule<IconModule>()?.m_iconSprite;
            return true;
        }

        [Restores(R, "get_IsHiddenContent")]
        public static bool Recipe_get_IsHiddenContent(Recipe self) => false;

        [Restores(R, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool Recipe_get_ShowInCollections(Recipe self) => self.m_showInCollections;

        [Restores(R, "OnDiscovered")]
        public static void Recipe_OnDiscovered(Recipe self, int a_discoveredBy) { }

        [Restores(R, "GetInputs")]
        public static void Recipe_GetInputs(Recipe self, ref List<ActorType> a_list) {
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) a_list.AddMultiple(inputs[i].Item, inputs[i].Quantity);
        }

        [Restores(R, "GetOutputs")]
        public static void Recipe_GetOutputs(Recipe self, ref List<ActorType> a_list) =>
            a_list.AddMultiple(self.m_output, self.m_quantity);

        [Restores(R, "GetRequired")]
        public static int Recipe_GetRequired(Recipe self, ActorType a_item) {
            int required = 0;
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                if (inputs[i].Item == a_item) required += inputs[i].Quantity;
            }
            return required;
        }

        // Native inlines ActorManager.CreateActorWithPosition (all optional arguments at their defaults) and
        // FluxModule.Component.GetNew.
        [Restores(R, "CreateOutput")]
        public static Actor Recipe_CreateOutput(Recipe self, int a_destinationActor, bool a_addToStorage, bool a_doFluxOperation) {
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_destinationActor);
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(
                self.m_output, PositionModule.Component.__f_m_levelPosition(ref positionC));
            Singleton<AchievementStats>.Instance.AddValue(-1, AchievementStatUnlock.ECode.ITEM_CRAFTED, actor.ActorType, 1);
            if (a_addToStorage) StorageModule.Component.Add(a_destinationActor, actor.Id);
            if (a_doFluxOperation) {
                FluxModule.Component fluxC = default;
                fluxC.FluxId = FluxModule.NEXT_FLUX_ID++;
                fluxC.ActivateFluxOperator(new FluxOp_ItemAppear(0f), actor.Id);
                FluxModule.Component.Components.Add(actor.Id, fluxC, true, false);
            }
            return actor;
        }

        [Restores(R, "ConsumeIngredientsFromStorage")]
        public static void Recipe_ConsumeIngredientsFromStorage(Recipe self, int a_agentAgentId, int a_ownerAgentId) {
            List<int> sources = new List<int>();
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                Recipe.Ingredient ingredient = inputs[i];
                sources.Clear();
                if (a_ownerAgentId != a_agentAgentId) {
                    StorageModule.Component.GetStoredQuantity(a_ownerAgentId, ingredient.Item, ref sources);
                    StorageModule.Component.GetStoredQuantity(a_agentAgentId, ingredient.Item, ref sources);
                } else {
                    StorageModule.Component.GetStoredQuantity(a_ownerAgentId, ingredient.Item, ref sources);
                }
                if (sources.Count == 0) {
                    Log.Error(string.Format("No sources when consuming ingredients.  Owner{0}, Agent: {1}", a_ownerAgentId, a_agentAgentId));
                    return;
                }
                int remaining = ingredient.Quantity;
                while (remaining > 0 && sources.Count > 0) {
                    StorageModule.Component storageC = StorageModule.Component.Components.Get(sources[0]);
                    // Native takes from a second copy of the component and commits the first one.
                    StorageModule.Component takeC = storageC;
                    if (takeC.StoredItems.GetQuantity(ingredient.Item) <= 0) {
                        sources.RemoveAt(0);
                        continue;
                    }
                    Actor taken = takeC.Take(ingredient.Item);
                    SingletonManager<ActorManager>.Instance.DestroyActor(taken.Id, false);
                    StorageModule.Component.Components.Commit(storageC, true);
                    remaining--;
                }
            }
        }

        [Restores(R, "IsPotentialIngredient")]
        public static bool Recipe_IsPotentialIngredient(Recipe self, int a_ownerAgentId, int a_itemId) {
            ActorComponent actorC = ActorComponent.Components.Get(a_itemId);
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                ItemActorType item = inputs[i].Item;
                if (item == (ItemActorType)actorC.Type
                    && StorageModule.Component.GetStoredQuantity(a_ownerAgentId, item) < inputs[i].Quantity)
                    return true;
            }
            return false;
        }

        [Restores(R, "HasIngredients")]
        public static bool Recipe_HasIngredients(Recipe self, int a_ownerAgentId, int a_agentAgentId) {
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                ItemActorType item = inputs[i].Item;
                int stored;
                if (a_agentAgentId != a_ownerAgentId) {
                    stored = StorageModule.Component.GetStoredQuantity(a_ownerAgentId, item);
                    stored += StorageModule.Component.GetStoredQuantity(a_agentAgentId, item);
                } else {
                    stored = StorageModule.Component.GetStoredQuantity(a_ownerAgentId, item);
                }
                if (stored < inputs[i].Quantity) return false;
            }
            return true;
        }

        [Restores(R, "MaxCraftable")]
        public static int Recipe_MaxCraftable(Recipe self, Dictionary<ItemActorType, int> a_tallies) {
            int max = int.MaxValue;
            Recipe.Ingredient[] inputs = self.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                int quantity = inputs[i].Quantity;
                if (!a_tallies.TryGetValue(inputs[i].Item, out int tally)) {
                    tally = 0;
                    if (0 < quantity) return 0;
                }
                // 0x1805A68A0: float -> double, floor, truncate (Mathf.FloorToInt).
                int craftable = Mathf.FloorToInt((float)tally / (float)quantity);
                max = max < craftable ? max : craftable;
            }
            return max;
        }

        [Restores(R, "Collect")]
        public static void Recipe_Collect(Recipe self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes inventory);
            inventory.Add(a_targetActor, true, self, 1, false);
            a_actualQuantity = -1;
            a_uid = self.GUID;
        }

        [Restores(R, "CanProduce")]
        public static bool Recipe_CanProduce(Recipe self) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes inventory)) return true;
            return !inventory.IsDiscovered(self);
        }

        // ---- RecipeOrder ----

        [Restores(RO, ".ctor")]
        public static void Order_Ctor(ref RecipeOrder self, int a_agentId, IntRange a_costRange) {
            self.Id = UID.Create();
            self.AgentId = a_agentId;
            self.CostRange = a_costRange;
            self.CarrierId = 0;
            self.ResultId = 0;
            self.Status = RecipeOrder.EStatus.Requested;
        }

        [Restores(RO, "Serialize")]
        public static void Order_Serialize(ref RecipeOrder self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Native inlines Serializer.AddIntRange (two AddInternal<int> with the encoded-int delegates) and AddEnum.
        [Restores(RO, "SerializeChild")]
        public static void Order_SerializeChild(ref RecipeOrder self, Serializer a_serializer) {
            self.Id.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref self.AgentId, 0);
            a_serializer.AddInt(14, ref self.CarrierId, 0);
            a_serializer.AddInt(14, ref self.ResultId, 0);
            IntRange zero = IntRange.zero;
            int min = self.CostRange.Min;
            int max = self.CostRange.Max;
            a_serializer.AddInternal(14, ref min, zero.Min, a_serializer.ReadEncodedInt, a_serializer.WriteEncodedInt);
            a_serializer.AddInternal(14, ref max, zero.Max, a_serializer.ReadEncodedInt, a_serializer.WriteEncodedInt);
            self.CostRange.Min = min;
            self.CostRange.Max = max;
            a_serializer.AddEnum(14, ref self.Status, RecipeOrder.EStatus.Requested);
        }

        [Restores(RO, "SetDefaultValues")]
        public static void Order_SetDefaultValues(ref RecipeOrder self) { }
    }

    // RecipeHelper (ISIL RecipeHelper.txt) and the recipe -> crafting prop cache (RecipeCacheRuntimeData.txt).
    public static class RestoredRecipeCoreHelper {
        const string RH = "Core.Recipes.RecipeHelper";
        const string RC = "Core.RuntimeData.RecipeCacheRuntimeData";

        // RecipeInventoryModule.TryGetSource(int, ChildRef, out StorageModule.Component), inlined by native into
        // every caller below.
        static bool TryGetSource(int a_ownerId, ChildRef a_fallback, out StorageModule.Component a_result) {
            Actor actor = a_fallback.GetActor(a_ownerId);
            if (actor != null && StorageModule.Component.Components.TryGet(actor.Id, out a_result)) return true;
            a_result = default;
            return false;
        }

        [Restores(RH, "ProduceOutputs")]
        public static Actor ProduceOutputs(int a_ownerId, Recipe a_recipe, bool a_fluxOperation) {
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_ownerId);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            TryGetSource(a_ownerId, module.StorageOut, out StorageModule.Component storageC);
            return a_recipe.CreateOutput(StorageModule.Component.__bf_ActorId(ref storageC), true, a_fluxOperation);
        }

        [Restores(RH, "CanProcessRecipe")]
        public static bool CanProcessRecipe(int a_agentId, int a_ownerId, Recipe a_recipe) {
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_ownerId);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            TryGetSource(a_ownerId, module.StorageIn, out StorageModule.Component storageC);
            return a_recipe.HasIngredients(StorageModule.Component.__bf_ActorId(ref storageC), a_agentId);
        }

        [Restores(RH, "HasIngredientsForRecipe")]
        public static bool HasIngredientsForRecipe(int a_ownerId, Recipe a_recipe) {
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_ownerId);
            RecipeInventoryModule module = (RecipeInventoryModule)inventoryC.Source;
            TryGetSource(a_ownerId, module.StorageIn, out StorageModule.Component _);
            int parent = Actor.GetParentActor(a_ownerId);
            if (!OwnerModule.Component.Components.TryGet(parent, out OwnerModule.Component ownerC)) return false;
            foreach (KeyValuePair<int, int> slot in OwnerModule.Component.__f_m_managedSlots(ref ownerC)) {
                if (!IManaged<int>.TryGetManagedValue(ownerC, slot.Key, out int _)) continue;
                if (RecipeHelper.Check(slot.Value, a_ownerId, a_recipe)) return true;
            }
            return false;
        }

        [Restores(RH, "Check")]
        public static bool Check(int a_agentId, int a_ownerId, Recipe a_recipe) {
            if (RecipeProgressComponent.Components.TryGet(a_agentId, out RecipeProgressComponent _))
                return RecipeProgressComponent.CanProgress(a_agentId, a_ownerId, a_recipe);
            return RecipeHelper.CanProcessRecipe(a_agentId, a_ownerId, a_recipe);
        }

        [Restores(RH, "GetFirstRecipeThatProduces")]
        public static Recipe GetFirstRecipeThatProduces(ActorType a_item) {
            DataLookup_Recipe lookup = SingletonManager<DataLookupManager>.Instance.Get<DataLookup_Recipe>();
            if (!lookup.RecipesWithOutput.TryGetValue(a_item, out List<Recipe> recipes)) return null;
            return recipes[0];
        }

        [Restores(RH, "GetMissingIngredients")]
        public static bool GetMissingIngredients(Recipe a_recipe, StorageModule.Component a_actorStorage,
            StorageModule.Component a_makerStorage, ref HashSet<ItemActorType> a_value) {
            Recipe.Ingredient[] inputs = a_recipe.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                ItemActorType item = inputs[i].Item;
                int maker = a_makerStorage.StoredItems.GetQuantity(item);
                int actor = a_actorStorage.StoredItems.GetQuantity(item);
                if (actor + maker < inputs[i].Quantity) a_value.Add(item);
            }
            return a_value.Count > 0;
        }

        [Restores(RH, "GetPropThatUses")]
        public static PropActorType GetPropThatUses(Recipe a_recipe) {
            using (ThreadSafeListPool<PropActorType>.Get(out List<PropActorType> props)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref props);
                foreach (PropActorType prop in props) {
                    if (!prop.HasModule(out RecipeInventoryModule module)) continue;
                    if (module.ValidRecipes.Contains(a_recipe)) return prop;
                }
                return null;
            }
        }

        // ---- RecipeCacheRuntimeData ----

        // Native: field initialiser, then a tail jump to Build().
        [Restores(RC, ".ctor")]
        public static void Cache_Ctor(RecipeCacheRuntimeData self) {
            RecipeCacheRuntimeData.__f_m_recipeLocation(self) = new Dictionary<Recipe, PropActorType>();
            self.Build();
        }

        [Restores(RC, "TryGetRecipeUseLocation")]
        public static bool Cache_TryGetRecipeUseLocation(RecipeCacheRuntimeData self, Recipe a_recipe, out PropActorType a_prop) =>
            RecipeCacheRuntimeData.__f_m_recipeLocation(self).TryGetValue(a_recipe, out a_prop);

        [Restores(RC, "Dispose")]
        public static void Cache_Dispose(RecipeCacheRuntimeData self) => RecipeCacheRuntimeData.__f_m_recipeLocation(self).Clear();

        [Restores(RC, "Build")]
        public static void Cache_Build(RecipeCacheRuntimeData self) {
            using (ThreadSafeListPool<Recipe>.Get(out List<Recipe> recipes))
            using (ThreadSafeListPool<PropActorType>.Get(out List<PropActorType> props)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref recipes);
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref props);
                foreach (PropActorType prop in props) {
                    if (prop.m_isHiddenContent) continue;
                    if (!prop.HasModule(out RecipeInventoryModule module)) continue;
                    if (module.ValidRecipes == null) continue;
                    Recipe[] valid = module.ValidRecipes.m_collection;
                    for (int i = 0; i < valid.Length; i++)
                        RecipeCacheRuntimeData.__f_m_recipeLocation(self).TryAdd(valid[i], prop);
                }
            }
        }

        // ---- leaf outside the area (generic interface static, inlined by RecipeHelper.HasIngredientsForRecipe's
        // callee chain; ISIL IManaged`1.txt) ----

        [Restores("Core.Actors.IManaged`1", "TryGetManagedValue")]
        public static bool IManaged_TryGetManagedValue<T>(IManaged<T> a_managed, int a_guid, out T a_value) {
            if (a_managed.ManagedSlots == null) {
                a_value = default;
                return false;
            }
            return a_managed.ManagedSlots.TryGetValue(a_guid, out a_value);
        }
    }
}
