using Core.Input;
using Core.Localization;
using Core.UI.Menus.Rebind;

namespace GGT.Recovery.States
{
    public static class RestoredRebindMenuCodex
    {
        [Restores("Core.UI.Menus.Rebind.UIMenu_Bind", "OnActivateInternal")]
        public static void Activate(UIMenu_Bind self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            LocalizedString text = RebindOperation.IsGamepad ? self.m_gamepadString : self.m_keyboardString;
            text.SetParameter("CONTROL", RebindOperation.DisplayText);
            self.m_label.Set(text, Core.Input.Wrapper.ELocalPlayerId.None);
            var controlType = (InputManager.EControlType)(RebindOperation.IsGamepad ? 2 : 1);
            if (RebindOperation.CurrentBindIndex != -1)
            {
                self.m_glyphGroup.Set(controlType, RebindOperation.CurrentAction, RebindOperation.CurrentBindIndex);
            }
            else
            {
                self.m_glyphGroup.Set(controlType, RebindOperation.CurrentAction);
            }
        }
    }
}
