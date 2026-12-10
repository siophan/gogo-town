using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Input.Wrapper;
using Core.Networking;
using Core.Networking.Messages;
using Core.UI;
using Core.UI.Interaction;
using Core.UI.PlayerModules;
using Core.UI.Prompts;
using Core.UISelection;
using Core.Utils;
using Core.Widgets;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part A): UIStackPlayerModule_Local network hooks, the HUD interaction progress items
    // (UIV_Interactions / UIV_InteractionItem) and small leaves of Core.UI / Core.UISelection / Core.Widgets.
    // Translated from the native ISIL / Ghidra pseudocode.
    public static class P5UiBA {
        // ---------------- Core.UI.PlayerModules.UIStackPlayerModule_Local ----------------

        // NetworkState.OnNetworkStateChanged.AddListener(EVENT_OnNetworkStateChanged);
        // SetNetworkListen(NetworkState.IsOnlineCoopClient);
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "OnCreated")]
        public static void StackLocal_OnCreated(UIStackPlayerModule_Local self) {
            NetworkState.OnNetworkStateChanged.AddListener(
                new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(self.EVENT_OnNetworkStateChanged));
            self.SetNetworkListen(NetworkState.IsOnlineCoopClient);
        }

        // old == 0 && new == 2 -> listen; old == 2 && new == 0 -> stop listening.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "EVENT_OnNetworkStateChanged")]
        public static void StackLocal_EVENT_OnNetworkStateChanged(UIStackPlayerModule_Local self,
            NetworkState.ENetworkState a_oldState, NetworkState.ENetworkState a_newState) {
            if ((int)a_oldState == 0) {
                if ((int)a_newState == 2) self.SetNetworkListen(true);
            } else if ((int)a_oldState == 2 && (int)a_newState == 0) {
                self.SetNetworkListen(false);
            }
        }

        // Native inlines CallbackBase.RemoveListener (m_listeners?.Remove(listener)); a_isQuitting is not read.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "OnDisposed")]
        public static void StackLocal_OnDisposed(UIStackPlayerModule_Local self, bool a_isQuitting) {
            Callback<NetworkState.ENetworkState, NetworkState.ENetworkState> cb = NetworkState.OnNetworkStateChanged;
            var listener = new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(self.EVENT_OnNetworkStateChanged);
            List<Action<NetworkState.ENetworkState, NetworkState.ENetworkState>> listeners =
                CallbackBase<Action<NetworkState.ENetworkState, NetworkState.ENetworkState>>.__f_m_listeners(cb);
            if (listeners != null) listeners.Remove(listener);
            self.SetNetworkListen(false);
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "SetNetworkListen")]
        public static void StackLocal_SetNetworkListen(UIStackPlayerModule_Local self, bool a_listen) {
            if (self.m_isNetworkListening == a_listen) return;
            self.m_isNetworkListening = a_listen;
            if (!a_listen) {
                NetworkMessage.StopListeningOnClient<NetworkMessage_OpenMenu>(NetworkMessage.MessageType.UI_OPENMENU,
                    new Action<NetworkMessage_OpenMenu>(self.EVENT_OnOpenMenu));
                NetworkMessage.StopListeningOnClient<NetworkMessage_CloseMenu>(NetworkMessage.MessageType.UI_CLOSEMENU,
                    new Action<NetworkMessage_CloseMenu>(self.EVENT_OnCloseMenu));
                return;
            }
            NetworkMessage.ListenOnClient<NetworkMessage_OpenMenu>(NetworkMessage.MessageType.UI_OPENMENU,
                new Action<NetworkMessage_OpenMenu>(self.EVENT_OnOpenMenu));
            NetworkMessage.ListenOnClient<NetworkMessage_CloseMenu>(NetworkMessage.MessageType.UI_CLOSEMENU,
                new Action<NetworkMessage_CloseMenu>(self.EVENT_OnCloseMenu));
        }

        // Host told this client to open a menu: ignore messages for other players and unknown menu ids; while the
        // pause menu is open the request is bounced back (UI_OPENMENU_REJECT).
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "EVENT_OnOpenMenu")]
        public static void StackLocal_EVENT_OnOpenMenu(UIStackPlayerModule_Local self, NetworkMessage_OpenMenu a_obj) {
            Type menuType = null;
            if (a_obj.PlayerId != self.Source.ActorId) return;
            if (!UIManager.Instance.m_registry.TryGetMenuFromId(a_obj.MenuId, out menuType)) return;
            if (IUIStack.IsPauseMenuOpen(self.Source.ActorId)) {
                INetworkMessage.SendToServer(NetworkMessage.MessageType.UI_OPENMENU_REJECT, a_obj, false, -1);
                return;
            }
            if (a_obj.BindId > 0) self.OpenAndBind(menuType, false, a_obj.BindId);
            else self.Open(menuType, false);
        }

        // The ShouldInformHost getter is called last and its result discarded, as in native.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "EVENT_OnCloseMenu")]
        public static void StackLocal_EVENT_OnCloseMenu(UIStackPlayerModule_Local self, NetworkMessage_CloseMenu a_obj) {
            Type menuType = null;
            if (a_obj.SourcePlayerId != self.Source.ActorId) return;
            if (!UIManager.Instance.m_registry.TryGetMenuFromId(a_obj.Value, out menuType)) return;
            self.GetStack(false).CloseTopInstance(menuType);
            _ = self.ShouldInformHost;
        }

        // ---------------- Core.UI.Interaction.UIV_Interactions ----------------

        [Restores("Core.UI.Interaction.UIV_Interactions", ".ctor")]
        public static void Interactions_Ctor(UIV_Interactions self) {
            self.m_activeItems = new Dictionary<(int, int), UIV_InteractionItem>();
        }

        [Restores("Core.UI.Interaction.UIV_Interactions", "CreateInternal")]
        public static void Interactions_CreateInternal(UIV_Interactions self) {
            self.__base_CreateInternal();
        }

        [Restores("Core.UI.Interaction.UIV_Interactions", "HandleOnInteractionBegin")]
        public static void Interactions_HandleOnInteractionBegin(UIV_Interactions self, int a_agent, int a_target) {
            UIMenuController parent = self.m_parent;
            UIV_InteractionItem prefab = self.m_interactionItemPrefab;
            Transform root = self.transform;
            UIV_InteractionItem item = parent.CreatePooledChild<UIV_InteractionItem>(prefab, root);
            item.Bind(a_target);
            self.m_activeItems.Add((a_agent, a_target), item);
        }

        // Native inlines UIV_InteractionItem.SetProgress (m_progress.m_fillImage.fillAmount = a_progress).
        [Restores("Core.UI.Interaction.UIV_Interactions", "HandleOnInteractionTick")]
        public static void Interactions_HandleOnInteractionTick(UIV_Interactions self, int a_agent, int a_target, float a_progress) {
            if (self.m_activeItems.TryGetValue((a_agent, a_target), out UIV_InteractionItem item))
                item.m_progress.m_fillImage.fillAmount = a_progress;
        }

        [Restores("Core.UI.Interaction.UIV_Interactions", "HandleOnInteractionEnd")]
        public static void Interactions_HandleOnInteractionEnd(UIV_Interactions self, int a_agent, int a_target) {
            if (self.m_activeItems.TryGetValue((a_agent, a_target), out UIV_InteractionItem item)) {
                self.m_parent.ReturnPooledChild<UIV_InteractionItem>(self.m_interactionItemPrefab, item);
                self.m_activeItems.Remove((a_agent, a_target));
            }
        }

        // ---------------- Core.UI.Interaction.UIV_InteractionItem ----------------

        // m_worldPositionAttach = bound actor's world position (LevelPosition.WorldPosition, inlined: Raw when the
        // local offset rotation is 0, else Rotated) + Vector3.one * 0.5f. The TryGet result is not checked.
        [Restores("Core.UI.Interaction.UIV_InteractionItem", "AddBinds")]
        public static void InteractionItem_AddBinds(UIV_InteractionItem self) {
            PositionModule.Component positionC = default;
            PositionModule.Component.Components.TryGet(self.BindTarget, out positionC);
            ref PositionModule.Component.LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
            Vector3 pos = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? lp.RawWorldPosition
                : lp.RotatedWorldPosition;
            self.m_worldPositionAttach = pos + Vector3.one * 0.5f;
        }

        [Restores("Core.UI.Interaction.UIV_InteractionItem", "DoLateUpdateInternal")]
        public static void InteractionItem_DoLateUpdateInternal(UIV_InteractionItem self, float a_deltaTime) {
            Vector2 screen = default;
            self.TryGetWorldToScreenPoint(self.m_worldPositionAttach, out screen);
            self.transform.position = new Vector3(screen.x, screen.y, 0f);
        }

        [Restores("Core.UI.Interaction.UIV_InteractionItem", "SetProgress")]
        public static void InteractionItem_SetProgress(UIV_InteractionItem self, float a_progress) {
            self.m_progress.m_fillImage.fillAmount = a_progress;
        }

        // ---------------- Core.UI.Prompts.UIPromptModule ----------------

        // Field initialiser: Name = "Prompt".
        [Restores("Core.UI.Prompts.UIPromptModule", ".ctor")]
        public static void PromptModule_Ctor(UIPromptModule self) {
            self.Name = "Prompt";
        }

        // ---------------- Core.Widgets.GameData_WidgetData ----------------

        [Restores("Core.Widgets.GameData_WidgetData", "UnlockWidget")]
        public static void WidgetData_UnlockWidget(GameData_WidgetData self, WidgetHUDDef a_widget) {
            GameData_WidgetData.__f_m_widgetsFromStories(self).Add(a_widget);
            self.RecalculateAvailableWidgets();
        }

        // ---------------- Core.UISelection ----------------

        // Native inlines the UIComponentBase field initialisers (both bytes at +0x48 set to 1).
        [Restores("Core.UISelection.SelectableGroup", ".ctor")]
        public static void SelectableGroup_Ctor(SelectableGroup self) {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        [Restores("Core.UISelection.UIC_SelectionGroup", ".ctor")]
        public static void UIC_SelectionGroup_Ctor(UIC_SelectionGroup self) {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }
    }
}
