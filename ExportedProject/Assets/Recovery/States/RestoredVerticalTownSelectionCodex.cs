using System;
using System.Collections.Generic;
using Core.Localization;
using Core.Input.Wrapper;
using UnityEngine.InputSystem;
using Core.Managers;
using Core.Platform;
using Core.Saving;
using Core.UI;
using Core.UI.Menus.TownCreate;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using GGT.Recovery.Menus;
using GGT.Recovery.UI;
using Row = Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical;
using Menu = Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect;

namespace GGT.Recovery.States
{
    public static class RestoredVerticalTownSelectionCodex
    {
        const string Item = "Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical";
        const string Panel = "Core.UI.Menus.TownSelect.Switch.UIMenu_TownSelect";

        [Restores(Item, ".ctor")]
        public static void InitRow(Row self) => self.OnDeleteSuccess = new Callback();

        [Restores(Item, "CreateInternal")]
        public static void CreateRow(Row self) => RestoredUIVisualBase.CreateInternal(self);

        [Restores(Item, "OnReturnToPoolInternal")]
        public static void ReturnRow(Row self)
        {
            RestoredGameMenu.WrapperOnReturnToPoolInternal(self);
            self.OnDeleteSuccess.Clear();
        }

        [Restores(Item, "Bind")]
        public static void Bind(Row self, TownProfileInfo profile)
        {
            self.m_deleteButton.Deactivate(false);
            self.m_renameButton.Deactivate(false);
            self.m_profileInfo = profile;
            self.m_emptyContainer.SetActive(profile == null);
            self.m_filledContainer.SetActive(profile != null);
            if (profile == null) return;
            profile.OnMetaDataLoaded.AddListener(self.EVENT_OnMetaDataLoaded);
            self.Refresh();
        }

        [Restores(Item, "RemoveBind")]
        public static void RemoveBind(Row self)
        {
            if (self.m_profileInfo == null) return;
            self.m_profileInfo.OnMetaDataLoaded.RemoveListener(self.EVENT_OnMetaDataLoaded);
            self.m_profileInfo = null;
        }

        [Restores(Item, "EVENT_OnMetaDataLoaded")]
        public static void OnMetadata(Row self) => self.RefreshSaveImage();

        [Restores(Item, "RefreshSaveImage")]
        public static void RefreshImage(Row self)
        {
            var profile = self.m_profileInfo;
            if (profile == null) return;
            self.m_lastSaveIcon.texture = profile.LastSaveMeta.Icon ? profile.LastSaveMeta.Icon : profile.Data.WorldDataTexture;
        }

        [Restores(Item, "Refresh")]
        public static void Refresh(Row self)
        {
            var active = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
            var profile = self.m_profileInfo;
            self.m_townName.text = profile.UIName;
            self.m_townType.Set(profile.Data.WorldDataName);
            var meta = profile.LastSaveMeta;
            bool hasSave = meta.WorldDataGUID.IsValid();
            self.m_activeSaveContainer.SetActive(hasSave);
            if (hasSave)
            {
                self.m_activeSaveLeaderboardLabel.text = meta.LeaderboardPosition.ToString();
                self.m_activeSaveResidentLabel.text = meta.TownieCount.ToString();
                self.m_activeSaveTimeLabel.text = LocalizationUtils.FormatDate(meta.Day, meta.Hour, meta.Minute);
            }
            self.m_dateLabel.text = meta.DateTime.ToString("dd/MM/yyyy h:mm tt");
            self.m_isActiveProfile = profile.Equals(active);
            self.m_activeContainer.SetActive(self.m_isActiveProfile);
            self.RefreshSaveImage();
        }

        [Restores(Item, "RefreshButtonVisibility")]
        public static void RefreshButtons(Row self, bool selected)
        {
            if (self.m_profileInfo != null && selected)
            {
                if (self.m_isActiveProfile) self.m_deleteButton.Deactivate(false);
                else self.m_deleteButton.Activate(false);
                self.m_renameButton.Activate(false);
            }
            else
            {
                self.m_deleteButton.Deactivate(false);
                self.m_renameButton.Deactivate(false);
            }
        }

        [Restores(Item, "RegisterEventsInternal")]
        public static void RegisterRow(Row self)
        {
            RestoredGameMenu.WrapperRegisterEventsInternal(self);
            self.m_renameButton.OnSubmitted.AddListener(self.EVENT_OnRename);
            self.m_deleteButton.OnSubmitted.AddListener(self.EVENT_OnDelete);
        }

        [Restores(Item, "DeregisterEventsInternal")]
        public static void DeregisterRow(Row self)
        {
            RestoredGameMenu.WrapperDeregisterEventsInternal(self);
            self.m_renameButton.OnSubmitted.RemoveListener(self.EVENT_OnRename);
            self.m_deleteButton.OnSubmitted.RemoveListener(self.EVENT_OnDelete);
            self.RemoveBind();
        }

        [Restores(Item, "EVENT_OnRename")]
        public static void OnRename(Row self)
        {
            IUIStack.OpenPrimary<UIMenu_TownCreate>(menu =>
            {
                if (menu is UIMenu_TownCreate create) create.SetEdit(self.m_profileInfo);
            });
        }

        [Restores(Item, "TryRename")]
        public static void TryRename(Row self)
        {
            if (self.m_renameButton.m_active == UIBehaviour.ETransitioningState.True) self.EVENT_OnRename();
        }

        [Restores(Panel, ".ctor")]
        public static void InitMenu(Menu self) => self.m_visuals = new List<Row>();

        [Restores(Panel, "CreateInternal")]
        public static void CreateMenu(Menu self)
        {
            RestoredUIMenuController.CreateInternal(self);
            self.m_selectionGroup = new UISelectionGroup<Row>(self.OwnerPlayerId, self.m_itemContainer, false, null);
        }

        [Restores(Panel, "RegisterEventsInternal")]
        public static void RegisterMenu(Menu self)
        {
            RestoredUIMenuController.RegisterEventsInternal(self);
            self.m_selectionGroup.RegisterEvents(true);
            var actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(self.m_renameAction?.action, self.EVENT_OnRename, (PlayerInputActions.EEventType)4, true);
            actions.AddEventListener(self.m_deleteAction?.action, self.EVENT_OnDelete, (PlayerInputActions.EEventType)4, true);
        }

        [Restores(Panel, "DeregisterEventsInternal")]
        public static void DeregisterMenu(Menu self)
        {
            RestoredUIMenuController.DeregisterEventsInternal(self);
            self.m_selectionGroup.DeregisterEvents();
            var actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(self.m_renameAction?.action, self.EVENT_OnRename, (PlayerInputActions.EEventType)4, true);
            actions.RemoveEventListener(self.m_deleteAction?.action, self.EVENT_OnDelete, (PlayerInputActions.EEventType)4, true);
        }

        [Restores(Panel, "EVENT_OnRename")]
        public static bool OnRenameAction(Menu self, InputAction.CallbackContext context)
        {
            if (!self.m_lastSelected) return false;
            self.m_lastSelected.TryRename();
            return true;
        }

        [Restores(Panel, "SetNewGame")]
        public static void SetNewGame(Menu self) => self.m_mode = Menu.EMode.NewGame;

        [Restores(Panel, "SetChangeProfile")]
        public static void SetChange(Menu self) => self.m_mode = Menu.EMode.ChangeProfile;

        [Restores(Panel, "get_HasFreeSlots")]
        public static bool HasFreeSlots(Menu self)
        {
            foreach (var row in self.m_visuals)
                if (row.m_profileInfo == null) return true;
            return false;
        }

        [Restores(Panel, "CreateVisualForSlot")]
        public static void CreateSlot(Menu self, TownProfileInfo profile)
        {
            var row = self.CreatePooledChild(self.m_slotPrefab, self.m_itemContainer);
            row.Bind(profile);
            row.OnSubmitted.AddListener(self.EVENT_OnSubmitted);
            row.OnHover.AddListener(self.EVENT_OnHover);
            row.OnSelected.AddListener(self.EVENT_OnSelected);
            row.OnDeleteSuccess.AddListener(self.EVENT_OnDeleteSuccess);
            self.m_visuals.Add(row);
        }

        [Restores(Panel, "DateFirstSort")]
        public static int DateFirst(Menu self, TownProfileInfo first, TownProfileInfo second)
            => DateTime.Compare(second.LastSaveMeta.DateTime, first.LastSaveMeta.DateTime);

        [Restores(Panel, "OnActivateInternal")]
        public static void Activate(Menu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            switch (self.m_mode)
            {
                case Menu.EMode.NewGame: self.m_headingLabel.Set(self.m_newGameHeading); break;
                case Menu.EMode.ChangeProfile: self.m_headingLabel.Set(self.m_changeProfileHeading); break;
                default: throw new ArgumentOutOfRangeException();
            }
            self.m_firstEntry = true;
            self.m_lastSelected = null;
            var profiles = SingletonManager<LoadSaveManager>.Instance.m_townProfiles;
            int slots = LoadSaveManager.MaxProfileCount > 0 ? LoadSaveManager.MaxProfileCount : profiles.Count;
            using (ThreadSafeListPool<TownProfileInfo>.Get(out List<TownProfileInfo> sorted))
            {
                sorted.AddRange(profiles);
                sorted.Sort(self.DateFirstSort);
                for (int i = 0; i < slots; i++) self.CreateVisualForSlot(i < sorted.Count ? sorted[i] : null);
                UINavigationHelper.HorizontalNavigation(self.m_visuals, row => row.Button);
                self.m_fullContainer.SetActive(self.m_mode == Menu.EMode.NewGame && !self.HasFreeSlots);
            }
        }

        [Restores(Panel, "OnDeactivateInternal")]
        public static void Deactivate(Menu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnDeactivateInternal(self, saveDesiredState);
            self.ReturnAllChildren(self.m_slotPrefab, ref self.m_visuals);
        }

        [Restores(Panel, "EVENT_OnHover")]
        public static void OnHover(Menu self, UIV_ButtonWrapper item, bool hovered)
        {
            if (hovered && item is Row row) self.RefreshActiveSelection(row);
        }

        [Restores(Panel, "EVENT_OnSelected")]
        public static void OnSelected(Menu self, UIV_ButtonWrapper item, bool selected)
        {
            if (selected && item is Row row) self.RefreshActiveSelection(row);
        }

        [Restores(Panel, "RefreshActiveSelection")]
        public static void RefreshSelection(Menu self, Row row)
        {
            if (self.m_lastSelected == row) return;
            if (self.m_lastSelected) self.m_lastSelected.RefreshButtonVisibility(false);
            self.m_lastSelected = row;
            row.RefreshButtonVisibility(true);
        }
    }
}
