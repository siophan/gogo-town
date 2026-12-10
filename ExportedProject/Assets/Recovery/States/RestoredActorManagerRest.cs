using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using UnityEngine;
using AMR_PosC = Core.Actors.Modules.PositionModule.Component;
using AMR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Actors.ActorManager (ISIL ActorManager.txt): the members that were still placeholders after the create /
    // destroy / level passes: spatial and per-cell queries, tallies, lookups, launch spawning, DeleteActor,
    // LoadLevel_Pre and game exit. Also Core.Actors.DestroyedActorPool (the delayed "actor destroyed" event queue
    // that DoLateUpdate drains), which belongs to no area and is only used from here.
    public static class RestoredActorManagerRest {
        const string AM = "Core.Actors.ActorManager";
        const string DAP = "Core.Actors.DestroyedActorPool";

        // ======================= simple getters =======================

        [Restores(AM, "get_Actors")]
        public static Dictionary<int, Actor> GetActors(ActorManager self) => self.m_actors;

        [Restores(AM, "get_Agents")]
        public static HashSet<int> GetAgents(ActorManager self) => self.m_agents;

        [Restores(AM, "get_Emergencies")]
        public static HashSet<int> GetEmergencies(ActorManager self) => self.m_emergencies;

        [Restores(AM, "get_Treasures")]
        public static HashSet<int> GetTreasures(ActorManager self) => self.m_treasures;

        [Restores(AM, "get_ActorsByType")]
        public static Dictionary<ActorType, HashSet<int>> GetActorsByType(ActorManager self) => self.m_actorsByType;

        // ======================= spatial queries =======================

        // Shared head of every *Spatial query (inlined natively): the grid of the position's level and the cell
        // under its world position; false when that cell lies outside the grid.
        static bool TryGetSpatialOrigin(ref AMR_LevelPosition a_position, out GridManager.Grid a_grid, out int a_x, out int a_y) {
            a_grid = SingletonManager<GridManager>.Instance.m_indexToGrid[AMR_LevelPosition.__f_m_level(ref a_position).LevelIndex];
            Vector3 world = a_position.WorldPosition;
            a_x = Mathf.FloorToInt(world.x);
            a_y = Mathf.FloorToInt(world.z);
            return a_x >= 0 && a_x < a_grid.Width && a_y >= 0 && a_y < a_grid.Height;
        }

        [Restores(AM, "GetActorsOfTypeSpatial")]
        public static void GetActorsOfTypeSpatial<T>(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            ref List<Actor> a_actorCache, bool a_trueIfNoActions) where T : ActorType {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return;
            for (int dx = -a_cellSearchRadius; dx <= a_cellSearchRadius; dx++) {
                for (int dy = -a_cellSearchRadius; dy <= a_cellSearchRadius; dy++) {
                    if (grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell))
                        self.GetActorsOfTypeInCell<T>(cell, ref a_actorCache, a_trueIfNoActions);
                }
            }
        }

        [Restores(AM, "GetActorsOfTypeInCell")]
        public static void GetActorsOfTypeInCell<T>(ActorManager self, GridCell a_cell, ref List<Actor> a_actorCache,
            bool a_trueIfNoActions) where T : ActorType {
            foreach (int id in a_cell.Actors) {
                if (!DisabledActors.CanProcessActions(id, a_trueIfNoActions)) continue;
                if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor).GetType().InheritsFrom(typeof(T))) a_actorCache.Add(actor);
            }
        }

        // a_trueIfNoActions is not read natively.
        [Restores(AM, "GetAgentsSpatial")]
        public static void GetAgentsSpatial(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            ref List<int> a_actorCache, bool a_trueIfNoActions) {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return;
            for (int dx = -a_cellSearchRadius; dx <= a_cellSearchRadius; dx++) {
                for (int dy = -a_cellSearchRadius; dy <= a_cellSearchRadius; dy++) {
                    if (grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell))
                        a_actorCache.AddRange(cell.Agents);
                }
            }
        }

        [Restores(AM, "GetActorsSpatial")]
        public static void GetActorsSpatial(ActorManager self, AMR_LevelPosition a_position, ActorTypeSelector a_selector,
            int a_cellSearchRadius, ref List<int> a_actorCache, bool a_trueIfNoActions) {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return;
            for (int dx = -a_cellSearchRadius; dx <= a_cellSearchRadius; dx++) {
                for (int dy = -a_cellSearchRadius; dy <= a_cellSearchRadius; dy++) {
                    if (!grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell)) continue;
                    foreach (int id in cell.Actors) {
                        if (!DisabledActors.CanProcessActions(id, a_trueIfNoActions)) continue;
                        if (a_actorCache.Contains(id)) continue;
                        if (!a_selector.IsValid(id)) continue;
                        a_actorCache.Add(id);
                    }
                }
            }
        }

        [Restores(AM, "GetActorsSpatial")]
        public static void GetActorsSpatial(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            ref HashSet<int> a_actorCache) {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return;
            for (int dx = -a_cellSearchRadius; dx <= a_cellSearchRadius; dx++) {
                for (int dy = -a_cellSearchRadius; dy <= a_cellSearchRadius; dy++) {
                    if (grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell))
                        self.GetActorsInCell(cell, ref a_actorCache);
                }
            }
        }

        [Restores(AM, "GetActorsSpatial")]
        public static void GetActorsSpatial(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            ref List<Actor> a_actorCache, Type a_component) {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return;
            for (int dx = -a_cellSearchRadius; dx <= a_cellSearchRadius; dx++) {
                for (int dy = -a_cellSearchRadius; dy <= a_cellSearchRadius; dy++) {
                    if (grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell))
                        self.GetActorsInCell(cell, ref a_actorCache, a_component);
                }
            }
        }

        [Restores(AM, "GetActorsSpatial")]
        public static int GetActorsSpatial(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            Actor[] a_actorCache, Type a_components, bool a_agentsOnly) {
            if (!TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) return 0;
            return self.GetActorsSpatial(grid, new Vector2Int(x, y), a_cellSearchRadius, a_actorCache, a_components, a_agentsOnly);
        }

        // Fills a_actorCache until it is full; returns the number of actors written.
        [Restores(AM, "GetActorsSpatial")]
        public static int GetActorsSpatial(ActorManager self, GridManager.Grid a_levelGrid, Vector2Int a_gridPos,
            int a_cellSearchRadius, Actor[] a_actorCache, Type a_components, bool a_agentsOnly) {
            int count = 0;
            int capacity = a_actorCache.Length;
            for (int x = a_gridPos.x - a_cellSearchRadius; x <= a_gridPos.x + a_cellSearchRadius; x++) {
                for (int y = a_gridPos.y - a_cellSearchRadius; y <= a_gridPos.y + a_cellSearchRadius; y++) {
                    if (!a_levelGrid.TryGetCellAtCoord(new Vector2Int(x, y), out GridCell cell)) continue;
                    HashSet<int> ids = a_agentsOnly ? cell.Agents : cell.Actors;
                    if (ids.Count == 0) continue;
                    foreach (int id in ids) {
                        if (!DisabledActors.CanProcessActions(id, true)) continue;
                        if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                        if (!actor.HasComponent(a_components)) continue;
                        a_actorCache[count++] = actor;
                        if (count >= capacity) return count;
                    }
                }
            }
            return count;
        }

        // Walks an outward square spiral around the position's cell (the centre cell itself is never visited
        // natively: the walk steps before it tests) and returns the first matching actor.
        [Restores(AM, "GetFirstActorSpatial")]
        public static bool GetFirstActorSpatial(ActorManager self, AMR_LevelPosition a_position, int a_cellSearchRadius,
            out Actor a_actorReturn, Type a_component) {
            if (TryGetSpatialOrigin(ref a_position, out GridManager.Grid grid, out int x, out int y)) {
                int side = a_cellSearchRadius * 2 + 1;
                int total = side * side;
                int direction = 0, dx = 0, dy = 0, ring = 1;
                for (int i = 0; i < total; i++) {
                    switch (direction) {
                        case 0:
                            dx++;
                            if (dx == ring) direction = 1;
                            break;
                        case 1:
                            dy++;
                            if (dy == ring) direction = 2;
                            break;
                        case 2:
                            dx--;
                            if (-dx == ring) direction = 3;
                            break;
                        case 3:
                            dy--;
                            if (-dy == ring) {
                                direction = 0;
                                ring++;
                            }
                            break;
                    }
                    if (grid.TryGetCellAtCoord(new Vector2Int(x + dx, y + dy), out GridCell cell)
                        && self.GetFirstActorInCell(cell, out a_actorReturn, a_component)) return true;
                }
            }
            a_actorReturn = null;
            return false;
        }

        [Restores(AM, "GetFirstActorInCell")]
        public static bool GetFirstActorInCell(ActorManager self, GridCell a_cell, out Actor a_actorReturn, Type a_component) {
            foreach (int id in a_cell.Actors) {
                if (!DisabledActors.CanProcessActions(id, true)) continue;
                if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!actor.HasComponent(a_component)) continue;
                a_actorReturn = actor;
                return true;
            }
            a_actorReturn = null;
            return false;
        }

        [Restores(AM, "GetActorsInCell")]
        public static void GetActorsInCell(ActorManager self, GridCell a_cell, ref List<Actor> a_actorCache, Type a_component) {
            foreach (int id in a_cell.Actors) {
                if (!DisabledActors.CanProcessActions(id, true)) continue;
                if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!actor.HasComponent(a_component)) continue;
                a_actorCache.Add(actor);
            }
        }

        [Restores(AM, "GetActorsInCell")]
        public static void GetActorsInCell(ActorManager self, GridCell a_cell, ref HashSet<int> a_actorCache) {
            foreach (int id in a_cell.Actors) {
                if (!DisabledActors.CanProcessActions(id, true)) continue;
                a_actorCache.Add(id);
            }
        }

        // Core.Actors.Types.ActorTypeSelector.IsValid (ISIL ActorTypeSelector.txt; no area of this pass, the selector
        // overload of GetActorsSpatial is its caller): explicit actor types win; otherwise the actor's type must not
        // be (or derive from) an excluded type and, when valid types are listed, must be (or derive from) one.
        [Restores("Core.Actors.Types.ActorTypeSelector", "IsValid")]
        public static bool ActorTypeSelector_IsValid(ActorTypeSelector self, int a_targetActorId) {
            if (self.SpecificTargets != null && self.SpecificTargets.Length != 0) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_targetActorId, out Actor actor)) return false;
                return System.Linq.Enumerable.Contains(self.SpecificTargets, Actor.__f_m_actorType(actor));
            }
            Type type = SingletonManager<ActorManager>.Instance.GetActorType(a_targetActorId).GetType();
            if (self.ExcludeTargets != null && self.ExcludeTargets.Length != 0) {
                for (int i = 0; i < self.ExcludeTargets.Length; i++) {
                    Type excluded = self.ExcludeTargets[i].Type;
                    if (type == excluded || type.InheritsFrom(excluded)) return false;
                }
            }
            if (self.ValidTargets != null && self.ValidTargets.Length != 0) {
                for (int i = 0; i < self.ValidTargets.Length; i++) {
                    Type valid = self.ValidTargets[i].Type;
                    if (type == valid || type.InheritsFrom(valid)) return true;
                }
                return false;
            }
            return true;
        }

        // ======================= lookups =======================

        [Restores(AM, "GetActorName")]
        public static string GetActorName(ActorManager self, int a_id) {
            if (!self.m_actors.TryGetValue(a_id, out Actor actor)) return "[ACTOR NOT FOUND]";
            return actor.ToString();
        }

        [Restores(AM, "TryGetActor")]
        public static bool TryGetActor(ActorManager self, int a_id, out Actor a_actor) =>
            self.m_actors.TryGetValue(a_id, out a_actor);

        [Restores(AM, "TryGetNonDestroyedActor")]
        public static bool TryGetNonDestroyedActor(ActorManager self, int a_id, out Actor a_actor) {
            a_actor = null;
            if (a_id <= 0) return false;
            if (!self.m_actors.TryGetValue(a_id, out a_actor)) return false;
            if (self.m_actorsToDestroy.Contains(a_id)) return false;
            if (!ActorComponent.Components.TryGet(a_id, out ActorComponent actorC)) return false;
            if (actorC.IsDestroyed) return false;
            return a_actor != null;
        }

        [Restores(AM, "HasNonDestroyedActor")]
        public static bool HasNonDestroyedActor(ActorManager self, int a_id) {
            if (a_id <= 0) return false;
            if (!self.m_actors.ContainsKey(a_id)) return false;
            if (self.m_actorsToDestroy.Contains(a_id)) return false;
            if (!ActorComponent.Components.TryGet(a_id, out ActorComponent actorC)) return false;
            return !actorC.IsDestroyed;
        }

        [Restores(AM, "GetReservedId")]
        public static int GetReservedId(ActorManager self, ScriptableObjectWithGUID a_object) {
            if (self.m_reservedIds.TryGetValue(a_object.GUID, out int id)) return id;
            return self.GetNextFreeId();
        }

        [Restores(AM, "ReserveId")]
        public static void ReserveId(ActorManager self, ScriptableObjectWithGUID a_object, int a_actorId) {
            self.m_reservedIds.TryAdd(a_object.GUID, a_actorId);
        }

        // UID.IsValid, inlined natively wherever a static UID is tested.
        static bool IsValidUID(UID a_uid) {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        [Restores(AM, "RemoveActor")]
        public static void RemoveActor(ActorManager self, Actor a_actor) {
            self.m_actors.Remove(Actor.__f_m_id(a_actor));
            UID uid = Actor.__f_m_staticUID(a_actor);
            if (!IsValidUID(uid)) return;
            if (self.m_uidToActors.TryGetValue(uid, out Actor byUID) && byUID == a_actor) self.m_uidToActors.Remove(uid);
        }

        // ======================= type queries / tallies =======================

        [Restores(AM, "HasActorOfType")]
        public static bool HasActorOfType(ActorManager self, ActorType a_type) {
            foreach (Actor actor in self.m_actors.Values) {
                if (Actor.__f_m_actorType(actor) == a_type) return true;
            }
            return false;
        }

        [Restores(AM, "GetActorsOfType")]
        public static void GetActorsOfType(ActorManager self, ActorType a_type, ref HashSet<int> a_actors, bool a_ignoreDestroyed) {
            if (!self.m_actorsByType.TryGetValue(a_type, out HashSet<int> ids)) return;
            if (!a_ignoreDestroyed) {
                a_actors.AddAll(ids);
                return;
            }
            foreach (int id in ids) {
                if (!self.m_actorsToDestroy.Contains(id)) a_actors.Add(id);
            }
        }

        [Restores(AM, "GetActorsOfType")]
        public static void GetActorsOfType(ActorManager self, Type a_type, ref List<Actor> a_actorCache) {
            foreach (Actor actor in self.m_actors.Values) {
                if (Actor.__f_m_actorType(actor).GetType().InheritsFrom(a_type)) a_actorCache.Add(actor);
            }
        }

        [Restores(AM, "IsValidTallyActor")]
        public static bool IsValidTallyActor(ActorManager self, Actor a_actor, bool a_ignoreSubActors, bool a_includeStaticActors,
            bool a_ignoreGhosts, bool a_primaryLevelOnly) {
            if (!a_includeStaticActors && IsValidUID(Actor.__f_m_staticUID(a_actor))) return false;
            if (a_ignoreSubActors && Actor.__f_m_parentId(a_actor) > 0) return false;
            if (a_ignoreGhosts
                && GhostingModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out GhostingModule.Component ghostC)
                && ghostC.IsCreateMode) return false;
            if (a_primaryLevelOnly
                && AMR_PosC.Components.TryGet(Actor.__f_m_id(a_actor), out AMR_PosC positionC)) {
                GameModeData.Instance mode = SingletonManager<GameDataManager>.Instance.m_worldInstanceData;
                int level = AMR_LevelPosition.__f_m_level(ref AMR_PosC.__f_m_levelPosition(ref positionC)).LevelIndex;
                if (GameModeData.Instance.__f_m_primaryLevelData(mode).LevelIndex != level) return false;
            }
            return true;
        }

        // Actors of the type itself, plus construction sites whose target is the type.
        [Restores(AM, "TallyActorsOfType")]
        public static int TallyActorsOfType(ActorManager self, ActorType a_type, bool a_ignoreSubActors, bool a_includeStaticActors,
            bool a_ignoreGhosts, bool a_primaryLevelOnly) {
            int count = 0;
            if (self.m_actorsByType.TryGetValue(a_type, out HashSet<int> ids)) {
                foreach (int id in ids) {
                    if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (Actor.__f_m_actorType(actor) != a_type) continue;
                    if (self.IsValidTallyActor(actor, a_ignoreSubActors, a_includeStaticActors, a_ignoreGhosts, a_primaryLevelOnly)) count++;
                }
            }
            foreach (int id in ConstructionActorType.Component.Components.Actors.Keys) {
                if (!self.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) != a_type)) continue;
                if (!(Actor.__f_m_actorType(actor) is ConstructionActorType)) continue;
                if (!ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(actor), out ConstructionActorType.Component constructionC)) continue;
                if (!(constructionC.Target == a_type)) continue;
                if (self.IsValidTallyActor(actor, a_ignoreSubActors, a_includeStaticActors, a_ignoreGhosts, a_primaryLevelOnly)) count++;
            }
            return count;
        }

        // ======================= launch spawning =======================

        // a_numFlips is not forwarded natively: every launch uses -1 (the default).
        [Restores(AM, "CreateAndLaunchActors")]
        public static void CreateAndLaunchActors(ActorManager self, int a_sourceActor, ActorType a_type, AMR_LevelPosition a_position,
            int a_quantity, float a_minRange, float a_maxRange, bool a_mustBeWalkable, float a_numFlips) {
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            Vector3 world = a_position.WorldPosition;
            Vector3 start = gridManager.GridToUnityWorldSpace(AMR_LevelPosition.__f_m_level(ref a_position),
                new Vector3(world.x + 0.5f, world.y + 0f, world.z + 0.5f));
            for (int i = 0; i < a_quantity; i++) {
                self.CreateAndLaunchActor(a_sourceActor, a_type, a_position, a_minRange, a_maxRange, start,
                    out FluxOp_ItemLaunch _, a_mustBeWalkable, -1f);
            }
        }

        // Picks a random spot in the ring around a_position, creates the actor there and launches it from
        // a_startPosition with a random yaw.
        [Restores(AM, "CreateAndLaunchActor")]
        public static Actor CreateAndLaunchActor(ActorManager self, int a_sourceActor, ActorType a_type, AMR_LevelPosition a_position,
            float a_minRange, float a_maxRange, Vector3 a_startPosition, out FluxOp_ItemLaunch a_outFlux, bool a_mustBeWalkable,
            float a_numFlips) {
            Vector2 direction = UnityEngine.Random.insideUnitCircle;
            float range = Rando.transitory.NextFloat(a_minRange, a_maxRange);
            float offsetX = direction.x * range;
            float offsetZ = direction.y * range;
            Vector3 world = a_position.WorldPosition;
            AMR_LevelPosition position = new AMR_LevelPosition(new Vector3(world.x + offsetX, 0f, a_position.WorldPosition.z + offsetZ),
                AMR_LevelPosition.__f_m_level(ref a_position));
            if (a_mustBeWalkable) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[AMR_LevelPosition.__f_m_level(ref a_position).LevelIndex];
                // the result is taken whether or not a pathable cell was found
                grid.TryGetNearestPathablePos(position, out AMR_LevelPosition pathable, PathFilter.WALKABLE, -1, null, false, -1, false,
                    Array.Empty<Type>());
                position = pathable;
            }
            // CreateActorWithPosition, inlined natively with these constants
            Actor actor = self.CreateActorWithPosition(a_type, position, -1, null, "", -1, true, false, false, 0);
            RotationModule.Component.RandomiseRotation(Actor.__f_m_id(actor));
            int yaw = Rando.transitory.Next() % 360;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            a_outFlux = FluxOp_ItemLaunch.From(Actor.__f_m_id(actor), a_startPosition, rotation, a_numFlips);
            return actor;
        }

        // ======================= delete / level load / exit / tick =======================

        // Lets the actor, its nested children and every component they own react to deletion, then destroys it.
        [Restores(AM, "DeleteActor")]
        public static void DeleteActor(ActorManager self, int a_actorId) {
            if (!self.HasActor(a_actorId, true)) return;
            List<int> actors = new List<int>();
            actors.Add(a_actorId);
            Actor.GetChildrenNested(a_actorId, ref actors);
            foreach (int id in actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                actor.OnDeleted();
                foreach (Type componentType in actor.ComponentTypes) {
                    if (!ComponentCache.TryGet(componentType, out IActorComponent component)) continue;
                    if (component.TryGet(Actor.__f_m_id(actor))) component.OnDeleted();
                }
            }
            if (self.m_actors.TryGetValue(a_actorId, out Actor _)) self.DestroyActorImmediate(a_actorId);
        }

        // Before a saved level is rebuilt: puts every surviving static actor back on its authored cell (and
        // heading) and re-applies the authored component overrides. a_grid is not read natively.
        [Restores(AM, "LoadLevel_Pre")]
        public static void LoadLevel_Pre(ActorManager self, LevelData a_data, LevelData.Level a_level, GridManager.Grid a_grid) {
            foreach (LevelData.ActorData source in a_data.m_actorData) {
                if (self.m_deletedSourceActors.Contains(source.InstanceUID)) continue;
                if (!self.GetActorWithStaticUID(source.InstanceUID, out Actor actor)) continue;
                AMR_LevelPosition position = new AMR_LevelPosition(new Vector3(source.Position.x, 0f, source.Position.y), a_level);
                AMR_PosC positionC = default;
                AMR_PosC.__f_m_levelPosition(ref positionC) = position;
                int heading = (int)source.Heading;
                if (heading != 0) {
                    PropActorType prop = Actor.__f_m_actorType(actor) as PropActorType;
                    if (prop) prop.ClearTerrainPlacement(Actor.__f_m_id(actor), true);
                    FootprintModule.Component footprintC = default;
                    footprintC.LocalRotation = heading;
                    footprintC.UpdateRotation();
                    FootprintModule.Component.Components.Add(Actor.__f_m_id(actor), footprintC, false, false);
                    AMR_PosC.SetPosition(Actor.__f_m_id(actor), position, true, false, true);
                    RotationModule.Component.SetRotation(Actor.__f_m_id(actor), Quaternion.Euler(0f, heading, 0f));
                    if (prop) prop.RefreshTerrainPlacement(Actor.__f_m_id(actor), true);
                }
                positionC.ResampleY(false);
                AMR_PosC.Components.Add(Actor.__f_m_id(actor), positionC, false, false);
                ActorUtils.ApplyComponentOverrides(actor, source.InitialComponentData);
            }
        }

        [Restores(AM, "OnGameExitInternal")]
        public static void OnGameExitInternal(ActorManager self) {
            self.m_delayDestroyEventCheck.Clear();
            self.m_actorsToDestroy.Clear();
            self.m_deletedSourceActors.Clear();
            self.m_touchedSourceActors.Clear();
            self.m_actorsByType.Clear();
            self.m_agents.Clear();
            self.m_emergencies.Clear();
            self.m_treasures.Clear();
            ActorManager.s_actorId = 6;
            self.m_actors.Clear();
            self.m_uidToActors.Clear();
        }

        [Restores(AM, "DoLateUpdate")]
        public static void DoLateUpdate(ActorManager self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            self.m_delayDestroyEventCheck.TryProcess(Time.frameCount);
        }

        // ======================= DestroyedActorPool =======================
        // Actors destroyed while they still had component event listeners are parked here per frame; ten frames
        // later (CLEANUP_DELAY) the listeners are told and the entry is recycled.

        [Restores(DAP, "Add")]
        public static void Pool_Add(DestroyedActorPool self, int a_frame, int a_value) {
            DestroyedActorPool.Entry entry = DestroyedActorPool.__f_m_lastEntry(self);
            if (DestroyedActorPool.__f_m_queue(self).Count == 0 || entry == null || entry.Frame != a_frame) {
                entry = self.Get();
                entry.Frame = a_frame;
                DestroyedActorPool.__f_m_queue(self).Enqueue(entry);
            }
            entry.Values.Add(a_value);
            DestroyedActorPool.__f_m_lastEntry(self) = entry;
        }

        [Restores(DAP, "Get")]
        public static DestroyedActorPool.Entry Pool_Get(DestroyedActorPool self) {
            if (DestroyedActorPool.__f_m_pool(self).TryPop(out DestroyedActorPool.Entry entry)) return entry;
            return new DestroyedActorPool.Entry();
        }

        [Restores(DAP, "TryProcess")]
        public static void Pool_TryProcess(DestroyedActorPool self, int a_frame) {
            Queue<DestroyedActorPool.Entry> queue = DestroyedActorPool.__f_m_queue(self);
            if (queue.Count == 0) return;
            DestroyedActorPool.Entry entry = queue.Peek();
            if (a_frame < entry.Frame + 10) return;
            foreach (int id in entry.Values) SingletonManager<ActorManager>.Instance.m_components.Events.OnActorDestroyed(id);
            DestroyedActorPool.__f_m_queue(self).TryDequeue(out DestroyedActorPool.Entry _);
            entry.Clear();
            DestroyedActorPool.__f_m_pool(self).Push(entry);
        }

        [Restores(DAP, "Clear")]
        public static void Pool_Clear(DestroyedActorPool self) {
            while (DestroyedActorPool.__f_m_queue(self).TryDequeue(out DestroyedActorPool.Entry entry)) {
                entry.Clear();
                DestroyedActorPool.__f_m_pool(self).Push(entry);
            }
            DestroyedActorPool.__f_m_lastEntry(self) = null;
        }

        [Restores(DAP + "/Entry", "Clear")]
        public static void PoolEntry_Clear(DestroyedActorPool.Entry self) => self.Values.Clear();
    }
}
