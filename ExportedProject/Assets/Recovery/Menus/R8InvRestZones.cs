using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Assets;
using Core.Commands;
using Core.Common.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Core.Zones;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Zones: the methods pass 7 left (ISIL InventoryMode_Generic_Zones.txt + objdis).
    // Fields: +0x30 m_selectedIndex, +0x38 m_list, +0x40 CurrentItem, +0x48 m_selectionMode, +0x4C m_lastCheckedCell,
    // +0x50 m_isAdding, +0x51 m_isRemoving, +0x53 m_refreshAfterCreate, +0x54 m_selectAfterRefresh, +0x5C m_currentCameraTarget,
    // +0x60 s_cache. Item: +0x60 ZoneType, +0x68 ActorId.
    public static class R8InvRestZones {
        const string Z = "Core.UI.Inventory.Modes.InventoryMode_Generic_Zones";

        [Restores(Z, ".cctor")]
        public static void Cctor() {
            InventoryMode_Generic_Zones.s_trySetCellColour = new ProfilerMarker("TrySetCellColour");
        }

        [Restores(Z, "GetGenericAlert")]
        public static bool GetGenericAlert(InventoryMode_Generic_Zones self, ZonePlacementUtils.EFailReason a_reason, out LocalizedString a_reasonText) {
            a_reasonText = LocalizedString.Empty;
            string key;
            switch (a_reason) {
                case ZonePlacementUtils.EFailReason.AddFail_UnableToAfford: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_UnableToAfford"; break;
                case ZonePlacementUtils.EFailReason.AddFail_AreaCapReached: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_AreaCapReached"; break;
                case ZonePlacementUtils.EFailReason.AddFail_HeightCapReached: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_HeightCapReached"; break;
                case ZonePlacementUtils.EFailReason.AddFail_WidthCapReached: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_WidthCapReached"; break;
                case ZonePlacementUtils.EFailReason.AddFail_IsLinkedZone: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_IsLinkedZone"; break;
                case ZonePlacementUtils.EFailReason.AddFail_AlreadyHasZone: key = "UI/PlaceStructure/ZoneCustomisation/AddFail_AlreadyHasZone"; break;
                case ZonePlacementUtils.EFailReason.RemoveFail_ContainsSubActors: key = "UI/PlaceStructure/ZoneCustomisation/RemoveFail_ContainsSubActors"; break;
                case ZonePlacementUtils.EFailReason.RemoveFail_Anchor: key = "UI/PlaceStructure/ZoneCustomisation/RemoveFail_Anchor"; break;
                default: return false;
            }
            a_reasonText = new LocalizedString(key);
            return true;
        }

        [Restores(Z, "GetDescription")]
        public static LocalizedString GetDescription(InventoryMode_Generic_Zones self, int a_index) {
            InventoryMode_Generic_Zones.Item item = self.ActiveList[a_index];
            if (item.ActorId <= 0) return item.DisplayDescription;
            if (!SingletonManager<ActorManager>.Instance.TryGetNonDestroyedActor(item.ActorId, out Actor _)) return LocalizedString.Empty;
            LocalizedString text = new LocalizedString("UI/PlaceStructure/Zones/ZoneSize");
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(item.ActorId);
            SingletonManager<RuntimeDataManager>.Instance.TryGetModule(out ZoneCacheManager zoneCache);
            RectInt bounds = zoneCache.GetBounds(item.ActorId);

            int maxWidth = DataSourceValue<int>.GetOrElse(item.ZoneType.MaxZoneWidth, 0);
            int width = bounds.width;
            if (width < maxWidth) text.SetParameter("WIDTH_CURRENT", width);
            else text.SetParameter("WIDTH_CURRENT", string.Format("<style=\"Neg\">{0}</style>", width));
            text.SetParameter("WIDTH_MAX", maxWidth);

            int maxHeight = DataSourceValue<int>.GetOrElse(item.ZoneType.MaxZoneHeight, 0);
            int height = bounds.height;
            if (height < maxHeight) text.SetParameter("HEIGHT_CURRENT", height);
            else text.SetParameter("HEIGHT_CURRENT", string.Format("<style=\"Neg\">{0}</style>", height));
            text.SetParameter("HEIGHT_MAX", maxHeight);

            int maxArea = DataSourceValue<int>.GetOrElse(item.ZoneType.MaxZoneSize, 0);
            if (footprintC.Footprint.Count < maxArea) text.SetParameter("AREA_CURRENT", footprintC.Footprint.Count);
            else text.SetParameter("AREA_CURRENT", string.Format("<style=\"Neg\">{0}</style>", footprintC.Footprint.Count));
            text.SetParameter("AREA_MAX", maxArea);
            return text;
        }

        [Restores(Z, "Populate")]
        public static void Populate(InventoryMode_Generic_Zones self) {
            InventoryMode_Generic<InventoryMode_Generic_Zones.Item>.ReturnAll(self.m_list, self.s_cache);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.Inventory.OwnerPlayerId];
            LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid).LevelIndex, null);
            if (levelData == null || !levelData.m_canModifyZones) return;
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> zoneActorList)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType<ZonedPropActorType>(ref zoneActorList);
                SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props propsData);
                using (ThreadSafeListPool<PropActorType>.Get(out List<PropActorType> ownedProps)) {
                    propsData.GetEntries(ref ownedProps);
                    Dictionary<ZonedPropActorType, HashSet<Actor>> zoneActors = new Dictionary<ZonedPropActorType, HashSet<Actor>>();
                    Dictionary<ZonedPropActorType, int> zoneCounts = new Dictionary<ZonedPropActorType, int>();
                    foreach (Actor actor in zoneActorList) {
                        if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) continue;
                        if (!self.IsValidZone(actor, zoneType)) continue;
                        zoneActors.TryAdd(zoneType, new HashSet<Actor>());
                        zoneActors[zoneType].Add(actor);
                    }
                    foreach (PropActorType prop in ownedProps) {
                        if (!(prop is ZonedPropActorType zoneType)) continue;
                        zoneCounts[zoneType] = propsData.GetCount(zoneType.GUID);
                    }
                    if (DebugOptions.UnlockEverything) {
                        using (ThreadSafeListPool<ZonedPropActorType>.Get(out List<ZonedPropActorType> allZones)) {
                            SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref allZones);
                            foreach (ZonedPropActorType zoneType in allZones) {
                                if (!zoneType.PlayerCanModify) continue;
                                if (!zoneCounts.TryGetValue(zoneType, out int _)) zoneCounts[zoneType] = -1;
                            }
                        }
                    }
                    foreach (KeyValuePair<ZonedPropActorType, int> pair in zoneCounts) {
                        ZonedPropActorType zoneType = pair.Key;
                        int count = pair.Value;
                        int remaining = count;
                        if (zoneActors.TryGetValue(zoneType, out HashSet<Actor> placed)) {
                            foreach (Actor actor in placed) {
                                if (self.TryAdd(actor, zoneType)) remaining--;
                            }
                        }
                        if (count == -1) remaining = remaining > 1 ? remaining : 1;
                        for (int i = 0; i < remaining; i++) self.TryAdd(zoneType);
                    }
                }
            }
            self.m_list.Sort(PopulateSort);
        }

        // <>c.<Populate>b__22_0
        static int PopulateSort(InventoryMode_Generic_Zones.Item a, InventoryMode_Generic_Zones.Item b) {
            if (a.ZoneType == b.ZoneType) return (b.ActorId > 0).CompareTo(a.ActorId > 0);
            return a.ZoneType.GUID.CompareTo(b.ZoneType.GUID);
        }

        [Restores(Z, "OnSelect")]
        public static bool OnSelect(InventoryMode_Generic_Zones self, int a_index) {
            self.m_selectedIndex = a_index;
            InventoryMode_Generic_Zones.Item item = self.ActiveList[a_index];
            if (item.ActorId <= 0) {
                if (!self.MeetsPlacementRequirements(a_index)) return false;
                PropActorType anchor = item.ActorId > 0 ? null : item.ZoneType.ZoneAnchor; // inlined Item.GetAnchor
                int cost = CMD_Build_Place.GetExpectedCost(self.Inventory.OwnerActorId, anchor, self.Inventory.ValidVisual.GridCoordinates, 0);
                if (CMD_Build_Place.Run(self.Inventory.OwnerActorId, anchor, self.Inventory.ValidVisual.GridCoordinates, 0, 0, null))
                    self.Inventory.SpendAlerts.ShowCostAlert(self.Inventory.ValidVisual.RawUnityPosition, cost);
                self.Populate();
                return true;
            }
            GridManager.Grid grid = null;
            GridCell cell = default;
            ZonePlacementUtils.EFailReason reason;
            LocalizedString reasonText;
            if (self.TryGetTargetCoordinates(out grid, out cell)
                && cell.Actors.Contains(self.ActiveList[self.m_selectedIndex].ActorId)) {
                if (ZonePlacementUtils.CanRemoveCell(self.CurrentItem.ActorId, ref cell, out reason)) {
                    self.m_isAdding = false;
                    self.m_isRemoving = true;
                    self.m_lastCheckedCell = -1;
                }
                if (reason == ZonePlacementUtils.EFailReason.None) return false;
                if (!self.GetGenericAlert(reason, out reasonText)) return false;
                self.Inventory.SpendAlerts.ShowGenericAlert(self.Inventory.ValidVisual.RawUnityPosition, reasonText, false);
                return false;
            }
            if (ZonePlacementUtils.CanAddCell(self.CurrentItem.ActorId, ref cell, out reason)) {
                self.m_isAdding = true;
                self.m_isRemoving = false;
                self.m_lastCheckedCell = -1;
            }
            if (reason == ZonePlacementUtils.EFailReason.None) return false;
            if (!self.GetGenericAlert(reason, out reasonText)) return false;
            self.Inventory.SpendAlerts.ShowGenericAlert(self.Inventory.ValidVisual.RawUnityPosition, reasonText, false);
            return false;
        }

        [Restores(Z, "SetHoverVisual")]
        public static void SetHoverVisual(InventoryMode_Generic_Zones self, int a_index) {
            if (self.ActiveList[a_index].ActorId <= 0) {
                InventoryMode_Generic_Zones.Item item = self.ActiveList[a_index];
                PropActorType anchor = item.ActorId > 0 ? null : item.ZoneType.ZoneAnchor; // inlined Item.GetAnchor
                if (anchor != null) {
                    self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_ActorMove>().Set(anchor, false);
                    return;
                }
            }
            // Inlined PlacementVisual.Clear(false, true).
            PlacementVisual visual = self.Inventory.ValidVisual;
            visual.ClearCells(false, true);
            if (visual.m_activePlacementValidation != null) visual.m_activePlacementValidation.ClearAll();
            visual.ClearValidationMode();
            PlacementVisual.__bf_IsValid(visual) = false;
            // Inlined InventoryMode_Generic<Item>.SetHoverVisual.
            self.m_selectedIndex = a_index;
            self.ActiveList[a_index].SetPlacementVisual(self.Inventory.ValidVisual);
        }

        [Restores(Z, "OnZoneUpdated")]
        public static void OnZoneUpdated(InventoryMode_Generic_Zones self, Vector2Int a_coordinate) {
            self.Inventory.RefreshDescription(self.CurrentIndex);
            PlacementVisual visual = self.Inventory.ValidVisual;
            if (visual.m_activePlacementValidation != null) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance[visual.BoundLocalPlayerId];
                if (visual.m_zoneCellsMap.TryGetValue(a_coordinate, out PlacementZoneCell zoneCell)) {
                    visual.m_activePlacementValidation.UpdateZoneCell(visual.GridCoordinates, zoneCell, grid, a_coordinate);
                }
            }
            self.Inventory.OnCursorCellChanged();
        }

        [Restores(Z, "PlacementCellContainsCurrentZone")]
        public static bool PlacementCellContainsCurrentZone(InventoryMode_Generic_Zones self, out GridManager.Grid a_grid, out GridCell a_cell) {
            a_cell = default;
            a_grid = null;
            if (!self.TryGetTargetCoordinates(out a_grid, out a_cell)) return false;
            InventoryMode_Generic_Zones.Item item = self.ActiveList[self.m_selectedIndex];
            return a_cell.Actors.Contains(item.ActorId);
        }

        [Restores(Z, "TryGetTargetCoordinates")]
        public static bool TryGetTargetCoordinates(InventoryMode_Generic_Zones self, out GridManager.Grid a_grid, out GridCell a_cell) {
            a_cell = default;
            a_grid = null;
            if (self.m_selectedIndex < 0) return false;
            Vector2Int unused = self.Inventory.ValidVisual.GridCoordinates;
            a_grid = SingletonManager<GridManager>.Instance[self.Inventory.OwnerPlayerId];
            Vector2Int coordinates = self.Inventory.ValidVisual.GridCoordinates;
            return a_grid.TryGetCellAtCoord(coordinates, out a_cell);
        }

        [Restores(Z, "TryGetCoordinates")]
        public static bool TryGetCoordinates(InventoryMode_Generic_Zones self, Vector2Int a_coordinates, out GridManager.Grid a_grid, out GridCell a_cell) {
            // Native ignores a_coordinates and uses the placement visual's grid coordinates.
            a_grid = SingletonManager<GridManager>.Instance[self.Inventory.OwnerPlayerId];
            return a_grid.TryGetCellAtCoord(self.Inventory.ValidVisual.GridCoordinates, out a_cell);
        }

        [Restores(Z, "DoModifyUpdate")]
        public static void DoModifyUpdate(InventoryMode_Generic_Zones self) {
            if (self.m_selectedIndex < 0) return;
            if (!self.m_isAdding && !self.m_isRemoving) return;
            InventoryMode_Generic_Zones.Item item = self.ActiveList[self.m_selectedIndex];
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(item.ActorId, out Actor _)) return;
            if (!self.TryGetTargetCoordinates(out GridManager.Grid _, out GridCell cell)) return;
            if (cell.Index == self.m_lastCheckedCell) return;
            int cost = CMD_Build_EditZone.CalculateCost(item.ActorId, cell.Index, self.m_isAdding);
            self.Inventory.SpendAlerts.ShowCostAlert(self.Inventory.ValidVisual.RawUnityPosition, cost);
            CMD_Build_EditZone.Run(self.Inventory.OwnerActorId, item.ActorId, cell.Index, self.m_isAdding);
            self.Inventory.ValidVisual.OnSuccessAction(self);
            self.m_lastCheckedCell = cell.Index;
        }

        [Restores(Z, "TryAdd")]
        public static void TryAdd(InventoryMode_Generic_Zones self, ZonedPropActorType a_zoneType) {
            if (!a_zoneType.PlayerCanModify) return;
            InventoryMode_Generic_Zones.Item item = InventoryMode_Generic<InventoryMode_Generic_Zones.Item>.GetOrCreateItem(self.s_cache);
            self.m_list.Add(item);
            // Inlined Item.SetData(ZonedPropActorType).
            item.ActorId = -1;
            item.ZoneType = a_zoneType;
        }

        [Restores(Z, "IsValidZone")]
        public static bool IsValidZoneActor(InventoryMode_Generic_Zones self, Actor a_actor, ZonedPropActorType a_zoneType) {
            if (!a_zoneType.PlayerCanModify) return false;
            if (!PositionModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out PositionModule.Component positionC)) return true;
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
            return SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(level.LevelIndex, null).m_canModifyZones;
        }

        [Restores(Z, "TryAdd")]
        public static bool TryAddActor(InventoryMode_Generic_Zones self, Actor a_actor, ZonedPropActorType a_zoneType) {
            if (!self.IsValidZone(a_actor, a_zoneType)) return false;
            InventoryMode_Generic_Zones.Item item = InventoryMode_Generic<InventoryMode_Generic_Zones.Item>.GetOrCreateItem(self.s_cache);
            self.m_list.Add(item);
            // Inlined Item.SetData(Actor, ZonedPropActorType).
            item.ActorId = Actor.__f_m_id(a_actor);
            item.ZoneType = a_zoneType;
            return true;
        }

        [Restores(Z, "JumpTo")]
        public static void JumpTo(InventoryMode_Generic_Zones self, InventoryMode_Generic_Zones.Item a_targetItem) {
            if (a_targetItem.ActorId <= 0) return;
            int target = a_targetItem.ActorId;
            if (self.m_currentCameraTarget == target) return;
            if (ZoneUtils.TryGetZoneAnchor(target, out int anchor)) target = anchor;
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(target);
            PositionModule.Component positionC = PositionModule.Component.Components.Get(target);
            PositionModule.Component ownerPositionC = PositionModule.Component.Components.Get(self.Inventory.OwnerActorId);
            LevelData.Level targetLevel = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
            LevelData.Level ownerLevel = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref ownerPositionC));
            if (ownerLevel.LevelIndex != targetLevel.LevelIndex) return;
            self.m_currentCameraTarget = target;
            Vector2Int first = footprintC.Footprint[0];
            Vector3 position = positionC.UnityWorldPosition;
            Vector3 worldTarget = new Vector3(first.x + position.x + 0.5f, position.y + 0f + 0f, first.y + position.z + 0.5f);
            UIMenu_PlaceStructure menu = (UIMenu_PlaceStructure)self.Inventory.m_parent;
            menu.SetWorldTarget(worldTarget, true);
        }

        [Restores(Z, "TrySetCellColour")]
        public static bool TrySetCellColour(PlacementZoneCell a_cell, UIV_Inventory a_source, GridManager.Grid a_activeGrid, Vector2Int a_gridPos) {
            using (InventoryMode_Generic_Zones.s_trySetCellColour.Auto()) {
                if (!(a_source.m_activeMode is InventoryMode_Generic_Zones mode)) return false;
                if (!a_activeGrid.TryGetCellAtCoord(a_gridPos, out GridCell cell)) return false;
                InventoryMode_Generic_Zones.Item current = mode.CurrentItem;
                if (!cell.Actors.Contains(current.ActorId)) return false;
                if (ZonePlacementUtils.CanRemoveCell(current.ActorId, ref cell, out ZonePlacementUtils.EFailReason _)) {
                    a_cell.SetColour(current.ZoneType.ZoneBaseColour, current.ZoneType.ZoneSymbolColour);
                } else {
                    Color invalid = new Color(1f, 0f, 0f, 0.8f); // 0x184808CF0
                    a_cell.SetColour(invalid, invalid);
                }
                return true;
            }
        }

        [Restores(Z, "EVENT_OnZoneFootprintModified")]
        public static void EVENT_OnZoneFootprintModified(InventoryMode_Generic_Zones self, int a_zoneId, GridManager.Grid a_grid, int a_gridIndex, bool a_isAdd) {
            if (self.CurrentItem == null) return;
            if (self.CurrentItem.ActorId <= 0) return;
            if (a_zoneId != self.CurrentItem.ActorId) return;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(a_grid)[a_gridIndex];
            self.OnZoneUpdated(cell.Coordinates);
        }

        [Restores(Z, "RefreshTryingToKeepPosition")]
        public static void RefreshTryingToKeepPosition(InventoryMode_Generic_Zones self) {
            InventoryMode_Generic_Zones.Item current = self.CurrentItem;
            int actorId;
            ZonedPropActorType zoneType;
            if (current != null && current.ActorId > 0) {
                actorId = current.ActorId;
                zoneType = current.ZoneType;
            } else {
                actorId = -1;
                zoneType = current != null ? current.ZoneType : null;
            }
            self.Populate();
            int actorIndex = actorId != -1 ? self.GetIndexForActorId(actorId) : -1;
            int typeIndex = -1;
            if (zoneType != null) typeIndex = self.GetIndexForType(zoneType);
            int index;
            if (actorIndex != -1) index = actorIndex;
            else if (typeIndex != -1) index = typeIndex;
            else index = 0;
            self.RefreshAtIndex(index);
        }

        [Restores(Z, "RefreshAfterCreate")]
        public static void RefreshAfterCreate(InventoryMode_Generic_Zones self) {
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

        [Restores(Z, "OnCursorPositionChanged")]
        public static void OnCursorPositionChanged(InventoryMode_Generic_Zones self, UIV_PromptGroup a_promptGroup) {
            if (!self.TryGetTargetCoordinates(out GridManager.Grid _, out GridCell cell)) return;
            if (ZonePlacementUtils.CanAddCell(self.CurrentItem.ActorId, ref cell, out ZonePlacementUtils.EFailReason _)) {
                UIV_Prompt.Data add = self.Inventory.m_addZoneCellPrompt;
                if (a_promptGroup.HasPrompt(add)) return;
                a_promptGroup.Clear();
                a_promptGroup.AddPrompt(add);
                return;
            }
            if (ZonePlacementUtils.CanRemoveCell(self.CurrentItem.ActorId, ref cell, out ZonePlacementUtils.EFailReason _)) {
                UIV_Prompt.Data remove = self.Inventory.m_removeZoneCellPrompt;
                if (a_promptGroup.HasPrompt(remove)) return;
                a_promptGroup.Clear();
                a_promptGroup.AddPrompt(remove);
                return;
            }
            a_promptGroup.Clear();
        }
    }
}
