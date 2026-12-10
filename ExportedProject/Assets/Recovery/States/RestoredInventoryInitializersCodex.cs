using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Common;
using Core.GameData.Data;
using Core.Items;
using Core.Phone;
using Core.Props;
using Core.Recipes;
using Core.Sandbox;
using Core.Seeds;
using Core.Utils;
using GameDataBase = Core.GameData.GameData;
namespace GGT.Recovery.States {
    public static class RestoredInventoryInitializersCodex {
        const string S = "Core.GameData.Data.GameData_Inventory_SeedType";
        const string P = "Core.GameData.Data.GameData_Inventory_Props";
        const string R = "Core.GameData.Data.GameData_Inventory_Recipes";
        const string A = "Core.GameData.Data.GameData_Inventory_Apps";
        const string G = "Core.GameData.Data.GameData_Inventory`1";
        [Restores(S,"GetStartingData")]
        public static GameDataBase.IStartingData SeedStartingData() => default(GameData_Inventory_SeedType.StartingData);
        [Restores(P,"GetStartingData")]
        public static GameDataBase.IStartingData PropsStartingData() => default(GameData_Inventory_Props.StartingData);
        [Restores(R,"GetStartingData")]
        public static GameDataBase.IStartingData RecipesStartingData() => default(GameData_Inventory_Recipes.StartingData);
        [Restores(A,"GetStartingData")]
        public static GameDataBase.IStartingData AppsStartingData() => default(GameData_Inventory_Apps.StartingData);
        [Restores(P,"GetStartingInventory")]
        public static PropTallyCollection PropsStartingInventory(GameDataBase.IStartingData a_data) => a_data is GameData_Inventory_Props.StartingData data ? data.StartingInventory : null;
        [Restores(S,".ctor")]
        public static void SeedConstruct(GameData_Inventory_SeedType self) => GameData_Inventory_SeedType.__f_m_identified(self) = new List<UID>();
        [Restores(A,".ctor")]
        public static void AppsConstruct(GameData_Inventory_Apps self) => GameData_Inventory_Apps.__f_m_startingData(self) = new List<PhoneAppDef>();
        static bool UnlockNonNull<T>(T item) where T:class {
            if ((object)item == null) throw new NullReferenceException();
            return true;
        }
        [Restores(S,"InitStartingDataInternal")]
        public static void SeedInitStarting(GameData_Inventory_SeedType self, bool a_isNewGame, GameDataBase.IStartingData a_data) {
            if (SandboxModeHelper.IsSandboxMode) { self.UnlockAll(UnlockNonNull); return; }
            if (!(a_data is GameData_Inventory_SeedType.StartingData data)) return;
            GameData_Inventory_SeedType.__f_m_seedKeeper(self) = data.SeedKeeperActor;
            foreach (var item in data.InitialDiscoveries) {
                if (data.StartingQuantity > 0) self.AddNonSerialized(item, data.StartingQuantity);
                else self.AddEntry(-1, item, true);
            }
        }
        [Restores(P,"InitStartingDataInternal")]
        public static void PropsInitStarting(GameData_Inventory_Props self, bool a_isNewGame, GameDataBase.IStartingData a_data) {
            if (!(a_data is GameData_Inventory_Props.StartingData data)) return;
            if (data.Blocked != null) foreach (var item in data.Blocked) GameData_Inventory<PropActorType>.__f_m_blocked(self).Add(item);
            foreach (var item in data.StartingInventory.m_data) {
                if (item.Quantity == -1) self.SetInfinite(-1,item.Item,true);
                else self.AddNonSerialized(item.Item,item.Quantity);
            }
            if (SandboxModeHelper.IsSandboxMode) self.UnlockAll(item => {
                foreach (var starting in data.StartingInventory.m_data) if (starting.Item == item) return false;
                return item.m_appearsInInventory && !item.m_isHiddenContent;
            });
        }
        [Restores(R,"InitStartingDataInternal")]
        public static void RecipesInitStarting(GameData_Inventory_Recipes self, bool a_isNewGame, GameDataBase.IStartingData a_data) {
            if (SandboxModeHelper.IsSandboxMode) { self.UnlockAll(UnlockNonNull); return; }
            if (!(a_data is GameData_Inventory_Recipes.StartingData data)) return;
            foreach (var item in data.InitialDiscoveries) self.AddNonSerializedStartingValue(item,-1);
        }
        [Restores(A,"InitStartingDataInternal")]
        public static void AppsInitStarting(GameData_Inventory_Apps self, bool a_isNewGame, GameDataBase.IStartingData a_data) {
            if (!(a_data is GameData_Inventory_Apps.StartingData data)) return;
            foreach (var item in data.StartingInventory) GameData_Inventory_Apps.__f_m_startingData(self).Add(item);
        }
        [Restores(S,"PostInitInternal")]
        public static void SeedPostInit(GameData_Inventory_SeedType self) {
            using (ThreadSafeCollectionPool<List<SeedType>,SeedType>.Get(out var entries)) {
                self.GetEntries(ref entries);
                foreach (var item in entries) GameData_Inventory_Recipes.Discover(item.UnlockRecipesOnDiscovery,true);
            }
        }
        [Restores(R,"PostInitInternal")]
        public static void RecipePostInit(GameData_Inventory_Recipes self) {
            using (ThreadSafeCollectionPool<List<Recipe>,Recipe>.Get(out var entries)) {
                self.GetEntries(ref entries);
                foreach (var item in entries) GameData_Inventory_Recipes.DiscoverAssociatedInputs(-1,item,true,false);
            }
        }
        [Restores("Core.GameData.Data.GameData_Inventory_Clothing","InitializeNewPlayer")]
        public static void ClothingInitializeNewPlayer(GameData_Inventory_Clothing self, int a_actorId) {
            using (ThreadSafeCollectionPool<List<ItemTemplateClothing>,ItemTemplateClothing>.Get(out var entries)) {
                self.GetEntries(ref entries);
                foreach (var item in entries) self.MarkAsSeen(a_actorId,item);
            }
        }
        [Restores(G,"AddEntry")]
        public static void AddEntry<T>(GameData_Inventory<T> self, int a_playerId, T a_object, bool a_silent) where T:ScriptableObjectWithGUID {
            if (GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object)) return;
            if (!self.TryCreateEntry(a_object,out var entry)) return;
            self.DiscoverInternal(a_playerId,a_object,a_silent);
            self.NetworkWrite_Common_SOEvent(GameData_Inventory<T>.ENetworkEvent.OnCreated,a_playerId,a_object,a_silent);
        }
        [Restores(G,"SetInfinite")]
        public static void SetInfinite<T>(GameData_Inventory<T> self, int a_playerId, T a_object, bool a_silent) where T:ScriptableObjectWithGUID {
            if (GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object)) return;
            bool created = self.TryCreateEntry(a_object,out var entry);
            entry.NonSerializedCapacity = -1;
            GameData_Inventory<T>.__f_m_entries(self)[a_object.GUID] = entry;
            self.NetworkWrite_Common_SOEvent(GameData_Inventory<T>.ENetworkEvent.OnInfinite,a_playerId,a_object,a_silent);
            if (created) self.DiscoverInternal(a_playerId,a_object,a_silent);
        }
    }
}
