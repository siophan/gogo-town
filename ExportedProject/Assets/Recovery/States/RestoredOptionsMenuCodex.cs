using System.Linq;
using Core.Options;
using Core.UI.Menus.Options;
using Core.UI.Visuals.TabGroup;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsMenuCodex
    {
        private const string Target = "Core.UI.Menus.Options.UIMenu_Options";

        [Restores(Target, "CreateInternal")]
        public static void Create(UIMenu_Options self)
        {
            GGT.Recovery.UI.RestoredUIMenuController.CreateInternal(self);
            self.InitSections();
        }

        [Restores(Target, "InitSections")]
        public static void InitSections(UIMenu_Options self)
        {
            var options = GameOptions.Options;
            for (int index = 0; index < PlatformOptions.__f_m_paramGroups(options).Length; index++)
            {
                var group = PlatformOptions.__f_m_paramGroups(options)[index];
                if (group.VisibleOptions.Any())
                {
                    self.m_tabGroup.AddTab(PlatformOptions.__f_m_paramGroups(options)[index]);
                }
            }
            self.m_tabGroup.OnTabSelected.AddListener(self.EVENT_OnTabSelected);
        }

        [Restores(Target, "EVENT_OnTabSelected")]
        public static void TabSelected(UIMenu_Options self, int index, UIV_Tab.IBaseData data)
        {
            if (data is OptionParamGroup group)
            {
                self.m_optionsPanel.SetGroup(group);
            }
        }

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIMenu_Options self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            int previousIndex = self.m_tabGroup.m_prevIndex;
            self.m_tabGroup.SetTab(previousIndex == -1 ? 0 : previousIndex);
        }

        [Restores(Target, "OnFocusSetInternal")]
        public static void Focus(UIMenu_Options self)
        {
            self.m_optionsPanel.m_selection.ResumeSelection();
        }

        [Restores(Target, "OnDeactivateInternal")]
        public static void Deactivate(UIMenu_Options self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIMenuController.OnDeactivateInternal(self, saveDesiredState);
            GameOptions.Save();
        }
    }
}
