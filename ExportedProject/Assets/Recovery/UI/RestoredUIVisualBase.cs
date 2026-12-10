using System;
using Core.UI;
using Core.UI.Transitions;
using UnityEngine;
using Core.Utils;
using Core.Tools.Extensions;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.UI {
    // Core.UI.UIVisualBase, translated from native code (Recovery/isil-annotated/UIVisualBase.txt).
    public static class RestoredUIVisualBase {
        [Restores("Core.UI.UIVisualBase", "get_Alpha")]
        public static float get_Alpha(UIVisualBase self) {
            var group = self.GetComponent<CanvasGroup>();
            return group ? group.alpha : 1f;
        }

        [Restores("Core.UI.UIVisualBase", "set_Alpha")]
        public static void set_Alpha(UIVisualBase self, float value) {
            var group = self.GetComponent<CanvasGroup>();
            if (group) group.alpha = value;
        }

        [Restores("Core.UI.UIVisualBase", "get_Group")]
        public static CanvasGroup get_Group(UIVisualBase self) {
            if (!self.m_canvasGroup) self.m_canvasGroup = self.GetComponent<CanvasGroup>();
            return self.m_canvasGroup;
        }

        [Restores("Core.UI.UIVisualBase", "get_ControlVisibilityFromCanvas")]
        public static bool get_ControlVisibilityFromCanvas(UIVisualBase self) => UIVisualBase.__bf_ControlVisibilityFromCanvas(self);

        [Restores("Core.UI.UIVisualBase", "get_DesiredActiveState")]
        public static bool get_DesiredActiveState(UIVisualBase self) {
            if (self.m_desiredActiveState != EState.None) return self.m_desiredActiveState == EState.True;
            return self.m_startingState == EState.True || self.m_startingState == EState.None;
        }

        [Restores("Core.UI.UIVisualBase", "CreateInternal")]
        public static void CreateInternal(UIVisualBase self) {
            if (!self.DesiredActiveState) self.SetVisibility(false);
            self.m_transition = self.GetComponent<UITransition>();
            if (!self.m_transition) return;
            UITransition.__bf_Target(self.m_transition) = self;
            self.Stack.Transitions.Register(self.m_transition);
            var onComplete = self.m_transition.OnComplete;
            if (onComplete.ListenerCount > 0)   // native: m_listeners != null && m_listeners.Count > 0
                Debug.LogException(new Exception("Multiple listeners On " + self.gameObject.GetFullName()));
            self.m_transition.OnComplete.AddListener(self.OnTransitionComplete);
        }

        [Restores("Core.UI.UIVisualBase", "DisposeInternal")]
        public static void DisposeInternal(UIVisualBase self) => self.DeregisterTransition();

        [Restores("Core.UI.UIVisualBase", "ClearingParentInternal")]
        public static void ClearingParentInternal(UIVisualBase self) => self.DeregisterTransition();

        [Restores("Core.UI.UIVisualBase", "DeregisterTransition")]
        public static void DeregisterTransition(UIVisualBase self) {
            if (!self.m_transition) return;
            if (self.m_parent || self is UIMenuController) {
                var manager = self.Stack.Transitions;
                manager.m_newTransitions.Remove(self.m_transition);
                manager.m_completedTransitions.Add(self.m_transition);
            }
            var onComplete = self.m_transition.OnComplete;
            Action<UITransition, UITransition.EDirection> handler = self.OnTransitionComplete;
            onComplete.RemoveListener(handler);   // native inlines m_listeners?.Remove(handler)
        }

        [Restores("Core.UI.UIVisualBase", "ResetDesiredState")]
        public static void ResetDesiredState(UIVisualBase self) => self.m_desiredActiveState = EState.None;

        [Restores("Core.UI.UIVisualBase", "OnTransitionComplete")]
        public static void OnTransitionComplete(UIVisualBase self, UITransition transition, UITransition.EDirection direction) {
            switch (direction) {
                case UITransition.EDirection.In: self.SetVisibility(true); self.OnActivateComplete(); return;
                case UITransition.EDirection.Out: self.SetVisibility(false); self.m_active = TState.False; return;
                default: throw new ArgumentOutOfRangeException("a_direction", direction, null);
            }
        }

        [Restores("Core.UI.UIVisualBase", "Activate")]
        public static void Activate(UIVisualBase self, float delay, float time) {
            self.m_inDelayOverride = delay; self.m_inOverride = time;
            self.Activate(true);
        }

        [Restores("Core.UI.UIVisualBase", "Deactivate")]
        public static void Deactivate(UIVisualBase self, float delay, float time) {
            self.m_outDelayOverride = delay; self.m_outOverride = time;
            self.Deactivate(true);
        }

        [Restores("Core.UI.UIVisualBase", "ResetActivateTimes")]
        public static void ResetActivateTimes(UIVisualBase self) { self.m_inDelayOverride = -1f; self.m_inOverride = -1f; }

        [Restores("Core.UI.UIVisualBase", "OnActivateInternal")]
        public static void OnActivateInternal(UIVisualBase self, bool saveDesiredState) { if (saveDesiredState) self.m_desiredActiveState = EState.True; }

        [Restores("Core.UI.UIVisualBase", "OnActivateAction")]
        public static void OnActivateAction(UIVisualBase self) {
            self.SetVisibility(true);
            if (self.m_transition) self.m_transition.TransitionIn(self.m_inDelayOverride, self.m_inOverride, null);
            else self.OnActivateComplete();
        }

        [Restores("Core.UI.UIVisualBase", "SetVisibility")]
        public static void SetVisibility(UIVisualBase self, bool isActive) {
            if (!self.ControlVisibilityFromCanvas) { self.gameObject.SetActive(isActive); return; }
            self.Group.alpha = isActive ? 1f : 0f;
        }

        [Restores("Core.UI.UIVisualBase", "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIVisualBase self, bool saveDesiredState) {
            if (saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
        }

        [Restores("Core.UI.UIVisualBase", "AlreadyDisabled")]
        public static void AlreadyDisabled(UIVisualBase self, bool saveDesiredState) {
            self.DeregisterEvents();
            if (saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
        }

        [Restores("Core.UI.UIVisualBase", "OnDeactivateAction")]
        public static void OnDeactivateAction(UIVisualBase self) {
            if (self.m_transition) { self.m_transition.TransitionOut(self.m_outDelayOverride, self.m_outOverride); return; }
            self.SetVisibility(false);
            self.m_active = TState.False;
        }

        [Restores("Core.UI.UIVisualBase", "OnReturnToPoolInternal")]
        public static void OnReturnToPoolInternal(UIVisualBase self) => self.m_desiredActiveState = EState.None;
    }
}
