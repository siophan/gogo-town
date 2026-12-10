using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Dockable;
using Core.Actors.Types;
using Core.Common;
using Core.Commands;
using Core.GameData.Data;
using Core.Grids;
using Core.Level;
using Core.Sandbox;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Props (+PropItem) and InventoryMode_Generic_Dockables (+DockableItem)
    // (ISIL InventoryMode_Generic_Props*.txt, InventoryMode_Generic_Dockables*.txt).
    // Layout of the concrete modes: +0x30 m_selectedIndex, +0x38 m_list, +0x40 CurrentItem, +0x48 m_allItems,
    // +0x50 m_currentGroup, +0x58 m_ghostActorType, +0x60 Customisation, +0x68 ColourId, +0x70 Quantities.
    // GroupedInventoryItem: +0x60 m_parent, +0x68 GroupType, +0x70 GroupCollection, +0x78 GroupItem,
    // +0x80 m_categoryGroupData, +0x88 CategoryGroupRef, +0xA0 ItemParent, +0xA8 Group, +0xB0 Data, +0xB8 VariationIndex.
    public static class R7InvAProps {
        const string P = "Core.UI.Inventory.Modes.InventoryMode_Generic_Props";
        const string PI = "Core.UI.Inventory.Modes.InventoryMode_Generic_Props/PropItem";
        const string D = "Core.UI.Inventory.Modes.InventoryMode_Generic_Dockables";
        const string DI = "Core.UI.Inventory.Modes.InventoryMode_Generic_Dockables/DockableItem";

        // ---------------- InventoryMode_Generic_Props ----------------

        [Restores(P, "get_Cache")]
        public static List<InventoryMode_Generic_Props.PropItem> Props_get_Cache(InventoryMode_Generic_Props self) => InventoryMode_Generic_Props.s_cache;

        [Restores(P, "CanAdd")]
        public static bool Props_CanAdd(InventoryMode_Generic_Props self, PropActorType a_data) {
            if (a_data is BuildingFitoutActorType) return false;
            if (!a_data.m_appearsInInventory) return false;
            return self.CanPlaceInLevel(a_data);
        }

        [Restores(P, "CanPlaceInLevel")]
        public static bool Props_CanPlaceInLevel(InventoryMode_Generic_Props self, PropActorType a_data) {
            LevelData levelData = self.Inventory.ActiveLevelData;
            if (levelData == null) return true;
            if (self.Inventory.ActiveLevelData.PropCategoryRules == null) return true;
            // Inlined PropCategoryGroup.CanPlaceInLevel.
            PropCategoryGroup rules = self.Inventory.ActiveLevelData.PropCategoryRules;
            return !Enumerable.Contains(rules.HiddenCategories, a_data.PropCategory);
        }

        [Restores(P, "GetCategory")]
        public static UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref Props_GetCategory(InventoryMode_Generic_Props self, PropActorType a_actorType) => a_actorType.PropCategory;

        [Restores(P, "Sort")]
        public static void Props_Sort(InventoryMode_Generic_Props self, List<InventoryMode_Generic_Props.PropItem> a_list) {
            InventoryMode_Grouped<InventoryMode_Generic_Props.PropItem, PropActorType, ActorCategoryCollection_Props.Data>.GroupedInventoryItem
                .Sort(a_list, self.Inventory.PropSortOrder.m_collection);
        }

        [Restores(P, "TryShowPanels")]
        public static void Props_TryShowPanels(InventoryMode_Generic_Props self, int a_index, UIV_PlaceStructureResourcePanel a_resourcePanel,
                                               UIV_PlaceStructureRebuyPanel a_rebuyPanel, UIV_PlaceStructureDesirePanel a_desirePanel) {
            PropActorType prop = self.GetData(a_index);
            a_resourcePanel.Set(prop);
            a_rebuyPanel.Set(prop);
            a_desirePanel.Set(prop);
        }

        [Restores(P, "TryPlaceProp")]
        public static bool Props_TryPlaceProp(InventoryMode_Generic_Props self, InventoryMode_Generic_Props.PropItem a_item) {
            int rotation = 0;
            if (self.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_ActorMove>(out PlacementValidation_ActorMove move))
                rotation = move.m_rotation;
            int cost = CMD_Build_Place.GetExpectedCost(self.Inventory.OwnerActorId, a_item.Data, self.Inventory.ValidVisual.GridCoordinates, rotation);
            bool placed = CMD_Build_Place.Run(self.Inventory.OwnerActorId, a_item.Data, self.Inventory.ValidVisual.GridCoordinates, rotation,
                                              a_item.VariationIndex, self.Customisation);
            if (placed) self.Inventory.SpendAlerts.ShowCostAlert(self.Inventory.ValidVisual.RawUnityPosition, cost);
            return placed;
        }

        [Restores(P, ".ctor")]
        public static void Props_Ctor(InventoryMode_Generic_Props self) {
            // native: base .ctor only
        }

        [Restores(P, ".cctor")]
        public static void Props_Cctor() {
            InventoryMode_Generic_Props.s_cache = new List<InventoryMode_Generic_Props.PropItem>();
        }

        // ---------------- InventoryMode_Generic_Props.PropItem ----------------

        [Restores(PI, "get_Cost")]
        public static int PropItem_get_Cost(InventoryMode_Generic_Props.PropItem self) {
            if ((int)self.GroupType != 0) return 0;
            PropActorType data = self.Data;
            if (SandboxModeHelper.IsSandboxMode) return 0;
            return data.m_placementCost;
        }

        [Restores(PI, "IsValidZone")]
        public static bool PropItem_IsValidZone(InventoryMode_Generic_Props.PropItem self, HashSet<ZonedPropActorType> a_constructionZones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_gridCell) {
            if ((int)self.GroupType != 0) return true;
            return ActorUtils.CanPlaceActorInZone(-1, self.Data, a_constructionZones, a_isStartingLevel, a_canPlaceAnywhere, ref a_gridCell);
        }

        [Restores(PI, ".ctor")]
        public static void PropItem_Ctor(InventoryMode_Generic_Props.PropItem self) {
            // native: base .ctor only
        }

        // ---------------- InventoryMode_Generic_Dockables ----------------

        [Restores(D, "get_Cache")]
        public static List<InventoryMode_Generic_Dockables.DockableItem> Dock_get_Cache(InventoryMode_Generic_Dockables self) => InventoryMode_Generic_Dockables.s_cache;

        [Restores(D, "GetCategory")]
        public static UIDCollectionBase<ActorCategoryCollection_Dockables.Data>.Ref Dock_GetCategory(InventoryMode_Generic_Dockables self, DockableActorType a_actorType) => a_actorType.Category;

        [Restores(D, "Sort")]
        public static void Dock_Sort(InventoryMode_Generic_Dockables self, List<InventoryMode_Generic_Dockables.DockableItem> a_list) {
            InventoryMode_Grouped<InventoryMode_Generic_Dockables.DockableItem, DockableActorType, ActorCategoryCollection_Dockables.Data>.GroupedInventoryItem
                .Sort(a_list, self.Inventory.DockableSortOrder.m_collection);
        }

        [Restores(D, "SetValidationMode")]
        public static void Dock_SetValidationMode(InventoryMode_Generic_Dockables self, DockableActorType a_prop, int a_index) {
            PlacementValidation_Dockable validation = self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_Dockable>();
            validation.Set(a_prop, false);
        }

        [Restores(D, "BeforeHoverVisualChange")]
        public static void Dock_BeforeHoverVisualChange(InventoryMode_Generic_Dockables self, InventoryMode_Generic_Dockables.DockableItem a_item) {
            if (a_item.CanRotate) return;
            if (!self.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_Dockable>(out PlacementValidation_Dockable validation)) return;
            validation.m_rotation = 0;
        }

        [Restores(D, "HasQuantity")]
        public static bool Dock_HasQuantity(InventoryMode_Generic_Dockables self, ActorType a_type) {
            if (a_type is DockableActorType dockable && self.Quantities.TryGetValue(dockable, out (int count, int total) quantity)) {
                if (quantity.count < quantity.total) return true;
                return quantity.total == -1;
            }
            return false;
        }

        [Restores(D, ".ctor")]
        public static void Dock_Ctor(InventoryMode_Generic_Dockables self) {
            // native: base .ctor only
        }

        [Restores(D, ".cctor")]
        public static void Dock_Cctor() {
            InventoryMode_Generic_Dockables.s_cache = new List<InventoryMode_Generic_Dockables.DockableItem>();
        }

        [Restores(DI, ".ctor")]
        public static void DockItem_Ctor(InventoryMode_Generic_Dockables.DockableItem self) {
            // native: base .ctor only
        }
    }
}
