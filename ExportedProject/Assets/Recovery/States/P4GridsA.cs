using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Assets;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Grids.Expandable;
using Core.Grids.Pathing;
using Core.Grids.Roads;
using Core.Level;
using Core.Level.InitData;
using Core.Localization;
using Core.Loot;
using Core.Managers;
using Core.Sandbox;
using Core.Seeds;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States
{
    // Pass par4, area "grids": small members of Core.Level.* / Core.Grids.* (constructors, getters, init data, TerrainType).
    public static class P4GridsA
    {
        const string INIT = "Core.Level.InitData.";
        const string TT = "Core.Level.TerrainType";

        // ---------------- attributes ----------------

        [Restores("Core.Level.ExposedLevelDataAttribute", ".ctor")]
        public static void ExposedLevelDataAttribute_Ctor(ExposedLevelDataAttribute self) { }

        // Native only clears PropertyAttribute.applyToCollection (inlined base ctor).
        [Restores(INIT + "InitDataSelectorAttribute", ".ctor")]
        public static void InitDataSelectorAttribute_Ctor(InitDataSelectorAttribute self) { }

        [Restores(INIT + "InitDataTargetAttribute", ".ctor")]
        public static void InitDataTargetAttribute_Ctor(InitDataTargetAttribute self) { }

        [Restores(INIT + "LevelInitDataAttribute", ".ctor")]
        public static void LevelInitDataAttribute_Ctor(LevelInitDataAttribute self, Type[] a_moduleTypes) {
            self.ModuleTypes = a_moduleTypes;
        }

        [Restores("Core.Level.LevelRefAttribute", ".ctor")]
        public static void LevelRefAttribute_Ctor(LevelRefAttribute self, bool a_useActiveLevel) {
            LevelRefAttribute.__bf_UseActiveLevel(self) = a_useActiveLevel;
        }

        [Restores("Core.Level.LevelRefAttribute", ".ctor")]
        public static void LevelRefAttribute_Ctor(LevelRefAttribute self, Type a_moduleRequirement, Type a_actorTypeRequirement, bool a_useActiveLevel) {
            LevelRefAttribute.__bf_ModuleRequirement(self) = a_moduleRequirement;
            LevelRefAttribute.__bf_ActorTypeRequirement(self) = a_actorTypeRequirement;
            LevelRefAttribute.__bf_UseActiveLevel(self) = a_useActiveLevel;
        }

        // ---------------- Core.Level.InitData ----------------

        [Restores(INIT + "LevelInitData", ".ctor")]
        public static void LevelInitData_Ctor(LevelInitData self) {
            self.Id = UID.Invalid;
        }

        [Restores(INIT + "LevelInitData", "PreApply")]
        public static void LevelInitData_PreApply(LevelInitData self, LevelData.ActorData a_targetData, LevelData.Level a_level, out bool a_ignoreDefaultCreate) {
            a_ignoreDefaultCreate = false;
        }

        [Restores(INIT + "LevelInitData", "LoadingMissing")]
        public static void LevelInitData_LoadingMissing(LevelInitData self) { }

        [Restores(INIT + "LevelInitData/Group", ".ctor")]
        public static void LevelInitDataGroup_Ctor(LevelInitData.Group self) { }

        [Restores(INIT + "ConstructionInitData", "Apply")]
        public static void ConstructionInitData_Apply(ConstructionInitData self, int a_targetId) { }

        [Restores(INIT + "ConstructionInitData", ".ctor")]
        public static void ConstructionInitData_Ctor(ConstructionInitData self) { }

        [Restores(INIT + "LootableInitData", ".ctor")]
        public static void LootableInitData_Ctor(LootableInitData self) { }

        [Restores(INIT + "PlantGrowthInitData", ".ctor")]
        public static void PlantGrowthInitData_Ctor(PlantGrowthInitData self) { }

        [Restores(INIT + "PlantGrowthInitData", ".cctor")]
        public static void PlantGrowthInitData_Cctor() {
            PlantGrowthInitData.__f_s_cache() = new List<int>();
        }

        [Restores(INIT + "PositionInitData", ".ctor")]
        public static void PositionInitData_Ctor(PositionInitData self) { }

        [Restores(INIT + "RotationInitData", ".ctor")]
        public static void RotationInitData_Ctor(RotationInitData self) { }

        [Restores(INIT + "TagInitData", ".ctor")]
        public static void TagInitData_Ctor(TagInitData self) { }

        [Restores(INIT + "TransitionInitData", ".ctor")]
        public static void TransitionInitData_Ctor(TransitionInitData self) { }

        [Restores(INIT + "LootableInitData", "Apply")]
        public static void LootableInitData_Apply(LootableInitData self, int a_targetId) {
            if (LootableModule.Component.Components.TryGet(a_targetId, out LootableModule.Component lootC)) {
                lootC.LootData = LootableInitData.__f_m_lootData(self);
                lootC.HasLootDataOverride = LootableInitData.__f_m_lootData(self) != null;
                lootC.Commit(true);
                return;
            }
            Log.Error((object)string.Format("Attempting to set loot on an actor with no LootableModule -> {0}", a_targetId), null);
        }

        [Restores(INIT + "PlantGrowthInitData", "Apply")]
        public static void PlantGrowthInitData_Apply(PlantGrowthInitData self, int a_targetId) {
            if (PlantGrowthInitData.__f_m_plantedSeed(self) == null) return;
            SeedType seed = PlantGrowthInitData.__f_m_plantedSeed(self);
            if (PlanterModule.Component.Components.TryGet(a_targetId, out PlanterModule.Component planterC)) {
                planterC.PlantedSeed = seed;
                GrowModule.Component.SetGrowth(a_targetId, seed);
                PlanterModule.Component.Components.Commit(planterC, true);
            }
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_targetId);
            switch (PlantGrowthInitData.__f_m_growthState(self)) {
                case PlantGrowthInitData.EGrowthState.Planted:
                    return;
                case PlantGrowthInitData.EGrowthState.Growing:
                    GrowSystem.BeginGrowth(ref growC);
                    growC.State = GrowModule.Component.EState.Checkpoint;
                    growC.CurrentPhase = Mathf.CeilToInt((float)PlantGrowthInitData.__f_m_plantedSeed(self).Phase.NumPhases * 0.5f);
                    growC.EnteredCheckpointTime = -1;
                    break;
                case PlantGrowthInitData.EGrowthState.ReadyForHarvest:
                    GrowSystem.BeginGrowth(ref growC);
                    growC.State = GrowModule.Component.EState.Backfill_Checkpoint;
                    growC.CurrentPhase = growC.GrowDef.Phase.NumPhases - 1;
                    growC.EnteredCheckpointTime = -1;
                    GrowSystem.SpawnBackfill(ref growC);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            growC.Commit(true);
        }

        // Shared head of PositionInitData.Apply / RotationInitData.Apply: the actor must exist and must not be a level actor the
        // save has already touched.
        static bool InitTargetUntouched(int a_targetId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_targetId, out Actor actor)) return false;
            if (Actor.__f_m_staticUID(actor).IsValid()) {
                if (SingletonManager<ActorManager>.Instance.m_touchedSourceActors.Contains(Actor.__f_m_staticUID(actor))) return false;
            }
            return true;
        }

        [Restores(INIT + "PositionInitData", "Apply")]
        public static void PositionInitData_Apply(PositionInitData self, int a_targetId) {
            if (!PositionModule.Component.Components.TryGet(a_targetId, out PositionModule.Component posC)) return;
            PositionModule.Component.LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
            if (!InitTargetUntouched(a_targetId)) return;
            // approx: inlined LevelPosition.Set(Vector3) (same statements as the restored method)
            Vector3 p = PositionModule.Component.LevelPosition.__f_m_position(ref pos);
            pos.Set(new Vector3(p.x + self.Offset.x, p.y + 0f, p.z + self.Offset.y));
            PositionModule.Component.SetPosition(a_targetId, pos, false, true, true);
        }

        [Restores(INIT + "RotationInitData", "Apply")]
        public static void RotationInitData_Apply(RotationInitData self, int a_targetId) {
            if (!InitTargetUntouched(a_targetId)) return;
            bool isVehicle = false;
            if (VehicleModule.Component.Components.TryGet(a_targetId, out VehicleModule.Component vehicleC)) {
                if (vehicleC.InitialRotationSet) return;
                isVehicle = true;
            }
            if (!RotationModule.Component.Components.TryGet(a_targetId, out RotationModule.Component rotC)) return;
            rotC.Rotation = Quaternion.AngleAxis(self.m_rotation, new Vector3(0f, 1f, 0f));
            RotationModule.Component.Components.Commit(rotC, true);
            if (isVehicle) {
                vehicleC.InitialRotationSet = true;
                VehicleModule.Component.Components.Commit(vehicleC, true);
            }
        }

        // ---------------- Core.Level misc ----------------

        [Restores("Core.Level.GameModeData", ".ctor")]
        public static void GameModeData_Ctor(GameModeData self) { }

        [Restores("Core.Level.GameModeData/Instance", "IsPrimaryLevel")]
        public static bool GameModeInstance_IsPrimaryLevel(GameModeData.Instance self, LevelData a_data) {
            return GameModeData.Instance.__f_m_primaryLevelData(self) == a_data;
        }

        [Restores("Core.Level.GameModeData/Instance", "IsPrimaryLevel")]
        public static bool GameModeInstance_IsPrimaryLevel(GameModeData.Instance self, LevelData.Level a_level) {
            return GameModeData.Instance.__f_m_primaryLevelData(self).LevelIndex == a_level.LevelIndex;
        }

        [Restores("Core.Level.LevelData/Level", "UnsafeToString")]
        public static string Level_UnsafeToString(ref LevelData.Level self) {
            LevelData levelSO = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(self.LevelIndex, null);
            if (levelSO != null) {
                return string.Format("{0}:{1}", levelSO.name, self.GetGUIDSlow());
            }
            return self.ToString();
        }

        [Restores("Core.Level.LevelData/Level", "ToString")]
        public static string Level_ToString(ref LevelData.Level self) {
            return string.Format("{0}:{1}", self.LevelIndex, self.GetGUIDSlow());
        }

        [Restores("Core.Level.TerrainCollection", ".ctor")]
        public static void TerrainCollection_Ctor(TerrainCollection self) { }

        [Restores("Core.Level.WorldData", ".ctor")]
        public static void WorldData_Ctor(WorldData self) { }

        [Restores("Core.Level.TileVisGroupSO", ".ctor")]
        public static void TileVisGroupSO_Ctor(TileVisGroupSO self) { }

        [Restores("Core.Level.TileVisGroupSO", "DoPostPrefabOperation")]
        public static void TileVisGroupSO_DoPostPrefabOperation(TileVisGroupSO self, GameObject a_tileVisualGO) { }

        [Restores("Core.Level.TileVisGroupSimpleSO", ".ctor")]
        public static void TileVisGroupSimpleSO_Ctor(TileVisGroupSimpleSO self) { }

        [Restores("Core.Level.TileVisGroupCardinalSO", ".ctor")]
        public static void TileVisGroupCardinalSO_Ctor(TileVisGroupCardinalSO self) { }

        [Restores("Core.Level.TileVisGroupRimmedSO", ".ctor")]
        public static void TileVisGroupRimmedSO_Ctor(TileVisGroupRimmedSO self) { }

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", ".ctor")]
        public static void TileVisGroupMaterialOverriderSO_Ctor(TileVisGroupMaterialOverriderSO self) { }

        [Restores("Core.Level.TileVisGroupSimpleSO", "GetPrefabGroup")]
        public static AssetReferenceGameObject[] TileVisGroupSimpleSO_GetPrefabGroup(TileVisGroupSimpleSO self, TileVisGroupSO.TileVisDef a_tileVisDef, out int a_randBias) {
            a_randBias = 0;
            switch (a_tileVisDef) {
                case TileVisGroupSO.TileVisDef.CONVEX_LL:
                case TileVisGroupSO.TileVisDef.CONVEX_UL:
                case TileVisGroupSO.TileVisDef.CONVEX_UR:
                case TileVisGroupSO.TileVisDef.CONVEX_LR:
                    return self.m_tileConvexPrefab;
                case TileVisGroupSO.TileVisDef.DUALCORNER_LL_UR:
                case TileVisGroupSO.TileVisDef.DUALCORNER_UL_LR:
                    return self.m_tileDualCornerPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_L:
                case TileVisGroupSO.TileVisDef.STRAIGHT_T:
                case TileVisGroupSO.TileVisDef.STRAIGHT_B:
                case TileVisGroupSO.TileVisDef.STRAIGHT_R:
                    return self.m_tileStraightPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_UL:
                case TileVisGroupSO.TileVisDef.CONCAVE_LL:
                case TileVisGroupSO.TileVisDef.CONCAVE_LR:
                case TileVisGroupSO.TileVisDef.CONCAVE_UR:
                    return self.m_tileConcavePrefab;
                case TileVisGroupSO.TileVisDef.FLOOR:
                    a_randBias = self.m_tileFloorRandBiasOffset;
                    return self.m_tileFloorPrefab;
                case TileVisGroupSO.TileVisDef.FLOOR_FLAT:
                case TileVisGroupSO.TileVisDef.FLOOR_RIM:
                    return self.m_tileFloorFlatPrefab;
                default:
                    Log.Error((object)string.Format("ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", a_tileVisDef), null);
                    return null;
            }
        }

        [Restores("Core.Level.TileVisGroupCardinalSO", "GetPrefabGroup")]
        public static AssetReferenceGameObject[] TileVisGroupCardinalSO_GetPrefabGroup(TileVisGroupCardinalSO self, TileVisGroupSO.TileVisDef a_tileVisDef) {
            switch (a_tileVisDef) {
                case TileVisGroupSO.TileVisDef.CONVEX_LL: return self.m_tileConvexLLPrefab;
                case TileVisGroupSO.TileVisDef.CONVEX_UL: return self.m_tileConvexULPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_L: return self.m_tileStraightLPrefab;
                case TileVisGroupSO.TileVisDef.CONVEX_UR: return self.m_tileConvexURPrefab;
                case TileVisGroupSO.TileVisDef.DUALCORNER_LL_UR: return self.m_tileDualCornerLLURPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_T: return self.m_tileStraightTPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_UL: return self.m_tileConcaveULPrefab;
                case TileVisGroupSO.TileVisDef.CONVEX_LR: return self.m_tileConvexLRPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_B: return self.m_tileStraightBPrefab;
                case TileVisGroupSO.TileVisDef.DUALCORNER_UL_LR: return self.m_tileDualCornerULLRPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_LL: return self.m_tileConcaveLLPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_R: return self.m_tileStraightRPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_LR: return self.m_tileConcaveLRPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_UR: return self.m_tileConcaveURPrefab;
                case TileVisGroupSO.TileVisDef.FLOOR: return self.m_tileFloorPrefab;
                case TileVisGroupSO.TileVisDef.FLOOR_FLAT:
                case TileVisGroupSO.TileVisDef.FLOOR_RIM:
                    return self.m_tileFloorFlatPrefab;
                default:
                    Log.Error((object)string.Format("ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", a_tileVisDef), null);
                    return null;
            }
        }

        // ---------------- Core.Level.TerrainType ----------------

        [Restores(TT, ".ctor")]
        public static void TerrainType_Ctor(TerrainType self) { }

        [Restores(TT, "get_PlacementCost")]
        public static int TerrainType_get_PlacementCost(TerrainType self) {
            return SandboxModeHelper.IsSandboxMode ? 0 : self.m_placementCost;
        }

        [Restores(TT, "IsWalkable")]
        public static bool TerrainType_IsWalkable(TerrainType self, PathFilter agentTypes) {
            if (self.m_category != TerrainType.ECategory.Land && self.m_category != TerrainType.ECategory.Road) return false;
            return (self.m_allowedPathingAgents & agentTypes) != 0;
        }

        [Restores(TT, "OnBeforeSerializeInternal")]
        public static void TerrainType_OnBeforeSerializeInternal(TerrainType self, bool a_isNewOrDupe) { }

        [Restores(TT, "RequiresUpdateOnChange")]
        public static bool TerrainType_RequiresUpdateOnChange(TerrainType self, TerrainType a_cellTerrain) {
            return a_cellTerrain.m_allowedPathingAgents == self.m_allowedPathingAgents;
        }

        [Restores(TT, "Collect")]
        public static void TerrainType_Collect(TerrainType self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            a_actualQuantity = 0;
            a_uid = self.GUID;
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Terrain inventory)) {
                inventory.Add(a_targetActor, true, self, 1, false);
                a_actualQuantity = -1;
            }
        }

        [Restores(TT, "TryGetSprite")]
        public static bool TerrainType_TryGetSprite(TerrainType self, out AssetReferenceSprite a_sprite) {
            a_sprite = self.UISprite;
            return a_sprite != null;
        }

        [Restores(TT, "get_IsHiddenContent")]
        public static bool TerrainType_get_IsHiddenContent(TerrainType self) => false;

        [Restores(TT, "CanProduce")]
        public static bool TerrainType_CanProduce(TerrainType self) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Terrain inventory)) {
                return !inventory.IsDiscovered(self); // approx: inlined GameData_Inventory`1.IsDiscovered(T)
            }
            return false;
        }

        [Restores(TT, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool TerrainType_IDiscoverable_get_ShowInCollections(TerrainType self) => false;

        [Restores(TT, "Core.GameData.Data.IDiscoverable.OnDiscovered")]
        public static void TerrainType_IDiscoverable_OnDiscovered(TerrainType self, int a_discoveredBy) { }

        [Restores(TT, "Core.GameData.Data.IDiscoverable.GetDisplayName")]
        public static LocalizedString TerrainType_IDiscoverable_GetDisplayName(TerrainType self) => self.DisplayName;

        [Restores(TT, "Core.Interfaces.IDisplayItem.get_DisplayName")]
        public static LocalizedString TerrainType_IDisplayItem_get_DisplayName(TerrainType self) => self.DisplayName;

        // ---------------- Core.Grids ----------------

        [Restores("Core.Grids.GridManager/Grid", "ToString")]
        public static string Grid_ToString(GridManager.Grid self) {
            return Grid2D.__f_m_level(self).ToString();
        }

        [Restores("Core.Grids.Pathing.PathFindingManager", ".ctor")]
        public static void PathFindingManager_Ctor(PathFindingManager self) { }

        [Restores("Core.Grids.Pathing.PathGridLink", ".ctor")]
        public static void PathGridLink_Ctor(PathGridLink self) { }

        [Restores("Core.Grids.Roads.RoadNetwork", ".ctor")]
        public static void RoadNetwork_Ctor(RoadNetwork self) { }

        [Restores("Core.Grids.Roads.RoadNetwork", "Clear")]
        public static void RoadNetwork_Clear() { }

        // ---------------- Core.Grids.Expandable (small members) ----------------

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "get_Identifier")]
        public static string ExpandableGrid_get_Identifier<T>(ExpandableGrid<T> self) {
            return ExpandableGrid<T>.__f_m_identifier(self);
        }

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "set_Identifier")]
        public static void ExpandableGrid_set_Identifier<T>(ExpandableGrid<T> self, string value) {
            ExpandableGrid<T>.__f_m_identifier(self) = value;
        }

        [Restores("Core.Grids.Expandable.ExpandableGrid`1/Cell", ".ctor")]
        public static void ExpandableGridCell_Ctor<T>(ExpandableGrid<T>.Cell self) { }

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "Debug_ProcessInput")]
        public static void ExpandableGrid_Debug_ProcessInput<T>(ExpandableGrid<T> self) { }

        [Restores("Core.Grids.Expandable.StackedExpandableGrid`2/GridData", ".ctor")]
        public static void StackedGridData_Ctor<TKey, TValue>(StackedExpandableGrid<TKey, TValue>.GridData self) { }
    }
}
