using Core.Level;
using Core.Managers.Common;
using Core.Networking;
using Core.Saving;
using Core.States;
using Core.UI.GameMenu;
using Core.UI.Menus.Pause;
using Core.UI.Visuals.Buttons;
using Label = Core.UI.GameMenu.UIV_GameMenu.ELabelButtons;
using Small = Core.UI.GameMenu.UIV_GameMenu.ESmallButtons;

namespace GGT.Recovery.States
{
    public static class RestoredHostPauseMenuCodex
    {
        private const string Target = "Core.UI.Menus.Pause.UIMenu_Pause";

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIMenu_Pause self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            self.m_menu.PushProvider(self, false);
        }

        [Restores(Target, "SetGameMenuButtons")]
        public static void SetButtons(UIMenu_Pause self, UIV_GameMenu menu)
        {
            menu.AddButton((Label)0, self.INPUT_OnContinuePressed);
            if ((int)NetworkState.CurrentState != 2 && LoadSaveManager.Instance.IsSaveEnabled)
            {
                menu.AddButton((Label)3);
                menu.AddButton((Label)2);
            }
            menu.AddButton((Label)7);
            if (GameManager.Instance.SKU.ShowWishlist)
            {
                menu.AddButton((Label)5);
            }
            if (GameManager.Instance.SKU.EnableFeedback)
            {
                menu.AddButton((Small)4);
            }
            var mode = GameState_Run_In.GetActiveGameMode();
            if (!GameModeData.Instance.__f_m_activeWorldData(mode).m_isTutorial)
            {
                menu.AddButton((Label)8);
            }
            menu.AddButton((Label)6, self.INPUT_OnQuitPressed);
        }

        [Restores(Target, "get_CanClose")]
        public static bool CanClose(UIMenu_Pause self)
        {
            return (int)self.m_focus == 2 && self.m_menu.TryClose();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIMenu_Pause self)
        {
            GGT.Recovery.UI.RestoredUIMenuController.RegisterEventsInternal(self);
            self.m_menu.OnCancel.AddListener(self.INPUT_OnCancel);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIMenu_Pause self)
        {
            GGT.Recovery.UI.RestoredUIMenuController.DeregisterEventsInternal(self);
            self.m_menu.OnCancel.RemoveListener(self.INPUT_OnCancel);
        }

        [Restores(Target, "INPUT_OnCancel")]
        public static void Cancel(UIMenu_Pause self)
        {
            GameManager.Instance.StateMachine.SetState<GameState_Run>();
        }

        [Restores(Target, "INPUT_OnQuitPressed")]
        public static void Quit(UIMenu_Pause self, UIV_ButtonWrapper button)
        {
            GameManager.Instance.StateMachine.SetState<GameState_Run_Out>();
        }

        [Restores(Target, "INPUT_OnContinuePressed")]
        public static void Continue(UIMenu_Pause self, UIV_ButtonWrapper button)
        {
            GameManager.Instance.StateMachine.SetState<GameState_Run>();
        }

        [Restores(Target, "OnFocusSetInternal")]
        public static void Focus(UIMenu_Pause self)
        {
            self.m_menu.Select(true);
        }
    }
}
