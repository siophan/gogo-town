using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Debugging;
using Core.Managers;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area actorsA, part B: ActorType module validation and the "Component Events" debug window
    // (translated from the Ghidra pseudocode / ISIL of each method).
    public static class P4ActorsAB {
        const string DW = "Core.Actors.ComponentManagerEvents/DebugWindow";

        // ======================= ActorType =======================

        // Native logs through Log.Error(object, Object): the duplicate-id message has no context object,
        // the other two pass the actor type. No base call.
        [Restores("Core.Actors.ActorType", "OnValidateInternal")]
        public static void ActorType_OnValidateInternal(ActorType self) {
            using (ThreadSafeListPool<string>.Get(out List<string> ids)) {
                for (int i = 0; i < self.m_modules.Length; i++) {
                    ActorModule module = self.m_modules[i];
                    if (module == null) {
                        Log.Error((object)string.Format("Validation failed on {0}/{1}, m_modules contains a null module", self.name, i), self);
                        continue;
                    }
                    if (module.CreateActor) {
                        if (ids.Contains(module.Id))
                            Log.Error((object)string.Format("Validation failed on {0}/{1}, Already have a module with id {2} ({3}", self.name, i, module.Id, module.GetType()), null);
                        ids.Add(module.Id);
                    }
                    if (!module.ValidateModule(out string reason))
                        Log.Error((object)string.Format("Validation failed on {0}/{1}:{2} : {3}", self.name, i, module.GetType().GetFriendlyName(), reason), self);
                }
            }
        }

        // ======================= ComponentManagerEvents.DebugWindow =======================

        [Restores(DW, "Draw")]
        public static void DebugWindow_Draw(ComponentManagerEvents.DebugWindow self, float a_windowWidth, float a_windowHeight) {
            float leftWidth = a_windowWidth - 200f;
            GUILayout.BeginArea(new Rect(0f, 0f, leftWidth, a_windowHeight));
            if (GUILayout.Button(string.Format("Do Warning Check ({0})", ComponentManagerEvents.DebugWindow.__f_m_warnings(self).Count), Array.Empty<GUILayoutOption>())) {
                ComponentManagerEvents.DebugWindow.__f_m_warnings(self).Clear();
                self.CheckWarnings(ComponentManager.Instance.Events); // approx: inlined ComponentManager.get_Instance
            }
            ComponentManagerEvents.DebugWindow.__f_m_leftScroll(self) =
                GUILayout.BeginScrollView(ComponentManagerEvents.DebugWindow.__f_m_leftScroll(self), Array.Empty<GUILayoutOption>());
            self.DrawLeft(ComponentManager.Instance.Events); // approx: inlined ComponentManager.get_Instance
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(leftWidth, 0f, a_windowWidth - leftWidth, a_windowHeight));
            ComponentManagerEvents.DebugWindow.__f_m_rightScroll(self) =
                GUILayout.BeginScrollView(ComponentManagerEvents.DebugWindow.__f_m_rightScroll(self), Array.Empty<GUILayoutOption>());
            self.DrawRight(ComponentManager.Instance.Events); // approx: inlined ComponentManager.get_Instance
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // Flags every actor that has the same listener target registered twice for one component type.
        [Restores(DW, "CheckWarnings")]
        public static void DebugWindow_CheckWarnings(ComponentManagerEvents.DebugWindow self, ComponentManagerEvents a_componentsEvents) {
            Dictionary<object, List<Type>> targets = new Dictionary<object, List<Type>>();
            foreach (KeyValuePair<int, Dictionary<Type, ComponentManagerEvents.ComponentEvents>> byActor in ComponentManagerEvents.__f_m_eventsByActor(a_componentsEvents)) {
                targets.Clear();
                foreach (KeyValuePair<Type, ComponentManagerEvents.ComponentEvents> events in byActor.Value) {
                    foreach (ComponentManagerEvents.ComponentEvents.Delegate listener in ComponentManagerEvents.ComponentEvents.__f_m_events(events.Value)) {
                        targets.TryAdd(listener.Target, new List<Type>());
                        if (targets[listener.Target].Contains(events.Key))
                            ComponentManagerEvents.DebugWindow.__f_m_warnings(self).Add(byActor.Key);
                        targets[listener.Target].Add(events.Key);
                    }
                }
            }
        }

        [Restores(DW, "DrawLeft")]
        public static void DebugWindow_DrawLeft(ComponentManagerEvents.DebugWindow self, ComponentManagerEvents a_componentsEvents) {
            GUILayout.Label("<b>Events</b>", Array.Empty<GUILayoutOption>());
            self.Draw(ComponentManagerEvents.__f_m_events(a_componentsEvents));
            GUILayout.Label("<b>By Actor</b>", Array.Empty<GUILayoutOption>());
            ComponentManagerEvents.DebugWindow.__f_m_showOnlyActorsWithEvents(self).Draw_Toggle(null, false);
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                actors.AddRange(ComponentManagerEvents.__f_m_eventsByActor(a_componentsEvents).Keys);
                actors.Sort();
                if (PlayerPrefSerializedValue<bool, int>.__f_m_value(ComponentManagerEvents.DebugWindow.__f_m_showOnlyActorsWithEvents(self))) {
                    for (int i = actors.Count - 1; i >= 0; i--) {
                        if (!a_componentsEvents.HasEvents(actors[i]))
                            actors.RemoveAt(i);
                    }
                }
                foreach (int actorId in actors)
                    self.Draw(actorId, ComponentManagerEvents.__f_m_eventsByActor(a_componentsEvents)[actorId]);
            }
        }

        [Restores(DW, "Draw")]
        public static void DebugWindow_Draw(ComponentManagerEvents.DebugWindow self, int a_actorId, Dictionary<Type, ComponentManagerEvents.ComponentEvents> a_events) {
            if (ComponentManagerEvents.DebugWindow.__f_m_warnings(self).Contains(a_actorId))
                GUI.color = Color.red;
            bool wasOpen = ComponentManagerEvents.DebugWindow.__f_m_actorList(self).Contains(a_actorId);
            string label = ActorUtils.GetActorDebugString(a_actorId); // approx: inlined ActorUtils.GetActorDebugString
            if (label == null) label = "";
            bool open = GUILayout.Toggle(wasOpen, label, "button", Array.Empty<GUILayoutOption>());
            if (wasOpen != open) {
                if (!open) ComponentManagerEvents.DebugWindow.__f_m_actorList(self).Remove(a_actorId);
                else ComponentManagerEvents.DebugWindow.__f_m_actorList(self).Add(a_actorId);
            }
            GUI.color = Color.white;
            if (open) {
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                self.Draw(a_events);
                GUILayout.EndVertical(); // approx: inlined GUILayout.EndVertical (GUILayoutUtility.EndLayoutGroup)
            }
        }

        [Restores(DW, "Draw")]
        public static void DebugWindow_Draw(ComponentManagerEvents.DebugWindow self, Dictionary<Type, ComponentManagerEvents.ComponentEvents> a_events) {
            foreach (KeyValuePair<Type, ComponentManagerEvents.ComponentEvents> events in a_events) {
                List<ComponentManagerEvents.ComponentEvents.Delegate> listeners = ComponentManagerEvents.ComponentEvents.__f_m_events(events.Value);
                if (listeners == null || listeners.Count == 0) continue;
                GUILayout.Label(string.Format(" - {0} ({1})", events.Key, ComponentManagerEvents.ComponentEvents.__f_m_events(events.Value).Count), Array.Empty<GUILayoutOption>());
                foreach (ComponentManagerEvents.ComponentEvents.Delegate listener in ComponentManagerEvents.ComponentEvents.__f_m_events(events.Value))
                    GUILayout.Label(string.Format("    - {0}", listener.Target), Array.Empty<GUILayoutOption>());
            }
        }
    }
}
