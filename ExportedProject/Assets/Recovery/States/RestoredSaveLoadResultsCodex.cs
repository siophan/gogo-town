using System;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Platform;
using Core.Saving;
using Core.States;
using Core.UI.Menus.Prompt;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveLoadResultsCodex
    {
        private const string ManagerType = "Core.Saving.LoadSaveManager";
        private const string WrongStateMessage = "Error, attempting to load game, but not in load state";

        [Restores(ManagerType, "OnLoadSuccess")]
        public static void OnLoadSuccess(LoadSaveManager self, byte[] metadata, Texture2D icon)
        {
            self.m_loading = false;
            GameState_Load state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState as GameState_Load;
            if (!state)
            {
                throw new Exception(WrongStateMessage);
            }

            self.LoadComplete?.Invoke(true);
            state.OnLoadSuccess(self.m_pendingLoad, metadata, icon);
            self.m_pendingLoad = LoadSaveManager.EmptySlotRef;
        }

        [Restores("Core.States.GameState_Load", "OnLoadSuccess")]
        public static void OnStateLoadSuccess(GameState_Load self, LoadSaveManager.SlotRef slot, byte[] metadata, Texture2D icon)
        {
            self.SlotRef = slot;
            self.LoadData = metadata;
            GameModeData.Instance mode = GameState_Run_In.GetActiveGameMode();
            WorldData world = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile.Data;
            mode.SetMode(world);
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_In>();
        }

        [Restores(ManagerType, "OnLoadFailed")]
        public static void OnLoadFailed(LoadSaveManager self, SaveErrorCode errorCode)
        {
            UIMenu_Prompt.CreateAlert(self.GetStringForErrorCode(errorCode), self.EVENT_OnDismissFailedPrompt);
        }

        [Restores(ManagerType, "EVENT_OnDismissFailedPrompt")]
        public static void OnDismissFailedPrompt(LoadSaveManager self, int result)
        {
            self.m_loading = false;
            GameState_Load state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState as GameState_Load;
            if (!state)
            {
                throw new Exception(WrongStateMessage);
            }

            self.LoadComplete?.Invoke(false);
            state.OnLoadFailed();
            self.m_pendingLoad = LoadSaveManager.EmptySlotRef;
        }
    }
}
