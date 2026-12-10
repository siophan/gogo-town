using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.AlertTypes;
using Core.Calendar;
using Core.Feelings;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Pooling;
using Core.Recipes;
using Core.Utils;
using Unity.Profiling;
using TA_EAlertState = Core.Alerts.AlertManager.EAlertState;

namespace GGT.Recovery.States {
    // Core.Alerts.AlertManager (ISIL AlertManager.txt): per-actor alert groups (alerts, floaters, dynamic groups, alert
    // events), the subscribe / unsubscribe handles that keep an actor's group alive, and the callbacks the alert UI listens to.
    public static class RestoredToolAlertManager {
        const string AM = "Core.Alerts.AlertManager";

        // AlertGroup.MAX_ALERT_EVENTS
        const int MaxAlertEvents = 3;

        [Restores(AM, ".cctor")]
        public static void Cctor() {
            AlertManager.s_subscribeMarker = new ProfilerMarker("AlertManager.Subscribe");
        }

        [Restores(AM, ".ctor")]
        public static void Ctor(AlertManager self) {
            self.m_itemAlerts = new Dictionary<ItemActorType, List<DynamicDynamicAlert>>();
            self.m_activeAlerts = new Dictionary<int, AlertGroup>();
            self.m_activeBinds = new Dictionary<int, HashSet<int>>();
            self.OnAlertStateChange = new Callback<int, IAlertDef, TA_EAlertState, TA_EAlertState>();
            self.OnAlertRemoved = new Callback<int, IAlertDef>();
            self.OnAlertHidden = new Callback<int>();
            self.OnFloater = new Callback<FloaterInstance, UID, IGameEvent>();
            self.OnGenericFloater = new Callback<FloaterInstance, EGenericEventTypes, int, int>();
            self.m_actorsToClear = new HashSet<int>();
        }

        [Restores(AM, "get_Collection")]
        public static AlertCollection get_Collection(AlertManager self) {
            return SingletonManager<GameDataManager>.Instance.m_worldInstanceData.ActiveWorldData.m_gameDataSetup.AlertCollection;
        }

        [Restores(AM, "InitInternal")]
        public static void InitInternal(AlertManager self) {
            self.__base_InitInternal();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(AM, "OnGameExitInternal")]
        public static void OnGameExitInternal(AlertManager self) {
            self.HANDLE = 0;
            foreach (KeyValuePair<int, AlertGroup> pair in self.m_activeAlerts) GenericObjectPool<AlertGroup>.Return(pair.Value);
            self.m_activeAlerts.Clear();
            self.m_activeBinds.Clear();
        }

        [Restores(AM, "DoLateUpdate")]
        public static void DoLateUpdate(AlertManager self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            if (self.m_actorsToClear.Count <= 0) return;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                actors.AddRange(self.m_actorsToClear);
                for (int i = actors.Count - 1; i >= 0; i--) self.ClearAlerts(actors[i]);
                self.m_actorsToClear.Clear();
            }
        }

        [Restores(AM, "SupportsAlerts")]
        public static bool SupportsAlerts(AlertManager self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            ActorType type = Actor.__f_m_actorType(actor);
            if (!(type is PropActorType || type is AgentActorType || type is PlayerActorType || type is ConstructionActorType
                  || type is ModuleActorType))
                return false;
            if (type is PooledAgentActorType) return false;
            if (Actor.__f_m_actorType(actor).IsAny(new EActorTag[] { EActorTag.Vegetation })) return false;
            return true;
        }

        [Restores(AM, "Subscribe")]
        public static bool Subscribe(AlertManager self, int a_actorId, ref int a_handle) {
            using (AlertManager.s_subscribeMarker.Auto()) {
                if (!self.SupportsAlerts(a_actorId)) return false;
                if (a_handle == -1) a_handle = self.HANDLE++;
                self.m_activeBinds.TryAdd(a_actorId, new HashSet<int>());
                if (self.m_activeBinds[a_actorId].Contains(a_handle))
                    throw new Exception(string.Format("{0} is already subscribed to {1}", a_handle, a_actorId));
                int handles = self.m_activeBinds[a_actorId].Count;
                self.m_activeBinds[a_actorId].Add(a_handle);
                bool wasClearing = self.m_actorsToClear.Remove(a_actorId);
                if (handles == 0 && !wasClearing) self.StartListeners(a_actorId);
                return true;
            }
        }

        [Restores(AM, "StartListeners")]
        public static void StartListeners(AlertManager self, int a_actorId) {
            AlertDef[] alerts = self.Collection.m_alerts;
            for (int i = 0; i < alerts.Length; i++) {
                AlertDef alert = alerts[i];
                if (AlertDef.__f_m_disable(ref alert)) continue;
                if (!alert.IsValid(a_actorId)) continue;
                self.AddBind(a_actorId, (IAlertDef)alert);
            }
            FloaterDef[] floaters = self.Collection.m_floaters;
            for (int i = 0; i < floaters.Length; i++) {
                FloaterDef floater = floaters[i];
                if (floater.Disable) continue;
                if (!floater.IsValid(a_actorId)) continue;
                self.AddBind(a_actorId, floater);
            }
            if (ConstructionActorType.Component.Components.Has(a_actorId)) self.AddDynamicBind<ConstructionActorType.Component>(a_actorId);
            if (InventoryModuleBase<Recipe>.Components.Has(a_actorId)) self.AddDynamicBind<InventoryModuleBase<Recipe>.Component>(a_actorId);
            if (MaintenanceRepairModule.Component.Components.Has(a_actorId)) self.AddDynamicBind<MaintenanceRepairModule.Component>(a_actorId);
        }

        [Restores(AM, "Unsubscribe")]
        public static void Unsubscribe(AlertManager self, int a_actorId, int a_handle) {
            if (a_handle == -1) throw new Exception("Attempting to unsubscribe with a -1 handle");
            if (!self.m_activeBinds.TryGetValue(a_actorId, out HashSet<int> handles)) return;
            handles.Remove(a_handle);
            if (handles.Count == 0) self.m_actorsToClear.Add(a_actorId);
        }

        [Restores(AM, "UnsubscribeHandle")]
        public static void UnsubscribeHandle(AlertManager self, int a_handle) {
            if (a_handle == -1) throw new Exception("Attempting to unsubscribe with a -1 handle");
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                actors.AddRange(self.m_activeBinds.Keys);
                foreach (int actorId in actors) self.Unsubscribe(actorId, a_handle);
            }
        }

        [Restores(AM, "GetOrCreateItemAlert")]
        public static IAlertDef GetOrCreateItemAlert(AlertManager self, DynamicDynamicAlert.ESource a_source, ItemActorType a_type, string a_textKey,
            bool a_applyToRoot) {
            if (self.m_itemAlerts.TryGetValue(a_type, out List<DynamicDynamicAlert> existing)) {
                foreach (DynamicDynamicAlert alert in existing) {
                    // inlined DynamicDynamicAlert.Equals(a_source, a_textKey, a_applyToRoot)
                    if (DynamicDynamicAlert.__bf_Source(alert) != a_source) continue;
                    if (DynamicDynamicAlert.__f_m_stringKey(alert) != a_textKey) continue;
                    if (DynamicDynamicAlert.__f_m_applyToRoot(alert) != a_applyToRoot) continue;
                    return alert;
                }
            }
            DynamicDynamicAlert created = new DynamicDynamicAlert(a_source, a_textKey, a_type, a_applyToRoot);
            self.m_itemAlerts.TryAdd(a_type, new List<DynamicDynamicAlert>());
            self.m_itemAlerts[a_type].Add(created);
            return created;
        }

        [Restores(AM, "CreateAlertGroup")]
        public static void CreateAlertGroup(AlertManager self, int a_actorId) {
            if (self.m_activeAlerts.ContainsKey(a_actorId)) return;
            AlertGroup group = GenericObjectPool<AlertGroup>.Get();
            group.Target = a_actorId; // inlined AlertGroup.SetTarget
            self.m_activeAlerts[a_actorId] = group;
        }

        [Restores(AM, "AddBind")]
        public static void AddBind(AlertManager self, int a_actorId, FloaterDef a_floater) {
            self.CreateAlertGroup(a_actorId);
            AlertGroup group = self.m_activeAlerts[a_actorId];
            FloaterInstance instance = GenericObjectPool<FloaterInstance>.Get();
            instance.SetTarget(a_floater, a_actorId);
            group.Floaters.Add(instance);
        }

        [Restores(AM, "AddDynamicBind")]
        public static void AddDynamicBind<T>(AlertManager self, int a_actorId) where T : IActorComponent {
            int rootId = Actor.GetRootActor(a_actorId);
            self.CreateAlertGroup(rootId);
            AlertGroup group = self.m_activeAlerts[rootId];
            DynamicGroup<T> dynamicGroup = GenericObjectPool<DynamicGroup<T>>.Get();
            dynamicGroup.SetTarget(group, a_actorId);
            group.DynamicGroups.Add(dynamicGroup);
        }

        [Restores(AM, "AddBind")]
        public static void AddBind(AlertManager self, int a_actorId, IAlertDef a_alert) {
            int targetId = a_actorId;
            if (a_alert.ApplyToRoot) targetId = Actor.GetRootActor(a_actorId);
            self.CreateAlertGroup(targetId);
            AlertGroup group = self.m_activeAlerts[targetId];
            AlertInstance instance = GenericObjectPool<AlertInstance>.Get();
            instance.SetTarget(group, group.Target, a_actorId, a_alert);
            instance.Bind();
            group.Alerts.Add(instance);
            if (instance.AlertState != TA_EAlertState.Visible) return;
            self.OnAlertStateChange?.Invoke(targetId, a_alert, TA_EAlertState.None, TA_EAlertState.Visible);
        }

        [Restores(AM, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(AlertManager self, int a_actorId) {
            self.ClearAlerts(a_actorId);
        }

        [Restores(AM, "ClearAlerts")]
        public static void ClearAlerts(AlertManager self, int a_actorId) {
            self.m_activeBinds.Remove(a_actorId);
            if (self.m_activeAlerts.TryGetValue(a_actorId, out AlertGroup own)) {
                self.m_activeAlerts.Remove(a_actorId);
                self.OnAlertHidden?.Invoke(a_actorId);
                GenericObjectPool<AlertGroup>.Return(own);
            }
            // other groups may still hold alerts / dynamic groups that involve the cleared actor
            foreach (KeyValuePair<int, AlertGroup> pair in self.m_activeAlerts) {
                AlertGroup group = pair.Value;
                for (int i = group.Alerts.Count - 1; i >= 0; i--) {
                    AlertInstance instance = group.Alerts[i];
                    if (!instance.Involves(a_actorId)) continue;
                    GenericObjectPool<AlertInstance>.Return(instance);
                    group.Alerts.RemoveAt(i);
                }
                for (int i = group.DynamicGroups.Count - 1; i >= 0; i--) {
                    IDynamicGroup dynamicGroup = group.DynamicGroups[i];
                    if (!dynamicGroup.ClearDynamicAlert(a_actorId)) continue;
                    dynamicGroup.Return();
                    group.DynamicGroups.Remove(dynamicGroup);
                }
            }
            self.m_actorsToClear.Remove(a_actorId);
        }

        [Restores(AM, "TriggerAlertStateChange")]
        public static void TriggerAlertStateChange(AlertManager self, AlertInstance a_alertInstance, TA_EAlertState a_prevState, TA_EAlertState a_state) {
            self.OnAlertStateChange?.Invoke(a_alertInstance.Group, a_alertInstance.Source, a_prevState, a_state);
        }

        [Restores(AM, "TriggerFloater")]
        public static void TriggerFloater(AlertManager self, FloaterInstance a_floaterInstance, UID a_eventId, IGameEvent a_data) {
            self.OnFloater?.Invoke(a_floaterInstance, a_eventId, a_data);
        }

        [Restores(AM, "TriggerFloater")]
        public static void TriggerFloater(AlertManager self, FloaterInstance a_floaterInstance, EGenericEventTypes a_eventId, int a_actorId, int a_ownerId) {
            self.OnGenericFloater?.Invoke(a_floaterInstance, a_eventId, a_actorId, a_ownerId);
        }

        [Restores(AM, "AddAlertEvent")]
        public static void AddAlertEvent(AlertManager self, int a_actorId, LocalizedString a_localizedString, FeelingsDataSource.EFeeling a_feelingEvent) {
            if (!self.m_activeAlerts.TryGetValue(a_actorId, out AlertGroup group)) return;
            // inlined AlertGroup.IsAtMaxAlerts
            if (group.AlertEvents.Count < MaxAlertEvents) {
                if (!group.AddAlertEvent(a_localizedString, out AlertEvent alertEvent)) return;
                self.OnAlertStateChange?.Invoke(a_actorId, alertEvent, TA_EAlertState.None, TA_EAlertState.Visible);
            }
            if (a_feelingEvent == FeelingsDataSource.EFeeling.Neutral) return;
            GameEvent_ActorAction.Trigger(GameEventTypes.GGT_GameEvents_ActorAction.PROCESS_FEELINGS, a_actorId, a_actorId, a_actorId,
                (int)a_feelingEvent);
        }

        [Restores(AM, "HasActiveAlert")]
        public static bool HasActiveAlert(int a_actor) {
            if (!SingletonManager<AlertManager>.Instance.m_activeAlerts.TryGetValue(a_actor, out AlertGroup group)) return false;
            foreach (AlertInstance instance in group.Alerts) {
                if (!instance.Source.IsHighPriority(a_actor)) continue;
                if (instance.AlertState != TA_EAlertState.Visible) continue;
                return true;
            }
            CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
            foreach (AlertEvent alertEvent in group.AlertEvents) {
                if (now.DiffInMinutes(alertEvent.DisplayTime) > 5) continue;
                return true;
            }
            return false;
        }

        [Restores(AM, "DEBUG_PrintSubscribers")]
        public static string DEBUG_PrintSubscribers(AlertManager self, int a_actor) {
            if (!self.m_activeBinds.TryGetValue(a_actor, out HashSet<int> handles)) return "None";
            return string.Join(", ", handles);
        }

        // ---- leaf outside AlertManager: without it every pooled AlertGroup has null lists ----

        // ISIL AlertGroup.txt
        [Restores("Core.Alerts.AlertTypes.AlertGroup", ".ctor")]
        public static void AlertGroup_Ctor(AlertGroup self) {
            self.Alerts = new List<AlertInstance>();
            self.Floaters = new List<FloaterInstance>();
            self.DynamicGroups = new List<IDynamicGroup>();
            self.AlertEvents = new List<AlertEvent>();
        }
    }
}
