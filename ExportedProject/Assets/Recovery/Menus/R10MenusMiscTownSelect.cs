// Round 10 (menusmisc): remaining delete flow of Core.UI.Menus.TownSelect.* restored from native code.
using Core.Localization;
using Core.Managers;
using Core.Platform;
using Core.Saving;
using Core.UI;
using Core.UI.Menus.Prompt;
using Core.UI.Menus.TownSelect;
using UnityEngine.InputSystem;
using Menu = Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscTownSelect
    {
        const string TMenu = "Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect";
        const string TItem = "Core.UI.Menus.TownSelect.UIV_TownSelectItem";
        const string TVert = "Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical";
        const string TPanel = "Core.UI.Menus.TownSelect.UIV_TownSelectPanel";

        // ------------------------------------------------------------------ Switch.UIMenu_TownSelect

        [Restores(TMenu, "EVENT_OnDeleteSuccess")]
        public static void Menu_EVENT_OnDeleteSuccess(Menu self)
        {
            self.m_fullContainer.SetActive(self.m_mode != Menu.EMode.NewGame ? false : !self.HasFreeSlots);
            if (self.m_lastSelected != null)
            {
                self.m_lastSelected.m_deleteButton.Deactivate(false);
                self.m_lastSelected.m_renameButton.Deactivate(false);
            }
        }

        [Restores(TMenu, "EVENT_OnDelete")]
        public static bool Menu_EVENT_OnDelete(Menu self, InputAction.CallbackContext a_context)
        {
            if (self.m_lastSelected == null)
                return false;
            self.m_lastSelected.TryDelete(); // approx: inlined UIV_TownSelectItem_Vertical.TryDelete
            return true;
        }

        // ------------------------------------------------------------------ UIV_TownSelectItem

        [Restores(TItem, "EVENT_OnDelete")]
        public static void Item_EVENT_OnDelete(UIV_TownSelectItem self)
        {
            self.BindTarget.Panel.DoDelete(self.BindTarget.TownProfile);
        }

        // ------------------------------------------------------------------ UIV_TownSelectItem_Vertical

        [Restores(TVert, "EVENT_OnDelete")]
        public static void Vert_EVENT_OnDelete(UIV_TownSelectItem_Vertical self)
        {
            UIMenu_Prompt.CreateOkCancelPrompt(new LocalizedString("UI/TownProfile/DeleteConfirm"), self.CALLBACK_OnDeletePrompt);
        }

        [Restores(TVert, "CALLBACK_OnDeletePrompt")]
        public static void Vert_CALLBACK_OnDeletePrompt(UIV_TownSelectItem_Vertical self, int a_result)
        {
            if (a_result != 0)
                return;
            SingletonManager<LoadSaveManager>.Instance.DeleteTownProfile(self.m_profileInfo, self.EVENT_OnDeleteFailed, self.EVENT_OnDeleteSuccess);
        }

        [Restores(TVert, "EVENT_OnDeleteSuccess")]
        public static void Vert_EVENT_OnDeleteSuccess(UIV_TownSelectItem_Vertical self)
        {
            self.m_profileInfo.OnMetaDataLoaded.RemoveListener(self.EVENT_OnMetaDataLoaded); // native inlines RemoveListener
            self.m_profileInfo = null;
            self.m_emptyContainer.SetActive(true);
            self.m_filledContainer.SetActive(false);
            if (self.OnDeleteSuccess != null)
                self.OnDeleteSuccess.Invoke();
        }

        [Restores(TVert, "TryDelete")]
        public static void Vert_TryDelete(UIV_TownSelectItem_Vertical self)
        {
            if (self.m_isActiveProfile)
                return;
            if (self.m_deleteButton.m_active != UIBehaviour.ETransitioningState.True)
                return;
            // inlined EVENT_OnDelete
            UIMenu_Prompt.CreateOkCancelPrompt(new LocalizedString("UI/TownProfile/DeleteConfirm"), self.CALLBACK_OnDeletePrompt);
        }

        // ------------------------------------------------------------------ UIV_TownSelectPanel

        [Restores(TPanel, "EVENT_OnDelete")]
        public static bool Panel_EVENT_OnDelete(UIV_TownSelectPanel self, InputAction.CallbackContext a_context)
        {
            UIV_TownSelectItem.Data selected = self.m_list.Selected;
            if (selected == null)
                return false;
            self.DoDelete(selected.TownProfile);
            return true;
        }

        [Restores(TPanel, "OnDelete")]
        public static void Panel_OnDelete(UIV_TownSelectPanel self, UIV_TownSelectItem a_item)
        {
            self.DoDelete(a_item.BindTarget.TownProfile);
        }

        [Restores(TPanel, "DoDelete")]
        public static void Panel_DoDelete(UIV_TownSelectPanel self, TownProfileInfo a_info)
        {
            if (self.m_pendingDelete != null)
                return;
            self.m_pendingDelete = a_info;
            UIMenu_Prompt.CreateOkCancelPrompt(self.m_deletePrompt, self.CALLBACK_OnDeletePrompt);
        }

        [Restores(TPanel, "CALLBACK_OnDeletePrompt")]
        public static void Panel_CALLBACK_OnDeletePrompt(UIV_TownSelectPanel self, int a_result)
        {
            if (self.m_pendingDelete == null)
                return;
            TownProfileInfo info = self.m_pendingDelete;
            self.m_pendingDelete = null;
            if (a_result != 0)
                return;
            SingletonManager<LoadSaveManager>.Instance.DeleteTownProfile(info, self.EVENT_OnDeleteFailed, self.EVENT_OnDeleteSuccess);
        }

        [Restores(TPanel, "EVENT_OnDeleteSuccess")]
        public static void Panel_EVENT_OnDeleteSuccess(UIV_TownSelectPanel self)
        {
            self.Refresh();
        }
    }
}
