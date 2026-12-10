using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Categories;
using Core.Colours;
using Core.Grids;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals.Carousel;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // Inventory / build interaction modes, base layer (ISIL InventoryMode.txt, ActionInventoryMode.txt, InventoryItem.txt,
    // ActorRaycastTargets.txt).
    // InventoryMode fields: +0x10 Inventory, +0x18 CurrentIndex, +0x1C HideHover, +0x20 m_category, +0x28 m_isActive.
    // InventoryMode virtual slots: 4 HasTarget, 5 IsInRange, 8 GetIndexForCurrent, 9 SetCurrentIndexInternal, 10 Dispose,
    // 11 InitInternal, 12 OnHover, 13 NumItems, 14 Populate, 15 RefreshQuantities, 24 GetCost, 41 OnActivateInternal,
    // 42 OnDeactivateInternal, 43 RegisterEventListenersInternal, 45 DeregisterEventListenersInternal.
    public static class R7InvABase {
        const string IM = "Core.UI.Inventory.Modes.InventoryMode";
        const string AIM = "Core.UI.Inventory.Modes.ActionInventoryMode";
        const string II = "Core.UI.Inventory.Modes.InventoryItem";

        // ---------------- InventoryMode ----------------

        [Restores(IM, "get_HasTarget")]
        public static bool IM_get_HasTarget(InventoryMode self) {
            if (self.CurrentIndex < 0) return false;
            return self.CurrentIndex < self.NumItems;
        }

        [Restores(IM, "IsInRange")]
        public static bool IM_IsInRange(InventoryMode self, int a_index) {
            // Native code is byte-identical to get_HasTarget (folded): it tests CurrentIndex, not a_index.
            if (self.CurrentIndex < 0) return false;
            return self.CurrentIndex < self.NumItems;
        }

        [Restores(IM, "Init")]
        public static void IM_Init(InventoryMode self, UIV_Inventory a_inventory, InventoryCategorySO a_category) {
            self.m_category = a_category;
            self.Inventory = a_inventory;
            self.InitInternal();
            self.Populate();
        }

        [Restores(IM, "SetCurrentIndex")]
        public static void IM_SetCurrentIndex(InventoryMode self, int a_index, bool a_silent) {
            self.CurrentIndex = a_index;
            self.SetCurrentIndexInternal(a_index, a_silent);
        }

        [Restores(IM, "SetCurrentIndexInternal")]
        public static void IM_SetCurrentIndexInternal(InventoryMode self, int a_index, bool a_silent) {
            // native body is empty (ret)
        }

        [Restores(IM, "Dispose")]
        public static void IM_Dispose(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "InitInternal")]
        public static void IM_InitInternal(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnHover")]
        public static void IM_OnHover(InventoryMode self, UIV_PlaceStructureHoverInfo a_hoverInfo, int a_index) {
            int cost = self.GetCost(a_index);
            bool hasCost = cost > 0;
            a_hoverInfo.m_currentCost = cost;
            a_hoverInfo.m_costContainer.SetActive(hasCost);
            a_hoverInfo.m_spaceContainer.SetActive(hasCost);
            a_hoverInfo.SetCallToAction(cost > 0 ? a_hoverInfo.m_defaultText : a_hoverInfo.m_freeText);
            a_hoverInfo.m_costLabel.text = cost.ToString();
            a_hoverInfo.RefreshCostColour();
        }

        [Restores(IM, "MarkAsSeen")]
        public static void IM_MarkAsSeen(InventoryMode self, int a_index) {
            // native body is empty (ret)
        }

        [Restores(IM, "GetTag")]
        public static LocalizedString IM_GetTag(InventoryMode self, int a_index) => LocalizedString.Empty;

        [Restores(IM, "ShowMore")]
        public static bool IM_ShowMore(InventoryMode self, int a_index) => false;

        [Restores(IM, "get_HasUnseen")]
        public static bool IM_get_HasUnseen(InventoryMode self) => false;

        [Restores(IM, "NonSubmitSelect")]
        public static void IM_NonSubmitSelect(InventoryMode self, int a_index) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnSelectEnd")]
        public static bool IM_OnSelectEnd(InventoryMode self, int a_index) => false;

        [Restores(IM, "Update")]
        public static void IM_Update(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnCursorOrWorldPositionChanged")]
        public static void IM_OnCursorOrWorldPositionChanged(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnValidVisualChanged")]
        public static void IM_OnValidVisualChanged(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnRotateRight")]
        public static bool IM_OnRotateRight(InventoryMode self) => false;

        [Restores(IM, "OnRotateLeft")]
        public static bool IM_OnRotateLeft(InventoryMode self) => false;

        [Restores(IM, "OnDelete")]
        public static bool IM_OnDelete(InventoryMode self) => false;

        [Restores(IM, "TryShowPanels")]
        public static void IM_TryShowPanels(InventoryMode self, int a_index, UIV_PlaceStructureResourcePanel a_resourcePanel,
                                            UIV_PlaceStructureRebuyPanel a_rebuyPanel, UIV_PlaceStructureDesirePanel a_desirePanel) {
            if (a_resourcePanel == null) return;
            a_resourcePanel.Deactivate(true);
            if (a_rebuyPanel == null) return;
            a_rebuyPanel.Deactivate(true);
            if (a_desirePanel == null) return;
            a_desirePanel.Deactivate(true);
        }

        [Restores(IM, "GetOverrideGridPosition")]
        public static bool IM_GetOverrideGridPosition(InventoryMode self, Vector3 a_worldPosition, ref LevelData.Level a_level, out Vector2Int a_gridPosOut) {
            a_gridPosOut = default;
            return false;
        }

        [Restores(IM, "Activate")]
        public static void IM_Activate(InventoryMode self) {
            if (self.m_isActive) return;
            self.m_isActive = true;
            self.RegisterEventListenersInternal();
            self.OnActivateInternal();
        }

        [Restores(IM, "Deactivate")]
        public static void IM_Deactivate(InventoryMode self) {
            if (!self.m_isActive) return;
            self.m_isActive = false;
            self.DeregisterEventListenersInternal();
            self.OnDeactivateInternal();
        }

        [Restores(IM, "OnActivateInternal")]
        public static void IM_OnActivateInternal(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnDeactivateInternal")]
        public static void IM_OnDeactivateInternal(InventoryMode self) {
            self.Inventory.ValidVisual.ClearValidationMode();
        }

        [Restores(IM, "RegisterEventListeners")]
        public static void IM_RegisterEventListeners(InventoryMode self) => self.RegisterEventListenersInternal();

        [Restores(IM, "RegisterEventListenersInternal")]
        public static void IM_RegisterEventListenersInternal(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "OnSubmit")]
        public static void IM_OnSubmit(InventoryMode self, int a_index) {
            // native body is empty (ret)
        }

        [Restores(IM, "DeregisterEventListeners")]
        public static void IM_DeregisterEventListeners(InventoryMode self) => self.DeregisterEventListenersInternal();

        [Restores(IM, "DeregisterEventListenersInternal")]
        public static void IM_DeregisterEventListenersInternal(InventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(IM, "TryGetSubtitle")]
        public static bool IM_TryGetSubtitle(InventoryMode self, out string a_string) {
            a_string = null;
            return false;
        }

        [Restores(IM, "get_HasSubGroup")]
        public static bool IM_get_HasSubGroup(InventoryMode self) => false;

        [Restores(IM, ".ctor")]
        public static void IM_Ctor(InventoryMode self) {
            // native body is empty (ret)
        }

        // ---------------- ActionInventoryMode ----------------
        // Extra virtual slots: 51 CanPerformAction, 52 OnNewWorldPosition, 55 GetSelectedActor(Vector3, ...),
        // 56 GetSelectedActor(bool, ...).

        [Restores(AIM, "get_ShowCarousel")]
        public static bool AIM_get_ShowCarousel(ActionInventoryMode self) => false;

        [Restores(AIM, "get_NumItems")]
        public static int AIM_get_NumItems(ActionInventoryMode self) => 0;

        [Restores(AIM, "GetIndexForCurrent")]
        public static int AIM_GetIndexForCurrent(ActionInventoryMode self) => 0;

        [Restores(AIM, "Populate")]
        public static void AIM_Populate(ActionInventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(AIM, "RefreshQuantities")]
        public static void AIM_RefreshQuantities(ActionInventoryMode self, bool a_activeOnly) {
            // native body is empty (ret)
        }

        [Restores(AIM, "GetColour")]
        public static Color AIM_GetColour(ActionInventoryMode self, int a_index) => new Color(1f, 1f, 1f, 1f);

        [Restores(AIM, "GetCost")]
        public static int AIM_GetCost(ActionInventoryMode self, int a_index) => 0;

        [Restores(AIM, "GetIcon")]
        public static AssetReferenceSprite AIM_GetIcon(ActionInventoryMode self, int a_index) => null;

        [Restores(AIM, "GetItemState")]
        public static UIV_CarouselItem.EVisualState AIM_GetItemState(ActionInventoryMode self, int a_index) => UIV_CarouselItem.EVisualState.Valid;

        [Restores(AIM, "get_HasTarget")]
        public static bool AIM_get_HasTarget(ActionInventoryMode self) => self.GetSelectedActor(false, out int _, out ActorType _);

        [Restores(AIM, "IsInRange")]
        public static bool AIM_IsInRange(ActionInventoryMode self, int a_index) => self.HasTarget;

        [Restores(AIM, "OnNewWorldPosition")]
        public static void AIM_OnNewWorldPosition(ActionInventoryMode self) {
            // native body is empty (ret)
        }

        [Restores(AIM, "GetSelectedActor")]
        public static bool AIM_GetSelectedActor(ActionInventoryMode self, bool a_resolveConstruction, out int a_actorId, out ActorType a_type) {
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            GridManager.Grid grid = gridManager[self.Inventory.OwnerPlayerId];
            Vector3 position = self.Inventory.ValidVisual.RawGridPosition;
            LevelData.Level level = Grid2D.__f_m_level(grid);
            return self.GetSelectedActor(position, ref level, a_resolveConstruction, out a_actorId, out a_type);
        }

        [Restores(AIM, ".ctor")]
        public static void AIM_Ctor(ActionInventoryMode self) {
            // native body is empty (ret)
        }

        // ---------------- InventoryItem ----------------
        // Fields: +0x10 DisplayDescription, +0x28 DisplayTag, +0x40 Colour, +0x50 Cost, +0x54 Quantity,
        // +0x58 MeetsPlacementRequirements (all auto-property backing fields).

        [Restores(II, "IsValidZone")]
        public static bool II_IsValidZone(InventoryItem self, HashSet<ZonedPropActorType> a_constructionZones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_gridCell) => true;

        [Restores(II, "Return")]
        public static void II_Return(InventoryItem self) {
            // native body is empty (ret)
        }

        [Restores(II, ".ctor")]
        public static void II_Ctor(InventoryItem self) {
            InventoryItem.__bf_DisplayDescription(self) = LocalizedString.Empty;
            InventoryItem.__bf_DisplayTag(self) = LocalizedString.Empty;
            InventoryItem.__bf_Colour(self) = new Color(1f, 1f, 1f, 1f);
            InventoryItem.__bf_Quantity(self) = -1;
        }
    }
}
