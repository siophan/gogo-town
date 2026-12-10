using Core.UI.Menus.Pause;
using Core.UI.Visuals.Buttons;
using GGT.Recovery.UI;

namespace GGT.Recovery.States
{
    public static class RestoredPauseMenuResumeCodex
    {
        private const string Target = "Core.UI.Menus.Pause.UIMenu_PauseMP";

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIMenu_PauseMP self)
        {
            RestoredUIMenuController.RegisterEventsInternal(self);
            self.m_resumeButton.OnSubmitted.AddListener(self.EVENT_OnResume);
            self.m_unstuckButton.OnSubmitted.AddListener(self.EVENT_Unstuck);
            self.m_quitButton.OnSubmitted.AddListener(self.EVENT_OnQuit);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIMenu_PauseMP self)
        {
            RestoredUIMenuController.DeregisterEventsInternal(self);
            self.m_resumeButton.OnSubmitted.RemoveListener(self.EVENT_OnResume);
            self.m_unstuckButton.OnSubmitted.RemoveListener(self.EVENT_Unstuck);
            self.m_quitButton.OnSubmitted.RemoveListener(self.EVENT_OnQuit);
        }

        [Restores(Target, "OnFocusSetInternal")]
        public static void Focus(UIMenu_PauseMP self)
        {
            self.m_resumeButton.Select(true);
        }

        [Restores(Target, "EVENT_OnResume")]
        public static void Resume(UIMenu_PauseMP self, UIV_ButtonWrapper button)
        {
            var stack = self.Stack;
            stack.CloseMenuInternal(stack.GetLayer(self.m_layer), self);
            stack.RecalculateVisibility();
            stack.m_closedThisFrame = true;
        }
    }
}
