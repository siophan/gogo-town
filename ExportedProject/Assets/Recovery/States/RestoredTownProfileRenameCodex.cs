using Core.Platform;
using Core.UI.Menus.TownCreate;
using Core.UI.Menus.TownSelect;
using Core.UI.PlayerModules;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredTownProfileRenameCodex
    {
        private const string Panel = "Core.UI.Menus.TownSelect.UIV_TownSelectPanel";

        [Restores(Panel, "EVENT_OnRename")]
        public static bool OnRenameAction(UIV_TownSelectPanel self, InputAction.CallbackContext context)
        {
            var selected = self.m_list.Selected;
            if (selected == null) return false;
            self.DoRename(selected.TownProfile);
            return true;
        }

        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem", "EVENT_OnRename")]
        public static void OnRenameButton(UIV_TownSelectItem self)
        {
            self.BindTarget.Panel.OnRename(self);
        }

        [Restores(Panel, "OnRename")]
        public static void OnRenameItem(UIV_TownSelectPanel self, UIV_TownSelectItem item)
        {
            if (item && item.BindTarget != null) self.DoRename(item.BindTarget.TownProfile);
        }

        [Restores(Panel, "DoRename")]
        public static void OpenRename(UIV_TownSelectPanel self, TownProfileInfo profile)
        {
            IUIStack.OpenPrimary<UIMenu_TownCreate>(menu =>
            {
                if (menu is UIMenu_TownCreate create) create.SetEdit(profile);
            });
        }
    }
}
