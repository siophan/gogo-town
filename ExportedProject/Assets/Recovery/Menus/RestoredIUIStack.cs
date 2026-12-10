using System;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.UI;
using Core.UI.Menus.Pause;
using Core.UI.PlayerModules;

namespace GGT.Recovery.Menus {
    // Core.UI.PlayerModules.IUIStack: the default interface methods and the static helpers every menu
    // uses to open and close itself, translated from native code (Recovery/isil-annotated/IUIStack.txt).
    // "Primary" helpers go to UIManager's shared stack and only accept global menus; the player-id
    // helpers go to that player's wrapper stack.
    public static class RestoredIUIStack {
        static UIManager UI => SingletonManager<UIManager>.Instance;

        // ---- default interface methods: forward to the Type overloads -----------------------------

        [Restores("Core.UI.PlayerModules.IUIStack", "CloseTopInstance")]
        public static void CloseTopInstance<T>(IUIStack self, bool a_isGlobal) where T : UIMenuController =>
            self.CloseTopInstance(typeof(T), a_isGlobal);

        [Restores("Core.UI.PlayerModules.IUIStack", "IsMenuActive")]
        public static bool IsMenuActive<T>(IUIStack self, bool a_isGlobal, bool a_checkTransitioning) where T : UIMenuController =>
            self.IsMenuActive(typeof(T), a_isGlobal, a_checkTransitioning);

        [Restores("Core.UI.PlayerModules.IUIStack", "IsMenuActive")]
        public static bool IsMenuActive<T>(IUIStack self, int a_bindId, bool a_isGlobal, bool a_checkTransitioning) where T : UIMenuController =>
            self.IsMenuActive(typeof(T), a_bindId, a_isGlobal, a_checkTransitioning);

        [Restores("Core.UI.PlayerModules.IUIStack", "Open")]
        public static void Open<T>(IUIStack self, bool a_isGlobal) where T : UIMenuController =>
            self.Open(typeof(T), a_isGlobal);

        // ---- primary (shared) stack ---------------------------------------------------------------

        static void RequireGlobal(Type type) {
            if (!UI.IsGlobalMenu(type, true)) throw new Exception(string.Format("{0} is not a Global-only menu", type));
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "ClosePrimary")]
        public static void ClosePrimary<T>() where T : UIMenuController {
            RequireGlobal(typeof(T));
            UI.m_primaryStack.CloseTopInstance<T>();
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "ClosePrimary")]
        public static void ClosePrimary<T>(T a_menu) where T : UIMenuController {
            if (!a_menu.m_layer.IsOnlyGlobal) throw new Exception(string.Format("{0} is not a Global-only menu", typeof(T)));
            var stack = UI.m_primaryStack;
            stack.CloseMenuInternal(stack.GetLayer(a_menu.m_layer), a_menu);
            stack.RecalculateVisibility();
            stack.m_closedThisFrame = true;
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "OpenPrimary")]
        public static T OpenPrimary<T>(UIMenuController.Delegate a_initDelegate) where T : UIMenuController {
            RequireGlobal(typeof(T));
            return UI.m_primaryStack.Open<T>(a_initDelegate);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsPrimaryActive")]
        public static bool IsPrimaryActive<T>(bool a_checkTransitioning) where T : UIMenuController {
            RequireGlobal(typeof(T));
            return UI.m_primaryStack.IsMenuActive(typeof(T), a_checkTransitioning);
        }

        // ---- per-player stacks --------------------------------------------------------------------

        static IUIStack StackFor(int a_playerId) => SingletonManager<PlayerManager>.Instance.GetWrapper(a_playerId).UIStack;

        [Restores("Core.UI.PlayerModules.IUIStack", "Open")]
        public static void Open(Type a_type, int a_playerId, bool a_isGlobal) {
            if (a_playerId == -1) throw new Exception("Open should never be called with a player id of -1");
            StackFor(a_playerId).Open(a_type, a_isGlobal);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "OpenAndBind")]
        public static void OpenAndBind(Type a_type, int a_playerId, int a_bindTarget) {
            bool isGlobal = !UI.IsPlayerOwnedMenu(a_type);
            if (a_playerId == -1) throw new Exception("Open should never be called with a player id of -1");
            StackFor(a_playerId).OpenAndBind(a_type, isGlobal, a_bindTarget);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "OpenAndBind")]
        public static void OpenAndBind(Type a_type, int a_playerId, bool a_isGlobal, int a_bindTarget) {
            if (a_playerId == -1) throw new Exception("Open should never be called with a player id of -1");
            StackFor(a_playerId).OpenAndBind(a_type, a_isGlobal, a_bindTarget);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsPauseMenuOpen")]
        public static bool IsPauseMenuOpen(int a_playerId) {
            var wrapper = SingletonManager<PlayerManager>.Instance.GetWrapper(a_playerId);
            if (wrapper.UIStack.IsMenuActive(typeof(UIMenu_Pause), !UI.IsPlayerOwnedMenu(typeof(UIMenu_Pause)), true)) return true;
            return wrapper.UIStack.IsMenuActive(typeof(UIMenu_PauseMP), !UI.IsPlayerOwnedMenu(typeof(UIMenu_PauseMP)), true);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "Close")]
        public static void Close(Type a_type, int a_playerId) => IUIStack.Close(a_type, a_playerId, !UI.IsPlayerOwnedMenu(a_type));

        // Players that are not (or no longer) registered are ignored.
        [Restores("Core.UI.PlayerModules.IUIStack", "Close")]
        public static void Close(Type a_type, int a_playerId, bool a_isGlobal) {
            if (a_playerId == -1) throw new Exception("Close should never be called with a player id of -1");
            if (!SingletonManager<PlayerManager>.Instance.m_players.TryGetValue(a_playerId, out var wrapper)) return;
            wrapper.UIStack.CloseTopInstance(a_type, a_isGlobal);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsActive")]
        public static bool IsActive(Type a_type, int a_playerId, bool a_checkTransitioning) {
            bool isGlobal = !UI.IsPlayerOwnedMenu(a_type);
            if (a_playerId == -1) throw new Exception("IsActive should never be called with a player id of -1");
            return StackFor(a_playerId).IsMenuActive(a_type, isGlobal, a_checkTransitioning);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsActive")]
        public static bool IsActive(Type a_type, int a_playerId, int a_bindId, bool a_checkTransitioning) {
            bool isGlobal = !UI.IsPlayerOwnedMenu(a_type);
            if (a_playerId == -1) throw new Exception("IsActive should never be called with a player id of -1");
            return StackFor(a_playerId).IsMenuActive(a_type, a_bindId, isGlobal, a_checkTransitioning);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsActive")]
        public static bool IsActive(Type a_type, int a_playerId, bool a_isGlobal, bool a_checkTransitioning) {
            if (a_playerId == -1) throw new Exception("IsActive should never be called with a player id of -1");
            return StackFor(a_playerId).IsMenuActive(a_type, a_isGlobal, a_checkTransitioning);
        }

        [Restores("Core.UI.PlayerModules.IUIStack", "IsActive")]
        public static bool IsActive(Type a_type, int a_playerId, int a_bindId, bool a_isGlobal, bool a_checkTransitioning) {
            if (a_playerId == -1) throw new Exception("IsActive should never be called with a player id of -1");
            return StackFor(a_playerId).IsMenuActive(a_type, a_bindId, a_isGlobal, a_checkTransitioning);
        }
    }
}
