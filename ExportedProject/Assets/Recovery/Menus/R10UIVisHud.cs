using System;
using System.Collections.Generic;
using System.Globalization;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Addressable;
using Core.Audio;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Sim.Systems.Agenda;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Visuals;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Pass 10, area uivis: HUD visuals of Core.UI.Visuals (UIV_MPPermission, UIV_Time, UIV_Music,
    // UIV_PersonalItem, UIV_LocationToast, UIV_Actions).
    public static class R10UIVisHud {
        const string MP = "Core.UI.Visuals.UIV_MPPermission";
        const string TIME = "Core.UI.Visuals.UIV_Time";
        const string MUSIC = "Core.UI.Visuals.UIV_Music";
        const string PI = "Core.UI.Visuals.UIV_PersonalItem";
        const string LT = "Core.UI.Visuals.UIV_LocationToast";
        const string ACT = "Core.UI.Visuals.UIV_Actions";

        // ======================================= UIV_MPPermission =======================================

        [Restores(MP, ".ctor")]
        public static void MP_Ctor(UIV_MPPermission self) {
            self.OnPermissionsChanged = new Callback<bool>();
        }

        [Restores(MP, "get_HasPermission")]
        public static bool MP_get_HasPermission(UIV_MPPermission self) =>
            PlayerPermissionSO.HasPermission(self.m_parent.OwnerActorId, self.m_permission);

        [Restores(MP, "get_PermissionString")]
        public static LocalizedString MP_get_PermissionString(UIV_MPPermission self) {
            if (!self.m_customString.IsEmpty) return self.m_customString;
            return new LocalizedString("UI/MP/NoPermissionCommon");
        }

        [Restores(MP, "OnActivateInternal")]
        public static void MP_OnActivateInternal(UIV_MPPermission self, bool a_saveDesiredState) {
            // native inlines UIVisualBase.OnActivateInternal: no base call
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
            self.RefreshPermissionState(false);
        }

        [Restores(MP, "RegisterEventsInternal")]
        public static void MP_RegisterEventsInternal(UIV_MPPermission self) {
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<PlayerActorType.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(MP, "DeregisterEventsInternal")]
        public static void MP_DeregisterEventsInternal(UIV_MPPermission self) {
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<PlayerActorType.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(MP, "EVENT_OnPermissionsChanged")]
        public static void MP_EVENT_OnPermissionsChanged(UIV_MPPermission self, int a_obj) {
            if (a_obj == self.OwnerActorId) self.RefreshPermissionState(true);
        }

        [Restores(MP, "RefreshPermissionState")]
        public static void MP_RefreshPermissionState(UIV_MPPermission self, bool a_fireEventIfChanged) {
            if (!PlayerPermissionSO.TryGetPlayerPermissions(self.OwnerActorId, out PlayerPermissionSO permissions)) {
                self.m_visibilityContainer.SetActive(false);
                return;
            }
            bool previous = self.m_hasPermissions;
            self.m_hasPermissions = self.HasPermission; // approx: inlined get_HasPermission
            self.m_visibilityContainer.SetActive(!self.m_hasPermissions);
            if (!self.m_hasPermissions) {
                LocalizedString text = self.PermissionString; // approx: inlined get_PermissionString
                LocalizedString permission = new LocalizedString(string.Format("MP/Permission/{0}", self.m_permission));
                text.SetParameter("PERMISSION", permission);
                text.SetParameter("GROUP", permissions.PermissionGroupName);
                self.m_noPermissionLabel.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            }
            if (previous != self.m_hasPermissions && a_fireEventIfChanged) {
                Callback<bool> callback = self.OnPermissionsChanged;
                if (callback != null) callback.Invoke(self.m_hasPermissions);
            }
        }

        // ========================================== UIV_Time ==========================================

        [Restores(TIME, ".ctor")]
        public static void Time_Ctor(UIV_Time self) {
            self.m_spriteLoader = new SpriteLoader();
        }

        [Restores(TIME, "CreateInternal")]
        public static void Time_CreateInternal(UIV_Time self) {
            self.__base_CreateInternal();
            self.m_spriteLoader.OnLoadComplete.AddListener(new Action<Sprite>(self.EVENT_OnWeatherSpriteLoadComplete));
        }

        [Restores(TIME, "DisposeInternal")]
        public static void Time_DisposeInternal(UIV_Time self) {
            self.DeregisterTransition(); // native: UIVisualBase.DisposeInternal inlined to this call
            self.m_spriteLoader.ReleaseBound(true);
        }

        [Restores(TIME, "OnActivateInternal")]
        public static void Time_OnActivateInternal(UIV_Time self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
            self.UpdateDay();
            self.UpdateTime();
        }

        [Restores(TIME, "DoUpdateInternal")]
        public static void Time_DoUpdateInternal(UIV_Time self, float a_deltaTime) {
            int day = self.m_day;
            if (day != SingletonManager<CalendarManager>.Instance.m_time.DayCount) self.UpdateDay();
            self.UpdateTime();
        }

        [Restores(TIME, "UpdateWeather")]
        public static void Time_UpdateWeather(UIV_Time self, CalendarTime a_time) {
            if (self.m_weatherImage == null) return;
            IAgendaSystem agenda = IAgendaSystem.Get;
            if (agenda != null && agenda.GetFirstEventOfType(a_time, out AgendaEvent_Weather weather)) {
                self.m_weatherImage.enabled = false;
                self.m_spriteLoader.Load(weather.IconSprite);
                return;
            }
            self.m_spriteLoader.ReleaseBound(false);
            self.m_weatherImage.sprite = self.m_defaultWeatherSprite;
        }

        [Restores(TIME, "EVENT_OnWeatherSpriteLoadComplete")]
        public static void Time_EVENT_OnWeatherSpriteLoadComplete(UIV_Time self, Sprite a_obj) {
            self.m_weatherImage.enabled = true;
            self.m_weatherImage.sprite = a_obj;
        }

        [Restores(TIME, "UpdateDay")]
        public static void Time_UpdateDay(UIV_Time self) {
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            self.m_day = time.DayCount;
            self.m_dayLabel.text = LocalizationUtils.FormatDay(time.DayCount);
            self.UpdateWeather(time);
        }

        [Restores(TIME, "UpdateTime")]
        public static void Time_UpdateTime(UIV_Time self) {
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            string separator = CultureInfo.CurrentCulture.DateTimeFormat.TimeSeparator;
            self.m_timeLabel.text = string.Format("{0:00}{1}{2:00}", time.Hour, separator, time.Minute);
        }

        // ========================================== UIV_Music ==========================================

        [Restores(MUSIC, "CreateInternal")]
        public static void Music_CreateInternal(UIV_Music self) {
            self.__base_CreateInternal();
            SingletonManager<AudioManager>.Instance.OnMusicChanged.AddListener(new Action<MusicData>(self.ShowOnMusicChanged));
        }

        [Restores(MUSIC, "DisposeInternal")]
        public static void Music_DisposeInternal(UIV_Music self) {
            Callback<MusicData> changed = SingletonManager<AudioManager>.Instance.OnMusicChanged;
            Action<MusicData> listener = new Action<MusicData>(self.ShowOnMusicChanged);
            // inlined CallbackBase.RemoveListener
            List<Action<MusicData>> listeners = CallbackBase<Action<MusicData>>.__f_m_listeners(changed);
            if (listeners != null) listeners.Remove(listener);
            self.DeregisterTransition(); // native: UIVisualBase.DisposeInternal inlined to this call
        }

        [Restores(MUSIC, "ShowOnMusicChanged")]
        public static void Music_ShowOnMusicChanged(UIV_Music self, MusicData a_musicDataIn) {
            TMPro.TextMeshProUGUI artist = self.m_artistName;
            self.m_visibleTimer = 4.5f;
            artist.text = a_musicDataIn.GetArtistString();
            TMPro.TextMeshProUGUI title = self.m_trackTitle;
            title.text = !string.IsNullOrEmpty(a_musicDataIn.TrackName) ? a_musicDataIn.TrackName : a_musicDataIn.name;
            self.Activate(true);
        }

        [Restores(MUSIC, "DoUpdateInternal")]
        public static void Music_DoUpdateInternal(UIV_Music self, float a_deltaTime) {
            if (self.m_active != UIBehaviour.ETransitioningState.True) return;
            self.m_visibleTimer -= a_deltaTime;
            if (0f < self.m_visibleTimer) return;
            self.Deactivate(true);
        }

        // ======================================= UIV_PersonalItem =======================================

        [Restores(PI, "RegisterEventsInternal")]
        public static void PI_RegisterEventsInternal(UIV_PersonalItem self) {
            if (self.m_isRegistered) return;
            if (!PersonalItemModule.Component.Components.Has(self.OwnerActorId)) return;
            self.m_isRegistered = true;
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.AddEventListener<PersonalItemModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPersonalItemUpdated));
            events.AddEventListener<ActionMapModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnActionMapChanged));
            self.Refresh();
        }

        [Restores(PI, "DeregisterEventsInternal")]
        public static void PI_DeregisterEventsInternal(UIV_PersonalItem self) {
            if (!self.m_isRegistered) return;
            self.m_isRegistered = false;
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<PersonalItemModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPersonalItemUpdated));
            events.RemoveEventListener<ActionMapModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnActionMapChanged));
        }

        [Restores(PI, "OnActivateInternal")]
        public static void PI_OnActivateInternal(UIV_PersonalItem self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
            self.Refresh();
        }

        [Restores(PI, "EVENT_OnPersonalItemUpdated")]
        public static void PI_EVENT_OnPersonalItemUpdated(UIV_PersonalItem self, int a_actorId) => self.Refresh();

        [Restores(PI, "EVENT_OnActionMapChanged")]
        public static void PI_EVENT_OnActionMapChanged(UIV_PersonalItem self, int a_actorId) => self.RefreshPrompt();

        [Restores(PI, "RefreshPrompt")]
        public static void PI_RefreshPrompt(UIV_PersonalItem self) {
            if (!PersonalItemModule.Component.Components.TryGet(self.OwnerActorId, out PersonalItemModule.Component personal)) {
                self.m_storeIcon.SetActive(false);
                self.m_withdrawIcon.SetActive(false);
                self.m_prompt.Deactivate(true);
                return;
            }
            // CanStore / CanWithdraw are inlined natively
            if (self.HasInputActionRef(personal.ActorId, self.m_storeAction)
                && PersonalItemModule.CanStoreActiveItem(ref personal, self.m_itemType, true, out int _, out int _)) {
                self.m_prompt.SetInternal(null, self.m_storeAction, LocalizedString.Empty, default(ActionArchetype.Def));
                self.m_prompt.Activate(true);
                self.m_storeIcon.SetActive(true);
                self.m_withdrawIcon.SetActive(false);
                return;
            }
            if (self.HasInputActionRef(personal.ActorId, self.m_withdrawAction)
                && PersonalItemModule.CanWithdrawItem(personal.ActorId, self.m_itemType)) {
                self.m_prompt.SetInternal(null, self.m_withdrawAction, LocalizedString.Empty, default(ActionArchetype.Def));
                self.m_prompt.Activate(true);
                self.m_storeIcon.SetActive(false);
                self.m_withdrawIcon.SetActive(true);
                return;
            }
            self.m_prompt.Deactivate(true);
            self.m_storeIcon.SetActive(false);
            self.m_withdrawIcon.SetActive(false);
        }

        [Restores(PI, "Refresh")]
        public static void PI_Refresh(UIV_PersonalItem self) {
            if (!self.m_isRegistered) {
                self.m_emptyContainer.SetActive(true);
                self.m_filledContainer.SetActive(false);
                self.m_storeIcon.SetActive(false);
                self.m_withdrawIcon.SetActive(false);
                self.m_prompt.Deactivate(true);
                return;
            }
            self.RefreshPrompt();
            if (!PersonalItemModule.Component.Components.TryGet(self.OwnerActorId, out PersonalItemModule.Component personal)) return;
            int target = self.GetTargetId(ref personal); // approx: inlined GetTargetId
            if (target > 0) {
                self.m_emptyContainer.SetActive(false);
                self.m_filledContainer.SetActive(true);
                self.m_image.Load(IconModule.GetIconOrElse(target, null));
                return;
            }
            self.m_emptyContainer.SetActive(true);
            self.m_filledContainer.SetActive(false);
        }

        [Restores(PI, "GetTargetId")]
        public static int PI_GetTargetId(UIV_PersonalItem self, ref PersonalItemModule.Component a_personalC) {
            switch (self.m_itemType) {
                case PersonalItemModule.EPersonalItemType.Tool: return a_personalC.StoredToolId;
                case PersonalItemModule.EPersonalItemType.Vehicle: return a_personalC.StoredVehicleId;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PI, "CanWithdraw")]
        public static bool PI_CanWithdraw(UIV_PersonalItem self, ref PersonalItemModule.Component a_personalC) {
            if (!self.HasInputActionRef(a_personalC.ActorId, self.m_withdrawAction)) return false;
            return PersonalItemModule.CanWithdrawItem(a_personalC.ActorId, self.m_itemType);
        }

        [Restores(PI, "CanStore")]
        public static bool PI_CanStore(UIV_PersonalItem self, ref PersonalItemModule.Component a_personalC) {
            if (!self.HasInputActionRef(a_personalC.ActorId, self.m_storeAction)) return false;
            return PersonalItemModule.CanStoreActiveItem(ref a_personalC, self.m_itemType, true, out int _, out int _);
        }

        [Restores(PI, "HasInputActionRef")]
        public static bool PI_HasInputActionRef(UIV_PersonalItem self, int a_actorId, InputActionReference a_ref) {
            if (!ActionMapModule.Component.Components.TryGet(a_actorId, out ActionMapModule.Component map)) return false;
            // approx: inlined ActionMapModule.Component.get_ActiveActionMap (m_activeActionMapInfo.Map)
            if (map.ActiveActionMap == null) return false;
            if (map.ActiveActionMap.InputMap == null) return false;
            InputActionReference[] actions = map.ActiveActionMap.InputMap.m_inputActions;
            for (int i = 0; i < actions.Length; i++)
                if (actions[i].Equals(a_ref)) return true;
            return false;
        }

        // ====================================== UIV_LocationToast ======================================

        [Restores(LT, ".ctor")]
        public static void LT_Ctor(UIV_LocationToast self) {
            self.m_checkEvery = 1f;
            self.m_activeZones = new HashSet<int>();
        }

        [Restores(LT, "CreateInternal")]
        public static void LT_CreateInternal(UIV_LocationToast self) {
            self.__base_CreateInternal();
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.OwnerActorId, out self.m_actor);
        }

        [Restores(LT, "OnActivateInternal")]
        public static void LT_OnActivateInternal(UIV_LocationToast self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
            Actor actor = self.m_actor;
            self.m_lastCheckTime = self.m_checkEvery;
            self.m_activeZones = new HashSet<int>(actor.Zones); // approx: inlined Actor.get_Zones
            self.m_toastCanvas.alpha = 0f;
        }

        [Restores(LT, "OnDeactivateInternal")]
        public static void LT_OnDeactivateInternal(UIV_LocationToast self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            if (self.m_sequence != null) self.m_sequence.Kill(false);
        }

        [Restores(LT, "DoLateUpdateInternal")]
        public static void LT_DoLateUpdateInternal(UIV_LocationToast self, float a_deltaTime) {
            if (SingletonManager<TimeManager>.Instance.m_appTime_Paused && SingletonManager<GameManager>.Instance.CanPauseTime) return;
            self.m_lastCheckTime -= a_deltaTime;
            if (self.m_lastCheckTime > 0f) return;
            self.m_lastCheckTime = self.m_checkEvery;
            self.CheckZones();
        }

        [Restores(LT, "CheckZones")]
        public static void LT_CheckZones(UIV_LocationToast self) {
            if (self.m_actor == null) return;
            // approx: native try/finally written as using (pool A, try { pool B, try { body } finally { B.Dispose } } finally { A.Dispose })
            using (ThreadSafeListPool<int>.Get(out List<int> added))
            using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                // approx: inlined Actor.get_Zones (twice)
                if (!ListExtensions.GetChanges(self.m_activeZones, self.m_actor.Zones, ref added, ref removed)) return;
                foreach (int zone in removed) self.ExitZone(zone);
                foreach (int zone in added) self.EnterZone(zone);
                self.m_activeZones = new HashSet<int>(self.m_actor.Zones);
            }
        }

        [Restores(LT, "ShowToast")]
        public static void LT_ShowToast(UIV_LocationToast self, ZonedPropActorType a_zone) {
            if (self.m_activeToast) return;
            self.m_locationLabel.Set(a_zone.m_displayName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_activeToast = true;
            self.m_sequence = DOTween.Sequence();
            self.m_sequence.Insert(0f, self.m_toastCanvas.DOFade(1f, 1f)); // approx: inlined Sequence.Insert
            self.m_sequence.Insert(3f, self.m_toastCanvas.DOFade(0f, 1f)); // approx: inlined Sequence.Insert
            self.m_sequence.OnComplete(new TweenCallback(self.ShowToastComplete)); // approx: inlined OnComplete
        }

        [Restores(LT, "ShowToastComplete")]
        public static void LT_ShowToastComplete(UIV_LocationToast self) {
            self.m_activeToast = false;
        }

        [Restores(LT, "EnterZone")]
        public static void LT_EnterZone(UIV_LocationToast self, int a_zoneId) {
            ZonedPropActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_zoneId) as ZonedPropActorType;
            if (type != null && type.ShowToastOnEntry) {
                self.m_activeZoneType = type;
                self.ShowToast(self.m_activeZoneType);
            }
        }

        [Restores(LT, "ExitZone")]
        public static void LT_ExitZone(UIV_LocationToast self, int a_zoneId) {
            ZonedPropActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_zoneId) as ZonedPropActorType;
            if (type != null && type.ShowToastOnEntry) {
                if (self.m_activeZoneType == type) self.m_activeZoneType = null;
            }
        }

        // ========================================= UIV_Actions =========================================

        [Restores(ACT, "get_Prompts")]
        public static IEnumerable<UIV_ContextPrompt> ACT_get_Prompts(UIV_Actions self) {
            // approx: C# iterator (native <get_Prompts>d__6: up, right, left, down)
            yield return self.m_up;
            yield return self.m_right;
            yield return self.m_left;
            yield return self.m_down;
        }

        [Restores(ACT, "TryGetPrompt")]
        public static bool ACT_TryGetPrompt(UIV_Actions self, InputActionReference a_reference, out UIV_ContextPrompt a_prompt) {
            foreach (UIV_ContextPrompt prompt in self.Prompts) {
                if (self.IsSameControllerBinding(prompt.m_actionReference, a_reference)) {
                    a_prompt = prompt;
                    return true;
                }
            }
            a_prompt = null;
            return false;
        }

        [Restores(ACT, "IsSameControllerBinding")]
        public static bool ACT_IsSameControllerBinding(UIV_Actions self, InputActionReference a_refA, InputActionReference a_refB) {
            foreach (InputBinding bindingA in a_refA.action.bindings) {
                string pathA = bindingA.effectivePath; // inlined: overridePath ?? path
                if (!pathA.Contains("Gamepad")) continue;
                foreach (InputBinding bindingB in a_refB.action.bindings) {
                    if (bindingB.effectivePath == pathA) return true;
                }
            }
            return false;
        }

        [Restores(ACT, "Show")]
        public static void ACT_Show(UIV_Actions self, ActionMap.Mapping a_mapping, LocalizedString a_localizedString) {
            if (!self.TryGetPrompt(a_mapping.ActionReference, out UIV_ContextPrompt prompt))
                throw new Exception(string.Format("Unable to find prompt with mapping {0}", a_mapping.ActionReference));
            if (a_mapping.Hide) return;
            prompt.Set(a_mapping.ActionReference, a_localizedString, a_mapping.Hide);
            prompt.Activate(true);
        }

        [Restores(ACT, "SetDirty")]
        public static void ACT_SetDirty(UIV_Actions self) {
            foreach (UIV_ContextPrompt prompt in self.Prompts) prompt.IsDirty = true;
        }

        [Restores(ACT, "HideDirty")]
        public static void ACT_HideDirty(UIV_Actions self) {
            foreach (UIV_ContextPrompt prompt in self.Prompts)
                if (prompt.IsDirty) prompt.Deactivate(true);
        }

        [Restores(ACT, "IsDirty")]
        public static bool ACT_IsDirty(UIV_Actions self, ActionMap.Mapping a_mapping) {
            if (a_mapping.ActionReference != null && self.TryGetPrompt(a_mapping.ActionReference, out UIV_ContextPrompt prompt))
                return prompt.IsDirty;
            return false;
        }
    }
}
