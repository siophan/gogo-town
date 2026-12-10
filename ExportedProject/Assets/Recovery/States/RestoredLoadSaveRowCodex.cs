using Core.Input.Wrapper;
using Core.Localization;
using Core.Saving;
using Core.UI.Menus.LoadSave;
using Core.UI.Selectables;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSaveRowCodex
    {
        private const string Target = "Core.UI.Menus.LoadSave.UIV_LoadSaveItem";

        [Restores(Target, "get_CanDelete")]
        public static bool CanDelete(UIV_LoadSaveItem self)
        {
            return self.BindTarget.Ref.Index != -1 && !self.BindTarget.Ref.IsAutoSave;
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIV_LoadSaveItem self)
        {
            self.Button.OnSelected.AddListener(self.EVENT_OnSelected);
            self.Button.OnHover.AddListener(self.EVENT_OnSelected);
            self.m_deleteContainer.OnSubmitted.AddListener(self.EVENT_OnDeleted);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_LoadSaveItem self)
        {
            self.Button.OnSelected.RemoveListener(self.EVENT_OnSelected);
            self.Button.OnHover.RemoveListener(self.EVENT_OnSelected);
            self.m_deleteContainer.OnSubmitted.RemoveListener(self.EVENT_OnDeleted);
        }

        [Restores(Target, "EVENT_OnSelected")]
        public static void Selected(UIV_LoadSaveItem self, UIS_Button button, bool isSelected)
        {
            if (isSelected && self.CanDelete)
            {
                self.m_deleteContainer.Activate(false);
            }
            else
            {
                self.m_deleteContainer.Deactivate(false);
            }
        }

        [Restores(Target, "AddBinds")]
        public static void AddBinds(UIV_LoadSaveItem self)
        {
            int slotIndex = self.BindTarget.Ref.Index;
            self.m_filledContainer.SetActive(slotIndex != -1);
            self.m_unfilledContainer.SetActive(slotIndex == -1);
            self.m_errorContainer.SetActive(slotIndex != -1 && (int)self.BindTarget.SaveData.ErrorCode != 0);
            if (self.m_errorContainer.activeSelf)
            {
                var error = self.BindTarget.SaveData.ErrorCode;
                self.m_errorTitle.text = (int)error == 1
                    ? self.CorruptedFileString.GetTranslation(ELocalPlayerId.None)
                    : (int)error == 2
                        ? self.InvalidVersionString.GetTranslation(ELocalPlayerId.None)
                        : string.Format("ErrorCode: {0}", error);
            }
            self.Button.interactable = true;
            if (slotIndex == -1)
            {
                var slots = LoadSaveManager.Instance.m_saveSlots;
                int freeIndex = -1;
                for (int index = 0; index < slots.Length; index++)
                {
                    if ((int)slots[index].SlotType == 1 || (int)slots[index].ErrorCode == 3)
                    {
                        freeIndex = index;
                        break;
                    }
                }
                if (freeIndex >= 0)
                {
                    self.m_unfilledTitle.text = self.EmptySlotString.GetTranslation(ELocalPlayerId.None);
                    return;
                }
                self.m_unfilledTitle.text = self.FullSlotsString.GetTranslation(ELocalPlayerId.None);
                self.Button.interactable = false;
                return;
            }
            self.m_autoSaveContainer.SetActive(self.BindTarget.Ref.IsAutoSave);
            self.m_image.texture = self.BindTarget.SaveData.Icon ? self.BindTarget.SaveData.Icon : self.ErrorIconTexture;
            self.m_titleLabel.text = self.BindTarget.DisplayName;
            self.m_leaderboardLabel.text = self.BindTarget.SaveData.LeaderboardPosition.ToString();
            self.m_residentLabel.text = self.BindTarget.SaveData.TownieCount.ToString();
            self.m_timeLabel.text = LocalizationUtils.FormatDate(
                self.BindTarget.SaveData.Day,
                self.BindTarget.SaveData.Hour,
                self.BindTarget.SaveData.Minute);
        }
    }
}
