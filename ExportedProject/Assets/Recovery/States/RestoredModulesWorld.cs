using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States {
    // Actor-module init for world / gameplay modules (maintenance, stink, wildlife, spawning, events, player data, ...):
    // module ctors (field initialisers), InitInternal (adds the module's ECS component), small getters, and the
    // per-component IActorComponent collection plumbing, translated from native code.
    // Component plumbing below is generated (scratchpad gen.py) from the RotationModule.Component pattern.
    public static class RestoredModulesWorld {
        // ================= MaintenanceModule =================
        [Restores("Core.Actors.Modules.MaintenanceModule", ".ctor")]
        public static void Maintenance_Ctor(global::Core.Actors.Modules.MaintenanceModule self) => self.Name = "Maintenance";

        [Restores("Core.Actors.Modules.MaintenanceModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.MaintenanceModule.Component> Maintenance_get_Components() => global::Core.Actors.Modules.MaintenanceModule.Component.Components;

        [Restores("Core.Actors.Modules.MaintenanceModule", "get_Id")]
        public static string Maintenance_get_Id(global::Core.Actors.Modules.MaintenanceModule self) => self.Name;

        [Restores("Core.Actors.Modules.MaintenanceModule", "InitInternal")]
        public static void Maintenance_InitInternal(global::Core.Actors.Modules.MaintenanceModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.MaintenanceModule.Component { Source = self, MaintenanceInfo = new global::Core.Sim.Systems.MaintenanceSystem.MaintenanceInfo() };
            global::Core.Actors.Modules.MaintenanceModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- MaintenanceModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.MaintenanceModule/Component", ".cctor")]
        public static void Maintenance_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.MaintenanceModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.MaintenanceModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "get_SystemType")]
        public static Type Maintenance_Component_SystemType(ref global::Core.Actors.Modules.MaintenanceModule.Component self) => typeof(global::Core.Actors.Modules.MaintenanceModule.Component);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "TryGet")]
        public static bool Maintenance_Component_TryGet(ref global::Core.Actors.Modules.MaintenanceModule.Component self, int a_actorId) => global::Core.Actors.Modules.MaintenanceModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "Remove")]
        public static void Maintenance_Component_Remove(ref global::Core.Actors.Modules.MaintenanceModule.Component self, int a_actorId) => global::Core.Actors.Modules.MaintenanceModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "Add")]
        public static void Maintenance_Component_Add(ref global::Core.Actors.Modules.MaintenanceModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.MaintenanceModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "Commit")]
        public static void Maintenance_Component_Commit(ref global::Core.Actors.Modules.MaintenanceModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.MaintenanceModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "TryGetInChildren")]
        public static bool Maintenance_Component_TryGetInChildren(ref global::Core.Actors.Modules.MaintenanceModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.MaintenanceModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.MaintenanceModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Maintenance_Component_GetComponentsCopy(ref global::Core.Actors.Modules.MaintenanceModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.MaintenanceModule.Component.Components);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "WriteComponents")]
        public static void Maintenance_Component_WriteComponents(ref global::Core.Actors.Modules.MaintenanceModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceModule.Component>.WriteComponents(global::Core.Actors.Modules.MaintenanceModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "SetComponents")]
        public static void Maintenance_Component_SetComponents(ref global::Core.Actors.Modules.MaintenanceModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceModule.Component>.SetComponents(global::Core.Actors.Modules.MaintenanceModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "ClearComponents")]
        public static void Maintenance_Component_ClearComponents(ref global::Core.Actors.Modules.MaintenanceModule.Component self) => global::Core.Actors.Modules.MaintenanceModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "Dispose")]
        public static void Maintenance_Component_Dispose(ref global::Core.Actors.Modules.MaintenanceModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "Serialize")]
        public static void Maintenance_Component_Serialize(ref global::Core.Actors.Modules.MaintenanceModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "SerializeChild")]
        public static void Maintenance_Component_SerializeChild(ref global::Core.Actors.Modules.MaintenanceModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(14, ref self.MaintenanceInfo);
        }

        // ================= MaintenanceRepairModule =================
        [Restores("Core.Actors.Modules.MaintenanceRepairModule", ".ctor")]
        public static void MaintenanceRepair_Ctor(global::Core.Actors.Modules.MaintenanceRepairModule self) => self.Name = "MaintenanceRepair";

        [Restores("Core.Actors.Modules.MaintenanceRepairModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.MaintenanceRepairModule.Component> MaintenanceRepair_get_Components() => global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components;

        [Restores("Core.Actors.Modules.MaintenanceRepairModule", "get_Id")]
        public static string MaintenanceRepair_get_Id(global::Core.Actors.Modules.MaintenanceRepairModule self) => self.Name;

        [Restores("Core.Actors.Modules.MaintenanceRepairModule", "InitInternal")]
        public static void MaintenanceRepair_InitInternal(global::Core.Actors.Modules.MaintenanceRepairModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.MaintenanceRepairModule.Component { Source = self };
            global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- MaintenanceRepairModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", ".cctor")]
        public static void MaintenanceRepair_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.MaintenanceRepairModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "get_SystemType")]
        public static Type MaintenanceRepair_Component_SystemType(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self) => typeof(global::Core.Actors.Modules.MaintenanceRepairModule.Component);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "TryGet")]
        public static bool MaintenanceRepair_Component_TryGet(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, int a_actorId) => global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "Remove")]
        public static void MaintenanceRepair_Component_Remove(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, int a_actorId) => global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "Add")]
        public static void MaintenanceRepair_Component_Add(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "Commit")]
        public static void MaintenanceRepair_Component_Commit(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "TryGetInChildren")]
        public static bool MaintenanceRepair_Component_TryGetInChildren(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.MaintenanceRepairModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> MaintenanceRepair_Component_GetComponentsCopy(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceRepairModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "WriteComponents")]
        public static void MaintenanceRepair_Component_WriteComponents(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceRepairModule.Component>.WriteComponents(global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "SetComponents")]
        public static void MaintenanceRepair_Component_SetComponents(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.MaintenanceRepairModule.Component>.SetComponents(global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "ClearComponents")]
        public static void MaintenanceRepair_Component_ClearComponents(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self) => global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "Dispose")]
        public static void MaintenanceRepair_Component_Dispose(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "Serialize")]
        public static void MaintenanceRepair_Component_Serialize(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "SerializeChild")]
        public static void MaintenanceRepair_Component_SerializeChild(ref global::Core.Actors.Modules.MaintenanceRepairModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ActorToRepairId, 0);
        }

        // ================= GarbageBinModule =================
        [Restores("Core.Actors.Modules.GarbageBinModule", ".ctor")]
        public static void GarbageBin_Ctor(global::Core.Actors.Modules.GarbageBinModule self) => self.Name = "Garbage Bin";

        [Restores("Core.Actors.Modules.GarbageBinModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.GarbageBinModule.Component> GarbageBin_get_Components() => global::Core.Actors.Modules.GarbageBinModule.Component.Components;

        [Restores("Core.Actors.Modules.GarbageBinModule", "InitInternal")]
        public static void GarbageBin_InitInternal(global::Core.Actors.Modules.GarbageBinModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.GarbageBinModule.Component { Source = self };
            global::Core.Actors.Modules.GarbageBinModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- GarbageBinModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.GarbageBinModule/Component", ".cctor")]
        public static void GarbageBin_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.GarbageBinModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.GarbageBinModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "get_SystemType")]
        public static Type GarbageBin_Component_SystemType(ref global::Core.Actors.Modules.GarbageBinModule.Component self) => typeof(global::Core.Actors.Modules.GarbageBinModule.Component);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "TryGet")]
        public static bool GarbageBin_Component_TryGet(ref global::Core.Actors.Modules.GarbageBinModule.Component self, int a_actorId) => global::Core.Actors.Modules.GarbageBinModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "Remove")]
        public static void GarbageBin_Component_Remove(ref global::Core.Actors.Modules.GarbageBinModule.Component self, int a_actorId) => global::Core.Actors.Modules.GarbageBinModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "Add")]
        public static void GarbageBin_Component_Add(ref global::Core.Actors.Modules.GarbageBinModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.GarbageBinModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "Commit")]
        public static void GarbageBin_Component_Commit(ref global::Core.Actors.Modules.GarbageBinModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.GarbageBinModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "TryGetInChildren")]
        public static bool GarbageBin_Component_TryGetInChildren(ref global::Core.Actors.Modules.GarbageBinModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.GarbageBinModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.GarbageBinModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GarbageBin_Component_GetComponentsCopy(ref global::Core.Actors.Modules.GarbageBinModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.GarbageBinModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.GarbageBinModule.Component.Components);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "WriteComponents")]
        public static void GarbageBin_Component_WriteComponents(ref global::Core.Actors.Modules.GarbageBinModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.GarbageBinModule.Component>.WriteComponents(global::Core.Actors.Modules.GarbageBinModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "SetComponents")]
        public static void GarbageBin_Component_SetComponents(ref global::Core.Actors.Modules.GarbageBinModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.GarbageBinModule.Component>.SetComponents(global::Core.Actors.Modules.GarbageBinModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "ClearComponents")]
        public static void GarbageBin_Component_ClearComponents(ref global::Core.Actors.Modules.GarbageBinModule.Component self) => global::Core.Actors.Modules.GarbageBinModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "Dispose")]
        public static void GarbageBin_Component_Dispose(ref global::Core.Actors.Modules.GarbageBinModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.GarbageBinModule/Component", "IsValidComponent")]
        public static bool GarbageBin_Component_IsValidComponent(ref global::Core.Actors.Modules.GarbageBinModule.Component self) => self.Source != null;

        // ================= StinkProviderModule =================
        [Restores("Core.Actors.Modules.StinkProviderModule", ".ctor")]
        public static void StinkProvider_Ctor(global::Core.Actors.Modules.StinkProviderModule self) {
            self.Name = "Stink Provider";
            self.Strength = 1;
            self.Radius = 1;
        }

        [Restores("Core.Actors.Modules.StinkProviderModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.StinkProviderModule.Component> StinkProvider_get_Components() => global::Core.Actors.Modules.StinkProviderModule.Component.Components;

        [Restores("Core.Actors.Modules.StinkProviderModule", "get_Id")]
        public static string StinkProvider_get_Id(global::Core.Actors.Modules.StinkProviderModule self) => self.Name;

        [Restores("Core.Actors.Modules.StinkProviderModule", "InitInternal")]
        public static void StinkProvider_InitInternal(global::Core.Actors.Modules.StinkProviderModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.StinkProviderModule.Component { Source = self };
            global::Core.Actors.Modules.StinkProviderModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- StinkProviderModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.StinkProviderModule/Component", ".cctor")]
        public static void StinkProvider_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.StinkProviderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.StinkProviderModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "get_SystemType")]
        public static Type StinkProvider_Component_SystemType(ref global::Core.Actors.Modules.StinkProviderModule.Component self) => typeof(global::Core.Actors.Modules.StinkProviderModule.Component);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "TryGet")]
        public static bool StinkProvider_Component_TryGet(ref global::Core.Actors.Modules.StinkProviderModule.Component self, int a_actorId) => global::Core.Actors.Modules.StinkProviderModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "Remove")]
        public static void StinkProvider_Component_Remove(ref global::Core.Actors.Modules.StinkProviderModule.Component self, int a_actorId) => global::Core.Actors.Modules.StinkProviderModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "Add")]
        public static void StinkProvider_Component_Add(ref global::Core.Actors.Modules.StinkProviderModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.StinkProviderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "Commit")]
        public static void StinkProvider_Component_Commit(ref global::Core.Actors.Modules.StinkProviderModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.StinkProviderModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "TryGetInChildren")]
        public static bool StinkProvider_Component_TryGetInChildren(ref global::Core.Actors.Modules.StinkProviderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.StinkProviderModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.StinkProviderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> StinkProvider_Component_GetComponentsCopy(ref global::Core.Actors.Modules.StinkProviderModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.StinkProviderModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.StinkProviderModule.Component.Components);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "WriteComponents")]
        public static void StinkProvider_Component_WriteComponents(ref global::Core.Actors.Modules.StinkProviderModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.StinkProviderModule.Component>.WriteComponents(global::Core.Actors.Modules.StinkProviderModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "SetComponents")]
        public static void StinkProvider_Component_SetComponents(ref global::Core.Actors.Modules.StinkProviderModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.StinkProviderModule.Component>.SetComponents(global::Core.Actors.Modules.StinkProviderModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "ClearComponents")]
        public static void StinkProvider_Component_ClearComponents(ref global::Core.Actors.Modules.StinkProviderModule.Component self) => global::Core.Actors.Modules.StinkProviderModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "Dispose")]
        public static void StinkProvider_Component_Dispose(ref global::Core.Actors.Modules.StinkProviderModule.Component self) => self.Commit(true);

        // ================= StinkReceiverModule =================
        [Restores("Core.Actors.Modules.StinkReceiverModule", ".ctor")]
        public static void StinkReceiver_Ctor(global::Core.Actors.Modules.StinkReceiverModule self) => self.Name = "Stink Receiver";

        [Restores("Core.Actors.Modules.StinkReceiverModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.StinkReceiverModule.Component> StinkReceiver_get_Components() => global::Core.Actors.Modules.StinkReceiverModule.Component.Components;

        [Restores("Core.Actors.Modules.StinkReceiverModule", "get_Id")]
        public static string StinkReceiver_get_Id(global::Core.Actors.Modules.StinkReceiverModule self) => self.Name;

        [Restores("Core.Actors.Modules.StinkReceiverModule", "InitInternal")]
        public static void StinkReceiver_InitInternal(global::Core.Actors.Modules.StinkReceiverModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.StinkReceiverModule.Component { Source = self };
            global::Core.Actors.Modules.StinkReceiverModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- StinkReceiverModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", ".cctor")]
        public static void StinkReceiver_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.StinkReceiverModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.StinkReceiverModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "get_SystemType")]
        public static Type StinkReceiver_Component_SystemType(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) => typeof(global::Core.Actors.Modules.StinkReceiverModule.Component);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "TryGet")]
        public static bool StinkReceiver_Component_TryGet(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, int a_actorId) => global::Core.Actors.Modules.StinkReceiverModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "Remove")]
        public static void StinkReceiver_Component_Remove(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, int a_actorId) => global::Core.Actors.Modules.StinkReceiverModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "Add")]
        public static void StinkReceiver_Component_Add(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.StinkReceiverModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "Commit")]
        public static void StinkReceiver_Component_Commit(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.StinkReceiverModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "TryGetInChildren")]
        public static bool StinkReceiver_Component_TryGetInChildren(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.StinkReceiverModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.StinkReceiverModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> StinkReceiver_Component_GetComponentsCopy(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.StinkReceiverModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.StinkReceiverModule.Component.Components);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "WriteComponents")]
        public static void StinkReceiver_Component_WriteComponents(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.StinkReceiverModule.Component>.WriteComponents(global::Core.Actors.Modules.StinkReceiverModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "SetComponents")]
        public static void StinkReceiver_Component_SetComponents(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.StinkReceiverModule.Component>.SetComponents(global::Core.Actors.Modules.StinkReceiverModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "ClearComponents")]
        public static void StinkReceiver_Component_ClearComponents(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) => global::Core.Actors.Modules.StinkReceiverModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "Dispose")]
        public static void StinkReceiver_Component_Dispose(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "Serialize")]
        public static void StinkReceiver_Component_Serialize(ref global::Core.Actors.Modules.StinkReceiverModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= WetModule =================
        [Restores("Core.Actors.Modules.WetModule", ".ctor")]
        public static void Wet_Ctor(global::Core.Actors.Modules.WetModule self) => self.Name = "Wet";

        [Restores("Core.Actors.Modules.WetModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.WetModule.Component> Wet_get_Components() => global::Core.Actors.Modules.WetModule.Component.Components;

        [Restores("Core.Actors.Modules.WetModule", "get_Id")]
        public static string Wet_get_Id(global::Core.Actors.Modules.WetModule self) => self.Name;

        [Restores("Core.Actors.Modules.WetModule", "InitInternal")]
        public static void Wet_InitInternal(global::Core.Actors.Modules.WetModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.WetModule.Component { Source = self };
            global::Core.Actors.Modules.WetModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- WetModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.WetModule/Component", ".cctor")]
        public static void Wet_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.WetModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.WetModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.WetModule/Component", "get_SystemType")]
        public static Type Wet_Component_SystemType(ref global::Core.Actors.Modules.WetModule.Component self) => typeof(global::Core.Actors.Modules.WetModule.Component);

        [Restores("Core.Actors.Modules.WetModule/Component", "TryGet")]
        public static bool Wet_Component_TryGet(ref global::Core.Actors.Modules.WetModule.Component self, int a_actorId) => global::Core.Actors.Modules.WetModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.WetModule/Component", "Remove")]
        public static void Wet_Component_Remove(ref global::Core.Actors.Modules.WetModule.Component self, int a_actorId) => global::Core.Actors.Modules.WetModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.WetModule/Component", "Add")]
        public static void Wet_Component_Add(ref global::Core.Actors.Modules.WetModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.WetModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.WetModule/Component", "Commit")]
        public static void Wet_Component_Commit(ref global::Core.Actors.Modules.WetModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.WetModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.WetModule/Component", "TryGetInChildren")]
        public static bool Wet_Component_TryGetInChildren(ref global::Core.Actors.Modules.WetModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.WetModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.WetModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.WetModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Wet_Component_GetComponentsCopy(ref global::Core.Actors.Modules.WetModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.WetModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.WetModule.Component.Components);

        [Restores("Core.Actors.Modules.WetModule/Component", "WriteComponents")]
        public static void Wet_Component_WriteComponents(ref global::Core.Actors.Modules.WetModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.WetModule.Component>.WriteComponents(global::Core.Actors.Modules.WetModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.WetModule/Component", "SetComponents")]
        public static void Wet_Component_SetComponents(ref global::Core.Actors.Modules.WetModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.WetModule.Component>.SetComponents(global::Core.Actors.Modules.WetModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.WetModule/Component", "ClearComponents")]
        public static void Wet_Component_ClearComponents(ref global::Core.Actors.Modules.WetModule.Component self) => global::Core.Actors.Modules.WetModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.WetModule/Component", "Dispose")]
        public static void Wet_Component_Dispose(ref global::Core.Actors.Modules.WetModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.WetModule/Component", "Serialize")]
        public static void Wet_Component_Serialize(ref global::Core.Actors.Modules.WetModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.WetModule/Component", "SerializeChild")]
        public static void Wet_Component_SerializeChild(ref global::Core.Actors.Modules.WetModule.Component self, Serializer a_serializer) {
            a_serializer.AddBool(87, ref self.IsWet, false);
        }

        // ================= PestModule =================
        [Restores("Core.Actors.Modules.PestModule", ".ctor")]
        public static void Pest_Ctor(global::Core.Actors.Modules.PestModule self) => self.Name = "Pest";

        [Restores("Core.Actors.Modules.PestModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PestModule.Component> Pest_get_Components() => global::Core.Actors.Modules.PestModule.Component.Components;

        [Restores("Core.Actors.Modules.PestModule", "get_Id")]
        public static string Pest_get_Id(global::Core.Actors.Modules.PestModule self) => self.Name;

        [Restores("Core.Actors.Modules.PestModule", "InitInternal")]
        public static void Pest_InitInternal(global::Core.Actors.Modules.PestModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.PestModule.Component { Source = self };
            global::Core.Actors.Modules.PestModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- PestModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PestModule/Component", ".cctor")]
        public static void Pest_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.PestModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.PestModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PestModule/Component", "get_SystemType")]
        public static Type Pest_Component_SystemType(ref global::Core.Actors.Modules.PestModule.Component self) => typeof(global::Core.Actors.Modules.PestModule.Component);

        [Restores("Core.Actors.Modules.PestModule/Component", "TryGet")]
        public static bool Pest_Component_TryGet(ref global::Core.Actors.Modules.PestModule.Component self, int a_actorId) => global::Core.Actors.Modules.PestModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PestModule/Component", "Remove")]
        public static void Pest_Component_Remove(ref global::Core.Actors.Modules.PestModule.Component self, int a_actorId) => global::Core.Actors.Modules.PestModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PestModule/Component", "Add")]
        public static void Pest_Component_Add(ref global::Core.Actors.Modules.PestModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.PestModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PestModule/Component", "Commit")]
        public static void Pest_Component_Commit(ref global::Core.Actors.Modules.PestModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.PestModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PestModule/Component", "TryGetInChildren")]
        public static bool Pest_Component_TryGetInChildren(ref global::Core.Actors.Modules.PestModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PestModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PestModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PestModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Pest_Component_GetComponentsCopy(ref global::Core.Actors.Modules.PestModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.PestModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PestModule.Component.Components);

        [Restores("Core.Actors.Modules.PestModule/Component", "WriteComponents")]
        public static void Pest_Component_WriteComponents(ref global::Core.Actors.Modules.PestModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.PestModule.Component>.WriteComponents(global::Core.Actors.Modules.PestModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PestModule/Component", "SetComponents")]
        public static void Pest_Component_SetComponents(ref global::Core.Actors.Modules.PestModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.PestModule.Component>.SetComponents(global::Core.Actors.Modules.PestModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PestModule/Component", "ClearComponents")]
        public static void Pest_Component_ClearComponents(ref global::Core.Actors.Modules.PestModule.Component self) => global::Core.Actors.Modules.PestModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PestModule/Component", "Dispose")]
        public static void Pest_Component_Dispose(ref global::Core.Actors.Modules.PestModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PestModule/Component", "Serialize")]
        public static void Pest_Component_Serialize(ref global::Core.Actors.Modules.PestModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PestModule/Component", "SerializeChild")]
        public static void Pest_Component_SerializeChild(ref global::Core.Actors.Modules.PestModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(94, ref self.ShooCount, 0);
            a_serializer.AddInt(94, ref self.SpawnHour, 0);
        }

        [Restores("Core.Actors.Modules.PestModule/Component", "IsValidComponent")]
        public static bool Pest_Component_IsValidComponent(ref global::Core.Actors.Modules.PestModule.Component self) => self.Source != null;

        // ================= WildlifeActorModule =================
        [Restores("Core.Actors.Modules.WildlifeActorModule", ".ctor")]
        public static void WildlifeActor_Ctor(global::Core.Actors.Modules.WildlifeActorModule self) {
            self.Name = "Wildlife Actor";
            self.minWanderTime = 1f;
            self.maxWanderTime = 8f;
            self.wanderDistance = 4f;
            self.bCanFlee = true;
            self.bCanEscape = true;
            self.fleeMinTime = 1.5f;
            self.fleeMaxTime = 2.5f;
            self.escapeThresholdSq = 1.6f;
            self.followDesiredDist = 1f;
            self.followTimeMinMax = new Vector2(1.5f, 6f);
            self.followTimeCooldown = new Vector2(2f, 5f);
        }

        [Restores("Core.Actors.Modules.WildlifeActorModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.WildlifeActorModule.Component> WildlifeActor_get_Components() => global::Core.Actors.Modules.WildlifeActorModule.Component.Components;

        [Restores("Core.Actors.Modules.WildlifeActorModule", "get_Id")]
        public static string WildlifeActor_get_Id(global::Core.Actors.Modules.WildlifeActorModule self) => self.Name;

        [Restores("Core.Actors.Modules.WildlifeActorModule", "InitInternal")]
        public static void WildlifeActor_InitInternal(global::Core.Actors.Modules.WildlifeActorModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.WildlifeActorModule.Component { Source = self };
            global::Core.Actors.Modules.WildlifeActorModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- WildlifeActorModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", ".cctor")]
        public static void WildlifeActor_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.WildlifeActorModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.WildlifeActorModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "get_SystemType")]
        public static Type WildlifeActor_Component_SystemType(ref global::Core.Actors.Modules.WildlifeActorModule.Component self) => typeof(global::Core.Actors.Modules.WildlifeActorModule.Component);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "TryGet")]
        public static bool WildlifeActor_Component_TryGet(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, int a_actorId) => global::Core.Actors.Modules.WildlifeActorModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "Remove")]
        public static void WildlifeActor_Component_Remove(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, int a_actorId) => global::Core.Actors.Modules.WildlifeActorModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "Add")]
        public static void WildlifeActor_Component_Add(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.WildlifeActorModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "Commit")]
        public static void WildlifeActor_Component_Commit(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.WildlifeActorModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "TryGetInChildren")]
        public static bool WildlifeActor_Component_TryGetInChildren(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.WildlifeActorModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.WildlifeActorModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> WildlifeActor_Component_GetComponentsCopy(ref global::Core.Actors.Modules.WildlifeActorModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.WildlifeActorModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.WildlifeActorModule.Component.Components);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "WriteComponents")]
        public static void WildlifeActor_Component_WriteComponents(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.WildlifeActorModule.Component>.WriteComponents(global::Core.Actors.Modules.WildlifeActorModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "SetComponents")]
        public static void WildlifeActor_Component_SetComponents(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.WildlifeActorModule.Component>.SetComponents(global::Core.Actors.Modules.WildlifeActorModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "ClearComponents")]
        public static void WildlifeActor_Component_ClearComponents(ref global::Core.Actors.Modules.WildlifeActorModule.Component self) => global::Core.Actors.Modules.WildlifeActorModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "Dispose")]
        public static void WildlifeActor_Component_Dispose(ref global::Core.Actors.Modules.WildlifeActorModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "Serialize")]
        public static void WildlifeActor_Component_Serialize(ref global::Core.Actors.Modules.WildlifeActorModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.WildlifeActorModule/Component", "IsValidComponent")]
        public static bool WildlifeActor_Component_IsValidComponent(ref global::Core.Actors.Modules.WildlifeActorModule.Component self) => self.Source != null;

        // ================= ScareWildlifeModule =================
        [Restores("Core.Actors.Modules.ScareWildlifeModule", ".ctor")]
        public static void ScareWildlife_Ctor(global::Core.Actors.Modules.ScareWildlifeModule self) => self.Name = "Scare Wildlife";

        [Restores("Core.Actors.Modules.ScareWildlifeModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ScareWildlifeModule.Component> ScareWildlife_get_Components() => global::Core.Actors.Modules.ScareWildlifeModule.Component.Components;

        [Restores("Core.Actors.Modules.ScareWildlifeModule", "get_Id")]
        public static string ScareWildlife_get_Id(global::Core.Actors.Modules.ScareWildlifeModule self) => self.Name;

        [Restores("Core.Actors.Modules.ScareWildlifeModule", "InitInternal")]
        public static void ScareWildlife_InitInternal(global::Core.Actors.Modules.ScareWildlifeModule self, Actor a_actor) =>
            global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.Add(a_actor.Id, default(global::Core.Actors.Modules.ScareWildlifeModule.Component), false, false);

        // ---- ScareWildlifeModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", ".cctor")]
        public static void ScareWildlife_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ScareWildlifeModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ScareWildlifeModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "get_SystemType")]
        public static Type ScareWildlife_Component_SystemType(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self) => typeof(global::Core.Actors.Modules.ScareWildlifeModule.Component);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "TryGet")]
        public static bool ScareWildlife_Component_TryGet(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, int a_actorId) => global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "Remove")]
        public static void ScareWildlife_Component_Remove(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, int a_actorId) => global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "Add")]
        public static void ScareWildlife_Component_Add(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "Commit")]
        public static void ScareWildlife_Component_Commit(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "TryGetInChildren")]
        public static bool ScareWildlife_Component_TryGetInChildren(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ScareWildlifeModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ScareWildlife_Component_GetComponentsCopy(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.ScareWildlifeModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ScareWildlifeModule.Component.Components);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "WriteComponents")]
        public static void ScareWildlife_Component_WriteComponents(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.ScareWildlifeModule.Component>.WriteComponents(global::Core.Actors.Modules.ScareWildlifeModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "SetComponents")]
        public static void ScareWildlife_Component_SetComponents(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.ScareWildlifeModule.Component>.SetComponents(global::Core.Actors.Modules.ScareWildlifeModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "ClearComponents")]
        public static void ScareWildlife_Component_ClearComponents(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self) => global::Core.Actors.Modules.ScareWildlifeModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ScareWildlifeModule/Component", "Dispose")]
        public static void ScareWildlife_Component_Dispose(ref global::Core.Actors.Modules.ScareWildlifeModule.Component self) => self.Commit(true);

        // ================= BubbleMoundModule =================
        [Restores("Core.Actors.Modules.BubbleMoundModule", ".ctor")]
        public static void BubbleMound_Ctor(global::Core.Actors.Modules.BubbleMoundModule self) {
            self.Name = "BubbleMound";
            self.MinRadius = 0.2f;
            self.MaxRadius = 2f;
            self.MinDecayDelay = 0.25f;
            self.MaxDecayDelay = 3f;
            self.TimeLength = 0.5f;
        }

        [Restores("Core.Actors.Modules.BubbleMoundModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.BubbleMoundModule.Component> BubbleMound_get_Components() => global::Core.Actors.Modules.BubbleMoundModule.Component.Components;

        [Restores("Core.Actors.Modules.BubbleMoundModule", "get_Id")]
        public static string BubbleMound_get_Id(global::Core.Actors.Modules.BubbleMoundModule self) => self.Name;

        [Restores("Core.Actors.Modules.BubbleMoundModule", "InitInternal")]
        public static void BubbleMound_InitInternal(global::Core.Actors.Modules.BubbleMoundModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.BubbleMoundModule.Component { Source = self };
            global::Core.Actors.Modules.BubbleMoundModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- BubbleMoundModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", ".cctor")]
        public static void BubbleMound_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.BubbleMoundModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.BubbleMoundModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "get_SystemType")]
        public static Type BubbleMound_Component_SystemType(ref global::Core.Actors.Modules.BubbleMoundModule.Component self) => typeof(global::Core.Actors.Modules.BubbleMoundModule.Component);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "TryGet")]
        public static bool BubbleMound_Component_TryGet(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, int a_actorId) => global::Core.Actors.Modules.BubbleMoundModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "Remove")]
        public static void BubbleMound_Component_Remove(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, int a_actorId) => global::Core.Actors.Modules.BubbleMoundModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "Add")]
        public static void BubbleMound_Component_Add(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.BubbleMoundModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "Commit")]
        public static void BubbleMound_Component_Commit(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.BubbleMoundModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "TryGetInChildren")]
        public static bool BubbleMound_Component_TryGetInChildren(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.BubbleMoundModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.BubbleMoundModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> BubbleMound_Component_GetComponentsCopy(ref global::Core.Actors.Modules.BubbleMoundModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.BubbleMoundModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.BubbleMoundModule.Component.Components);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "WriteComponents")]
        public static void BubbleMound_Component_WriteComponents(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.BubbleMoundModule.Component>.WriteComponents(global::Core.Actors.Modules.BubbleMoundModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "SetComponents")]
        public static void BubbleMound_Component_SetComponents(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.BubbleMoundModule.Component>.SetComponents(global::Core.Actors.Modules.BubbleMoundModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "ClearComponents")]
        public static void BubbleMound_Component_ClearComponents(ref global::Core.Actors.Modules.BubbleMoundModule.Component self) => global::Core.Actors.Modules.BubbleMoundModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "Dispose")]
        public static void BubbleMound_Component_Dispose(ref global::Core.Actors.Modules.BubbleMoundModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "Serialize")]
        public static void BubbleMound_Component_Serialize(ref global::Core.Actors.Modules.BubbleMoundModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= SpawnerModule =================
        [Restores("Core.Actors.Modules.Spawning.SpawnerModule", ".ctor")]
        public static void Spawner_Ctor(global::Core.Actors.Modules.Spawning.SpawnerModule self) {
            self.Name = "Spawner";
            self.InTime_Minutes = 1;
            self.OutTime_Minutes = 1;
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnerModule.Component> Spawner_get_Components() => global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components;

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule", "InitInternal")]
        public static void Spawner_InitInternal(global::Core.Actors.Modules.Spawning.SpawnerModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.Spawning.SpawnerModule.Component { Source = self };
            global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- SpawnerModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", ".cctor")]
        public static void Spawner_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "get_SystemType")]
        public static Type Spawner_Component_SystemType(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self) => typeof(global::Core.Actors.Modules.Spawning.SpawnerModule.Component);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "TryGet")]
        public static bool Spawner_Component_TryGet(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, int a_actorId) => global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "Remove")]
        public static void Spawner_Component_Remove(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, int a_actorId) => global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "Add")]
        public static void Spawner_Component_Add(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "Commit")]
        public static void Spawner_Component_Commit(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "TryGetInChildren")]
        public static bool Spawner_Component_TryGetInChildren(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.Spawning.SpawnerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Spawner_Component_GetComponentsCopy(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnerModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "WriteComponents")]
        public static void Spawner_Component_WriteComponents(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnerModule.Component>.WriteComponents(global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "SetComponents")]
        public static void Spawner_Component_SetComponents(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnerModule.Component>.SetComponents(global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "ClearComponents")]
        public static void Spawner_Component_ClearComponents(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self) => global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "Dispose")]
        public static void Spawner_Component_Dispose(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.Spawning.SpawnerModule/Component", "Serialize")]
        public static void Spawner_Component_Serialize(ref global::Core.Actors.Modules.Spawning.SpawnerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= SpawnHubModule =================
        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule", ".ctor")]
        public static void SpawnHub_Ctor(global::Core.Actors.Modules.Spawning.SpawnHubModule self) => self.Name = "Spawn Hub";

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnHubModule.Component> SpawnHub_get_Components() => global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components;

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule", "InitInternal")]
        public static void SpawnHub_InitInternal(global::Core.Actors.Modules.Spawning.SpawnHubModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.Spawning.SpawnHubModule.Component { Source = self };
            global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- SpawnHubModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", ".cctor")]
        public static void SpawnHub_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnHubModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "get_SystemType")]
        public static Type SpawnHub_Component_SystemType(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self) => typeof(global::Core.Actors.Modules.Spawning.SpawnHubModule.Component);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "TryGet")]
        public static bool SpawnHub_Component_TryGet(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, int a_actorId) => global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "Remove")]
        public static void SpawnHub_Component_Remove(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, int a_actorId) => global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "Add")]
        public static void SpawnHub_Component_Add(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "Commit")]
        public static void SpawnHub_Component_Commit(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "TryGetInChildren")]
        public static bool SpawnHub_Component_TryGetInChildren(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.Spawning.SpawnHubModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SpawnHub_Component_GetComponentsCopy(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnHubModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "WriteComponents")]
        public static void SpawnHub_Component_WriteComponents(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnHubModule.Component>.WriteComponents(global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "SetComponents")]
        public static void SpawnHub_Component_SetComponents(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnHubModule.Component>.SetComponents(global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "ClearComponents")]
        public static void SpawnHub_Component_ClearComponents(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self) => global::Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "Dispose")]
        public static void SpawnHub_Component_Dispose(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "Serialize")]
        public static void SpawnHub_Component_Serialize(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= SpawnZoneModule =================
        [Restores("Core.Actors.Modules.SpawnZoneModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.SpawnZoneModule.Component> SpawnZone_get_Components() => global::Core.Actors.Modules.SpawnZoneModule.Component.Components;

        [Restores("Core.Actors.Modules.SpawnZoneModule", "InitInternal")]
        public static void SpawnZone_InitInternal(global::Core.Actors.Modules.SpawnZoneModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.SpawnZoneModule.Component { Source = self, LastSpawnHour = new List<int>(global::Core.Actors.Modules.SpawnZoneModule.__f_m_spawnInfos(self).Length) };
            global::Core.Actors.Modules.SpawnZoneModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- SpawnZoneModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", ".cctor")]
        public static void SpawnZone_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.SpawnZoneModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.SpawnZoneModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "get_SystemType")]
        public static Type SpawnZone_Component_SystemType(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) => typeof(global::Core.Actors.Modules.SpawnZoneModule.Component);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "TryGet")]
        public static bool SpawnZone_Component_TryGet(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, int a_actorId) => global::Core.Actors.Modules.SpawnZoneModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "Remove")]
        public static void SpawnZone_Component_Remove(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, int a_actorId) => global::Core.Actors.Modules.SpawnZoneModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "Add")]
        public static void SpawnZone_Component_Add(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.SpawnZoneModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "Commit")]
        public static void SpawnZone_Component_Commit(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.SpawnZoneModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "TryGetInChildren")]
        public static bool SpawnZone_Component_TryGetInChildren(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.SpawnZoneModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.SpawnZoneModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SpawnZone_Component_GetComponentsCopy(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.SpawnZoneModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.SpawnZoneModule.Component.Components);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "WriteComponents")]
        public static void SpawnZone_Component_WriteComponents(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.SpawnZoneModule.Component>.WriteComponents(global::Core.Actors.Modules.SpawnZoneModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "SetComponents")]
        public static void SpawnZone_Component_SetComponents(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.SpawnZoneModule.Component>.SetComponents(global::Core.Actors.Modules.SpawnZoneModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "ClearComponents")]
        public static void SpawnZone_Component_ClearComponents(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) => global::Core.Actors.Modules.SpawnZoneModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "Dispose")]
        public static void SpawnZone_Component_Dispose(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "Serialize")]
        public static void SpawnZone_Component_Serialize(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "SerializeChild")]
        public static void SpawnZone_Component_SerializeChild(ref global::Core.Actors.Modules.SpawnZoneModule.Component self, Serializer a_serializer) {
            var defaultValue = Serializer.__f_m_isReading(a_serializer) ? new List<int>() : null;
            a_serializer.AddListInt(14, ref self.LastSpawnHour, defaultValue);
        }

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "IsValidComponent")]
        public static bool SpawnZone_Component_IsValidComponent(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) => self.Source != null;

        // ================= SpawnableTargetModule =================
        [Restores("Core.Spawning.SpawnableTargetModule", ".ctor")]
        public static void SpawnableTarget_Ctor(global::Core.Spawning.SpawnableTargetModule self) => self.Name = "Colour";

        [Restores("Core.Spawning.SpawnableTargetModule", "get_Components")]
        public static ComponentCollection<global::Core.Spawning.SpawnableTargetModule.Component> SpawnableTarget_get_Components() => global::Core.Spawning.SpawnableTargetModule.Component.Components;

        [Restores("Core.Spawning.SpawnableTargetModule", "get_Id")]
        public static string SpawnableTarget_get_Id(global::Core.Spawning.SpawnableTargetModule self) => self.Name;

        [Restores("Core.Spawning.SpawnableTargetModule", "InitInternal")]
        public static void SpawnableTarget_InitInternal(global::Core.Spawning.SpawnableTargetModule self, Actor a_actor) {
            var component = new global::Core.Spawning.SpawnableTargetModule.Component { Source = self };
            global::Core.Spawning.SpawnableTargetModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- SpawnableTargetModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Spawning.SpawnableTargetModule/Component", ".cctor")]
        public static void SpawnableTarget_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Spawning.SpawnableTargetModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Spawning.SpawnableTargetModule.Component.Components = collection;
        }

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "get_SystemType")]
        public static Type SpawnableTarget_Component_SystemType(ref global::Core.Spawning.SpawnableTargetModule.Component self) => typeof(global::Core.Spawning.SpawnableTargetModule.Component);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "TryGet")]
        public static bool SpawnableTarget_Component_TryGet(ref global::Core.Spawning.SpawnableTargetModule.Component self, int a_actorId) => global::Core.Spawning.SpawnableTargetModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "Remove")]
        public static void SpawnableTarget_Component_Remove(ref global::Core.Spawning.SpawnableTargetModule.Component self, int a_actorId) => global::Core.Spawning.SpawnableTargetModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "Add")]
        public static void SpawnableTarget_Component_Add(ref global::Core.Spawning.SpawnableTargetModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Spawning.SpawnableTargetModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "Commit")]
        public static void SpawnableTarget_Component_Commit(ref global::Core.Spawning.SpawnableTargetModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Spawning.SpawnableTargetModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "TryGetInChildren")]
        public static bool SpawnableTarget_Component_TryGetInChildren(ref global::Core.Spawning.SpawnableTargetModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Spawning.SpawnableTargetModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Spawning.SpawnableTargetModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SpawnableTarget_Component_GetComponentsCopy(ref global::Core.Spawning.SpawnableTargetModule.Component self) =>
            ComponentCollection<global::Core.Spawning.SpawnableTargetModule.Component>.GetComponentsCopy(global::Core.Spawning.SpawnableTargetModule.Component.Components);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "WriteComponents")]
        public static void SpawnableTarget_Component_WriteComponents(ref global::Core.Spawning.SpawnableTargetModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Spawning.SpawnableTargetModule.Component>.WriteComponents(global::Core.Spawning.SpawnableTargetModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "SetComponents")]
        public static void SpawnableTarget_Component_SetComponents(ref global::Core.Spawning.SpawnableTargetModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Spawning.SpawnableTargetModule.Component>.SetComponents(global::Core.Spawning.SpawnableTargetModule.Component.Components, a_components);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "ClearComponents")]
        public static void SpawnableTarget_Component_ClearComponents(ref global::Core.Spawning.SpawnableTargetModule.Component self) => global::Core.Spawning.SpawnableTargetModule.Component.Components.ClearComponents();

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "Dispose")]
        public static void SpawnableTarget_Component_Dispose(ref global::Core.Spawning.SpawnableTargetModule.Component self) => self.Commit(true);

        [Restores("Core.Spawning.SpawnableTargetModule/Component", "IsValidComponent")]
        public static bool SpawnableTarget_Component_IsValidComponent(ref global::Core.Spawning.SpawnableTargetModule.Component self) => self.Source != null;

        // ================= GridEmitModuleProvider =================
        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider", ".ctor")]
        public static void GridEmit_Ctor(global::Core.Actors.GridEmit.GridEmitModuleProvider self) => self.Name = "Grid Emit Provider";

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider", "get_Components")]
        public static ComponentCollection<global::Core.Actors.GridEmit.GridEmitModuleProvider.Component> GridEmit_get_Components() => global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components;

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider", "get_Id")]
        public static string GridEmit_get_Id(global::Core.Actors.GridEmit.GridEmitModuleProvider self) => self.Name;

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider", "InitInternal")]
        public static void GridEmit_InitInternal(global::Core.Actors.GridEmit.GridEmitModuleProvider self, Actor a_actor) {
            var component = new global::Core.Actors.GridEmit.GridEmitModuleProvider.Component { Source = self };
            global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- GridEmitModuleProvider.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", ".cctor")]
        public static void GridEmit_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.GridEmit.GridEmitModuleProvider.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components = collection;
        }

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "get_SystemType")]
        public static Type GridEmit_Component_SystemType(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self) => typeof(global::Core.Actors.GridEmit.GridEmitModuleProvider.Component);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "TryGet")]
        public static bool GridEmit_Component_TryGet(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, int a_actorId) => global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "Remove")]
        public static void GridEmit_Component_Remove(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, int a_actorId) => global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "Add")]
        public static void GridEmit_Component_Add(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "Commit")]
        public static void GridEmit_Component_Commit(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "TryGetInChildren")]
        public static bool GridEmit_Component_TryGetInChildren(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.GridEmit.GridEmitModuleProvider.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GridEmit_Component_GetComponentsCopy(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self) =>
            ComponentCollection<global::Core.Actors.GridEmit.GridEmitModuleProvider.Component>.GetComponentsCopy(global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "WriteComponents")]
        public static void GridEmit_Component_WriteComponents(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.GridEmit.GridEmitModuleProvider.Component>.WriteComponents(global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "SetComponents")]
        public static void GridEmit_Component_SetComponents(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.GridEmit.GridEmitModuleProvider.Component>.SetComponents(global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components, a_components);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "ClearComponents")]
        public static void GridEmit_Component_ClearComponents(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self) => global::Core.Actors.GridEmit.GridEmitModuleProvider.Component.Components.ClearComponents();

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "Dispose")]
        public static void GridEmit_Component_Dispose(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self) => self.Commit(true);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "Serialize")]
        public static void GridEmit_Component_Serialize(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "IsValidComponent")]
        public static bool GridEmit_Component_IsValidComponent(ref global::Core.Actors.GridEmit.GridEmitModuleProvider.Component self) => self.Source != null;

        // ================= FluxModule =================
        [Restores("Core.Actors.Modules.FluxModule", ".ctor")]
        public static void Flux_Ctor(global::Core.Actors.Modules.FluxModule self) => self.Name = "Flux";

        [Restores("Core.Actors.Modules.FluxModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.FluxModule.Component> Flux_get_Components() => global::Core.Actors.Modules.FluxModule.Component.Components;

        [Restores("Core.Actors.Modules.FluxModule", "get_Id")]
        public static string Flux_get_Id(global::Core.Actors.Modules.FluxModule self) => self.Name;

        [Restores("Core.Actors.Modules.FluxModule", "InitInternal")]
        public static void Flux_InitInternal(global::Core.Actors.Modules.FluxModule self, Actor a_actor) =>
            global::Core.Actors.Modules.FluxModule.Component.Components.Add(a_actor.Id, default(global::Core.Actors.Modules.FluxModule.Component), true, false);

        // ---- FluxModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.FluxModule/Component", ".cctor")]
        public static void Flux_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.FluxModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.FluxModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.FluxModule/Component", "get_SystemType")]
        public static Type Flux_Component_SystemType(ref global::Core.Actors.Modules.FluxModule.Component self) => typeof(global::Core.Actors.Modules.FluxModule.Component);

        [Restores("Core.Actors.Modules.FluxModule/Component", "TryGet")]
        public static bool Flux_Component_TryGet(ref global::Core.Actors.Modules.FluxModule.Component self, int a_actorId) => global::Core.Actors.Modules.FluxModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.FluxModule/Component", "Remove")]
        public static void Flux_Component_Remove(ref global::Core.Actors.Modules.FluxModule.Component self, int a_actorId) => global::Core.Actors.Modules.FluxModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.FluxModule/Component", "Add")]
        public static void Flux_Component_Add(ref global::Core.Actors.Modules.FluxModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.FluxModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.FluxModule/Component", "Commit")]
        public static void Flux_Component_Commit(ref global::Core.Actors.Modules.FluxModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.FluxModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.FluxModule/Component", "TryGetInChildren")]
        public static bool Flux_Component_TryGetInChildren(ref global::Core.Actors.Modules.FluxModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.FluxModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.FluxModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.FluxModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Flux_Component_GetComponentsCopy(ref global::Core.Actors.Modules.FluxModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.FluxModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.FluxModule.Component.Components);

        [Restores("Core.Actors.Modules.FluxModule/Component", "WriteComponents")]
        public static void Flux_Component_WriteComponents(ref global::Core.Actors.Modules.FluxModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.FluxModule.Component>.WriteComponents(global::Core.Actors.Modules.FluxModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.FluxModule/Component", "SetComponents")]
        public static void Flux_Component_SetComponents(ref global::Core.Actors.Modules.FluxModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.FluxModule.Component>.SetComponents(global::Core.Actors.Modules.FluxModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.FluxModule/Component", "ClearComponents")]
        public static void Flux_Component_ClearComponents(ref global::Core.Actors.Modules.FluxModule.Component self) => global::Core.Actors.Modules.FluxModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.FluxModule/Component", "Dispose")]
        public static void Flux_Component_Dispose(ref global::Core.Actors.Modules.FluxModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.FluxModule/Component", "Serialize")]
        public static void Flux_Component_Serialize(ref global::Core.Actors.Modules.FluxModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= RemoteLogicModule =================
        [Restores("Core.Actors.Modules.RemoteLogicModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.RemoteLogicModule.Component> RemoteLogic_get_Components() => global::Core.Actors.Modules.RemoteLogicModule.Component.Components;

        [Restores("Core.Actors.Modules.RemoteLogicModule", "InitInternal")]
        public static void RemoteLogic_InitInternal(global::Core.Actors.Modules.RemoteLogicModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.RemoteLogicModule.Component { Source = self };
            global::Core.Actors.Modules.RemoteLogicModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- RemoteLogicModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", ".cctor")]
        public static void RemoteLogic_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.RemoteLogicModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.RemoteLogicModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "get_SystemType")]
        public static Type RemoteLogic_Component_SystemType(ref global::Core.Actors.Modules.RemoteLogicModule.Component self) => typeof(global::Core.Actors.Modules.RemoteLogicModule.Component);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "TryGet")]
        public static bool RemoteLogic_Component_TryGet(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, int a_actorId) => global::Core.Actors.Modules.RemoteLogicModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "Remove")]
        public static void RemoteLogic_Component_Remove(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, int a_actorId) => global::Core.Actors.Modules.RemoteLogicModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "Add")]
        public static void RemoteLogic_Component_Add(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.RemoteLogicModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "Commit")]
        public static void RemoteLogic_Component_Commit(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.RemoteLogicModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "TryGetInChildren")]
        public static bool RemoteLogic_Component_TryGetInChildren(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.RemoteLogicModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.RemoteLogicModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> RemoteLogic_Component_GetComponentsCopy(ref global::Core.Actors.Modules.RemoteLogicModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.RemoteLogicModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.RemoteLogicModule.Component.Components);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "WriteComponents")]
        public static void RemoteLogic_Component_WriteComponents(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.RemoteLogicModule.Component>.WriteComponents(global::Core.Actors.Modules.RemoteLogicModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "SetComponents")]
        public static void RemoteLogic_Component_SetComponents(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.RemoteLogicModule.Component>.SetComponents(global::Core.Actors.Modules.RemoteLogicModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "ClearComponents")]
        public static void RemoteLogic_Component_ClearComponents(ref global::Core.Actors.Modules.RemoteLogicModule.Component self) => global::Core.Actors.Modules.RemoteLogicModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "Dispose")]
        public static void RemoteLogic_Component_Dispose(ref global::Core.Actors.Modules.RemoteLogicModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "Serialize")]
        public static void RemoteLogic_Component_Serialize(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "SerializeChild")]
        public static void RemoteLogic_Component_SerializeChild(ref global::Core.Actors.Modules.RemoteLogicModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(66, ref self.Target, 0);
        }

        [Restores("Core.Actors.Modules.RemoteLogicModule/Component", "IsValidComponent")]
        public static bool RemoteLogic_Component_IsValidComponent(ref global::Core.Actors.Modules.RemoteLogicModule.Component self) => self.Source != null;

        // ================= ActorEventModule =================
        [Restores("Core.Actors.Modules.ActorEventModule", ".ctor")]
        public static void ActorEvent_Ctor(global::Core.Actors.Modules.ActorEventModule self) => self.Name = "Actor Events";

        [Restores("Core.Actors.Modules.ActorEventModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ActorEventModule.Component> ActorEvent_get_Components() => global::Core.Actors.Modules.ActorEventModule.Component.Components;

        [Restores("Core.Actors.Modules.ActorEventModule", "get_Id")]
        public static string ActorEvent_get_Id(global::Core.Actors.Modules.ActorEventModule self) => self.Name;

        [Restores("Core.Actors.Modules.ActorEventModule", "InitInternal")]
        public static void ActorEvent_InitInternal(global::Core.Actors.Modules.ActorEventModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.ActorEventModule.Component { Source = self, Events = new List<global::Core.Actors.ActorEventSO.Instance>(), QueuedEvents = new List<global::Core.Actors.ActorEventSO.Instance>() };
            global::Core.Actors.Modules.ActorEventModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- ActorEventModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActorEventModule/Component", ".cctor")]
        public static void ActorEvent_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ActorEventModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ActorEventModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "get_SystemType")]
        public static Type ActorEvent_Component_SystemType(ref global::Core.Actors.Modules.ActorEventModule.Component self) => typeof(global::Core.Actors.Modules.ActorEventModule.Component);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "TryGet")]
        public static bool ActorEvent_Component_TryGet(ref global::Core.Actors.Modules.ActorEventModule.Component self, int a_actorId) => global::Core.Actors.Modules.ActorEventModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "Remove")]
        public static void ActorEvent_Component_Remove(ref global::Core.Actors.Modules.ActorEventModule.Component self, int a_actorId) => global::Core.Actors.Modules.ActorEventModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "Add")]
        public static void ActorEvent_Component_Add(ref global::Core.Actors.Modules.ActorEventModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.ActorEventModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "Commit")]
        public static void ActorEvent_Component_Commit(ref global::Core.Actors.Modules.ActorEventModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.ActorEventModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "TryGetInChildren")]
        public static bool ActorEvent_Component_TryGetInChildren(ref global::Core.Actors.Modules.ActorEventModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ActorEventModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ActorEventModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActorEvent_Component_GetComponentsCopy(ref global::Core.Actors.Modules.ActorEventModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ActorEventModule.Component.Components);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "WriteComponents")]
        public static void ActorEvent_Component_WriteComponents(ref global::Core.Actors.Modules.ActorEventModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventModule.Component>.WriteComponents(global::Core.Actors.Modules.ActorEventModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "SetComponents")]
        public static void ActorEvent_Component_SetComponents(ref global::Core.Actors.Modules.ActorEventModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventModule.Component>.SetComponents(global::Core.Actors.Modules.ActorEventModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "ClearComponents")]
        public static void ActorEvent_Component_ClearComponents(ref global::Core.Actors.Modules.ActorEventModule.Component self) => global::Core.Actors.Modules.ActorEventModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "Dispose")]
        public static void ActorEvent_Component_Dispose(ref global::Core.Actors.Modules.ActorEventModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "Serialize")]
        public static void ActorEvent_Component_Serialize(ref global::Core.Actors.Modules.ActorEventModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.ActorEventModule/Component", "IsValidComponent")]
        public static bool ActorEvent_Component_IsValidComponent(ref global::Core.Actors.Modules.ActorEventModule.Component self) => self.Source != null;

        // ================= ActorEventProxyProviderModule =================
        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule", ".ctor")]
        public static void ActorEventProxyProvider_Ctor(global::Core.Actors.Modules.ActorEventProxyProviderModule self) => self.Name = "Actor Event Proxy Provider";

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ActorEventProxyProviderModule.Component> ActorEventProxyProvider_get_Components() => global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components;

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule", "get_Id")]
        public static string ActorEventProxyProvider_get_Id(global::Core.Actors.Modules.ActorEventProxyProviderModule self) => self.Name;

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule", "InitInternal")]
        public static void ActorEventProxyProvider_InitInternal(global::Core.Actors.Modules.ActorEventProxyProviderModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.ActorEventProxyProviderModule.Component { Source = self };
            global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- ActorEventProxyProviderModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", ".cctor")]
        public static void ActorEventProxyProvider_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ActorEventProxyProviderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "get_SystemType")]
        public static Type ActorEventProxyProvider_Component_SystemType(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self) => typeof(global::Core.Actors.Modules.ActorEventProxyProviderModule.Component);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "TryGet")]
        public static bool ActorEventProxyProvider_Component_TryGet(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, int a_actorId) => global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "Remove")]
        public static void ActorEventProxyProvider_Component_Remove(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, int a_actorId) => global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "Add")]
        public static void ActorEventProxyProvider_Component_Add(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "Commit")]
        public static void ActorEventProxyProvider_Component_Commit(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "TryGetInChildren")]
        public static bool ActorEventProxyProvider_Component_TryGetInChildren(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ActorEventProxyProviderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActorEventProxyProvider_Component_GetComponentsCopy(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventProxyProviderModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "WriteComponents")]
        public static void ActorEventProxyProvider_Component_WriteComponents(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventProxyProviderModule.Component>.WriteComponents(global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "SetComponents")]
        public static void ActorEventProxyProvider_Component_SetComponents(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.ActorEventProxyProviderModule.Component>.SetComponents(global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "ClearComponents")]
        public static void ActorEventProxyProvider_Component_ClearComponents(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self) => global::Core.Actors.Modules.ActorEventProxyProviderModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "Dispose")]
        public static void ActorEventProxyProvider_Component_Dispose(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.ActorEventProxyProviderModule/Component", "IsValidComponent")]
        public static bool ActorEventProxyProvider_Component_IsValidComponent(ref global::Core.Actors.Modules.ActorEventProxyProviderModule.Component self) => self.Source != null;

        // ================= AudioEventModule =================
        [Restores("Core.Actors.Modules.AudioEventModule", ".ctor")]
        public static void AudioEvent_Ctor(global::Core.Actors.Modules.AudioEventModule self) => self.Name = "Audio Event";

        [Restores("Core.Actors.Modules.AudioEventModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.AudioEventModule.Component> AudioEvent_get_Components() => global::Core.Actors.Modules.AudioEventModule.Component.Components;

        [Restores("Core.Actors.Modules.AudioEventModule", "get_Id")]
        public static string AudioEvent_get_Id(global::Core.Actors.Modules.AudioEventModule self) => self.Name;

        [Restores("Core.Actors.Modules.AudioEventModule", "InitInternal")]
        public static void AudioEvent_InitInternal(global::Core.Actors.Modules.AudioEventModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.AudioEventModule.Component { Source = self };
            global::Core.Actors.Modules.AudioEventModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- AudioEventModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.AudioEventModule/Component", ".cctor")]
        public static void AudioEvent_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.AudioEventModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.AudioEventModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "get_SystemType")]
        public static Type AudioEvent_Component_SystemType(ref global::Core.Actors.Modules.AudioEventModule.Component self) => typeof(global::Core.Actors.Modules.AudioEventModule.Component);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "TryGet")]
        public static bool AudioEvent_Component_TryGet(ref global::Core.Actors.Modules.AudioEventModule.Component self, int a_actorId) => global::Core.Actors.Modules.AudioEventModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "Remove")]
        public static void AudioEvent_Component_Remove(ref global::Core.Actors.Modules.AudioEventModule.Component self, int a_actorId) => global::Core.Actors.Modules.AudioEventModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "Add")]
        public static void AudioEvent_Component_Add(ref global::Core.Actors.Modules.AudioEventModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.AudioEventModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "Commit")]
        public static void AudioEvent_Component_Commit(ref global::Core.Actors.Modules.AudioEventModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.AudioEventModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "TryGetInChildren")]
        public static bool AudioEvent_Component_TryGetInChildren(ref global::Core.Actors.Modules.AudioEventModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.AudioEventModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.AudioEventModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> AudioEvent_Component_GetComponentsCopy(ref global::Core.Actors.Modules.AudioEventModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.AudioEventModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.AudioEventModule.Component.Components);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "WriteComponents")]
        public static void AudioEvent_Component_WriteComponents(ref global::Core.Actors.Modules.AudioEventModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.AudioEventModule.Component>.WriteComponents(global::Core.Actors.Modules.AudioEventModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "SetComponents")]
        public static void AudioEvent_Component_SetComponents(ref global::Core.Actors.Modules.AudioEventModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.AudioEventModule.Component>.SetComponents(global::Core.Actors.Modules.AudioEventModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "ClearComponents")]
        public static void AudioEvent_Component_ClearComponents(ref global::Core.Actors.Modules.AudioEventModule.Component self) => global::Core.Actors.Modules.AudioEventModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "Dispose")]
        public static void AudioEvent_Component_Dispose(ref global::Core.Actors.Modules.AudioEventModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "IsValidComponent")]
        public static bool AudioEvent_Component_IsValidComponent(ref global::Core.Actors.Modules.AudioEventModule.Component self) => self.Source != null;

        // ================= ForceVisualVisibleModule =================
        [Restores("Core.Actors.Modules.ForceVisualVisibleModule", ".ctor")]
        public static void ForceVisualVisible_Ctor(global::Core.Actors.Modules.ForceVisualVisibleModule self) => self.Name = "ForceVisualVisible";

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ForceVisualVisibleModule.Component> ForceVisualVisible_get_Components() => global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components;

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule", "InitInternal")]
        public static void ForceVisualVisible_InitInternal(global::Core.Actors.Modules.ForceVisualVisibleModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.ForceVisualVisibleModule.Component { Source = self };
            global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- ForceVisualVisibleModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", ".cctor")]
        public static void ForceVisualVisible_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ForceVisualVisibleModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "get_SystemType")]
        public static Type ForceVisualVisible_Component_SystemType(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self) => typeof(global::Core.Actors.Modules.ForceVisualVisibleModule.Component);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "TryGet")]
        public static bool ForceVisualVisible_Component_TryGet(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, int a_actorId) => global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "Remove")]
        public static void ForceVisualVisible_Component_Remove(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, int a_actorId) => global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "Add")]
        public static void ForceVisualVisible_Component_Add(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "Commit")]
        public static void ForceVisualVisible_Component_Commit(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "TryGetInChildren")]
        public static bool ForceVisualVisible_Component_TryGetInChildren(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ForceVisualVisibleModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ForceVisualVisible_Component_GetComponentsCopy(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.ForceVisualVisibleModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "WriteComponents")]
        public static void ForceVisualVisible_Component_WriteComponents(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.ForceVisualVisibleModule.Component>.WriteComponents(global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "SetComponents")]
        public static void ForceVisualVisible_Component_SetComponents(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.ForceVisualVisibleModule.Component>.SetComponents(global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "ClearComponents")]
        public static void ForceVisualVisible_Component_ClearComponents(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self) => global::Core.Actors.Modules.ForceVisualVisibleModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "Dispose")]
        public static void ForceVisualVisible_Component_Dispose(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "IsValidComponent")]
        public static bool ForceVisualVisible_Component_IsValidComponent(ref global::Core.Actors.Modules.ForceVisualVisibleModule.Component self) => self.Source != null;

        // ================= VisBlockerModule =================
        [Restores("Core.Actors.Modules.VisBlockerModule", ".ctor")]
        public static void VisBlocker_Ctor(global::Core.Actors.Modules.VisBlockerModule self) {
            self.Name = "Visibility Blocking";
            self.m_blockerCellDistance = 3;
        }

        [Restores("Core.Actors.Modules.VisBlockerModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.VisBlockerModule.Component> VisBlocker_get_Components() => global::Core.Actors.Modules.VisBlockerModule.Component.Components;

        [Restores("Core.Actors.Modules.VisBlockerModule", "get_Id")]
        public static string VisBlocker_get_Id(global::Core.Actors.Modules.VisBlockerModule self) => self.Name;

        [Restores("Core.Actors.Modules.VisBlockerModule", "InitInternal")]
        public static void VisBlocker_InitInternal(global::Core.Actors.Modules.VisBlockerModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.VisBlockerModule.Component { Source = self };
            global::Core.Actors.Modules.VisBlockerModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- VisBlockerModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.VisBlockerModule/Component", ".cctor")]
        public static void VisBlocker_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.VisBlockerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.VisBlockerModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "get_SystemType")]
        public static Type VisBlocker_Component_SystemType(ref global::Core.Actors.Modules.VisBlockerModule.Component self) => typeof(global::Core.Actors.Modules.VisBlockerModule.Component);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "TryGet")]
        public static bool VisBlocker_Component_TryGet(ref global::Core.Actors.Modules.VisBlockerModule.Component self, int a_actorId) => global::Core.Actors.Modules.VisBlockerModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "Remove")]
        public static void VisBlocker_Component_Remove(ref global::Core.Actors.Modules.VisBlockerModule.Component self, int a_actorId) => global::Core.Actors.Modules.VisBlockerModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "Add")]
        public static void VisBlocker_Component_Add(ref global::Core.Actors.Modules.VisBlockerModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.VisBlockerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "Commit")]
        public static void VisBlocker_Component_Commit(ref global::Core.Actors.Modules.VisBlockerModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.VisBlockerModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "TryGetInChildren")]
        public static bool VisBlocker_Component_TryGetInChildren(ref global::Core.Actors.Modules.VisBlockerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.VisBlockerModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.VisBlockerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> VisBlocker_Component_GetComponentsCopy(ref global::Core.Actors.Modules.VisBlockerModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.VisBlockerModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.VisBlockerModule.Component.Components);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "WriteComponents")]
        public static void VisBlocker_Component_WriteComponents(ref global::Core.Actors.Modules.VisBlockerModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.VisBlockerModule.Component>.WriteComponents(global::Core.Actors.Modules.VisBlockerModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "SetComponents")]
        public static void VisBlocker_Component_SetComponents(ref global::Core.Actors.Modules.VisBlockerModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.VisBlockerModule.Component>.SetComponents(global::Core.Actors.Modules.VisBlockerModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "ClearComponents")]
        public static void VisBlocker_Component_ClearComponents(ref global::Core.Actors.Modules.VisBlockerModule.Component self) => global::Core.Actors.Modules.VisBlockerModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "Dispose")]
        public static void VisBlocker_Component_Dispose(ref global::Core.Actors.Modules.VisBlockerModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "IsValidComponent")]
        public static bool VisBlocker_Component_IsValidComponent(ref global::Core.Actors.Modules.VisBlockerModule.Component self) => self.Source != null;

        // ================= TodoPinModule =================
        [Restores("Core.Todo.TodoPinModule", ".ctor")]
        public static void TodoPin_Ctor(global::Core.Todo.TodoPinModule self) => self.Name = "Todo Pin Module";

        [Restores("Core.Todo.TodoPinModule", "get_Components")]
        public static ComponentCollection<global::Core.Todo.TodoPinModule.Component> TodoPin_get_Components() => global::Core.Todo.TodoPinModule.Component.Components;

        [Restores("Core.Todo.TodoPinModule", "get_Id")]
        public static string TodoPin_get_Id(global::Core.Todo.TodoPinModule self) => self.Name;

        [Restores("Core.Todo.TodoPinModule", "InitInternal")]
        public static void TodoPin_InitInternal(global::Core.Todo.TodoPinModule self, Actor a_actor) =>
            global::Core.Todo.TodoPinModule.Component.Components.Add(a_actor.Id, default(global::Core.Todo.TodoPinModule.Component), false, false);

        // ---- TodoPinModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Todo.TodoPinModule/Component", ".cctor")]
        public static void TodoPin_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Todo.TodoPinModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Todo.TodoPinModule.Component.Components = collection;
        }

        [Restores("Core.Todo.TodoPinModule/Component", "get_SystemType")]
        public static Type TodoPin_Component_SystemType(ref global::Core.Todo.TodoPinModule.Component self) => typeof(global::Core.Todo.TodoPinModule.Component);

        [Restores("Core.Todo.TodoPinModule/Component", "TryGet")]
        public static bool TodoPin_Component_TryGet(ref global::Core.Todo.TodoPinModule.Component self, int a_actorId) => global::Core.Todo.TodoPinModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Todo.TodoPinModule/Component", "Remove")]
        public static void TodoPin_Component_Remove(ref global::Core.Todo.TodoPinModule.Component self, int a_actorId) => global::Core.Todo.TodoPinModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Todo.TodoPinModule/Component", "Add")]
        public static void TodoPin_Component_Add(ref global::Core.Todo.TodoPinModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Todo.TodoPinModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Todo.TodoPinModule/Component", "Commit")]
        public static void TodoPin_Component_Commit(ref global::Core.Todo.TodoPinModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Todo.TodoPinModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Todo.TodoPinModule/Component", "TryGetInChildren")]
        public static bool TodoPin_Component_TryGetInChildren(ref global::Core.Todo.TodoPinModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Todo.TodoPinModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Todo.TodoPinModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Todo.TodoPinModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TodoPin_Component_GetComponentsCopy(ref global::Core.Todo.TodoPinModule.Component self) =>
            ComponentCollection<global::Core.Todo.TodoPinModule.Component>.GetComponentsCopy(global::Core.Todo.TodoPinModule.Component.Components);

        [Restores("Core.Todo.TodoPinModule/Component", "WriteComponents")]
        public static void TodoPin_Component_WriteComponents(ref global::Core.Todo.TodoPinModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Todo.TodoPinModule.Component>.WriteComponents(global::Core.Todo.TodoPinModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Todo.TodoPinModule/Component", "SetComponents")]
        public static void TodoPin_Component_SetComponents(ref global::Core.Todo.TodoPinModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Todo.TodoPinModule.Component>.SetComponents(global::Core.Todo.TodoPinModule.Component.Components, a_components);

        [Restores("Core.Todo.TodoPinModule/Component", "ClearComponents")]
        public static void TodoPin_Component_ClearComponents(ref global::Core.Todo.TodoPinModule.Component self) => global::Core.Todo.TodoPinModule.Component.Components.ClearComponents();

        [Restores("Core.Todo.TodoPinModule/Component", "Dispose")]
        public static void TodoPin_Component_Dispose(ref global::Core.Todo.TodoPinModule.Component self) => self.Commit(true);

        [Restores("Core.Todo.TodoPinModule/Component", "Serialize")]
        public static void TodoPin_Component_Serialize(ref global::Core.Todo.TodoPinModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Todo.TodoPinModule/Component", "SerializeChild")]
        public static void TodoPin_Component_SerializeChild(ref global::Core.Todo.TodoPinModule.Component self, Serializer a_serializer) {
            a_serializer.AddHashSetSO(82, ref global::Core.Todo.TodoPinModule.Component.__f_m_hiddenTodoLists(ref self), new HashSet<global::Core.Todo.TodoList>());
        }

        // ================= TutorialStateModule =================
        [Restores("Core.Actors.Modules.TutorialStateModule", ".ctor")]
        public static void TutorialState_Ctor(global::Core.Actors.Modules.TutorialStateModule self) => self.Name = "Tutorial State";

        [Restores("Core.Actors.Modules.TutorialStateModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.TutorialStateModule.Component> TutorialState_get_Components() => global::Core.Actors.Modules.TutorialStateModule.Component.Components;

        [Restores("Core.Actors.Modules.TutorialStateModule", "InitInternal")]
        public static void TutorialState_InitInternal(global::Core.Actors.Modules.TutorialStateModule self, Actor a_actor) =>
            global::Core.Actors.Modules.TutorialStateModule.Component.Components.Add(a_actor.Id, default(global::Core.Actors.Modules.TutorialStateModule.Component), false, false);

        // ---- TutorialStateModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.TutorialStateModule/Component", ".cctor")]
        public static void TutorialState_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.TutorialStateModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.TutorialStateModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "get_SystemType")]
        public static Type TutorialState_Component_SystemType(ref global::Core.Actors.Modules.TutorialStateModule.Component self) => typeof(global::Core.Actors.Modules.TutorialStateModule.Component);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "TryGet")]
        public static bool TutorialState_Component_TryGet(ref global::Core.Actors.Modules.TutorialStateModule.Component self, int a_actorId) => global::Core.Actors.Modules.TutorialStateModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "Remove")]
        public static void TutorialState_Component_Remove(ref global::Core.Actors.Modules.TutorialStateModule.Component self, int a_actorId) => global::Core.Actors.Modules.TutorialStateModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "Add")]
        public static void TutorialState_Component_Add(ref global::Core.Actors.Modules.TutorialStateModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.TutorialStateModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "Commit")]
        public static void TutorialState_Component_Commit(ref global::Core.Actors.Modules.TutorialStateModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.TutorialStateModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "TryGetInChildren")]
        public static bool TutorialState_Component_TryGetInChildren(ref global::Core.Actors.Modules.TutorialStateModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.TutorialStateModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.TutorialStateModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TutorialState_Component_GetComponentsCopy(ref global::Core.Actors.Modules.TutorialStateModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.TutorialStateModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.TutorialStateModule.Component.Components);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "WriteComponents")]
        public static void TutorialState_Component_WriteComponents(ref global::Core.Actors.Modules.TutorialStateModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.TutorialStateModule.Component>.WriteComponents(global::Core.Actors.Modules.TutorialStateModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "SetComponents")]
        public static void TutorialState_Component_SetComponents(ref global::Core.Actors.Modules.TutorialStateModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.TutorialStateModule.Component>.SetComponents(global::Core.Actors.Modules.TutorialStateModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "ClearComponents")]
        public static void TutorialState_Component_ClearComponents(ref global::Core.Actors.Modules.TutorialStateModule.Component self) => global::Core.Actors.Modules.TutorialStateModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "Dispose")]
        public static void TutorialState_Component_Dispose(ref global::Core.Actors.Modules.TutorialStateModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.TutorialStateModule/Component", "Serialize")]
        public static void TutorialState_Component_Serialize(ref global::Core.Actors.Modules.TutorialStateModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= AchievementModule =================
        [Restores("Core.Achievements.AchievementModule", ".ctor")]
        public static void Achievement_Ctor(global::Core.Achievements.AchievementModule self) => self.Name = "AchievementModule";

        [Restores("Core.Achievements.AchievementModule", "get_Components")]
        public static ComponentCollection<global::Core.Achievements.AchievementModule.Component> Achievement_get_Components() => global::Core.Achievements.AchievementModule.Component.Components;

        [Restores("Core.Achievements.AchievementModule", "get_Id")]
        public static string Achievement_get_Id(global::Core.Achievements.AchievementModule self) => self.Name;

        [Restores("Core.Achievements.AchievementModule", "InitInternal")]
        public static void Achievement_InitInternal(global::Core.Achievements.AchievementModule self, Actor a_actor) =>
            global::Core.Achievements.AchievementModule.Component.Components.Add(a_actor.Id, default(global::Core.Achievements.AchievementModule.Component), false, false);

        // ---- AchievementModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Achievements.AchievementModule/Component", ".cctor")]
        public static void Achievement_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Achievements.AchievementModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Achievements.AchievementModule.Component.Components = collection;
        }

        [Restores("Core.Achievements.AchievementModule/Component", "get_SystemType")]
        public static Type Achievement_Component_SystemType(ref global::Core.Achievements.AchievementModule.Component self) => typeof(global::Core.Achievements.AchievementModule.Component);

        [Restores("Core.Achievements.AchievementModule/Component", "TryGet")]
        public static bool Achievement_Component_TryGet(ref global::Core.Achievements.AchievementModule.Component self, int a_actorId) => global::Core.Achievements.AchievementModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Achievements.AchievementModule/Component", "Remove")]
        public static void Achievement_Component_Remove(ref global::Core.Achievements.AchievementModule.Component self, int a_actorId) => global::Core.Achievements.AchievementModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Achievements.AchievementModule/Component", "Add")]
        public static void Achievement_Component_Add(ref global::Core.Achievements.AchievementModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Achievements.AchievementModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Achievements.AchievementModule/Component", "Commit")]
        public static void Achievement_Component_Commit(ref global::Core.Achievements.AchievementModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Achievements.AchievementModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Achievements.AchievementModule/Component", "TryGetInChildren")]
        public static bool Achievement_Component_TryGetInChildren(ref global::Core.Achievements.AchievementModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Achievements.AchievementModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Achievements.AchievementModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Achievements.AchievementModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Achievement_Component_GetComponentsCopy(ref global::Core.Achievements.AchievementModule.Component self) =>
            ComponentCollection<global::Core.Achievements.AchievementModule.Component>.GetComponentsCopy(global::Core.Achievements.AchievementModule.Component.Components);

        [Restores("Core.Achievements.AchievementModule/Component", "WriteComponents")]
        public static void Achievement_Component_WriteComponents(ref global::Core.Achievements.AchievementModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Achievements.AchievementModule.Component>.WriteComponents(global::Core.Achievements.AchievementModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Achievements.AchievementModule/Component", "SetComponents")]
        public static void Achievement_Component_SetComponents(ref global::Core.Achievements.AchievementModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Achievements.AchievementModule.Component>.SetComponents(global::Core.Achievements.AchievementModule.Component.Components, a_components);

        [Restores("Core.Achievements.AchievementModule/Component", "ClearComponents")]
        public static void Achievement_Component_ClearComponents(ref global::Core.Achievements.AchievementModule.Component self) => global::Core.Achievements.AchievementModule.Component.Components.ClearComponents();

        [Restores("Core.Achievements.AchievementModule/Component", "Dispose")]
        public static void Achievement_Component_Dispose(ref global::Core.Achievements.AchievementModule.Component self) => self.Commit(true);

        [Restores("Core.Achievements.AchievementModule/Component", "Serialize")]
        public static void Achievement_Component_Serialize(ref global::Core.Achievements.AchievementModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================= SeenDataModule =================
        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule", ".ctor")]
        public static void SeenData_Ctor(global::Core.Actors.Modules.PlayerModules.SeenDataModule self) => self.Name = "Seen Data";

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component> SeenData_get_Components() => global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components;

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule", "get_Id")]
        public static string SeenData_get_Id(global::Core.Actors.Modules.PlayerModules.SeenDataModule self) => self.Name;

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule", "InitInternal")]
        public static void SeenData_InitInternal(global::Core.Actors.Modules.PlayerModules.SeenDataModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component { Source = self };
            global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- SeenDataModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", ".cctor")]
        public static void SeenData_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "get_SystemType")]
        public static Type SeenData_Component_SystemType(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self) => typeof(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "TryGet")]
        public static bool SeenData_Component_TryGet(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "Remove")]
        public static void SeenData_Component_Remove(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "Add")]
        public static void SeenData_Component_Add(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "Commit")]
        public static void SeenData_Component_Commit(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "TryGetInChildren")]
        public static bool SeenData_Component_TryGetInChildren(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SeenData_Component_GetComponentsCopy(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "WriteComponents")]
        public static void SeenData_Component_WriteComponents(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component>.WriteComponents(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "SetComponents")]
        public static void SeenData_Component_SetComponents(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component>.SetComponents(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "ClearComponents")]
        public static void SeenData_Component_ClearComponents(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self) => global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "Dispose")]
        public static void SeenData_Component_Dispose(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "Serialize")]
        public static void SeenData_Component_Serialize(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PlayerModules.SeenDataModule/Component", "IsValidComponent")]
        public static bool SeenData_Component_IsValidComponent(ref global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component self) => self.Source != null;

        // ================= MapFilterDataModule =================
        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule", ".ctor")]
        public static void MapFilterData_Ctor(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule self) => self.Name = "Map Filters";

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component> MapFilterData_get_Components() => global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components;

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule", "get_Id")]
        public static string MapFilterData_get_Id(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule self) => self.Name;

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule", "InitInternal")]
        public static void MapFilterData_InitInternal(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component { Source = self };
            global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- MapFilterDataModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", ".cctor")]
        public static void MapFilterData_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "get_SystemType")]
        public static Type MapFilterData_Component_SystemType(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) => typeof(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "TryGet")]
        public static bool MapFilterData_Component_TryGet(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "Remove")]
        public static void MapFilterData_Component_Remove(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "Add")]
        public static void MapFilterData_Component_Add(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "Commit")]
        public static void MapFilterData_Component_Commit(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "TryGetInChildren")]
        public static bool MapFilterData_Component_TryGetInChildren(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> MapFilterData_Component_GetComponentsCopy(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "WriteComponents")]
        public static void MapFilterData_Component_WriteComponents(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component>.WriteComponents(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "SetComponents")]
        public static void MapFilterData_Component_SetComponents(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component>.SetComponents(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "ClearComponents")]
        public static void MapFilterData_Component_ClearComponents(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) => global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "Dispose")]
        public static void MapFilterData_Component_Dispose(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "Serialize")]
        public static void MapFilterData_Component_Serialize(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "IsValidComponent")]
        public static bool MapFilterData_Component_IsValidComponent(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) => self.Source != null;

        // ================= WidgetDataModule =================
        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule", ".ctor")]
        public static void WidgetData_Ctor(global::Core.Actors.Modules.PlayerModules.WidgetDataModule self) => self.Name = "Widget Data";

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component> WidgetData_get_Components() => global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components;

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule", "get_Id")]
        public static string WidgetData_get_Id(global::Core.Actors.Modules.PlayerModules.WidgetDataModule self) => self.Name;

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule", "InitInternal")]
        public static void WidgetData_InitInternal(global::Core.Actors.Modules.PlayerModules.WidgetDataModule self, Actor a_actor) {
            var component = new global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component { Source = self };
            global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ---- WidgetDataModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", ".cctor")]
        public static void WidgetData_Component_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "get_SystemType")]
        public static Type WidgetData_Component_SystemType(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) => typeof(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "TryGet")]
        public static bool WidgetData_Component_TryGet(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "Remove")]
        public static void WidgetData_Component_Remove(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "Add")]
        public static void WidgetData_Component_Add(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "Commit")]
        public static void WidgetData_Component_Commit(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, bool a_triggerChangeEvent) =>
            global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "TryGetInChildren")]
        public static bool WidgetData_Component_TryGetInChildren(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> WidgetData_Component_GetComponentsCopy(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "WriteComponents")]
        public static void WidgetData_Component_WriteComponents(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component>.WriteComponents(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "SetComponents")]
        public static void WidgetData_Component_SetComponents(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component>.SetComponents(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "ClearComponents")]
        public static void WidgetData_Component_ClearComponents(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) => global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "Dispose")]
        public static void WidgetData_Component_Dispose(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "Serialize")]
        public static void WidgetData_Component_Serialize(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "SerializeChild")]
        public static void WidgetData_Component_SerializeChild(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildList(63, ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.__f_m_widgets(ref self), new List<global::Core.Widgets.GameData_WidgetData.Def>());
        }

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "IsValidComponent")]
        public static bool WidgetData_Component_IsValidComponent(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) => self.Source != null;

        // ================= hand-translated extras =================
        // ---- WildlifeActorModule statics ----
        // Native .cctor: s_scareSamplesPerTick = 1, s_tickRate = 33 (public static readonly: set through reflection).
        [Restores("Core.Actors.Modules.WildlifeActorModule", ".cctor")]
        public static void WildlifeActor_Cctor() {
            var t = typeof(global::Core.Actors.Modules.WildlifeActorModule);
            t.GetField("s_scareSamplesPerTick", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, 1);
            t.GetField("s_tickRate", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, 33);
        }

        [Restores("Core.Actors.Modules.WildlifeActorModule", "InitStatics")]
        public static void WildlifeActor_InitStatics() =>
            global::Core.Actors.Modules.WildlifeActorModule.__f_s_scareKernel() = global::Core.Grids.CellKernelBuilder.GetShuffledCircle(2);

        [Restores("Core.Actors.Modules.WildlifeActorModule", "get_HasSearchBehaviour")]
        public static bool WildlifeActor_HasSearchBehaviour(global::Core.Actors.Modules.WildlifeActorModule self) =>
            self.bCanFlee || self.bCanEscape || self.bCanFollow;

        // ---- SpawnZoneModule ----
        [Restores("Core.Actors.Modules.SpawnZoneModule", "get_Name")]
        public static string SpawnZone_get_Name(global::Core.Actors.Modules.SpawnZoneModule self) => "SpawnZoneModule";

        [Restores("Core.Actors.Modules.SpawnZoneModule", "get_SpawnInfos")]
        public static global::Core.Actors.Modules.SpawnZoneModule.SpawnInfo[] SpawnZone_get_SpawnInfos(global::Core.Actors.Modules.SpawnZoneModule self) =>
            global::Core.Actors.Modules.SpawnZoneModule.__f_m_spawnInfos(self);

        [Restores("Core.Actors.Modules.SpawnZoneModule/Component", "SetDefaultValues")]
        public static void SpawnZone_Component_SetDefaultValues(ref global::Core.Actors.Modules.SpawnZoneModule.Component self) {
            self.LastSpawnHour = self.Source != null
                ? new List<int>(global::Core.Actors.Modules.SpawnZoneModule.__f_m_spawnInfos(self.Source).Length)
                : new List<int>();
        }

        // ---- SpawnHubModule ----
        // On the host, hubs flagged ImmediatelyAddToScheduleOnCreate register their actor type for auto-scheduling.
        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule", "OnCreatedInternal")]
        public static void SpawnHub_OnCreatedInternal(global::Core.Actors.Modules.Spawning.SpawnHubModule self, Actor a_actor) {
            if (!self.ImmediatelyAddToScheduleOnCreate) return;
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) return;
            if (global::Core.Sim.Systems.Agenda.IAgendaSystem.Get is global::Core.Sim.Systems.Agenda.AgendaSystem_Host host)
                host.AddAutoSchedule(Actor.__f_m_actorType(a_actor));
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnHubModule/Component", "get_HasPendingSpawns")]
        public static bool SpawnHub_Component_HasPendingSpawns(ref global::Core.Actors.Modules.Spawning.SpawnHubModule.Component self) =>
            (self.PendingSpawnables != null && self.PendingSpawnables.Count > 0)
            || (self.ForcedSpawns != null && self.ForcedSpawns.Count > 0);

        // ---- VisBlockerModule ----
        [Restores("Core.Actors.Modules.VisBlockerModule", "get_VisBlockerData")]
        public static global::Core.Actors.Modules.VisBlockerData VisBlocker_get_VisBlockerData(global::Core.Actors.Modules.VisBlockerModule self) =>
            global::Core.Actors.Modules.VisBlockerModule.__f_m_visBlockerData(self);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "get_VisBlockerData")]
        public static global::Core.Actors.Modules.VisBlockerData VisBlocker_Component_get_VisBlockerData(ref global::Core.Actors.Modules.VisBlockerModule.Component self) =>
            global::Core.Actors.Modules.VisBlockerModule.__f_m_visBlockerData(self.Source);

        [Restores("Core.Actors.Modules.VisBlockerModule/Component", "get_CellDistance")]
        public static int VisBlocker_Component_get_CellDistance(ref global::Core.Actors.Modules.VisBlockerModule.Component self) =>
            self.Source.m_blockerCellDistance;

        // ---- StinkProviderModule.Component ----
        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "get_Radius")]
        public static int StinkProvider_Component_get_Radius(ref global::Core.Actors.Modules.StinkProviderModule.Component self) =>
            self.Source != null ? self.Source.Radius : 1;

        [Restores("Core.Actors.Modules.StinkProviderModule/Component", "get_RequiresActivation")]
        public static bool StinkProvider_Component_get_RequiresActivation(ref global::Core.Actors.Modules.StinkProviderModule.Component self) =>
            self.Source != null && self.Source.RequiresActivation;

        // ---- StinkReceiverModule.Component ----
        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "get_RawStinkAmount")]
        public static int StinkReceiver_Component_get_RawStinkAmount(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) =>
            global::Core.Actors.Modules.StinkReceiverModule.Component.__f_m_stinkAmount(ref self);

        // Only uncleaned receivers (None / RequiresClean) report stink; the minimum stink acts as a floor.
        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "get_TotalStinkAmount")]
        public static int StinkReceiver_Component_get_TotalStinkAmount(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) {
            var state = self.CleanState;
            if (state != global::Core.Actors.Modules.StinkReceiverModule.Component.ECleanState.None
                && state != global::Core.Actors.Modules.StinkReceiverModule.Component.ECleanState.RequiresClean) return 0;
            return Math.Max(global::Core.Actors.Modules.StinkReceiverModule.Component.__f_m_minStinkAmount(ref self), global::Core.Actors.Modules.StinkReceiverModule.Component.__f_m_stinkAmount(ref self));
        }

        // ---- MaintenanceModule.Component ----
        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "get_TerrainDamageType")]
        public static global::Core.Maintenance.TerrainDamageType Maintenance_Component_get_TerrainDamageType(ref global::Core.Actors.Modules.MaintenanceModule.Component self) =>
            self.Source.TerainDamageType;

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "get_DamageTerrainOnMovement")]
        public static bool Maintenance_Component_get_DamageTerrainOnMovement(ref global::Core.Actors.Modules.MaintenanceModule.Component self) =>
            self.Source.DamageTerrainOnMovement;

        [Restores("Core.Actors.Modules.MaintenanceModule/Component", "get_DamageActorOnInteract")]
        public static bool Maintenance_Component_get_DamageActorOnInteract(ref global::Core.Actors.Modules.MaintenanceModule.Component self) =>
            self.Source.DamageActorOnInteract;

        // ---- BubbleMoundModule.Component ----
        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "get_Radius")]
        public static float BubbleMound_Component_get_Radius(ref global::Core.Actors.Modules.BubbleMoundModule.Component self) =>
            Mathf.Lerp(self.Source.MinRadius, self.Source.MaxRadius, self.GrowthPercentage);

        // ---- ActorEventModule.Component ----
        [Restores("Core.Actors.Modules.ActorEventModule/Component", "get_HasAnyEvent")]
        public static bool ActorEvent_Component_HasAnyEvent(ref global::Core.Actors.Modules.ActorEventModule.Component self) =>
            self.Events.Count > 0 || self.QueuedEvents.Count > 0;

        // ---- player data components ----
        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component", "get_FilterStates")]
        public static Dictionary<global::Core.Utils.UID, bool> MapFilterData_Component_get_FilterStates(ref global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component self) =>
            global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.__f_m_filterStates(ref self);

        [Restores("Core.Actors.Modules.PlayerModules.WidgetDataModule/Component", "get_Widgets")]
        public static List<global::Core.Widgets.GameData_WidgetData.Def> WidgetData_Component_get_Widgets(ref global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component self) =>
            global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.__f_m_widgets(ref self);
    }
}
