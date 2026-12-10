using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Colours;
using Core.Debugging;
using Core.Grids;
using Core.Input;
using Core.Localization;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.UISelection;
using Core.UserIcons;
using Core.Zones;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // UIV_Inventory, part C: cursor / zone refresh, mode actions and the carousel callbacks + data delegates.
    // InventoryMode virtual slots: 4 HasTarget, 7 ShowCarousel, 9 SetCurrentIndexInternal, 13 NumItems, 16 IsSeen, 18 GetName,
    // 21 GetColour, 22 ShowMore, 23 HasUnseen, 25 GetIcon, 26 GetQuantity, 27 MeetsPlacementRequirements, 28 OnSelect,
    // 29 CanSubmit, 30 NonSubmitSelect, 31 OnSelectEnd, 35 GetItemState, 36 OnRotateRight, 37 OnRotateLeft, 38 OnDelete,
    // 44 OnSubmit, 47 IsValidZone; Grouped/Generic slot 53 get_ActiveList.
    public static class R8UIInvC {
        const string T = "Core.UI.Inventory.UIV_Inventory";

        [Restores(T, "OnCursorPositionChanged")]
        public static void OnCursorPositionChanged(UIV_Inventory self) {
            if (self.m_activeMode is IActionMode actionMode) actionMode.OnNewWorldPosition();
        }

        [Restores(T, "OnCursorCellChanged")]
        public static void OnCursorCellChanged(UIV_Inventory self) {
            bool zonesChanged = self.TryRefreshZones(self.m_currentGridCoordinates);
            if (zonesChanged) self.RebuildZoneCoordinates();
            InventoryMode mode = self.m_activeMode;
            // Zones / Terrain RefreshPrompt(g) tail-calls OnCursorPositionChanged(g); native inlines it.
            if (mode is InventoryMode_Generic_Zones zones) zones.OnCursorPositionChanged(self.m_promptGroup);
            else if (mode is InventoryMode_Generic_Terrain terrain) terrain.OnCursorPositionChanged(self.m_promptGroup);
            if (zonesChanged) {
                self.m_jumpToZonePrompt.Deactivate(true);
                self.m_showZonePropsPrompt.Deactivate(true);
            }
            self.m_carousel.RefreshItems();
        }

        [Restores(T, "RefreshVisualPosition")]
        public static void RefreshVisualPosition(UIV_Inventory self) {
            self.ValidVisual.RefreshGridPosition(self.m_zonesDirty);
            self.m_zonesDirty = false;
            if (!self.m_activeMode.HasTarget) return;
            if (!self.m_activeMode.MeetsPlacementRequirements(self.m_activeMode.CurrentIndex)) self.ValidVisual.SetAllInvalid();
        }

        [Restores(T, "IsValidZoneCell")]
        public static bool IsValidZoneCell(UIV_Inventory self, HashSet<ZonedPropActorType> a_zones, bool a_isStartingLevel, bool a_canPlaceAnywhere,
                                           ref GridCell a_gridCell) {
            return self.m_activeMode.IsValidZone(self.m_activeMode.CurrentIndex, a_zones, a_isStartingLevel, a_canPlaceAnywhere, ref a_gridCell);
        }

        [Restores(T, "OnPositionUpdated")]
        public static void OnPositionUpdated(UIV_Inventory self) {
            if (self.Paused) return;
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True) return;
            self.RefreshVisualPosition();
            if (self.m_promptGroup == null) return;
            if (!self.m_promptGroup.IsActive()) return;
            self.TryGetVisualToScreenPoint(self.ValidVisual.CursorVisualPosition, out Vector2 screenPoint);
            self.m_promptGroup.transform.position = new Vector3(screenPoint.x, screenPoint.y, 0f);
            PlayerSelection selection = SelectionManager.Instance.Get(self.OwnerPlayerId);
            bool mouseBlocked = selection.WasMouseBlockedLastFrame;
            self.m_promptGroup.m_container.gameObject.SetActive(!mouseBlocked);
        }

        [Restores(T, "TryRefreshZones")]
        public static bool TryRefreshZones(UIV_Inventory self, Vector2Int a_gridPosition) {
            self.m_prevZones.Clear();
            self.m_prevZones.AddRange(self.m_currentZones);
            self.m_currentZones.Clear();
            GridManager.Grid grid = GridManager.Instance[self.OwnerPlayerId];
            ZonedPropActorType.GetZonesAtPosition(a_gridPosition, grid.Level, false, ref self.m_currentZones, true);
            self.m_currentZoneTypes.Clear();
            foreach (int zoneId in self.m_currentZones) {
                if (ActorManager.Instance.GetActorType(zoneId) is ZonedPropActorType zoneType) self.m_currentZoneTypes.Add(zoneType);
            }
            if (!self.m_firstLoad || self.m_prevZones.Count != self.m_currentZones.Count) {
                self.m_firstLoad = true;
                return true;
            }
            foreach (int zoneId in self.m_currentZones) {
                if (!self.m_prevZones.Contains(zoneId)) return true;
            }
            return false;
        }

        [Restores(T, "RebuildZoneCoordinates")]
        public static void RebuildZoneCoordinates(UIV_Inventory self) {
            self.m_currentZoneCells.Clear();
            foreach (int zoneId in self.m_currentZones) {
                List<Vector2Int> footprint = FootprintModule.Component.Components.Get(zoneId).Footprint;
                foreach (Vector2Int cell in footprint) self.m_currentZoneCells.Add(cell);
            }
        }

        [Restores(T, "InitSubGroupVisuals")]
        public static void InitSubGroupVisuals(UIV_Inventory self) {
            self.m_subBannerGroup.alpha = 0f;
            self.m_subPromptGroup.alpha = 0f;
            RectTransform container = self.m_carouselContainer.transform as RectTransform;
            Vector2 anchored = container.anchoredPosition;
            if (self.m_defaultCarouselPositionSet) {
                container.anchoredPosition = new Vector2(anchored.x, self.m_defaultCarouselPosition);
            } else {
                self.m_defaultCarouselPosition = anchored.y;
                self.m_defaultCarouselPositionSet = true;
            }
        }

        [Restores(T, "UpdateCarouselVisibility")]
        public static void UpdateCarouselVisibility(UIV_Inventory self) {
            bool active = self.m_carouselContainer.activeSelf;
            if (active != self.m_activeMode.ShowCarousel) self.m_carouselContainer.SetActive(self.m_activeMode.ShowCarousel);
            if (!self.m_activeMode.HasTarget) self.m_hoverInfo.Deactivate(true);
        }

        [Restores(T, "OnActionCompleted")]
        public static void OnActionCompleted(UIV_Inventory self) {
            self.ValidVisual.OnSuccessAction(self.m_activeMode);
            self.RefreshMode();
            self.m_carousel.RefreshItems();
            if (self.m_activeMode is IActionMode) {
                InventoryMode mode = self.m_activeMode;
                int index = mode.CurrentIndex;
                if (!self.Paused) {
                    // inlined InventoryMode.SetCurrentIndex(index, false)
                    InventoryMode.__bf_CurrentIndex(mode) = index;
                    mode.SetCurrentIndexInternal(index, false);
                    self.UpdateCarouselVisibility();
                    self.m_zonesDirty = true;
                    self.ShowInfo(index);
                }
            }
            self.m_positionDirty = true;
        }

        [Restores(T, "OnRotateRight")]
        public static void OnRotateRight(UIV_Inventory self) {
            if (self.m_activeMode.OnRotateRight()) self.OnActionCompleted();
        }

        [Restores(T, "OnRotateLeft")]
        public static void OnRotateLeft(UIV_Inventory self) {
            if (self.m_activeMode.OnRotateLeft()) self.OnActionCompleted();
        }

        [Restores(T, "OnItemSelect")]
        public static void OnItemSelect(UIV_Inventory self) {
            if (self.OwnerPlayer.ActiveControllerType != InputManager.EControlType.Controller) {
                if (SelectionManager.Instance.Get(self.OwnerPlayerId).WasMouseBlockedLastFrame) return;
            }
            if (self.m_activeMode.CanSubmit(self.m_activeMode.CurrentIndex)) {
                if (!DebugOptions.IgnorePlacementRestrictions && !self.ValidVisual.IsValid) return;
                if (self.m_activeMode.OnSelect(self.m_activeMode.CurrentIndex)) self.OnActionCompleted();
                return;
            }
            if (self.OwnerPlayer.ActiveControllerType == InputManager.EControlType.Controller)
                self.m_activeMode.NonSubmitSelect(self.m_activeMode.CurrentIndex);
        }

        [Restores(T, "OnItemSelectEnd")]
        public static void OnItemSelectEnd(UIV_Inventory self) {
            if (self.m_activeMode == null) return;
            if (self.m_activeMode.OnSelectEnd(self.m_activeMode.CurrentIndex)) self.OnActionCompleted();
        }

        [Restores(T, "Carousel_OnRotateRightSubmitted")]
        public static void Carousel_OnRotateRightSubmitted(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            if (self.m_activeMode.OnRotateRight()) self.OnActionCompleted();
        }

        [Restores(T, "Carousel_OnRotateLeftSubmitted")]
        public static void Carousel_OnRotateLeftSubmitted(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            if (self.m_activeMode.OnRotateLeft()) self.OnActionCompleted();
        }

        [Restores(T, "Carousel_OnItemSubmitted")]
        public static void Carousel_OnItemSubmitted(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            self.OnItemSelect();
        }

        [Restores(T, "Carousel_OnItemSubmittedEnd")]
        public static void Carousel_OnItemSubmittedEnd(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            if (self.m_activeMode == null) return;
            if (self.m_activeMode.OnSelectEnd(self.m_activeMode.CurrentIndex)) self.OnActionCompleted();
        }

        [Restores(T, "Carousel_OnItemDeleted")]
        public static void Carousel_OnItemDeleted(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            if (self.m_activeMode == null) return;
            if (self.m_activeMode.OnDelete()) self.OnActionCompleted();
        }

        [Restores(T, "Carousel_OnButtonSubmit")]
        public static void Carousel_OnButtonSubmit(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            self.m_activeMode.OnSubmit(a_index);
        }

        [Restores(T, "Carousel_OnItemHovered")]
        public static void Carousel_OnItemHovered(UIV_Inventory self, int a_index, bool a_isHovered) {
            if (self.Paused) return;
            self.ShowInfo(a_isHovered ? a_index : self.m_activeMode.CurrentIndex);
        }

        [Restores(T, "Carousel_OnItemSelected")]
        public static void Carousel_OnItemSelected(UIV_Inventory self, int a_index) {
            if (self.Paused) return;
            InventoryMode mode = self.m_activeMode;
            // inlined InventoryMode.SetCurrentIndex(a_index, false)
            InventoryMode.__bf_CurrentIndex(mode) = a_index;
            mode.SetCurrentIndexInternal(a_index, false);
            self.UpdateCarouselVisibility();
            self.m_zonesDirty = true;
            self.ShowInfo(a_index);
        }

        [Restores(T, "Carousel_GetCount")]
        public static int Carousel_GetCount(UIV_Inventory self) => self.m_activeMode.NumItems;

        [Restores(T, "Carousel_GetItemName")]
        public static LocalizedString Carousel_GetItemName(UIV_Inventory self, int a_index) => self.m_activeMode.GetName(a_index);

        [Restores(T, "Carousel_GetItemState")]
        public static UIV_CarouselItem.EVisualState Carousel_GetItemState(UIV_Inventory self, int a_index) => self.m_activeMode.GetItemState(a_index);

        [Restores(T, "Carousel_GetItemColour")]
        public static Color Carousel_GetItemColour(UIV_Inventory self, int a_index) => self.m_activeMode.GetColour(a_index);

        [Restores(T, "Carousel_ShowMore")]
        public static bool Carousel_ShowMore(UIV_Inventory self, int a_index) => self.m_activeMode.ShowMore(a_index);

        [Restores(T, "Carousel_IsSeen")]
        public static bool Carousel_IsSeen(UIV_Inventory self, int a_index) => self.m_activeMode.IsSeen(a_index);

        [Restores(T, "Carousel_GetItemIcon")]
        public static AssetReferenceSprite Carousel_GetItemIcon(UIV_Inventory self, int a_index) => self.m_activeMode.GetIcon(a_index);

        [Restores(T, "Carousel_GetItemQuantity")]
        public static int Carousel_GetItemQuantity(UIV_Inventory self, int a_index) => self.m_activeMode.GetQuantity(a_index);

        [Restores(T, "Carousel_HasColourPalette")]
        public static bool Carousel_HasColourPalette(UIV_Inventory self, int a_index) {
            return self.m_activeMode is InventoryMode_Paint paint && paint.m_mode == InventoryMode_Paint.EMode.Palette;
        }

        [Restores(T, "Carousel_GetColourPalette")]
        public static ColourPalette Carousel_GetColourPalette(UIV_Inventory self, int a_index) {
            if (self.m_activeMode is InventoryMode_Paint paint && paint.m_mode == InventoryMode_Paint.EMode.Palette
                && paint.GetItem(a_index) is InventoryMode_Paint.PaletteItem paletteItem)
                return paletteItem.m_value;
            return default;
        }

        [Restores(T, "Carousel_IsAddItem")]
        public static bool Carousel_IsAddItem(UIV_Inventory self, int a_index) {
            if (self.m_activeMode is InventoryMode_Generic_Zones zones) return zones.ActiveList[a_index].ActorId <= 0;
            return false;
        }

        [Restores(T, "Carousel_HasSubIcon")]
        public static AssetReferenceSprite Carousel_HasSubIcon(UIV_Inventory self, int a_index) {
            InventoryMode mode = self.m_activeMode;
            if (mode is InventoryMode_Generic_Zones zones) {
                InventoryMode_Generic_Zones.Item item = zones.ActiveList[a_index];
                if (item.ActorId <= 0) return zones.GetIcon(a_index);
                if (ZoneUtils.TryGetZoneAnchor(item.ActorId, out int anchor)) return UserIconModule.GetIcon(anchor);
                return null;
            }
            if (mode is InventoryMode_Generic_Props props) return props.HasVisualVariants(a_index) ? self.m_visualVariantIcon : null;
            if (mode is InventoryMode_Generic_Dockables dockables) return dockables.HasVisualVariants(a_index) ? self.m_visualVariantIcon : null;
            return null;
        }

        [Restores(T, "Carousel_GetSubIconColour")]
        public static Color Carousel_GetSubIconColour(UIV_Inventory self, int a_index) {
            if (self.m_activeMode is InventoryMode_Generic_Zones zones) {
                InventoryMode_Generic_Zones.Item item = zones.ActiveList[a_index];
                if (item.ActorId > 0) {
                    // inlined ActorType.HasModule<ColourModule>(out module): raw reference test
                    ColourModule colourModule = item.ZoneType.GetModule<ColourModule>();
                    if ((object)colourModule != null) return colourModule.Colour;
                    return item.ZoneType.ZoneBaseColour;
                }
            }
            return Color.white;
        }

        [Restores(T, "RefreshItemIfActive")]
        public static void RefreshItemIfActive(UIV_Inventory self, InventoryMode a_mode, int a_index) {
            if (self.m_activeMode != a_mode) return;
            self.m_carousel.RefreshItem(a_index);
        }

        [Restores(T, "RefreshPrompts")]
        public static void RefreshPrompts(UIV_Inventory self) {
            self.m_jumpToZonePrompt.Deactivate(true);
            self.m_showZonePropsPrompt.Deactivate(true);
        }
    }
}
