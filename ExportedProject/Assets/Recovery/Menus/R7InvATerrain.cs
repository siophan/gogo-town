using System;
using System.Collections.Generic;
using Core.Actors.Categories;
using Core.Actors.Modules.PlayerModules;
using Core.Assets;
using Core.Commands;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Sandbox;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Terrain (+TerrainItem) (ISIL InventoryMode_Generic_Terrain*.txt).
    // Fields: +0x30 m_selectedIndex, +0x38 m_list, +0x40 CurrentItem, +0x48 m_allItems, +0x50 m_currentGroup,
    // +0x58 m_selectionMode, +0x5C m_lastApplyIndex, +0x60 m_lastApplyType, +0x68 m_lastTerrainType, +0x70 m_hasTerrain,
    // +0x78 m_promptData; statics +0 m_terrainTypesScratch, +8 s_cache.
    // TerrainItem: +0x68 GroupType, +0xA8 Group, +0xB0 Data.
    public static class R7InvATerrain {
        const string T = "Core.UI.Inventory.Modes.InventoryMode_Generic_Terrain";
        const string TI = "Core.UI.Inventory.Modes.InventoryMode_Generic_Terrain/TerrainItem";

        // ---------------- TerrainItem ----------------

        [Restores(TI, "get_DisplayName")]
        public static LocalizedString TI_get_DisplayName(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return self.GroupDisplayName;
            return self.Data.DisplayName;
        }

        [Restores(TI, "get_DisplayDescription")]
        public static LocalizedString TI_get_DisplayDescription(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return LocalizedString.Empty;
            return self.Data.DisplayDescription;
        }

        [Restores(TI, "get_Icon")]
        public static AssetReferenceSprite TI_get_Icon(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return self.GroupIcon;
            return self.Data.UISprite;
        }

        [Restores(TI, "get_Cost")]
        public static int TI_get_Cost(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return 0;
            TerrainType data = self.Data;
            if (SandboxModeHelper.IsSandboxMode) return 0;
            return data.m_placementCost;
        }

        [Restores(TI, "get_MeetsPlacementRequirements")]
        public static bool TI_get_MeetsPlacementRequirements(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return true;
            if (DebugOptions.IgnoreBuildingCosts) return true;
            return GameData_Coins.CanAfford(self.Cost);
        }

        [Restores(TI, "get_ItemState")]
        public static UIV_CarouselItem.EVisualState TI_get_ItemState(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return UIV_CarouselItem.EVisualState.Valid;
            return self.MeetsPlacementRequirements ? UIV_CarouselItem.EVisualState.Valid : UIV_CarouselItem.EVisualState.Invalid;
        }

        [Restores(TI, "SetPlacementVisual")]
        public static void TI_SetPlacementVisual(InventoryMode_Generic_Terrain.TerrainItem self, PlacementVisual a_visual) {
            if ((int)self.GroupType != 0) return;
            PlacementValidation_Terrain validation = a_visual.SetValidationMode<PlacementValidation_Terrain>();
            validation.Set(self.Data, false);
        }

        [Restores(TI, "get_IsSeen")]
        public static bool TI_get_IsSeen(InventoryMode_Generic_Terrain.TerrainItem self) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Terrain>(out GameData_Inventory_Terrain _)) return false;
            if ((int)self.GroupType != 0) {
                // Unlike the actor-type modes, a terrain group counts as seen when any child is seen.
                foreach (InventoryMode_Generic_Terrain.TerrainItem item in self.Group) {
                    if (item.IsSeen) return true;
                }
                return false;
            }
            return SeenDataModule.Component.IsSeen<TerrainType>(self.m_parent.Inventory.OwnerActorId, self.Data);
        }

        [Restores(TI, "MarkAsSeen")]
        public static void TI_MarkAsSeen(InventoryMode_Generic_Terrain.TerrainItem self) {
            if ((int)self.GroupType != 0) return;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Terrain>(out GameData_Inventory_Terrain inventory)) return;
            int ownerId = self.m_parent.Inventory.OwnerActorId;
            inventory.MarkAsSeen(ownerId, self.Data);
        }

        [Restores(TI, ".ctor")]
        public static void TI_Ctor(InventoryMode_Generic_Terrain.TerrainItem self) {
            // native: base .ctor only
        }

        // ---------------- InventoryMode_Generic_Terrain ----------------

        // Inlined ClearPreviousTerrain(true).
        static void ClearPrevious(InventoryMode_Generic_Terrain self, bool a_triggerPrompts) {
            self.m_lastTerrainType = null;
            self.m_hasTerrain = false;
            if (a_triggerPrompts) self.Inventory.SetPromptForMode();
        }

        [Restores(T, "get_Cache")]
        public static List<InventoryMode_Generic_Terrain.TerrainItem> get_Cache(InventoryMode_Generic_Terrain self) => InventoryMode_Generic_Terrain.s_cache;

        [Restores(T, "TryCancel")]
        public static bool TryCancel(InventoryMode_Generic_Terrain self) {
            if (self.m_selectionMode == InventoryMode_Generic_Terrain.SelectionMode.UPDATING) {
                self.m_selectionMode = InventoryMode_Generic_Terrain.SelectionMode.NONE;
                return false;
            }
            if (self.m_currentGroup == null) return true;
            self.TryExitGroup();
            return false;
        }

        [Restores(T, "Populate")]
        public static void Populate(InventoryMode_Generic_Terrain self) {
            InventoryMode_Generic_Terrain.m_terrainTypesScratch.Clear();
            // Inlined InventoryMode_Grouped.ReturnAllItems.
            InventoryMode_Grouped<InventoryMode_Generic_Terrain.TerrainItem, TerrainType, ActorCategoryCollection_Terrain.Data>
                .ReturnGrouped(self.m_allItems, self.m_list, self.Cache);
            if (self.Inventory == null) return;
            if (self.Inventory.ValidVisual == null) return;
            bool hasInventory = SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Terrain>(out GameData_Inventory_Terrain inventory);
            SingletonManager<AssetManager>.Instance.GetAssetsOfType<TerrainType>(ref InventoryMode_Generic_Terrain.m_terrainTypesScratch);
            if (InventoryMode_Generic_Terrain.m_terrainTypesScratch.Count > 0) {
                foreach (TerrainType terrain in InventoryMode_Generic_Terrain.m_terrainTypesScratch) {
                    if (!DebugOptions.UnlockEverything && hasInventory && !inventory.HasAny(terrain)) continue;
                    self.TryAdd(terrain, terrain.TerrainCategory);
                }
            }
            InventoryMode_Grouped<InventoryMode_Generic_Terrain.TerrainItem, TerrainType, ActorCategoryCollection_Terrain.Data>.GroupedInventoryItem
                .Sort(self.m_list, self.Inventory.TerrainSortOrder.m_collection);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(InventoryMode_Generic_Terrain self) {
            self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_Terrain>();
        }

        [Restores(T, "RegisterEventListenersInternal")]
        public static void RegisterEventListenersInternal(InventoryMode_Generic_Terrain self) {
            self.m_lastTerrainType = null;
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            InputActionReference reference = self.Inventory.m_eyeDropDef.ActionReference;
            InputAction action = reference != (object)null ? reference.action : null;
            actions.AddEventListener(action, new PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(T, "DeregisterEventListenersInternal")]
        public static void DeregisterEventListenersInternal(InventoryMode_Generic_Terrain self) {
            self.m_lastTerrainType = null;
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            InputActionReference reference = self.Inventory.m_eyeDropDef.ActionReference;
            InputAction action = reference != (object)null ? reference.action : null;
            actions.RemoveEventListener(action, new PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(T, "CanAdd")]
        public static bool CanAdd(InventoryMode_Generic_Terrain self, TerrainType a_data) => self.Inventory.ActiveLevelData.CanDisplayTerrain(a_data);

        [Restores(T, "OnSelectEnd")]
        public static bool OnSelectEnd(InventoryMode_Generic_Terrain self, int a_index) {
            self.m_selectionMode = InventoryMode_Generic_Terrain.SelectionMode.NONE;
            return false;
        }

        [Restores(T, "OnSelect")]
        public static bool OnSelect(InventoryMode_Generic_Terrain self, int a_index) {
            self.m_selectedIndex = a_index;
            ClearPrevious(self, true);
            InventoryMode_Generic_Terrain.TerrainItem item = self.ActiveList[self.m_selectedIndex];
            if ((int)item.GroupType == 0) self.m_selectionMode = InventoryMode_Generic_Terrain.SelectionMode.UPDATING;
            return false;
        }

        [Restores(T, "OnEnterGroupInternal")]
        public static void OnEnterGroupInternal(InventoryMode_Generic_Terrain self) => ClearPrevious(self, true);

        [Restores(T, "ClearPreviousTerrain")]
        public static void ClearPreviousTerrain(InventoryMode_Generic_Terrain self, bool a_triggerPrompts) => ClearPrevious(self, a_triggerPrompts);

        [Restores(T, "OnExitGroupInternal")]
        public static void OnExitGroupInternal(InventoryMode_Generic_Terrain self) => ClearPrevious(self, true);

        [Restores(T, "Update")]
        public static void Update(InventoryMode_Generic_Terrain self) {
            if (self.m_selectionMode != InventoryMode_Generic_Terrain.SelectionMode.UPDATING || self.m_selectedIndex < 0) return;
            PlacementVisual visual = self.Inventory.ValidVisual;
            if (visual == null || !visual.IsValid) return;
            if (!self.MeetsPlacementRequirements(self.m_selectedIndex)) return;
            Vector2Int coordinates = visual.GridCoordinates;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.Inventory.OwnerPlayerId];
            if (!grid.TryGetCellAtCoord(coordinates, out GridCell cell)) return;
            InventoryMode_Generic_Terrain.TerrainItem item = self.ActiveList[self.m_selectedIndex];
            if ((int)item.GroupType != 0) return;
            if (cell.Terrain == item.Data) return;
            if (self.m_lastApplyIndex == cell.Index && self.m_lastApplyType == cell.Terrain) return;
            self.m_lastApplyIndex = cell.Index;
            self.m_lastApplyType = cell.Terrain;
            int cost = CMD_Build_Terrain.CalculateCost(self.Inventory.OwnerActorId, cell.Index, item.Data);
            self.Inventory.SpendAlerts.ShowCostAlert(self.Inventory.ValidVisual.RawUnityPosition, cost);
            CMD_Build_Terrain.Run(self.Inventory.OwnerActorId, item.Data, cell.Index);
            visual.OnSuccessAction(self);
        }

        [Restores(T, "TryGetCurrentCell")]
        public static bool TryGetCurrentCell(InventoryMode_Generic_Terrain self, out GridCell a_cell) {
            a_cell = default;
            if (self.Inventory.ValidVisual == null) return false;
            Vector2Int coordinates = self.Inventory.ValidVisual.GridCoordinates;
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            GridManager.Grid grid = gridManager[self.Inventory.OwnerPlayerId];
            return grid.TryGetCellAtCoord(coordinates, out a_cell);
        }

        [Restores(T, "INPUT_OnEyeDrop")]
        public static bool INPUT_OnEyeDrop(InventoryMode_Generic_Terrain self, InputAction.CallbackContext a_context) {
            if (self.m_selectionMode == InventoryMode_Generic_Terrain.SelectionMode.UPDATING) return false;
            if (!a_context.performed) return false;
            if (!self.TryGetCurrentCell(out GridCell cell)) return false;
            return self.TrySelect(cell.Terrain, null);
        }

        [Restores(T, "HasTerrainTypeChanged")]
        public static bool HasTerrainTypeChanged(InventoryMode_Generic_Terrain self, out TerrainType a_terrainType) {
            if (self.TryGetCurrentCell(out GridCell cell)) a_terrainType = cell.Terrain;
            else a_terrainType = null;
            return a_terrainType != self.m_lastTerrainType;
        }

        [Restores(T, "RefreshPrompt")]
        public static void RefreshPrompt(InventoryMode_Generic_Terrain self, UIV_PromptGroup a_promptGroup) => self.OnCursorPositionChanged(a_promptGroup);

        [Restores(T, ".ctor")]
        public static void Ctor(InventoryMode_Generic_Terrain self) {
            // native: base .ctor only
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            InventoryMode_Generic_Terrain.m_terrainTypesScratch = new List<TerrainType>();
            InventoryMode_Generic_Terrain.s_cache = new List<InventoryMode_Generic_Terrain.TerrainItem>();
        }
    }
}
