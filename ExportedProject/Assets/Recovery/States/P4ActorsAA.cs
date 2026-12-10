using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area actorsA: the rest of the types directly in Core.Actors and Core.Actors.Components
    // (translated from the native ISIL / disassembly of each method).
    public static class P4ActorsAA {
        const string NS = "Core.Actors.";
        const string NC = "Core.Actors.Components.";

        // ======================= trivial constructors / empty bodies =======================

        [Restores(NS + "ActorCollection", ".ctor")]
        public static void ActorCollection_Ctor(ActorCollection self) { }

        [Restores(NS + "ActorEventSO", ".ctor")]
        public static void ActorEventSO_Ctor(ActorEventSO self) { }

        [Restores(NS + "ActorEventSO/Instance", ".ctor")]
        public static void ActorEventInstance_Ctor(ActorEventSO.Instance self) { }

        [Restores(NS + "ActorEventSO/Instance", "SetDefaultValues")]
        public static void ActorEventInstance_SetDefaultValues(ActorEventSO.Instance self) { }

        [Restores(NS + "ActorEventSO/InstanceData", "SetDefaultValues")]
        public static void ActorEventInstanceData_SetDefaultValues(ActorEventSO.InstanceData self) { }

        [Restores(NS + "ActorTemplate", ".ctor")]
        public static void ActorTemplate_Ctor(ActorTemplate self) { }

        [Restores(NS + "ActorTemplateCollection", ".ctor")]
        public static void ActorTemplateCollection_Ctor(ActorTemplateCollection self) { }

        [Restores(NS + "ComponentGroup", ".ctor")]
        public static void ComponentGroup_Ctor(ComponentGroup self) { }

        [Restores(NS + "GlobalVars_Actors", ".ctor")]
        public static void GlobalVarsActors_Ctor(GlobalVars_Actors self) { }

        [Restores(NS + "GlobalVars_Actors/NameMapping", ".ctor")]
        public static void NameMapping_Ctor(GlobalVars_Actors.NameMapping self) { }

        // ======================= ActorModule =======================

        [Restores(NS + "ActorModule", ".ctor")]
        public static void ActorModule_Ctor(ActorModule self) { }

        // Native returns false whatever the tags are.
        [Restores(NS + "ActorModule", "Is")]
        public static bool ActorModule_Is(ActorModule self, EActorTag[] a_tags) => false;

        [Restores(NS + "ActorModule", "InitInternal")]
        public static void ActorModule_InitInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "PostInitChildrenInternal")]
        public static void ActorModule_PostInitChildrenInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "InitChildrenInternal")]
        public static void ActorModule_InitChildrenInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "OnCreatedInternal")]
        public static void ActorModule_OnCreatedInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "OnDestroyedInternal")]
        public static void ActorModule_OnDestroyedInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "OnPostLoadInternal")]
        public static void ActorModule_OnPostLoadInternal(ActorModule self, Actor a_actor) { }

        [Restores(NS + "ActorModule", "CheckIfDirty")]
        public static bool ActorModule_CheckIfDirty(ActorModule self) => false;

        // ======================= ActorDistanceSort =======================

        [Restores(NS + "ActorDistanceSort", "SortByDistance")]
        public static void DistanceSort_SortByDistance(ActorDistanceSort self, PositionModule.Component.LevelPosition a_sourcePosition, ref List<int> a_list) {
            ActorDistanceSort.__f_m_quickDistances(self).Clear();
            foreach (int actorId in a_list) {
                PositionModule.Component posC = PositionModule.Component.Components.Get(actorId);
                if (GridHelper.TryGetDistance(a_sourcePosition, PositionModule.Component.__f_m_levelPosition(ref posC), out int distance))
                    ActorDistanceSort.__f_m_quickDistances(self).Add(actorId, distance);
            }
            a_list.Sort(new Comparison<int>(self.DoSort));
        }

        // Actors without a cached distance sort last (+infinity).
        [Restores(NS + "ActorDistanceSort", "DoSort")]
        public static int DistanceSort_DoSort(ActorDistanceSort self, int a_x, int a_y) {
            bool hasX = ActorDistanceSort.__f_m_quickDistances(self).TryGetValue(a_x, out float distX);
            bool hasY = ActorDistanceSort.__f_m_quickDistances(self).TryGetValue(a_y, out float distY);
            if (!hasX) distX = float.PositiveInfinity;
            if (!hasY) distY = float.PositiveInfinity;
            return distX.CompareTo(distY);
        }

        // ======================= ActorEventSO.Instance =======================

        [Restores(NS + "ActorEventSO/Instance", "ToString")]
        public static string ActorEventInstance_ToString(ActorEventSO.Instance self) {
            object[] args = new object[4];
            args[0] = self.eventRef.name;
            args[1] = self.Data.Time;
            args[2] = self.Data.AnimLength;
            ActorEventSO.InstanceData data = self.Data;
            args[3] = data.GetNormalizedTime(self.Data.AnimLength);
            return string.Format("[{0}] {1:.00}/{2:.00} ({3:.00}%)", args);
        }

        // ======================= ActorTemplate =======================

        [Restores(NS + "ActorTemplate", "get_OverrideDisplayName")]
        public static OverrideValue<LocalizedString> ActorTemplate_GetOverrideDisplayName(ActorTemplate self) => self.m_displayName;

        [Restores(NS + "ActorTemplate", "CreateActorFromTemplate")]
        public static Actor ActorTemplate_CreateActorFromTemplate(ActorTemplate self, PositionModule.Component.LevelPosition a_position, int a_parent, string a_id, int a_specificId, bool a_sampleY, bool a_deferCreationEvent) {
            ActorType type = self.GetActorType();
            if (type == null)
                throw new Exception(string.Format("Unable to create an instance of {0}", self));
            return SingletonManager<ActorManager>.Instance.CreateActorWithPosition(type, a_position, a_parent, new Action<Actor>(self.InitActorWithTemplate), a_id, a_specificId, a_sampleY, a_deferCreationEvent, false, 0);
        }

        [Restores(NS + "ActorTemplate", "InitActorWithTemplate")]
        public static void ActorTemplate_InitActorWithTemplate(ActorTemplate self, Actor a_actor) {
            if (self.m_displayName.Override && ActorComponent.Components.TryGet(a_actor.Id, out ActorComponent actorC)) { // approx: inlined Actor.get_Id
                actorC.CustomName = OverrideValue<LocalizedString>.__f_m_value(ref self.m_displayName);
                ActorComponent.Components.Commit(actorC, true);
            }
            if (self.m_visualPrefab.Override && VisualModule.Components.TryGet(a_actor.Id, out VisualModule.Component visualC)) { // approx: inlined Actor.get_Id
                visualC.Override = OverrideValue<UnityEngine.AddressableAssets.AssetReferenceGameObject>.__f_m_value(ref self.m_visualPrefab);
                VisualModule.Components.Commit(visualC, true);
            }
            self.InitActorWithTemplateInternal(a_actor);
        }

        [Restores(NS + "ActorTemplate", "InitActorWithTemplateInternal")]
        public static void ActorTemplate_InitActorWithTemplateInternal(ActorTemplate self, Actor a_actor) { }

        // ======================= ComponentCollection<T> =======================

        [Restores(NS + "ComponentCollection`1", ".ctor")]
        public static void Collection_Ctor<T>(ComponentCollection<T> self) where T : struct, IActorComponent {
            self.SerializedComponentId = SerializedComponentId.None;
        }

        [Restores(NS + "ComponentCollection`1", ".cctor")]
        public static void Collection_Cctor<T>() where T : struct, IActorComponent {
            ComponentCollection<T>.__f_s_actorIdToComponent() = new Dictionary<int, T>();
        }

        [Restores(NS + "ComponentCollection`1", "ThreadSafetyCheck")]
        public static void Collection_ThreadSafetyCheck<T>() where T : struct, IActorComponent { }

        // ======================= ComponentGroup =======================

        [Restores(NS + "ComponentGroup", "ContainsType")]
        public static bool ComponentGroup_ContainsType(ComponentGroup self, Type a_type) {
            ComponentGroup[] groups = self.m_groups;
            for (int i = 0; i < groups.Length; i++) {
                if (groups[i].ContainsType(a_type)) return true;
            }
            Core.Data.TypeRef[] components = self.m_components;
            for (int i = 0; i < components.Length; i++) {
                if (a_type == components[i].Type) return true; // approx: inlined TypeRef.get_Type (native reads m_type)
            }
            return false;
        }

        [Restores(NS + "ComponentGroup", "Contains")]
        public static bool ComponentGroup_Contains<T>(ComponentGroup self) where T : IActorComponent => self.ContainsType(typeof(T));

        // ======================= ComponentHelper =======================

        [Restores(NS + "ComponentHelper", ".cctor")]
        public static void Helper_Cctor() {
            ComponentHelper.__f_s_builder() = new StringBuilder();
        }

        [Restores(NS + "ComponentHelper", "CheckEquals")]
        public static bool Helper_CheckEquals(object a_valueA, object a_valueB) {
            if (a_valueA == null) return a_valueB == null;
            if (a_valueB == null) return false;
            if (a_valueA.GetType() != a_valueB.GetType()) return false;
            if (a_valueA.Equals(a_valueB)) return true;
            if (a_valueA is IList listA && a_valueB is IList listB) {
                if (listA.Count != listB.Count) return false;
                for (int i = 0; i < listA.Count; i++) {
                    object itemB = listB[i];
                    object itemA = listA[i];
                    if (itemB != itemA) return false;
                }
                return true;
            }
            return a_valueA == a_valueB;
        }

        // The whole type dispatch sits in one try block; the handler returns "Error " + the exception text.
        [Restores(NS + "ComponentHelper", "GetPrettyValue")]
        public static string Helper_GetPrettyValue(object a_value) {
            if (a_value == null) return "NULL";
            try {
                if (a_value is string text) return text;
                if (a_value is IEnumerable<object> objects) return ComponentHelper.PrintT<object>(objects);
                if (a_value is Dictionary<object, object> dictionary) return ComponentHelper.PrintKV<object, object>(dictionary);
                if (a_value is IEnumerable enumerable) return ComponentHelper.PrintE(enumerable);
                if (a_value is IActorComponent component) return ComponentHelper.Print(component); // approx: inlined ComponentHelper.Print(IActorComponent)
                if (a_value is ScriptableObject so) return so.name;
                if (a_value is Core.GameLogic.LogicGroup.VariableGroup variableGroup) return variableGroup.Group.name;
                if (a_value is ActorModule module) return Core.Tools.Extensions.TypeExtensions.GetFriendlyName(module.GetType()) + ":" + module.Id;
                if (a_value is int number) return string.Format("{0} :{1}", ComponentHelper.PrintDefault(number), number); // approx: inlined ComponentHelper.PrintDefault
                return ComponentHelper.PrintDefault(a_value); // approx: inlined ComponentHelper.PrintDefault
            }
            catch (Exception e) {
                return "Error " + e.ToString();
            }
        }

        [Restores(NS + "ComponentHelper", "PrintDefault")]
        public static string Helper_PrintDefault(object a_value) => a_value.ToString();

        [Restores(NS + "ComponentHelper", "Print")]
        public static string Helper_Print(IActorComponent a_component) {
            ComponentHelper.__f_s_builder().Length = 0;
            a_component.GetDebugInfo(ref ComponentHelper.__f_s_builder());
            return ComponentHelper.__f_s_builder().ToString();
        }

        [Restores(NS + "ComponentHelper", "PrintT")]
        public static string Helper_PrintT<T>(IEnumerable<T> a_list) {
            ComponentHelper.__f_s_builder().Length = 0;
            foreach (T item in a_list)
                ComponentHelper.__f_s_builder().Append((object)item).Append(", ");
            if (ComponentHelper.__f_s_builder().Length > 0)
                ComponentHelper.__f_s_builder().Length -= 2;
            return ComponentHelper.__f_s_builder().ToString();
        }

        [Restores(NS + "ComponentHelper", "PrintE")]
        public static string Helper_PrintE(IEnumerable a_enumerable) {
            ComponentHelper.__f_s_builder().Length = 0;
            foreach (object item in a_enumerable)
                ComponentHelper.__f_s_builder().Append(item.ToString()).Append(", ");
            if (ComponentHelper.__f_s_builder().Length <= 0) return "Empty";
            ComponentHelper.__f_s_builder().Length -= 2;
            return ComponentHelper.__f_s_builder().ToString();
        }

        // string.Join binds to the params object[] overload, so the list itself is the single element.
        [Restores(NS + "ComponentHelper", "Print")]
        public static string Helper_Print(IList a_list) {
            if (a_list.Count == 0) return "Empty";
            return string.Join(",", new object[] { a_list });
        }

        [Restores(NS + "ComponentHelper", "PrintKV")]
        public static string Helper_PrintKV<K, V>(Dictionary<K, V> a_dictionary) {
            if (a_dictionary.Count == 0) return "Empty";
            ComponentHelper.__f_s_builder().Length = 0;
            foreach (K key in a_dictionary.Keys)
                ComponentHelper.__f_s_builder().AppendLine(string.Format("{0} : {1}", key, a_dictionary[key]));
            return ComponentHelper.__f_s_builder().ToString();
        }

        // ======================= ComponentManager =======================

        // Native inlines ClearComponentData() and Events.Clear().
        [Restores(NS + "ComponentManager", "OnGameExitInternal")]
        public static void Manager_OnGameExitInternal(ComponentManager self) {
            for (int i = 0; i < TypeFactory.SerializedTypes.Length; i++)
                TypeFactory.GetTypeInstance<IActorComponent>(i).ClearComponents();
            ComponentManagerEvents events = self.Events;
            ComponentManagerEvents.__f_m_events(events).Clear();
            ComponentManagerEvents.__f_m_eventsByActor(events).Clear();
        }

        [Restores(NS + "ComponentManager", "SetDefaultValues")]
        public static void Manager_SetDefaultValues(ComponentManager self) { }

        [Restores(NS + "ComponentManager", "GetComponentDump")]
        public static string Manager_GetComponentDump(ComponentManager self) => new StringBuilder().ToString();

        [Restores(NS + "ComponentManager", "ClearComponentData")]
        public static void Manager_ClearComponentData(ComponentManager self) {
            for (int i = 0; i < TypeFactory.SerializedTypes.Length; i++)
                TypeFactory.GetTypeInstance<IActorComponent>(i).ClearComponents();
        }

        // ======================= ComponentManagerEvents.DebugWindow (small parts) =======================

        [Restores(NS + "ComponentManagerEvents/DebugWindow", ".ctor")]
        public static void DebugWindow_Ctor(ComponentManagerEvents.DebugWindow self) {
            ComponentManagerEvents.DebugWindow.__f_m_showOnlyActorsWithEvents(self) =
                new PlayerPrefBool("ComponentManagerEvents.m_showOnlyActorsWithEvents", "Only Actors With Events", true, false);
            ComponentManagerEvents.DebugWindow.__f_m_eventList(self) = new HashSet<Type>();
            ComponentManagerEvents.DebugWindow.__f_m_actorList(self) = new HashSet<int>();
            ComponentManagerEvents.DebugWindow.__f_m_warnings(self) = new HashSet<int>();
        }

        [Restores(NS + "ComponentManagerEvents/DebugWindow", "Init")]
        public static void DebugWindow_Init(ComponentManagerEvents.DebugWindow self) { }

        [Restores(NS + "ComponentManagerEvents/DebugWindow", "DrawRight")]
        public static void DebugWindow_DrawRight(ComponentManagerEvents.DebugWindow self, ComponentManagerEvents a_componentsEvents) { }

        // ======================= IActorComponent default bodies =======================

        [Restores(NS + "IActorComponent", "GetValue")]
        public static T IActorComponent_GetValue<T>(IActorComponent self, string a_command, T a_default) => a_default;

        [Restores(NS + "IActorComponent", "GetDebugInfo")]
        public static void IActorComponent_GetDebugInfo(IActorComponent self, ref StringBuilder a_builder) { }

        [Restores(NS + "IActorComponent", "Release")]
        public static void IActorComponent_Release(IActorComponent self) { }

        [Restores(NS + "IActorComponent", "OnDeleted")]
        public static void IActorComponent_OnDeleted(IActorComponent self) { }

        // ======================= CustomisationComponent / CustomisationModule =======================

        [Restores(NC + "CustomisationComponent", "SetDefaultValues")]
        public static void Customisation_SetDefaultValues(ref CustomisationComponent self) { }

        [Restores(NC + "CustomisationComponent", "GetValue")]
        public static T Customisation_GetValue<T>(ref CustomisationComponent self, string a_command, T a_default) => a_default;

        [Restores(NC + "CustomisationModule", "GetSpiceBindForId")]
        public static VisualSpiceBind.SpiceBindMapping CustomisationModule_GetSpiceBindForId(CustomisationModule self, string a_id) {
            CustomisationModule.BoundsBasedCustomisation[] bounds = CustomisationModule.__f_m_boundsCustomisation(self);
            for (int i = 0; i < bounds.Length; i++) {
                CustomisationModule.BoundsBasedCustomisation entry = bounds[i];
                if (entry.Bounds.ModuleId == a_id) return entry.Mapping;
            }
            return VisualSpiceBind.SpiceBindMapping.NONE;
        }

        // ======================= InteractionComponent.Info =======================

        [Restores(NC + "InteractionComponent/Info", "SetDefaultValues")]
        public static void InteractionInfo_SetDefaultValues(ref InteractionComponent.Info self) { }

        // ======================= LogicComponent =======================

        [Restores(NC + "LogicComponent", "GetValue")]
        public static T Logic_GetValue<T>(ref LogicComponent self, string a_command, T a_default) => a_default;

        [Restores(NC + "LogicComponent", "GetDebugInfo")]
        public static void Logic_GetDebugInfo(ref LogicComponent self, ref StringBuilder a_builder) {
            a_builder.AppendLine(string.Format("<b>Logic {0}</b>", self.ActorId));
            a_builder.AppendLine("  Logic: " + self.VariableGroup.Group.name);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.AgentActor, out Actor agent);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.SourceActor, out Actor owner);
            object agentText = agent;
            if (agent == null) agentText = string.Format("{0} (NULL)", self.AgentActor);
            object ownerText = owner;
            if (owner == null) ownerText = string.Format("{0} (NULL)", self.SourceActor);
            a_builder.AppendLine(string.Format("  Agent: {0}, Owner: {1}", agentText, ownerText));
        }

        // ======================= PathingComponent =======================

        [Restores(NC + "PathingComponent", "Serialize")]
        public static void Pathing_Serialize(ref PathingComponent self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self); // approx: inlined SerializationExtensions.SerializeStruct

        [Restores(NC + "PathingComponent", "SerializeChild")]
        public static void Pathing_SerializeChild(ref PathingComponent self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.LastResultStatus, PathFindingManager.PathStatus.NONE); // approx: inlined Serializer.AddEnum
            a_serializer.AddInt(14, ref self.StepIndex, 0);
            a_serializer.AddChildSerialize(14, ref self.From);
            a_serializer.AddChildSerialize(14, ref self.To);
            a_serializer.AddBool(14, ref self.m_hasDestinationLookAt, false);
            a_serializer.AddVec3(14, ref self.m_worldSpaceDestinationLookAt, Vector3.zero); // approx: inlined Serializer.AddVec3
            a_serializer.AddChildSerialize(14, ref self.CurrentStep_From);
            a_serializer.AddChildSerialize(14, ref self.CurrentStep_To);
            a_serializer.AddBool(14, ref self.IsMoveInProgress, false);
            a_serializer.AddFlags(14, ref self.OverridePathFilter, PathFilter.NONE);
            a_serializer.AddFlags(14, ref self.OverridePathFilterEndGoal, PathFilter.NONE);
            if (a_serializer.IsReading) {
                self.Path = null;
                self.From = self.CurrentStep_From;
            }
            a_serializer.AddBool(14, ref self.PathFinding, false);
        }

        [Restores(NC + "PathingComponent", "SetDefaultValues")]
        public static void Pathing_SetDefaultValues(ref PathingComponent self) { }

        [Restores(NC + "PathingComponent", "GetValue")]
        public static T Pathing_GetValue<T>(ref PathingComponent self, string a_command, T a_default) => throw new NotImplementedException();

        // ======================= ReplenishComponent =======================

        [Restores(NC + "ReplenishComponent", "Serialize")]
        public static void Replenish_Serialize(ref ReplenishComponent self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self); // approx: inlined SerializationExtensions.SerializeStruct

        [Restores(NC + "ReplenishComponent", "SerializeChild")]
        public static void Replenish_SerializeChild(ref ReplenishComponent self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.TargetActor, 0);
            a_serializer.AddFloat(14, ref self.ReplenishTimer, 0f);
            a_serializer.AddFloat(14, ref self.ReplenishDuration, 0f);
        }

        [Restores(NC + "ReplenishComponent", "SetDefaultValues")]
        public static void Replenish_SetDefaultValues(ref ReplenishComponent self) { }

        [Restores(NC + "ReplenishComponent", "get_CanReplenish")]
        public static bool Replenish_GetCanReplenish(ref ReplenishComponent self) => false;

        [Restores(NC + "ReplenishComponent", "Replenish")]
        public static void Replenish_Replenish(ref ReplenishComponent self) { }

        [Restores(NC + "ReplenishComponent", "GetValue")]
        public static T Replenish_GetValue<T>(ref ReplenishComponent self, string a_command, T a_default) => a_default;
    }
}
