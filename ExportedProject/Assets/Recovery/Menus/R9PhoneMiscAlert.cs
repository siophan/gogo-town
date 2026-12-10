using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Options;
using Core.Phone;
using Core.Player;
using Core.UI;
using Core.UI.Menus.Phone;
using Core.UI.Menus.Phone.Visuals;
using Core.UI.Visuals.Notifications;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Types directly in Core.UI.Menus.Phone and Core.UI.Menus.Phone.Visuals.
    // Native: UIV_PhoneAlert.txt (objdis 0x1806b1300..), UIC_PhoneCursor.txt, UIV_PhoneNotifications.txt (objdis 0x1806b33a0..).
    public static class R9PhoneMiscAlert
    {
        const string P = "Core.UI.Menus.Phone.";
        const string Alert = P + "UIV_PhoneAlert";
        const string Notifs = P + "UIV_PhoneNotifications";

        // ---------------- UIV_PhoneAlert ----------------

        [Restores(Alert, ".ctor")]
        public static void Alert_Ctor(UIV_PhoneAlert self)
        {
            self.m_maxDisplayTime = -1f;
            self.m_displayDelay = 5f;
            self.m_checkTime = 5f;
            self.m_seen = new HashSet<ScriptableObjectWithGUID>();
        }

        [Restores(Alert, "get_Mode")]
        public static UIV_PhoneAlert.EAlertMode Alert_get_Mode(UIV_PhoneAlert self)
        {
            return (UIV_PhoneAlert.EAlertMode)GameOptions.Options.GetOption(EOptionsKeys.phone_alert_mode, 0);
        }

        [Restores(Alert, "OnActivateInternal")]
        public static void Alert_OnActivateInternal(UIV_PhoneAlert self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
            if (self.ShouldDisplay())
            {
                self.m_visualContainer.Activate(true);
                // native: one 8-byte store clears both counters
                self.m_displayTimeCount = 0f;
                self.m_displayDelayCount = 0f;
            }
        }

        [Restores(Alert, "OnGameExitInternal")]
        public static void Alert_OnGameExitInternal(UIV_PhoneAlert self)
        {
            self.m_seen.Clear();
            self.m_displayTimeCount = 0f;
            self.m_displayDelayCount = 0f;
            self.m_checkTimeCount = 0f;
        }

        [Restores(Alert, "OnDeactivateInternal")]
        public static void Alert_OnDeactivateInternal(UIV_PhoneAlert self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.m_visualContainer.Deactivate(true);
        }

        [Restores(Alert, "DoUpdateInternal")]
        public static void Alert_DoUpdateInternal(UIV_PhoneAlert self, float a_deltaTime)
        {
            if (self.m_visualContainer.m_active != UIBehaviour.ETransitioningState.True)
            {
                if (self.m_displayDelayCount > 0f)
                {
                    self.m_displayDelayCount -= a_deltaTime;
                    return;
                }
                self.m_checkTimeCount += a_deltaTime;
                if (self.m_checkTimeCount >= self.m_checkTime)
                {
                    self.m_checkTimeCount = 0f;
                    if (self.ShouldDisplay())
                    {
                        self.m_visualContainer.Activate(true);
                        self.m_displayTimeCount = 0f;
                        self.m_displayDelayCount = 0f;
                    }
                }
            }
            else if (self.OwnerPlayer.UIStack.IsMenuActive<UIMenu_Phone>(false, true))
            {
                self.m_visualContainer.Deactivate(true);
                self.MarkAsSeen();
                return;
            }

            if (self.m_visualContainer.m_active != UIBehaviour.ETransitioningState.True) return;
            if (self.Mode != UIV_PhoneAlert.EAlertMode.DisplayThenHide) return;
            if (self.m_maxDisplayTime <= 0f) return;
            self.m_displayTimeCount += a_deltaTime;
            if (self.m_displayTimeCount < self.m_maxDisplayTime) return;
            self.m_visualContainer.Deactivate(true);
            self.m_displayDelayCount = self.m_displayDelay;
        }

        [Restores(Alert, "ShouldDisplay")]
        public static bool Alert_ShouldDisplay(UIV_PhoneAlert self)
        {
            if (GameOptions.Options.GetOption(EOptionsKeys.phone_alert_mode, 0) == (int)UIV_PhoneAlert.EAlertMode.None) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Apps>(out GameData_Inventory_Apps apps)) return false;
            using (ThreadSafeListPool<PhoneAppDef>.Get(out List<PhoneAppDef> entries))
            {
                apps.GetEntries(ref entries);
                foreach (PhoneAppDef def in entries)
                {
                    if (!apps.IsReadyToInstall(self.OwnerActorId, def)) continue;
                    if (self.IsSeen(def)) continue;
                    return true;
                }
                return false;
            }
        }

        [Restores(Alert, "MarkAsSeen")]
        public static void Alert_MarkAsSeen(UIV_PhoneAlert self)
        {
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Apps>(out GameData_Inventory_Apps apps);
            using (ThreadSafeListPool<PhoneAppDef>.Get(out List<PhoneAppDef> entries))
            {
                apps.GetEntries(ref entries);
                foreach (PhoneAppDef def in entries)
                {
                    if (!apps.IsReadyToInstall(self.OwnerActorId, def)) continue;
                    if (self.IsSeen(def)) continue;
                    self.m_seen.Add(def);
                }
            }
        }

        [Restores(Alert, "IsSeen")]
        public static bool Alert_IsSeen(UIV_PhoneAlert self, ScriptableObjectWithGUID a_obj) => self.m_seen.Contains(a_obj);

        // ---------------- UIC_PhoneCursor ----------------

        [Restores(P + "UIC_PhoneCursor", ".ctor")]
        public static void Cursor_Ctor(UIC_PhoneCursor self)
        {
            self.m_cursorSpeed = 1000f; // inlined UIV_ScreenCursor field initialiser
        }

        [Restores(P + "UIC_PhoneCursor", "TapInternal")]
        public static void Cursor_TapInternal(UIC_PhoneCursor self, bool a_down)
        {
            if (!self.m_tapEvent) return;
            if (!a_down)
            {
                self.transform.localScale = Vector3.one;
                return;
            }
            int playerId = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id;
            ActorEventModule.Component.Components.TryGet(playerId, out ActorEventModule.Component eventC);
            eventC.BindNewAction(playerId, self.m_tapEvent, true);
            ActorEventModule.Component.Components.Commit(eventC, true);
        }

        // ---------------- UIV_PhoneNotifications ----------------

        [Restores(Notifs, ".ctor")]
        public static void Notifs_Ctor(UIV_PhoneNotifications self) { }

        [Restores(Notifs, "GetStartingPosition")]
        public static Vector2 Notifs_GetStartingPosition(UIV_PhoneNotifications self, int a_index) => new Vector2(0f, 150f);

        [Restores(Notifs, "EnterTween")]
        public static void Notifs_EnterTween(UIV_PhoneNotifications self, UIV_NotificationItemBase a_item)
        {
            self.Group.alpha = 1f;
            a_item.RectTransform.DOAnchorPosX(0f, 0.2f, false);
        }

        [Restores(Notifs, "ExitTween")]
        public static void Notifs_ExitTween(UIV_PhoneNotifications self, UIV_NotificationItemBase a_item)
        {
            a_item.Group.DOFade(0f, 0.2f);
        }

        // ---------------- small members ----------------

        [Restores(P + "UIMenu_Phone", "get_CanPause")]
        public static bool Phone_get_CanPause(UIMenu_Phone self) => false;

        [Restores(P + "AppManagement", ".ctor")]
        public static void AppManagement_Ctor(AppManagement self) { }

        [Restores(P + "UIV_AppInstall", ".ctor")]
        public static void AppInstall_Ctor(UIV_AppInstall self) { }

        [Restores(P + "UIV_PhoneNotificationItem", ".ctor")]
        public static void NotificationItem_Ctor(UIV_PhoneNotificationItem self) { }

        [Restores(P + "Visuals.UIV_PhoneAppTransition", ".ctor")]
        public static void AppTransition_Ctor(UIV_PhoneAppTransition self) { }

        [Restores(P + "Visuals.UIV_PhoneTitle", ".ctor")]
        public static void PhoneTitle_Ctor(UIV_PhoneTitle self) { }
    }
}
