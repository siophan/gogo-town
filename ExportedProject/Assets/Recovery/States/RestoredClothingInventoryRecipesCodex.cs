using System.Collections.Generic;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Items;
using Core.Managers;
using Core.Recipes;
using Core.Utils;
namespace GGT.Recovery.States {
    // Native Clothing inventory hooks only: no production/action workflow is synthesized.
    public static class RestoredClothingInventoryRecipesCodex {
        const string C = "Core.GameData.Data.GameData_Inventory_Clothing";
        [Restores(C,"PostInitInternal")]
        public static void PostInitInternal(GameData_Inventory_Clothing self) {
            using (ThreadSafeCollectionPool<List<ItemTemplateClothing>,ItemTemplateClothing>.Get(out var entries)) {
                self.GetEntries(ref entries);
                foreach (var item in entries) self.TryAddRecipe(item);
            }
        }
        [Restores(C,"OnItemDiscoveredInternal")]
        public static void OnItemDiscoveredInternal(GameData_Inventory_Clothing self, int a_discoveredBy, ItemTemplateClothing a_object, bool a_silent) => self.TryAddRecipe(a_object);
        [Restores(C,"TryAddRecipe")]
        public static void TryAddRecipe(GameData_Inventory_Clothing self, ItemTemplateClothing a_object) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes inventory)) {
                var recipe = RecipeHelper.GetRecipeThatProduces(a_object);
                if (recipe) inventory.AddNonSerialized(recipe, -1);
            }
        }
        [Restores("Core.Recipes.RecipeHelper","GetRecipeThatProduces")]
        public static Recipe GetRecipeThatProduces(ItemTemplateClothing a_output) {
            using (ThreadSafeCollectionPool<List<Recipe>,Recipe>.Get(out var recipes)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref recipes);
                foreach (var recipe in recipes)
                    if (recipe.m_output is ClothingItemActorType clothing && clothing.Template == a_output) return recipe;
                return null;
            }
        }
    }
}
