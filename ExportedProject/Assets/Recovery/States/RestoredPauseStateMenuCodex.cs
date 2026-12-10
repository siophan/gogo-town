using Core.Input.Wrapper;
using Core.States;
using Core.UI;
using Core.UI.Menus.Pause;

namespace GGT.Recovery.States
{
    public static class RestoredPauseStateMenuCodex
    {
        [Restores("Core.States.GameState_Pause", "OnEnterState")]
        public static void Enter(GameState_Pause self, IState previous)
        {
            self.m_pauseMenu = UIManager.Instance.Open<UIMenu_Pause>(null, ELocalPlayerId.None);
        }

        [Restores("Core.States.GameState_Pause", "OnExitState")]
        public static void Exit(GameState_Pause self, IState next)
        {
            UIManager.Instance.Close(self.m_pauseMenu);
        }
    }
}
