using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Saving;
using Core.UI;
using Core.UI.Menus.TownSelect;
using Core.UISelection;

namespace GGT.Recovery.States
{
    public static class RestoredTownSelectPanelCodex
    {
        private const string Panel = "Core.UI.Menus.TownSelect.UIV_TownSelectPanel";

        [Restores(Panel, ".ctor")]
        public static void Construct(UIV_TownSelectPanel self)
        {
            self.m_data = new List<UIV_TownSelectItem.Data>();
        }

        [Restores(Panel, "get_ContentsHeight")]
        public static float Height(UIV_TownSelectPanel self)
        {
            return self.m_list.Height;
        }

        [Restores(Panel, "OnActivateInternal")]
        public static void Activate(UIV_TownSelectPanel self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.OnActivateInternal(self, saveDesiredState);
            self.Refresh();
        }

        [Restores(Panel, "OnDeactivateInternal")]
        public static void Deactivate(UIV_TownSelectPanel self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.OnDeactivateInternal(self, saveDesiredState);
            self.m_pendingDelete = null;
        }

        [Restores(Panel, "ConsumeCancel")]
        public static bool ConsumeCancel(UIV_TownSelectPanel self)
        {
            return self.m_pendingDelete != null || (int)self.GameMenu.m_parent.m_focus != 2;
        }

        [Restores(Panel, "Refresh")]
        public static void Refresh(UIV_TownSelectPanel self)
        {
            self.m_mode = UIV_TownSelectPanel.EMode.Display;
            self.m_list.Clear();
            self.m_data.Clear();
            foreach (var profile in SingletonManager<LoadSaveManager>.Instance.m_townProfiles)
            {
                if (profile.Equals(SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile))
                {
                    continue;
                }
                self.m_data.Add(new UIV_TownSelectItem.Data { TownProfile = profile, Panel = self });
            }
            self.m_data.Sort(self.DateFirstSort);
            if (SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile != null)
            {
                self.m_data.Insert(0, new UIV_TownSelectItem.Data
                {
                    TownProfile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile,
                    Panel = self
                });
            }
            self.m_list.Items.Clear(true);
            self.m_list.Populate(self.m_data, true);
        }

        [Restores(Panel, "DateFirstSort")]
        public static int CompareDate(UIV_TownSelectPanel self, UIV_TownSelectItem.Data first,
            UIV_TownSelectItem.Data second)
        {
            return DateTime.Compare(second.TownProfile.LastSaveMeta.DateTime, first.TownProfile.LastSaveMeta.DateTime);
        }

        [Restores(Panel, "Select")]
        public static void Select(UIV_TownSelectPanel self)
        {
            self.m_list.Items?.ResumeSelection();
        }

        [Restores(Panel, "RegisterEventsInternal")]
        public static void Register(UIV_TownSelectPanel self)
        {
            self.m_list.OnItemSubmitted.AddListener(self.INPUT_OnSlotSubmitted);
            SelectionManager.Instance.OnSelectionChanged.AddListener(self.EVENT_OnSelectionChanged);
            var actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(ReferenceEquals(self.m_renameAction, null) ? null : self.m_renameAction.action,
                self.EVENT_OnRename, (PlayerInputActions.EEventType)4, true);
            actions.AddEventListener(ReferenceEquals(self.m_deleteAction, null) ? null : self.m_deleteAction.action,
                self.EVENT_OnDelete, (PlayerInputActions.EEventType)4, true);
        }

        [Restores(Panel, "DeregisterEventsInternal")]
        public static void Deregister(UIV_TownSelectPanel self)
        {
            self.m_list.OnItemSubmitted.RemoveListener(self.INPUT_OnSlotSubmitted);
            SelectionManager.Instance.OnSelectionChanged.RemoveListener(self.EVENT_OnSelectionChanged);
            var actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(ReferenceEquals(self.m_renameAction, null) ? null : self.m_renameAction.action,
                self.EVENT_OnRename, (PlayerInputActions.EEventType)4, true);
            actions.RemoveEventListener(ReferenceEquals(self.m_deleteAction, null) ? null : self.m_deleteAction.action,
                self.EVENT_OnDelete, (PlayerInputActions.EEventType)4, true);
        }

        [Restores(Panel, "INPUT_OnSlotSubmitted")]
        public static void Submit(UIV_TownSelectPanel self, UIV_TownSelectItem.Data data)
        {
            if (ReferenceEquals(SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile, data.TownProfile))
            {
                return;
            }
            SingletonManager<LoadSaveManager>.Instance.SetActiveTownProfile(data.TownProfile, null, null);
            self.GameMenu.RefreshProfile();
            self.GameMenu.TryClose();
            self.m_list.RefreshAll();
        }

        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectList", "RefreshAll")]
        public static void RefreshAll(UIV_TownSelectList self)
        {
            foreach (var visual in self.Items.Group)
            {
                if (visual is UIV_TownSelectItem item)
                {
                    item.Refresh();
                }
            }
        }
    }
}
