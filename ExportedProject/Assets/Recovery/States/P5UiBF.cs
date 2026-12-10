using System;
using System.Collections.Generic;
using Core.Networking;
using Core.Networking.Messages;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Phone;
using Core.UI.PlayerModules;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part F): the UI stack module of a remote (network) player, as run on the host.
    // The host only tracks which menus the remote player has open and forwards open / close messages.
    // Translated from the native ISIL.
    public static class P5UiBF {
        // ---------------- Core.UI.PlayerModules.UIStackPlayerModule_Remote ----------------

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", ".ctor")]
        public static void Remote_Ctor(UIStackPlayerModule_Remote self) {
            self.m_requestedMenus = new List<Type>();
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "OnCreated")]
        public static void Remote_OnCreated(UIStackPlayerModule_Remote self) {
            NetworkMessage.ListenOnServer<NetworkMessage_CloseMenuRequest>(NetworkMessage.MessageType.UI_CLOSEMENU_REQUEST,
                new Action<IConnection, NetworkMessage_CloseMenuRequest>(self.EVENT_OnCloseMenuRequest));
            NetworkMessage.ListenOnServer<NetworkMessage_OpenMenu>(NetworkMessage.MessageType.UI_OPENMENU_REJECT,
                new Action<IConnection, NetworkMessage_OpenMenu>(self.EVENT_OnOpenMenuReject));
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "OnDisposed")]
        public static void Remote_OnDisposed(UIStackPlayerModule_Remote self, bool a_isQuitting) {
            NetworkMessage.StopListeningOnServer<NetworkMessage_CloseMenuRequest>(NetworkMessage.MessageType.UI_CLOSEMENU_REQUEST,
                new Action<IConnection, NetworkMessage_CloseMenuRequest>(self.EVENT_OnCloseMenuRequest));
            NetworkMessage.StopListeningOnServer<NetworkMessage_OpenMenu>(NetworkMessage.MessageType.UI_OPENMENU_REJECT,
                new Action<IConnection, NetworkMessage_OpenMenu>(self.EVENT_OnOpenMenuReject));
        }

        // Host only: tells the remote player to close the menu, pops its action map and forgets the request.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "CloseTopInstance")]
        public static void Remote_CloseTopInstance(UIStackPlayerModule_Remote self, Type a_type, bool a_isGlobal) {
            if (!NetworkState.IsHostMachine) return;
            UIMenuController menu;
            int menuId = UIManager.Instance.m_registry.GetMenuId(a_type, out menu);
            NetworkMessage_CloseMenu message = new NetworkMessage_CloseMenu();
            message.SourcePlayerId = self.Source.ActorId;
            message.Value = menuId;
            INetworkMessage.Send(self.Source.ActorId, NetworkMessage.MessageType.UI_CLOSEMENU, message, false);
            ActionMapMenu.IActionMapMenu mapMenu = menu as ActionMapMenu.IActionMapMenu;
            if (mapMenu != null) ActionMapMenu.IActionMapMenu.PopMap(self.Source.ActorId, mapMenu);
            self.m_requestedMenus.Remove(a_type);
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "CloseTopInstanceNoNetwork")]
        public static void Remote_CloseTopInstanceNoNetwork(UIStackPlayerModule_Remote self, Type a_type, bool a_isGlobal) {
            if (!NetworkState.IsHostMachine) return;
            UIMenuController menu;
            UIManager.Instance.m_registry.GetMenuId(a_type, out menu);
            ActionMapMenu.IActionMapMenu mapMenu = menu as ActionMapMenu.IActionMapMenu;
            if (mapMenu != null) ActionMapMenu.IActionMapMenu.PopMap(self.Source.ActorId, mapMenu);
            self.m_requestedMenus.Remove(a_type);
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "IsMenuActive")]
        public static bool Remote_IsMenuActive(UIStackPlayerModule_Remote self, Type a_type, bool a_isGlobal, bool a_checkTransitioning) {
            return self.m_requestedMenus.Contains(a_type);
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "IsMenuActive")]
        public static bool Remote_IsMenuActiveBind(UIStackPlayerModule_Remote self, Type a_type, int a_bindId, bool a_isGlobal, bool a_checkTransitioning) {
            return self.m_requestedMenus.Contains(a_type);
        }

        // Host only: tells the remote player to open the menu (no bind target), pushes the action maps
        // (the phone's map first for phone apps) and remembers the request.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "Open")]
        public static void Remote_Open(UIStackPlayerModule_Remote self, Type a_type, bool a_isGlobal) {
            if (!NetworkState.IsHostMachine) return;
            UIMenuController menu;
            int menuId = UIManager.Instance.m_registry.GetMenuId(a_type, out menu);
            NetworkMessage_OpenMenu message = new NetworkMessage_OpenMenu();
            message.PlayerId = self.Source.ActorId;
            message.MenuId = menuId;
            message.BindId = -1;
            INetworkMessage.Send(self.Source.ActorId, NetworkMessage.MessageType.UI_OPENMENU, message, false);
            if (a_type.InheritsFrom(typeof(UIMenu_PhoneApp))) {
                ActionMapMenu.IActionMapMenu.PushMap(self.Source.ActorId, UIManager.Instance.m_registry.GetMenu<UIMenu_Phone>());
            }
            ActionMapMenu.IActionMapMenu mapMenu = menu as ActionMapMenu.IActionMapMenu;
            if (mapMenu != null) ActionMapMenu.IActionMapMenu.PushMap(self.Source.ActorId, mapMenu);
            self.m_requestedMenus.Add(a_type);
        }

        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "OpenAndBind")]
        public static void Remote_OpenAndBind(UIStackPlayerModule_Remote self, Type a_type, bool a_isGlobal, int a_bindTarget) {
            if (!NetworkState.IsHostMachine) return;
            UIMenuController menu;
            int menuId = UIManager.Instance.m_registry.GetMenuId(a_type, out menu);
            NetworkMessage_OpenMenu message = new NetworkMessage_OpenMenu();
            message.PlayerId = self.Source.ActorId;
            message.MenuId = menuId;
            message.BindId = a_bindTarget;
            INetworkMessage.Send(self.Source.ActorId, NetworkMessage.MessageType.UI_OPENMENU, message, false);
            if (a_type.InheritsFrom(typeof(UIMenu_PhoneApp))) {
                ActionMapMenu.IActionMapMenu.PushMap(self.Source.ActorId, UIManager.Instance.m_registry.GetMenu<UIMenu_Phone>());
            }
            ActionMapMenu.IActionMapMenu mapMenu = menu as ActionMapMenu.IActionMapMenu;
            if (mapMenu != null) ActionMapMenu.IActionMapMenu.PushMap(self.Source.ActorId, mapMenu);
            self.m_requestedMenus.Add(a_type);
        }

        // Closes (newest first) every requested menu whose layer has CloseOnCinematic.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "CloseForCinematic")]
        public static void Remote_CloseForCinematic(UIStackPlayerModule_Remote self) {
            for (int i = self.m_requestedMenus.Count - 1; i >= 0; i--) {
                Type type = self.m_requestedMenus[i];
                if (UIManager.Instance.m_registry.GetMenu(type).m_layer.CloseOnCinematic) {
                    self.CloseTopInstance(type, false);
                }
            }
        }

        // The remote player asked to close one of its menus.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "EVENT_OnCloseMenuRequest")]
        public static void Remote_EVENT_OnCloseMenuRequest(UIStackPlayerModule_Remote self, IConnection a_connection, NetworkMessage_CloseMenuRequest a_obj) {
            Type menu = null;
            if (a_obj.SourcePlayerId != self.Source.ActorId) return;
            if (!UIManager.Instance.m_registry.TryGetMenuFromId(a_obj.Value, out menu)) return;
            self.CloseTopInstance(menu, false);
        }

        // The remote player could not open the menu: undo the bookkeeping without answering.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "EVENT_OnOpenMenuReject")]
        public static void Remote_EVENT_OnOpenMenuReject(UIStackPlayerModule_Remote self, IConnection a_connection, NetworkMessage_OpenMenu a_obj) {
            Type menu = null;
            if (a_obj.PlayerId != self.Source.ActorId) return;
            if (!UIManager.Instance.m_registry.TryGetMenuFromId(a_obj.MenuId, out menu)) return;
            self.CloseTopInstanceNoNetwork(menu, false);
            // approx: inlined TypeExtensions.InheritsFrom (IsAssignableFrom / base type walk / interface scan)
            if (menu.InheritsFrom(typeof(UIMenu_PhoneApp))) {
                ActionMapMenu.IActionMapMenu.PopMap(self.Source.ActorId, UIManager.Instance.m_registry.GetMenu<UIMenu_Phone>());
            }
        }
    }
}
