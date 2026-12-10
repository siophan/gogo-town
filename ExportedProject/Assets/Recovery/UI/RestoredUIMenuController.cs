using System.Collections.Generic;
using Core.Audio;
using Core.Common;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Player;
using Core.Pooling;
using Core.UI;
using Core.UI.PlayerModules;
using Core.UISelection;
using Thunderlib.Pooling;
using UnityEngine;
using UnityEngine.InputSystem;
using UIB = Core.UI.UIBehaviour;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using MC = Core.UI.UIMenuController;

namespace GGT.Recovery.UI {
    // Core.UI.UIMenuController, translated from native code (Recovery/isil-annotated/UIMenuController.txt).
    // Base-class calls (base.CreateInternal) go straight to the restored base implementation.
    public static class RestoredUIMenuController {
        // --- simple accessors ----------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "get_HasFocus")] public static bool get_HasFocus(MC self) => self.m_focus == EState.True;
        [Restores("Core.UI.UIMenuController", "get_Layer")] public static UILayerDef get_Layer(MC self) => self.m_layer;
        [Restores("Core.UI.UIMenuController", "get_Type")] public static MC.EType get_Type(MC self) => self.m_type;
        [Restores("Core.UI.UIMenuController", "get_LayerContainer")] public static RectTransform get_LayerContainer(MC self) => self.m_layerContainer;
        [Restores("Core.UI.UIMenuController", "get_HasMouseInteraction")] public static bool get_HasMouseInteraction(MC self) => self.m_hasMouseInteraction;
        [Restores("Core.UI.UIMenuController", "get_Stack")] public static UIStack get_Stack(MC self) => self.m_stack;
        [Restores("Core.UI.UIMenuController", "get_ChildCount")] public static int get_ChildCount(MC self) => self.m_children.Count;
        [Restores("Core.UI.UIMenuController", "get_OwnerPlayerId")] public static ELocalPlayerId get_OwnerPlayerId(MC self) => self.m_stack.m_ownerId;
        [Restores("Core.UI.UIMenuController", "get_JustActivated")] public static bool get_JustActivated(MC self) => Time.frameCount < self.m_openFrame + 10;
        [Restores("Core.UI.UIMenuController", "get_CanPause")] public static bool get_CanPause(MC self) => !self.m_layer.HideOtherLayersWhenActive;

        [Restores("Core.UI.UIMenuController", "get_OwnerPlayer")]
        public static PlayerWrapper_Local get_OwnerPlayer(MC self) =>
            self.m_ownerPlayer ? self.m_ownerPlayer : PlayerManager.__bf_LocalPrimaryPlayerWrapper(PlayerManager.Instance);

        // --- creation ------------------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "OnMenuCreated")]
        public static void OnMenuCreated(MC self, UIStack stack, MC parent) {
            var players = PlayerManager.Instance;
            if (players && PlayerManager.__bf_LocalPrimaryPlayerWrapper(PlayerManager.Instance)) {
                self.m_ownerPlayer = stack.m_ownerId == ELocalPlayerId.None
                    ? PlayerManager.__bf_LocalPrimaryPlayerWrapper(PlayerManager.Instance)
                    : PlayerManager.Instance.GetLocalWrapper(stack.m_ownerId);
            } else self.m_ownerPlayer = null;
            self.m_stack = stack;
            self.Create(parent);
        }

        [Restores("Core.UI.UIMenuController", "CreateInternal")]
        public static void CreateInternal(MC self) {
            var list = new List<UIB>();
            self.gameObject.GetComponentsInChildren(true, list);
            for (int i = list.Count - 1; i >= 0; i--) {
                var child = list[i];
                if (child == self) continue;
                self.m_children.Add(child);
                child.Create(self);
            }
            RestoredUIVisualBase.CreateInternal(self);   // base.CreateInternal()
        }

        // --- input events --------------------------------------------------------------
        static PlayerInputActions.InputDelegate CancelDelegate(MC self) => self.INPUT_OnCancel;   // virtual slot 54, bound like ldvirtftn

        [Restores("Core.UI.UIMenuController", "RegisterEventsInternal")]
        public static void RegisterEventsInternal(MC self) {
            if (!self.AddCancelAction) return;
            var cancel = DWC_Input.__f_m_UI_Cancel(PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions));
            self.OwnerPlayer.m_actions.AddEventListener(cancel, CancelDelegate(self), PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores("Core.UI.UIMenuController", "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(MC self) {
            if (!self.AddCancelAction) return;
            var cancel = DWC_Input.__f_m_UI_Cancel(PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions));
            self.OwnerPlayer.m_actions.RemoveEventListener(cancel, CancelDelegate(self), PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores("Core.UI.UIMenuController", "AddListener")]
        public static void AddListener(MC controller, InputAction action, PlayerInputActions.InputDelegate callback, bool enableIfRequired) =>
            controller.OwnerPlayer.m_actions.AddEventListener(action, callback, PlayerInputActions.EEventType.PERFORMED, enableIfRequired);

        [Restores("Core.UI.UIMenuController", "RemoveListener")]
        public static void RemoveListener(MC controller, InputAction action, PlayerInputActions.InputDelegate callback, bool disableIfEmpty) =>
            controller.OwnerPlayer.m_actions.RemoveEventListener(action, callback, PlayerInputActions.EEventType.PERFORMED, disableIfEmpty);

        [Restores("Core.UI.UIMenuController", "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(MC self, InputAction.CallbackContext context) => self.TryClose();

        [Restores("Core.UI.UIMenuController", "TryClose")]
        public static bool TryClose(MC self) {
            if (self.m_focus != EState.True) return false;
            _ = UIManager.Instance ?? throw new System.NullReferenceException();
            if (self.m_layer.IsOnlyGlobal) IUIStack.ClosePrimary(self);
            else ((UIStackPlayerModule_Local)self.OwnerPlayer.UIStack).Close(self);
            var ui = UIManager.Instance;
            var over = self.m_backAudioOverride;
            var sound = over.Override ? OverrideValue<SoundData>.__f_m_value(ref over) : UIManager.Instance.m_backAudio;
            ui.PlaySound(sound);
            return true;
        }

        // --- lifecycle -----------------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "OnGameExitInternal")]
        public static void OnGameExitInternal(MC self) {
            if (!self.CallOnGameExitOnChildren) return;
            foreach (var child in self.m_children) child.OnGameExitInternal();
        }

        [Restores("Core.UI.UIMenuController", "OnOpenMenuInternal")]
        public static void OnOpenMenuInternal(MC self) {
            MC.__bf_IsOpen(self) = true;
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--) list[i].OnOpenMenuInternal();
            self.m_openFrame = Time.frameCount;
            self.Activate(true);
        }

        [Restores("Core.UI.UIMenuController", "OnCloseMenuInternal")]
        public static void OnCloseMenuInternal(MC self) {
            MC.__bf_IsOpen(self) = false;
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--) list[i].OnCloseMenuInternal();
        }

        [Restores("Core.UI.UIMenuController", "OnActivateInternal")]
        public static void OnActivateInternal(MC self, bool saveDesiredState) {
            if (saveDesiredState) self.m_desiredActiveState = EState.True;
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] is UIVisualBase visual && visual.DesiredActiveState) visual.Activate(saveDesiredState);
        }

        [Restores("Core.UI.UIMenuController", "OnDeactivateInternal")]
        public static void OnDeactivateInternal(MC self, bool saveDesiredState) {
            if (self.m_focus == EState.True) { self.m_focus = EState.False; self.OnFocusClearedInternal(); }
            if (saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] is UIVisualBase visual) visual.Deactivate(saveDesiredState);
        }

        static void RegisterAndFocus(MC self) {
            if (!self.m_eventRegistration) { self.m_eventRegistration = true; self.RegisterEventsInternal(); }
            if (self.m_stack.HasFocus(self) && (self.m_focus == EState.False || self.m_focus == EState.None)) {
                self.m_focus = EState.True;
                self.OnFocusSetInternal();
            }
        }

        [Restores("Core.UI.UIMenuController", "AlreadyActive")]
        public static void AlreadyActive(MC self, bool saveDesiredState) => RegisterAndFocus(self);

        [Restores("Core.UI.UIMenuController", "OnActivateComplete")]
        public static void OnActivateComplete(MC self) { self.m_active = TState.True; RegisterAndFocus(self); }

        // --- focus ---------------------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "SetFocus")]
        public static void SetFocus(MC self, bool focused) {
            // native: test r8b,dl — focus changes only on a real transition
            bool change = self.m_focus == EState.True ? !focused : focused && (self.m_focus == EState.False || self.m_focus == EState.None);
            if (!change) return;
            self.m_focus = focused ? EState.True : EState.False;
            if (focused) self.OnFocusSetInternal(); else self.OnFocusClearedInternal();
        }

        [Restores("Core.UI.UIMenuController", "OnFocusClearedInternal")]
        public static void OnFocusClearedInternal(MC self) => SelectionManager.Instance.ClearSelection(self.OwnerPlayerId);

        // --- per-frame -----------------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "DoUpdateInternal")]
        public static void DoUpdateInternal(MC self, float deltaTime) {
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--) {
                var child = list[i];
                if (!child || child.m_active != TState.True || child.m_parent != self) continue;
                child.DoUpdateInternal(deltaTime);
            }
        }

        [Restores("Core.UI.UIMenuController", "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(MC self, float deltaTime) {
            var list = new List<UIB>(self.m_children);
            for (int i = list.Count - 1; i >= 0; i--) {
                var child = list[i];
                if (!child || child.m_active != TState.True || child.m_parent != self) continue;
                child.DoLateUpdateInternal(deltaTime);
            }
        }

        // --- dynamic children ----------------------------------------------------------
        [Restores("Core.UI.UIMenuController", "CreateNewChild")]
        public static void CreateNewChild(MC self, UIB child, bool progressChildren) {
            bool alreadyAdded = child.m_parent == self;
            if (!alreadyAdded) { self.m_children.Add(child); child.Create(self); }
            var added = new List<UIB>();
            if (progressChildren) {
                foreach (var c in child.gameObject.GetComponentsInChildren<UIB>(true)) {
                    if (c == child) continue;
                    if (c.m_parent == self) continue;
                    self.m_children.Add(c); c.Create(self); added.Add(c);
                }
            }
            self.ActivateNewChild(child, alreadyAdded, ref added);
        }

        [Restores("Core.UI.UIMenuController", "ActivateNewChild")]
        public static void ActivateNewChild(MC self, UIB child, bool alreadyAdded, ref List<UIB> children) {
            if (!(self.m_active == TState.FalseToTrue || self.m_active == TState.True)) return;
            if (!alreadyAdded) {
                child.OnOpenMenuInternal();
                if (child is UIVisualBase visual && visual.DesiredActiveState) child.Activate(true);
            }
            foreach (var c in children) {
                c.OnOpenMenuInternal();
                if (c is UIVisualBase v && v.DesiredActiveState) c.Activate(true);
            }
        }

        static void Detach(UIB item) {
            item.Deactivate(false);
            item.OnCloseMenuInternal();
            item.ClearParent();
            if (item is UIVisualBase visual) visual.m_desiredActiveState = EState.None;
        }

        [Restores("Core.UI.UIMenuController", "ReturnChild")]
        public static void ReturnChild<T>(MC self, T component) where T : UIB {
            Detach(component);
            foreach (var c in component.gameObject.GetComponentsInChildren<UIB>(true)) {
                if (c == component) continue;
                if (!self.m_children.Contains(c)) continue;
                Detach(c);
                if (!self.m_children.Remove(c)) Log.Error(string.Format("Unable to find child {0} on {1} when removing {2}", c, self, component), null, null);
            }
            if (!self.m_children.Remove(component)) Log.Error(string.Format("Unable to find child {0} on {1}", component, self), null, null);
        }

        [Restores("Core.UI.UIMenuController", "CreatePooledChild")]
        public static T CreatePooledChild<T>(MC self, T prefab, List<T> localCache, RectTransform parent) where T : UIB {
            if (localCache.Count <= 0) return self.CreatePooledChild(prefab, (Transform)parent);
            var item = localCache[0];
            self.CreateNewChild(item, true);
            item.OnTakenFromPoolInternal();
            localCache.RemoveAt(0);
            return item;
        }

        [Restores("Core.UI.UIMenuController", "CreatePooledChild")]
        public static T CreatePooledChild<T>(MC self, T prefab, Transform parent) where T : UIB {
            var item = PoolManager.Instance.GetPoolForPrefab(prefab).Get(parent);
            self.CreateNewChild(item, true);
            return item;
        }

        [Restores("Core.UI.UIMenuController", "CreatePooledChild")]
        public static T CreatePooledChild<T>(MC self, TrackedPrefabPool<T> pool) where T : UIB {
            var item = pool.Get(PrefabPool<T>.__f_m_poolTransform(pool));
            self.CreateNewChild(item, true);
            return item;
        }

        [Restores("Core.UI.UIMenuController", "ReturnPooledChild")]
        public static void ReturnPooledChild<T>(MC self, T item, List<T> localCache) where T : UIB {
            localCache.Add(item);
            self.ReturnChild(item);
            item.OnReturnToPoolInternal();
        }

        [Restores("Core.UI.UIMenuController", "ReturnPooledChild")]
        public static void ReturnPooledChild<T>(MC self, T item, TrackedPrefabPool<T> pool) where T : UIB {
            self.ReturnChild(item);
            pool.Return(item);
        }

        [Restores("Core.UI.UIMenuController", "ReturnPooledChild")]
        public static void ReturnPooledChild<T>(MC self, T prefab, T component) where T : UIB {
            PoolManager.Instance.GetPoolForPrefab(prefab).Return(component);
            self.ReturnChild(component);
        }

        [Restores("Core.UI.UIMenuController", "ReturnPooledChild")]
        public static void ReturnPooledChild<T>(MC self, T component) where T : UIB {
            var item = (IPoolItem)component;
            item.Owner.Return(item);
            self.ReturnChild(component);
        }

        [Restores("Core.UI.UIMenuController", "ReturnAllChildren")]
        public static void ReturnAllChildren<T>(MC self, T prefab, ref List<T> list) where T : UIB {
            foreach (var item in list) self.ReturnPooledChild(prefab, item);
            list.Clear();
        }

        [Restores("Core.UI.UIMenuController", "ReturnAllChildren")]
        public static void ReturnAllChildren<T>(MC self, TrackedPrefabPool<T> pool) where T : UIB {
            var items = new List<T>(TrackedPrefabPool<T>.__f_m_trackedItems(pool));
            foreach (var item in items) { pool.Return(item); self.ReturnChild(item); }
        }
    }
}
