using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Couriers;
using Core.Items;
using Core.Managers;
using Core.Recipes;
using Core.Tools.Extensions;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Couriers.CourierOrderDistribution (client storage tracking + outstanding item totals),
    // translated from the native disassembly (GameAssembly 0x180bd9f80..0x180bdec94).
    public static class RestoredCourierDistribution {
        const string T = "Core.Couriers.CourierOrderDistribution";

        [Restores(T, ".ctor")]
        public static void Ctor(CourierOrderDistribution self) {
            CourierOrderDistribution.__f_m_registeredActors(self) = new HashSet<int>();
            CourierOrderDistribution.__f_m_registeredStorage(self) = new HashSet<int>();
            CourierOrderDistribution.__f_m_registeredClients(self) = new Dictionary<int, int>();
            CourierOrderDistribution.__f_m_storageToClientLookup(self) = new Dictionary<int, int>();
            CourierOrderDistribution.__f_m_updated(self) = new HashSet<int>();
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            CourierOrderDistribution.__f_m_storage() = new ActorItemStorage();
            CourierOrderDistribution.__f_s_calcRecipeItemTally() = new ProfilerMarker("CalcRecipeItemTally");
            CourierOrderDistribution.__f_s_calcIdealAmounts() = new ProfilerMarker("Calc Ideal Amounts");
            CourierOrderDistribution.__f_s_calcRealAmounts() = new ProfilerMarker("Calc Real Amounts");
        }

        [Restores(T, "OnGameStart")]
        public static void OnGameStart(CourierOrderDistribution self) =>
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroying));

        [Restores(T, "Reset")]
        public static void Reset(CourierOrderDistribution self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroying));
            using (ThreadSafeListPool<int>.Get(out List<int> clients)) {
                foreach (int clientId in CourierOrderDistribution.__f_m_registeredClients(self).Keys)
                    clients.Add(clientId);
                foreach (int clientId in clients)
                    self.UnregisterClientUpdates(clientId);
                CourierOrderDistribution.__f_m_registeredActors(self).Clear();
                CourierOrderDistribution.__f_m_registeredStorage(self).Clear();
                CourierOrderDistribution.__f_m_registeredClients(self).Clear();
                CourierOrderDistribution.__f_m_updated(self).Clear();
                CourierOrderDistribution.__f_m_storageToClientLookup(self).Clear();
                CourierOrderDistribution.__f_m_storage() = new ActorItemStorage();
            }
        }

        [Restores(T, "EVENT_OnActorDestroying")]
        public static void EVENT_OnActorDestroying(CourierOrderDistribution self, int a_obj) {
            if (CourierOrderDistribution.__f_m_registeredActors(self).Contains(a_obj)) {
                self.UnregisterClientUpdates(a_obj);
                return;
            }
            if (CourierOrderDistribution.__f_m_registeredStorage(self).Contains(a_obj)
                && CourierOrderDistribution.__f_m_storageToClientLookup(self).TryGetValue(a_obj, out int clientId))
                self.UnregisterClientUpdates(clientId);
        }

        [Restores(T, "UpdateCourierClient")]
        public static void UpdateCourierClient(CourierOrderDistribution self, int a_clientId) {
            if (!CourierClientModule.Component.Components.TryGet(a_clientId, out CourierClientModule.Component clientC)) return;
            self.RegisterClientUpdates(a_clientId);
            int storageId = self.GetStorageId(a_clientId);
            if (!CourierOrderDistribution.__f_m_updated(self).Contains(storageId)) return;
            if (!self.CalcRecipeItemTally(ref clientC) || !self.CalcOutstandingItemTotals(ref clientC))
                CourierOrderDistribution.ClearRequests(ref clientC);
            clientC.Commit(true);
            CourierOrderDistribution.__f_m_updated(self).Remove(storageId);
        }

        [Restores(T, "UnregisterClientUpdates")]
        public static void UnregisterClientUpdates(CourierOrderDistribution self, int a_clientId) {
            if (!CourierOrderDistribution.__f_m_registeredClients(self).TryGetValue(a_clientId, out int storageId)) return;
            var events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<InventoryModuleBase<Recipe>.Component>(a_clientId, self.OnClientChanged);
            events.RemoveEventListener<InventoryModuleBase<ItemActorType>.Component>(a_clientId, self.OnClientChanged);
            events.RemoveEventListener<ConstructionActorType.Component>(a_clientId, self.OnClientChanged);
            events.RemoveEventListener<CourierClientModule.Component>(a_clientId, self.OnClientChanged);
            events.RemoveEventListener<StorageModule.Component>(storageId, self.OnStorageChanged);
            CourierOrderDistribution.__f_m_storageToClientLookup(self).Remove(storageId);
            CourierOrderDistribution.__f_m_registeredClients(self).Remove(a_clientId);
            CourierOrderDistribution.__f_m_registeredActors(self).Remove(a_clientId);
            CourierOrderDistribution.__f_m_registeredStorage(self).Remove(storageId);
        }

        [Restores(T, "RegisterClientUpdates")]
        public static void RegisterClientUpdates(CourierOrderDistribution self, int a_clientId) {
            if (CourierOrderDistribution.__f_m_registeredClients(self).ContainsKey(a_clientId)) return;
            int storageId = self.GetStorageId(a_clientId);
            if (storageId <= 0) return;
            var events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.AddEventListener<InventoryModuleBase<Recipe>.Component>(a_clientId, self.OnClientChanged);
            events.AddEventListener<InventoryModuleBase<ItemActorType>.Component>(a_clientId, self.OnClientChanged);
            events.AddEventListener<ConstructionActorType.Component>(a_clientId, self.OnClientChanged);
            events.AddEventListener<CourierClientModule.Component>(a_clientId, self.OnClientChanged);
            events.AddEventListener<StorageModule.Component>(storageId, self.OnStorageChanged);
            CourierOrderDistribution.__f_m_storageToClientLookup(self).Add(storageId, a_clientId);
            CourierOrderDistribution.__f_m_registeredClients(self).Add(a_clientId, storageId);
            CourierOrderDistribution.__f_m_registeredActors(self).Add(a_clientId);
            CourierOrderDistribution.__f_m_registeredStorage(self).Add(storageId);
            // Native inlines OnClientChanged here.
            int updatedStorage = self.GetStorageId(a_clientId);
            if (updatedStorage > 0) CourierOrderDistribution.__f_m_updated(self).Add(updatedStorage);
        }

        [Restores(T, "OnStorageChanged")]
        public static void OnStorageChanged(CourierOrderDistribution self, int a_storageId) =>
            CourierOrderDistribution.__f_m_updated(self).Add(a_storageId);

        [Restores(T, "OnClientChanged")]
        public static void OnClientChanged(CourierOrderDistribution self, int a_clientId) {
            int storageId = self.GetStorageId(a_clientId);
            if (storageId > 0) CourierOrderDistribution.__f_m_updated(self).Add(storageId);
        }

        [Restores(T, "CalcRecipeItemTally")]
        public static bool CalcRecipeItemTally(CourierOrderDistribution self, ref CourierClientModule.Component a_clientC) {
            using (CourierOrderDistribution.__f_s_calcRecipeItemTally().Auto()) {
                if (a_clientC.Requests == null) a_clientC.Requests = new CourierClientModule.Component.ItemRequestInfo();
                List<Dictionary<ItemActorType, int>> recipes = a_clientC.Requests.Recipes;
                recipes.Clear();
                Actor storage = CourierOrderDistribution.GetClientItems(a_clientC.ActorId, recipes);
                if (storage == null) return false;
                a_clientC.Requests.StorageActorId = storage.Id;
                return true;
            }
        }

        [Restores(T, "HasOutstandingOrders")]
        public static bool HasOutstandingOrders(CourierOrderDistribution self) {
            foreach (int clientId in CourierOrderDistribution.__f_m_registeredClients(self).Keys) {
                CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(clientId);
                if (clientC.HasOutstandingOrders()) return true;
            }
            return false;
        }

        static Vector3Int ItemSize(ItemActorType a_item) => ItemSizeModule.__f_m_itemSize(a_item.GetModule<ItemSizeModule>()).m_itemSize;

        // Outstanding totals = what is in transit to the client (and still fits) plus what is still missing from the
        // "ideal" fill of the client storage with whole recipe sets; FilledPercent compares them against the ideal.
        // Storages without area get the plain recipe totals minus what is stored.
        [Restores(T, "CalcOutstandingItemTotals")]
        public static bool CalcOutstandingItemTotals(CourierOrderDistribution self, ref CourierClientModule.Component a_clientC) {
            CourierClientModule.Component.ItemRequestInfo requests = a_clientC.Requests;
            Dictionary<ItemActorType, int> outstanding = requests.OutstandingItemTotals;
            outstanding.Clear();
            List<Dictionary<ItemActorType, int>> recipes = requests.Recipes;
            if (!StorageModule.Component.Components.TryGet(requests.StorageActorId, out StorageModule.Component storageC)) return false;
            ActorItemStorage storedItems = storageC.StoredItems;
            using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> stored)) {
                storageC.GetAllStoredItems(ref stored);
                using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> targets)) {
                    if (storedItems.Area < 1) {
                        foreach (Dictionary<ItemActorType, int> recipe in recipes) {
                            foreach (KeyValuePair<ItemActorType, int> kv in recipe) {
                                DictionaryExtensions.AddTally(outstanding, kv.Key, kv.Value);
                                DictionaryExtensions.AddTally(targets, kv.Key, kv.Value);
                            }
                        }
                        if (stored.Count > 0) {
                            foreach (KeyValuePair<ItemActorType, int> kv in stored)
                                DictionaryExtensions.RemoveTally(outstanding, kv.Key, kv.Value);
                        }
                    } else {
                        using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> ideal)) {
                            ActorItemStorage scratch;
                            bool addedRecipe = true;
                            using (CourierOrderDistribution.__f_s_calcIdealAmounts().Auto()) {
                                scratch = CourierOrderDistribution.__f_m_storage();
                                storedItems.Clone(scratch, true);
                                int nextData = 0;
                                while (addedRecipe) {
                                    addedRecipe = false;
                                    foreach (Dictionary<ItemActorType, int> recipe in recipes) {
                                        using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> added)) {
                                            bool fits = true;
                                            foreach (KeyValuePair<ItemActorType, int> kv in recipe) {
                                                Vector3Int size = ItemSize(kv.Key);
                                                for (int i = 0; i < kv.Value; i++) {
                                                    if (!CourierOrderDistribution.__f_m_storage().TryAdd(size, nextData)) {
                                                        fits = false;
                                                        break;
                                                    }
                                                    DictionaryExtensions.AddTally(ideal, kv.Key, 1);
                                                    nextData++;
                                                    DictionaryExtensions.AddTally(added, kv.Key, 1);
                                                }
                                                if (!fits) break;
                                            }
                                            if (fits) {
                                                addedRecipe = true;
                                            } else {
                                                // Roll back the partially added recipe.
                                                foreach (KeyValuePair<ItemActorType, int> kv in added) {
                                                    DictionaryExtensions.RemoveTally(ideal, kv.Key, kv.Value);
                                                    for (int i = 0; i < kv.Value; i++) {
                                                        nextData--;
                                                        CourierOrderDistribution.__f_m_storage().Remove(nextData);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            foreach (KeyValuePair<ItemActorType, int> kv in ideal) targets[kv.Key] = kv.Value;
                            using (CourierOrderDistribution.__f_s_calcRealAmounts().Auto()) {
                                storedItems.Clone(CourierOrderDistribution.__f_m_storage(), false);
                                if (a_clientC.ActiveOrders != null) {
                                    foreach (CourierOrder order in a_clientC.ActiveOrders) {
                                        if (order.ItemsToCollect == null || order.CourierId <= 0) continue;
                                        using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> carried)) {
                                            if (StorageModule.Component.Components.TryGet(order.CourierId, out StorageModule.Component courierStorageC))
                                                courierStorageC.GetAllStoredItems(ref carried);
                                            if (VehicleDriverModule.Component.Components.TryGet(order.CourierId, out VehicleDriverModule.Component driverC)
                                                && driverC.ReservedVehicleId > 0
                                                && StorageModule.Component.Components.TryGetInChildren(driverC.ReservedVehicleId, out StorageModule.Component vehicleStorageC, out int _))
                                                vehicleStorageC.GetAllStoredItems(ref carried);
                                            foreach (KeyValuePair<ItemActorType, int> kv in carried) {
                                                Vector3Int size = ItemSize(kv.Key);
                                                for (int i = 0; i < kv.Value; i++) {
                                                    if (!CourierOrderDistribution.__f_m_storage().TryAdd(size, 0)) break;
                                                    DictionaryExtensions.AddTally(outstanding, kv.Key, 1);
                                                    DictionaryExtensions.RemoveTally(ideal, kv.Key, 1);
                                                }
                                            }
                                        }
                                    }
                                }
                                if (stored.Count > 0) {
                                    foreach (KeyValuePair<ItemActorType, int> kv in stored)
                                        DictionaryExtensions.RemoveTally(ideal, kv.Key, kv.Value);
                                }
                                foreach (KeyValuePair<ItemActorType, int> kv in ideal) {
                                    Vector3Int size = ItemSize(kv.Key);
                                    for (int i = 0; i < kv.Value; i++) {
                                        if (!CourierOrderDistribution.__f_m_storage().TryAdd(size, 0)) break;
                                        DictionaryExtensions.AddTally(outstanding, kv.Key, 1);
                                    }
                                }
                            }
                        }
                    }
                    int targetCount = targets.Count;
                    float filled = 0f;
                    if (targetCount > 0) {
                        foreach (KeyValuePair<ItemActorType, int> kv in targets) {
                            float part = 1f;
                            if (outstanding.TryGetValue(kv.Key, out int missing)) {
                                if (kv.Value < 1) {
                                    part = 0f;
                                } else {
                                    float ratio = (float)missing / kv.Value;
                                    if (ratio < 0f) part = 1f;
                                    else if (ratio > 1f) part = 0f;
                                    else part = 1f - ratio;
                                }
                            }
                            filled += part / targetCount;
                        }
                    }
                    requests.FilledPercent = filled;
                }
            }
            return true;
        }

        [Restores(T, "ClearRequests")]
        public static bool ClearRequests(ref CourierClientModule.Component a_clientC) {
            if (a_clientC.Requests == null) return false;
            bool changed = false;
            if (a_clientC.Requests.OutstandingItemTotals != null && a_clientC.Requests.OutstandingItemTotals.Count > 0) {
                a_clientC.Requests.OutstandingItemTotals.Clear();
                changed = true;
            }
            if (a_clientC.Requests.Recipes != null && a_clientC.Requests.Recipes.Count > 0) {
                a_clientC.Requests.Recipes.Clear();
                changed = true;
            }
            return changed;
        }

        [Restores(T, "GetStorageId")]
        public static int GetStorageId(CourierOrderDistribution self, int a_clientId) {
            if (InventoryModuleBase<Recipe>.Components.TryGet(a_clientId, out InventoryModuleBase<Recipe>.Component recipeC))
                return recipeC.UpdateInputStorageActorId();
            if (InventoryModuleBase<ItemActorType>.Components.TryGet(a_clientId, out InventoryModuleBase<ItemActorType>.Component itemC))
                return itemC.UpdateInputStorageActorId();
            int storageId = 0;
            if (ConstructionActorType.Component.Components.TryGet(a_clientId, out ConstructionActorType.Component constructionC)
                && constructionC.State == ConstructionActorType.Component.EState.CollectResources)
                StorageModule.Component.Components.TryGetInChildren(a_clientId, out StorageModule.Component _, out storageId);
            return storageId;
        }

        [Restores(T, "GetClientItems")]
        public static Actor GetClientItems(int a_actorId, List<Dictionary<ItemActorType, int>> a_items) {
            Actor storage = null;
            bool hasRecipe = InventoryModuleBase<Recipe>.Components.TryGet(a_actorId, out InventoryModuleBase<Recipe>.Component recipeC);
            bool hasItem = InventoryModuleBase<ItemActorType>.Components.TryGet(a_actorId, out InventoryModuleBase<ItemActorType>.Component itemC);
            bool hasConstruction = ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component constructionC);
            if (hasRecipe) {
                storage = recipeC.GetInputStorage();
                CourierOrderDistribution.GetItems(recipeC, a_items);
            } else if (hasItem) {
                storage = itemC.GetInputStorage();
                CourierOrderDistribution.GetItems(itemC, a_items);
            } else if (hasConstruction && constructionC.State == ConstructionActorType.Component.EState.CollectResources) {
                StorageModule.Component.Components.TryGetInChildren(a_actorId, out StorageModule.Component _, out int storageId);
                SingletonManager<ActorManager>.Instance.TryGetActor(storageId, out storage);
                // Native inlines GetItems(ConstructionActorType.Component, ...) here.
                CourierOrderDistribution.GetItems(constructionC, a_items);
            }
            return storage;
        }

        [Restores(T, "GetItems")]
        public static void GetItems(ConstructionActorType.Component a_constructionComponent, List<Dictionary<ItemActorType, int>> a_items) {
            var items = new Dictionary<ItemActorType, int>();
            a_items.Add(items);
            Recipe.Ingredient[] cost = a_constructionComponent.ConstructionCost;
            for (int i = 0; i < cost.Length; i++)
                DictionaryExtensions.AddTally(items, cost[i].Item, cost[i].Quantity);
        }

        [Restores(T, "GetItems")]
        public static void GetItems(InventoryModuleBase<Recipe>.Component a_recipeComponent, List<Dictionary<ItemActorType, int>> a_items) {
            foreach (KeyValuePair<int, Recipe> slot in InventoryModuleBase<Recipe>.Component.__f_m_slots(ref a_recipeComponent)) {
                if (!a_recipeComponent.IsSlotManaged(slot.Key)) continue;
                var items = new Dictionary<ItemActorType, int>();
                a_items.Add(items);
                Recipe.Ingredient[] inputs = slot.Value.m_inputs;
                for (int i = 0; i < inputs.Length; i++)
                    DictionaryExtensions.AddTally(items, inputs[i].Item, inputs[i].Quantity);
            }
        }

        [Restores(T, "GetItems")]
        public static void GetItems(InventoryModuleBase<ItemActorType>.Component a_itemComponent, List<Dictionary<ItemActorType, int>> a_items) {
            foreach (KeyValuePair<int, ItemActorType> slot in InventoryModuleBase<ItemActorType>.Component.__f_m_slots(ref a_itemComponent)) {
                if (!a_itemComponent.IsSlotManaged(slot.Key)) continue;
                var items = new Dictionary<ItemActorType, int>();
                a_items.Add(items);
                DictionaryExtensions.AddTally(items, slot.Value, 1);
            }
        }
    }
}
