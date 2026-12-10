using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.AlertTypes;
using Core.Audio;
using Core.Loot;
using Core.Managers;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): small visual binds (loot, alert lights, transition, zone colour, crashed drone ping) and empty ctors.
    public static class R8VisBindAMisc {
        const string C = "Core.Visuals.Types.Components.";

        // =====================================================================================
        // Constructors with no field initialisers
        // =====================================================================================
        [Restores(C + "ActorActiveBind", ".ctor")]
        public static void Active_Ctor(ActorActiveBind self) { }

        [Restores(C + "ActorVisualBind`2", ".ctor")]
        public static void TypedBind_Ctor<TType, TAction>(ActorVisualBind<TType, TAction> self) where TAction : VisualBindAction<TType> { }

        [Restores(C + "ActorVisualUIAttachPosition", ".ctor")]
        public static void UIAttach_Ctor(ActorVisualUIAttachPosition self) { }

        [Restores(C + "AlertBind", ".ctor")]
        public static void Alert_Ctor(AlertBind self) { }

        [Restores(C + "ActorTransitionBind", ".ctor")]
        public static void Transition_Ctor(ActorTransitionBind self) { }

        // =====================================================================================
        // LootBind
        // =====================================================================================
        [Restores(C + "LootBind", ".ctor")]
        public static void Loot_Ctor(LootBind self) => self.m_eventId = -1;

        [Restores(C + "LootBind", "OnSetBindsInternal")]
        public static void Loot_OnSetBindsInternal(LootBind self, bool a_isFreshlyCreated) {
            self.m_IsActive = true;
            self.SetVisibility(true);
            self.m_eventId = self.AddListener<LootableModule.Component>(new EventDelegate(self.EVENT_OnLootUpdated));
            self.OnLootUpdated(self.m_actorId, true);
        }

        [Restores(C + "LootBind", "OnClearBindsInternal")]
        public static void Loot_OnClearBindsInternal(LootBind self) {
            self.RemoveListener<LootableModule.Component>(self.m_eventId, new EventDelegate(self.EVENT_OnLootUpdated));
            self.m_eventId = -1;
        }

        [Restores(C + "LootBind", "EVENT_OnLootUpdated")]
        public static void Loot_EVENT_OnLootUpdated(LootBind self, int a_actorId) => self.OnLootUpdated(a_actorId, false);

        [Restores(C + "LootBind", "OnLootUpdated")]
        public static void Loot_OnLootUpdated(LootBind self, int a_actorId, bool a_force) {
            if (!LootableModule.Component.Components.TryGet(a_actorId, out LootableModule.Component lootC)) return;
            if (!lootC.Looted) {
                if (!self.m_IsActive && !a_force) return;
                self.m_IsActive = false;
                self.SetVisibility(false);
                self.InformActions(false, a_force);
            } else {
                if (self.m_IsActive && !a_force) return;
                self.m_IsActive = true;
                self.SetVisibility(true);
                self.InformActions(true, a_force);
            }
        }

        [Restores(C + "LootBind", "SetVisibility")]
        public static void Loot_SetVisibility(LootBind self, bool a_visible) {
            if (self.m_show != null) self.m_show.SetActive(a_visible);
            if (self.m_hide != null) self.m_hide.SetActive(!a_visible);
        }

        // =====================================================================================
        // AlertBind: ok / warning lights from the actor's active alerts
        // =====================================================================================
        [Restores(C + "AlertBind", "OnSetBindsInternal")]
        public static void Alert_OnSetBindsInternal(AlertBind self, bool a_isFreshlyCreated) {
            SingletonManager<AlertManager>.Instance.OnAlertStateChange.AddListener(self.OnAlertStateChange);
            self.Refresh(true);
        }

        [Restores(C + "AlertBind", "OnClearBindsInternal")]
        public static void Alert_OnClearBindsInternal(AlertBind self) {
            // Native inlines CallbackBase.RemoveListener (m_listeners?.Remove).
            SingletonManager<AlertManager>.Instance.OnAlertStateChange.RemoveListener(self.OnAlertStateChange);
        }

        [Restores(C + "AlertBind", "OnAlertStateChange")]
        public static void Alert_OnAlertStateChange(AlertBind self, int a_actor, IAlertDef a_def, AlertManager.EAlertState a_from, AlertManager.EAlertState a_to) {
            if (a_actor == self.m_actorId) self.Refresh(false);
        }

        [Restores(C + "AlertBind", "Refresh")]
        public static void Alert_Refresh(AlertBind self, bool a_force) {
            switch (self.CalculateState()) {
                case AlertBind.EAlertState.None:
                case AlertBind.EAlertState.Warn:
                    self.m_warningLight.SetActive(false);
                    self.m_okLight.SetActive(true);
                    self.InformActions(false, a_force);
                    break;
                case AlertBind.EAlertState.Fail:
                    self.m_warningLight.SetActive(true);
                    self.m_okLight.SetActive(false);
                    self.InformActions(true, a_force);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Fail when one of the actor's alerts is Visible, Warn when a dynamic group holds alerts, else None.
        [Restores(C + "AlertBind", "CalculateState")]
        public static AlertBind.EAlertState Alert_CalculateState(AlertBind self) {
            if (!SingletonManager<AlertManager>.Instance.m_activeAlerts.TryGetValue(self.m_actorId, out AlertGroup group))
                return AlertBind.EAlertState.None;
            foreach (AlertInstance alert in group.Alerts) {
                if (alert.AlertState == AlertManager.EAlertState.Visible) return AlertBind.EAlertState.Fail;
            }
            if (group.DynamicGroups.Count <= 0) return AlertBind.EAlertState.None;
            foreach (IDynamicGroup dynamicGroup in group.DynamicGroups) {
                if (dynamicGroup.Alerts.Count > 0) return AlertBind.EAlertState.Warn;
            }
            return AlertBind.EAlertState.None;
        }

        // =====================================================================================
        // ActorTransitionBind
        // =====================================================================================
        [Restores(C + "ActorTransitionBind", "OnSetBindsInternal")]
        public static void Transition_OnSetBindsInternal(ActorTransitionBind self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<TransitionModule.Component>(new EventDelegate(self.EVENT_OnTransitionUpdated));
            self.Inform(true);
        }

        [Restores(C + "ActorTransitionBind", "OnClearBindsInternal")]
        public static void Transition_OnClearBindsInternal(ActorTransitionBind self) {
            self.RemoveListener<TransitionModule.Component>(self.m_eventId, new EventDelegate(self.EVENT_OnTransitionUpdated));
            self.m_eventId = -1;
        }

        [Restores(C + "ActorTransitionBind", "EVENT_OnTransitionUpdated")]
        public static void Transition_EVENT_OnTransitionUpdated(ActorTransitionBind self, int a_actorid) => self.Inform(false);

        // Linked transitions play the "on active" triggers and stop the "on inactive" ones, and vice versa.
        [Restores(C + "ActorTransitionBind", "Inform")]
        public static void Transition_Inform(ActorTransitionBind self, bool a_force) {
            TransitionModule.Component transitionC = TransitionModule.Component.Components.Get(self.m_actorId);
            self.InformActions(transitionC.IsLinked, a_force);
            if (!transitionC.IsLinked) {
                if (self.onActiveTriggers != null)
                    foreach (VisTrigger trigger in self.onActiveTriggers) trigger.TriggerStop();
                if (self.onInactiveTriggers != null)
                    foreach (VisTrigger trigger in self.onInactiveTriggers) trigger.TriggerPlay(a_force);
            } else {
                if (self.onActiveTriggers != null)
                    foreach (VisTrigger trigger in self.onActiveTriggers) trigger.TriggerPlay(a_force);
                if (self.onInactiveTriggers != null)
                    foreach (VisTrigger trigger in self.onInactiveTriggers) trigger.TriggerStop();
            }
        }

        // =====================================================================================
        // ColourBind: colour from the actor's ColourModule, else from the first player-modifiable zone it sits in
        // =====================================================================================
        [Restores(C + "ColourBind", ".ctor")]
        public static void Colour_Ctor(ColourBind self) => self.m_bindId = -1;

        [Restores(C + "ColourBind", "OnSetBindsInternal")]
        public static void Colour_OnSetBindsInternal(ColourBind self, bool a_isFreshlyCreated) {
            ComponentManager.Instance.Events.AddEventListener<PositionModule.Component>(self.m_actorId, new EventDelegate(self.EVENT_OnPositionChanged));
            self.TryRefresh();
        }

        [Restores(C + "ColourBind", "EVENT_OnPositionChanged")]
        public static void Colour_EVENT_OnPositionChanged(ColourBind self, int a_actorId) => self.TryRefresh();

        [Restores(C + "ColourBind", "OnClearBindsInternal")]
        public static void Colour_OnClearBindsInternal(ColourBind self) {
            self.m_bindId = -1;
            ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(self.m_actorId, new EventDelegate(self.EVENT_OnPositionChanged));
        }

        [Restores(C + "ColourBind", "TryRefresh")]
        public static void Colour_TryRefresh(ColourBind self) {
            // Native inlines ActorManager.TryGetActor, ActorType.HasModule<ColourModule> and Actor.Zones.
            if (!SingletonManager<ActorManager>.Instance.TryGetActor(self.m_actorId, out Actor actor)) {
                self.ClearData();
                return;
            }
            ColourModule colourModule = Actor.__f_m_actorType(actor).GetModule<ColourModule>();
            if (colourModule != null) {
                Color colour = colourModule.Colour;
                foreach (VisualBindAction<Color> action in self.TypedActions) action.SetData(colour);
                // Native falls through to ClearData() after setting the module colour.
                self.ClearData();
                return;
            }
            if (actor.Zones.Contains(self.m_bindId)) return;
            self.m_bindId = -1;
            foreach (int zoneId in actor.Zones) {
                if (!SingletonManager<ActorManager>.Instance.TryGetActor(zoneId, out Actor zoneActor)) continue;
                if (Actor.__f_m_actorType(zoneActor) is ZonedPropActorType zoned && zoned.PlayerCanModify) {
                    self.SetData(zoned.ZoneBaseColour);
                    self.m_bindId = zoneId;
                    return;
                }
            }
            self.ClearData();
        }

        // =====================================================================================
        // CrashedDroneBind: periodic ping sound + light flash
        // =====================================================================================
        [Restores(C + "CrashedDroneBind", ".ctor")]
        public static void Drone_Ctor(CrashedDroneBind self) {
            self.m_timerLife = 3f;
            self.m_lightPingTime = 0.8f;
            self.m_lightIntensity = 8f;
        }

        [Restores(C + "CrashedDroneBind", "OnSetBindsInternal")]
        public static void Drone_OnSetBindsInternal(CrashedDroneBind self, bool a_isFreshlyCreated) {
            // Inlined UpdateManager.Add(this, UPDATE).
            Core.Managers.Common.UpdateManager updates = SingletonManager<Core.Managers.Common.UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(C + "CrashedDroneBind", "OnClearBindsInternal")]
        public static void Drone_OnClearBindsInternal(CrashedDroneBind self) {
            // Inlined UpdateManager.Remove(this, UPDATE).
            Core.Managers.Common.UpdateManager updates = SingletonManager<Core.Managers.Common.UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(C + "CrashedDroneBind", "OnUpdate")]
        public static void Drone_OnUpdate(CrashedDroneBind self) {
            self.m_cycleTimer -= SingletonManager<Core.Managers.Common.TimeManager>.Instance.AppTime_LastDelta;
            if (self.m_cycleTimer <= 0f) {
                self.m_cycleTimer = self.m_timerLife;
                self.m_lightTimer = 1f;
                AudioManager audio = SingletonManager<AudioManager>.Instance;
                audio.PlaySoundPositional(self.transform.position, self.m_pingSound, false, false);
            }
            if (self.m_lightTimer > 0f) {
                float t = self.m_lightTimer - SingletonManager<Core.Managers.Common.TimeManager>.Instance.AppTime_LastDelta / self.m_lightPingTime;
                self.m_lightTimer = t;
                float c = Mathf.Clamp01(t);
                float fade = Mathf.Clamp01((1f - c) * 8f);
                self.m_lightRef.intensity = fade * (c * c) * self.m_lightIntensity;
            }
        }
    
        // =====================================================================================
        // AbstractActorItemDisplay: shows the icon of an item / definition whose type is allowed
        // =====================================================================================
        [Restores(C + "AbstractActorItemDisplay", ".ctor")]
        public static void ItemDisplay_Ctor(AbstractActorItemDisplay self) { }

        [Restores(C + "AbstractActorItemDisplay", "CanDisplay")]
        public static bool ItemDisplay_CanDisplay(AbstractActorItemDisplay self, Core.Common.ScriptableObjectWithGUID a_display) {
            if (!(a_display is IconModule.IIconProvider)) return false;
            Type type = a_display.GetType();
            foreach (Core.Data.TypeRef typeRef in self.Types) {
                if (Core.Tools.Extensions.TypeExtensions.InheritsFrom(type, typeRef.Type)) return true;
            }
            return false;
        }

        [Restores(C + "AbstractActorItemDisplay", "Set")]
        public static void ItemDisplay_Set(AbstractActorItemDisplay self, Core.Common.ScriptableObjectWithGUID a_display) {
            if (self.m_currentDisplay == a_display) return;
            if (!(a_display is IconModule.IIconProvider provider)) return;
            self.m_currentDisplay = a_display;
            self.IconDisplay.Set(provider.GetSpriteRef());
        }

        // =====================================================================================
        // AnalogClockFace: hour / minute hands from the calendar time
        // =====================================================================================
        [Restores(C + "AnalogClockFace", ".ctor")]
        public static void Clock_Ctor(AnalogClockFace self) { }

        [Restores(C + "AnalogClockFace", "OnEnable")]
        public static void Clock_OnEnable(AnalogClockFace self) {
            // Inlined UpdateManager.Add(this, UPDATE).
            Core.Managers.Common.UpdateManager updates = SingletonManager<Core.Managers.Common.UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            self.RefreshClockFace();
        }

        [Restores(C + "AnalogClockFace", "OnDisable")]
        public static void Clock_OnDisable(AnalogClockFace self) {
            // Inlined UpdateManager.Remove(this, UPDATE).
            Core.Managers.Common.UpdateManager updates = SingletonManager<Core.Managers.Common.UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(C + "AnalogClockFace", "OnUpdate")]
        public static void Clock_OnUpdate(AnalogClockFace self) => self.RefreshClockFace();

        [Restores(C + "AnalogClockFace", "RefreshClockFace")]
        public static void Clock_RefreshClockFace(AnalogClockFace self) {
            if (SingletonManager<Core.Calendar.CalendarManager>.Instance == null) return;
            Core.Calendar.CalendarTime time = SingletonManager<Core.Calendar.CalendarManager>.Instance.m_time;
            Core.Calendar.CalendarData data = SingletonManager<Core.Calendar.CalendarManager>.Instance.m_data;
            int hour = time.Hour;
            int minute = time.Minute;
            float hours = hour;
            if (hour > 12) hours = hour - 12;
            float minutes = minute;
            if (self.m_smooth) {
                int second = time.Second;
                hours = (float)second / (float)(data.SecondsPerMinute * data.MinutesPerHour) + ((float)minute / (float)data.MinutesPerHour + (float)hour);
                minutes = (float)second / (float)data.SecondsPerMinute + (float)minute;
            }
            hours = hours / ((float)data.HoursPerDay * 0.5f) * 360f;
            minutes = minutes / (float)data.MinutesPerHour * 360f;
            if (self.m_hourHand != null)
                self.m_hourHand.transform.localRotation = Quaternion.AngleAxis(360f - hours, self.m_axis);
            if (self.m_minuteHand != null)
                self.m_minuteHand.transform.localRotation = Quaternion.AngleAxis(360f - minutes, self.m_axis);
        }
}
}
