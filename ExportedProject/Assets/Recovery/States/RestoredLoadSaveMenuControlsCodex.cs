using System;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.LoadSave;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSaveMenuControlsCodex
    {
        private const string Menu = "Core.UI.Menus.LoadSave.UIMenu_LoadSave";
        private const string Panel = "Core.UI.Menus.LoadSave.UIV_LoadSavePanel";

        [Restores(Menu, "SetSaveMode")]
        public static void SaveMode(UIMenu_LoadSave self) => self.m_mode = UIMenu_LoadSave.EMode.Save;

        [Restores(Menu, "SetLoadMode")]
        public static void LoadMode(UIMenu_LoadSave self) => self.m_mode = UIMenu_LoadSave.EMode.Load;

        [Restores(Panel, "SetSaveMode")]
        public static void SaveMode(UIV_LoadSavePanel self)
        {
            self.m_mode = UIV_LoadSavePanel.EMode.Save;
            self.Refresh();
        }

        [Restores(Panel, "SetLoadMode")]
        public static void LoadMode(UIV_LoadSavePanel self)
        {
            self.m_mode = UIV_LoadSavePanel.EMode.Load;
            self.Refresh();
        }

        [Restores(Menu, "Refresh")]
        public static void Refresh(UIMenu_LoadSave self)
        {
            self.m_loadSaveList.Clear();
            var rows = self.CollateData();
            self.m_loadSaveList.Populate(rows, true);
        }

        [Restores(Panel, "Refresh")]
        public static void Refresh(UIV_LoadSavePanel self)
        {
            self.m_loadSaveList.Clear();
            self.m_loadSaveList.Populate(self.CollateData(), true);
        }

        [Restores(Menu, "RegisterEventsInternal")]
        public static void Register(UIMenu_LoadSave self)
        {
            self.__base_RegisterEventsInternal();
            self.m_loadSaveList.OnItemSubmitted.AddListener(self.INPUT_OnSlotSubmitted);
            self.OwnerPlayer.m_actions.AddEventListener(self.m_backAction.action, self.INPUT_OnBack, (PlayerInputActions.EEventType)0, false);
        }

        [Restores(Menu, "DeregisterEventsInternal")]
        public static void Deregister(UIMenu_LoadSave self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_loadSaveList.OnItemSubmitted.RemoveListener(self.INPUT_OnSlotSubmitted);
            self.OwnerPlayer.m_actions.RemoveEventListener(self.m_backAction.action, self.INPUT_OnBack, (PlayerInputActions.EEventType)0, false);
        }

        [Restores(Menu, "INPUT_OnBack")]
        public static bool Back(UIMenu_LoadSave self, InputAction.CallbackContext context)
        {
            if (!context.performed) return false;
            UIManager.Instance.Close(self);
            return true;
        }

        [Restores(Menu, "INPUT_OnSlotSubmitted")]
        public static void Submit(UIMenu_LoadSave self, UIV_LoadSaveItem.Data row)
        {
            switch (self.m_mode)
            {
                case UIMenu_LoadSave.EMode.None:
                    break;
                case UIMenu_LoadSave.EMode.Save:
                    LoadSaveManager.Instance.Save(row.Ref);
                    UIManager.Instance.Close(self);
                    break;
                case UIMenu_LoadSave.EMode.Load:
                    if (!row.SaveData.CanLoad) return;
                    LoadSaveManager.Instance.BeginLoad(row.Ref);
                    UIManager.Instance.Close(self);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Pause)
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run>();
        }
    }
}
