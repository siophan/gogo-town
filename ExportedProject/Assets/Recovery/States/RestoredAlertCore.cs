using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.AlertTypes;
using Core.Alerts.Binds;
using Core.Calendar;
using Core.Common;
using Core.Conditions;
using Core.Data;
using Core.GameEvents;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Pooling;
using Core.Recipes;
using Core.UI.Alerts;
using Core.Utils;
using UnityEngine;
using AC_EAlertState = Core.Alerts.AlertManager.EAlertState;

namespace GGT.Recovery.States {
    // Core.Alerts data definitions (AlertDef, FloaterDef, AlertCollection) and the pooled runtime objects of
    // Core.Alerts.AlertTypes that AlertManager keeps per actor: AlertGroup -> AlertInstance / FloaterInstance / AlertEvent.
    // DynamicGroup<T> lives in RestoredAlertCoreDynamicGroup below.
    public static class RestoredAlertCore {
        const string AD = "Core.Alerts.AlertDef";
        const string FD = "Core.Alerts.FloaterDef";
        const string AC = "Core.Alerts.AlertCollection";
        const string AE = "Core.Alerts.AlertTypes.AlertEvent";
        const string AG = "Core.Alerts.AlertTypes.AlertGroup";
        const string AI = "Core.Alerts.AlertTypes.AlertInstance";
        const string FI = "Core.Alerts.AlertTypes.FloaterInstance";

        // AlertEvent / HasActiveAlert display window, in game minutes
        const int AlertEventMinutes = 5;
        // AlertGroup.MAX_ALERT_EVENTS
        const int MaxAlertEvents = 3;

        // ================================================================ AlertCollection (ISIL AlertCollection.txt)

        [Restores(AC, ".ctor")]
        public static void AlertCollection_Ctor(AlertCollection self) { }

        [Restores(AC, "GetAlertDistance")]
        public static float AlertCollection_GetAlertDistance(AlertCollection self, AlertDef.EDistance a_distance) {
            return self.m_distances.GetDistance(a_distance);
        }

        [Restores(AC + "/Distances", "GetDistance")]
        public static float Distances_GetDistance(ref AlertCollection.Distances self, AlertDef.EDistance a_distance) {
            switch (a_distance) {
                case AlertDef.EDistance.Always: return -1f; // 0x184808660
                case AlertDef.EDistance.Far: return self.Far;
                case AlertDef.EDistance.Medium: return self.Medium;
                case AlertDef.EDistance.Close: return self.Close;
                default: throw new ArgumentOutOfRangeException("a_distance", a_distance, null);
            }
        }

        // ================================================================ AlertDef (ISIL AlertDef.txt)

        [Restores(AD, "get_UpdateOnEveryBindChange")]
        public static bool AlertDef_get_UpdateOnEveryBindChange(ref AlertDef self) => false;

        [Restores(AD, "SetAlertItem")]
        public static void AlertDef_SetAlertItem(ref AlertDef self, UIV_AlertItem a_visual, int a_targetId) {
            a_visual.m_image.SetSprite(AlertDef.__f_m_sprite(ref self), new Color(1f, 1f, 1f, 1f)); // 0x184809060
            // inlined LocalizedTextComponent.Set(m_text, ELocalPlayerId.None)
            LocalizedTextComponent text = a_visual.m_text;
            text.m_ownerIdentifier = ELocalPlayerId.None;
            text.m_text.Set(AlertDef.__f_m_text(ref self));
            text.RefreshText();
        }

        [Restores(AD, "CheckConditions")]
        public static bool AlertDef_CheckConditions(ref AlertDef self, int a_target) {
            ConditionSO[] conditions = AlertDef.__f_m_conditions(ref self);
            if (conditions == null) return true;
            for (int i = 0; i < conditions.Length; i++) {
                // inlined ConditionSO.Evaluate(int): Condition.Group.Evaluate(a_target, a_target)
                if (conditions[i].Condition.Group.Evaluate(a_target, a_target)) return true;
            }
            return false;
        }

        [Restores(AD, "RefreshAlertState")]
        public static AC_EAlertState AlertDef_RefreshAlertState(ref AlertDef self, int a_target) {
            return self.CheckConditions(a_target) ? AC_EAlertState.Visible : AC_EAlertState.Hidden;
        }

        [Restores(AD, "IsHighPriority")]
        public static bool AlertDef_IsHighPriority(ref AlertDef self, int a_target) => AlertDef.__f_m_isHighPriority(ref self);

        [Restores(AD, "IsValid")]
        public static bool AlertDef_IsValid(ref AlertDef self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            ActorType[] ignored = AlertDef.__f_m_ignoredActorTypes(ref self);
            if (ignored != null && ignored.Contains(Actor.__f_m_actorType(actor))) return false;
            // the three static checks below are inlined natively
            if (!AlertDef_IsValidActor(Actor.__f_m_actorType(actor), AlertDef.__f_m_actorTypes(ref self))) return false;
            if (!AlertDef_IsValidActorType(Actor.__f_m_actorType(actor), AlertDef.__f_m_validActorTypes(ref self))) return false;
            if (!AlertDef_HasValidComponent(actor, AlertDef.__f_m_rootComponentTypes(ref self))) return false;
            return true;
        }

        [Restores(AD, "IsValidActorType")]
        public static bool AlertDef_IsValidActorType(ActorType a_type, TypeRef[] a_validActorTypes) {
            if (a_validActorTypes == null || a_validActorTypes.Length == 0) return true;
            Type type = a_type.GetType();
            for (int i = 0; i < a_validActorTypes.Length; i++) {
                if (a_validActorTypes[i].Type == type) return true;
            }
            return false;
        }

        [Restores(AD, "IsValidActor")]
        public static bool AlertDef_IsValidActor(ActorType a_type, ActorType[] a_actorTypes) {
            if (a_actorTypes == null || a_actorTypes.Length == 0) return true;
            return a_actorTypes.Contains(a_type);
        }

        [Restores(AD, "HasValidComponent")]
        public static bool AlertDef_HasValidComponent(Actor a_actor, TypeRef[] a_componentTypes) {
            if (a_componentTypes == null || a_componentTypes.Length == 0) return true;
            for (int i = 0; i < a_componentTypes.Length; i++) {
                if (a_actor.ComponentTypes.Contains(a_componentTypes[i].Type)) return true;
            }
            return false;
        }

        [Restores(AD, "Equals")]
        public static bool AlertDef_Equals(ref AlertDef self, object obj) {
            // approx: native boxes this and calls the internal ValueType.DefaultEquals(this, obj); the same field-by-field
            // comparison (every instance field, in declaration order) is written out here
            if (obj == null || obj.GetType() != typeof(AlertDef)) return false;
            AlertDef other = (AlertDef)obj;
            if (!string.Equals(AlertDef.__f_m_description(ref self), AlertDef.__f_m_description(ref other))) return false;
            if (AlertDef.__f_m_isHighPriority(ref self) != AlertDef.__f_m_isHighPriority(ref other)) return false;
            if (AlertDef.__f_m_disable(ref self) != AlertDef.__f_m_disable(ref other)) return false;
            if (AlertDef.__f_m_applyToRoot(ref self) != AlertDef.__f_m_applyToRoot(ref other)) return false;
            if (!FieldEquals(AlertDef.__f_m_ignoredActorTypes(ref self), AlertDef.__f_m_ignoredActorTypes(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_rootComponentTypes(ref self), AlertDef.__f_m_rootComponentTypes(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_actorTypes(ref self), AlertDef.__f_m_actorTypes(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_validActorTypes(ref self), AlertDef.__f_m_validActorTypes(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_conditions(ref self), AlertDef.__f_m_conditions(ref other))) return false;
            if (AlertDef.__f_m_distanceToDisplay(ref self) != AlertDef.__f_m_distanceToDisplay(ref other)) return false;
            if (!FieldEquals(AlertDef.__f_m_binds(ref self), AlertDef.__f_m_binds(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_sprite(ref self), AlertDef.__f_m_sprite(ref other))) return false;
            if (!FieldEquals(AlertDef.__f_m_text(ref self), AlertDef.__f_m_text(ref other))) return false;
            return true;
        }

        // the reference-field loop of ValueType.DefaultEquals
        static bool FieldEquals(object a_mine, object a_theirs) {
            if (a_mine == null) return a_theirs == null;
            return a_mine.Equals(a_theirs);
        }

        [Restores(AD, "Equals")]
        public static bool AlertDef_Equals(ref AlertDef self, AlertDef other) {
            return object.Equals(AlertDef.__f_m_rootComponentTypes(ref self), AlertDef.__f_m_rootComponentTypes(ref other))
                   && object.Equals(AlertDef.__f_m_actorTypes(ref self), AlertDef.__f_m_actorTypes(ref other))
                   && object.Equals(AlertDef.__f_m_validActorTypes(ref self), AlertDef.__f_m_validActorTypes(ref other))
                   && object.Equals(AlertDef.__f_m_conditions(ref self), AlertDef.__f_m_conditions(ref other))
                   && object.Equals(AlertDef.__f_m_binds(ref self), AlertDef.__f_m_binds(ref other))
                   && object.Equals(AlertDef.__f_m_sprite(ref self), AlertDef.__f_m_sprite(ref other))
                   && AlertDef.__f_m_text(ref self).Equals(AlertDef.__f_m_text(ref other));
        }

        [Restores(AD, "GetHashCode")]
        public static int AlertDef_GetHashCode(ref AlertDef self) {
            return HashCode.Combine(AlertDef.__f_m_rootComponentTypes(ref self), AlertDef.__f_m_actorTypes(ref self),
                AlertDef.__f_m_validActorTypes(ref self), AlertDef.__f_m_conditions(ref self), AlertDef.__f_m_binds(ref self),
                AlertDef.__f_m_sprite(ref self), AlertDef.__f_m_text(ref self));
        }

        // ================================================================ FloaterDef (ISIL FloaterDef.txt)

        [Restores(FD, "get_Event")]
        public static UIDCollectionBase<GameEventCollection.Data>.Ref FloaterDef_get_Event(ref FloaterDef self) =>
            FloaterDef.__f_m_event(ref self);

        [Restores(FD, "IsValid")]
        public static bool FloaterDef_IsValid(ref FloaterDef self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (a_actorId < 1 || a_actorId > 4) { // not a player
                if (self.PlayerOnly) return false;
                if (!(Actor.__f_m_actorType(actor) is AgentActorType)) return false;
            }
            ActorType[] actorTypes = FloaterDef.__f_m_actorTypes(ref self);
            if (actorTypes != null && actorTypes.Length > 0) {
                if (!actorTypes.Contains(Actor.__f_m_actorType(actor))) return false;
            }
            return true;
        }

        // ================================================================ AlertEvent (ISIL AlertEvent.txt)

        [Restores(AE, ".ctor")]
        public static void AlertEvent_Ctor(AlertEvent self) { }

        [Restores(AE, "SetTarget")]
        public static void AlertEvent_SetTarget(AlertEvent self, LocalizedString a_event) {
            self.AlertText = a_event;
            self.DisplayTime = SingletonManager<CalendarManager>.Instance.m_time;
        }

        [Restores(AE, "Equals")]
        public static bool AlertEvent_Equals(AlertEvent self, LocalizedString a_string) {
            return a_string.Equals(self.AlertText);
        }

        [Restores(AE, "TryRefresh")]
        public static bool AlertEvent_TryRefresh(AlertEvent self) {
            CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
            if (now.DiffInMinutes(self.DisplayTime) <= AlertEventMinutes) return false;
            self.DisplayTime = SingletonManager<CalendarManager>.Instance.m_time;
            return true;
        }

        [Restores(AE, "IsValid")]
        public static bool AlertEvent_IsValid(AlertEvent self, CalendarTime a_time) {
            return a_time.DiffInMinutes(self.DisplayTime) <= AlertEventMinutes;
        }

        [Restores(AE, "OnRelease")]
        public static void AlertEvent_OnRelease(AlertEvent self) { }

        [Restores(AE, "get_ApplyToRoot")]
        public static bool AlertEvent_get_ApplyToRoot(AlertEvent self) => false;

        [Restores(AE, "get_Disable")]
        public static bool AlertEvent_get_Disable(AlertEvent self) => false;

        [Restores(AE, "get_Binds")]
        public static AlertBind[] AlertEvent_get_Binds(AlertEvent self) => null;

        [Restores(AE, "get_Conditions")]
        public static ConditionSO[] AlertEvent_get_Conditions(AlertEvent self) => null;

        [Restores(AE, "SetAlertItem")]
        public static void AlertEvent_SetAlertItem(AlertEvent self, UIV_AlertItem a_item, int a_targetId) {
            // inlined LocalizedTextComponent.Set(AlertText, ELocalPlayerId.None)
            LocalizedTextComponent text = a_item.m_text;
            text.m_ownerIdentifier = ELocalPlayerId.None;
            text.m_text.Set(self.AlertText);
            text.RefreshText();
            a_item.m_image.SetSprite(a_item.m_defaultSprite, new Color(1f, 1f, 1f, 1f)); // 0x184809060
        }

        [Restores(AE, "GetQuantity")]
        public static int AlertEvent_GetQuantity(AlertEvent self, int a_targetItem) => 0;

        [Restores(AE, "get_UpdateOnEveryBindChange")]
        public static bool AlertEvent_get_UpdateOnEveryBindChange(AlertEvent self) => false;

        [Restores(AE, "RefreshAlertState")]
        public static AC_EAlertState AlertEvent_RefreshAlertState(AlertEvent self, int a_target) {
            CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
            return now.DiffInMinutes(self.DisplayTime) <= AlertEventMinutes ? AC_EAlertState.Visible : AC_EAlertState.Hidden;
        }

        // ================================================================ AlertGroup (ISIL AlertGroup.txt)

        [Restores(AG, "BindAlert")]
        public static AC_EAlertState AlertGroup_BindAlert(AlertGroup self, IAlertDef a_alert, int a_target) {
            AlertInstance instance = GenericObjectPool<AlertInstance>.Get();
            instance.SetTarget(self, self.Target, a_target, a_alert);
            instance.Bind();
            self.Alerts.Add(instance);
            return instance.AlertState;
        }

        [Restores(AG, "PingFloater")]
        public static void AlertGroup_PingFloater(AlertGroup self, FloaterDef a_floater, int a_actorId) {
            FloaterInstance instance = GenericObjectPool<FloaterInstance>.Get();
            instance.SetTarget(a_floater, a_actorId);
            self.Floaters.Add(instance);
        }

        [Restores(AG, "AddDynamicAlert")]
        public static void AlertGroup_AddDynamicAlert<T>(AlertGroup self, int a_targetId) where T : IActorComponent {
            DynamicGroup<T> group = GenericObjectPool<DynamicGroup<T>>.Get();
            group.SetTarget(self, a_targetId);
            self.DynamicGroups.Add(group);
        }

        [Restores(AG, "IsAtMaxAlerts")]
        public static bool AlertGroup_IsAtMaxAlerts(AlertGroup self) => self.AlertEvents.Count >= MaxAlertEvents;

        [Restores(AG, "AddAlertEvent")]
        public static bool AlertGroup_AddAlertEvent(AlertGroup self, LocalizedString a_event, out AlertEvent a_eventOut) {
            for (int i = 0; i < self.AlertEvents.Count; i++) {
                AlertEvent existing = self.AlertEvents[i];
                if (!a_event.Equals(existing.AlertText)) continue; // inlined AlertEvent.Equals(LocalizedString)
                a_eventOut = existing;
                return existing.TryRefresh();
            }
            AlertEvent created = GenericObjectPool<AlertEvent>.Get();
            // inlined AlertEvent.SetTarget
            created.AlertText = a_event;
            created.DisplayTime = SingletonManager<CalendarManager>.Instance.m_time;
            self.AlertEvents.Add(created);
            a_eventOut = created;
            while (self.AlertEvents.Count > MaxAlertEvents) {
                AlertEvent oldest = self.AlertEvents[0];
                GenericObjectPool<AlertEvent>.Return(oldest);
                self.AlertEvents.RemoveAt(0);
                SingletonManager<AlertManager>.Instance.OnAlertStateChange?.Invoke(self.Target, oldest, AC_EAlertState.Visible,
                    AC_EAlertState.Hidden);
            }
            return true;
        }

        [Restores(AG, "AlertTriggered")]
        public static void AlertGroup_AlertTriggered(AlertGroup self, AlertInstance a_alertInstance) {
            for (int i = self.DynamicGroups.Count - 1; i >= 0; i--) {
                IDynamicGroup group = self.DynamicGroups[i];
                group.OnDynamicUpdated(group.ActorTarget);
            }
        }

        [Restores(AG, "OnRelease")]
        public static void AlertGroup_OnRelease(AlertGroup self) {
            foreach (AlertInstance alert in self.Alerts) GenericObjectPool<AlertInstance>.Return(alert);
            self.Alerts.Clear();
            foreach (FloaterInstance floater in self.Floaters) GenericObjectPool<FloaterInstance>.Return(floater);
            self.Floaters.Clear();
            foreach (IDynamicGroup group in self.DynamicGroups) group.Return();
            self.DynamicGroups.Clear();
            foreach (AlertEvent alertEvent in self.AlertEvents) GenericObjectPool<AlertEvent>.Return(alertEvent);
            self.AlertEvents.Clear();
        }

        // ================================================================ AlertInstance (ISIL AlertInstance.txt)

        [Restores(AI, ".ctor")]
        public static void AlertInstance_Ctor(AlertInstance self) {
            AlertInstance.__f_m_alertInstances(self) = new Dictionary<AlertBind, AlertBind.Instance>();
        }

        [Restores(AI, "SetTarget")]
        public static void AlertInstance_SetTarget(AlertInstance self, AlertGroup a_root, int a_group, int a_target, IAlertDef a_source) {
            self.Root = a_root;
            self.Source = a_source;
            self.Group = a_group;
            self.Target = a_target;
            self.AlertState = self.Source.RefreshAlertState(self.Target);
        }

        [Restores(AI, "ToString")]
        public static string AlertInstance_ToString(AlertInstance self) {
            return string.Format("AlertInstance G:{0}, T:{1}, Source:{2}", self.Group, self.Target, self.Source);
        }

        [Restores(AI, "Bind")]
        public static void AlertInstance_Bind(AlertInstance self) {
            if (self.Source.Binds == null) return;
            AlertBind[] binds = self.Source.Binds;
            for (int i = 0; i < binds.Length; i++) {
                AlertBind bind = binds[i];
                if (!bind.TryBind(self.Target, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnBindTrigger),
                        out AlertBind.Instance instance))
                    continue;
                AlertInstance.__f_m_alertInstances(self)[bind] = instance;
            }
        }

        [Restores(AI, "ClearAllBinds")]
        public static void AlertInstance_ClearAllBinds(AlertInstance self) {
            foreach (KeyValuePair<AlertBind, AlertBind.Instance> pair in AlertInstance.__f_m_alertInstances(self))
                pair.Key.ClearBind(pair.Value, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnBindTrigger));
            AlertInstance.__f_m_alertInstances(self).Clear();
        }

        [Restores(AI, "OnBindTrigger")]
        public static void AlertInstance_OnBindTrigger(AlertInstance self, int a_id) {
            AC_EAlertState previous = self.AlertState;
            self.AlertState = self.Source.RefreshAlertState(self.Target);
            if (previous != self.AlertState || self.Source.UpdateOnEveryBindChange) {
                // inlined AlertManager.TriggerAlertStateChange(this, previous, AlertState)
                AlertManager manager = SingletonManager<AlertManager>.Instance;
                AC_EAlertState state = self.AlertState;
                manager.OnAlertStateChange?.Invoke(self.Group, self.Source, previous, state);
            }
            self.Root.AlertTriggered(self);
        }

        [Restores(AI, "RefreshState")]
        public static void AlertInstance_RefreshState(AlertInstance self) {
            self.AlertState = self.Source.RefreshAlertState(self.Target);
        }

        [Restores(AI, "Involves")]
        public static bool AlertInstance_Involves(AlertInstance self, int a_actorId) {
            if (self.Target == a_actorId) return true;
            foreach (KeyValuePair<AlertBind, AlertBind.Instance> pair in AlertInstance.__f_m_alertInstances(self)) {
                if (pair.Key.Involves(pair.Value, a_actorId)) return true;
            }
            return false;
        }

        [Restores(AI, "OnRelease")]
        public static void AlertInstance_OnRelease(AlertInstance self) {
            self.ClearAllBinds();
        }

        // ================================================================ FloaterInstance (ISIL FloaterInstance.txt)

        [Restores(FI, ".ctor")]
        public static void FloaterInstance_Ctor(FloaterInstance self) { }

        [Restores(FI, "SetTarget")]
        public static void FloaterInstance_SetTarget(FloaterInstance self, FloaterDef a_def, int a_target) {
            self.Source = a_def;
            self.Target = a_target;
            switch (self.Source.ListenerType) {
                case FloaterDef.EEventListenerType.GameEvent: {
                    GameEventManager manager = SingletonManager<GameEventManager>.Instance;
                    UIDCollectionBase<GameEventCollection.Data>.Ref eventRef = FloaterDef.__f_m_event(ref self.Source);
                    GameEventManager.CommonDelegate callback = new GameEventManager.CommonDelegate(self.OnFloaterEvent);
                    // inlined GameEventManager.AddEventListener(Ref, CommonDelegate)
                    if (manager.TryGetCollectionBase(eventRef.CollectionId, out GameEventCollection collection))
                        collection.AddEventListener(eventRef.ItemId, callback);
                    break;
                }
                case FloaterDef.EEventListenerType.GenericEvent: {
                    GameEventManager manager = SingletonManager<GameEventManager>.Instance;
                    EGenericEventTypes eventType = FloaterDef.__f_m_genericEventType(ref self.Source);
                    manager.AddGenericListener(eventType, new GameEventManager.GenericEventGroup.Delegate(self.OnGenericEvent));
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(FI, "OnFloaterEvent")]
        public static void FloaterInstance_OnFloaterEvent(FloaterInstance self, UID a_eventId, IGameEvent a_data) {
            if (!a_data.TryGetActor(out int actorId)) return;
            if (actorId != self.Target) return;
            // inlined AlertManager.TriggerFloater(this, a_eventId, a_data)
            SingletonManager<AlertManager>.Instance.OnFloater?.Invoke(self, a_eventId, a_data);
        }

        [Restores(FI, "OnGenericEvent")]
        public static void FloaterInstance_OnGenericEvent(FloaterInstance self, EGenericEventTypes a_event, int a_actorId, int a_ownerId) {
            if (a_actorId != self.Target) return;
            // inlined AlertManager.TriggerFloater(this, a_event, a_actorId, a_ownerId)
            SingletonManager<AlertManager>.Instance.OnGenericFloater?.Invoke(self, a_event, a_actorId, a_ownerId);
        }

        [Restores(FI, "ClearAllBinds")]
        public static void FloaterInstance_ClearAllBinds(FloaterInstance self) {
            switch (self.Source.ListenerType) {
                case FloaterDef.EEventListenerType.GameEvent: {
#if UNITY_EDITOR
                    // Unity clears pooled items again on leaving Play Mode, after the town disposed its event registry.
                    var data = SingletonManager<Core.GameData.GameDataManager>.s_instance;
                    if (!data || data.m_worldInstanceData == null) return;
#endif
                    GameEventManager manager = SingletonManager<GameEventManager>.Instance;
                    UIDCollectionBase<GameEventCollection.Data>.Ref eventRef = FloaterDef.__f_m_event(ref self.Source);
                    GameEventManager.CommonDelegate callback = new GameEventManager.CommonDelegate(self.OnFloaterEvent);
                    // inlined GameEventManager.RemoveEventListener(Ref, CommonDelegate)
                    if (manager.TryGetCollectionBase(eventRef.CollectionId, out GameEventCollection collection))
                        collection.RemoveEventListener(eventRef.ItemId, callback);
                    break;
                }
                case FloaterDef.EEventListenerType.GenericEvent: {
                    GameEventManager manager = SingletonManager<GameEventManager>.Instance;
                    EGenericEventTypes eventType = FloaterDef.__f_m_genericEventType(ref self.Source);
                    GameEventManager.GenericEventGroup.Delegate callback = new GameEventManager.GenericEventGroup.Delegate(self.OnGenericEvent);
                    // inlined GameEventManager.RemoveGenericListener -> GenericEventGroup.RemoveListener
                    if (manager.m_genericEventGroups.ContainsKey(eventType)) {
                        GameEventManager.GenericEventGroup group = manager.m_genericEventGroups[eventType];
                        List<GameEventManager.GenericEventGroup.Delegate> events = GameEventManager.GenericEventGroup.__f_m_events(group);
                        if (events != null) events.Remove(callback);
                    }
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(FI, "OnRelease")]
        public static void FloaterInstance_OnRelease(FloaterInstance self) {
            self.ClearAllBinds();
        }
    }

    // Core.Alerts.AlertTypes.DynamicGroup<T> (ISIL DynamicGroup`1.txt): the item alerts of one actor that depend on live
    // data (missing construction / recipe / repair items). T is the component whose change event rebuilds the group.
    public static class RestoredAlertCoreDynamicGroup {
        const string DG = "Core.Alerts.AlertTypes.DynamicGroup`1";

        [Restores(DG, "get_Alerts")]
        public static List<AlertInstance> get_Alerts<T>(DynamicGroup<T> self) where T : IActorComponent =>
            DynamicGroup<T>.__f_m_alerts(self);

        [Restores(DG, "get_ActorTarget")]
        public static int get_ActorTarget<T>(DynamicGroup<T> self) where T : IActorComponent => self.Target;

        [Restores(DG, "get_RootTarget")]
        public static int get_RootTarget<T>(DynamicGroup<T> self) where T : IActorComponent => self.Root.Target;

        [Restores(DG, ".ctor")]
        public static void Ctor<T>(DynamicGroup<T> self) where T : IActorComponent { }

        [Restores(DG, "SetTarget")]
        public static void SetTarget<T>(DynamicGroup<T> self, AlertGroup a_root, int a_target) where T : IActorComponent {
            self.Root = a_root;
            self.Target = a_target;
            DynamicGroup<T>.__f_m_alerts(self) = new List<AlertInstance>();
            self.InitGroup();
            // inlined Bind()
            ComponentManager.Instance.Events.AddEventListener<T>(self.Target,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnDynamicUpdated));
        }

        [Restores(DG, "InitGroup")]
        public static void InitGroup<T>(DynamicGroup<T> self) where T : IActorComponent {
            // construction site: one alert per missing construction item
            if (ConstructionActorType.Component.Components.TryGet(self.Target, out ConstructionActorType.Component construction)
                && construction.ConstructionCost != null) {
                Recipe.Ingredient[] cost = construction.ConstructionCost;
                for (int i = 0; i < cost.Length; i++) {
                    ItemActorType item = cost[i].Item;
                    if (self.HasAlert(item)) continue;
                    IAlertDef alert = SingletonManager<AlertManager>.Instance.GetOrCreateItemAlert(
                        DynamicDynamicAlert.ESource.Construction, item, "Data/Alerts/Construction_Items", false);
                    if (!alert.CheckConditions(self.Target)) continue;
                    self.BindAlert(alert, -1);
                    SingletonManager<AlertManager>.Instance.OnAlertStateChange?.Invoke(self.Root.Target, alert,
                        AC_EAlertState.None, AC_EAlertState.Visible);
                }
            }

            // recipe inventory: one alert per input item of every slotted recipe, bound to the input storage actor
            if (InventoryModuleBase<Recipe>.Components.TryGet(self.Target, out InventoryModuleBase<Recipe>.Component inventory)) {
                Actor input = inventory.GetInputStorage();
                if (input != null) {
                    foreach (KeyValuePair<int, Recipe> slot in InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory)) {
                        Recipe recipe = slot.Value;
                        if (recipe == null) continue;
                        Recipe.Ingredient[] inputs = recipe.m_inputs;
                        for (int i = 0; i < inputs.Length; i++) {
                            ItemActorType item = inputs[i].Item;
                            if (self.HasAlert(item)) continue;
                            IAlertDef alert = SingletonManager<AlertManager>.Instance.GetOrCreateItemAlert(
                                DynamicDynamicAlert.ESource.Inventory, item, "Data/Alerts/Recipe_Items", false);
                            if (!alert.CheckConditions(input.Id)) continue;
                            self.BindAlert(alert, input.Id);
                            SingletonManager<AlertManager>.Instance.OnAlertStateChange?.Invoke(self.Root.Target, alert,
                                AC_EAlertState.None, AC_EAlertState.Visible);
                        }
                    }
                }
            }

            // repair kit: one alert per repair ingredient the kit's storage does not hold yet
            if (!MaintenanceRepairModule.Component.Components.TryGet(self.Target, out MaintenanceRepairModule.Component repair)) return;
            if (!StorageModule.Component.Components.TryGet(self.Target, out StorageModule.Component storage)) return;
            // inlined MaintenanceRepairModule.Component.Ingredients != null
            MaintenanceModule.Component maintenance = default;
            bool hasTargetIngredients = repair.ActorToRepairId > 0
                                        && MaintenanceModule.Component.Components.TryGet(repair.ActorToRepairId, out maintenance)
                                        && maintenance.Source.RepairIngredients != null
                                        && maintenance.Source.RepairIngredients.Length > 0;
            if (!hasTargetIngredients && repair.Source.Ingredients == null) return;
            MaintenanceRepairModule.Ingredient[] ingredients = repair.Ingredients;
            for (int i = 0; i < ingredients.Length; i++) {
                MaintenanceRepairModule.Ingredient ingredient = ingredients[i];
                if (storage.StoredItems.GetQuantity(ingredient.Item) >= ingredient.Quantity) continue;
                if (self.HasAlert(ingredient.Item)) continue;
                IAlertDef alert = SingletonManager<AlertManager>.Instance.GetOrCreateItemAlert(
                    DynamicDynamicAlert.ESource.Maintenance, ingredient.Item, "Data/Alerts/Recipe_Items", true);
                if (!alert.CheckConditions(self.Target)) continue;
                self.BindAlert(alert, -1);
                SingletonManager<AlertManager>.Instance.OnAlertStateChange?.Invoke(self.Root.Target, alert,
                    AC_EAlertState.None, AC_EAlertState.Visible);
            }
        }

        [Restores(DG, "Bind")]
        public static void Bind<T>(DynamicGroup<T> self) where T : IActorComponent {
            ComponentManager.Instance.Events.AddEventListener<T>(self.Target,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnDynamicUpdated));
        }

        [Restores(DG, "ClearAllBinds")]
        public static void ClearAllBinds<T>(DynamicGroup<T> self) where T : IActorComponent {
            ComponentManager.Instance.Events.RemoveEventListener<T>(self.Target,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnDynamicUpdated));
            foreach (AlertInstance alert in DynamicGroup<T>.__f_m_alerts(self)) {
                IAlertDef source = alert.Source;
                GenericObjectPool<AlertInstance>.Return(alert);
                SingletonManager<AlertManager>.Instance.OnAlertRemoved?.Invoke(self.Root.Target, source);
            }
            DynamicGroup<T>.__f_m_alerts(self).Clear();
        }

        [Restores(DG, "BindAlert")]
        public static AC_EAlertState BindAlert<T>(DynamicGroup<T> self, IAlertDef a_alert, int a_customTarget) where T : IActorComponent {
            if (a_customTarget == -1) a_customTarget = self.Target;
            AlertInstance instance = GenericObjectPool<AlertInstance>.Get();
            instance.SetTarget(self.Root, self.Root.Target, a_customTarget, a_alert);
            instance.Bind();
            DynamicGroup<T>.__f_m_alerts(self).Add(instance);
            return instance.AlertState;
        }

        [Restores(DG, "HasAlert")]
        public static bool HasAlert<T>(DynamicGroup<T> self, ItemActorType a_item) where T : IActorComponent {
            foreach (AlertInstance alert in DynamicGroup<T>.__f_m_alerts(self)) {
                if (!(alert.Source is IDynamicAlert dynamicAlert)) continue;
                if (dynamicAlert.ItemActorType == a_item) return true;
            }
            return false;
        }

        [Restores(DG, "OnDynamicUpdated")]
        public static void OnDynamicUpdated<T>(DynamicGroup<T> self, int a_actorId) where T : IActorComponent {
            List<AlertInstance> alerts = DynamicGroup<T>.__f_m_alerts(self);
            for (int i = alerts.Count - 1; i >= 0; i--) {
                AlertInstance alert = alerts[i];
                if (alert.Source.CheckConditions(a_actorId)) continue;
                IAlertDef source = alert.Source;
                GenericObjectPool<AlertInstance>.Return(alert);
                alerts.RemoveAt(i);
                SingletonManager<AlertManager>.Instance.OnAlertRemoved?.Invoke(self.Root.Target, source);
            }
            self.InitGroup();
        }

        [Restores(DG, "ClearDynamicAlert")]
        public static bool ClearDynamicAlert<T>(DynamicGroup<T> self, int a_actorId) where T : IActorComponent {
            if (self.Target == a_actorId) self.ClearAllBinds();
            List<AlertInstance> alerts = DynamicGroup<T>.__f_m_alerts(self);
            for (int i = alerts.Count - 1; i >= 0; i--) {
                AlertInstance alert = alerts[i];
                if (!alert.Involves(a_actorId)) continue;
                IAlertDef source = alert.Source;
                GenericObjectPool<AlertInstance>.Return(alert);
                alerts.RemoveAt(i);
                SingletonManager<AlertManager>.Instance.OnAlertRemoved?.Invoke(self.Root.Target, source);
            }
            return alerts.Count == 0;
        }

        [Restores(DG, "Return")]
        public static void Return<T>(DynamicGroup<T> self) where T : IActorComponent {
            GenericObjectPool<DynamicGroup<T>>.Return(self);
        }

        [Restores(DG, "OnRelease")]
        public static void OnRelease<T>(DynamicGroup<T> self) where T : IActorComponent {
            self.ClearAllBinds();
        }
    }
}
