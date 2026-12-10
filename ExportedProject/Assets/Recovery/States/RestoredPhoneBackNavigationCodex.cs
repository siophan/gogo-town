using Core.UI;
using Core.UI.Inventory;
using Core.UI.Menus.Phone.AppMenus;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneBackNavigationCodex
    {
        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_History", "TryBack")]
        public static bool BackFromHistory(UIMenu_PhoneApp_History menu)
        {
            if (menu.m_itemVisual.m_active != UIBehaviour.ETransitioningState.True)
                return true;
            menu.m_itemVisual.Deactivate(true);
            menu.m_groupVisual.Activate(true);
            return false;
        }

        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak", "TryBack")]
        public static bool BackFromCodeEntry(UIMenu_PhoneApp_Jailbreak menu)
        {
            if (menu.m_mode == UIMenu_PhoneApp_Jailbreak.EMode.Notification || menu.m_activeInput.Count == 0)
                return true;
            menu.Clear();
            return false;
        }

        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak", "Clear")]
        public static void ClearCodeEntry(UIMenu_PhoneApp_Jailbreak menu)
        {
            menu.ReturnAllChildren(menu.m_inputPrefab, ref menu.m_activeInput);
            menu.m_activeControls.Clear();
        }

        [Restores("Core.UI.Inventory.UIV_Inventory", "TryCancel")]
        public static bool CancelInventory(UIV_Inventory inventory) => inventory.m_activeMode.TryCancel();
    }
}
