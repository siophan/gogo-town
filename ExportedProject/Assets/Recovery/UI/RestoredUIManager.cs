using System;
using System.Linq;
using Core.Audio;
using Core.Common;
using Core.Input.Wrapper;
using Core.Player;
using Core.States;
using Core.UI;
using Core.UI.Menus;
using UnityEngine;
using UnityEngine.UI;
using MC = Core.UI.UIMenuController;
using TState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.UI {
    // Core.UI.UIManager runtime API, translated from native code (Recovery/isil-annotated/UIManager.txt).
    // Not restored here (still on the Editor boot adapter in BootServices.UI): Awake, AddModulesInternal,
    // PostInitInternal, DoPreloadInternal, SetCanvasScale, Create/Remove/LayoutPlayerStacks, SetRectForPlayer,
    // EVENT_OnLocalPlayerJoined. Curtain (DOTween) and PlaySoundDucked wait on DOTween / AudioManager.
    public static class RestoredUIManager {
        [Restores("Core.UI.UIManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(UIManager self) {
            self.m_primaryStack.OnGameExit(false);
            foreach (var stack in self.m_playerStacks.Values) stack.OnGameExit(true);
        }

        [Restores("Core.UI.UIManager", "get_DefaultUIResolution")]
        public static Vector2 get_DefaultUIResolution(UIManager self) => self.m_defaultUIResolution;

        [Restores("Core.UI.UIManager", "SetGreyscale")]
        public static void SetGreyscale(UIManager self, Image image, ref Material originalMaterial, bool isGreyscale) {
            if (!originalMaterial) originalMaterial = image.material;
            image.material = isGreyscale ? self.m_greyscaleMaterial : originalMaterial;
        }

        [Restores("Core.UI.UIManager", "get_CanPause")]
        public static bool get_CanPause(UIManager self) {
            bool result = self.m_primaryStack != null && self.m_primaryStack.CanPause;
            foreach (var stack in self.m_playerStacks.Values) result &= stack.CanPause;
            return result;
        }

        [Restores("Core.UI.UIManager", "CanPlayerPause")]
        public static bool CanPlayerPause(UIManager self, ELocalPlayerId playerId) =>
            self.m_playerStacks.TryGetValue(playerId, out var stack) && stack.CanPause;

        [Restores("Core.UI.UIManager", "get_HasMouseInteraction")]
        public static bool get_HasMouseInteraction(UIManager self) {
            bool result = self.m_primaryStack != null && self.m_primaryStack.HasMouseInteraction;
            foreach (var stack in self.m_playerStacks.Values) result |= stack.HasMouseInteraction;
            return result;
        }

        [Restores("Core.UI.UIManager", "HideScreenshotUI")]
        public static void HideScreenshotUI(UIManager self, bool isHidden) {
            self.m_primaryStack.m_hiddenScreenshot = isHidden;
            self.m_primaryStack.UpdateHideState(true);
            foreach (var stack in self.m_playerStacks.Values) { stack.m_hiddenScreenshot = isHidden; stack.UpdateHideState(false); }
        }

        [Restores("Core.UI.UIManager", "HideDebugUI")]
        public static void HideDebugUI(UIManager self, bool isHidden) {
            self.m_primaryStack.m_hiddenDebug = isHidden;
            self.m_primaryStack.UpdateHideState(true);
            foreach (var stack in self.m_playerStacks.Values) { stack.m_hiddenDebug = isHidden; stack.UpdateHideState(false); }
        }

        [Restores("Core.UI.UIManager", "HideDebugUIToggle")]
        public static void HideDebugUIToggle(UIManager self) {
            bool hidden = !self.m_primaryStack.m_hiddenDebug;
            self.m_primaryStack.m_hiddenDebug = hidden;
            self.m_primaryStack.UpdateHideState(true);
            foreach (var stack in self.m_playerStacks.Values) { stack.m_hiddenDebug = hidden; stack.UpdateHideState(false); }
        }

        [Restores("Core.UI.UIManager", "HideDebugToggleCoopIndicator")]
        public static void HideDebugToggleCoopIndicator(UIManager self) => self.m_hideCoopIndicator = !self.m_hideCoopIndicator;

        [Restores("Core.UI.UIManager", "DisposeOnQuitInternal")]
        public static void DisposeOnQuitInternal(UIManager self) {
            if (self.m_primaryStack != null) self.m_primaryStack.Dispose();
            if (self.m_playerStacks == null) return;
            foreach (var pair in self.m_playerStacks) pair.Value?.Dispose();
        }

        // --- audio -----------------------------------------------------------------------
        static SoundData OrElse(OverrideValue<SoundData> value, SoundData fallback) =>
            value.Override ? OverrideValue<SoundData>.__f_m_value(ref value) : fallback;

        [Restores("Core.UI.UIManager", "GetHoverAudio")]
        public static SoundData GetHoverAudio(UIManager self, OverrideValue<SoundData> value) => OrElse(value, self.m_hoverAudio);

        [Restores("Core.UI.UIManager", "GetSubmitAudio")]
        public static SoundData GetSubmitAudio(UIManager self, OverrideValue<SoundData> value) => OrElse(value, self.m_submitAudio);

        [Restores("Core.UI.UIManager", "GetBackAudio")]
        public static SoundData GetBackAudio(UIManager self, OverrideValue<SoundData> value) => OrElse(value, self.m_backAudio);

        [Restores("Core.UI.UIManager", "PlaySound")]
        public static void PlaySound(UIManager self, SoundData audio) { if (audio) AudioManager.Instance.PlaySoundUI(audio, 0f); }

        [Restores("Core.UI.UIManager", "PlaySound")]
        public static void PlaySound(UIManager self, SoundData audio, float pitchMod) { if (audio) AudioManager.Instance.PlaySoundUI(audio, pitchMod); }

        // --- per-frame -------------------------------------------------------------------
        [Restores("Core.UI.UIManager", "Update")]
        public static void Update(UIManager self) {
            float deltaTime = Time.unscaledDeltaTime;
            if (self.m_primaryStack != null) self.m_primaryStack.DoUpdate(deltaTime);
            foreach (var stack in self.m_playerStacks.Values) stack.DoUpdate(deltaTime);
        }

        [Restores("Core.UI.UIManager", "LateUpdate")]
        public static void LateUpdate(UIManager self) {
            float deltaTime = Time.unscaledDeltaTime;
            if (self.m_primaryStack != null) self.m_primaryStack.DoLateUpdate(deltaTime);
            foreach (var stack in self.m_playerStacks.Values) stack.DoLateUpdate(deltaTime);
        }

        [Restores("Core.UI.UIManager", "CloseMenusForCinematic")]
        public static void CloseMenusForCinematic(UIManager self) {
            if (self.m_primaryStack != null) self.m_primaryStack.CloseMenusForCinematic();
            foreach (var stack in self.m_playerStacks.Values) stack.CloseMenusForCinematic();
        }

        [Restores("Core.UI.UIManager", "OnStateChange")]
        public static void OnStateChange(UIManager self, IState newState) {
            if (self.m_primaryStack != null) self.m_primaryStack.OnStateChange(newState);
            foreach (var stack in self.m_playerStacks.Values) stack.OnStateChange(newState);
        }

        // --- queries ---------------------------------------------------------------------
        [Restores("Core.UI.UIManager", "IsPlayerOwnedMenu")]
        public static bool IsPlayerOwnedMenu(UIManager self, Type type) =>
            self.m_registry.GetMenu(type).m_layer.Targets.Contains(UILayerDef.ETarget.Player);

        [Restores("Core.UI.UIManager", "IsGlobalMenu")]
        public static bool IsGlobalMenu<T>(UIManager self, T menu, bool onlyGlobal) where T : MC =>
            onlyGlobal ? menu.m_layer.IsOnlyGlobal : menu.m_layer.Targets.Contains(UILayerDef.ETarget.Global);

        [Restores("Core.UI.UIManager", "IsGlobalMenu")]
        public static bool IsGlobalMenu(UIManager self, Type type, bool onlyGlobal) {
            var layer = self.m_registry.GetMenu(type).m_layer;
            return onlyGlobal ? layer.IsOnlyGlobal : layer.Targets.Contains(UILayerDef.ETarget.Global);
        }

        [Restores("Core.UI.UIManager", "GetStackForPlayer")]
        public static UIStack GetStackForPlayer(UIManager self, int actorId) {
            if (actorId != -1 && PlayerManager.Instance.TryGetActorIdToLocalWrapper(actorId, out var wrapper))
                return self.GetStackForPlayer(PlayerWrapper_Local.__bf_LocalId(wrapper));
            return self.GetStackForPlayer((ELocalPlayerId)(-1));
        }

        [Restores("Core.UI.UIManager", "GetStackForPlayer")]
        public static UIStack GetStackForPlayer(UIManager self, ELocalPlayerId playerId) {
            if ((int)playerId == -1) return self.m_primaryStack;
            if (playerId == 0 && self.m_playerStacks.Count == 0) return self.m_primaryStack;
            if (self.m_playerStacks.TryGetValue(playerId, out var stack)) return stack;
            throw new Exception(string.Format("No UIStack registered for player {0}", playerId));
        }

        [Restores("Core.UI.UIManager", "CloseTopInstance")]
        public static void CloseTopInstance<T>(UIManager self, int actorId) where T : MC => self.GetStackForPlayer(actorId).CloseTopInstance<T>();

        [Restores("Core.UI.UIManager", "CloseTopInstance")]
        public static void CloseTopInstance<T>(UIManager self, ELocalPlayerId playerId) where T : MC => self.GetStackForPlayer(playerId).CloseTopInstance<T>();

        [Restores("Core.UI.UIManager", "GetTopInstance")]
        public static T GetTopInstance<T>(UIManager self, int actorId) where T : MC => self.GetStackForPlayer(actorId).GetTopInstance<T>();

        [Restores("Core.UI.UIManager", "GetTopInstance")]
        public static T GetTopInstance<T>(UIManager self, ELocalPlayerId playerId) where T : MC => self.GetStackForPlayer(playerId).GetTopInstance<T>();

        // --- open / close ----------------------------------------------------------------
        [Restores("Core.UI.UIManager", "OpenForAll")]
        public static void OpenForAll<T>(UIManager self, bool checkUnique) where T : MC {
            foreach (var stack in self.m_playerStacks.Values) {
                if (checkUnique && stack.IsMenuActive(typeof(T), true)) continue;
                stack.Open<T>(null);
            }
        }

        static MC OpenOn(UIStack stack, Type menuType, MC.Delegate initDelegate) {
            var menu = stack.GetOrCreateMenu(menuType);
            initDelegate?.Invoke(menu);
            stack.GetLayer(menu.m_layer).AddToLayer(menu);
            stack.RecalculateVisibility();
            return menu;
        }

        [Restores("Core.UI.UIManager", "Open")]
        public static T Open<T>(UIManager self, MC.Delegate initDelegate, int actorId) where T : MC =>
            (T)OpenOn(self.GetStackForPlayer(actorId), typeof(T), initDelegate);

        [Restores("Core.UI.UIManager", "Open")]
        public static T Open<T>(UIManager self, MC.Delegate initDelegate, ELocalPlayerId playerId) where T : MC =>
            (T)OpenOn(self.GetStackForPlayer(playerId), typeof(T), initDelegate);

        [Restores("Core.UI.UIManager", "Open")]
        public static MC Open(UIManager self, Type menuType, MC.Delegate initDelegate, int actorId) =>
            OpenOn(self.GetStackForPlayer(actorId), menuType, initDelegate);

        [Restores("Core.UI.UIManager", "Open")]
        public static MC Open(UIManager self, Type menuType, MC.Delegate initDelegate, ELocalPlayerId playerId) =>
            OpenOn(self.GetStackForPlayer(playerId), menuType, initDelegate);

        [Restores("Core.UI.UIManager", "Close")]
        public static void Close(UIManager self, MC menu) {
            var stack = menu.Stack;
            stack.CloseMenuInternal(stack.GetLayer(menu.m_layer), menu);
            stack.RecalculateVisibility();
            stack.m_closedThisFrame = true;
        }

        [Restores("Core.UI.UIManager", "CloseForAll")]
        public static void CloseForAll<T>(UIManager self) where T : MC {
            foreach (var stack in self.m_playerStacks.Values) stack.CloseTopInstance(typeof(T));
        }

        [Restores("Core.UI.UIManager", "IsOpen")]
        public static bool IsOpen(UIManager self, Type menuType, int bindTarget) {
            foreach (var pair in self.m_playerStacks) {
                var menu = pair.Value.GetTopInstance(menuType);   // inlined in native
                if (!menu) continue;
                var active = menu.m_active;
                if (active != TState.FalseToTrue && active != TState.TrueToFalse && active != TState.True) continue;
                return !(menu is UIMenu_ActorBind bind) || UIMenu_ActorBind.__bf_BindTarget(bind) == bindTarget;
            }
            return false;
        }

        [Restores("Core.UI.UIManager", "HasActiveBoundMenu")]
        public static bool HasActiveBoundMenu<T>(UIManager self, ELocalPlayerId playerId, int actorId) where T : MC {
            MC menu = self.GetStackForPlayer(playerId).GetTopInstance<T>();
            if (menu && menu is UIMenu_ActorBind bind && (menu.m_active == TState.FalseToTrue || menu.m_active == TState.True))
                return UIMenu_ActorBind.__bf_BindTarget(bind) == actorId;
            return false;
        }
    }
}
