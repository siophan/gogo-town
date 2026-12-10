using Core.Managers;
using Core.Managers.Common;
using Core.States;
using Core.UI;
using Core.UI.Menus.OverlayFX;

namespace GGT.Recovery.States
{
    public static class RestoredSaveLoadFailureReturnCodex
    {
        [Restores("Core.UI.UIManager", "<HideCurtain>b__95_0")]
        public static void HideCurtainComplete(UIManager self)
        {
            self.m_curtain.interactable = false;
            self.m_curtain.blocksRaycasts = false;
        }

        [Restores("Core.States.GameState_Load", "DoUpdate")]
        public static void DoUpdate(GameState_Load self, float deltaTime)
        {
            if (!self.m_failed)
            {
                return;
            }

            SingletonManager<UIManager>.Instance.HideCurtain(1f);
            UIVisualBase fade = UIMenu_OverlayFX.Instance.m_fade;
            fade.m_outOverride = 1f;
            fade.m_outDelayOverride = 0f;
            fade.Deactivate(true);
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_FrontEnd>();
        }
    }
}
