using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Debugging;
using Core.GameData;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Sandbox;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using FootC = Core.Actors.Modules.FootprintModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using TerrainRule = Core.Actors.Modules.FootprintModule.FootprintData<Core.Actors.Types.PropActorType.CellTerrainRule>;

namespace GGT.Recovery.States {
    // Core.Actors.ActorType: create / delete / load hooks, module and sub-actor creation, small getters
    // (isil-annotated/ActorType.txt, objdump 0x180d1b220 InitSubActors, 0x180d1c6xx Spawn).
    public static class RestoredActorTypeRest {
        const string T = "Core.Actors.ActorType";

        // ---------------- constructor and constant getters ----------------
        [Restores(T, ".ctor")]
        public static void Ctor(ActorType self) {
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = ActorType.VisiblityPriority.MEDIUM;
        }

        [Restores(T, "get_TypeAchievementCode")]
        public static AchievementStatUnlock.ECode get_TypeAchievementCode(ActorType self) => (AchievementStatUnlock.ECode)0;

        [Restores(T, "get_DirtyCells")]
        public static bool get_DirtyCells(ActorType self) => false;

        [Restores(T, "get_CanDelete")]
        public static bool get_CanDelete(ActorType self) => false;

        [Restores(T, "get_CanMove")]
        public static bool get_CanMove(ActorType self) => false;

        [Restores(T, "get_CanRotate")]
        public static bool get_CanRotate(ActorType self) => false;

        [Restores(T, "get_IsFootprintRotatable")]
        public static bool get_IsFootprintRotatable(ActorType self) => false;

        // "ObjIcon_" + asset name without its 10-character prefix.
        [Restores(T, "get_IconName")]
        public static string get_IconName(ActorType self) {
            string name = self.m_threadSafeName;
            return string.Concat("ObjIcon_", name.Substring(10, name.Length - 10));
        }

        [Restores(T, "get_Icon")]
        public static AssetReferenceSprite get_Icon(ActorType self) {
            var module = self.GetModule<IconModule>();
            return module != null ? module.m_iconSprite : null;
        }

        [Restores(T, "GetSpriteRef")]
        public static AssetReferenceSprite GetSpriteRef(ActorType self) => IconModule.GetIcon(self);

        [Restores(T, "get_SpawnableSourceSO")]
        public static ScriptableObjectWithGUID get_SpawnableSourceSO(ActorType self) => self;

        // ---------------- IDiscoverable ----------------
        [Restores(T, "Core.GameData.Data.IDiscoverable.get_CustomAchievementCode")]
        public static AchievementStatUnlock.ECode IDiscoverable_get_CustomAchievementCode(ActorType self) => self.m_customAchievementCode;

        [Restores(T, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool IDiscoverable_get_ShowInCollections(ActorType self) => self.m_showInCollections;

        [Restores(T, "Core.GameData.Data.IDiscoverable.OnDiscovered")]
        public static void IDiscoverable_OnDiscovered(ActorType self, int a_discoveredBy) {
            if (!self.m_unlockGuideEntryOnDiscovery) return;
            if (SingletonManager<GameDataManager>.Instance != null)
                SingletonManager<GameDataManager>.Instance.UnlockGuideEntry(self.m_guideEntry);
        }

        [Restores(T, "Core.GameData.Data.IDiscoverable.GetDisplayName")]
        public static LocalizedString IDiscoverable_GetDisplayName(ActorType self) => self.m_displayName;

        [Restores(T, "SetDisplayName")]
        public static void SetDisplayName(ActorType self, LocalizedString a_string) => self.m_displayName = a_string;

        // ---------------- create / delete / load hooks ----------------
        [Restores(T, "Load")]
        public static void Load(ActorType self, int a_actorId, Dictionary<Type, int> a_componentMap) { }

        [Restores(T, "LoadInternal")]
        public static void LoadInternal(ActorType self, int a_actorId, Dictionary<Type, int> a_componentMap) { }

        [Restores(T, "InitInternal")]
        public static void InitInternal(ActorType self, Actor a_actor) { }

        [Restores(T, "BeforeCreate")]
        public static void BeforeCreate(ActorType self, LevelPosition a_targetPosition, bool a_newGhostObject, int a_rotation) =>
            self.BeforeCreateInternal(a_targetPosition, a_newGhostObject, a_rotation);

        [Restores(T, "BeforeCreateInternal")]
        public static void BeforeCreateInternal(ActorType self, LevelPosition a_targetPosition, bool a_newGhostObject, int a_rotation) { }

        [Restores(T, "OnCreated")]
        public static void OnCreated(ActorType self, Actor a_actor) {
            self.OnCreatedInternal(a_actor);
            var modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) modules[i].OnCreatedInternal(a_actor);
        }

        [Restores(T, "OnCreatedInternal")]
        public static void OnCreatedInternal(ActorType self, Actor a_actor) { }

        [Restores(T, "OnDeleted")]
        public static void OnDeleted(ActorType self, Actor a_actor) => self.OnDeletedInternal(a_actor);

        [Restores(T, "OnDeletedInternal")]
        public static void OnDeletedInternal(ActorType self, Actor a_actor) { }

        [Restores(T, "OnLoaded")]
        public static void OnLoaded(ActorType self, int a_actorId, LevelPosition a_targetPosition) =>
            self.OnLoadedInternal(a_actorId, a_targetPosition);

        [Restores(T, "OnLoadedInternal")]
        public static void OnLoadedInternal(ActorType self, int a_actorId, LevelPosition a_targetPosition) { }

        // ---------------- module actors / sub actors ----------------
        [Restores(T, "PostInitModuleActors")]
        public static void PostInitModuleActors(ActorType self, Actor a_actor) {
            if (self.m_modules == null) return;
            var modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) modules[i].PostInitChildrenInternal(a_actor);
        }

        // Every module flagged CreateActor gets its own child actor at the parent position plus the module offset.
        [Restores(T, "InitModuleActors")]
        public static void InitModuleActors(ActorType self, Actor a_actor, LevelPosition a_position, bool a_newGhostObject) {
            if (self.m_modules == null || a_newGhostObject) return;
            var modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) {
                var module = modules[i];
                if (module.CreateActor) {
                    var manager = SingletonManager<ActorManager>.Instance;
                    ActorType moduleType = module.ModuleActorType;
                    Vector3 worldPosition = a_position.WorldPosition;
                    Vector3 localOffset = module.LocalOffset;
                    LevelData.Level level = LevelPosition.__f_m_level(ref a_position);
                    int parentId = Actor.__f_m_id(a_actor);
                    var init = new Action<Actor>(module.Init);
                    string id = module.Id;
                    manager.CreateChildActorWithPosition(moduleType, worldPosition, localOffset, level, parentId, init, id, -1, false, false, false);
                }
                module.InitChildrenInternal(a_actor);
            }
        }

        [Restores(T, "InitSubActors")]
        public static void InitSubActors(ActorType self, Actor a_parentActor, LevelPosition a_position, bool a_dontAddNonChildSubActors,
            bool a_newGhostObject, int a_rotation) {
            if (self.m_subActors == null || self.m_subActors.Length == 0) return;
            var subActors = self.m_subActors;
            for (int i = 0; i < subActors.Length; i++) {
                ActorType.SubActor sub = subActors[i];
                if (sub.Type == null) continue;
                int parentId = sub.DontAddAsChild ? -1 : Actor.__f_m_id(a_parentActor);
                if (a_dontAddNonChildSubActors && parentId <= 0) continue;

                Actor actor;
                if (parentId > 0) {
                    actor = SingletonManager<ActorManager>.Instance.CreateChildActorWithPosition(sub.Type, a_position.WorldPosition,
                        new Vector3(sub.LocalPosition.x, 0f, sub.LocalPosition.y), LevelPosition.__f_m_level(ref a_position), parentId,
                        null, "", -1, false, false, a_newGhostObject);
                } else {
                    var position = new LevelPosition(a_position.WorldPosition + new Vector3(sub.LocalPosition.x, 0f, sub.LocalPosition.y),
                        LevelPosition.__f_m_level(ref a_position));
                    if (a_rotation != 0) {
                        Vector2 rotated = sub.LocalPosition.RotateAroundPoint(Vector2.zero, a_rotation);
                        position.Set(a_position.WorldPosition + new Vector3(rotated.x, 0f, rotated.y));
                    }
                    actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(sub.Type, position, parentId, null, "", -1,
                        false, false, a_newGhostObject, 0);
                }

                actor.Name = sub.Identifier;
                ActorUtils.ApplyComponentOverrides(actor, sub.ComponentData);
                PosC.Components.TryGet(Actor.__f_m_id(actor), out PosC posC);
                FootC.Components.TryGet(Actor.__f_m_id(actor), out FootC footC);
                LevelData.Level level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC));
                SingletonManager<GridManager>.Instance.MoveActor(Actor.__f_m_actorType(actor), level, level, Actor.__f_m_id(actor),
                    ref posC, ref footC, false);
            }
        }

        [Restores(T, "AddModule")]
        public static TModule AddModule<TModule>(ActorType self, TModule a_module) where TModule : ActorModule {
            if (self.m_modules == null) self.m_modules = Array.Empty<ActorModule>();
            var list = new List<ActorModule>(self.m_modules);
            list.Add(a_module);
            self.m_modules = list.ToArray();
            return a_module;
        }

        [Restores(T, "HasActionsInjector")]
        public static bool HasActionsInjector(ActorType self, bool a_checkValidity) {
            if (self is IActionsModuleInjector) return true;
            var modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++)
                if (modules[i] is IActionsModuleInjector) return true;
            return false;
        }

        [Restores(T, "HasSubActor")]
        public static bool HasSubActor(ActorType self, PropActorType a_prop) {
            var subActors = self.m_subActors;
            for (int i = 0; i < subActors.Length; i++)
                if (subActors[i].Type == a_prop) return true;
            return false;
        }

        // ---------------- serialisation hooks ----------------
        // Native only walks m_modules with an empty loop body here.
        [Restores(T, "OnBeforeSerializeInternal")]
        public static void OnBeforeSerializeInternal(ActorType self, bool a_isNewOrDupe) { }

        // Adds a fresh instance of every default module the asset does not have yet.
        [Restores(T, "OnAfterDeserializeInternal")]
        public static void OnAfterDeserializeInternal(ActorType self) {
            if (self.DefaultModules == null) return;
            if (self.m_modules == null) self.m_modules = Array.Empty<ActorModule>();
            Type[] defaults = self.DefaultModules;
            for (int i = 0; i < defaults.Length; i++) {
                Type moduleType = defaults[i];
                if (self.HasModule(moduleType)) continue;
                var list = new List<ActorModule>(self.m_modules);
                list.Add((ActorModule)Activator.CreateInstance(moduleType));
                self.m_modules = list.ToArray();
            }
        }

        // ---------------- ISpawnable ----------------
        [Restores(T, "Spawn")]
        public static Actor Spawn(ActorType self, LevelPosition a_levelPosition) {
            if (self.HasModule<BossCallOnSpawnModule>(out var bossCall)) {
                if (bossCall.Dialogue != null)
                    SingletonManager<CinematicManager>.Instance.QueueAndPlayIfUnseen(bossCall.Dialogue);
            }
            return SingletonManager<ActorManager>.Instance.CreateActorWithPosition(self, a_levelPosition, -1, null, "", -1, false, false, false, 0);
        }

        // ---------------- ActorType.SubActor ----------------
        // Cell offset from the sub actor's PositionModule override (local offset x / z), else zero.
        [Restores("Core.Actors.ActorType/SubActor", "GetPositionOffset")]
        public static Vector2Int SubActor_GetPositionOffset(ref ActorType.SubActor self) {
            var data = self.ComponentData;
            for (int i = 0; i < data.Length; i++) {
                if (data[i] is PosC posC) {
                    Vector3 offsets = LevelPosition.__f_m_localOffsets(ref PosC.__f_m_levelPosition(ref posC));
                    return new Vector2Int((int)offsets.x, (int)offsets.z);
                }
            }
            return Vector2Int.zero;
        }
    }

    // Core.Actors.Types.PropActorType: terrain painting under placed props and the per-cell placement rules
    // (isil-annotated/PropActorType.txt, objdump 0x180d640c0 .. 0x180d66db6).
    public static class RestoredActorTypeRestProp {
        const string P = "Core.Actors.Types.PropActorType";

        [Restores(P, ".ctor")]
        public static void Ctor(PropActorType self) {
            self.WholeFootprintMustBeWalkable = true;
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = ActorType.VisiblityPriority.MEDIUM;
        }

        [Restores(P, ".cctor")]
        public static void Cctor() {
            PropActorType.s_emptyConstructionCost = Array.Empty<Recipe.Ingredient>();
        }

        [Restores(P, "get_PlacementCost")]
        public static int get_PlacementCost(PropActorType self) => SandboxModeHelper.IsSandboxMode ? 0 : self.m_placementCost;

        [Restores(P, "get_CanDelete")]
        public static bool get_CanDelete(PropActorType self) => self.m_CanDelete && self.CanModify;

        // ---------------- create / load / delete hooks ----------------
        [Restores(P, "BeforeCreateInternal")]
        public static void BeforeCreateInternal(PropActorType self, LevelPosition a_targetPosition, bool a_newGhostObject, int a_rotation) {
            if (a_newGhostObject) return;
            self.ModifyTerrain(a_targetPosition, self.TerrainRules, Vector2Int.zero, true, a_rotation);
        }

        [Restores(P, "OnLoadedInternal")]
        public static void OnLoadedInternal(PropActorType self, int a_actorId, LevelPosition a_targetPosition) =>
            self.ModifyTerrain(a_actorId, a_targetPosition, true);

        [Restores(P, "OnDeletedInternal")]
        public static void OnDeletedInternal(PropActorType self, Actor a_actor) =>
            self.ClearTerrainPlacement(Actor.__f_m_id(a_actor), true);

        // ---------------- terrain painting ----------------
        // Grid cell under a world position, clamped to the grid.
        static Vector2Int ClampedCell(GridManager.Grid a_grid, Vector3 a_worldPosition) {
            int x = Mathf.FloorToInt(a_worldPosition.x);
            int y = Mathf.FloorToInt(a_worldPosition.z);
            return new Vector2Int(Mathf.Clamp(x, 0, a_grid.Width - 1), Mathf.Clamp(y, 0, a_grid.Height - 1));
        }

        [Restores(P, "RefreshTerrainPlacement")]
        public static void RefreshTerrainPlacement(PropActorType self, int a_actorId, bool a_dirty) {
            if (a_actorId <= 0) return;
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return;
            self.ModifyTerrain(a_actorId, PosC.__f_m_levelPosition(ref posC), a_dirty);
        }

        // Paints the actor's own (rotated) rules, then recurses into its children at their offset from the actor.
        [Restores(P, "ModifyTerrain")]
        public static void ModifyTerrain(PropActorType self, int a_actorId, LevelPosition a_targetPosition, bool a_dirty) {
            if (!FootC.Components.TryGet(a_actorId, out FootC footC)) return;
            if (footC.TerrainRules != null)
                self.ModifyTerrain(a_targetPosition, footC.TerrainRules, Vector2Int.zero, a_dirty, 0);

            PosC posC = PosC.Components.Get(a_actorId);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            foreach (int childId in Actor.__f_m_children(actor)) {
                PosC childPosC = PosC.Components.Get(childId);
                Vector3 childWorld = PosC.__f_m_levelPosition(ref childPosC).WorldPosition;
                Vector3 actorWorld = PosC.__f_m_levelPosition(ref posC).WorldPosition;
                LevelPosition childTarget = a_targetPosition;
                childTarget.Set(childWorld - actorWorld + LevelPosition.__f_m_position(ref a_targetPosition));
                self.ModifyTerrain(childId, childTarget, a_dirty);
            }
        }

        [Restores(P, "ModifyTerrain")]
        public static void ModifyTerrain(PropActorType self, LevelPosition a_targetPosition, List<TerrainRule> a_terrainRules,
            Vector2Int a_rotationPivot, bool a_dirty, int a_overrideRotation) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref a_targetPosition).LevelIndex];
            Vector2Int origin = ClampedCell(grid, a_targetPosition.WorldPosition);
            foreach (TerrainRule rule in a_terrainRules) {
                if (rule.Data.PaintOnPlace == null) continue;
                Vector2Int coordinate = rule.Coordinate;
                if (a_overrideRotation != 0)
                    coordinate = FootC.RotateCoordAround(coordinate, a_overrideRotation, a_rotationPivot);
                if (!grid.TryGetCellAtCoord(new Vector2Int(coordinate.x + origin.x, coordinate.y + origin.y), out GridCell cell)) continue;
                grid.SetCellTerrainType(rule.Data.PaintOnPlace, cell.Index, false, a_dirty);
            }
        }

        // Puts the level's original terrain back under every painted rule cell, children included.
        [Restores(P, "ClearTerrainPlacement")]
        public static void ClearTerrainPlacement(PropActorType self, int a_actorId, bool a_dirty) {
            if (a_actorId <= 0) return;
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return;
            ref LevelPosition position = ref PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref position).LevelIndex];
            Vector2Int origin = ClampedCell(grid, position.WorldPosition);
            if (!FootC.Components.TryGet(a_actorId, out FootC footC)) return;
            if (footC.TerrainRules == null) return;
            foreach (TerrainRule rule in footC.TerrainRules) {
                if (rule.Data.PaintOnPlace == null) continue;
                Vector2Int coordinate = rule.Coordinate;
                if (!grid.TryGetCellAtCoord(new Vector2Int(coordinate.x + origin.x, coordinate.y + origin.y), out GridCell cell)) continue;
                grid.SetCellTerrainType(grid.GetOriginalTerrain(cell.Index), cell.Index, true, a_dirty);
            }

            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            foreach (int childId in Actor.__f_m_children(actor)) self.ClearTerrainPlacement(childId, a_dirty);
        }

        // ---------------- placement rules ----------------
        // Inlined TerrainType.IsWalkable(filter).
        static bool IsWalkable(TerrainType a_terrain, PathFilter a_filter) {
            TerrainType.ECategory category = a_terrain.m_category;
            if (category != TerrainType.ECategory.Land && category != TerrainType.ECategory.Road) return false;
            return (a_terrain.m_allowedPathingAgents & a_filter) != 0;
        }

        [Restores(P, "IsTerrainValid")]
        public static bool IsTerrainValid(PropActorType self, bool a_isFootprintCell, TerrainType a_terrainType) {
            if (!a_isFootprintCell) return true;
            if (DebugOptions.IgnorePlacementRestrictions) return true;
            if (a_terrainType == null) return false;
            bool canPlaceProps = self.OverrideTerrainTypeCanPlaceProps.Override
                ? OverrideValue<bool>.__f_m_value(ref self.OverrideTerrainTypeCanPlaceProps)
                : a_terrainType.m_canPlaceProps;
            if (!canPlaceProps) return false;
            if (!self.WholeFootprintMustBeWalkable) return true;
            return IsWalkable(a_terrainType, PathFilter.WALKABLE) && !IsWalkable(a_terrainType, PathFilter.ROAD);
        }

        [Restores(P, "TryGetCellRule")]
        public static bool TryGetCellRule(PropActorType self, int a_actorId, Vector2Int a_cell, out PropActorType.CellTerrainRule a_rule,
            int a_overrideRotation) =>
            self.TryGetCellRule(SingletonManager<ActorManager>.Instance.GetActorType(a_actorId), a_cell, out a_rule, a_overrideRotation);

        [Restores(P, "TryGetCellRule")]
        public static bool TryGetCellRule(PropActorType self, ActorType a_actorType, Vector2Int a_cell, out PropActorType.CellTerrainRule a_rule,
            int a_overrideRotation) {
            foreach (TerrainRule rule in self.GetTerrainRules(a_actorType, a_overrideRotation)) {
                if (rule.Coordinate == a_cell) {
                    a_rule = rule.Data;
                    return true;
                }
            }
            a_rule = default;
            return false;
        }

        [Restores(P, "IsRuleMet")]
        public static bool IsRuleMet(PropActorType self, TerrainType a_terrainType, PropActorType.CellTerrainRule a_rule, bool a_placingTerrain) {
            if (DebugOptions.IgnorePlacementRestrictions) return true;
            if (a_placingTerrain && a_rule.NoTerraform) return false;
            if (a_rule.RequiredCategory.Override) {
                TerrainType.ECategory required = OverrideValue<TerrainType.ECategory>.__f_m_value(ref a_rule.RequiredCategory);
                if (required != TerrainType.ECategory.None && required != a_terrainType.m_category) return false;
            }
            if (!a_rule.MustBeWalkable) return true;
            return IsWalkable(a_terrainType, PathFilter.WALKABLE) && !IsWalkable(a_terrainType, PathFilter.ROAD);
        }

        [Restores(P, "IsRuleMet")]
        public static bool IsRuleMet(PropActorType self, GridManager.Grid a_activeGrid, Vector2Int a_coordinates, Vector2Int a_ruleCoordinates,
            PropActorType.CellTerrainRule a_rule) {
            var coordinate = new Vector2Int(a_coordinates.x + a_ruleCoordinates.x, a_coordinates.y + a_ruleCoordinates.y);
            if (!a_activeGrid.TryGetCellAtCoord(coordinate, out GridCell cell)) return false;
            return IsRuleMet(self, cell.Terrain, a_rule, false);
        }

        // Rotated copy of a rule list (new entries, same rule data).
        static List<TerrainRule> RotateRules(List<TerrainRule> a_rules, int a_overrideRotation) {
            if (a_overrideRotation == 0 || a_rules == null) return a_rules;
            a_rules = a_rules.ShallowClone();
            for (int i = 0; i < a_rules.Count; i++) {
                TerrainRule source = a_rules[i];
                var rotated = new TerrainRule();
                rotated.Coordinate = FootC.RotateCoordAround(source.Coordinate, a_overrideRotation, Vector2Int.zero);
                rotated.Data = source.Data;
                a_rules[i] = rotated;
            }
            return a_rules;
        }

        // Rules of the actor's own prop type; a construction site uses the rules of the prop being built.
        [Restores(P, "GetTerrainRules")]
        public static List<TerrainRule> GetTerrainRules(PropActorType self, int a_actorId, int a_overrideRotation) {
            List<TerrainRule> rules = self.TerrainRules;
            if (a_actorId > 0) {
                if (ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component construction)) {
                    rules = construction.Target.TerrainRules;
                } else if (SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is PropActorType prop) {
                    rules = prop.TerrainRules;
                }
            }
            return RotateRules(rules, a_overrideRotation);
        }

        [Restores(P, "GetTerrainRules")]
        public static List<TerrainRule> GetTerrainRules(PropActorType self, ActorType a_actorType, int a_overrideRotation) {
            List<TerrainRule> rules = self.TerrainRules;
            if (a_actorType is PropActorType prop) rules = prop.TerrainRules;
            return RotateRules(rules, a_overrideRotation);
        }

        [Restores(P, "GetRuleCells")]
        public static void GetRuleCells(PropActorType self, ActorType a_type, ref HashSet<Vector2Int> a_allCoordinates,
            ref HashSet<Vector2Int> a_actorCoordinates, int a_overrideRotation) {
            foreach (TerrainRule rule in self.GetTerrainRules(a_type, a_overrideRotation)) {
                a_allCoordinates.Add(rule.Coordinate);
                a_actorCoordinates.Add(rule.Coordinate);
            }
        }

        // ---------------- PropActorType.CellTerrainRule ----------------
        [Restores("Core.Actors.Types.PropActorType/CellTerrainRule", "IsValid")]
        public static bool CellTerrainRule_IsValid(ref PropActorType.CellTerrainRule self) =>
            self.NoTerraform || self.OccludeRadiosityHeight || self.MustBeWalkable || self.PaintOnPlace != null ||
            self.RequiredCategory.Override || self.RequiredActorType != null || self.CustomMaterial != null;
    }
}
