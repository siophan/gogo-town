using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Categories;
using Core.Grids;
using Core.Level;
using Core.Localization;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.Utils;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // UIV_Inventory, part A: the methods the inventory modes call (ISIL UIV_Inventory.txt + objdis).
    // Fields: +0xC0 m_carousel, +0xC8 m_hoverInfo, +0xD0 m_resourcePanel, +0xD8 m_rebuyPanel, +0xE0 m_desirePanel,
    // +0xE8 m_itemContainer, +0x150 m_promptGroup, +0x460 m_modes, +0x468 m_activeMode, +0x4C8 m_currentModeIndex,
    // +0x510 ValidVisual, +0x518 Paused.
    // InventoryMode virtual slots (offset 0x138 + 16*slot): 5 IsInRange, 6 HideHover, 8 GetIndexForCurrent, 12 OnHover,
    // 13 NumItems, 15 RefreshQuantities, 17 MarkAsSeen, 18 GetName, 19 GetDescription, 33 OnCursorOrWorldPositionChanged,
    // 39 TryShowPanels, 40 GetOverrideGridPosition, 41 OnActivateInternal, 42 OnDeactivateInternal,
    // 43 RegisterEventListenersInternal, 45 DeregisterEventListenersInternal, 46 SetHoverVisual, 49 TryGetSubtitle, 50 HasSubGroup.
    public static class R8UIInvA {
        const string T = "Core.UI.Inventory.UIV_Inventory";

        [Restores(T, "PauseInventory")]
        public static void PauseInventory(UIV_Inventory self) {
            if (self.Paused) return;
            UIV_Inventory.__bf_Paused(self) = true;
            self.m_carousel.Deactivate(true);
            self.m_carouselContainer.SetActive(false);
            self.m_promptGroup.gameObject.SetActive(false);
            self.m_bottomRightPrompts.gameObject.SetActive(false);
            // inlined UIMenu_PlaceStructure.PauseCamera(true)
            (self.m_parent as UIMenu_PlaceStructure).m_cameraSolver.PauseInput(true);
        }

        [Restores(T, "ResumeInventory")]
        public static void ResumeInventory(UIV_Inventory self) {
            if (!self.Paused) return;
            UIV_Inventory.__bf_Paused(self) = false;
            self.m_carouselContainer.SetActive(true);
            self.m_carousel.Activate(true);
            self.m_promptGroup.gameObject.SetActive(true);
            self.m_bottomRightPrompts.gameObject.SetActive(true);
            // inlined UIMenu_PlaceStructure.PauseCamera(false)
            (self.m_parent as UIMenu_PlaceStructure).m_cameraSolver.PauseInput(false);
        }

        [Restores(T, "get_PlaceStructureMenu")]
        public static UIMenu_PlaceStructure get_PlaceStructureMenu(UIV_Inventory self) {
            return self.m_parent as UIMenu_PlaceStructure;
        }

        [Restores(T, "get_CursorScreenPos")]
        public static Vector3 get_CursorScreenPos(UIV_Inventory self) {
            Vector2 pos = ((UIMenu_PlaceStructure)self.m_parent).m_cursorScreenPos;
            return new Vector3(pos.x, pos.y, 0f);
        }

        [Restores(T, "get_SubTitleText")]
        public static LocalizedString get_SubTitleText(UIV_Inventory self) {
            return new LocalizedString("UI/Common/TitleAndSubTitle");
        }

        [Restores(T, "ShowInfo")]
        public static void ShowInfo(UIV_Inventory self, int a_index) {
            if (!self.m_activeMode.IsInRange(a_index)) {
                self.m_hoverInfo.Deactivate(true);
                self.ValidVisual.Clear(true, true);
                self.m_resourcePanel.Deactivate(true);
                self.m_rebuyPanel.Deactivate(true);
                self.m_desirePanel.Deactivate(true);
                self.m_promptGroup.Deactivate(true);
                self.m_itemContainer.Deactivate(true);
                return;
            }
            if (self.m_activeMode is IUIDMode uidMode) {
                InventoryCategorySO category = self.m_activeMode.m_category;
                self.m_selectionHistory[category] = uidMode.GetCurrentUID();
            }
            self.m_activeMode.SetHoverVisual(a_index);
            self.RefreshVisualPosition();
            self.m_itemTitleLabel.Set(self.m_activeMode.GetName(a_index), Core.Input.Wrapper.ELocalPlayerId.None);
            self.RefreshDescription(a_index);
            self.m_activeMode.MarkAsSeen(a_index);
            self.m_activeMode.OnHover(self.m_hoverInfo, a_index);
            if (self.m_activeMode.HideHover) self.m_hoverInfo.Deactivate(true);
            else self.m_hoverInfo.Activate(true);
            self.m_promptGroup.Activate(true);
            self.m_activeMode.TryShowPanels(a_index, self.m_resourcePanel, self.m_rebuyPanel, self.m_desirePanel);
            self.AlignPanels();
            InventoryMode mode = self.m_activeMode;
            if (mode is InventoryMode_Generic_Props props) {
                PropActorType prop = props.GetData(a_index);
                self.m_resourcePanel.Set(prop);
                self.m_desirePanel.Set(prop);
                if (self.m_itemContainer.TryShow(prop)) self.m_itemContainer.Activate(true);
                else self.m_itemContainer.Deactivate(true);
                return;
            }
            if (mode is InventoryMode_Move) return;
            self.m_resourcePanel.Deactivate(true);
            self.m_desirePanel.Deactivate(true);
            self.m_itemContainer.Deactivate(true);
        }

        [Restores(T, "SetPosition")]
        public static void SetPosition(UIV_Inventory self, Vector3 a_gridPosition, LevelData.Level a_level) {
            Vector3 prev = self.m_currentGridPosition;
            if (Math.Abs(prev.x - a_gridPosition.x) <= 0.01f && Math.Abs(prev.y - a_gridPosition.y) <= 0.01f
                && Math.Abs(prev.z - a_gridPosition.z) <= 0.01f && !self.m_positionDirty) return;
            Vector3 oldGridPosition = self.m_currentGridPosition;
            Vector2Int oldCoordinates = self.m_currentGridCoordinates;
            self.m_currentGridPosition = a_gridPosition;
            if (PositionModule.Component.TryGetGridPosition(a_gridPosition, a_level, out Vector2Int gridCoordinates)) {
                Vector2Int coordinates = gridCoordinates;
                if (self.m_activeMode != null
                    && self.m_activeMode.GetOverrideGridPosition(a_gridPosition, ref a_level, out Vector2Int overrideCoordinates))
                    coordinates = overrideCoordinates;
                self.m_currentGridCoordinates = coordinates;
                self.m_currentUnityCellPosition = GridManager.Instance.GridToUnityWorldSpace(a_level,
                    new Vector3(coordinates.x + 0.5f, 0f, coordinates.y + 0.5f));
                self.m_currentUnityPosition = GridManager.Instance.GridToUnityWorldSpace(a_level, self.m_currentGridPosition);
            }
            bool levelChanged = a_level != self.ActiveLevel;
            bool positionChanged = self.m_positionDirty || oldGridPosition != self.m_currentGridPosition;
            bool cellChanged = self.m_positionDirty || oldCoordinates != self.m_currentGridCoordinates;
            self.m_positionDirty = false;
            if (!levelChanged && !positionChanged && !cellChanged) return;
            if (levelChanged) UIV_Inventory.__bf_ActiveLevel(self) = a_level;
            self.ValidVisual.SetWorldPosition(self.m_currentGridPosition, self.m_currentUnityPosition, self.m_currentUnityCellPosition);
            if (self.m_activeMode != null) self.m_activeMode.OnCursorOrWorldPositionChanged();
            if (cellChanged) self.OnCursorCellChanged();
            if (positionChanged && self.m_activeMode is IActionMode actionMode) actionMode.OnNewWorldPosition();
            self.OnPositionUpdated();
        }

        [Restores(T, "SetPositionDirty")]
        public static void SetPositionDirty(UIV_Inventory self, bool a_refreshPositionImmediately) {
            self.m_positionDirty = true;
            if (a_refreshPositionImmediately) self.SetPosition(self.m_currentGridPosition, self.ActiveLevel);
        }

        [Restores(T, "SetMode")]
        public static void SetMode(UIV_Inventory self, InventoryMode a_mode) {
            if (self.m_activeMode == a_mode) return;
            List<InventoryMode> modes = self.m_modes;
            for (int i = 0; i < modes.Count; i++) {
                if (modes[i] == a_mode) {
                    self.m_categoryTabGroup.SetTab(i);
                    return;
                }
            }
        }

        [Restores(T, "SetMode")]
        public static void SetMode(UIV_Inventory self, int a_index) {
            InventoryMode active = self.m_activeMode;
            if (active != null && active.m_isActive) {
                // inlined InventoryMode.Deactivate()
                active.m_isActive = false;
                active.DeregisterEventListenersInternal();
                active.OnDeactivateInternal();
            }
            self.m_currentModeIndex = a_index;
            self.RefreshCarousel();
        }

        [Restores(T, "RefreshMode")]
        public static void RefreshMode(UIV_Inventory self) {
            self.RefreshVisualPosition();
            self.m_activeMode.RefreshQuantities(true);
            self.m_activeMode.OnHover(self.m_hoverInfo, self.m_activeMode.CurrentIndex);
        }

        [Restores(T, "RefreshItems")]
        public static void RefreshItems(UIV_Inventory self) {
            self.m_carousel.RefreshItems();
        }

        [Restores(T, "TryRefreshZones")]
        public static bool TryRefreshZones(UIV_Inventory self) {
            return self.TryRefreshZones(self.m_currentGridCoordinates);
        }

        [Restores(T, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIV_Inventory self, float a_deltaTime) {
            if (self.m_activeMode != null) self.m_activeMode.Update();
        }

        [Restores(T, "RefreshCarousel")]
        public static void RefreshCarousel(UIV_Inventory self) {
            string subtitle = null;
            self.m_activeMode = self.m_modes[self.m_currentModeIndex];
            self.m_activeCategory = self.m_activeMode.m_category;
            InventoryMode mode = self.m_activeMode;
            if (!mode.m_isActive) {
                // inlined InventoryMode.Activate()
                mode.m_isActive = true;
                mode.RegisterEventListenersInternal();
                mode.OnActivateInternal();
            }
            self.m_carousel.Refresh(self.m_activeMode.GetIndexForCurrent());
            self.UpdateCarouselVisibility();
            self.SetPromptForMode();
            InventoryCategorySO category = self.m_categoryTabGroup.m_tabs[self.m_currentModeIndex].Data as InventoryCategorySO;
            LocalizedString heading;
            if (!self.m_activeMode.TryGetSubtitle(out subtitle)) {
                heading = category.Title;
            } else {
                heading = new LocalizedString("UI/Common/TitleAndSubTitle"); // inlined get_SubTitleText
                heading.ClearParameters();
                heading.SetParameter("TITLE", category.Title);
                heading.SetParameter("SUBTITLE", subtitle);
            }
            self.m_sectionHeading.Set(heading, Core.Input.Wrapper.ELocalPlayerId.None);
            self.m_jumpToZonePrompt.Deactivate(true);
            self.m_showZonePropsPrompt.Deactivate(true);
            if (self.m_activeMode.HasSubGroup) {
                RectTransform container = self.m_carouselContainer.transform as RectTransform;
                container.DOAnchorPosY(self.m_defaultCarouselPosition + 10f, 0.3f, false);
                self.m_subBannerGroup.DOFade(1f, 0.3f);
            } else {
                RectTransform container = self.m_carouselContainer.transform as RectTransform;
                container.DOAnchorPosY(self.m_defaultCarouselPosition, 0.3f, false);
                self.m_subBannerGroup.DOFade(0f, 0.3f);
            }
        }

        [Restores(T, "SetPromptForMode")]
        public static void SetPromptForMode(UIV_Inventory self) {
            self.m_promptGroup.Clear();
            InventoryMode mode = self.m_activeMode;
            if (mode == null) return;
            if (mode is InventoryMode_Generic_Props props) { props.RefreshPrompt(self.m_promptGroup); return; }
            if (mode is InventoryMode_Generic_Dockables dockables) { dockables.RefreshPrompt(self.m_promptGroup); return; }
            // Terrain / Zones RefreshPrompt(g) is a tail call to OnCursorPositionChanged(g); native inlines it.
            if (mode is InventoryMode_Generic_Terrain terrain) { terrain.OnCursorPositionChanged(self.m_promptGroup); return; }
            if (mode is InventoryMode_Paint paint) { paint.RefreshPrompt(self.m_promptGroup); return; }
            if (mode is InventoryMode_Generic_Zones zones) zones.OnCursorPositionChanged(self.m_promptGroup);
        }

        [Restores(T, "GetMode")]
        public static TMode GetMode<TMode>(UIV_Inventory self) where TMode : InventoryMode {
            foreach (InventoryMode mode in self.m_modes) {
                if (mode is TMode typed) return typed;
            }
            return null;
        }

        [Restores(T, "TryJumpTo")]
        public static void TryJumpTo<TActor>(UIV_Inventory self, int a_actorId, TActor a_actorType) where TActor : ActorType {
            if (a_actorType == null) return;
            if (a_actorType is PropActorType prop) {
                InventoryMode_Generic_Props mode = self.GetMode<InventoryMode_Generic_Props>();
                // inlined InventoryMode_Generic_ActorType`4.JumpTo
                if (mode.TrySelect(prop, null)) mode.Match(a_actorId, prop);
                return;
            }
            if (a_actorType is DockableActorType dockable) {
                InventoryMode_Generic_Dockables mode = self.GetMode<InventoryMode_Generic_Dockables>();
                if (mode.TrySelect(dockable, null)) mode.Match(a_actorId, dockable);
            }
        }
    }
}
