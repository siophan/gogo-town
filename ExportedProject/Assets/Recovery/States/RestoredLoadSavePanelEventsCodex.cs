using Core.Input.Wrapper;
using Core.Saving;
using Core.UI.Menus.LoadSave;
using Core.UI.Menus.Prompt;
using Core.UISelection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSavePanelEventsCodex
    {
        private const string Panel = "Core.UI.Menus.LoadSave.UIV_LoadSavePanel";

        [Restores(Panel, "RegisterEventsInternal")]
        public static void Register(UIV_LoadSavePanel self)
        {
            self.m_loadSaveList.OnItemSubmitted.AddListener(self.INPUT_OnSlotSubmitted);
            var actions = self.OwnerPlayer.m_actions;
            self.OwnerPlayer.m_actions.AddEventListener(self.m_deleteAction.action, self.EVENT_OnDeleteAction, (PlayerInputActions.EEventType)0, false);
            actions.EnableMap(actions.InputActions.UI_LoadSave.Get().id);
            SelectionManager.Instance.OnSelectionChanged.AddListener(self.EVENT_OnSelectionChanged);
            LoadSaveManager.Instance.OnMetaComplete.AddListener(self.Refresh);
        }

        [Restores(Panel, "DeregisterEventsInternal")]
        public static void Deregister(UIV_LoadSavePanel self)
        {
            self.m_loadSaveList.OnItemSubmitted.RemoveListener(self.INPUT_OnSlotSubmitted);
            var actions = self.OwnerPlayer.m_actions;
            self.OwnerPlayer.m_actions.RemoveEventListener(self.m_deleteAction.action, self.EVENT_OnDeleteAction, (PlayerInputActions.EEventType)0, false);
            actions.DisableMap(actions.InputActions.UI_LoadSave.Get().id);
            SelectionManager.Instance.OnSelectionChanged.RemoveListener(self.EVENT_OnSelectionChanged);
            LoadSaveManager.Instance.OnMetaComplete.RemoveListener(self.Refresh);
        }

        [Restores(Panel, "EVENT_OnSelectionChanged")]
        public static void SelectionChanged(UIV_LoadSavePanel self, ELocalPlayerId player, GameObject previous, GameObject next)
        {
            if (!next || !self.m_loadSaveList) return;
            var item = next.GetComponent<UIV_LoadSaveItem>();
            if (item && item.BindTarget != null && item.BindTarget.Ref.Index == -1 &&
                LoadSaveManager.Instance.GetNextValidSaveSlot() < 0)
                self.m_loadSaveList.Items.Select(1);
        }

        [Restores(Panel, "EVENT_OnDeleteAction")]
        public static bool DeleteAction(UIV_LoadSavePanel self, InputAction.CallbackContext context)
        {
            if (!context.performed || (int)self.m_parent.m_focus != 2 || self.m_loadSaveList.Selected == null)
                return false;
            self.m_pendingDelete = self.m_loadSaveList.Selected;
            UIMenu_Prompt.CreateOkCancelPrompt(self.m_deletePrompt, self.CALLBACK_OnDeletePrompt);
            return true;
        }

        [Restores(Panel, "TryDeleteSlot")]
        public static void TryDeleteSlot(UIV_LoadSavePanel self, UIV_LoadSaveItem item)
        {
            self.m_pendingDelete = item.BindTarget;
            UIMenu_Prompt.CreateOkCancelPrompt(self.m_deletePrompt, self.CALLBACK_OnDeletePrompt);
        }

        [Restores(Panel, "OnDeleteItem")]
        public static bool DeleteItem(UIV_LoadSavePanel self)
        {
            var row = self.m_pendingDelete;
            if (row == null || row.Ref.Index == -1) return false;
            LoadSaveManager.Instance.Delete(row.Ref);
            self.Refresh();
            return true;
        }

        [Restores(Panel, "CALLBACK_OnDeletePrompt")]
        public static void ConfirmDelete(UIV_LoadSavePanel self, int result)
        {
            if (result == 0) self.OnDeleteItem();
            self.m_pendingDelete = null;
        }
    }
}
