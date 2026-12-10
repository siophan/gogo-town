using System;
using Core.Cameras;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.UI.Menus.CoopDividers;
using Core.UI.Menus.OverlayFX.Visuals;
using UnityEngine;

namespace GGT.Recovery.UI {
    // Split-screen overlays: the black blocker over the unused fourth viewport (three local players) and the
    // divider lines between viewports. Both prefabs ship with their graphics enabled and rely on these methods
    // to hide them in single player.
    public static class RestoredCoopOverlays {
        // ---------------- UIV_MPBlocker ----------------
        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "CreateInternal")]
        public static void Blocker_CreateInternal(UIV_MPBlocker self) {
            self.__base_CreateInternal();
            self.m_wrapper.gameObject.SetActive(false);
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "OnActivateInternal")]
        public static void Blocker_OnActivateInternal(UIV_MPBlocker self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.Refresh();
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "RegisterEventsInternal")]
        public static void Blocker_RegisterEventsInternal(UIV_MPBlocker self) {
            var players = SingletonManager<PlayerManager>.Instance;
            players.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            players.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "DeregisterEventsInternal")]
        public static void Blocker_DeregisterEventsInternal(UIV_MPBlocker self) {
            var players = SingletonManager<PlayerManager>.Instance;
            players.OnLocalPlayerJoined.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            players.OnLocalPlayerLeft.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "EVENT_OnPlayerJoined")]
        public static void Blocker_OnPlayerJoined(UIV_MPBlocker self, ELocalPlayerId a_obj) => self.Refresh();

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "EVENT_OnPlayerLeft")]
        public static void Blocker_OnPlayerLeft(UIV_MPBlocker self, ELocalPlayerId a_obj) => self.Refresh();

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "Refresh")]
        public static void Blocker_Refresh(UIV_MPBlocker self) {
            if (SingletonManager<PlayerManager>.Instance.LocalPlayerIds.Count != 3) {
                self.m_wrapper.gameObject.SetActive(false);
                return;
            }
            self.PositionWrapper();
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "PositionWrapper")]
        public static void Blocker_PositionWrapper(UIV_MPBlocker self) =>
            Blocker_PositionWrapper(self, SingletonManager<CameraManager>.Instance.GetRectForIndex(3, 4));

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "PositionWrapper")]
        public static void Blocker_PositionWrapper(UIV_MPBlocker self, Rect a_rect) {
            self.m_wrapper.gameObject.SetActive(true);
            self.m_wrapper.anchorMin = new Vector2(a_rect.x, a_rect.y);
            self.m_wrapper.anchorMax = new Vector2(a_rect.width + a_rect.x, a_rect.height + a_rect.y);
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_MPBlocker", "HideWrapper")]
        public static void Blocker_HideWrapper(UIV_MPBlocker self) => self.m_wrapper.gameObject.SetActive(false);

        // ---------------- UIMenu_CoopDividers ----------------
        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "RegisterEventsInternal")]
        public static void Dividers_RegisterEventsInternal(UIMenu_CoopDividers self) {
            self.__base_RegisterEventsInternal();
            var players = SingletonManager<PlayerManager>.Instance;
            players.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            players.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "DeregisterEventsInternal")]
        public static void Dividers_DeregisterEventsInternal(UIMenu_CoopDividers self) {
            self.__base_DeregisterEventsInternal();
            var players = SingletonManager<PlayerManager>.Instance;
            players.OnLocalPlayerJoined.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            players.OnLocalPlayerLeft.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "OnActivateInternal")]
        public static void Dividers_OnActivateInternal(UIMenu_CoopDividers self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshDividers();
        }

        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "EVENT_OnPlayerJoined")]
        public static void Dividers_OnPlayerJoined(UIMenu_CoopDividers self, ELocalPlayerId a_playerId) => self.RefreshDividers();

        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "EVENT_OnPlayerLeft")]
        public static void Dividers_OnPlayerLeft(UIMenu_CoopDividers self, ELocalPlayerId a_playerId) => self.RefreshDividers();

        [Restores("Core.UI.Menus.CoopDividers.UIMenu_CoopDividers", "RefreshDividers")]
        public static void Dividers_RefreshDividers(UIMenu_CoopDividers self) {
            self.m_horizontalDivider.SetActive(SingletonManager<PlayerManager>.Instance.LocalPlayerIds.Count > 2);
            self.m_verticalDivider.SetActive(SingletonManager<PlayerManager>.Instance.LocalPlayerIds.Count > 1);
        }
    }
}
