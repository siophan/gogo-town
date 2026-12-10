using System;
using Core.Audio;
using Core.Data;
using Core.Managers.Common;
using Core.Networking;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.Loading;
using DG.Tweening;
using Phase = Core.States.GameState_Run_Out.EPhase;

namespace GGT.Recovery.States
{
    public static class RestoredTownExitFlowCodex
    {
        private const string State = "Core.States.GameState_Run_Out";

        [Restores(State, "OnEnterState")]
        public static void Enter(GameState_Run_Out self, IState from)
        {
            UIManager.Instance.ShowCurtain(.3f);
            UIMenu_Loading.Open();
            self.m_phase = Phase.In;
        }

        [Restores(State, "DoUpdate")]
        public static void Update(GameState_Run_Out self, float deltaTime)
        {
            switch (self.m_phase)
            {
                case Phase.In:
                    if (!DOTween.IsTweening(UIManager.Instance.m_curtain)) self.BeginAutosave();
                    break;
                case Phase.Autosave:
                    if ((int)LoadSaveManager.Instance.m_saveCommitState > 0)
                    {
                        self.m_timeout -= deltaTime;
                        if (self.m_timeout > 0f) return;
                        Core.Debugging.Log.Error("GameState_Run_Out: timed out waiting for save to complete, continuing exit");
                    }
                    self.BeginShutdown();
                    break;
                case Phase.NetworkWait: self.ProcessPhase_NetworkWait(deltaTime); break;
                case Phase.Close: self.ProcessPhase_Close(); break;
                case Phase.Out: break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(State, "BeginAutosave")]
        public static void BeginAutosave(GameState_Run_Out self)
        {
            AudioManager.Instance.m_radio.SetRadioPlaying(false);
            var saves = LoadSaveManager.Instance;
            if (saves.IsSaveEnabled && saves.CanAutoSave())
            {
                saves.UpdateCanDoOnExitAutoSave();
                if (saves.m_saveOnExit) saves.AutosaveInternal(false);
            }
            if ((int)LoadSaveManager.Instance.m_saveCommitState <= 0)
            {
                self.BeginShutdown();
                return;
            }
            self.m_timeout = 60f;
            self.m_phase = Phase.Autosave;
        }

        [Restores(State, "EnterPhase_NetworkWait")]
        public static void WaitForNetwork(GameState_Run_Out self, float timeout)
        {
            self.m_timeout = timeout;
            self.m_phase = Phase.NetworkWait;
        }

        [Restores(State, "ProcessPhase_NetworkWait")]
        public static void PollNetwork(GameState_Run_Out self, float deltaTime)
        {
            self.m_timeout -= deltaTime;
            if (!NetworkState.IsOnlineCoop ||
                (NetworkState.IsOnlineCoopHost && ServerManager.Instance.m_connections.Count == 0) ||
                (NetworkState.IsOnlineCoopClient && (int)ClientNetworking.Instance.m_connectionState == 6) ||
                self.m_timeout <= 0f)
                self.EnterPhase_Close();
        }

        [Restores(State, "EnterPhase_Close")]
        public static void Close(GameState_Run_Out self)
        {
            self.m_phase = Phase.Close;
            GlobalVariableManager.OnGameExit();
            GameManager.Instance.OnGameExit();
        }

        [Restores(State, "ClearLoading")]
        public static void Clear(GameState_Run_Out self)
        {
            UIManager.Instance.HideCurtain(1f);
            UIMenu_Loading.Close();
        }
    }
}
