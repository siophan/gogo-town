using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Dialogue;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Platform;
using Core.Player;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.OverlayFX;
using Core.UI.Menus.OverlayFX.Visuals;
using Core.Utils;
using UnityEngine;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.UI {
    // The always-open overlay menu (UIMenu_OverlayFX): full-screen fade, per-local-player circle wipe and fade
    // visuals (UIV_CircleTransitions), the autosave icon and the standalone dialogue bubble.
    //
    // Nothing here animates by itself. Every wipe / fade is a UIVisualBase whose UITransition_Visual drives a
    // CanvasGroup alpha (TransitionType_Alpha); the menu only calls Activate / Deactivate with time overrides and
    // the per-frame work is TransitionManager.TickTransitions of the primary UI stack (UIManager.Update, unscaled
    // time). The circle prefab's Image uses UI_ScreenTransition_Radial, which turns that alpha into the radius.
    // Native sources: IsilDump/DWC.Core/Core/UI/Menus/OverlayFX/UIMenu_OverlayFX.txt and Visuals/*.txt.
    public static class RestoredOverlayFX {
        // ================= UIMenu_OverlayFX =================
        // get_Instance is restored in States/RestoredRuntimeManager.cs.

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "get_CanPause")]
        public static bool Overlay_get_CanPause(UIMenu_OverlayFX self) {
            var fade = self.m_fade.m_active;
            if (fade == TState.FalseToTrue || fade == TState.TrueToFalse || fade == TState.True) return false;
            if (self.m_circleTransitions.IsActivelyTransitioning(ELocalPlayerId.None, true)) return false;
            return !self.m_fadeTransitions.IsActivelyTransitioning(ELocalPlayerId.None, true);
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "CreateInternal")]
        public static void Overlay_CreateInternal(UIMenu_OverlayFX self) => self.__base_CreateInternal();

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "OnActivateInternal")]
        public static void Overlay_OnActivateInternal(UIMenu_OverlayFX self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshVersionPrompt();
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "RegisterEventsInternal")]
        public static void Overlay_RegisterEventsInternal(UIMenu_OverlayFX self) {
            self.__base_RegisterEventsInternal();
            SingletonManager<GameManager>.Instance.StateMachine.OnStateChanged.AddListener(new Action<IState>(self.EVENT_OnStateChanged));
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "DeregisterEventsInternal")]
        public static void Overlay_DeregisterEventsInternal(UIMenu_OverlayFX self) {
            self.__base_DeregisterEventsInternal();
            SingletonManager<GameManager>.Instance.StateMachine.OnStateChanged.RemoveListener(new Action<IState>(self.EVENT_OnStateChanged));
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "EVENT_OnStateChanged")]
        public static void Overlay_OnStateChanged(UIMenu_OverlayFX self, IState a_obj) => self.RefreshVersionPrompt();

        // ---- full-screen fade (m_fade / m_fadeImage) ----
        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "IsFading")]
        public static bool Overlay_IsFading(UIMenu_OverlayFX self) {
            var state = self.m_fade.m_active;
            return state == TState.FalseToTrue || state == TState.TrueToFalse;
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "SnapFadeUp")]
        public static void Overlay_SnapFadeUp(UIMenu_OverlayFX self, Color a_colour) {
            self.m_fadeImage.color = a_colour;
            var fade = self.m_fade;
            fade.m_inOverride = 0f;
            fade.m_inDelayOverride = 0f;
            fade.Activate(true);
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "FadeUp")]
        public static void Overlay_FadeUp(UIMenu_OverlayFX self, float a_time, Color a_colour) {
            self.m_fadeImage.color = a_colour;
            var fade = self.m_fade;
            fade.m_inOverride = a_time;
            fade.m_inDelayOverride = 0f;
            fade.Activate(true);
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "FadeDown")]
        public static void Overlay_FadeDown(UIMenu_OverlayFX self, float a_time, bool a_snapUp) {
            if (a_snapUp) {
                var up = self.m_fade;
                up.m_inOverride = 0f;
                up.m_inDelayOverride = 0f;
                up.Activate(true);
            }
            var fade = self.m_fade;
            fade.m_outOverride = a_time;
            fade.m_outDelayOverride = 0f;
            fade.Deactivate(true);
        }

        // ---- standalone dialogue (m_dialogue) ----
        // Inlined UIV_StandaloneDialogue.EndDialogue.
        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "HideDialogue")]
        public static void Overlay_HideDialogue(UIMenu_OverlayFX self) {
            var dialogue = self.m_dialogue;
            if (dialogue.m_activeDialogue == null) return;
            dialogue.m_activeDialogue = null;
            dialogue.m_dialogue.Deactivate(true);
            dialogue.StopListening();
        }

        // Tail of UIV_StandaloneDialogue.ShowDialogue(dialogue, speaker, Vector3, style), inlined in both overloads.
        static void ShowDialogueAt(UIMenu_OverlayFX self, LocalizedString[] a_dialogue, LocalizedString a_speaker, Vector3 a_worldAttach, DialogueStyle a_style) {
            var dialogue = self.m_dialogue;
            dialogue.m_activeDialogue = a_dialogue;
            dialogue.m_dialogue.SetWorldAttach(a_worldAttach);
            dialogue.ShowDialogueInternal(a_dialogue, a_speaker, a_style);
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "ShowDialogue")]
        public static void Overlay_ShowDialogue(UIMenu_OverlayFX self, LocalizedString[] a_dialogue, LocalizedString a_speaker, int a_target, DialogueStyle a_style) {
            if (!self.TryGetActorVisualUnityPosition(a_target, true, out Vector3 position)) {
                self.m_dialogue.ShowDialogue(a_dialogue, a_speaker, a_style);
                return;
            }
            var offset = Vector3.zero;
            if (DialogueModule.Component.Components.TryGet(a_target, out DialogueModule.Component component)) offset = component.Source.UIOffset;
            ShowDialogueAt(self, a_dialogue, a_speaker, position + offset + Vector3.up, a_style);
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "ShowDialogue")]
        public static void Overlay_ShowDialogue(UIMenu_OverlayFX self, LocalizedString[] a_dialogue, LocalizedString a_speaker, Transform a_worldAttach, DialogueStyle a_style) {
            if (!a_worldAttach) {
                self.m_dialogue.ShowDialogue(a_dialogue, a_speaker, a_style);
                return;
            }
            ShowDialogueAt(self, a_dialogue, a_speaker, a_worldAttach.position, a_style);
        }

        // Inlined UIV_StandaloneDialogue.HasActiveDialogue.
        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "get_HasActiveDialogue")]
        public static bool Overlay_get_HasActiveDialogue(UIMenu_OverlayFX self) {
            var dialogue = self.m_dialogue;
            if (dialogue.m_activeDialogue == null || dialogue.m_activeDialogueLine < 0) return false;
            return dialogue.m_activeDialogueLine < dialogue.m_activeDialogue.Length;
        }

        // ---- per-player wipes ----
        // Inlined UIV_CircleTransitions.TransitionSnap on m_circleTransitions.
        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "RadialTransitionSnap")]
        public static void Overlay_RadialTransitionSnap(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) =>
            self.m_circleTransitions.TransitionSnap(a_playerId);

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "RadialTransitionIn")]
        public static void Overlay_RadialTransitionIn(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) => self.m_circleTransitions.TransitionIn(a_playerId);

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "RadialTransitionOut")]
        public static void Overlay_RadialTransitionOut(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) => self.m_circleTransitions.TransitionOut(a_playerId);

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "IsRadialTransitioning")]
        public static bool Overlay_IsRadialTransitioning(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) =>
            self.m_circleTransitions.IsActivelyTransitioning(a_playerId, false);

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "FadeTransitionIn")]
        public static void Overlay_FadeTransitionIn(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) => self.m_fadeTransitions.TransitionIn(a_playerId);

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "FadeTransitionOut")]
        public static void Overlay_FadeTransitionOut(UIMenu_OverlayFX self, ELocalPlayerId a_playerId) => self.m_fadeTransitions.TransitionOut(a_playerId);

        // The version watermark shows while loading in / out, paused, and on the What's New screen.
        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "RefreshVersionPrompt")]
        public static void Overlay_RefreshVersionPrompt(UIMenu_OverlayFX self) {
            bool show;
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_In) show = true;
            else if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_Out) show = true;
            else if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Pause) show = true;
            else show = SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_WhatsNew;
            if (self.m_versionContainer) self.m_versionContainer.SetActive(show);
        }

        // ================= UIV_CircleTransitions =================
        // One pooled UIVisualBase (m_circleTransitionPrefab: CircleTransition or FadeTransition) per local player,
        // parented under this visual and anchored to that player's UI stack container (the split-screen viewport).

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", ".ctor")]
        public static void Circle_Ctor(UIV_CircleTransitions self) => self.m_transitions = new Dictionary<ELocalPlayerId, UIVisualBase>();

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "RegisterEventsInternal")]
        public static void Circle_RegisterEventsInternal(UIV_CircleTransitions self) {
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "DeregisterEventsInternal")]
        public static void Circle_DeregisterEventsInternal(UIV_CircleTransitions self) {
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "OnActivateInternal")]
        public static void Circle_OnActivateInternal(UIV_CircleTransitions self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);   // inlined in native
            self.Refresh();
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "EVENT_OnPlayerJoined")]
        public static void Circle_OnPlayerJoined(UIV_CircleTransitions self, ELocalPlayerId a_playerId) => self.Refresh();

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "EVENT_OnPlayerLeft")]
        public static void Circle_OnPlayerLeft(UIV_CircleTransitions self, ELocalPlayerId a_playerId) => self.Refresh();

        // Jumps straight to fully covered (inlined UIVisualBase.Activate(0, 0)). A visual that is already active or
        // already transitioning in is left alone (UIBehaviour.Activate -> AlreadyActive).
        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "TransitionSnap")]
        public static void Circle_TransitionSnap(UIV_CircleTransitions self, ELocalPlayerId a_playerId) {
            if (!self.m_transitions.TryGetValue(a_playerId, out var visual)) return;
            visual.m_inOverride = 0f;
            visual.m_inDelayOverride = 0f;
            visual.Activate(true);
            Debug.Log(string.Format("[Recovery] {0}: snap {1} -> {2}", self.name, a_playerId, visual.m_active));   // approx: native does not log (diagnostic only)
        }

        // Covers the player's view over the prefab's own in-timing (inlined ResetActivateTimes + Activate).
        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "TransitionIn")]
        public static void Circle_TransitionIn(UIV_CircleTransitions self, ELocalPlayerId a_playerId) {
            if (!self.m_transitions.TryGetValue(a_playerId, out var visual)) return;
            visual.m_inDelayOverride = -1f;
            visual.m_inOverride = -1f;
            visual.Activate(true);
            Debug.Log(string.Format("[Recovery] {0}: transition in {1} -> {2}", self.name, a_playerId, visual.m_active));   // approx: native does not log (diagnostic only)
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "TransitionOut")]
        public static void Circle_TransitionOut(UIV_CircleTransitions self, ELocalPlayerId a_playerId) {
            if (!self.m_transitions.TryGetValue(a_playerId, out var visual)) return;
            visual.Deactivate(true);
            Debug.Log(string.Format("[Recovery] {0}: transition out {1} -> {2}", self.name, a_playerId, visual.m_active));   // approx: native does not log (diagnostic only)
        }

        // a_checkIsActive also counts a fully covering (active) visual. ELocalPlayerId.None asks about any player.
        // A player without a visual is never transitioning.
        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "IsActivelyTransitioning")]
        public static bool Circle_IsActivelyTransitioning(UIV_CircleTransitions self, ELocalPlayerId a_playerId, bool a_checkIsActive) {
            if (a_playerId != ELocalPlayerId.None) {
                if (!self.m_transitions.TryGetValue(a_playerId, out var visual)) return false;
                return a_checkIsActive ? visual.IsActiveOrTransitioning : visual.IsTransitioning;
            }
            foreach (var pair in self.m_transitions) {
                if (a_checkIsActive ? pair.Value.IsActiveOrTransitioning : pair.Value.IsTransitioning) return true;
            }
            return false;
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "Refresh")]
        public static void Circle_Refresh(UIV_CircleTransitions self) {
            foreach (var id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                if (self.m_transitions.ContainsKey(id)) continue;
                var visual = self.m_parent.CreatePooledChild(self.m_circleTransitionPrefab, (Transform)self.RectTransform);
                self.m_transitions.Add(id, visual);
                Debug.Log(string.Format("[Recovery] {0}: transition visual '{1}' created for {2}", self.name, visual.name, id));   // approx: native does not log (diagnostic only)
            }
            using (ThreadSafeListPool<ELocalPlayerId>.Get(out List<ELocalPlayerId> removed)) {
                foreach (var pair in self.m_transitions) {
                    if (!SingletonManager<PlayerManager>.Instance.LocalPlayerIds.Contains(pair.Key)) removed.Add(pair.Key);
                }
                foreach (var id in removed) {
                    self.m_parent.ReturnPooledChild(self.m_circleTransitionPrefab, self.m_transitions[id]);
                    self.m_transitions.Remove(id);
                }
                self.Align();
            }
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_CircleTransitions", "Align")]
        public static void Circle_Align(UIV_CircleTransitions self) {
            foreach (var id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                if (!SingletonManager<UIManager>.Instance.m_playerStacks.TryGetValue(id, out var stack)) continue;
                var visual = self.m_transitions[id];
                visual.RectTransform.anchorMin = stack.m_container.anchorMin;
                visual.RectTransform.anchorMax = stack.m_container.anchorMax;
            }
        }

        // ================= UIV_AutoSaveIndicator =================
        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_AutoSaveIndicator", "RegisterEventsInternal")]
        public static void AutoSave_RegisterEventsInternal(UIV_AutoSaveIndicator self) {
            SingletonManager<LoadSaveManager>.Instance.OnAutoSaveStart.AddListener(new Action(self.EVENT_OnAutosaveStart));
            SingletonManager<LoadSaveManager>.Instance.OnAutoSaveEnd.AddListener(new Action(self.EVENT_OnAutosaveEnd));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_AutoSaveIndicator", "DeregisterEventsInternal")]
        public static void AutoSave_DeregisterEventsInternal(UIV_AutoSaveIndicator self) {
            SingletonManager<LoadSaveManager>.Instance.OnAutoSaveStart.RemoveListener(new Action(self.EVENT_OnAutosaveStart));
            SingletonManager<LoadSaveManager>.Instance.OnAutoSaveEnd.RemoveListener(new Action(self.EVENT_OnAutosaveEnd));
        }

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_AutoSaveIndicator", "EVENT_OnAutosaveStart")]
        public static void AutoSave_OnAutosaveStart(UIV_AutoSaveIndicator self) => self.m_saveVisualIcon.Activate(true);

        [Restores("Core.UI.Menus.OverlayFX.Visuals.UIV_AutoSaveIndicator", "EVENT_OnAutosaveEnd")]
        public static void AutoSave_OnAutosaveEnd(UIV_AutoSaveIndicator self) => self.m_saveVisualIcon.Deactivate(true);

        // ================= dependency: LoadSaveManager field initialisers =================
        // The autosave icon subscribes to LoadSaveManager.OnAutoSaveStart / OnAutoSaveEnd while the overlay menu
        // activates; with the placeholder constructor those callbacks are null and the whole activation throws.
        [Restores("Core.Saving.LoadSaveManager", ".ctor")]
        public static void LoadSaveManager_Ctor(LoadSaveManager self) {
            self.m_pendingIconDestroy = new List<Texture2D>();
            self.m_pendingLoad = LoadSaveManager.EmptySlotRef;
            self.m_cachedStartPlayerPositions = new Dictionary<int, LevelPosition>();
            self.OnAutoSaveStart = new Callback();
            self.OnAutoSaveEnd = new Callback();
            self.SaveComplete = new Callback<bool>();
            self.OnMetaComplete = new Callback();
            self.LoadComplete = new Callback<bool>();
            self.m_townProfiles = new List<TownProfileInfo>();
        }
    }
}
