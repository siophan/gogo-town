using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Managers;
using Core.Recipes;
namespace GGT.Recovery.States {
    // Inventory discovery only, preserving native callbacks and clothing-output exclusion.
    public static class RestoredRecipeDiscoveryCodex {
        const string R = "Core.GameData.Data.GameData_Inventory_Recipes";
        [Restores(R,"Discover")]
        public static void Discover(Recipe[] a_recipes, bool a_silent) {
            if (a_recipes == null || a_recipes.Length == 0) return;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes inventory)) return;
            foreach (var recipe in a_recipes) {
                if (inventory.IsDiscovered(recipe)) continue;
                inventory.AddNonSerialized(recipe,-1);
                if (!a_silent) inventory.TriggerDiscovery(-1,recipe);
            }
        }
        [Restores(R,"OnItemDiscoveredInternal")]
        public static void OnItemDiscovered(GameData_Inventory_Recipes self, int a_discoveredBy, Recipe a_recipe, bool a_silent) =>
            GameData_Inventory_Recipes.DiscoverAssociatedInputs(a_discoveredBy,a_recipe,a_silent,false);
        [Restores(R,"DiscoverAssociatedInputs")]
        public static void DiscoverAssociatedInputs(int a_discoveredBy, Recipe a_recipe, bool a_silent, bool a_forceClothing) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_GenericCollection inventory)) return;
            if (!a_forceClothing && a_recipe.m_output is ClothingItemActorType) return;
            foreach (var input in a_recipe.m_inputs) inventory.AddEntry(a_discoveredBy,input.Item,a_silent);
        }
        [Restores("Core.GameData.Data.GameData_Inventory`1","TriggerDiscovery")]
        public static void TriggerDiscovery<T>(GameData_Inventory<T> self, int a_discoveredBy, T a_object) where T:ScriptableObjectWithGUID {
            self.OnDiscovered?.Invoke(a_object);
            if (a_object is IDiscoverable discoverable) {
                discoverable.OnDiscovered(a_discoveredBy);
                GameEvent_SOAction.Trigger("DISCOVERED",a_discoveredBy,1,a_object);
            }
        }
    }
}
