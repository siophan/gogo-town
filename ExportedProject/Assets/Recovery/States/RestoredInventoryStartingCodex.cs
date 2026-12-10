using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Items;
using Core.Managers;
using Core.Sandbox;
using Core.Utils;
using GameDataBase = Core.GameData.GameData;
namespace GGT.Recovery.States {
    // Real starting-data inventory path; UI ownership filters remain untouched.
    public static class RestoredInventoryStartingCodex {
        const string G = "Core.GameData.Data.GameData_Inventory`1";
        const string C = "Core.GameData.Data.GameData_Inventory_Clothing";
        [Restores(C,"GetStartingData")]
        public static GameDataBase.IStartingData ClothingGetStartingData() => default(GameData_Inventory_Clothing.StartingData);
        [Restores(C,"GetStartingInventory")]
        public static ItemTemplateClothing[] ClothingGetStartingInventory(GameDataBase.IStartingData a_data) =>
            a_data is GameData_Inventory_Clothing.StartingData data ? data.InitialDiscoveries : null;
        [Restores(C,"InitStartingDataInternal")]
        public static void ClothingInitStartingData(GameData_Inventory_Clothing self, bool a_isNewGame, GameDataBase.IStartingData a_data) {
            if (SandboxModeHelper.IsSandboxMode) { self.UnlockAll(UnlockClothing); return; }
            if (!(a_data is GameData_Inventory_Clothing.StartingData data)) return;
            foreach (var item in data.InitialDiscoveries) self.AddNonSerializedStartingValue(item, -1);
        }
        static bool UnlockClothing(ItemTemplateClothing item) {
            // Native <>c.b__2_0 returns true after a CLR-null guard.
            if ((object)item == null) throw new NullReferenceException();
            return true;
        }
        [Restores(G,"AddNonSerializedStartingValue")]
        public static void AddNonSerializedStartingValue<T>(GameData_Inventory<T> self, T a_object, int a_quantity) where T:ScriptableObjectWithGUID {
            if (GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object)) return;
            bool created = self.TryCreateEntry(a_object, out var entry);
            entry.NonSerializedCapacity = a_quantity;
            GameData_Inventory<T>.__f_m_entries(self)[a_object.GUID] = entry;
            if (created) self.DiscoverInternal(-1, a_object, true);
        }
        [Restores(G,"DiscoverInternal")]
        public static void DiscoverInternal<T>(GameData_Inventory<T> self, int a_discoveredBy, T a_object, bool a_silent) where T:ScriptableObjectWithGUID {
            if (!a_silent) self.OnDiscovered?.Invoke(a_object);
            if (a_object is IDiscoverable discoverable) {
                // These original entry points retain their own restoration/integration status;
                // silent starting grants suppress callback/event, but not discovery interface hooks.
                IDiscoverable.TryAchievement(discoverable);
                discoverable.OnDiscovered(a_discoveredBy);
                if (!a_silent) GameEvent_SOAction.Trigger("DISCOVERED", a_discoveredBy, 1, a_object);
            }
            self.OnItemDiscoveredInternal(a_discoveredBy, a_object, a_silent);
        }
        [Restores(G,"UnlockAll")]
        public static void UnlockAll<T>(GameData_Inventory<T> self, GameData_Inventory<T>.ShouldUnlock a_shouldUnlockDelegate) where T:ScriptableObjectWithGUID {
            using (ThreadSafeCollectionPool<List<T>,T>.Get(out var all)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref all);
                foreach (var item in all) if (a_shouldUnlockDelegate(item)) self.AddNonSerializedStartingValue(item, -1);
            }
        }
    }
}
