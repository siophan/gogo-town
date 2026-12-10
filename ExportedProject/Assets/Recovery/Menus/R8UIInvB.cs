using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Categories;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Input.Wrapper;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.UI.Visuals.TabGroup;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // UIV_Inventory, part B: constructor, lifecycle (Create/Register/Activate/Deactivate/Dispose) and mode setup.
    // UIV_Inventory virtual slots used: 23 get_OwnerPlayerId, 24 get_OwnerPlayer.
    public static class R8UIInvB {
        const string T = "Core.UI.Inventory.UIV_Inventory";

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_Inventory self) {
            self.m_selectionHistory = new Dictionary<InventoryCategorySO, UID>();
            self.m_propModes = new List<InventoryMode_Generic_Props>();
            self.m_dockableMode = new InventoryMode_Generic_Dockables();
            self.m_prevZones = new List<int>();
            self.m_currentZones = new HashSet<int>();
            self.m_currentZoneTypes = new HashSet<ZonedPropActorType>();
            self.m_currentZoneCells = new HashSet<Vector2Int>();
            self.m_defaultCarouselPosition = 90f;
            self.m_inventoryCategoryList = new List<InventoryCategorySO>();
        }

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIV_Inventory self) {
            self.__base_CreateInternal();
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
            UIV_Inventory.__bf_ValidVisual(self) = UnityEngine.Object.Instantiate(self.m_placementVisualPrefab);
            PlayerWrapper_Local owner = self.OwnerPlayer;
            self.ValidVisual.SetSource(self, owner);
            self.ValidVisual.ActivateModule<ActorDrone>();
            self.ValidVisual.ActivateModule<BoundsVisualisationModule>();
            self.ValidVisual.ActivateModule<ActorVisualisationModule>();
            UIV_CarouselMenu carousel = self.m_carousel;
            carousel.OnItemSubmittedBegin.AddListener(self.Carousel_OnItemSubmitted);
            self.m_carousel.OnItemSubmittedEnd.AddListener(self.Carousel_OnItemSubmittedEnd);
            self.m_carousel.OnItemSelected.AddListener(self.Carousel_OnItemSelected);
            self.m_carousel.OnItemHovered.AddListener(self.Carousel_OnItemHovered);
            self.m_carousel.OnButtonSubmit.AddListener(self.Carousel_OnButtonSubmit);
            self.m_carousel.OnRotateRightSubmitted.AddListener(self.Carousel_OnRotateRightSubmitted);
            self.m_carousel.OnRotateLeftSubmitted.AddListener(self.Carousel_OnRotateLeftSubmitted);
            self.m_carousel.OnDeleteSubmitted.AddListener(self.Carousel_OnItemDeleted);
            self.m_carousel.GetCount = self.Carousel_GetCount;
            self.m_carousel.GetItemName = self.Carousel_GetItemName;
            self.m_carousel.GetItemState = self.Carousel_GetItemState;
            self.m_carousel.ShowMore = self.Carousel_ShowMore;
            self.m_carousel.IsSeen = self.Carousel_IsSeen;
            self.m_carousel.GetItemColour = self.Carousel_GetItemColour;
            self.m_carousel.GetItemIcon = self.Carousel_GetItemIcon;
            self.m_carousel.GetItemQuantity = self.Carousel_GetItemQuantity;
            self.m_carousel.HasSubIcon = self.Carousel_HasSubIcon;
            self.m_carousel.GetSubIconColour = self.Carousel_GetSubIconColour;
            self.m_carousel.IsAddItem = self.Carousel_IsAddItem;
            self.m_carousel.HasItemColourPalette = self.Carousel_HasColourPalette;
            self.m_carousel.GetItemColourPalette = self.Carousel_GetColourPalette;
            self.m_categoryTabGroup.OnTabSelected.AddListener(self.Category_OnTabSelected);
            self.m_inventoryCategoryList.Clear();
            AssetManager.Instance.GetAssetsOfType(ref self.m_inventoryCategoryList);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_Inventory self) {
            self.m_buildPermissionBlocker.OnPermissionsChanged.AddListener(self.EVENT_OnBuildPermissionsChanged);
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.AddListener(self.EVENT_OnWalletChanged);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(self.m_enterGroupAction.action, self.INPUT_OnTryEnterGroup, PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(self.m_exitGroupAction.action, self.INPUT_OnTryExitGroup, PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_Inventory self) {
            self.m_buildPermissionBlocker.OnPermissionsChanged.RemoveListener(self.EVENT_OnBuildPermissionsChanged);
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.RemoveListener(self.EVENT_OnWalletChanged);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(self.m_enterGroupAction.action, self.INPUT_OnTryEnterGroup, PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(self.m_exitGroupAction.action, self.INPUT_OnTryExitGroup, PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_Inventory self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnActivateInternal
            self.m_rebuyPanel.m_inventory = self;
            GridManager gridManager = GridManager.Instance;
            GridManager.Grid grid = gridManager[self.OwnerPlayerId];
            UIV_Inventory.__bf_ActiveLevel(self) = grid.Level;
            int levelIndex = grid.Level.LevelIndex;
            UIV_Inventory.__bf_ActiveLevelData(self) = AssetManager.Instance.GetLevelSOByLevelIndex(levelIndex, null);
            self.CreateModes();
            PlacementVisual visual = self.ValidVisual;
            PlayerWrapper_Local owner = self.OwnerPlayer;
            // inlined PlacementVisual.RefreshSource(this, owner) without its null check
            visual.m_boundPlayerID = owner.ActorId;
            PlacementVisual.__bf_BoundLocalPlayerId(visual) = owner.LocalId;
            visual.m_source = self;
            self.m_carousel.Activate(true);
            self.ValidVisual.Activate();
            self.SetupModes();
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIV_Inventory self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            UIV_Inventory.__bf_ActiveLevelData(self) = null;
            UIV_Inventory.__bf_ActiveLevel(self) = default;
            self.m_currentGridCoordinates = Vector2Int.zero;
            self.m_currentGridPosition = Vector3.zero;
            self.m_currentUnityCellPosition = Vector3.zero;
            self.m_firstLoad = false;
            self.m_carousel.Deactivate(true);
            InventoryMode active = self.m_activeMode;
            if (active.m_isActive) {
                // inlined InventoryMode.Deactivate()
                active.m_isActive = false;
                active.DeregisterEventListenersInternal();
                active.OnDeactivateInternal();
            }
            if (self.ValidVisual != null) self.ValidVisual.Deactivate();
            self.ClearModes();
        }

        [Restores(T, "DisposeInternal")]
        public static void DisposeInternal(UIV_Inventory self) {
            if (self.ValidVisual != null) {
                self.ValidVisual.Deactivate();
                UnityEngine.Object.Destroy(self.ValidVisual.gameObject, 0f);
            }
            self.m_carousel.OnItemSubmittedBegin.RemoveListener(self.Carousel_OnItemSubmitted);
            self.m_carousel.OnItemSubmittedEnd.RemoveListener(self.Carousel_OnItemSubmittedEnd);
            self.m_carousel.OnItemSelected.RemoveListener(self.Carousel_OnItemSelected);
            self.m_carousel.OnRotateRightSubmitted.RemoveListener(self.Carousel_OnRotateRightSubmitted);
            self.m_carousel.OnRotateLeftSubmitted.RemoveListener(self.Carousel_OnRotateLeftSubmitted);
            self.m_carousel.OnDeleteSubmitted.RemoveListener(self.Carousel_OnItemDeleted);
        }

        [Restores(T, "OnDestroy")]
        public static void OnDestroy(UIV_Inventory self) {
            self.__base_OnDestroy();
            self.ClearModes();
        }

        [Restores(T, "Clear")]
        public static void Clear(UIV_Inventory self) {
            self.m_categoryTabGroup.ClearTabs(false);
            // native calls ClearModes only when m_modes is null (cmp/jne as compiled)
            if (self.m_modes == null) self.ClearModes();
            self.m_modes = new List<InventoryMode>();
            self.m_propModes.Clear();
        }

        [Restores(T, "ClearModes")]
        public static void ClearModes(UIV_Inventory self) {
            if (self.m_modes == null) return;
            foreach (InventoryMode mode in self.m_modes) mode.Dispose();
            self.m_modes.Clear();
        }

        [Restores(T, "CreateModes")]
        public static void CreateModes(UIV_Inventory self) {
            self.m_categoryTabGroup.ClearTabs(false);
            // native calls ClearModes only when m_modes is null (cmp/jne as compiled)
            if (self.m_modes == null) self.ClearModes();
            self.m_modes = new List<InventoryMode>();
            self.m_propModes.Clear();
            InventoryCategorySO[] categories = self.CategoryOrder.m_collection;
            for (int i = 0; i < categories.Length; i++) {
                InventoryCategorySO category = categories[i];
                if (!category.CanDisplay(self.OwnerActorId, self.ActiveLevel)) continue;
                Type modeType = category.InventoryMode.Type;
                if (modeType == null) continue;
                InventoryMode mode = null;
                try {
                    // approx: native calls Activator.CreateInstance(type, nonPublic: true, wrapExceptions: false)
                    mode = (InventoryMode)Activator.CreateInstance(modeType, true);
                } catch (Exception e) {
                    Log.Error((object)e, null);
                }
                if (mode == null) continue;
                if (mode is InventoryMode_Move move) {
                    move.MoveTag = self.m_moveTag;
                    move.NoMoveTag = self.m_noMoveTag;
                    move.DeleteTag = self.m_deleteTag;
                    move.NoDeleteTag = self.m_noDeleteTag;
                } else if (mode is InventoryMode_Generic_Props props) {
                    self.m_propModes.Add(props);
                }
                mode.Init(self, category);
                if (mode is IUIDMode && mode.NumItems == 0) continue;
                if (mode is IActionMode actionMode && !actionMode.CanPerformAction) continue;
                self.m_modes.Add(mode);
                self.m_categoryTabGroup.AddTab(category);
                if (mode is IUIDMode uidMode && self.m_selectionHistory.TryGetValue(category, out UID uid) && uid.IsValid())
                    uidMode.SetCurrentFromUID(uid);
            }
            self.RefreshSeenState();
        }

        [Restores(T, "RefreshSeenState")]
        public static void RefreshSeenState(UIV_Inventory self, int a_index) {
            // inlined UIV_CarouselMenu.RefreshSeenState(a_index)
            UIV_CarouselMenu carousel = self.m_carousel;
            if (a_index >= 0 && a_index < carousel.Items.Count) carousel.Items[a_index].RefreshSeenState(a_index);
            self.RefreshSeenState();
        }

        [Restores(T, "RefreshSeenState")]
        public static void RefreshSeenState(UIV_Inventory self) {
            for (int i = 0; i < self.m_modes.Count; i++) {
                UIV_Tab tab = self.m_categoryTabGroup.m_tabs[i];
                tab.SetAlert(self.m_modes[i].HasUnseen);
            }
        }

        [Restores(T, "Category_OnTabSelected")]
        public static void Category_OnTabSelected(UIV_Inventory self, int a_index, UIV_Tab.IBaseData a_tabData) {
            InventoryCategorySO category = (InventoryCategorySO)a_tabData;
            if (category == null) return;
            // inlined SetMode(a_index)
            InventoryMode active = self.m_activeMode;
            if (active != null && active.m_isActive) {
                active.m_isActive = false;
                active.DeregisterEventListenersInternal();
                active.OnDeactivateInternal();
            }
            self.m_currentModeIndex = a_index;
            self.RefreshCarousel();
            self.m_categoryIcon.Load(category.Icon);
            self.m_categoryBanner.CrossFadeColor(category.m_colour, 0.3f, true, false);
            self.m_subBanner.color = category.m_colour;
        }

        [Restores(T, "FindTabForCategory")]
        public static int FindTabForCategory(UIV_Inventory self, InventoryCategorySO a_category) {
            if (a_category == null) return 0;
            for (int i = 0; i < self.m_modes.Count; i++) {
                if (self.m_modes[i].m_category == a_category) return i;
            }
            return 0;
        }

        [Restores(T, "FindBestCategoryForPosition")]
        public static InventoryCategorySO FindBestCategoryForPosition(UIV_Inventory self) {
            if (self.m_activeCategory == self.m_moveInventoryCategory) return self.m_activeCategory;
            if (self.m_activeCategory == self.m_terrainInventoryCategory) return self.m_activeCategory;
            if (self.m_activeCategory == self.m_zonesInventoryCategory) return self.m_activeCategory;
            if (self.m_activeCategory == self.m_inventoryCategoryList[0]) return self.m_activeCategory;
            if (self.m_activeCategory is Zone_InventoryCategorySO activeZoneCategory) {
                foreach (ZonedPropActorType zone in self.m_currentZoneTypes) {
                    if (activeZoneCategory.ValidZones.Contains(zone)) return self.m_activeCategory;
                }
            }
            foreach (ZonedPropActorType zone in self.m_currentZoneTypes) {
                foreach (InventoryCategorySO category in self.m_inventoryCategoryList) {
                    if (category is Zone_InventoryCategorySO zoneCategory && zoneCategory.ValidZones.Contains(zone)) return category;
                }
            }
            return self.m_modes[0].m_category;
        }

        [Restores(T, "SetupModes")]
        public static void SetupModes(UIV_Inventory self) {
            PositionModule.Component position = PositionModule.Component.Components.Get(self.OwnerActorId);
            GridManager gridManager = GridManager.Instance;
            ref PositionModule.Component.LevelPosition levelPosition = ref PositionModule.Component.__f_m_levelPosition(ref position);
            int levelIndex = PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition).LevelIndex;
            GridManager.Grid grid = gridManager.m_indexToGrid[levelIndex];
            GridHelper.WorldToGridCoordinates(grid, levelPosition.WorldPosition, true, out Vector2Int coordinates);
            self.TryRefreshZones(coordinates);
            self.m_activeCategory = self.FindBestCategoryForPosition();
            int tab = self.FindTabForCategory(self.m_activeCategory);
            self.m_categoryTabGroup.SetTab(tab);
            self.m_jumpToZonePrompt.Deactivate(true);
            self.m_showZonePropsPrompt.Deactivate(true);
        }
    }
}
