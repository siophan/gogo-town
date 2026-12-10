using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Conditions;
using Core.Couriers;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;

namespace GGT.Recovery.States {
    // Core.Couriers: component / order / condition parts (translated from the native disassembly of
    // CourierComponent, CourierClientModule.Component, CourierOrder, Condition_CourierOrdersDisabled).
    // CourierSystem and CourierOrderDistribution live in RestoredCourierSystem*.cs / RestoredCourierDistribution.cs.
    public static class RestoredCourier {
        const string TC = "Core.Couriers.CourierComponent";
        const string TCC = "Core.Couriers.CourierClientModule/Component";
        const string TO = "Core.Couriers.CourierOrder";

        // ---------------- Condition_CourierOrdersDisabled ----------------

        [Restores("Core.Couriers.Condition_CourierOrdersDisabled", ".ctor")]
        public static void Condition_Ctor(Condition_CourierOrdersDisabled self) { }

        [Restores("Core.Couriers.Condition_CourierOrdersDisabled", "EvaluateInternal")]
        public static bool Condition_EvaluateInternal(Condition_CourierOrdersDisabled self, ConditionElement.StateData a_stateData) {
            if (!CourierClientModule.Component.Components.TryGet(a_stateData.Owner, out CourierClientModule.Component clientC))
                return false;
            return clientC.ManagedPriority == CourierClientModule.EManagedPriority.Disabled;
        }

        // ---------------- CourierSystem.IData ----------------

        [Restores("Core.Couriers.CourierSystem/IData", ".ctor")]
        public static void IData_Ctor(CourierSystem.IData self) => self.ClientCache = new List<int>();

        // Native does not call base.ResetInternal.
        [Restores("Core.Couriers.CourierSystem/IData", "ResetInternal")]
        public static void IData_ResetInternal(CourierSystem.IData self) {
            self.ClientCache.Clear();
            if (Singleton<CourierOrderDistribution>.Instance != null)
                Singleton<CourierOrderDistribution>.Instance.Reset();
        }

        // ---------------- CourierClientModule.Component.ItemRequestInfo ----------------

        [Restores("Core.Couriers.CourierClientModule/Component/ItemRequestInfo", ".ctor")]
        public static void ItemRequestInfo_Ctor(CourierClientModule.Component.ItemRequestInfo self) {
            self.Recipes = new List<Dictionary<ItemActorType, int>>();
            self.OutstandingItemTotals = new Dictionary<ItemActorType, int>();
        }

        // ---------------- CourierOrder ----------------

        [Restores(TO, "Serialize")]
        public static void Order_Serialize(ref CourierOrder self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(TO, "SerializeChild")]
        public static void Order_SerializeChild(ref CourierOrder self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ClientId, 0);
            a_serializer.AddInt(14, ref self.CourierId, 0);
            a_serializer.AddTallyDictionary(14, ref self.ItemsToCollect, new Dictionary<ItemActorType, int>());
            a_serializer.AddInt(14, ref self.Priority, 0);
        }

        [Restores(TO, "SetDefaultValues")]
        public static void Order_SetDefaultValues(ref CourierOrder self) { }

        // Every expected item is clamped to min(current request, expected); a missing entry becomes 0.
        [Restores(TO, "Merge")]
        public static void Order_Merge(ref CourierOrder self, Dictionary<ItemActorType, int> a_expectedItems) {
            foreach (KeyValuePair<ItemActorType, int> kv in a_expectedItems) {
                self.ItemsToCollect.TryGetValue(kv.Key, out int current);
                self.ItemsToCollect[kv.Key] = Math.Min(current, kv.Value);
            }
        }

        // ---------------- CourierComponent ----------------

        [Restores(TC, "Serialize")]
        public static void Courier_Serialize(ref CourierComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // The removed dictionary (versions 14..17) is read through the <>c.<SerializeChild>b__15_0 lambda.
        [Restores(TC, "SerializeChild")]
        public static void Courier_SerializeChild(ref CourierComponent self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.State, CourierComponent.EState.Idle);
            if (a_serializer.IsReading
                && (self.State == CourierComponent.EState.ValidateDeliveryPath_Unused || self.State == CourierComponent.EState.ValidateDeliveryPathWait_Unused))
                self.State = CourierComponent.EState.Collecting;
            a_serializer.AddInt(14, ref self.ActiveOrderClient, 0);
            a_serializer.RemoveDictionary<ItemActorType, int>(14, 17, (ref ItemActorType a_key, ref int a_value, Serializer a_dictSerialize) => {
                a_dictSerialize.AddSO(14, ref a_key, null);
                a_dictSerialize.AddInt(14, ref a_value, 0);
            });
        }

        [Restores(TC, "SetDefaultValues")]
        public static void Courier_SetDefaultValues(ref CourierComponent self) { }

        [Restores(TC, "AllDelivered")]
        public static bool Courier_AllDelivered(ref CourierComponent self) {
            foreach (KeyValuePair<ItemActorType, int> kv in self.GetOrder().ItemsToCollect) {
                if (kv.Value > 0) return false;
            }
            return true;
        }

        [Restores(TC, "GetOrder")]
        public static CourierOrder Courier_GetOrder(ref CourierComponent self) {
            CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(self.ActiveOrderClient);
            return clientC.GetOrderForCourier(self.ActorId);
        }

        [Restores(TC, "HasStoredItemsToDeliver")]
        public static bool Courier_HasStoredItemsToDeliver(ref CourierComponent self, bool a_checkCar) {
            int vehicleStorageId = -1;
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(self.ActorId);
            if (a_checkCar) {
                RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(self.ActorId);
                if (driverC.ReservedVehicleId > 0 && !routingC.LastPathToVehicleFailed
                    && StorageModule.GetStorage(driverC.ReservedVehicleId, out StorageModule.Component vehicleStorageC))
                    vehicleStorageId = vehicleStorageC.ActorId;
            }
            if (self.ActiveOrderClient <= 0) return false;
            foreach (KeyValuePair<ItemActorType, int> kv in self.GetOrder().ItemsToCollect) {
                int quantity = StorageModule.Component.GetStoredQuantity(self.ActorId, kv.Key);
                if (a_checkCar && vehicleStorageId > 0)
                    quantity += StorageModule.Component.GetStoredQuantity(vehicleStorageId, kv.Key);
                if (quantity > 0) return true;
            }
            return false;
        }

        // Native removes the order from the client copy without committing it.
        [Restores(TC, "CloseOrder")]
        public static void Courier_CloseOrder(ref CourierComponent self) {
            if (self.ActiveOrderClient > 0 && SingletonManager<ActorManager>.Instance.HasActor(self.ActiveOrderClient, true)
                && CourierClientModule.Component.Components.TryGet(self.ActiveOrderClient, out CourierClientModule.Component clientC))
                clientC.RemoveOrder(self.ActorId);
            self.ActiveOrderClient = -1;
            self.State = CourierComponent.EState.Idle;
            StorageModule.Component.DropAll(self.ActorId, true);
            if (VehicleDriverModule.Component.Components.TryGet(self.ActorId, out VehicleDriverModule.Component driverC) && driverC.ReservedVehicleId > 0) {
                RoutingSystem.Component routingC = RoutingSystem.Component.Components.Get(self.ActorId);
                if (!routingC.LastPathToVehicleFailed
                    && StorageModule.Component.Components.TryGetInChildren(driverC.ReservedVehicleId, out StorageModule.Component _, out int storageId))
                    StorageModule.Component.DropAll(storageId, true);
            }
        }

        // ---------------- CourierClientModule.Component ----------------

        [Restores(TCC, "SerializeChild")]
        public static void Client_SerializeChild(ref CourierClientModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildList(14, ref self.ActiveOrders, new List<CourierOrder>());
            a_serializer.AddInt(46, ref self.LastOrderTime, 0);
            a_serializer.AddEnum(54, ref self.ManagedPriority, CourierClientModule.EManagedPriority.Default);
        }

        [Restores(TCC, "OnDelete")]
        public static void Client_OnDelete(ref CourierClientModule.Component self) => self.CancelAllOrders(false);

        [Restores(TCC, "get_HasActiveOrder")]
        public static bool Client_HasActiveOrder(ref CourierClientModule.Component self) =>
            self.ActiveOrders != null && self.ActiveOrders.Count > 0;

        [Restores(TCC, "get_Priority")]
        public static int Client_Priority(ref CourierClientModule.Component self) {
            int offset;
            switch (self.ManagedPriority) {
                case CourierClientModule.EManagedPriority.Default: offset = 10; break;
                case CourierClientModule.EManagedPriority.Disabled: offset = 0; break;
                case CourierClientModule.EManagedPriority.Low: offset = 5; break;
                case CourierClientModule.EManagedPriority.High: offset = 15; break;
                default: throw new ArgumentOutOfRangeException();
            }
            return self.Source.Priority.PriorityValue + self.DefaultPriority + offset;
        }

        [Restores(TCC, "get_AreOrdersDisabled")]
        public static bool Client_AreOrdersDisabled(ref CourierClientModule.Component self) =>
            self.DisableOrders || self.ManagedPriority == CourierClientModule.EManagedPriority.Disabled;

        // Native ignores the schedule TryGet result (a missing schedule component disables/commits a default copy).
        [Restores(TCC, "AcceptOrder")]
        public static void Client_AcceptOrder(int a_clientId, int a_courierId, CourierOrder a_modifiedOrder, int a_timeInMinutes) {
            CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(a_clientId);
            CourierComponent courierC = CourierComponent.Components.Get(a_courierId);
            a_modifiedOrder.CourierId = a_courierId;
            if (clientC.ActiveOrders == null) clientC.ActiveOrders = new List<CourierOrder>();
            List<CourierOrder> orders = clientC.ActiveOrders;
            int i = 0;
            for (; i < orders.Count; i++) {
                if (orders[i].CourierId == a_courierId && orders[i].ClientId == a_clientId) {
                    orders[i] = a_modifiedOrder;
                    break;
                }
            }
            if (i >= orders.Count) orders.Add(a_modifiedOrder);
            clientC.LastOrderTime = a_timeInMinutes;
            courierC.ActiveOrderClient = a_clientId;
            courierC.State = CourierComponent.EState.Collecting;
            CourierClientModule.Component.Components.Commit(clientC, true);
            CourierComponent.Components.Commit(courierC, true);
            ScheduleModule.Component.Components.TryGet(a_courierId, out ScheduleModule.Component scheduleC);
            if (!scheduleC.Disabled) {
                scheduleC.Disabled = true;
                scheduleC.Commit(true);
            }
        }

        [Restores(TCC, "HasOutstandingOrders")]
        public static bool Client_HasOutstandingOrders(ref CourierClientModule.Component self) {
            if (self.ActiveOrders != null && self.ActiveOrders.Count > 0) return true;
            if (self.Requests == null) return false;
            foreach (KeyValuePair<ItemActorType, int> kv in self.Requests.OutstandingItemTotals) {
                if (kv.Value > 0) return true;
            }
            return false;
        }

        [Restores(TCC, "RemoveOrder")]
        public static bool Client_RemoveOrder(ref CourierClientModule.Component self, int a_courierId) {
            if (self.ActiveOrders == null) return false;
            for (int i = 0; i < self.ActiveOrders.Count; i++) {
                if (self.ActiveOrders[i].CourierId == a_courierId) {
                    self.ActiveOrders.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        [Restores(TCC, "HasOrder")]
        public static bool Client_HasOrder(ref CourierClientModule.Component self, int a_courierId) {
            if (self.ActiveOrders == null) return false;
            for (int i = 0; i < self.ActiveOrders.Count; i++) {
                if (self.ActiveOrders[i].CourierId == a_courierId) return true;
            }
            return false;
        }

        // Native body is identical to HasOrder.
        [Restores(TCC, "HasOrderForCourier")]
        public static bool Client_HasOrderForCourier(ref CourierClientModule.Component self, int a_courierId) {
            if (self.ActiveOrders == null) return false;
            for (int i = 0; i < self.ActiveOrders.Count; i++) {
                if (self.ActiveOrders[i].CourierId == a_courierId) return true;
            }
            return false;
        }

        [Restores(TCC, "GetOrderForCourier")]
        public static CourierOrder Client_GetOrderForCourier(ref CourierClientModule.Component self, int a_courierId) {
            for (int i = 0; i < self.ActiveOrders.Count; i++) {
                if (self.ActiveOrders[i].CourierId == a_courierId) return self.ActiveOrders[i];
            }
            throw new SystemException(string.Format("No CourierOrder on client:{0} for courier:{1}", self.ActorId, a_courierId));
        }

        [Restores(TCC, "CloseOrder")]
        public static void Client_CloseOrder(int a_clientId, int a_courierId) {
            if (CourierClientModule.Component.Components.TryGet(a_clientId, out CourierClientModule.Component clientC) && clientC.RemoveOrder(a_courierId))
                CourierClientModule.Component.Components.Commit(clientC, true);
            if (CourierComponent.Components.TryGet(a_courierId, out CourierComponent courierC)) {
                courierC.CloseOrder();
                CourierComponent.Components.Commit(courierC, true);
            }
        }

        // a_clearPendingOrders is unused natively.
        [Restores(TCC, "CancelAllOrders")]
        public static void Client_CancelAllOrders(ref CourierClientModule.Component self, bool a_clearPendingOrders) {
            if (self.ActiveOrders == null) return;
            for (int i = self.ActiveOrders.Count - 1; i >= 0; i--)
                CourierClientModule.Component.CloseOrder(self.ActorId, self.ActiveOrders[i].CourierId);
        }
    }
}
