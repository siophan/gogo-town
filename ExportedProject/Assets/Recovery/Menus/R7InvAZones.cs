using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common.Data;
using Core.Common.Data.Types;
using Core.Debugging;
using Core.Events;
using Core.Managers;
using Core.GameData.Data;
using Core.Grids;
using Core.Localization;
using Core.Sandbox;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Zones (+Item) (ISIL InventoryMode_Generic_Zones*.txt), partial.
    // Fields: +0x30 m_selectedIndex, +0x38 m_list, +0x40 CurrentItem, +0x48 m_selectionMode, +0x4C m_lastCheckedCell,
    // +0x50 m_isAdding, +0x51 m_isRemoving, +0x52 m_wasDeleted, +0x53 m_refreshAfterCreate, +0x54 m_selectAfterRefresh,
    // +0x58 m_recentlyCreatedZone, +0x5C m_currentCameraTarget, +0x60 s_cache (instance field despite the name).
    // Item: +0x60 ZoneType, +0x68 ActorId, +0x70 GUID.
    public static class R7InvAZones {
        const string Z = "Core.UI.Inventory.Modes.InventoryMode_Generic_Zones";
        const string ZI = "Core.UI.Inventory.Modes.InventoryMode_Generic_Zones/Item";

        // ---------------- Item ----------------

        [Restores(ZI, "get_DisplayName")]
        public static LocalizedString Item_get_DisplayName(InventoryMode_Generic_Zones.Item self) {
            if (self.ActorId > 0) return ActorUtils.GetActorName(self.ActorId, false);
            return self.ZoneType.m_displayName;
        }

        [Restores(ZI, "get_Icon")]
        public static AssetReferenceSprite Item_get_Icon(InventoryMode_Generic_Zones.Item self) {
            IconModule icon = self.ZoneType.GetModule<IconModule>();
            if (icon == null) return null;
            return icon.m_iconSprite;
        }

        [Restores(ZI, "get_ItemState")]
        public static UIV_CarouselItem.EVisualState Item_get_ItemState(InventoryMode_Generic_Zones.Item self) => UIV_CarouselItem.EVisualState.Valid;

        [Restores(ZI, "get_MeetsPlacementRequirements")]
        public static bool Item_get_MeetsPlacementRequirements(InventoryMode_Generic_Zones.Item self) {
            if (DebugOptions.IgnoreBuildingCosts) return true;
            return GameData_Coins.CanAfford(self.Cost);
        }

        [Restores(ZI, "get_Cost")]
        public static int Item_get_Cost(InventoryMode_Generic_Zones.Item self) {
            ZonedPropActorType zoneType = self.ZoneType;
            if (self.ActorId > 0) return DataSourceValue<int>.GetOrElse(zoneType.CostPerTile, 0);
            PropActorType anchor = zoneType.ZoneAnchor;
            if (anchor == (object)null) throw new NullReferenceException();
            if (SandboxModeHelper.IsSandboxMode) return 0;
            return anchor.m_placementCost;
        }

        [Restores(ZI, "MarkAsSeen")]
        public static void Item_MarkAsSeen(InventoryMode_Generic_Zones.Item self) {
            // native body is empty (ret)
        }

        [Restores(ZI, "SetPlacementVisual")]
        public static void Item_SetPlacementVisual(InventoryMode_Generic_Zones.Item self, PlacementVisual a_visual) {
            if (self.ActorId > 0) {
                PlacementValidation_Zone zone = a_visual.SetValidationMode<PlacementValidation_Zone>();
                zone.Set(self.ActorId, self.ZoneType, false);
                return;
            }
            PropActorType anchor = self.ZoneType.ZoneAnchor;
            PlacementValidation_ActorMove move = a_visual.SetValidationMode<PlacementValidation_ActorMove>();
            move.Set(anchor, false);
        }

        [Restores(ZI, "IsValidZone")]
        public static bool Item_IsValidZone(InventoryMode_Generic_Zones.Item self, HashSet<ZonedPropActorType> a_constructionZones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_gridCell) {
            if (self.ActorId <= 0) return true;
            return !a_constructionZones.Contains(self.ZoneType);
        }

        [Restores(ZI, "SetData")]
        public static void Item_SetData(InventoryMode_Generic_Zones.Item self, ZonedPropActorType a_zoneType) {
            self.ActorId = -1;
            self.ZoneType = a_zoneType;
        }

        [Restores(ZI, "SetData")]
        public static void Item_SetDataActor(InventoryMode_Generic_Zones.Item self, Actor a_actor, ZonedPropActorType a_zonedPropActorType) {
            self.ActorId = Actor.__f_m_id(a_actor);
            self.ZoneType = a_zonedPropActorType;
        }

        [Restores(ZI, "GetAnchor")]
        public static PropActorType Item_GetAnchor(InventoryMode_Generic_Zones.Item self) {
            if (self.ActorId > 0) return null;
            return self.ZoneType.ZoneAnchor;
        }

        [Restores(ZI, ".ctor")]
        public static void Item_Ctor(InventoryMode_Generic_Zones.Item self) {
            // native: base .ctor only
        }

        // ---------------- InventoryMode_Generic_Zones ----------------

        [Restores(Z, "InitInternal")]
        public static void InitInternal(InventoryMode_Generic_Zones self) {
            // native body is empty (ret)
        }

        [Restores(Z, "Dispose")]
        public static void Dispose(InventoryMode_Generic_Zones self) {
            self.DisposeInternal();
            self.m_wasDeleted = false;
            self.m_refreshAfterCreate = false;
            self.m_selectAfterRefresh = -1;
        }

        [Restores(Z, "OnActivateInternal")]
        public static void OnActivateInternal(InventoryMode_Generic_Zones self) {
            // native body is empty (ret)
        }

        [Restores(Z, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(InventoryMode_Generic_Zones self) {
            self.Inventory.ValidVisual.ClearValidationMode();
            self.m_currentCameraTarget = -1;
        }

        [Restores(Z, "DisposeInternal")]
        public static void DisposeInternal(InventoryMode_Generic_Zones self) {
            InventoryMode_Generic<InventoryMode_Generic_Zones.Item>.ReturnAll(self.m_list, self.s_cache);
        }

        [Restores(Z, "RegisterEventListenersInternal")]
        public static void RegisterEventListenersInternal(InventoryMode_Generic_Zones self) {
            GlobalEvents.OnZoneCellModified.AddListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
            GlobalEvents.OnZoneCreated.AddListener(new Action<int, int, ZonedPropActorType>(self.EVENT_OnZoneCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(Z, "DeregisterEventListenersInternal")]
        public static void DeregisterEventListenersInternal(InventoryMode_Generic_Zones self) {
            GlobalEvents.OnZoneCellModified.RemoveListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
            GlobalEvents.OnZoneCreated.RemoveListener(new Action<int, int, ZonedPropActorType>(self.EVENT_OnZoneCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(Z, "IsListedZone")]
        public static bool IsListedZone(InventoryMode_Generic_Zones self, int a_zoneId) {
            foreach (InventoryMode_Generic_Zones.Item item in self.ActiveList) {
                if (item.ActorId > 0 && item.ActorId == a_zoneId) return true;
            }
            return false;
        }

        [Restores(Z, "GetIndexForType")]
        public static int GetIndexForType(InventoryMode_Generic_Zones self, ZonedPropActorType a_type) {
            for (int i = 0; i < self.ActiveList.Count; i++) {
                InventoryMode_Generic_Zones.Item item = self.ActiveList[i];
                if (item.ActorId > 0) continue;
                if (item.ZoneType == a_type) return i;
            }
            return -1;
        }

        [Restores(Z, "GetIndexForActorId")]
        public static int GetIndexForActorId(InventoryMode_Generic_Zones self, int a_actorId) {
            for (int i = 0; i < self.ActiveList.Count; i++) {
                if (self.ActiveList[i].ActorId == a_actorId) return i;
            }
            return -1;
        }

        [Restores(Z, "OnSelectEnd")]
        public static bool OnSelectEnd(InventoryMode_Generic_Zones self, int a_index) {
            self.m_isAdding = false;
            self.m_isRemoving = false;
            self.m_lastCheckedCell = -1;
            return false;
        }

        [Restores(Z, "SetCurrentIndexInternal")]
        public static void SetCurrentIndexInternal(InventoryMode_Generic_Zones self, int a_index, bool a_silent) {
            self.__base_SetCurrentIndexInternal(a_index, a_silent);
            if (self.CurrentItem != null) {
                if (self.CurrentItem.ActorId <= 0) {
                    self.m_selectionMode = InventoryMode_Generic_Zones.ESelectionMode.CREATING;
                } else {
                    self.m_selectionMode = InventoryMode_Generic_Zones.ESelectionMode.MODIFYING;
                    if (self.m_recentlyCreatedZone != self.CurrentItem.ActorId) self.m_recentlyCreatedZone = -1;
                    if (self.m_recentlyCreatedZone == -1) self.JumpTo(self.CurrentItem);
                }
            }
            UIV_Inventory inventory = self.Inventory;
            inventory.m_jumpToZonePrompt.Deactivate(true);
            inventory.m_showZonePropsPrompt.Deactivate(true);
        }

        [Restores(Z, "IsValidZone")]
        public static bool IsValidZone(InventoryMode_Generic_Zones self, int a_index, HashSet<ZonedPropActorType> a_constructionZones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) {
            return self.ActiveList[a_index].IsValidZone(a_constructionZones, a_isStartingLevel, a_canPlaceAnywhere, ref a_cell);
        }

        [Restores(Z, "Update")]
        public static void Update(InventoryMode_Generic_Zones self) {
            if (self.CurrentItem == null) return;
            self.TryRefresh();
            if (self.CurrentItem.ActorId > 0 && self.m_selectionMode == InventoryMode_Generic_Zones.ESelectionMode.MODIFYING)
                self.DoModifyUpdate();
            self.TryRefresh();
        }

        [Restores(Z, "TryRefresh")]
        public static void TryRefresh(InventoryMode_Generic_Zones self) {
            if (self.m_wasDeleted) self.RefreshAfterDelete();
            if (!self.m_refreshAfterCreate) return;
            bool hasCurrent = self.CurrentItem != null;
            self.m_refreshAfterCreate = false;
            if (!hasCurrent) {
                self.RefreshAfterDelete();
                return;
            }
            if (self.m_selectAfterRefresh > 0) {
                self.Populate();
                int created = self.GetIndexForActorId(self.m_selectAfterRefresh);
                if (created != -1) {
                    self.m_selectAfterRefresh = -1;
                    self.RefreshAtIndex(created);
                    return;
                }
            }
            InventoryMode_Generic_Zones.Item current = self.CurrentItem;
            if (current.ActorId <= 0) {
                self.RefreshAfterDelete();
                return;
            }
            int actorId = current.ActorId;
            ZonedPropActorType zoneType = current.ZoneType;
            self.m_isAdding = false;
            self.m_isRemoving = false;
            self.m_lastCheckedCell = -1;
            self.Populate();
            int index = self.GetIndexForActorId(actorId);
            if (index == -1) index = self.GetIndexForType(zoneType);
            self.RefreshAtIndex(index);
        }

        [Restores(Z, "JumpToCurrentZone")]
        public static void JumpToCurrentZone(InventoryMode_Generic_Zones self) => self.JumpTo(self.ActiveList[self.m_selectedIndex]);

        [Restores(Z, "EVENT_OnZoneCreated")]
        public static void EVENT_OnZoneCreated(InventoryMode_Generic_Zones self, int a_createdBy, int a_zoneId, ZonedPropActorType a_zones) {
            self.m_refreshAfterCreate = true;
            if (self.Inventory.OwnerActorId != a_createdBy) return;
            self.m_selectAfterRefresh = a_zoneId;
            self.m_recentlyCreatedZone = a_zoneId;
        }

        [Restores(Z, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(InventoryMode_Generic_Zones self, int a_actorId, ActorType a_actorType) {
            if (!(a_actorType is ZonedPropActorType)) return;
            if (!self.IsListedZone(a_actorId)) return;
            if (self.CurrentItem != null && self.CurrentItem.ActorId > 0 && self.CurrentItem.ActorId == a_actorId) {
                self.m_wasDeleted = true;
                return;
            }
            self.RefreshTryingToKeepPosition();
        }

        [Restores(Z, "RefreshAfterDelete")]
        public static void RefreshAfterDelete(InventoryMode_Generic_Zones self) {
            self.m_wasDeleted = false;
            ZonedPropActorType zoneType = self.CurrentItem != null ? self.CurrentItem.ZoneType : null;
            self.Populate();
            int index = 0;
            if (zoneType != null) index = self.GetIndexForType(zoneType);
            self.RefreshAtIndex(index);
        }

        [Restores(Z, "RefreshAtIndex")]
        public static void RefreshAtIndex(InventoryMode_Generic_Zones self, int a_index) {
            int count = self.ActiveList.Count;
            int index;
            if (a_index < 0) index = 0;
            else index = a_index > count - 1 ? count - 1 : a_index;
            self.CurrentIndex = index;
            self.SetCurrentIndexInternal(index, false);
            self.Inventory.RefreshCarousel();
            self.Inventory.OnCursorCellChanged();
            self.Inventory.RefreshMode();
        }

        [Restores(Z, "RefreshPrompt")]
        public static void RefreshPrompt(InventoryMode_Generic_Zones self, UIV_PromptGroup a_promptGroup) => self.OnCursorPositionChanged(a_promptGroup);

        [Restores(Z, "GetAnchorProp")]
        public static PropActorType GetAnchorProp(InventoryMode_Generic_Zones self, int a_index) {
            InventoryMode_Generic_Zones.Item item = self.ActiveList[a_index];
            // Inlined Item.GetAnchor.
            if (item.ActorId > 0) return null;
            return item.ZoneType.ZoneAnchor;
        }

        [Restores(Z, ".ctor")]
        public static void Ctor(InventoryMode_Generic_Zones self) {
            self.m_currentCameraTarget = -1;
            self.s_cache = new List<InventoryMode_Generic_Zones.Item>();
        }
    }
}
