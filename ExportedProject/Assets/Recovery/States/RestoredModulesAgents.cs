using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Actors.Vehicles;
using Core.Actors.Wander;
using Core.Debugging;
using Core.Feelings;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.NPC;
using Core.Reactions;
using Core.Serialization;
using Core.Transitions.Subways;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // Init path of the agent / vehicle / dock actor modules: module field initialisers, InitInternal (adds each
    // module's ECS component), and the component collection plumbing, translated from native code.
    public static class RestoredModulesAgents {
        // ================= component collection plumbing (generated) =================
        // ---- NPCDefinitionModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", ".cctor")]
        public static void NPCDefinitionModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.NPCDefinitionModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.NPCDefinitionModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "get_SystemType")]
        public static Type NPCDefinitionModule_Component_SystemType(ref Core.Actors.Modules.NPCDefinitionModule.Component self) => typeof(Core.Actors.Modules.NPCDefinitionModule.Component);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "TryGet")]
        public static bool NPCDefinitionModule_Component_TryGet(ref Core.Actors.Modules.NPCDefinitionModule.Component self, int a_actorId) => Core.Actors.Modules.NPCDefinitionModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Remove")]
        public static void NPCDefinitionModule_Component_Remove(ref Core.Actors.Modules.NPCDefinitionModule.Component self, int a_actorId) => Core.Actors.Modules.NPCDefinitionModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Add")]
        public static void NPCDefinitionModule_Component_Add(ref Core.Actors.Modules.NPCDefinitionModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.NPCDefinitionModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Commit")]
        public static void NPCDefinitionModule_Component_Commit(ref Core.Actors.Modules.NPCDefinitionModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.NPCDefinitionModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "TryGetInChildren")]
        public static bool NPCDefinitionModule_Component_TryGetInChildren(ref Core.Actors.Modules.NPCDefinitionModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.NPCDefinitionModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.NPCDefinitionModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> NPCDefinitionModule_Component_GetComponentsCopy(ref Core.Actors.Modules.NPCDefinitionModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.NPCDefinitionModule.Component>.GetComponentsCopy(Core.Actors.Modules.NPCDefinitionModule.Component.Components);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "WriteComponents")]
        public static void NPCDefinitionModule_Component_WriteComponents(ref Core.Actors.Modules.NPCDefinitionModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.NPCDefinitionModule.Component>.WriteComponents(Core.Actors.Modules.NPCDefinitionModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SetComponents")]
        public static void NPCDefinitionModule_Component_SetComponents(ref Core.Actors.Modules.NPCDefinitionModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.NPCDefinitionModule.Component>.SetComponents(Core.Actors.Modules.NPCDefinitionModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ClearComponents")]
        public static void NPCDefinitionModule_Component_ClearComponents(ref Core.Actors.Modules.NPCDefinitionModule.Component self) => Core.Actors.Modules.NPCDefinitionModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Dispose")]
        public static void NPCDefinitionModule_Component_Dispose(ref Core.Actors.Modules.NPCDefinitionModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Serialize")]
        public static void NPCDefinitionModule_Component_Serialize(ref Core.Actors.Modules.NPCDefinitionModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "IsValidComponent")]
        public static bool NPCDefinitionModule_Component_IsValidComponent(ref Core.Actors.Modules.NPCDefinitionModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "GetValue")]
        public static TValue NPCDefinitionModule_Component_GetValue<TValue>(ref Core.Actors.Modules.NPCDefinitionModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.NPCDefinitionModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.NPCDefinitionModule.Component> NPCDefinitionModule_Components() => Core.Actors.Modules.NPCDefinitionModule.Component.Components;

        [Restores("Core.Actors.Modules.NPCDefinitionModule", "get_Id")]
        public static string NPCDefinitionModule_Id(Core.Actors.Modules.NPCDefinitionModule self) => self.Name;

        // ---- NPCTraitModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.NPC.NPCTraitModule/Component", ".cctor")]
        public static void NPCTraitModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.NPC.NPCTraitModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.NPC.NPCTraitModule.Component.Components = collection;
        }

        [Restores("Core.NPC.NPCTraitModule/Component", "get_SystemType")]
        public static Type NPCTraitModule_Component_SystemType(ref Core.NPC.NPCTraitModule.Component self) => typeof(Core.NPC.NPCTraitModule.Component);

        [Restores("Core.NPC.NPCTraitModule/Component", "TryGet")]
        public static bool NPCTraitModule_Component_TryGet(ref Core.NPC.NPCTraitModule.Component self, int a_actorId) => Core.NPC.NPCTraitModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.NPC.NPCTraitModule/Component", "Remove")]
        public static void NPCTraitModule_Component_Remove(ref Core.NPC.NPCTraitModule.Component self, int a_actorId) => Core.NPC.NPCTraitModule.Component.Components.Remove(a_actorId);

        [Restores("Core.NPC.NPCTraitModule/Component", "Add")]
        public static void NPCTraitModule_Component_Add(ref Core.NPC.NPCTraitModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.NPC.NPCTraitModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.NPC.NPCTraitModule/Component", "Commit")]
        public static void NPCTraitModule_Component_Commit(ref Core.NPC.NPCTraitModule.Component self, bool a_triggerChangeEvent) =>
            Core.NPC.NPCTraitModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.NPC.NPCTraitModule/Component", "TryGetInChildren")]
        public static bool NPCTraitModule_Component_TryGetInChildren(ref Core.NPC.NPCTraitModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.NPC.NPCTraitModule.Component.Components.TryGetInChildren(a_parentId, out Core.NPC.NPCTraitModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.NPC.NPCTraitModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> NPCTraitModule_Component_GetComponentsCopy(ref Core.NPC.NPCTraitModule.Component self) =>
            ComponentCollection<Core.NPC.NPCTraitModule.Component>.GetComponentsCopy(Core.NPC.NPCTraitModule.Component.Components);

        [Restores("Core.NPC.NPCTraitModule/Component", "WriteComponents")]
        public static void NPCTraitModule_Component_WriteComponents(ref Core.NPC.NPCTraitModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.NPC.NPCTraitModule.Component>.WriteComponents(Core.NPC.NPCTraitModule.Component.Components, a_serializer, a_version);

        [Restores("Core.NPC.NPCTraitModule/Component", "SetComponents")]
        public static void NPCTraitModule_Component_SetComponents(ref Core.NPC.NPCTraitModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.NPC.NPCTraitModule.Component>.SetComponents(Core.NPC.NPCTraitModule.Component.Components, a_components);

        [Restores("Core.NPC.NPCTraitModule/Component", "ClearComponents")]
        public static void NPCTraitModule_Component_ClearComponents(ref Core.NPC.NPCTraitModule.Component self) => Core.NPC.NPCTraitModule.Component.Components.ClearComponents();

        [Restores("Core.NPC.NPCTraitModule/Component", "Dispose")]
        public static void NPCTraitModule_Component_Dispose(ref Core.NPC.NPCTraitModule.Component self) => self.Commit(true);

        [Restores("Core.NPC.NPCTraitModule/Component", "Serialize")]
        public static void NPCTraitModule_Component_Serialize(ref Core.NPC.NPCTraitModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.NPC.NPCTraitModule", "get_Components")]
        public static ComponentCollection<Core.NPC.NPCTraitModule.Component> NPCTraitModule_Components() => Core.NPC.NPCTraitModule.Component.Components;

        // ---- FeelingsModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Feelings.FeelingsModule/Component", "get_SystemType")]
        public static Type FeelingsModule_Component_SystemType(ref Core.Feelings.FeelingsModule.Component self) => typeof(Core.Feelings.FeelingsModule.Component);

        [Restores("Core.Feelings.FeelingsModule/Component", "TryGet")]
        public static bool FeelingsModule_Component_TryGet(ref Core.Feelings.FeelingsModule.Component self, int a_actorId) => Core.Feelings.FeelingsModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Feelings.FeelingsModule/Component", "Remove")]
        public static void FeelingsModule_Component_Remove(ref Core.Feelings.FeelingsModule.Component self, int a_actorId) => Core.Feelings.FeelingsModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Feelings.FeelingsModule/Component", "Add")]
        public static void FeelingsModule_Component_Add(ref Core.Feelings.FeelingsModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Feelings.FeelingsModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Feelings.FeelingsModule/Component", "Commit")]
        public static void FeelingsModule_Component_Commit(ref Core.Feelings.FeelingsModule.Component self, bool a_triggerChangeEvent) =>
            Core.Feelings.FeelingsModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Feelings.FeelingsModule/Component", "TryGetInChildren")]
        public static bool FeelingsModule_Component_TryGetInChildren(ref Core.Feelings.FeelingsModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Feelings.FeelingsModule.Component.Components.TryGetInChildren(a_parentId, out Core.Feelings.FeelingsModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Feelings.FeelingsModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> FeelingsModule_Component_GetComponentsCopy(ref Core.Feelings.FeelingsModule.Component self) =>
            ComponentCollection<Core.Feelings.FeelingsModule.Component>.GetComponentsCopy(Core.Feelings.FeelingsModule.Component.Components);

        [Restores("Core.Feelings.FeelingsModule/Component", "WriteComponents")]
        public static void FeelingsModule_Component_WriteComponents(ref Core.Feelings.FeelingsModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Feelings.FeelingsModule.Component>.WriteComponents(Core.Feelings.FeelingsModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Feelings.FeelingsModule/Component", "SetComponents")]
        public static void FeelingsModule_Component_SetComponents(ref Core.Feelings.FeelingsModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Feelings.FeelingsModule.Component>.SetComponents(Core.Feelings.FeelingsModule.Component.Components, a_components);

        [Restores("Core.Feelings.FeelingsModule/Component", "ClearComponents")]
        public static void FeelingsModule_Component_ClearComponents(ref Core.Feelings.FeelingsModule.Component self) => Core.Feelings.FeelingsModule.Component.Components.ClearComponents();

        [Restores("Core.Feelings.FeelingsModule/Component", "Dispose")]
        public static void FeelingsModule_Component_Dispose(ref Core.Feelings.FeelingsModule.Component self) => self.Commit(true);

        [Restores("Core.Feelings.FeelingsModule/Component", "Serialize")]
        public static void FeelingsModule_Component_Serialize(ref Core.Feelings.FeelingsModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Feelings.FeelingsModule", "get_Components")]
        public static ComponentCollection<Core.Feelings.FeelingsModule.Component> FeelingsModule_Components() => Core.Feelings.FeelingsModule.Component.Components;

        // ---- DialogueModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.DialogueModule/Component", ".cctor")]
        public static void DialogueModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.DialogueModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.DialogueModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.DialogueModule/Component", "get_SystemType")]
        public static Type DialogueModule_Component_SystemType(ref Core.Actors.Modules.DialogueModule.Component self) => typeof(Core.Actors.Modules.DialogueModule.Component);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "TryGet")]
        public static bool DialogueModule_Component_TryGet(ref Core.Actors.Modules.DialogueModule.Component self, int a_actorId) => Core.Actors.Modules.DialogueModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "Remove")]
        public static void DialogueModule_Component_Remove(ref Core.Actors.Modules.DialogueModule.Component self, int a_actorId) => Core.Actors.Modules.DialogueModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "Add")]
        public static void DialogueModule_Component_Add(ref Core.Actors.Modules.DialogueModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.DialogueModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "Commit")]
        public static void DialogueModule_Component_Commit(ref Core.Actors.Modules.DialogueModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.DialogueModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "TryGetInChildren")]
        public static bool DialogueModule_Component_TryGetInChildren(ref Core.Actors.Modules.DialogueModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.DialogueModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.DialogueModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.DialogueModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> DialogueModule_Component_GetComponentsCopy(ref Core.Actors.Modules.DialogueModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.DialogueModule.Component>.GetComponentsCopy(Core.Actors.Modules.DialogueModule.Component.Components);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "WriteComponents")]
        public static void DialogueModule_Component_WriteComponents(ref Core.Actors.Modules.DialogueModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.DialogueModule.Component>.WriteComponents(Core.Actors.Modules.DialogueModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "SetComponents")]
        public static void DialogueModule_Component_SetComponents(ref Core.Actors.Modules.DialogueModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.DialogueModule.Component>.SetComponents(Core.Actors.Modules.DialogueModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "ClearComponents")]
        public static void DialogueModule_Component_ClearComponents(ref Core.Actors.Modules.DialogueModule.Component self) => Core.Actors.Modules.DialogueModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.DialogueModule/Component", "Dispose")]
        public static void DialogueModule_Component_Dispose(ref Core.Actors.Modules.DialogueModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "Serialize")]
        public static void DialogueModule_Component_Serialize(ref Core.Actors.Modules.DialogueModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "IsValidComponent")]
        public static bool DialogueModule_Component_IsValidComponent(ref Core.Actors.Modules.DialogueModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "GetValue")]
        public static TValue DialogueModule_Component_GetValue<TValue>(ref Core.Actors.Modules.DialogueModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.DialogueModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.DialogueModule.Component> DialogueModule_Components() => Core.Actors.Modules.DialogueModule.Component.Components;

        // ---- ScheduleModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ScheduleModule/Component", ".cctor")]
        public static void ScheduleModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.ScheduleModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.ScheduleModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "get_SystemType")]
        public static Type ScheduleModule_Component_SystemType(ref Core.Actors.Modules.ScheduleModule.Component self) => typeof(Core.Actors.Modules.ScheduleModule.Component);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "TryGet")]
        public static bool ScheduleModule_Component_TryGet(ref Core.Actors.Modules.ScheduleModule.Component self, int a_actorId) => Core.Actors.Modules.ScheduleModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "Remove")]
        public static void ScheduleModule_Component_Remove(ref Core.Actors.Modules.ScheduleModule.Component self, int a_actorId) => Core.Actors.Modules.ScheduleModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "Add")]
        public static void ScheduleModule_Component_Add(ref Core.Actors.Modules.ScheduleModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.ScheduleModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "Commit")]
        public static void ScheduleModule_Component_Commit(ref Core.Actors.Modules.ScheduleModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.ScheduleModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "TryGetInChildren")]
        public static bool ScheduleModule_Component_TryGetInChildren(ref Core.Actors.Modules.ScheduleModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.ScheduleModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.ScheduleModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ScheduleModule_Component_GetComponentsCopy(ref Core.Actors.Modules.ScheduleModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.ScheduleModule.Component>.GetComponentsCopy(Core.Actors.Modules.ScheduleModule.Component.Components);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "WriteComponents")]
        public static void ScheduleModule_Component_WriteComponents(ref Core.Actors.Modules.ScheduleModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.ScheduleModule.Component>.WriteComponents(Core.Actors.Modules.ScheduleModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "SetComponents")]
        public static void ScheduleModule_Component_SetComponents(ref Core.Actors.Modules.ScheduleModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.ScheduleModule.Component>.SetComponents(Core.Actors.Modules.ScheduleModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "ClearComponents")]
        public static void ScheduleModule_Component_ClearComponents(ref Core.Actors.Modules.ScheduleModule.Component self) => Core.Actors.Modules.ScheduleModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "Dispose")]
        public static void ScheduleModule_Component_Dispose(ref Core.Actors.Modules.ScheduleModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "Serialize")]
        public static void ScheduleModule_Component_Serialize(ref Core.Actors.Modules.ScheduleModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.ScheduleModule/Component", "IsValidComponent")]
        public static bool ScheduleModule_Component_IsValidComponent(ref Core.Actors.Modules.ScheduleModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ScheduleModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.ScheduleModule.Component> ScheduleModule_Components() => Core.Actors.Modules.ScheduleModule.Component.Components;

        // ---- WanderModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Wander.WanderModule/Component", ".cctor")]
        public static void WanderModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Wander.WanderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Wander.WanderModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Wander.WanderModule/Component", "get_SystemType")]
        public static Type WanderModule_Component_SystemType(ref Core.Actors.Wander.WanderModule.Component self) => typeof(Core.Actors.Wander.WanderModule.Component);

        [Restores("Core.Actors.Wander.WanderModule/Component", "TryGet")]
        public static bool WanderModule_Component_TryGet(ref Core.Actors.Wander.WanderModule.Component self, int a_actorId) => Core.Actors.Wander.WanderModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Wander.WanderModule/Component", "Remove")]
        public static void WanderModule_Component_Remove(ref Core.Actors.Wander.WanderModule.Component self, int a_actorId) => Core.Actors.Wander.WanderModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Wander.WanderModule/Component", "Add")]
        public static void WanderModule_Component_Add(ref Core.Actors.Wander.WanderModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Wander.WanderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Wander.WanderModule/Component", "Commit")]
        public static void WanderModule_Component_Commit(ref Core.Actors.Wander.WanderModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Wander.WanderModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Wander.WanderModule/Component", "TryGetInChildren")]
        public static bool WanderModule_Component_TryGetInChildren(ref Core.Actors.Wander.WanderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Wander.WanderModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Wander.WanderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Wander.WanderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> WanderModule_Component_GetComponentsCopy(ref Core.Actors.Wander.WanderModule.Component self) =>
            ComponentCollection<Core.Actors.Wander.WanderModule.Component>.GetComponentsCopy(Core.Actors.Wander.WanderModule.Component.Components);

        [Restores("Core.Actors.Wander.WanderModule/Component", "WriteComponents")]
        public static void WanderModule_Component_WriteComponents(ref Core.Actors.Wander.WanderModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Wander.WanderModule.Component>.WriteComponents(Core.Actors.Wander.WanderModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Wander.WanderModule/Component", "SetComponents")]
        public static void WanderModule_Component_SetComponents(ref Core.Actors.Wander.WanderModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Wander.WanderModule.Component>.SetComponents(Core.Actors.Wander.WanderModule.Component.Components, a_components);

        [Restores("Core.Actors.Wander.WanderModule/Component", "ClearComponents")]
        public static void WanderModule_Component_ClearComponents(ref Core.Actors.Wander.WanderModule.Component self) => Core.Actors.Wander.WanderModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Wander.WanderModule/Component", "Dispose")]
        public static void WanderModule_Component_Dispose(ref Core.Actors.Wander.WanderModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Wander.WanderModule/Component", "Serialize")]
        public static void WanderModule_Component_Serialize(ref Core.Actors.Wander.WanderModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Wander.WanderModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Wander.WanderModule.Component> WanderModule_Components() => Core.Actors.Wander.WanderModule.Component.Components;

        [Restores("Core.Actors.Wander.WanderModule", "get_Id")]
        public static string WanderModule_Id(Core.Actors.Wander.WanderModule self) => self.Name;

        // ---- EmoteProviderModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", ".cctor")]
        public static void EmoteProviderModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.ActionStage.EmoteProviderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.ActionStage.EmoteProviderModule.Component.Components = collection;
        }

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "get_SystemType")]
        public static Type EmoteProviderModule_Component_SystemType(ref Core.Actors.ActionStage.EmoteProviderModule.Component self) => typeof(Core.Actors.ActionStage.EmoteProviderModule.Component);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "TryGet")]
        public static bool EmoteProviderModule_Component_TryGet(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, int a_actorId) => Core.Actors.ActionStage.EmoteProviderModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "Remove")]
        public static void EmoteProviderModule_Component_Remove(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, int a_actorId) => Core.Actors.ActionStage.EmoteProviderModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "Add")]
        public static void EmoteProviderModule_Component_Add(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.ActionStage.EmoteProviderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "Commit")]
        public static void EmoteProviderModule_Component_Commit(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.ActionStage.EmoteProviderModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "TryGetInChildren")]
        public static bool EmoteProviderModule_Component_TryGetInChildren(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.ActionStage.EmoteProviderModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.ActionStage.EmoteProviderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> EmoteProviderModule_Component_GetComponentsCopy(ref Core.Actors.ActionStage.EmoteProviderModule.Component self) =>
            ComponentCollection<Core.Actors.ActionStage.EmoteProviderModule.Component>.GetComponentsCopy(Core.Actors.ActionStage.EmoteProviderModule.Component.Components);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "WriteComponents")]
        public static void EmoteProviderModule_Component_WriteComponents(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.ActionStage.EmoteProviderModule.Component>.WriteComponents(Core.Actors.ActionStage.EmoteProviderModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "SetComponents")]
        public static void EmoteProviderModule_Component_SetComponents(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.ActionStage.EmoteProviderModule.Component>.SetComponents(Core.Actors.ActionStage.EmoteProviderModule.Component.Components, a_components);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "ClearComponents")]
        public static void EmoteProviderModule_Component_ClearComponents(ref Core.Actors.ActionStage.EmoteProviderModule.Component self) => Core.Actors.ActionStage.EmoteProviderModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "Dispose")]
        public static void EmoteProviderModule_Component_Dispose(ref Core.Actors.ActionStage.EmoteProviderModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule/Component", "Serialize")]
        public static void EmoteProviderModule_Component_Serialize(ref Core.Actors.ActionStage.EmoteProviderModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule", "get_Components")]
        public static ComponentCollection<Core.Actors.ActionStage.EmoteProviderModule.Component> EmoteProviderModule_Components() => Core.Actors.ActionStage.EmoteProviderModule.Component.Components;

        // ---- ReactionsModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Reactions.ReactionsModule/Component", ".cctor")]
        public static void ReactionsModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Reactions.ReactionsModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Reactions.ReactionsModule.Component.Components = collection;
        }

        [Restores("Core.Reactions.ReactionsModule/Component", "get_SystemType")]
        public static Type ReactionsModule_Component_SystemType(ref Core.Reactions.ReactionsModule.Component self) => typeof(Core.Reactions.ReactionsModule.Component);

        [Restores("Core.Reactions.ReactionsModule/Component", "TryGet")]
        public static bool ReactionsModule_Component_TryGet(ref Core.Reactions.ReactionsModule.Component self, int a_actorId) => Core.Reactions.ReactionsModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Reactions.ReactionsModule/Component", "Remove")]
        public static void ReactionsModule_Component_Remove(ref Core.Reactions.ReactionsModule.Component self, int a_actorId) => Core.Reactions.ReactionsModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Reactions.ReactionsModule/Component", "Add")]
        public static void ReactionsModule_Component_Add(ref Core.Reactions.ReactionsModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Reactions.ReactionsModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Reactions.ReactionsModule/Component", "Commit")]
        public static void ReactionsModule_Component_Commit(ref Core.Reactions.ReactionsModule.Component self, bool a_triggerChangeEvent) =>
            Core.Reactions.ReactionsModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Reactions.ReactionsModule/Component", "TryGetInChildren")]
        public static bool ReactionsModule_Component_TryGetInChildren(ref Core.Reactions.ReactionsModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Reactions.ReactionsModule.Component.Components.TryGetInChildren(a_parentId, out Core.Reactions.ReactionsModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Reactions.ReactionsModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ReactionsModule_Component_GetComponentsCopy(ref Core.Reactions.ReactionsModule.Component self) =>
            ComponentCollection<Core.Reactions.ReactionsModule.Component>.GetComponentsCopy(Core.Reactions.ReactionsModule.Component.Components);

        [Restores("Core.Reactions.ReactionsModule/Component", "WriteComponents")]
        public static void ReactionsModule_Component_WriteComponents(ref Core.Reactions.ReactionsModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Reactions.ReactionsModule.Component>.WriteComponents(Core.Reactions.ReactionsModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Reactions.ReactionsModule/Component", "SetComponents")]
        public static void ReactionsModule_Component_SetComponents(ref Core.Reactions.ReactionsModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Reactions.ReactionsModule.Component>.SetComponents(Core.Reactions.ReactionsModule.Component.Components, a_components);

        [Restores("Core.Reactions.ReactionsModule/Component", "ClearComponents")]
        public static void ReactionsModule_Component_ClearComponents(ref Core.Reactions.ReactionsModule.Component self) => Core.Reactions.ReactionsModule.Component.Components.ClearComponents();

        [Restores("Core.Reactions.ReactionsModule/Component", "Dispose")]
        public static void ReactionsModule_Component_Dispose(ref Core.Reactions.ReactionsModule.Component self) => self.Commit(true);

        [Restores("Core.Reactions.ReactionsModule/Component", "Serialize")]
        public static void ReactionsModule_Component_Serialize(ref Core.Reactions.ReactionsModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Reactions.ReactionsModule/Component", "IsValidComponent")]
        public static bool ReactionsModule_Component_IsValidComponent(ref Core.Reactions.ReactionsModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Reactions.ReactionsModule/Component", "GetValue")]
        public static TValue ReactionsModule_Component_GetValue<TValue>(ref Core.Reactions.ReactionsModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Reactions.ReactionsModule", "get_Components")]
        public static ComponentCollection<Core.Reactions.ReactionsModule.Component> ReactionsModule_Components() => Core.Reactions.ReactionsModule.Component.Components;

        [Restores("Core.Reactions.ReactionsModule", "get_Id")]
        public static string ReactionsModule_Id(Core.Reactions.ReactionsModule self) => self.Name;

        // ---- BodyModModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.NPC.BodyModModule/Component", ".cctor")]
        public static void BodyModModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.NPC.BodyModModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.NPC.BodyModModule.Component.Components = collection;
        }

        [Restores("Core.NPC.BodyModModule/Component", "get_SystemType")]
        public static Type BodyModModule_Component_SystemType(ref Core.NPC.BodyModModule.Component self) => typeof(Core.NPC.BodyModModule.Component);

        [Restores("Core.NPC.BodyModModule/Component", "TryGet")]
        public static bool BodyModModule_Component_TryGet(ref Core.NPC.BodyModModule.Component self, int a_actorId) => Core.NPC.BodyModModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.NPC.BodyModModule/Component", "Remove")]
        public static void BodyModModule_Component_Remove(ref Core.NPC.BodyModModule.Component self, int a_actorId) => Core.NPC.BodyModModule.Component.Components.Remove(a_actorId);

        [Restores("Core.NPC.BodyModModule/Component", "Add")]
        public static void BodyModModule_Component_Add(ref Core.NPC.BodyModModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.NPC.BodyModModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.NPC.BodyModModule/Component", "Commit")]
        public static void BodyModModule_Component_Commit(ref Core.NPC.BodyModModule.Component self, bool a_triggerChangeEvent) =>
            Core.NPC.BodyModModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.NPC.BodyModModule/Component", "TryGetInChildren")]
        public static bool BodyModModule_Component_TryGetInChildren(ref Core.NPC.BodyModModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.NPC.BodyModModule.Component.Components.TryGetInChildren(a_parentId, out Core.NPC.BodyModModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.NPC.BodyModModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> BodyModModule_Component_GetComponentsCopy(ref Core.NPC.BodyModModule.Component self) =>
            ComponentCollection<Core.NPC.BodyModModule.Component>.GetComponentsCopy(Core.NPC.BodyModModule.Component.Components);

        [Restores("Core.NPC.BodyModModule/Component", "WriteComponents")]
        public static void BodyModModule_Component_WriteComponents(ref Core.NPC.BodyModModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.NPC.BodyModModule.Component>.WriteComponents(Core.NPC.BodyModModule.Component.Components, a_serializer, a_version);

        [Restores("Core.NPC.BodyModModule/Component", "SetComponents")]
        public static void BodyModModule_Component_SetComponents(ref Core.NPC.BodyModModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.NPC.BodyModModule.Component>.SetComponents(Core.NPC.BodyModModule.Component.Components, a_components);

        [Restores("Core.NPC.BodyModModule/Component", "ClearComponents")]
        public static void BodyModModule_Component_ClearComponents(ref Core.NPC.BodyModModule.Component self) => Core.NPC.BodyModModule.Component.Components.ClearComponents();

        [Restores("Core.NPC.BodyModModule/Component", "Dispose")]
        public static void BodyModModule_Component_Dispose(ref Core.NPC.BodyModModule.Component self) => self.Commit(true);

        [Restores("Core.NPC.BodyModModule/Component", "Serialize")]
        public static void BodyModModule_Component_Serialize(ref Core.NPC.BodyModModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.NPC.BodyModModule", "get_Components")]
        public static ComponentCollection<Core.NPC.BodyModModule.Component> BodyModModule_Components() => Core.NPC.BodyModModule.Component.Components;

        // ---- HoldModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.HoldModule/Component", ".cctor")]
        public static void HoldModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.HoldModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.HoldModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.HoldModule/Component", "get_SystemType")]
        public static Type HoldModule_Component_SystemType(ref Core.Actors.Modules.HoldModule.Component self) => typeof(Core.Actors.Modules.HoldModule.Component);

        [Restores("Core.Actors.Modules.HoldModule/Component", "TryGet")]
        public static bool HoldModule_Component_TryGet(ref Core.Actors.Modules.HoldModule.Component self, int a_actorId) => Core.Actors.Modules.HoldModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.HoldModule/Component", "Remove")]
        public static void HoldModule_Component_Remove(ref Core.Actors.Modules.HoldModule.Component self, int a_actorId) => Core.Actors.Modules.HoldModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.HoldModule/Component", "Add")]
        public static void HoldModule_Component_Add(ref Core.Actors.Modules.HoldModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.HoldModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.HoldModule/Component", "Commit")]
        public static void HoldModule_Component_Commit(ref Core.Actors.Modules.HoldModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.HoldModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.HoldModule/Component", "TryGetInChildren")]
        public static bool HoldModule_Component_TryGetInChildren(ref Core.Actors.Modules.HoldModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.HoldModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.HoldModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.HoldModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> HoldModule_Component_GetComponentsCopy(ref Core.Actors.Modules.HoldModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.HoldModule.Component>.GetComponentsCopy(Core.Actors.Modules.HoldModule.Component.Components);

        [Restores("Core.Actors.Modules.HoldModule/Component", "WriteComponents")]
        public static void HoldModule_Component_WriteComponents(ref Core.Actors.Modules.HoldModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.HoldModule.Component>.WriteComponents(Core.Actors.Modules.HoldModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.HoldModule/Component", "SetComponents")]
        public static void HoldModule_Component_SetComponents(ref Core.Actors.Modules.HoldModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.HoldModule.Component>.SetComponents(Core.Actors.Modules.HoldModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.HoldModule/Component", "ClearComponents")]
        public static void HoldModule_Component_ClearComponents(ref Core.Actors.Modules.HoldModule.Component self) => Core.Actors.Modules.HoldModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.HoldModule/Component", "Dispose")]
        public static void HoldModule_Component_Dispose(ref Core.Actors.Modules.HoldModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.HoldModule/Component", "Serialize")]
        public static void HoldModule_Component_Serialize(ref Core.Actors.Modules.HoldModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.HoldModule/Component", "IsValidComponent")]
        public static bool HoldModule_Component_IsValidComponent(ref Core.Actors.Modules.HoldModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.HoldModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.HoldModule.Component> HoldModule_Components() => Core.Actors.Modules.HoldModule.Component.Components;

        // ---- PersonalItemModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PersonalItemModule/Component", ".cctor")]
        public static void PersonalItemModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.PersonalItemModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.PersonalItemModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "get_SystemType")]
        public static Type PersonalItemModule_Component_SystemType(ref Core.Actors.Modules.PersonalItemModule.Component self) => typeof(Core.Actors.Modules.PersonalItemModule.Component);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "TryGet")]
        public static bool PersonalItemModule_Component_TryGet(ref Core.Actors.Modules.PersonalItemModule.Component self, int a_actorId) => Core.Actors.Modules.PersonalItemModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "Remove")]
        public static void PersonalItemModule_Component_Remove(ref Core.Actors.Modules.PersonalItemModule.Component self, int a_actorId) => Core.Actors.Modules.PersonalItemModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "Add")]
        public static void PersonalItemModule_Component_Add(ref Core.Actors.Modules.PersonalItemModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.PersonalItemModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "Commit")]
        public static void PersonalItemModule_Component_Commit(ref Core.Actors.Modules.PersonalItemModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.PersonalItemModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "TryGetInChildren")]
        public static bool PersonalItemModule_Component_TryGetInChildren(ref Core.Actors.Modules.PersonalItemModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.PersonalItemModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.PersonalItemModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PersonalItemModule_Component_GetComponentsCopy(ref Core.Actors.Modules.PersonalItemModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.PersonalItemModule.Component>.GetComponentsCopy(Core.Actors.Modules.PersonalItemModule.Component.Components);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "WriteComponents")]
        public static void PersonalItemModule_Component_WriteComponents(ref Core.Actors.Modules.PersonalItemModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.PersonalItemModule.Component>.WriteComponents(Core.Actors.Modules.PersonalItemModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "SetComponents")]
        public static void PersonalItemModule_Component_SetComponents(ref Core.Actors.Modules.PersonalItemModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.PersonalItemModule.Component>.SetComponents(Core.Actors.Modules.PersonalItemModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "ClearComponents")]
        public static void PersonalItemModule_Component_ClearComponents(ref Core.Actors.Modules.PersonalItemModule.Component self) => Core.Actors.Modules.PersonalItemModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "Dispose")]
        public static void PersonalItemModule_Component_Dispose(ref Core.Actors.Modules.PersonalItemModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "Serialize")]
        public static void PersonalItemModule_Component_Serialize(ref Core.Actors.Modules.PersonalItemModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PersonalItemModule/Component", "IsValidComponent")]
        public static bool PersonalItemModule_Component_IsValidComponent(ref Core.Actors.Modules.PersonalItemModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.PersonalItemModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.PersonalItemModule.Component> PersonalItemModule_Components() => Core.Actors.Modules.PersonalItemModule.Component.Components;

        [Restores("Core.Actors.Modules.PersonalItemModule", "get_Id")]
        public static string PersonalItemModule_Id(Core.Actors.Modules.PersonalItemModule self) => self.Name;

        // ---- WalletModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.WalletModule/Component", ".cctor")]
        public static void WalletModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.WalletModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.WalletModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.WalletModule/Component", "get_SystemType")]
        public static Type WalletModule_Component_SystemType(ref Core.Actors.Modules.WalletModule.Component self) => typeof(Core.Actors.Modules.WalletModule.Component);

        [Restores("Core.Actors.Modules.WalletModule/Component", "TryGet")]
        public static bool WalletModule_Component_TryGet(ref Core.Actors.Modules.WalletModule.Component self, int a_actorId) => Core.Actors.Modules.WalletModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.WalletModule/Component", "Remove")]
        public static void WalletModule_Component_Remove(ref Core.Actors.Modules.WalletModule.Component self, int a_actorId) => Core.Actors.Modules.WalletModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.WalletModule/Component", "Add")]
        public static void WalletModule_Component_Add(ref Core.Actors.Modules.WalletModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.WalletModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.WalletModule/Component", "Commit")]
        public static void WalletModule_Component_Commit(ref Core.Actors.Modules.WalletModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.WalletModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.WalletModule/Component", "TryGetInChildren")]
        public static bool WalletModule_Component_TryGetInChildren(ref Core.Actors.Modules.WalletModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.WalletModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.WalletModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.WalletModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> WalletModule_Component_GetComponentsCopy(ref Core.Actors.Modules.WalletModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.WalletModule.Component>.GetComponentsCopy(Core.Actors.Modules.WalletModule.Component.Components);

        [Restores("Core.Actors.Modules.WalletModule/Component", "WriteComponents")]
        public static void WalletModule_Component_WriteComponents(ref Core.Actors.Modules.WalletModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.WalletModule.Component>.WriteComponents(Core.Actors.Modules.WalletModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.WalletModule/Component", "SetComponents")]
        public static void WalletModule_Component_SetComponents(ref Core.Actors.Modules.WalletModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.WalletModule.Component>.SetComponents(Core.Actors.Modules.WalletModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.WalletModule/Component", "ClearComponents")]
        public static void WalletModule_Component_ClearComponents(ref Core.Actors.Modules.WalletModule.Component self) => Core.Actors.Modules.WalletModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.WalletModule/Component", "Dispose")]
        public static void WalletModule_Component_Dispose(ref Core.Actors.Modules.WalletModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.WalletModule/Component", "Serialize")]
        public static void WalletModule_Component_Serialize(ref Core.Actors.Modules.WalletModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.WalletModule/Component", "GetValue")]
        public static TValue WalletModule_Component_GetValue<TValue>(ref Core.Actors.Modules.WalletModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.WalletModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.WalletModule.Component> WalletModule_Components() => Core.Actors.Modules.WalletModule.Component.Components;

        [Restores("Core.Actors.Modules.WalletModule", "get_Id")]
        public static string WalletModule_Id(Core.Actors.Modules.WalletModule self) => self.Name;

        // ---- EGOWalletModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.EGOWalletModule/Component", ".cctor")]
        public static void EGOWalletModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.EGOWalletModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.EGOWalletModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "get_SystemType")]
        public static Type EGOWalletModule_Component_SystemType(ref Core.Actors.Modules.EGOWalletModule.Component self) => typeof(Core.Actors.Modules.EGOWalletModule.Component);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "TryGet")]
        public static bool EGOWalletModule_Component_TryGet(ref Core.Actors.Modules.EGOWalletModule.Component self, int a_actorId) => Core.Actors.Modules.EGOWalletModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "Remove")]
        public static void EGOWalletModule_Component_Remove(ref Core.Actors.Modules.EGOWalletModule.Component self, int a_actorId) => Core.Actors.Modules.EGOWalletModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "Add")]
        public static void EGOWalletModule_Component_Add(ref Core.Actors.Modules.EGOWalletModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.EGOWalletModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "Commit")]
        public static void EGOWalletModule_Component_Commit(ref Core.Actors.Modules.EGOWalletModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.EGOWalletModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "TryGetInChildren")]
        public static bool EGOWalletModule_Component_TryGetInChildren(ref Core.Actors.Modules.EGOWalletModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.EGOWalletModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.EGOWalletModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> EGOWalletModule_Component_GetComponentsCopy(ref Core.Actors.Modules.EGOWalletModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.EGOWalletModule.Component>.GetComponentsCopy(Core.Actors.Modules.EGOWalletModule.Component.Components);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "WriteComponents")]
        public static void EGOWalletModule_Component_WriteComponents(ref Core.Actors.Modules.EGOWalletModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.EGOWalletModule.Component>.WriteComponents(Core.Actors.Modules.EGOWalletModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "SetComponents")]
        public static void EGOWalletModule_Component_SetComponents(ref Core.Actors.Modules.EGOWalletModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.EGOWalletModule.Component>.SetComponents(Core.Actors.Modules.EGOWalletModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "ClearComponents")]
        public static void EGOWalletModule_Component_ClearComponents(ref Core.Actors.Modules.EGOWalletModule.Component self) => Core.Actors.Modules.EGOWalletModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "Dispose")]
        public static void EGOWalletModule_Component_Dispose(ref Core.Actors.Modules.EGOWalletModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "Serialize")]
        public static void EGOWalletModule_Component_Serialize(ref Core.Actors.Modules.EGOWalletModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.EGOWalletModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.EGOWalletModule.Component> EGOWalletModule_Components() => Core.Actors.Modules.EGOWalletModule.Component.Components;

        [Restores("Core.Actors.Modules.EGOWalletModule", "get_Id")]
        public static string EGOWalletModule_Id(Core.Actors.Modules.EGOWalletModule self) => self.Name;

        // ---- VehicleModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.VehicleModule/Component", ".cctor")]
        public static void VehicleModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.VehicleModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.VehicleModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VehicleModule/Component", "get_SystemType")]
        public static Type VehicleModule_Component_SystemType(ref Core.Actors.Modules.VehicleModule.Component self) => typeof(Core.Actors.Modules.VehicleModule.Component);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "TryGet")]
        public static bool VehicleModule_Component_TryGet(ref Core.Actors.Modules.VehicleModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "Remove")]
        public static void VehicleModule_Component_Remove(ref Core.Actors.Modules.VehicleModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "Add")]
        public static void VehicleModule_Component_Add(ref Core.Actors.Modules.VehicleModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.VehicleModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "Commit")]
        public static void VehicleModule_Component_Commit(ref Core.Actors.Modules.VehicleModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.VehicleModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "TryGetInChildren")]
        public static bool VehicleModule_Component_TryGetInChildren(ref Core.Actors.Modules.VehicleModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.VehicleModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.VehicleModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VehicleModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> VehicleModule_Component_GetComponentsCopy(ref Core.Actors.Modules.VehicleModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.VehicleModule.Component>.GetComponentsCopy(Core.Actors.Modules.VehicleModule.Component.Components);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "WriteComponents")]
        public static void VehicleModule_Component_WriteComponents(ref Core.Actors.Modules.VehicleModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.VehicleModule.Component>.WriteComponents(Core.Actors.Modules.VehicleModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "SetComponents")]
        public static void VehicleModule_Component_SetComponents(ref Core.Actors.Modules.VehicleModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.VehicleModule.Component>.SetComponents(Core.Actors.Modules.VehicleModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "ClearComponents")]
        public static void VehicleModule_Component_ClearComponents(ref Core.Actors.Modules.VehicleModule.Component self) => Core.Actors.Modules.VehicleModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VehicleModule/Component", "Dispose")]
        public static void VehicleModule_Component_Dispose(ref Core.Actors.Modules.VehicleModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "Serialize")]
        public static void VehicleModule_Component_Serialize(ref Core.Actors.Modules.VehicleModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "GetValue")]
        public static TValue VehicleModule_Component_GetValue<TValue>(ref Core.Actors.Modules.VehicleModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.VehicleModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.VehicleModule.Component> VehicleModule_Components() => Core.Actors.Modules.VehicleModule.Component.Components;

        [Restores("Core.Actors.Modules.VehicleModule", "get_Id")]
        public static string VehicleModule_Id(Core.Actors.Modules.VehicleModule self) => self.Name;

        // ---- VehicleDriverModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", ".cctor")]
        public static void VehicleDriverModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.VehicleDriverModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.VehicleDriverModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_SystemType")]
        public static Type VehicleDriverModule_Component_SystemType(ref Core.Actors.Modules.VehicleDriverModule.Component self) => typeof(Core.Actors.Modules.VehicleDriverModule.Component);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "TryGet")]
        public static bool VehicleDriverModule_Component_TryGet(ref Core.Actors.Modules.VehicleDriverModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleDriverModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "Remove")]
        public static void VehicleDriverModule_Component_Remove(ref Core.Actors.Modules.VehicleDriverModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleDriverModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "Add")]
        public static void VehicleDriverModule_Component_Add(ref Core.Actors.Modules.VehicleDriverModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.VehicleDriverModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "Commit")]
        public static void VehicleDriverModule_Component_Commit(ref Core.Actors.Modules.VehicleDriverModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.VehicleDriverModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "TryGetInChildren")]
        public static bool VehicleDriverModule_Component_TryGetInChildren(ref Core.Actors.Modules.VehicleDriverModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.VehicleDriverModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.VehicleDriverModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> VehicleDriverModule_Component_GetComponentsCopy(ref Core.Actors.Modules.VehicleDriverModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.VehicleDriverModule.Component>.GetComponentsCopy(Core.Actors.Modules.VehicleDriverModule.Component.Components);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "WriteComponents")]
        public static void VehicleDriverModule_Component_WriteComponents(ref Core.Actors.Modules.VehicleDriverModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.VehicleDriverModule.Component>.WriteComponents(Core.Actors.Modules.VehicleDriverModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "SetComponents")]
        public static void VehicleDriverModule_Component_SetComponents(ref Core.Actors.Modules.VehicleDriverModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.VehicleDriverModule.Component>.SetComponents(Core.Actors.Modules.VehicleDriverModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "ClearComponents")]
        public static void VehicleDriverModule_Component_ClearComponents(ref Core.Actors.Modules.VehicleDriverModule.Component self) => Core.Actors.Modules.VehicleDriverModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "Dispose")]
        public static void VehicleDriverModule_Component_Dispose(ref Core.Actors.Modules.VehicleDriverModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "Serialize")]
        public static void VehicleDriverModule_Component_Serialize(ref Core.Actors.Modules.VehicleDriverModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "IsValidComponent")]
        public static bool VehicleDriverModule_Component_IsValidComponent(ref Core.Actors.Modules.VehicleDriverModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "GetValue")]
        public static TValue VehicleDriverModule_Component_GetValue<TValue>(ref Core.Actors.Modules.VehicleDriverModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.VehicleDriverModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.VehicleDriverModule.Component> VehicleDriverModule_Components() => Core.Actors.Modules.VehicleDriverModule.Component.Components;

        [Restores("Core.Actors.Modules.VehicleDriverModule", "get_Id")]
        public static string VehicleDriverModule_Id(Core.Actors.Modules.VehicleDriverModule self) => self.Name;

        // ---- VehicleDockModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.VehicleDockModule/Component", ".cctor")]
        public static void VehicleDockModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.VehicleDockModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.VehicleDockModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "get_SystemType")]
        public static Type VehicleDockModule_Component_SystemType(ref Core.Actors.Modules.VehicleDockModule.Component self) => typeof(Core.Actors.Modules.VehicleDockModule.Component);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "TryGet")]
        public static bool VehicleDockModule_Component_TryGet(ref Core.Actors.Modules.VehicleDockModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleDockModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "Remove")]
        public static void VehicleDockModule_Component_Remove(ref Core.Actors.Modules.VehicleDockModule.Component self, int a_actorId) => Core.Actors.Modules.VehicleDockModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "Add")]
        public static void VehicleDockModule_Component_Add(ref Core.Actors.Modules.VehicleDockModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.VehicleDockModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "Commit")]
        public static void VehicleDockModule_Component_Commit(ref Core.Actors.Modules.VehicleDockModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.VehicleDockModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "TryGetInChildren")]
        public static bool VehicleDockModule_Component_TryGetInChildren(ref Core.Actors.Modules.VehicleDockModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.VehicleDockModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.VehicleDockModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> VehicleDockModule_Component_GetComponentsCopy(ref Core.Actors.Modules.VehicleDockModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.VehicleDockModule.Component>.GetComponentsCopy(Core.Actors.Modules.VehicleDockModule.Component.Components);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "WriteComponents")]
        public static void VehicleDockModule_Component_WriteComponents(ref Core.Actors.Modules.VehicleDockModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.VehicleDockModule.Component>.WriteComponents(Core.Actors.Modules.VehicleDockModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "SetComponents")]
        public static void VehicleDockModule_Component_SetComponents(ref Core.Actors.Modules.VehicleDockModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.VehicleDockModule.Component>.SetComponents(Core.Actors.Modules.VehicleDockModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "ClearComponents")]
        public static void VehicleDockModule_Component_ClearComponents(ref Core.Actors.Modules.VehicleDockModule.Component self) => Core.Actors.Modules.VehicleDockModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "Dispose")]
        public static void VehicleDockModule_Component_Dispose(ref Core.Actors.Modules.VehicleDockModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VehicleDockModule/Component", "Serialize")]
        public static void VehicleDockModule_Component_Serialize(ref Core.Actors.Modules.VehicleDockModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.VehicleDockModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.VehicleDockModule.Component> VehicleDockModule_Components() => Core.Actors.Modules.VehicleDockModule.Component.Components;

        [Restores("Core.Actors.Modules.VehicleDockModule", "get_Id")]
        public static string VehicleDockModule_Id(Core.Actors.Modules.VehicleDockModule self) => self.Name;

        // ---- DockModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Dockable.DockModule/Component", ".cctor")]
        public static void DockModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Dockable.DockModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Dockable.DockModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Dockable.DockModule/Component", "get_SystemType")]
        public static Type DockModule_Component_SystemType(ref Core.Actors.Dockable.DockModule.Component self) => typeof(Core.Actors.Dockable.DockModule.Component);

        [Restores("Core.Actors.Dockable.DockModule/Component", "TryGet")]
        public static bool DockModule_Component_TryGet(ref Core.Actors.Dockable.DockModule.Component self, int a_actorId) => Core.Actors.Dockable.DockModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Dockable.DockModule/Component", "Remove")]
        public static void DockModule_Component_Remove(ref Core.Actors.Dockable.DockModule.Component self, int a_actorId) => Core.Actors.Dockable.DockModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Dockable.DockModule/Component", "Add")]
        public static void DockModule_Component_Add(ref Core.Actors.Dockable.DockModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Dockable.DockModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Dockable.DockModule/Component", "Commit")]
        public static void DockModule_Component_Commit(ref Core.Actors.Dockable.DockModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Dockable.DockModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Dockable.DockModule/Component", "TryGetInChildren")]
        public static bool DockModule_Component_TryGetInChildren(ref Core.Actors.Dockable.DockModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Dockable.DockModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Dockable.DockModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Dockable.DockModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> DockModule_Component_GetComponentsCopy(ref Core.Actors.Dockable.DockModule.Component self) =>
            ComponentCollection<Core.Actors.Dockable.DockModule.Component>.GetComponentsCopy(Core.Actors.Dockable.DockModule.Component.Components);

        [Restores("Core.Actors.Dockable.DockModule/Component", "WriteComponents")]
        public static void DockModule_Component_WriteComponents(ref Core.Actors.Dockable.DockModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Dockable.DockModule.Component>.WriteComponents(Core.Actors.Dockable.DockModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Dockable.DockModule/Component", "SetComponents")]
        public static void DockModule_Component_SetComponents(ref Core.Actors.Dockable.DockModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Dockable.DockModule.Component>.SetComponents(Core.Actors.Dockable.DockModule.Component.Components, a_components);

        [Restores("Core.Actors.Dockable.DockModule/Component", "ClearComponents")]
        public static void DockModule_Component_ClearComponents(ref Core.Actors.Dockable.DockModule.Component self) => Core.Actors.Dockable.DockModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Dockable.DockModule/Component", "Dispose")]
        public static void DockModule_Component_Dispose(ref Core.Actors.Dockable.DockModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Dockable.DockModule/Component", "Serialize")]
        public static void DockModule_Component_Serialize(ref Core.Actors.Dockable.DockModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Dockable.DockModule/Component", "IsValidComponent")]
        public static bool DockModule_Component_IsValidComponent(ref Core.Actors.Dockable.DockModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Dockable.DockModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Dockable.DockModule.Component> DockModule_Components() => Core.Actors.Dockable.DockModule.Component.Components;

        [Restores("Core.Actors.Dockable.DockModule", "get_Id")]
        public static string DockModule_Id(Core.Actors.Dockable.DockModule self) => self.Name;

        // ---- GarageModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.GarageModule/Component", ".cctor")]
        public static void GarageModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.GarageModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.GarageModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.GarageModule/Component", "get_SystemType")]
        public static Type GarageModule_Component_SystemType(ref Core.Actors.Modules.GarageModule.Component self) => typeof(Core.Actors.Modules.GarageModule.Component);

        [Restores("Core.Actors.Modules.GarageModule/Component", "TryGet")]
        public static bool GarageModule_Component_TryGet(ref Core.Actors.Modules.GarageModule.Component self, int a_actorId) => Core.Actors.Modules.GarageModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.GarageModule/Component", "Remove")]
        public static void GarageModule_Component_Remove(ref Core.Actors.Modules.GarageModule.Component self, int a_actorId) => Core.Actors.Modules.GarageModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.GarageModule/Component", "Add")]
        public static void GarageModule_Component_Add(ref Core.Actors.Modules.GarageModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.GarageModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.GarageModule/Component", "Commit")]
        public static void GarageModule_Component_Commit(ref Core.Actors.Modules.GarageModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.GarageModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.GarageModule/Component", "TryGetInChildren")]
        public static bool GarageModule_Component_TryGetInChildren(ref Core.Actors.Modules.GarageModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.GarageModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.GarageModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.GarageModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GarageModule_Component_GetComponentsCopy(ref Core.Actors.Modules.GarageModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.GarageModule.Component>.GetComponentsCopy(Core.Actors.Modules.GarageModule.Component.Components);

        [Restores("Core.Actors.Modules.GarageModule/Component", "WriteComponents")]
        public static void GarageModule_Component_WriteComponents(ref Core.Actors.Modules.GarageModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.GarageModule.Component>.WriteComponents(Core.Actors.Modules.GarageModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.GarageModule/Component", "SetComponents")]
        public static void GarageModule_Component_SetComponents(ref Core.Actors.Modules.GarageModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.GarageModule.Component>.SetComponents(Core.Actors.Modules.GarageModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.GarageModule/Component", "ClearComponents")]
        public static void GarageModule_Component_ClearComponents(ref Core.Actors.Modules.GarageModule.Component self) => Core.Actors.Modules.GarageModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.GarageModule/Component", "Dispose")]
        public static void GarageModule_Component_Dispose(ref Core.Actors.Modules.GarageModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.GarageModule/Component", "Serialize")]
        public static void GarageModule_Component_Serialize(ref Core.Actors.Modules.GarageModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.GarageModule/Component", "IsValidComponent")]
        public static bool GarageModule_Component_IsValidComponent(ref Core.Actors.Modules.GarageModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.GarageModule/Component", "GetValue")]
        public static TValue GarageModule_Component_GetValue<TValue>(ref Core.Actors.Modules.GarageModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.GarageModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.GarageModule.Component> GarageModule_Components() => Core.Actors.Modules.GarageModule.Component.Components;

        [Restores("Core.Actors.Modules.GarageModule", "get_Id")]
        public static string GarageModule_Id(Core.Actors.Modules.GarageModule self) => self.Name;

        // ---- OpenDoorModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.OpenDoorModule/Component", ".cctor")]
        public static void OpenDoorModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.OpenDoorModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.OpenDoorModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "get_SystemType")]
        public static Type OpenDoorModule_Component_SystemType(ref Core.Actors.Modules.OpenDoorModule.Component self) => typeof(Core.Actors.Modules.OpenDoorModule.Component);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "TryGet")]
        public static bool OpenDoorModule_Component_TryGet(ref Core.Actors.Modules.OpenDoorModule.Component self, int a_actorId) => Core.Actors.Modules.OpenDoorModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "Remove")]
        public static void OpenDoorModule_Component_Remove(ref Core.Actors.Modules.OpenDoorModule.Component self, int a_actorId) => Core.Actors.Modules.OpenDoorModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "Add")]
        public static void OpenDoorModule_Component_Add(ref Core.Actors.Modules.OpenDoorModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.OpenDoorModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "Commit")]
        public static void OpenDoorModule_Component_Commit(ref Core.Actors.Modules.OpenDoorModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.OpenDoorModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "TryGetInChildren")]
        public static bool OpenDoorModule_Component_TryGetInChildren(ref Core.Actors.Modules.OpenDoorModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.OpenDoorModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.OpenDoorModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> OpenDoorModule_Component_GetComponentsCopy(ref Core.Actors.Modules.OpenDoorModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.OpenDoorModule.Component>.GetComponentsCopy(Core.Actors.Modules.OpenDoorModule.Component.Components);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "WriteComponents")]
        public static void OpenDoorModule_Component_WriteComponents(ref Core.Actors.Modules.OpenDoorModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.OpenDoorModule.Component>.WriteComponents(Core.Actors.Modules.OpenDoorModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "SetComponents")]
        public static void OpenDoorModule_Component_SetComponents(ref Core.Actors.Modules.OpenDoorModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.OpenDoorModule.Component>.SetComponents(Core.Actors.Modules.OpenDoorModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "ClearComponents")]
        public static void OpenDoorModule_Component_ClearComponents(ref Core.Actors.Modules.OpenDoorModule.Component self) => Core.Actors.Modules.OpenDoorModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "Dispose")]
        public static void OpenDoorModule_Component_Dispose(ref Core.Actors.Modules.OpenDoorModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "Serialize")]
        public static void OpenDoorModule_Component_Serialize(ref Core.Actors.Modules.OpenDoorModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.OpenDoorModule/Component", "GetValue")]
        public static TValue OpenDoorModule_Component_GetValue<TValue>(ref Core.Actors.Modules.OpenDoorModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.OpenDoorModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.OpenDoorModule.Component> OpenDoorModule_Components() => Core.Actors.Modules.OpenDoorModule.Component.Components;

        [Restores("Core.Actors.Modules.OpenDoorModule", "get_Id")]
        public static string OpenDoorModule_Id(Core.Actors.Modules.OpenDoorModule self) => self.Name;

        // ---- TransitionModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.TransitionModule/Component", ".cctor")]
        public static void TransitionModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.TransitionModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.TransitionModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "get_SystemType")]
        public static Type TransitionModule_Component_SystemType(ref Core.Actors.Modules.TransitionModule.Component self) => typeof(Core.Actors.Modules.TransitionModule.Component);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "TryGet")]
        public static bool TransitionModule_Component_TryGet(ref Core.Actors.Modules.TransitionModule.Component self, int a_actorId) => Core.Actors.Modules.TransitionModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "Remove")]
        public static void TransitionModule_Component_Remove(ref Core.Actors.Modules.TransitionModule.Component self, int a_actorId) => Core.Actors.Modules.TransitionModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "Add")]
        public static void TransitionModule_Component_Add(ref Core.Actors.Modules.TransitionModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.TransitionModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "Commit")]
        public static void TransitionModule_Component_Commit(ref Core.Actors.Modules.TransitionModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.TransitionModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "TryGetInChildren")]
        public static bool TransitionModule_Component_TryGetInChildren(ref Core.Actors.Modules.TransitionModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.TransitionModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.TransitionModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TransitionModule_Component_GetComponentsCopy(ref Core.Actors.Modules.TransitionModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.TransitionModule.Component>.GetComponentsCopy(Core.Actors.Modules.TransitionModule.Component.Components);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "WriteComponents")]
        public static void TransitionModule_Component_WriteComponents(ref Core.Actors.Modules.TransitionModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.TransitionModule.Component>.WriteComponents(Core.Actors.Modules.TransitionModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "SetComponents")]
        public static void TransitionModule_Component_SetComponents(ref Core.Actors.Modules.TransitionModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.TransitionModule.Component>.SetComponents(Core.Actors.Modules.TransitionModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "ClearComponents")]
        public static void TransitionModule_Component_ClearComponents(ref Core.Actors.Modules.TransitionModule.Component self) => Core.Actors.Modules.TransitionModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.TransitionModule/Component", "Dispose")]
        public static void TransitionModule_Component_Dispose(ref Core.Actors.Modules.TransitionModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "Serialize")]
        public static void TransitionModule_Component_Serialize(ref Core.Actors.Modules.TransitionModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.TransitionModule/Component", "GetValue")]
        public static TValue TransitionModule_Component_GetValue<TValue>(ref Core.Actors.Modules.TransitionModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.TransitionModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.TransitionModule.Component> TransitionModule_Components() => Core.Actors.Modules.TransitionModule.Component.Components;

        // ---- PathCollisionModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PathCollisionModule/Component", ".cctor")]
        public static void PathCollisionModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.PathCollisionModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.PathCollisionModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "get_SystemType")]
        public static Type PathCollisionModule_Component_SystemType(ref Core.Actors.Modules.PathCollisionModule.Component self) => typeof(Core.Actors.Modules.PathCollisionModule.Component);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "TryGet")]
        public static bool PathCollisionModule_Component_TryGet(ref Core.Actors.Modules.PathCollisionModule.Component self, int a_actorId) => Core.Actors.Modules.PathCollisionModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "Remove")]
        public static void PathCollisionModule_Component_Remove(ref Core.Actors.Modules.PathCollisionModule.Component self, int a_actorId) => Core.Actors.Modules.PathCollisionModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "Add")]
        public static void PathCollisionModule_Component_Add(ref Core.Actors.Modules.PathCollisionModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.PathCollisionModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "Commit")]
        public static void PathCollisionModule_Component_Commit(ref Core.Actors.Modules.PathCollisionModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.PathCollisionModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "TryGetInChildren")]
        public static bool PathCollisionModule_Component_TryGetInChildren(ref Core.Actors.Modules.PathCollisionModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.PathCollisionModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.PathCollisionModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PathCollisionModule_Component_GetComponentsCopy(ref Core.Actors.Modules.PathCollisionModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.PathCollisionModule.Component>.GetComponentsCopy(Core.Actors.Modules.PathCollisionModule.Component.Components);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "WriteComponents")]
        public static void PathCollisionModule_Component_WriteComponents(ref Core.Actors.Modules.PathCollisionModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.PathCollisionModule.Component>.WriteComponents(Core.Actors.Modules.PathCollisionModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "SetComponents")]
        public static void PathCollisionModule_Component_SetComponents(ref Core.Actors.Modules.PathCollisionModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.PathCollisionModule.Component>.SetComponents(Core.Actors.Modules.PathCollisionModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "ClearComponents")]
        public static void PathCollisionModule_Component_ClearComponents(ref Core.Actors.Modules.PathCollisionModule.Component self) => Core.Actors.Modules.PathCollisionModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "Dispose")]
        public static void PathCollisionModule_Component_Dispose(ref Core.Actors.Modules.PathCollisionModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "IsValidComponent")]
        public static bool PathCollisionModule_Component_IsValidComponent(ref Core.Actors.Modules.PathCollisionModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.PathCollisionModule/Component", "GetValue")]
        public static TValue PathCollisionModule_Component_GetValue<TValue>(ref Core.Actors.Modules.PathCollisionModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.PathCollisionModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.PathCollisionModule.Component> PathCollisionModule_Components() => Core.Actors.Modules.PathCollisionModule.Component.Components;

        // ---- ObstacleModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ObstacleModule/Component", ".cctor")]
        public static void ObstacleModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.ObstacleModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.ObstacleModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "get_SystemType")]
        public static Type ObstacleModule_Component_SystemType(ref Core.Actors.Modules.ObstacleModule.Component self) => typeof(Core.Actors.Modules.ObstacleModule.Component);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "TryGet")]
        public static bool ObstacleModule_Component_TryGet(ref Core.Actors.Modules.ObstacleModule.Component self, int a_actorId) => Core.Actors.Modules.ObstacleModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "Remove")]
        public static void ObstacleModule_Component_Remove(ref Core.Actors.Modules.ObstacleModule.Component self, int a_actorId) => Core.Actors.Modules.ObstacleModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "Add")]
        public static void ObstacleModule_Component_Add(ref Core.Actors.Modules.ObstacleModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.ObstacleModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "Commit")]
        public static void ObstacleModule_Component_Commit(ref Core.Actors.Modules.ObstacleModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.ObstacleModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "TryGetInChildren")]
        public static bool ObstacleModule_Component_TryGetInChildren(ref Core.Actors.Modules.ObstacleModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.ObstacleModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.ObstacleModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ObstacleModule_Component_GetComponentsCopy(ref Core.Actors.Modules.ObstacleModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.ObstacleModule.Component>.GetComponentsCopy(Core.Actors.Modules.ObstacleModule.Component.Components);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "WriteComponents")]
        public static void ObstacleModule_Component_WriteComponents(ref Core.Actors.Modules.ObstacleModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.ObstacleModule.Component>.WriteComponents(Core.Actors.Modules.ObstacleModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "SetComponents")]
        public static void ObstacleModule_Component_SetComponents(ref Core.Actors.Modules.ObstacleModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.ObstacleModule.Component>.SetComponents(Core.Actors.Modules.ObstacleModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "ClearComponents")]
        public static void ObstacleModule_Component_ClearComponents(ref Core.Actors.Modules.ObstacleModule.Component self) => Core.Actors.Modules.ObstacleModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "Dispose")]
        public static void ObstacleModule_Component_Dispose(ref Core.Actors.Modules.ObstacleModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "IsValidComponent")]
        public static bool ObstacleModule_Component_IsValidComponent(ref Core.Actors.Modules.ObstacleModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ObstacleModule/Component", "GetValue")]
        public static TValue ObstacleModule_Component_GetValue<TValue>(ref Core.Actors.Modules.ObstacleModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.ObstacleModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.ObstacleModule.Component> ObstacleModule_Components() => Core.Actors.Modules.ObstacleModule.Component.Components;

        // ---- FootprintCollisionModifierModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", ".cctor")]
        public static void FootprintCollisionModifierModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.FootprintCollisionModifierModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "get_SystemType")]
        public static Type FootprintCollisionModifierModule_Component_SystemType(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self) => typeof(Core.Actors.Modules.FootprintCollisionModifierModule.Component);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "TryGet")]
        public static bool FootprintCollisionModifierModule_Component_TryGet(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, int a_actorId) => Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "Remove")]
        public static void FootprintCollisionModifierModule_Component_Remove(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, int a_actorId) => Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "Add")]
        public static void FootprintCollisionModifierModule_Component_Add(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "Commit")]
        public static void FootprintCollisionModifierModule_Component_Commit(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "TryGetInChildren")]
        public static bool FootprintCollisionModifierModule_Component_TryGetInChildren(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.FootprintCollisionModifierModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> FootprintCollisionModifierModule_Component_GetComponentsCopy(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.FootprintCollisionModifierModule.Component>.GetComponentsCopy(Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "WriteComponents")]
        public static void FootprintCollisionModifierModule_Component_WriteComponents(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.FootprintCollisionModifierModule.Component>.WriteComponents(Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "SetComponents")]
        public static void FootprintCollisionModifierModule_Component_SetComponents(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.FootprintCollisionModifierModule.Component>.SetComponents(Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "ClearComponents")]
        public static void FootprintCollisionModifierModule_Component_ClearComponents(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self) => Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "Dispose")]
        public static void FootprintCollisionModifierModule_Component_Dispose(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "IsValidComponent")]
        public static bool FootprintCollisionModifierModule_Component_IsValidComponent(ref Core.Actors.Modules.FootprintCollisionModifierModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.FootprintCollisionModifierModule.Component> FootprintCollisionModifierModule_Components() => Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components;

        // ---- PlayerLocationHistoryModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", ".cctor")]
        public static void PlayerLocationHistoryModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.PlayerLocationHistoryModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "get_SystemType")]
        public static Type PlayerLocationHistoryModule_Component_SystemType(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self) => typeof(Core.Actors.Modules.PlayerLocationHistoryModule.Component);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "TryGet")]
        public static bool PlayerLocationHistoryModule_Component_TryGet(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, int a_actorId) => Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "Remove")]
        public static void PlayerLocationHistoryModule_Component_Remove(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, int a_actorId) => Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "Add")]
        public static void PlayerLocationHistoryModule_Component_Add(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "Commit")]
        public static void PlayerLocationHistoryModule_Component_Commit(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "TryGetInChildren")]
        public static bool PlayerLocationHistoryModule_Component_TryGetInChildren(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.PlayerLocationHistoryModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PlayerLocationHistoryModule_Component_GetComponentsCopy(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.PlayerLocationHistoryModule.Component>.GetComponentsCopy(Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "WriteComponents")]
        public static void PlayerLocationHistoryModule_Component_WriteComponents(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.PlayerLocationHistoryModule.Component>.WriteComponents(Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "SetComponents")]
        public static void PlayerLocationHistoryModule_Component_SetComponents(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.PlayerLocationHistoryModule.Component>.SetComponents(Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "ClearComponents")]
        public static void PlayerLocationHistoryModule_Component_ClearComponents(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self) => Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "Dispose")]
        public static void PlayerLocationHistoryModule_Component_Dispose(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule/Component", "Serialize")]
        public static void PlayerLocationHistoryModule_Component_Serialize(ref Core.Actors.Modules.PlayerLocationHistoryModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.PlayerLocationHistoryModule.Component> PlayerLocationHistoryModule_Components() => Core.Actors.Modules.PlayerLocationHistoryModule.Component.Components;

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule", "get_Id")]
        public static string PlayerLocationHistoryModule_Id(Core.Actors.Modules.PlayerLocationHistoryModule self) => self.Name;

        // ---- GhostingModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.GhostingModule/Component", ".cctor")]
        public static void GhostingModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.GhostingModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.GhostingModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.GhostingModule/Component", "get_SystemType")]
        public static Type GhostingModule_Component_SystemType(ref Core.Actors.Modules.GhostingModule.Component self) => typeof(Core.Actors.Modules.GhostingModule.Component);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "TryGet")]
        public static bool GhostingModule_Component_TryGet(ref Core.Actors.Modules.GhostingModule.Component self, int a_actorId) => Core.Actors.Modules.GhostingModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "Remove")]
        public static void GhostingModule_Component_Remove(ref Core.Actors.Modules.GhostingModule.Component self, int a_actorId) => Core.Actors.Modules.GhostingModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "Add")]
        public static void GhostingModule_Component_Add(ref Core.Actors.Modules.GhostingModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.GhostingModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "Commit")]
        public static void GhostingModule_Component_Commit(ref Core.Actors.Modules.GhostingModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.GhostingModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "TryGetInChildren")]
        public static bool GhostingModule_Component_TryGetInChildren(ref Core.Actors.Modules.GhostingModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.GhostingModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.GhostingModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.GhostingModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GhostingModule_Component_GetComponentsCopy(ref Core.Actors.Modules.GhostingModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.GhostingModule.Component>.GetComponentsCopy(Core.Actors.Modules.GhostingModule.Component.Components);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "WriteComponents")]
        public static void GhostingModule_Component_WriteComponents(ref Core.Actors.Modules.GhostingModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.GhostingModule.Component>.WriteComponents(Core.Actors.Modules.GhostingModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "SetComponents")]
        public static void GhostingModule_Component_SetComponents(ref Core.Actors.Modules.GhostingModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.GhostingModule.Component>.SetComponents(Core.Actors.Modules.GhostingModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "ClearComponents")]
        public static void GhostingModule_Component_ClearComponents(ref Core.Actors.Modules.GhostingModule.Component self) => Core.Actors.Modules.GhostingModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.GhostingModule/Component", "Dispose")]
        public static void GhostingModule_Component_Dispose(ref Core.Actors.Modules.GhostingModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "Serialize")]
        public static void GhostingModule_Component_Serialize(ref Core.Actors.Modules.GhostingModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "GetValue")]
        public static TValue GhostingModule_Component_GetValue<TValue>(ref Core.Actors.Modules.GhostingModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.GhostingModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.GhostingModule.Component> GhostingModule_Components() => Core.Actors.Modules.GhostingModule.Component.Components;

        [Restores("Core.Actors.Modules.GhostingModule", "get_Id")]
        public static string GhostingModule_Id(Core.Actors.Modules.GhostingModule self) => self.Name;

        // ---- SpeedBoostModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", ".cctor")]
        public static void SpeedBoostModule_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.SpeedBoostModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.SpeedBoostModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "get_SystemType")]
        public static Type SpeedBoostModule_Component_SystemType(ref Core.Actors.Modules.SpeedBoostModule.Component self) => typeof(Core.Actors.Modules.SpeedBoostModule.Component);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "TryGet")]
        public static bool SpeedBoostModule_Component_TryGet(ref Core.Actors.Modules.SpeedBoostModule.Component self, int a_actorId) => Core.Actors.Modules.SpeedBoostModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "Remove")]
        public static void SpeedBoostModule_Component_Remove(ref Core.Actors.Modules.SpeedBoostModule.Component self, int a_actorId) => Core.Actors.Modules.SpeedBoostModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "Add")]
        public static void SpeedBoostModule_Component_Add(ref Core.Actors.Modules.SpeedBoostModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.SpeedBoostModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "Commit")]
        public static void SpeedBoostModule_Component_Commit(ref Core.Actors.Modules.SpeedBoostModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.SpeedBoostModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "TryGetInChildren")]
        public static bool SpeedBoostModule_Component_TryGetInChildren(ref Core.Actors.Modules.SpeedBoostModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.SpeedBoostModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.SpeedBoostModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SpeedBoostModule_Component_GetComponentsCopy(ref Core.Actors.Modules.SpeedBoostModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.SpeedBoostModule.Component>.GetComponentsCopy(Core.Actors.Modules.SpeedBoostModule.Component.Components);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "WriteComponents")]
        public static void SpeedBoostModule_Component_WriteComponents(ref Core.Actors.Modules.SpeedBoostModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.SpeedBoostModule.Component>.WriteComponents(Core.Actors.Modules.SpeedBoostModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "SetComponents")]
        public static void SpeedBoostModule_Component_SetComponents(ref Core.Actors.Modules.SpeedBoostModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.SpeedBoostModule.Component>.SetComponents(Core.Actors.Modules.SpeedBoostModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "ClearComponents")]
        public static void SpeedBoostModule_Component_ClearComponents(ref Core.Actors.Modules.SpeedBoostModule.Component self) => Core.Actors.Modules.SpeedBoostModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "Dispose")]
        public static void SpeedBoostModule_Component_Dispose(ref Core.Actors.Modules.SpeedBoostModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "IsValidComponent")]
        public static bool SpeedBoostModule_Component_IsValidComponent(ref Core.Actors.Modules.SpeedBoostModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.SpeedBoostModule/Component", "GetValue")]
        public static TValue SpeedBoostModule_Component_GetValue<TValue>(ref Core.Actors.Modules.SpeedBoostModule.Component self, string a_command, TValue a_default) => a_default;

        [Restores("Core.Actors.Modules.SpeedBoostModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.SpeedBoostModule.Component> SpeedBoostModule_Components() => Core.Actors.Modules.SpeedBoostModule.Component.Components;

        [Restores("Core.Actors.Modules.SpeedBoostModule", "get_Id")]
        public static string SpeedBoostModule_Id(Core.Actors.Modules.SpeedBoostModule self) => self.Name;

        // ================= module .ctors (field initialisers) =================
        [Restores("Core.Actors.Modules.NPCDefinitionModule", ".ctor")]
        public static void NPCDefinitionModule_Ctor(NPCDefinitionModule self) => self.Name = "NPC Definition";

        [Restores("Core.NPC.NPCTraitModule", ".ctor")]
        public static void NPCTraitModule_Ctor(NPCTraitModule self) => self.Name = "Traits";

        [Restores("Core.Feelings.FeelingsModule", ".ctor")]
        public static void FeelingsModule_Ctor(FeelingsModule self) => self.Name = "Feelings";

        [Restores("Core.Actors.Modules.DialogueModule", ".ctor")]
        public static void DialogueModule_Ctor(DialogueModule self) {
            self.Name = "Dialogue";
            self.RepeatIndex = -1;
        }

        [Restores("Core.Actors.Modules.ScheduleModule", ".ctor")]
        public static void ScheduleModule_Ctor(ScheduleModule self) => self.Name = "Schedule";

        [Restores("Core.Actors.Wander.WanderModule", ".ctor")]
        public static void WanderModule_Ctor(WanderModule self) => self.Name = "Wander";

        [Restores("Core.Actors.ActionStage.EmoteProviderModule", ".ctor")]
        public static void EmoteProviderModule_Ctor(EmoteProviderModule self) => self.Name = "Emote Provider";

        [Restores("Core.Reactions.ReactionsModule", ".ctor")]
        public static void ReactionsModule_Ctor(ReactionsModule self) => self.Name = "Reactions";

        [Restores("Core.NPC.BodyModModule", ".ctor")]
        public static void BodyModModule_Ctor(BodyModModule self) => self.Name = "Body Mod";

        [Restores("Core.Actors.Modules.PersonalItemModule", ".ctor")]
        public static void PersonalItemModule_Ctor(PersonalItemModule self) => self.Name = "Personal Item Module";

        [Restores("Core.Actors.Modules.WalletModule", ".ctor")]
        public static void WalletModule_Ctor(WalletModule self) => self.Name = "Wallet";

        [Restores("Core.Actors.Modules.EGOWalletModule", ".ctor")]
        public static void EGOWalletModule_Ctor(EGOWalletModule self) => self.Name = "EGO Wallet";

        [Restores("Core.Actors.Modules.VehicleModule", ".ctor")]
        public static void VehicleModule_Ctor(VehicleModule self) {
            self.Name = "Vehicle";
            self.CanParkInGarage = true;
        }

        [Restores("Core.Actors.Modules.VehicleDriverModule", ".ctor")]
        public static void VehicleDriverModule_Ctor(VehicleDriverModule self) => self.Name = "VehicleDriver";

        [Restores("Core.Actors.Modules.VehicleDockModule", ".ctor")]
        public static void VehicleDockModule_Ctor(VehicleDockModule self) {
            self.Name = "Vehicle Dock";
            self.ParkedOffset = new Vector2(0.5f, 0.5f);
        }

        [Restores("Core.Actors.Dockable.DockModule", ".ctor")]
        public static void DockModule_Ctor(DockModule self) => self.Name = "Dock";

        [Restores("Core.Actors.Modules.GarageModule", ".ctor")]
        public static void GarageModule_Ctor(GarageModule self) {
            self.Name = "Garage";
            self.GarageDoorTime = 2f;
            GarageModule.__f_VehicleLocalPosition(self) = new Vector2(0f, 1f);
        }

        [Restores("Core.Actors.Modules.OpenDoorModule", ".ctor")]
        public static void OpenDoorModule_Ctor(OpenDoorModule self) => self.Name = "Open Doors";

        [Restores("Core.Actors.Modules.TransitionModule", ".ctor")]
        public static void TransitionModule_Ctor(TransitionModule self) => self.Name = "Transition";

        [Restores("Core.Transitions.Subways.SubwayModule", ".ctor")]
        public static void SubwayModule_Ctor(SubwayModule self) => self.Name = "Subway";

        [Restores("Core.Actors.Modules.PathCollisionModule", ".ctor")]
        public static void PathCollisionModule_Ctor(PathCollisionModule self) => self.Name = "PathCollision";

        [Restores("Core.Actors.Modules.ObstacleModule", ".ctor")]
        public static void ObstacleModule_Ctor(ObstacleModule self) {
            self.Name = "Obstacle";
            self.Footprint = new List<Vector2Int> { Vector2Int.zero };
        }

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule", ".ctor")]
        public static void PlayerLocationHistoryModule_Ctor(PlayerLocationHistoryModule self) => self.Name = "Position";

        [Restores("Core.Actors.Modules.GhostingModule", ".ctor")]
        public static void GhostingModule_Ctor(GhostingModule self) => self.Name = "Ghosting";

        [Restores("Core.Actors.Modules.SpeedBoostModule", ".ctor")]
        public static void SpeedBoostModule_Ctor(SpeedBoostModule self) => self.Name = "Speed Boost";

        // ================= module getters =================
        [Restores("Core.Actors.Modules.HoldModule", "get_CreateActor")]
        public static bool HoldModule_CreateActor(HoldModule self) => true;

        [Restores("Core.Actors.Dockable.DockModule", "get_CreateActor")]
        public static bool DockModule_CreateActor(DockModule self) => true;

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule", "get_Name")]
        public static string FootprintCollisionModifierModule_Name(FootprintCollisionModifierModule self) => "Footprint Collision Modifier";

        [Restores("Core.Actors.Modules.VehicleModule", "get_EngineAudioType")]
        public static VehicleModule.EEngineAudioType VehicleModule_EngineAudioType(VehicleModule self) => VehicleModule.__f_m_engineAudioType(self);

        [Restores("Core.Actors.Modules.VehicleModule", "GetVehicleType")]
        public static VehicleModule.EVehicleType VehicleModule_GetVehicleType(VehicleModule self) => VehicleModule.__f_m_vehicleType(self);

        [Restores("Core.Actors.Dockable.DockModule", "get_StorageSize")]
        public static Vector2Int DockModule_StorageSize(DockModule self) => DockModule.__f_m_storageSize(self);

        [Restores("Core.Actors.Dockable.DockModule", "get_InvalidCells")]
        public static List<Vector2Int> DockModule_InvalidCells(DockModule self) => DockModule.__f_m_invalidCells(self);

        [Restores("Core.Actors.Dockable.DockModule", "get_ItemVisualPosition")]
        public static Vector3 DockModule_ItemVisualPosition(DockModule self) => DockModule.__f_m_itemVisualPosition(self);

        [Restores("Core.Actors.Dockable.DockModule", "set_ItemVisualPosition")]
        public static void DockModule_SetItemVisualPosition(DockModule self, Vector3 value) => DockModule.__f_m_itemVisualPosition(self) = value;

        [Restores("Core.Actors.Dockable.DockModule", "get_Rotation")]
        public static int DockModule_Rotation(DockModule self) => DockModule.__f_m_rotation(self);

        [Restores("Core.Actors.Dockable.DockModule", "get_LocalOffset")]
        public static Vector3 DockModule_LocalOffset(DockModule self) => DockModule.__f_m_itemVisualPosition(self);

        [Restores("Core.Actors.Dockable.DockModule", "get_LocalHeading")]
        public static Vector3 DockModule_LocalHeading(DockModule self) => DockHelper.GetHeading(self.DockType, self.LocalRotation);

        // Floor docks rotate about X, wall docks about Y (native builds the euler vector that way).
        [Restores("Core.Actors.Dockable.DockModule", "get_LocalRotation")]
        public static Quaternion DockModule_LocalRotation(DockModule self) {
            switch (self.DockType) {
                case DockGrid.EDockType.Floor: return Quaternion.Euler(DockModule.__f_m_rotation(self), 0f, 0f);
                case DockGrid.EDockType.Wall: return Quaternion.Euler(0f, DockModule.__f_m_rotation(self), 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.Dockable.DockModule", "get_StorageSizeVec3")]
        public static Vector3 DockModule_StorageSizeVec3(DockModule self) {
            var size = DockModule.__f_m_storageSize(self);
            switch (self.DockType) {
                case DockGrid.EDockType.Floor: return new Vector3(size.x, 0f, size.y);
                case DockGrid.EDockType.Wall: return new Vector3(size.x, size.y, 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // DockGrid's 3-arg .ctor is inlined natively (three field stores), so it is written out here.
        [Restores("Core.Actors.Dockable.DockModule", "CreateGrid")]
        public static DockGrid DockModule_CreateGrid(DockModule self) {
            var size = DockModule.__f_m_storageSize(self);
            var grid = new DockGrid(self.DockType, size.x, size.y);
            DockGrid.__f_m_dockType(grid) = self.DockType;
            DockGrid.__f_m_realWidth(grid) = size.x;
            DockGrid.__f_m_realHeight(grid) = size.y;
            return grid;
        }

        // ================= InitInternal =================
        [Restores("Core.Actors.Modules.NPCDefinitionModule", "InitInternal")]
        public static void NPCDefinitionModule_InitInternal(NPCDefinitionModule self, Actor a_actor) =>
            NPCDefinitionModule.Component.Components.Add(a_actor.Id, new NPCDefinitionModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.NPCDefinitionModule", "OnCreatedInternal")]
        public static void NPCDefinitionModule_OnCreatedInternal(NPCDefinitionModule self, Actor a_actor) {
            int id = a_actor.Id;
            var component = NPCDefinitionModule.Component.Components.Get(id);
            component.Init(id, self.m_npcDefLibrary, self.GetNPCDef(false), false);
            NPCDefinitionModule.Component.Components.Commit(component, true);
        }

        [Restores("Core.NPC.NPCTraitModule", "InitInternal")]
        public static void NPCTraitModule_InitInternal(NPCTraitModule self, Actor a_actor) =>
            NPCTraitModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Feelings.FeelingsModule", "InitInternal")]
        public static void FeelingsModule_InitInternal(FeelingsModule self, Actor a_actor) =>
            FeelingsModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Feelings.FeelingsModule/Component", ".cctor")]
        public static void FeelingsModule_Component_Cctor() {
            var collection = new ComponentCollection<FeelingsModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            FeelingsModule.Component.Components = collection;
            var range = default(FloatRange);
            range.Min = -1f;
            range.Max = 1f;
            FeelingsModule.Component.__f_DEFAULT_MOOD_RANGE() = range;
        }

        [Restores("Core.Actors.Modules.DialogueModule", "InitInternal")]
        public static void DialogueModule_InitInternal(DialogueModule self, Actor a_actor) {
            List<DialogueSO> dialogues = self.Dialogues != null ? new List<DialogueSO>(self.Dialogues) : new List<DialogueSO>();
            var component = new DialogueModule.Component { Source = self, RepeatableIndex = self.RepeatIndex };
            DialogueModule.Component.__f_m_dialogues(ref component) = dialogues;
            DialogueModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.ScheduleModule", "InitInternal")]
        public static void ScheduleModule_InitInternal(ScheduleModule self, Actor a_actor) {
            var component = new ScheduleModule.Component { ActorId = a_actor.Id, Source = self };
            ScheduleModule.Component.Components.Add(a_actor.Id, component, false, false);
            var schedule = ScheduleModule.__f_m_schedule(self);
            if (schedule != null) schedule.AddScheduleComponent(a_actor);
        }

        [Restores("Core.Actors.Wander.WanderModule", "InitInternal")]
        public static void WanderModule_InitInternal(WanderModule self, Actor a_actor) =>
            WanderModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Actors.ActionStage.EmoteProviderModule", "InitInternal")]
        public static void EmoteProviderModule_InitInternal(EmoteProviderModule self, Actor a_actor) =>
            EmoteProviderModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Reactions.ReactionsModule", "InitInternal")]
        public static void ReactionsModule_InitInternal(ReactionsModule self, Actor a_actor) =>
            ReactionsModule.Component.Components.Add(a_actor.Id, new ReactionsModule.Component { Source = self }, false, false);

        [Restores("Core.NPC.BodyModModule", "InitInternal")]
        public static void BodyModModule_InitInternal(BodyModModule self, Actor a_actor) =>
            BodyModModule.Component.Components.Add(a_actor.Id, default, false, false);

        // Held items need a position and rotation on the holder; both are added with identity values if missing.
        [Restores("Core.Actors.Modules.HoldModule", "InitInternal")]
        public static void HoldModule_InitInternal(HoldModule self, Actor a_actor) {
            HoldModule.Component.Components.Add(a_actor.Id, new HoldModule.Component { Source = self }, false, false);
            EnsurePositionAndRotation(a_actor.Id, null);
        }

        // Native goes through PositionModule.get_Components / RotationModule.get_Components (same collections).
        // Hold uses an identity local rotation, Dock its docked rotation (only read when the rotation is missing).
        static void EnsurePositionAndRotation(int a_actorId, DockModule a_dock) {
            if (!PositionModule.Component.Components.Has(a_actorId))
                PositionModule.Component.Components.Add(a_actorId, default, false, false);
            if (!RotationModule.Component.Components.Has(a_actorId)) {
                var rotation = new RotationModule.Component { LocalRotation = a_dock != null ? a_dock.LocalRotation : Quaternion.identity, Rotation = Quaternion.identity };
                RotationModule.Component.Components.Add(a_actorId, rotation, false, false);
            }
        }

        [Restores("Core.Actors.Modules.PersonalItemModule", "InitInternal")]
        public static void PersonalItemModule_InitInternal(PersonalItemModule self, Actor a_actor) =>
            PersonalItemModule.Component.Components.Add(a_actor.Id, new PersonalItemModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.WalletModule", "InitInternal")]
        public static void WalletModule_InitInternal(WalletModule self, Actor a_actor) {
            var component = new WalletModule.Component { Source = self };
            WalletModule.Component.__f_m_count(ref component) = WalletModule.__f_m_startingValue(self);
            WalletModule.Component.__f_m_cap(ref component) = WalletModule.__f_m_startingCap(self);
            WalletModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.EGOWalletModule", "InitInternal")]
        public static void EGOWalletModule_InitInternal(EGOWalletModule self, Actor a_actor) {
            var component = new EGOWalletModule.Component { Source = self };
            EGOWalletModule.Component.__f_m_count(ref component) = EGOWalletModule.__f_m_defaultStartingAmount(self);
            EGOWalletModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.VehicleModule", "InitInternal")]
        public static void VehicleModule_InitInternal(VehicleModule self, Actor a_actor) {
            var component = new VehicleModule.Component { Source = self, PassengersActorInfo = new Dictionary<int, VehicleModule.PassengerInfo>() };
            VehicleModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.VehicleModule", "OnDestroyedInternal")]
        public static void VehicleModule_OnDestroyedInternal(VehicleModule self, Actor a_actor) =>
            VehicleDockUtils.ClearVehicleFromAllDocks(a_actor.Id);

        [Restores("Core.Actors.Modules.VehicleDriverModule", "InitInternal")]
        public static void VehicleDriverModule_InitInternal(VehicleDriverModule self, Actor a_actor) =>
            VehicleDriverModule.Component.Components.Add(a_actor.Id, new VehicleDriverModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.VehicleDockModule", "InitInternal")]
        public static void VehicleDockModule_InitInternal(VehicleDockModule self, Actor a_actor) =>
            VehicleDockModule.Component.Components.Add(a_actor.Id, new VehicleDockModule.Component { Source = self }, false, false);

        // Dock actors get their grid, plus position / docked rotation / single-cell footprint if missing.
        [Restores("Core.Actors.Dockable.DockModule", "InitInternal")]
        public static void DockModule_InitInternal(DockModule self, Actor a_actor) {
            if (!(Actor.__f_m_actorType(a_actor) is ModuleActorType))
                Log.Error(string.Format("Not a module actor type: {0}", a_actor), null);
            var grid = self.CreateGrid();
            var invalidCells = DockModule.__f_m_invalidCells(self);
            if (invalidCells != null && invalidCells.Count > 0) grid.BuildInvalidCells(invalidCells);
            int id = a_actor.Id;
            DockModule.Component.Components.Add(id, new DockModule.Component { Source = self, Grid = grid }, false, false);
            EnsurePositionAndRotation(id, self);
            if (!FootprintModule.Component.Components.Has(id))
                FootprintModule.Components.Add(id, FootprintModule.Component.FromFootprint(new List<Vector2Int> { Vector2Int.zero }), false, false);
        }

        [Restores("Core.Actors.Modules.GarageModule", "InitInternal")]
        public static void GarageModule_InitInternal(GarageModule self, Actor a_actor) =>
            GarageModule.Component.Components.Add(a_actor.Id, new GarageModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.OpenDoorModule", "InitInternal")]
        public static void OpenDoorModule_InitInternal(OpenDoorModule self, Actor a_actor) =>
            OpenDoorModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Actors.Modules.TransitionModule", "InitInternal")]
        public static void TransitionModule_InitInternal(TransitionModule self, Actor a_actor) =>
            TransitionModule.Component.Components.Add(a_actor.Id, new TransitionModule.Component { Source = self }, false, false);

        [Restores("Core.Transitions.Subways.SubwayModule", "OnCreatedInternal")]
        public static void SubwayModule_OnCreatedInternal(SubwayModule self, Actor a_actor) {
            if (NetworkState.IsOnlineCoopClient) return;
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetModule<SubwayManager>(out var subways))
                subways.TryConnectSubway(a_actor.Id);
        }

        [Restores("Core.Transitions.Subways.SubwayModule", "OnDestroyedInternal")]
        public static void SubwayModule_OnDestroyedInternal(SubwayModule self, Actor a_actor) {
            if (NetworkState.IsOnlineCoopClient) return;
            if (GhostingModule.Component.Components.Has(a_actor.Id)) return;
            TransitionModule.Component.TryDisconnect(a_actor.Id, out _);
        }

        [Restores("Core.Actors.Modules.PathCollisionModule", "InitInternal")]
        public static void PathCollisionModule_InitInternal(PathCollisionModule self, Actor a_actor) =>
            PathCollisionModule.Component.Components.Add(a_actor.Id, new PathCollisionModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.ObstacleModule", "InitInternal")]
        public static void ObstacleModule_InitInternal(ObstacleModule self, Actor a_actor) =>
            ObstacleModule.Component.Components.Add(a_actor.Id, new ObstacleModule.Component { Source = self }, false, false);

        // Native inlines Component.SetApplyState(true) when the modifier starts active.
        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule", "InitInternal")]
        public static void FootprintCollisionModifierModule_InitInternal(FootprintCollisionModifierModule self, Actor a_actor) {
            var component = new FootprintCollisionModifierModule.Component { Source = self };
            if (FootprintCollisionModifierModule.__f_m_activeByDefault(self))
                FootprintCollisionModifierModule.Component.__f_m_active(ref component) = true;
            FootprintCollisionModifierModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "get_IsActive")]
        public static bool FootprintCollisionModifier_IsActive(ref FootprintCollisionModifierModule.Component self) =>
            FootprintCollisionModifierModule.Component.__f_m_active(ref self);

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "SetApplyState")]
        public static bool FootprintCollisionModifier_SetApplyState(ref FootprintCollisionModifierModule.Component self, bool a_apply) {
            ref bool active = ref FootprintCollisionModifierModule.Component.__f_m_active(ref self);
            if (active == a_apply) return false;
            active = a_apply;
            return true;
        }

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "Serialize")]
        public static void FootprintCollisionModifier_Serialize(ref FootprintCollisionModifierModule.Component self, Serializer a_serializer) =>
            a_serializer.AddBool(66, ref FootprintCollisionModifierModule.Component.__f_m_active(ref self));

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "SerializeChild")]
        public static void FootprintCollisionModifier_SerializeChild(ref FootprintCollisionModifierModule.Component self, Serializer a_serializer) =>
            a_serializer.AddBool(66, ref FootprintCollisionModifierModule.Component.__f_m_active(ref self));

        [Restores("Core.Actors.Modules.PlayerLocationHistoryModule", "InitInternal")]
        public static void PlayerLocationHistoryModule_InitInternal(PlayerLocationHistoryModule self, Actor a_actor) =>
            PlayerLocationHistoryModule.Component.Components.Add(a_actor.Id, default, false, false);

        // Ghosting is the one module that replaces an existing component.
        [Restores("Core.Actors.Modules.GhostingModule", "InitInternal")]
        public static void GhostingModule_InitInternal(GhostingModule self, Actor a_actor) =>
            GhostingModule.Component.Components.Add(a_actor.Id, default, true, false);

        [Restores("Core.Actors.Modules.SpeedBoostModule", "InitInternal")]
        public static void SpeedBoostModule_InitInternal(SpeedBoostModule self, Actor a_actor) =>
            SpeedBoostModule.Component.Components.Add(a_actor.Id, new SpeedBoostModule.Component { Source = self }, false, false);
    }
}
