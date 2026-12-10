using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Couriers;
using Core.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Couriers.CourierSystem, part B: delivering, order search / assignment, vehicles.
    // Translated from the native disassembly (GameAssembly 0x180be3e40..0x180be7010).
    public static class RestoredCourierSystemB {
        const string T = "Core.Couriers.CourierSystem";

        static CourierSystem.IData Data(CourierSystem self) => SimSystem<CourierSystem.IData>.__f_m_instanceData(self);

        static PositionModule.Component.LevelPosition LevelPos(int a_actorId) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            return PositionModule.Component.__f_m_levelPosition(ref posC);
        }

        // ---------------- delivering ----------------

        // The vehicle term uses the reserved vehicle actor id (not its storage child), as native does.
        [Restores(T, "CanDeliverAnyStoredItems")]
        public static bool CanDeliverAnyStoredItems(CourierSystem self, ref CourierComponent a_courierC) {
            if (a_courierC.ActiveOrderClient <= 0) return false;
            if (!CourierClientModule.Component.Components.TryGet(a_courierC.ActiveOrderClient, out CourierClientModule.Component clientC)) return false;
            if (clientC.Requests == null) return false;
            if (!StorageModule.GetStorage(clientC.Requests.StorageActorId, out StorageModule.Component targetStorageC)) return false;
            CourierOrder order = a_courierC.GetOrder();
            int vehicleId = 0;
            if (VehicleDriverModule.Component.Components.TryGet(a_courierC.ActorId, out VehicleDriverModule.Component driverC) && driverC.ReservedVehicleId > 0) {
                RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(a_courierC.ActorId);
                if (!routingC.LastPathToVehicleFailed) vehicleId = driverC.ReservedVehicleId;
            }
            foreach (KeyValuePair<ItemActorType, int> kv in order.ItemsToCollect) {
                int quantity = StorageModule.Component.GetStoredQuantity(a_courierC.ActorId, kv.Key);
                if (vehicleId > 0) quantity += StorageModule.Component.GetStoredQuantity(vehicleId, kv.Key);
                if (quantity == 0) continue;
                if (Math.Min(kv.Value, quantity) <= 0) continue;
                if (targetStorageC.CanAdd(kv.Key, out StorageModule.Component.EAddStatus _, true)) return true;
            }
            return false;
        }

        // Native ignores the GetStorage / GlobalVariableManager.TryGet results.
        [Restores(T, "TryDeliver")]
        public static void TryDeliver(CourierSystem self, int a_courierId) {
            if (self.IsWorking(a_courierId)) return;
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            int clientId = courierC.ActiveOrderClient;
            if (!SingletonManager<ActorManager>.Instance.HasActor(clientId, true)) {
                courierC.CloseOrder();
                CourierComponent.Components.Commit(courierC, true);
                return;
            }
            if (courierC.AllDelivered()) {
                CourierClientModule.Component.CloseOrder(clientId, a_courierId);
                return;
            }
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_courierId);
            RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(a_courierId);
            if (clientId > 0) {
                PositionModule.Component.LevelPosition from = LevelPos(a_courierId);
                PositionModule.Component.LevelPosition to = LevelPos(clientId);
                clientId = courierC.ActiveOrderClient;
                GridManager grid = SingletonManager<GridManager>.Instance;
                if (!grid.CanPathTo(ref from, ref to, 0, RoutingSystem.GetPartialPathMaxDistance(a_courierId), out int _)) {
                    CourierClientModule.Component.CloseOrder(clientId, a_courierId);
                    return;
                }
            }
            if (!courierC.HasStoredItemsToDeliver(true)) {
                courierC.State = CourierComponent.EState.Collecting;
                CourierComponent.Components.Commit(courierC, true);
                return;
            }
            if (!courierC.HasStoredItemsToDeliver(false)) {
                // Everything left is in the reserved vehicle: go and collect it from there.
                int vehicleId = driverC.ReservedVehicleId;
                if (vehicleId <= 0 || routingC.LastPathToVehicleFailed) {
                    courierC.State = CourierComponent.EState.Collecting;
                    CourierComponent.Components.Commit(courierC, true);
                    return;
                }
                StorageModule.GetStorage(vehicleId, out StorageModule.Component vehicleStorageC);
                GlobalVariableManager.TryGet(out GlobalVars_Logic vars);
                LogicComponent collectLogic = new LogicComponent(0, vehicleId, a_courierId, vars.Courier_Collect);
                LogicSystem.Execute(vehicleStorageC.ActorId, a_courierId, collectLogic);
                return;
            }
            if (clientId > 0 && !self.CanDeliverAnyStoredItems(ref courierC)) {
                CourierClientModule.Component.CloseOrder(courierC.ActiveOrderClient, a_courierId);
                return;
            }
            GlobalVariableManager.TryGet(out GlobalVars_Logic deliverVars);
            int target = courierC.ActiveOrderClient;
            LogicComponent deliverLogic = new LogicComponent(0, target, a_courierId, deliverVars.Courier_Deliver);
            LogicSystem.Execute(target, a_courierId, deliverLogic);
        }

        // ---------------- finding orders ----------------

        // Native inlines IsPaidCourier, GetDefault / ForceIdleScheduleTasks and the local-time minute conversion.
        [Restores(T, "FindOrderForCourier")]
        public static void FindOrderForCourier(CourierSystem self, int a_courierId) {
            if (ActorSchedule.Component.HasSchedule(a_courierId, CourierSystem.__f_m_courierWorkSchedule(self))
                && (!NPCDefinitionModule.Component.Components.TryGet(a_courierId, out NPCDefinitionModule.Component npcC)
                    || npcC.ContainsVisualDefinition(CourierSystem.__f_m_courierOutfit(self)))) {
                Data(self).ClientCache.Sort(new Comparison<int>(CourierSystem.ClientSort));
                List<int> clients = Data(self).ClientCache;
                if (clients != null && clients.Count > 0) {
                    int maxDistance = RoutingSystem.GetPartialPathMaxDistance(a_courierId);
                    PositionModule.Component.LevelPosition from = LevelPos(a_courierId);
                    foreach (int clientId in clients) {
                        if (!CourierClientModule.Component.Components.TryGet(clientId, out CourierClientModule.Component clientC)) continue;
                        if (clientC.DisableOrders) continue;
                        if (clientC.ManagedPriority == CourierClientModule.EManagedPriority.Disabled) continue;
                        PositionModule.Component.LevelPosition to = LevelPos(clientId);
                        if (!SingletonManager<GridManager>.Instance.CanPathTo(ref from, ref to, 0, maxDistance, out int _)) continue;
                        self.TryAssignVehicle(a_courierId);
                        if (!self.GetCourierOrder(a_courierId, clientId, out CourierOrder order)) continue;
                        CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime);
                        int minutes = time.GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data);
                        CourierClientModule.Component.AcceptOrder(clientC.ActorId, a_courierId, order, minutes);
                        return;
                    }
                }
            }
            // Inlined ForceIdleScheduleTasks.
            ScheduleModule.Component.Components.TryGet(a_courierId, out ScheduleModule.Component scheduleC);
            if (scheduleC.Disabled) {
                scheduleC.Disabled = false;
                ScheduleModule.Component.Components.Commit(scheduleC, true);
            }
        }

        // Native ignores the TryGet result.
        [Restores(T, "ForceIdleScheduleTasks")]
        public static void ForceIdleScheduleTasks(CourierSystem self, int a_courierId) {
            ScheduleModule.Component.Components.TryGet(a_courierId, out ScheduleModule.Component scheduleC);
            if (!scheduleC.Disabled) return;
            scheduleC.Disabled = false;
            ScheduleModule.Component.Components.Commit(scheduleC, true);
        }

        [Restores(T, "IsPaidCourier")]
        public static bool IsPaidCourier(CourierSystem self, int a_actorId) =>
            ActorSchedule.Component.HasSchedule(a_actorId, CourierSystem.__f_m_courierWorkSchedule(self));

        // Reserves the first free vehicle parked in a garage of an owner that granted the courier permission.
        // Native ignores the GlobalVariableManager.TryGet / garage TryGetInChildren results.
        [Restores(T, "TryAssignVehicle")]
        public static void TryAssignVehicle(CourierSystem self, int a_courierId) {
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_courierId);
            if (driverC.ReservedVehicleId > 0) return;
            GlobalVariableManager.TryGet(out GlobalVars_Permissions permissionVars);
            PermissionsModule.Component permissionsC = PermissionsModule.Component.Components.Get(a_courierId);
            if (permissionsC.AssignedPermissions == null) return;
            if (!permissionsC.AssignedPermissions.TryGetValue(permissionVars.CourierPermission, out HashSet<int> owners)) return;
            foreach (int ownerId in owners) {
                SingletonManager<ActorManager>.Instance.TryGetActor(ownerId, out Actor owner);
                GarageModule.Component.Components.TryGetInChildren(owner.Id, out GarageModule.Component garageC, out int _);
                if (garageC.VehicleActorId <= 0) continue;
                VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(garageC.VehicleActorId);
                if (vehicleC.ReservedById > 0) continue;
                VehicleSystem.ReserveVehicle(a_courierId, garageC.VehicleActorId);
                return;
            }
        }

        // Builds an order from the client's outstanding totals minus what other couriers already carry for it,
        // limited to what reachable storages hold and what fits into the courier backpack / vehicle.
        [Restores(T, "GetCourierOrder")]
        public static bool GetCourierOrder(CourierSystem self, int a_courierId, int a_clientId, out CourierOrder a_order) {
            Singleton<CourierOrderDistribution>.Instance.UpdateCourierClient(a_clientId);
            using (ThreadSafeDictionaryPool<ItemActorType, List<int>>.Get(out Dictionary<ItemActorType, List<int>> locations))
            using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> located)) {
                CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(a_clientId);
                if (clientC.Requests == null) {
                    a_order = default;
                    return false;
                }
                using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> requested)) {
                    DictionaryExtensions.AddRange(requested, clientC.Requests.OutstandingItemTotals);
                    if (clientC.ActiveOrders != null && clientC.ActiveOrders.Count > 0) {
                        foreach (CourierOrder activeOrder in clientC.ActiveOrders) {
                            foreach (KeyValuePair<ItemActorType, int> kv in activeOrder.ItemsToCollect)
                                DictionaryExtensions.RemoveTally(requested, kv.Key, kv.Value);
                        }
                    }
                    if (!CourierSystem.LocateCollectionSources(a_courierId, requested, locations, located, true)) {
                        a_order = default;
                        return false;
                    }
                    var items = new Dictionary<ItemActorType, int>();
                    foreach (KeyValuePair<ItemActorType, List<int>> location in locations) {
                        ItemActorType item = location.Key;
                        foreach (int storageId in location.Value) {
                            int stored = StorageModule.Component.GetStoredQuantity(storageId, item);
                            if (stored <= 0) continue;
                            if (!located.TryGetValue(item, out int locatedCount)) continue;
                            if (!requested.TryGetValue(item, out int requestedCount)) continue;
                            items.TryGetValue(item, out int current);
                            int amount = Math.Min(stored + current, locatedCount);
                            amount = Math.Min(amount, requestedCount);
                            items[item] = amount;
                        }
                    }
                    if (DictionaryExtensions.TallyTotal(items, true) <= 0) {
                        a_order = default;
                        return false;
                    }
                    a_order = new CourierOrder { ClientId = a_clientId, CourierId = a_courierId, ItemsToCollect = items, Priority = 0 };
                    return true;
                }
            }
        }

        // Closest storage by floor(squared world distance).
        [Restores(T, "GetClosest")]
        public static void GetClosest(CourierSystem self, int a_actor, Dictionary<ItemActorType, List<int>> a_itemLocations,
            out ItemActorType a_closestItem, out int a_closestStorageId) {
            PositionModule.Component.LevelPosition actorPos = LevelPos(a_actor);
            Vector3 actorWorld = actorPos.WorldPosition;
            int best = int.MaxValue;
            int closestStorage = 0;
            ItemActorType closestItem = null;
            foreach (KeyValuePair<ItemActorType, List<int>> location in a_itemLocations) {
                foreach (int storageId in location.Value) {
                    PositionModule.Component.LevelPosition storagePos = LevelPos(storageId);
                    int distance = Mathf.FloorToInt((storagePos.WorldPosition - actorWorld).sqrMagnitude);
                    if (distance >= best) continue;
                    best = distance;
                    closestStorage = storageId;
                    closestItem = location.Key;
                }
            }
            a_closestItem = closestItem;
            a_closestStorageId = closestStorage;
        }
    }
}
