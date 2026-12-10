using Core.Input.Wrapper;
using Core.Managers;
using Core.Saving;
using Core.UI.Menus.TownSelect;
using Core.UI.Selectables;
using Core.UISelection;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredTownSelectItemCodex
    {
        private const string Item = "Core.UI.Menus.TownSelect.UIV_TownSelectItem";

        [Restores(Item, "AddBinds")]
        public static void AddBinds(UIV_TownSelectItem self)
        {
            self.Refresh();
            self.BindTarget.TownProfile.OnMetaDataLoaded.AddListener(self.EVENT_OnMetaDataLoaded);
        }

        [Restores(Item, "RemoveBinds")]
        public static void RemoveBinds(UIV_TownSelectItem self)
        {
            self.BindTarget.TownProfile.OnMetaDataLoaded.RemoveListener(self.EVENT_OnMetaDataLoaded);
        }

        [Restores(Item, "EVENT_OnMetaDataLoaded")]
        public static void MetadataLoaded(UIV_TownSelectItem self)
        {
            self.RefreshSaveImage();
        }

        [Restores(Item, "Refresh")]
        public static void Refresh(UIV_TownSelectItem self)
        {
            var activeProfile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
            self.m_townName.text = self.BindTarget.TownProfile.UIName;
            self.m_townType.Set(self.BindTarget.TownProfile.Data.WorldDataName);
            self.m_debugLabel.text = self.BindTarget.TownProfile.DirName;
            self.m_dateLabel.text = self.BindTarget.TownProfile.LastSaveMeta.DateTime.ToString("dd/MM/yyyy h:mm tt");
            self.m_isActiveProfile = self.BindTarget.TownProfile.Equals(activeProfile);
            self.m_activeContainer.SetActive(self.m_isActiveProfile);
            self.RefreshSaveImage();
            self.m_worldDataIcon.sprite = self.BindTarget.TownProfile.Data.WorldDataIcon;
        }

        [Restores(Item, "RefreshSaveImage")]
        public static void RefreshImage(UIV_TownSelectItem self)
        {
            self.m_lastSaveIcon.texture = self.BindTarget.TownProfile.LastSaveMeta.Icon
                ? self.BindTarget.TownProfile.LastSaveMeta.Icon
                : self.BindTarget.TownProfile.Data.WorldDataTexture;
        }

        [Restores(Item, "CreateInternal")]
        public static void Create(UIV_TownSelectItem self)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.CreateInternal(self);
        }

        [Restores(Item, "RegisterEventsInternal")]
        public static void Register(UIV_TownSelectItem self)
        {
            SelectionManager.Instance.OnSelectionChanged.AddListener(self.EVENT_OnSelectionChanged);
            self.Button.OnSelected.AddListener(self.EVENT_OnSelected);
            self.Button.OnHover.AddListener(self.EVENT_OnSelected);
            self.m_renameButton.OnSubmitted.AddListener(self.EVENT_OnRename);
            self.m_deleteButton.OnSubmitted.AddListener(self.EVENT_OnDelete);
        }

        [Restores(Item, "DeregisterEventsInternal")]
        public static void Deregister(UIV_TownSelectItem self)
        {
            SelectionManager.Instance.OnSelectionChanged.RemoveListener(self.EVENT_OnSelectionChanged);
            self.Button.OnSelected.RemoveListener(self.EVENT_OnSelected);
            self.Button.OnHover.RemoveListener(self.EVENT_OnSelected);
            self.m_renameButton.OnSubmitted.RemoveListener(self.EVENT_OnRename);
            self.m_deleteButton.OnSubmitted.RemoveListener(self.EVENT_OnDelete);
        }

        [Restores(Item, "EVENT_OnSelectionChanged")]
        public static void SelectionChanged(UIV_TownSelectItem self, ELocalPlayerId player,
            GameObject previous, GameObject next)
        {
            if (player != self.OwnerPlayerId)
            {
                return;
            }
            if (previous == self.gameObject)
            {
                self.m_deleteButton.Deactivate(false);
                self.m_renameButton.Deactivate(false);
            }
            else if (next == self.gameObject)
            {
                if (self.m_isActiveProfile)
                {
                    self.m_deleteButton.Deactivate(false);
                }
                else
                {
                    self.m_deleteButton.Activate(false);
                }
                self.m_renameButton.Activate(false);
            }
        }

        [Restores(Item, "EVENT_OnSelected")]
        public static void Selected(UIV_TownSelectItem self, UIS_Button button, bool selected)
        {
            self.RefreshButtonVisibility(selected);
        }

        [Restores(Item, "RefreshButtonVisibility")]
        public static void Visibility(UIV_TownSelectItem self, bool selected)
        {
            if (selected && !self.m_isActiveProfile)
            {
                self.m_deleteButton.Activate(false);
            }
            else
            {
                self.m_deleteButton.Deactivate(false);
            }
            if (selected)
            {
                self.m_renameButton.Activate(false);
            }
            else
            {
                self.m_renameButton.Deactivate(false);
            }
        }
    }
}
