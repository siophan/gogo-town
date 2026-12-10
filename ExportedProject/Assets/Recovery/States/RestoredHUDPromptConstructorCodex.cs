using System.Collections.Generic;
using Core.UI.Menus;
using Core.UI.Visuals.Actions;

namespace GGT.Recovery.States
{
    public static class RestoredHUDPromptConstructorCodex
    {
        [Restores("Core.UI.Menus.UIMenu_HUD", ".ctor")]
        public static void Construct(UIMenu_HUD self)
        {
            // Native constructor initializes this nonserialized list before the base constructor.
            self.m_dynamicActionLists = new List<UIV_Action_PromptGroup>();
        }
    }
}
