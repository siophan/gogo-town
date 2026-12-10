using System;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.LoadSave;
using Core.UI.Menus.Prompt;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSavePanelActionsCodex
    {
        private const string Panel = "Core.UI.Menus.LoadSave.UIV_LoadSavePanel";

        [Restores(Panel, "get_ContentsHeight")]
        public static float Height(UIV_LoadSavePanel self) => self.m_loadSaveList.Height;

        [Restores(Panel, "Select")]
        public static void Select(UIV_LoadSavePanel self) => self.m_loadSaveList.ResumeSelection();

        [Restores(Panel, "INPUT_OnSlotSubmitted")]
        public static void Submit(UIV_LoadSavePanel self, UIV_LoadSaveItem.Data row)
        {
            switch (self.m_mode)
            {
                case UIV_LoadSavePanel.EMode.None:
                    return;
                case UIV_LoadSavePanel.EMode.Save:
                    if (row.Ref.Index < 0 && LoadSaveManager.Instance.GetNextValidSaveSlot() < 0) return;
                    UIMenu_Prompt.Create(new LocalizedString("LoadSave/Save/Pending"), null, null, null);
                    LoadSaveManager.Instance.SaveComplete.AddListener(self.EVENT_OnSaveComplete);
                    LoadSaveManager.Instance.Save(row.Ref);
                    return;
                case UIV_LoadSavePanel.EMode.Load:
                    if (!row.SaveData.CanLoad) return;
                    LoadSaveManager.Instance.BeginLoad(row.Ref);
                    self.GameMenu.TryClose();
                    UIManager.Instance.Close(self.GameMenu.m_parent);
                    ResumeIfPaused();
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Panel, "EVENT_OnSaveComplete")]
        public static void SaveComplete(UIV_LoadSavePanel self, bool success)
        {
            LoadSaveManager.Instance.SaveComplete.RemoveListener(self.EVENT_OnSaveComplete);
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
            if (success)
                UIMenu_Prompt.CreateAlert(new LocalizedString("LoadSave/Save/Success"), self.EVENT_OnPopupClosed);
            else
                UIMenu_Prompt.CreateAlert(new LocalizedString("LoadSave/Save/Failed"), self.EVENT_OnPopupClosedFailed);
        }

        [Restores(Panel, "EVENT_OnPopupClosed")]
        public static void Dismiss(UIV_LoadSavePanel self, int result)
        {
            self.GameMenu.TryClose();
            ResumeIfPaused();
        }

        private static void ResumeIfPaused()
        {
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Pause)
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run>();
        }
    }
}
