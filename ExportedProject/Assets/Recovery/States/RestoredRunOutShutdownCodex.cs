using Core.Managers.Common;
using Core.Networking;
using Core.Platform;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.ChatHUD;
using Core.UI.Menus.CoopDividers;
using Core.UI.Menus.OverlayFX;
using Core.UI.Menus.Toasts;

namespace GGT.Recovery.States
{
    public static class RestoredRunOutShutdownCodex
    {
        private const string Target = "Core.States.GameState_Run_Out";

        [Restores(Target, "BeginShutdown")]
        public static void BeginShutdown(GameState_Run_Out self)
        {
            UIManager.Instance.CloseTopInstance<UIMenu_CoopDividers>();
            UIManager.Instance.CloseTopInstance<UIMenu_Toasts>();
            UIManager.Instance.CloseForAll<UIMenu_ChatHUD>();

            if (NetworkState.IsOnlineCoopHost && ServerManager.Instance.m_connections.Count > 0)
            {
                ServerManager.Instance.DisconnectAllPlayers();
                self.EnterPhase_NetworkWait(2f);
                return;
            }

            if (!NetworkState.IsOnlineCoopClient)
            {
                self.EnterPhase_Close();
                return;
            }

            var state = ClientNetworking.Instance.m_connectionState;
            if (state == ConnectionState.NONE)
                return;
            if (state == ConnectionState.CONNECTED)
            {
                ClientNetworking.Instance.Disconnect();
                self.EnterPhase_NetworkWait(2f);
                return;
            }
            if (state == ConnectionState.DISCONNECTED)
            {
                self.EnterPhase_Close();
                return;
            }

            // The original 64-bit store writes NetworkWait and zeroes the adjacent timeout.
            self.EnterPhase_NetworkWait(0f);
        }

        [Restores(Target, "ProcessPhase_Close")]
        public static void ProcessClose(GameState_Run_Out self)
        {
            self.m_phase = GameState_Run_Out.EPhase.Out;
            UIMenu_OverlayFX.Instance.m_fade.Deactivate(0f, 1f);

            if (!GameState_Run_In.ContinueToGameAfterTutorial &&
                LoadSaveManager.Instance.ActiveTownProfile != null &&
                LoadSaveManager.Instance.ActiveTownProfile.IsPendingProfile)
            {
                LoadSaveManager.Instance.RemoveActiveProfileIfPending();
            }

            if (LoadSaveManager.Instance.HasPendingLoad)
            {
                GameManager.Instance.StateMachine.SetState<GameState_Load>();
                return;
            }

            var invites = PlatformController.Instance.Platform as IInvitePlatform;
            if (invites != null && invites.HasPendingJoinRequest)
            {
                invites.TryJoinPendingServer();
                return;
            }

            if (!GameState_Run_In.ContinueToGameAfterTutorial)
            {
                self.ClearLoading();
                GameManager.Instance.StateMachine.SetState<GameState_FrontEnd>();
                return;
            }

            var profile = LoadSaveManager.Instance.ActiveTownProfile;
            var mode = GameState_Run_In.GetActiveGameMode();
            mode.SetMode(profile.Data);
            GameManager.Instance.StateMachine.SetState<GameState_Run_In>();
        }
    }
}
