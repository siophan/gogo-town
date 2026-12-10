using System.Collections.Generic;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Networking;
using Core.Player;
using Core.Rumble;
using Core.States;
using Core.Todo;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.OverlayFX;
using Core.Utils;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States {
    // GameState_Run (in-town gameplay state) and the small helpers its OnEnterState calls.
    public static class RestoredRun {
        [Restores("Core.States.GameState_Run", "OnEnterState")]
        public static void OnEnterState(GameState_Run self, IState a_fromState) {
            // Screenshot hotkey on the primary local player's input actions.
            var actions = PlayerManager.Instance.LocalPrimaryPlayerWrapper.m_actions;
            var screenshot = self.m_takeScreenshot.action;
            actions.AddEventListener(screenshot, new PlayerInputActions.InputDelegate(self.INPUT_TakeScreenshot),
                PlayerInputActions.EEventType.PERFORMED, true);

            // Drop the loading fade.
            var fade = UIMenu_OverlayFX.Instance.m_fade;
            fade.m_outOverride = 1f;
            fade.Deactivate(true);

            RumbleController.ResumeRumble();

            // Radio un-pause (inlined Radio.UnPauseRadio(true)).
            var radio = AudioManager.Instance.m_radio;
            ref bool playing = ref Radio.__f_m_isRadioPlaying(radio);
            ref bool paused = ref Radio.__f_m_isRadioPaused(radio);
            if (paused || !playing) {
                paused = false;
                if (!playing) radio.SetRadioPlaying(true);
                else Radio.__f_m_musicSource(radio).UnPause();
            }

            UIManager.Instance.OpenForAll<UIMenu_HUD>(true);

            if (NetworkState.IsHostMachine) TodoManager.Instance.TryProcessCompletedLists();
        }

        [Restores("Core.Rumble.RumbleController", "ResumeRumble")]
        public static void ResumeRumble() {
            foreach (var gamepad in Gamepad.all) gamepad.ResumeHaptics();
        }

        [Restores("Core.Todo.TodoManager", ".ctor")]
        public static void TodoManager_Ctor(TodoManager self) {
            self.m_activeTodoLists = new List<TodoList.Instance>();
            self.m_pendingTodoComplete = new List<TodoList.Instance>();
            self.m_tryCompleteNextFrame = new List<TodoList.Instance>();
            self.OnListCreated = new Callback<TodoList.Instance>();
            self.OnListComplete = new Callback<TodoList.Instance>();
            self.OnListRemoved = new Callback<TodoList.Instance>();
        }

        [Restores("Core.Todo.TodoManager", "TryProcessCompletedLists")]
        public static void TryProcessCompletedLists(TodoManager self) {
            if (!NetworkState.IsHostMachine) return;
            var pending = self.m_pendingTodoComplete;
            foreach (var instance in pending) {
                TodoList.Instance.__f_m_rootGroup(instance).Dispose();
                self.m_activeTodoLists.Remove(instance);
                self.OnListComplete?.Invoke(instance);
            }
            TodoPinModule.Component.RemoveFromAllModules(pending);
            pending.Clear();
        }
    }
}
