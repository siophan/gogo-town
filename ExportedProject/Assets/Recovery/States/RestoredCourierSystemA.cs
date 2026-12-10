using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Couriers;
using Core.Data;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.InputOutput;
using Core.Items;
using Core.Managers;
using Core.Sim;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Couriers.CourierSystem, part A: lifecycle, tick, client processing, courier state machine, collection.
    // Translated from the native disassembly (GameAssembly 0x180bdeca0..0x180be3e40, 0x180be7320, 0x180be7650..).
    public static class RestoredCourierSystemA {
        const string T = "Core.Couriers.CourierSystem";

        static CourierSystem.IData Data(CourierSystem self) => SimSystem<CourierSystem.IData>.__f_m_instanceData(self);

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(CourierSystem self) {
            // base("Courier System"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Courier System";
            self.ProfileMarker = new ProfilerMarker("Courier System System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            CourierSystem.__f_s_processClient() = new ProfilerMarker("ProcessClient");
            CourierSystem.__f_s_processCourier() = new ProfilerMarker("ProcessCourier");
            CourierSystem.__f_s_storageScratch() = new ActorItemStorage();
            CourierSystem.__f_s_storageVehicleScratch() = new ActorItemStorage();
            CourierSystem.__f_s_itemToStorageLocationsCache() = new Dictionary<ItemActorType, List<int>>();
        }

        // Native inlines CourierOrderDistribution.OnGameStart and does not call base.OnGameStartInternal.
        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(CourierSystem self, bool a_isNewGame) {
            if (Singleton<CourierOrderDistribution>.Instance != null)
                Singleton<CourierOrderDistribution>.Instance.OnGameStart();
        }

        // ---------------- tick ----------------

        [Restores(T, "TickInternal")]
        public static void TickInternal(CourierSystem self) {
            Data(self).ClientCache.Clear();
            CourierClientModule.Component.Components.GetActors(Data(self).ClientCache);
            ((SimSystem)self).Data.ActorCache.Clear();
            CourierComponent.Components.GetActors(((SimSystem)self).Data.ActorCache);
            self.ProcessClients(Data(self).ClientCache);
            self.ProcessCouriers(((SimSystem)self).Data.ActorCache);
        }

        [Restores(T, "ProcessClients")]
        public static void ProcessClients(CourierSystem self, List<int> a_actorCache) {
            foreach (int clientId in a_actorCache) {
                using (CourierSystem.__f_s_processClient().Auto())
                    self.ProcessClient(clientId);
            }
        }

        [Restores(T, "GetDefaultPriority")]
        public static int GetDefaultPriority(CourierSystem self, ref CourierClientModule.Component a_clientC) =>
            SingletonManager<ActorManager>.Instance.GetActorType(a_clientC.ActorId) is ConstructionActorType ? 2 : 0;

        // Requests are clamped to the client's outstanding totals; an order with nothing left is closed.
        [Restores(T, "UpdateActiveOrders")]
        public static void UpdateActiveOrders(CourierSystem self, ref CourierClientModule.Component a_clientC) {
            if (a_clientC.ActiveOrders == null) return;
            for (int i = a_clientC.ActiveOrders.Count - 1; i >= 0; i--) {
                CourierOrder order = a_clientC.ActiveOrders[i];
                using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> remaining)) {
                    int total = 0;
                    foreach (KeyValuePair<ItemActorType, int> kv in order.ItemsToCollect) {
                        int amount = kv.Value;
                        if (a_clientC.Requests != null && a_clientC.Requests.OutstandingItemTotals != null) {
                            if (!a_clientC.Requests.OutstandingItemTotals.TryGetValue(kv.Key, out amount)) amount = 0;
                        }
                        amount = Math.Min(amount, kv.Value);
                        if (amount < 0) amount = 0;
                        remaining.Add(kv.Key, amount);
                        total += amount;
                    }
                    if (total > 0) {
                        foreach (KeyValuePair<ItemActorType, int> kv in remaining) {
                            if (kv.Value > 0) order.ItemsToCollect[kv.Key] = kv.Value;
                            else order.ItemsToCollect.Remove(kv.Key);
                        }
                    } else {
                        CourierClientModule.Component.CloseOrder(order.ClientId, order.CourierId);
                    }
                }
            }
        }

        // Native inlines AreOrdersDisabled and GetDefaultPriority; the client copy is committed only when
        // ClearRequests changed it or the default priority changed.
        [Restores(T, "ProcessClient")]
        public static void ProcessClient(CourierSystem self, int a_actorId) {
            CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(a_actorId);
            bool changed;
            if (!clientC.DisableOrders && clientC.ManagedPriority != CourierClientModule.EManagedPriority.Disabled) {
                Singleton<CourierOrderDistribution>.Instance.UpdateCourierClient(a_actorId);
                self.UpdateActiveOrders(ref clientC);
                int previous = clientC.DefaultPriority;
                clientC.DefaultPriority = SingletonManager<ActorManager>.Instance.GetActorType(clientC.ActorId) is ConstructionActorType ? 2 : 0;
                changed = previous != clientC.DefaultPriority;
            } else {
                changed = CourierOrderDistribution.ClearRequests(ref clientC);
            }
            if (changed) clientC.Commit(true);
        }

        static bool HasNoRequests(ref CourierClientModule.Component a_clientC) {
            if (a_clientC.DisableOrders || a_clientC.ManagedPriority == CourierClientModule.EManagedPriority.Disabled) return true;
            if (a_clientC.Requests == null || a_clientC.Requests.OutstandingItemTotals == null) return true;
            return a_clientC.Requests.OutstandingItemTotals.Count == 0;
        }

        // Clients with requests first, then higher priority, then lower filled percent, then older order time.
        [Restores(T, "ClientSort")]
        public static int ClientSort(int a_clientIdA, int a_clientIdB) {
            CourierClientModule.Component clientA = CourierClientModule.Component.Components.Get(a_clientIdA);
            CourierClientModule.Component clientB = CourierClientModule.Component.Components.Get(a_clientIdB);
            bool noneA = HasNoRequests(ref clientA);
            bool noneB = HasNoRequests(ref clientB);
            if (noneA != noneB) return noneB ? -1 : 1;
            if (noneA) return 0;
            int priority = clientB.Priority.CompareTo(clientA.Priority);
            if (priority != 0) return priority;
            int filled = clientA.Requests.FilledPercent.CompareTo(clientB.Requests.FilledPercent);
            if (filled != 0) return filled;
            return clientA.LastOrderTime.CompareTo(clientB.LastOrderTime);
        }

        // Only the idle courier with the oldest failed idle check looks for a new order this tick.
        // Native inlines ProcessCourier in the second loop.
        [Restores(T, "ProcessCouriers")]
        public static void ProcessCouriers(CourierSystem self, List<int> a_actorCache) {
            using (CourierSystem.__f_s_processCourier().Auto()) {
                int idleCourier = 0;
                int oldestFrame = int.MaxValue;
                foreach (int courierId in a_actorCache) {
                    if (ActorStateModule.Component.Is(courierId, ActorStateModule.EState.Sleeping, false)) continue;
                    CourierComponent courierC = CourierComponent.Components.Get(courierId);
                    if (courierC.State != CourierComponent.EState.Idle) continue;
                    if (courierC.LastFailedIdleCheckFrame < oldestFrame) {
                        idleCourier = courierId;
                        oldestFrame = courierC.LastFailedIdleCheckFrame;
                    }
                }
                if (idleCourier > 0) {
                    CourierComponent idleC = CourierComponent.Components.Get(idleCourier);
                    idleC.LastFailedIdleCheckFrame = SimThreadSafeVars.FrameCount;
                    CourierComponent.Components.Commit(idleC, true);
                }
                foreach (int courierId in a_actorCache)
                    self.ProcessCourier(courierId, courierId == idleCourier);
                CourierSystem.ClearItemToStorageLocationCache();
            }
        }

        [Restores(T, "ProcessCourier")]
        public static void ProcessCourier(CourierSystem self, int a_courierId, bool a_processIdle) {
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            if (ActorStateModule.Component.Is(a_courierId, ActorStateModule.EState.Sleeping, false)) return;
            switch (courierC.State) {
                case CourierComponent.EState.Idle:
                    if (a_processIdle) self.FindOrderForCourier(a_courierId);
                    break;
                case CourierComponent.EState.Collecting:
                    if (!self.CancelIfClientDestroyed(a_courierId)) self.TryCollect(a_courierId);
                    break;
                case CourierComponent.EState.Delivering:
                    if (!self.CancelIfClientDestroyed(a_courierId)) self.TryDeliver(a_courierId);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(T, "CancelIfClientDestroyed")]
        public static bool CancelIfClientDestroyed(CourierSystem self, int a_courierId) {
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            int clientId = courierC.ActiveOrderClient;
            if (SingletonManager<ActorManager>.Instance.HasActor(clientId, true)) {
                if (clientId <= 0) return false;
                if (CourierClientModule.Component.Components.TryGet(clientId, out CourierClientModule.Component clientC)
                    && clientC.HasOrderForCourier(a_courierId))
                    return false;
            }
            CourierClientModule.Component.CloseOrder(clientId, a_courierId);
            return true;
        }

        [Restores(T, "IsWorking")]
        public static bool IsWorking(CourierSystem self, int a_actorId) => LogicComponent.Components.HasInChildren(a_actorId);

        // ---------------- collecting ----------------

        // Native ignores the GlobalVariableManager.TryGet result.
        [Restores(T, "TryCollect")]
        public static void TryCollect(CourierSystem self, int a_actorId) {
            if (self.IsWorking(a_actorId)) return;
            CourierComponent courierC = CourierComponent.Components.Get(a_actorId);
            if (!SingletonManager<ActorManager>.Instance.HasActor(courierC.ActiveOrderClient, true)) {
                courierC.CloseOrder();
                CourierComponent.Components.Commit(courierC, true);
                return;
            }
            using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> remaining)) {
                if (CourierSystem.GetRemainingItemsToCollect(a_actorId, false, remaining) == 0) {
                    if (!courierC.HasStoredItemsToDeliver(true)) courierC.CloseOrder();
                    else courierC.State = CourierComponent.EState.Delivering;
                    CourierComponent.Components.Commit(courierC, true);
                    return;
                }
                using (ThreadSafeDictionaryPool<ItemActorType, List<int>>.Get(out Dictionary<ItemActorType, List<int>> locations)) {
                    if (CourierSystem.LocateCollectionSources(a_actorId, remaining, locations, null, false)) {
                        self.GetClosest(a_actorId, locations, out ItemActorType _, out int storageId);
                        GlobalVariableManager.TryGet(out GlobalVars_Logic vars);
                        LogicComponent collectLogic = new LogicComponent(0, storageId, a_actorId, vars.Courier_Collect);
                        LogicSystem.Execute(storageId, a_actorId, collectLogic);
                        return;
                    }
                    VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_actorId);
                    RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(a_actorId);
                    int vehicleId = driverC.ReservedVehicleId;
                    if (vehicleId > 0 && !routingC.LastPathToVehicleFailed) {
                        StorageModule.Component.Components.TryGetInChildren(vehicleId, out StorageModule.Component vehicleStorageC, out int _);
                        if (CourierSystem.CanTransferOrderItemsFromBackpackToVehicle(a_actorId, ref vehicleStorageC)) {
                            GlobalVariableManager.TryGet(out GlobalVars_Logic vars);
                            LogicComponent deliverLogic = new LogicComponent(0, vehicleId, a_actorId, vars.Courier_Deliver);
                            LogicSystem.Execute(vehicleStorageC.ActorId, a_actorId, deliverLogic);
                            return;
                        }
                    }
                    if (!courierC.HasStoredItemsToDeliver(true)) courierC.CloseOrder();
                    else courierC.State = CourierComponent.EState.Delivering;
                    CourierComponent.Components.Commit(courierC, true);
                }
            }
        }

        [Restores(T, "CanTransferOrderItemsFromBackpackToVehicle")]
        public static bool CanTransferOrderItemsFromBackpackToVehicle(int a_courierId, ref StorageModule.Component a_vehicleStorageC) {
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            foreach (KeyValuePair<ItemActorType, int> kv in courierC.GetOrder().ItemsToCollect) {
                if (StorageModule.Component.GetStoredQuantity(a_courierId, kv.Key) == 0) continue;
                if (a_vehicleStorageC.CanAdd(kv.Key, out StorageModule.Component.EAddStatus _, true)) return true;
            }
            return false;
        }

        // The order's requested items minus what the courier (and, unless ignored, its reserved vehicle) already carries.
        [Restores(T, "GetRemainingItemsToCollect")]
        public static int GetRemainingItemsToCollect(int a_courierId, bool a_ignoreVehicleStorage, Dictionary<ItemActorType, int> a_results) {
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            int clientId = courierC.ActiveOrderClient;
            if (!CourierClientModule.Component.Components.TryGet(clientId, out CourierClientModule.Component clientC)) return 0;
            Singleton<CourierOrderDistribution>.Instance.UpdateCourierClient(clientId);
            if (clientC.Requests != null && DictionaryExtensions.TallyTotal(clientC.Requests.OutstandingItemTotals, true) == 0) return 0;
            CourierOrder order = clientC.GetOrderForCourier(a_courierId);
            foreach (KeyValuePair<ItemActorType, int> kv in order.ItemsToCollect)
                DictionaryExtensions.AddTally(a_results, kv.Key, kv.Value);
            if (DictionaryExtensions.TallyTotal(a_results, true) <= 0) return 0;
            StorageModule.Component storageC = StorageModule.Component.Components.Get(a_courierId);
            RemoveCarried(storageC.StoredItems, a_results);
            if (!a_ignoreVehicleStorage) {
                VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_courierId);
                int vehicleId = driverC.ReservedVehicleId;
                if (vehicleId > 0) {
                    RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(a_courierId);
                    if (!routingC.LastPathToVehicleFailed) {
                        StorageModule.Component.Components.TryGetInChildren(vehicleId, out StorageModule.Component vehicleStorageC, out int _);
                        if (vehicleStorageC.StoredItems != null) RemoveCarried(vehicleStorageC.StoredItems, a_results);
                    }
                }
            }
            return DictionaryExtensions.TallyTotal(a_results, true);
        }

        // Inlined twice in GetRemainingItemsToCollect (the actor lookup is ActorManager's m_actors dictionary).
        static void RemoveCarried(ActorItemStorage a_storage, Dictionary<ItemActorType, int> a_results) {
            foreach (int itemId in a_storage.Values) {
                SingletonManager<ActorManager>.Instance.TryGetActor(itemId, out Actor item);
                if (Actor.__f_m_actorType(item) is ItemActorType itemType && DictionaryExtensions.Tally(a_results, itemType) > 0)
                    DictionaryExtensions.RemoveTally(a_results, itemType, 1);
            }
        }

        // ---------------- storage location cache ----------------

        [Restores(T, "get_ItemToStorageCache")]
        public static Dictionary<ItemActorType, List<int>> get_ItemToStorageCache() => CourierSystem.__f_s_itemToStorageLocationsCache();

        [Restores(T, "ClearItemToStorageLocationCache")]
        public static void ClearItemToStorageLocationCache() {
            Dictionary<ItemActorType, List<int>> cache = CourierSystem.__f_s_itemToStorageLocationsCache();
            foreach (List<int> storages in cache.Values) ThreadSafeListPool<int>.Release(storages);
            cache.Clear();
        }

        [Restores(T, "AllocItemToStorageLocationCache")]
        public static List<int> AllocItemToStorageLocationCache() => ThreadSafeListPool<int>.Get();

        // a_courierId is unused natively. Native inlines AllocItemToStorageLocationCache.
        [Restores(T, "GetStorageLocationsForItemType")]
        public static List<int> GetStorageLocationsForItemType(ItemActorType item, int a_courierId) {
            Dictionary<ItemActorType, List<int>> cache = CourierSystem.__f_s_itemToStorageLocationsCache();
            if (cache.TryGetValue(item, out List<int> storages)) return storages;
            storages = ThreadSafeListPool<int>.Get();
            cache.Add(item, storages);
            StorageInfoData storageData = InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            if (!storageData.ItemToStorageCacheCourier.TryGetValue(item, out HashSet<int> sources)) return storages;
            foreach (int storageId in sources) {
                StorageModule.Component storageC = StorageModule.Component.Components.Get(storageId);
                if (storageC.StoredItems.GetQuantity(item) == 0) continue;
                if (CourierComponent.Components.Has(storageId)) continue;
                storages.Add(storageId);
            }
            return storages;
        }

        // Finds reachable storages holding the requested items that still fit into the courier's backpack
        // (scratch copy) or, when a_includeVehicle, its reserved vehicle (scratch copy).
        [Restores(T, "LocateCollectionSources")]
        public static bool LocateCollectionSources(int a_courierId, Dictionary<ItemActorType, int> a_requestedItems,
            Dictionary<ItemActorType, List<int>> a_resultsItemToStorage, Dictionary<ItemActorType, int> a_resultsCount, bool a_includeVehicle) {
            bool found = false;
            if (a_resultsItemToStorage != null) a_resultsItemToStorage.Clear();
            StorageModule.Component courierStorageC = StorageModule.Component.Components.Get(a_courierId);
            ActorItemStorage backpack = CourierSystem.__f_s_storageScratch();
            ActorItemStorage vehicleScratch = CourierSystem.__f_s_storageVehicleScratch();
            courierStorageC.StoredItems.Clone(backpack, false);
            bool hasVehicle = false;
            if (!RoutingSystem.Component.Components.TryGet(a_courierId, out RoutingSystem.Component routingC)) return false;
            bool driverHasVehicle = VehicleDriverModule.Component.Components.TryGet(a_courierId, out VehicleDriverModule.Component driverC)
                && driverC.ReservedVehicleId > 0;
            if (driverHasVehicle && a_includeVehicle
                && StorageModule.Component.Components.TryGetInChildren(driverC.ReservedVehicleId, out StorageModule.Component vehicleStorageC, out int _)
                && !routingC.LastPathToVehicleFailed) {
                vehicleStorageC.StoredItems.Clone(vehicleScratch, false);
                hasVehicle = true;
            }
            PositionModule.Component courierPosC = PositionModule.Component.Components.Get(a_courierId);
            PositionModule.Component.LevelPosition from = PositionModule.Component.__f_m_levelPosition(ref courierPosC);
            int maxDistance = RoutingSystem.GetPartialPathMaxDistance(a_courierId);
            foreach (KeyValuePair<ItemActorType, int> kv in a_requestedItems) {
                ItemActorType item = kv.Key;
                List<int> storages = CourierSystem.GetStorageLocationsForItemType(item, a_courierId);
                foreach (int storageId in storages) {
                    if (!StorageModule.Component.Components.TryGet(storageId, out StorageModule.Component storageC)) continue;
                    int quantity = storageC.StoredItems.GetQuantity(item);
                    if (quantity == 0) continue;
                    PositionModule.Component storagePosC = PositionModule.Component.Components.Get(storageId);
                    PositionModule.Component.LevelPosition to = PositionModule.Component.__f_m_levelPosition(ref storagePosC);
                    if (!SingletonManager<GridManager>.Instance.CanPathTo(ref from, ref to, 0, maxDistance, out int _)) continue;
                    quantity = Math.Min(quantity, kv.Value);
                    if (quantity <= 0) continue;
                    if (!courierStorageC.CanAdd(item, out StorageModule.Component.EAddStatus _, true)) continue;
                    if (VehicleModule.Component.Components.TryGetInParents(storageId, out VehicleModule.Component _, out int parentVehicleId)) {
                        if (!a_includeVehicle || !hasVehicle) continue;
                        if (driverC.ReservedVehicleId <= 0 || driverC.ReservedVehicleId != parentVehicleId) continue;
                    }
                    Vector3Int size = ItemSizeModule.__f_m_itemSize(item.GetModule<ItemSizeModule>()).m_itemSize;
                    int added = 0;
                    for (int i = 0; i < quantity; i++) {
                        if (backpack.CanAdd(size)) {
                            backpack.Add(size, 0);
                        } else if (hasVehicle && vehicleScratch.CanAdd(size)) {
                            vehicleScratch.Add(size, 0);
                        } else {
                            break;
                        }
                        added++;
                    }
                    if (added <= 0) continue;
                    found = true;
                    if (a_resultsCount != null) DictionaryExtensions.AddTally(a_resultsCount, item, added);
                    if (!a_resultsItemToStorage.TryGetValue(item, out List<int> itemStorages)) {
                        itemStorages = new List<int>();
                        a_resultsItemToStorage.Add(item, itemStorages);
                    }
                    itemStorages.Add(storageId);
                }
            }
            if (found && a_resultsCount != null) {
                foreach (KeyValuePair<ItemActorType, int> kv in a_requestedItems) {
                    if (a_resultsCount.TryGetValue(kv.Key, out int count) && count > kv.Value)
                        a_resultsCount[kv.Key] = kv.Value;
                }
            }
            return found;
        }
    }
}
