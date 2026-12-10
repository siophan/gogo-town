using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Feelings;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using AE_C = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // The per-actor event / animation queue: ActorEventModule.Component (ISIL ActorEventModule_NestedType_Component.txt).
    //
    //   Events        events that are currently playing; Bind* creates an ActorEventSO.Instance, sets FadeOnComplete,
    //                 calls InstanceData.BeginAction and adds it here.
    //   QueuedEvents  Enqueue* adds instances here; TickAction starts the first one once Events is empty.
    //   TickAction    ticks every playing instance (back to front) and finishes + removes the completed ones.
    //
    // Proxies resolve through the module's ActorEventMap (GetActionOrElse) or fall back to ActorEventProxy.Default.
    // When this machine is the online co-op host, Bind / End / ClearAll forward to ServerManager.SendAnimEvent*
    // (native inlines the ClearAll and End message sends; the helpers call the ServerManager methods themselves).
    public static class RestoredActorEvent {
        const string C = "Core.Actors.Modules.ActorEventModule/Component";

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref AE_C self, Serializer a_serializer) {
            a_serializer.AddChildList(14, ref self.Events, new List<ActorEventSO.Instance>());
            a_serializer.AddChildList(14, ref self.QueuedEvents, new List<ActorEventSO.Instance>());
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref AE_C self) {
        }

        [Restores(C, "GetValue")]
        public static T GetValue<T>(ref AE_C self, string a_command, T a_default) => a_default;

        // The module's event map decides when there is one; otherwise the proxy's default event.
        [Restores(C, "GetAction")]
        public static ActorEventSO GetAction(ref AE_C self, ActorEventProxy a_proxy) {
            ActorEventMap map = ActorEventModule.__f_m_eventMap(self.Source);
            if (map != null)
                return ActorEventModule.__f_m_eventMap(self.Source).GetActionOrElse(self.ActorId, a_proxy);
            return a_proxy.Default;
        }

        [Restores(C, "IsPlaying")]
        public static bool IsPlaying(ref AE_C self, ActorEventProxy a_proxy) {
            ActorEventSO action = self.GetAction(a_proxy);
            foreach (ActorEventSO.Instance instance in self.Events) {
                if (instance.eventRef == action)
                    return true;
            }
            foreach (ActorEventSO.Instance instance in self.QueuedEvents) {
                if (instance.eventRef == action)
                    return true;
            }
            return false;
        }

        [Restores(C, "BindNewAction")]
        public static float BindNewAction(ref AE_C self, int a_actorIdx, ActorEventProxy a_proxy, bool a_pushState) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                return self.BindNewAction(action, action.DefaultFadeValue, a_pushState);
            return 0f;
        }

        [Restores(C, "BindNewAction")]
        public static float BindNewAction(ref AE_C self, ActorEventProxy a_proxy, bool a_customFadeValue, bool a_pushState) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                return self.BindNewAction(action, a_customFadeValue, a_pushState);
            return 0f;
        }

        [Restores(C, "BindNewAction")]
        public static float BindNewAction(ref AE_C self, int a_actorIdx, ActorEventSO a_actorEvent, bool a_pushState) =>
            self.BindNewAction(a_actorEvent, a_actorEvent.DefaultFadeValue, a_pushState);

        // Unless pushed on top, every other playing event is finished first; then the new instance begins.
        [Restores(C, "BindNewAction")]
        public static float BindNewAction(ref AE_C self, ActorEventSO a_actorEvent, bool a_customFadeValue, bool a_pushState) {
            if (NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.SendAnimEventBind(self.ActorId, a_actorEvent, a_customFadeValue, a_pushState);
            if (!a_pushState)
                self.ClearAll(self.ActorId, a_actorEvent);
            ActorEventSO.Instance instance = a_actorEvent.CreateSOInstance();
            instance.Data.FadeOnComplete = a_customFadeValue;
            float length = instance.Data.BeginAction(self.ActorId);
            self.Events.Add(instance);
            return length;
        }

        [Restores(C, "BindActionAtTime")]
        public static float BindActionAtTime(ref AE_C self, ActorEventSO a_actorEvent, bool a_customFadeValue, float a_time) {
            ActorEventSO.Instance instance = a_actorEvent.CreateSOInstance();
            instance.Data.FadeOnComplete = a_customFadeValue;
            instance.Data.Time = a_time;
            float length = instance.Data.BeginAction(self.ActorId);
            self.Events.Add(instance);
            return length;
        }

        [Restores(C, "EnqueueNewAction")]
        public static void EnqueueNewAction(ref AE_C self, int a_actorId, ActorEventProxy a_proxy) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                self.EnqueueNewAction(a_actorId, action);
        }

        [Restores(C, "EnqueueNewAction")]
        public static void EnqueueNewAction(ref AE_C self, int a_actorIdx, ActorEventSO a_actorEvent) {
            ActorEventSO.Instance instance = a_actorEvent.CreateSOInstance();
            ActorEventSO.InstanceData data = instance.Data;
            data.FadeOnComplete = a_actorEvent.DefaultFadeValue;
            self.QueuedEvents.Add(instance);
        }

        [Restores(C, "HasEvent")]
        public static bool HasEvent(ref AE_C self, ActorEventProxy a_proxy) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                return self.HasEvent(action);
            return false;
        }

        [Restores(C, "HasEvent")]
        public static bool HasEvent(ref AE_C self, ActorEventSO a_event) {
            foreach (ActorEventSO.Instance instance in self.Events) {
                if (instance != null && instance.eventRef == a_event)
                    return true;
            }
            foreach (ActorEventSO.Instance instance in self.QueuedEvents) {
                if (instance != null && instance.eventRef == a_event)
                    return true;
            }
            return false;
        }

        // Finishes every playing event except a_actorEvent (all of them when it is null), then empties both lists.
        [Restores(C, "ClearAll")]
        public static void ClearAll(ref AE_C self, int a_actorIdx, ActorEventSO a_actorEvent) {
            foreach (ActorEventSO.Instance instance in self.Events) {
                if (instance == null)
                    continue;
                if (a_actorEvent == null || instance.eventRef != a_actorEvent)
                    instance.Data.FinishAction(a_actorIdx);
            }
            self.Events.Clear();
            self.QueuedEvents.Clear();
        }

        [Restores(C, "ClearAll")]
        public static void ClearAll(ref AE_C self, int a_actorIdx, bool a_forceFadeOutOverride, bool a_fadeOut) {
            if (NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.SendAnimEventClearAll(a_actorIdx, a_forceFadeOutOverride, a_fadeOut);
            if (a_forceFadeOutOverride) {
                foreach (ActorEventSO.Instance instance in self.Events) {
                    if (instance != null)
                        instance.Data.FadeOnComplete = a_fadeOut;
                }
            }
            self.ClearAll(a_actorIdx, (ActorEventSO)null);
        }

        [Restores(C, "EndAction")]
        public static void EndAction(ref AE_C self, int a_actorIdx, ActorEventProxy a_proxy) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                self.EndAction(action, false, false);
        }

        [Restores(C, "EndAction")]
        public static void EndAction(ref AE_C self, ActorEventProxy a_proxy, bool a_customFadeValue) {
            ActorEventSO action = self.GetAction(a_proxy);
            if (action != null)
                self.EndAction(action, true, a_customFadeValue);
        }

        // Finishes and removes the last playing instance of the event (matched by GUID).
        [Restores(C, "EndAction")]
        public static void EndAction(ref AE_C self, ActorEventSO a_actorEvent, bool a_customFadeOverride, bool a_customFadeValue) {
            if (NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.SendAnimEventEnd(self.ActorId, a_actorEvent, a_customFadeOverride, a_customFadeValue);
            for (int i = self.Events.Count - 1; i >= 0; i--) {
                ActorEventSO.Instance instance = self.Events[i];
                if (instance == null)
                    continue;
                if (instance.eventRef.GUID == a_actorEvent.GUID) {
                    if (a_customFadeOverride)
                        instance.Data.FadeOnComplete = a_customFadeValue;
                    instance.Data.FinishAction(self.ActorId);
                    self.Events.RemoveAt(i);
                    return;
                }
            }
        }

        [Restores(C, "TickAction")]
        public static void TickAction(ref AE_C self, int a_actorIdx, TimeManager.LocalTimeTicker a_LocalTime) {
            for (int i = self.Events.Count - 1; i >= 0; i--) {
                ActorEventSO.Instance instance = self.Events[i];
                if (instance == null)
                    continue;
                if (instance.Data.Tick(a_actorIdx, a_LocalTime)) {
                    instance.Data.FinishAction(a_actorIdx);
                    // Native decrements the index once more after a removal (RemoveAt(i--) inside the i-- loop).
                    self.Events.RemoveAt(i--);
                }
            }
            if (self.Events.Count == 0 && self.QueuedEvents.Count > 0) {
                ActorEventSO.Instance next = self.QueuedEvents[0];
                if (next != null) {
                    next.Data.BeginAction(a_actorIdx);
                    self.Events.Add(next);
                }
                self.QueuedEvents.RemoveAt(0);
            }
        }
    }

    // Small leaves the component reaches that belong to no area of this pass (ISIL ActorEventMap.txt,
    // ActorEventProxy.txt, ActorEventProxy_Feelings.txt).
    public static class RestoredActorEventMap {
        [Restores("Core.Actors.Events.ActorEventMap", "GetActionOrElse")]
        public static ActorEventSO GetActionOrElse(ActorEventMap self, int a_actorId, ActorEventProxy a_eventProxy) {
            ActorEventMap.Mapping[] mappings = self.m_mappings;
            for (int i = 0; i < mappings.Length; i++) {
                ActorEventMap.Mapping mapping = mappings[i];
                if (mapping.Proxy == a_eventProxy)
                    return mapping.MappedEvent;
            }
            return a_eventProxy.GetProxy(a_actorId);
        }

        [Restores("Core.Actors.Events.ActorEventMap", "GetActionOrElse")]
        public static ActorEventSO GetActionOrElse(ActorEventMap self, ActorEventProxy a_eventProxy, ActorEventSO a_default) {
            ActorEventMap.Mapping[] mappings = self.m_mappings;
            for (int i = 0; i < mappings.Length; i++) {
                ActorEventMap.Mapping mapping = mappings[i];
                if (mapping.Proxy == a_eventProxy)
                    return mapping.MappedEvent;
            }
            return a_default;
        }

        [Restores("Core.Actors.Events.ActorEventProxy", "GetProxy")]
        public static ActorEventSO GetProxy(ActorEventProxy self, int a_actorId) => self.Default;

        // Picks the event for the actor's last feeling: Negative / Positive, else the default.
        [Restores("Core.Actors.Events.ActorEventProxy_Feelings", "GetProxy")]
        public static ActorEventSO Feelings_GetProxy(ActorEventProxy_Feelings self, int a_actorId) {
            if (a_actorId > 0 && FeelingsModule.Component.Components.TryGet(a_actorId, out FeelingsModule.Component feelings)) {
                FeelingsDataSource.EFeeling last = FeelingsModule.Component.__f_m_lastFeeling(ref feelings);
                if (last == FeelingsDataSource.EFeeling.Negative)
                    return self.Negative;
                if (last == FeelingsDataSource.EFeeling.Positive)
                    return self.Positive;
            }
            return self.Default;
        }
    }
}
