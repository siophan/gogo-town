using System;
using Core.Audio;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Player;
using Core.Rumble;
using Core.States;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.Pause;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredRunPauseEntryCodex
    {
        private const string Target = "Core.States.GameState_Run";

        [Restores(Target, "RegisterEventListeners")]
        public static void Register(GameState_Run self)
        {
            _ = InputManager.Instance ?? throw new NullReferenceException();
            var actions = PlayerManager.Instance.LocalPrimaryPlayerWrapper.m_actions;
            actions.AddEventListener(self.m_takeScreenshot.action, self.INPUT_TakeScreenshot,
                PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(Target, "DeregisterEventListeners")]
        public static void Deregister(GameState_Run self)
        {
            _ = InputManager.Instance ?? throw new NullReferenceException();
            var actions = PlayerManager.Instance.LocalPrimaryPlayerWrapper.m_actions;
            actions.RemoveEventListener(self.m_takeScreenshot.action, self.INPUT_TakeScreenshot,
                PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(Target, "TryPause")]
        public static bool TryPause(GameState_Run self, PlayerWrapper_Local player)
        {
            var ui = UIManager.Instance;
            if (!ui.CanPlayerPause(player.LocalId))
            {
                return false;
            }
            if (player.LocalId != ELocalPlayerId.Primary)
            {
                UIManager.Instance.Open<UIMenu_PauseMP>(null, player.LocalId);
                return true;
            }
            GameManager.Instance.StateMachine.SetState<GameState_Pause>();
            return true;
        }

        [Restores(Target, "OnExitState")]
        public static void Exit(GameState_Run self, IState next)
        {
            self.DeregisterEventListeners();
            RumbleController.PauseRumble();
            if (!(next is GameState_Cinematic))
            {
                var radio = AudioManager.Instance.m_radio;
                Radio.__f_m_isRadioPaused(radio) = true;
                if (Radio.__f_m_isRadioPlaying(radio))
                {
                    Radio.__f_m_musicSource(radio).Pause();
                }
            }
            UIManager.Instance.CloseForAll<UIMenu_HUD>();
        }

        [Restores("Core.Rumble.RumbleController", "PauseRumble")]
        public static void PauseRumble()
        {
            foreach (var gamepad in Gamepad.all)
            {
                gamepad.PauseHaptics();
            }
        }
    }
}
