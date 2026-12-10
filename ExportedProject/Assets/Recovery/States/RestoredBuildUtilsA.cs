using System;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Placement;
using Core.Actors.Tags;
using Core.Actors.Types;
using Core.Common;
using Core.Common.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Story;
using Core.Tools.Extensions;
using Core.Transitions.Subways;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.States {
    // Build-mode utilities (ISIL GameData_Coins.txt, PropModifyUtils.txt, ZonePlacementUtils.txt,
    // PropPlacementUtils.txt, TagsComponent.txt; Ghidra for CanAddCell / IsMaxDimension / CanRemoveCell /
    // GetAvailableQuantity<TActor,TInventory>).
    public static class RestoredBuildUtilsA {
        const string COINS = "Core.GameData.Data.GameData_Coins";
        const string PMU = "Core.Actors.Placement.PropModifyUtils";
        const string ZPU = "Core.Actors.Placement.ZonePlacementUtils";
        const string PPU = "Core.Actors.Placement.PropPlacementUtils";

        // ---------------- GameData_Coins ----------------

        [Restores(COINS, ".ctor")]
        public static void Coins_Ctor(GameData_Coins self) { }

        [Restores(COINS, "AddCoins")]
        public static void Coins_AddCoins(int a_value) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return;
            ref int amount = ref GameData_Currency.__f_m_amount(coins);
            int previous = amount;
            int value = previous + a_value;
            int cap = GameData_Currency.__f_m_cap(coins);
            if (cap > 0) {
                if (value < 0) value = 0;
                else if (value > cap) value = cap;
            } else if (value < 0) {
                value = 0;
            }
            amount = value;
            if (previous != value)
                coins.TriggerOnChanged(value, value - previous, GameData_Currency.__f_m_cap(coins));
        }

        [Restores(COINS, "SetCoinCap")]
        public static void Coins_SetCoinCap(int a_cap) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return;
            GameData_Currency.__f_m_cap(coins) = a_cap;
            ref int amount = ref GameData_Currency.__f_m_amount(coins);
            if (a_cap > 0) {
                int value = amount;
                if (value < 0) value = 0;
                else if (value > a_cap) value = a_cap;
                amount = value;
            }
            coins.TriggerOnChanged(amount, 0, a_cap);
        }

        [Restores(COINS, "StringToValue")]
        public static int Coins_StringToValue(string a_amount) {
            if (a_amount != null && int.TryParse(a_amount, out int parsed)) return parsed;
            // Native returns 0 when the coin data exists and reads the cap of the (null) data otherwise.
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return 0;
            return GameData_Currency.__f_m_cap(coins);
        }

        [Restores(COINS, "GetValue")]
        public static int Coins_GetValue() {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return 0;
            return GameData_Currency.__f_m_amount(coins);
        }

        // ---------------- PropModifyUtils ----------------

        [Restores(PMU, ".cctor")]
        public static void PMU_Cctor() {
            PropModifyUtils.__f_MoveTag() = new CachedAsset<TagSO>("TagSO_Prop_Move");
            PropModifyUtils.__f_NoMoveTag() = new CachedAsset<TagSO>("TagSO_Prop_NoMove");
            PropModifyUtils.__f_DeleteTag() = new CachedAsset<TagSO>("TagSO_Prop_Delete");
            PropModifyUtils.__f_NoDeleteTag() = new CachedAsset<TagSO>("TagSO_Prop_NoDelete");
        }

        [Restores(PMU, "HasMoveTag")]
        public static bool PMU_HasMoveTag(int a_actorId) {
            if (PropModifyUtils.__f_MoveTag() == null) return false;
            return TagsComponent.HasTag(a_actorId, PropModifyUtils.__f_MoveTag().Value);
        }

        [Restores(PMU, "HasNoMoveTag")]
        public static bool PMU_HasNoMoveTag(int a_actorId) {
            if (PropModifyUtils.__f_NoMoveTag() == null) return false;
            return TagsComponent.HasTag(a_actorId, PropModifyUtils.__f_NoMoveTag().Value);
        }

        [Restores(PMU, "HasDeleteTag")]
        public static bool PMU_HasDeleteTag(int a_actorId) {
            if (PropModifyUtils.__f_DeleteTag() == null) return false;
            return TagsComponent.HasTag(a_actorId, PropModifyUtils.__f_DeleteTag().Value);
        }

        [Restores(PMU, "HasNoDeleteTag")]
        public static bool PMU_HasNoDeleteTag(int a_actorId) {
            if (PropModifyUtils.__f_NoDeleteTag() == null) return false;
            return TagsComponent.HasTag(a_actorId, PropModifyUtils.__f_NoDeleteTag().Value);
        }

        [Restores(PMU, "IsFreeToUse")]
        public static bool PMU_IsFreeToUse(int a_playerId, int a_actorId) {
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Build)) return false;
            if (!DisabledActors.CanSelectInBuildMode(a_actorId, a_playerId, true)) return false;
            if (ActorInfoRuntimeData.IsInUseByPlayer(a_actorId, -1)) return false;
            if (LimboComponent.Components.Has(a_actorId)) return false;
            return true;
        }

        [Restores(PMU, "CanPickUp")]
        public static bool PMU_CanPickUp(int a_playerId, int a_actorId) {
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Build)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!PropModifyUtils.IsFreeToUse(a_playerId, a_actorId)) return false;
            return actor.CanMove();
        }

        [Restores(PMU, "CanMove")]
        public static bool PMU_CanMove(int a_playerId, int a_actorId) {
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Build)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (PropModifyUtils.HasMoveTag(a_actorId)) return true;
            if (PropModifyUtils.HasNoMoveTag(a_actorId)) return false;
            if (!PropModifyUtils.IsFreeToUse(a_playerId, a_actorId)) return false;
            return actor.CanMove();
        }

        [Restores(PMU, "CanDelete")]
        public static bool PMU_CanDelete(int a_playerId, int a_actorId) {
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Build)) return false;
            StoryManager story = SingletonManager<StoryManager>.Instance;
            GlobalVars_Flags flags = GlobalVars_Flags.Instance;
            if (!story.IsFlagActive(flags.CanDelete)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (Actor.__f_m_parentId(actor) > 0 && !(Actor.__f_m_actorType(actor) is DockableActorType)) return false;
            if (!PropModifyUtils.IsFreeToUse(a_playerId, a_actorId)) return false;
            if (PropModifyUtils.HasDeleteTag(a_actorId)) return true;
            if (PropModifyUtils.HasNoDeleteTag(a_actorId)) return false;
            if (ActorInfoRuntimeData.IsInUseByPlayer(a_actorId, -1)) return false;
            return Actor.__f_m_actorType(actor).CanDelete;
        }

        [Restores(PMU, "CanRotate")]
        public static bool PMU_CanRotate(int a_playerId, int a_actorId) {
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Build)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!PropModifyUtils.IsFreeToUse(a_playerId, a_actorId)) return false;
            return actor.CanRotate();
        }

        // Leaf outside the area (rule 4): every PropModifyUtils tag check goes through it.
        [Restores("Core.Actors.Components.TagsComponent", "HasTag")]
        public static bool Tags_HasTag(int a_actorId, TagSO a_tag) {
            if (!TagsComponent.Components.TryGet(a_actorId, out TagsComponent tags)) return false;
            if (TagsComponent.__f_m_tags(ref tags) == null) return false;
            return TagsComponent.__f_m_tags(ref tags).Contains(a_tag);
        }

        // Leaf outside the area (rule 4): IsFreeToUse (and so every CanMove/CanDelete/CanRotate/CanPickUp) goes through it.
        // a_playerId is unused natively.
        [Restores("Core.Actors.DisabledActors", "CanSelectInBuildMode")]
        public static bool Disabled_CanSelectInBuildMode(int a_actorId, int a_playerId, bool a_trueIfNoActions) {
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData data);
            if (data.IsInUseByPlayer(a_actorId)) return false;
            return DisabledActors.CanProcessActions(a_actorId, a_trueIfNoActions);
        }

        // ---------------- ZonePlacementUtils ----------------

        [Restores(ZPU, "CanAddCell")]
        public static bool ZPU_CanAddCell(int a_actorId, ref GridCell a_cell, out ZonePlacementUtils.EFailReason a_reason) {
            a_reason = ZonePlacementUtils.EFailReason.None;
            ZonedPropActorType zoneType = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) as ZonedPropActorType;
            if (zoneType == null) return false;
            if (a_cell.Actors.Contains(a_actorId)) return false;
            if (ZonedPropActorType.HasAnotherZoneInCell(ref a_cell)) {
                a_reason = ZonePlacementUtils.EFailReason.AddFail_AlreadyHasZone;
                return false;
            }
            if (!DebugOptions.IgnoreBuildingCosts) {
                int cost = DataSourceValue<int>.GetOrElse(zoneType.CostPerTile, 0);
                if (cost > 0 && !GameData_Coins.CanAfford(cost)) {
                    a_reason = ZonePlacementUtils.EFailReason.AddFail_UnableToAfford;
                    return false;
                }
            }
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) return false;
            int maxSize = DataSourceValue<int>.GetOrElse(zoneType.MaxZoneSize, 0);
            if (maxSize > 0 && footprintC.Footprint.Count + 1 > maxSize) {
                a_reason = ZonePlacementUtils.EFailReason.AddFail_AreaCapReached;
                return false;
            }
            int maxWidth = DataSourceValue<int>.GetOrElse(zoneType.MaxZoneWidth, 0);
            int maxHeight = DataSourceValue<int>.GetOrElse(zoneType.MaxZoneHeight, 0);
            if (ZonePlacementUtils.IsMaxDimension(a_actorId, ref a_cell, maxWidth, maxHeight, out a_reason)) return false;
            if (ZoneUtils.IsLinkedZone(ref a_cell, zoneType, out bool canLink) && !canLink) return false;
            return true;
        }

        [Restores(ZPU, "IsMaxDimension")]
        public static bool ZPU_IsMaxDimension(int a_zoneId, ref GridCell a_cell, int a_maxWidth, int a_maxHeight, out ZonePlacementUtils.EFailReason a_failReason) {
            a_failReason = ZonePlacementUtils.EFailReason.None;
            if (a_maxWidth == 0 && a_maxHeight == 0) return false;
            SingletonManager<RuntimeDataManager>.Instance.TryGetModule(out ZoneCacheManager zoneCache);
            RectInt bounds = zoneCache.GetBounds(a_zoneId);
            RectInt grown = RectExtensions.Encapsulate(bounds, a_cell.Coordinates);
            grown = RectExtensions.Encapsulate(grown, a_cell.Coordinates + Vector2Int.one);

            bool widthOver = false, oldWidthOver = false;
            if (a_maxWidth > 0) {
                widthOver = grown.width > a_maxWidth;
                oldWidthOver = bounds.width > a_maxWidth;
            }
            bool heightOver = false, oldHeightOver = false;
            if (a_maxHeight > 0) {
                heightOver = grown.height > a_maxHeight;
                oldHeightOver = bounds.height > a_maxHeight;
            }
            if (!widthOver && !heightOver) return false;

            if (widthOver) {
                int x = a_cell.Coordinates.x;
                if (x < Math.Min(bounds.x, bounds.x + bounds.width) || x >= Math.Max(bounds.x, bounds.x + bounds.width)) {
                    a_failReason = ZonePlacementUtils.EFailReason.AddFail_WidthCapReached;
                    return true;
                }
                if (!heightOver) goto CheckOldWidth;
            }
            {
                int y = a_cell.Coordinates.y;
                if (y < Math.Min(bounds.y, bounds.y + bounds.height) || y >= Math.Max(bounds.y, bounds.y + bounds.height)) {
                    a_failReason = ZonePlacementUtils.EFailReason.AddFail_HeightCapReached;
                    return true;
                }
                if (!widthOver) goto CheckHeight;
            }
        CheckOldWidth:
            if (!oldWidthOver) {
                a_failReason = ZonePlacementUtils.EFailReason.AddFail_WidthCapReached;
                return true;
            }
        CheckHeight:
            if (!heightOver || oldHeightOver) return false;
            a_failReason = ZonePlacementUtils.EFailReason.AddFail_HeightCapReached;
            return true;
        }

        [Restores(ZPU, "CanRemoveCell")]
        public static bool ZPU_CanRemoveCell(int a_actorId, ref GridCell a_cell, out ZonePlacementUtils.EFailReason a_failReason) {
            a_failReason = ZonePlacementUtils.EFailReason.None;
            ZonedPropActorType zoneType = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) as ZonedPropActorType;
            if (zoneType == null) return false;
            zoneType.HasModule(out ZoneModule zoneModule);
            if ((object)zoneModule == null) return false;
            if (!a_cell.Actors.Contains(a_actorId)) return false;
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) return false;
            if (footprintC.Footprint.Count > 1) {
                if (ActorUtils.ContainsAny(a_cell.Actors, ZoneModule.__f_m_allowedSubActors(zoneModule))) {
                    a_failReason = ZoneUtils.CellContainsAnchor(a_actorId, ref a_cell)
                        ? ZonePlacementUtils.EFailReason.RemoveFail_Anchor
                        : ZonePlacementUtils.EFailReason.RemoveFail_ContainsSubActors;
                    return false;
                }
            }
            return true;
        }

        // ---------------- PropPlacementUtils ----------------

        [Restores(PPU, "IsTerrainValid")]
        public static bool PPU_IsTerrainValid(ActorType a_type, GridCell a_cell, bool a_isFootprintCell) {
            if (!(a_type is PropActorType propType)) return true;
            TerrainType terrain = a_cell.Terrain;
            if (!a_isFootprintCell) return true;
            if (DebugOptions.IgnorePlacementRestrictions) return true;
            if (terrain == null) return false;
            bool canPlace = propType.OverrideTerrainTypeCanPlaceProps.Override
                ? propType.OverrideTerrainTypeCanPlaceProps.Value
                : terrain.m_canPlaceProps;
            if (!canPlace) return false;
            if (!propType.WholeFootprintMustBeWalkable) return true;
            TerrainType.ECategory category = terrain.m_category;
            bool landOrRoad = category == TerrainType.ECategory.Land || category == TerrainType.ECategory.Road;
            if (!landOrRoad || (terrain.m_allowedPathingAgents & PathFilter.WALKABLE) == 0) return false;
            if (!landOrRoad || (terrain.m_allowedPathingAgents & PathFilter.ROAD) == 0) return true;
            return false;
        }

        [Restores(PPU, "HaveQuantityOfProp")]
        public static bool PPU_HaveQuantityOfProp<TActor, TInventory>(TActor a_type)
            where TActor : ActorType where TInventory : GameData_Inventory<TActor> {
            if (DebugOptions.IgnoreBuildLimits) return true;
            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity<TActor, TInventory>(a_type, false);
            if (quantity.Item2 == -1) return false;
            return quantity.Item1 + 1 > quantity.Item2;
        }

        [Restores(PPU, "GetAvailableQuantity", IsStatic = true)]
        public static (int, int) PPU_GetAvailableQuantity(ActorType a_type) {
            if (a_type is DockableActorType dockable)
                return PropPlacementUtils.GetAvailableQuantity<DockableActorType, GameData_Dockable_Inventory>(dockable, false);
            if (a_type is PropActorType prop) {
                prop.HasModule(out ZoneAnchorModule anchor);
                if ((object)anchor != null && anchor.ZoneType != null)
                    return PropPlacementUtils.GetAvailableQuantity<PropActorType, GameData_Inventory_Props>(anchor.ZoneType, true);
                return PropPlacementUtils.GetAvailableQuantity<PropActorType, GameData_Inventory_Props>(prop, false);
            }
            throw new Exception(string.Format("Unsupported Quantity Check Type: {0}", a_type));
        }

        [Restores(PPU, "GetAvailableQuantity", IsStatic = true)]
        public static (int, int) PPU_GetAvailableQuantityT<TActor, TInventory>(TActor a_type, bool a_primaryLevelOnly)
            where TActor : ActorType where TInventory : GameData_Inventory<TActor> {
            a_type.HasModule(out ZoneAnchorModule zoneAnchor);
            if ((object)zoneAnchor != null)
                Log.Error((object)"Don't pass through zone anchor, instead, you need to pass the zoneAnchorModule.ZoneType");
            a_type.HasModule(out SubwayModule subway);
            bool includeStatic = (object)subway != null && subway.LineDef != null;
            ZonedPropActorType zoned = a_type as ZonedPropActorType;
            DockableActorType dockable = a_type as DockableActorType;
            ActorManager actorManager = SingletonManager<ActorManager>.Instance;
            if (zoned != null) includeStatic = true;
            int tally = actorManager.TallyActorsOfType(a_type, dockable == null, includeStatic, true, a_primaryLevelOnly);
            if (DebugOptions.IgnoreBuildLimits) return (0, -1);
            return (tally, PropPlacementUtils.GetActorCount<TActor, TInventory>(a_type));
        }

        [Restores(PPU, "GetActorCount")]
        public static int PPU_GetActorCount<TActor, TInventory>(TActor a_type)
            where TActor : ActorType where TInventory : GameData_Inventory<TActor> {
            a_type.HasModule(out SubwayModule subway);
            if ((object)subway != null && subway.LineDef != null && !subway.IsSoloSubway)
                return subway.LineDef.Exits.Count;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out TInventory inventory)) return 0;
            return inventory.GetCount(a_type.GUID);
        }
    }
}
