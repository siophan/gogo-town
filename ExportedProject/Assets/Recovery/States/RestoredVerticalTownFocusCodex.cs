using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.States;
using Core.UI.Menus.ModeSelect;
using Core.UI.Menus.Prompt;
using Core.UI.Menus.TownCreate;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Menu = Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect;
using Row = Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical;

namespace GGT.Recovery.States
{
    public static class RestoredVerticalTownFocusCodex
    {
        const string Panel = "Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect";

        [Restores(Panel, "OnFocusSetInternal")]
        public static void Focus(Menu self)
        {
            if (!self.m_firstEntry)
            {
                self.m_selectionGroup.ResumeSelection();
                return;
            }
            self.m_firstEntry = false;
            if (self.m_mode == Menu.EMode.ChangeProfile)
            {
                self.m_selectionGroup.ResumeSelection(self.m_visuals[0].gameObject);
                return;
            }
            foreach (var row in self.m_visuals)
            {
                if (row.m_profileInfo != null) continue;
                self.m_selectionGroup.ResumeSelection(row.gameObject);
                return;
            }
            UIMenu_Prompt.CreateAlert(new LocalizedString("UI/Prompts/TownProfilesFull"), self.EVENT_OnPromptClosed);
        }

        [Restores(Panel, "EVENT_OnPromptClosed")]
        public static void RestoreFocus(Menu self, int result) => self.m_selectionGroup.ResumeSelection();

        [Restores(Panel, "EVENT_OnSubmitted")]
        public static void Submit(Menu self, UIV_ButtonWrapper button)
        {
            if (!(button is Row row)) return;
            if (row.m_profileInfo != null)
            {
                if (self.m_mode != Menu.EMode.ChangeProfile) return;
                SingletonManager<LoadSaveManager>.Instance.SetActiveTownProfile(row.m_profileInfo, null, null);
                IUIStack.ClosePrimary(self);
                return;
            }
            if (UIMenu_ModeSelect.ShouldShowModeSelect())
            {
                IUIStack.OpenPrimary<UIMenu_ModeSelect>(null);
                return;
            }
            var mode = GameState_Run_In.GetActiveGameMode();
            mode.SetMode(SingletonManager<GameManager>.Instance.SKU.AvailableGameModes.m_availableWorlds[0]);
            IUIStack.OpenPrimary<UIMenu_TownCreate>(menu =>
            {
                if (menu is UIMenu_TownCreate create) create.SetCreate();
            });
        }
    }
}
