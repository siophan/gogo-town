using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Data;
using Core.GameData.Data;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Tools.Extensions;
using UnityEngine;
using AUR_PosC = Core.Actors.Modules.PositionModule.Component;
using AUR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Actors.ActorUtils (ISIL ActorUtils.txt): the static actor helpers that were still placeholders after the
    // level-create / industry passes (distance sorting, type and component filters, placement predicates).
    public static class RestoredActorUtilsRest {
        const string AU = "Core.Actors.ActorUtils";

        // Actor.Zones, inlined natively wherever it is read.
        static HashSet<int> Zones(Actor a_actor) {
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(true);
            return Actor.__f_m_zones(a_actor);
        }

        [Restores(AU, ".cctor")]
        public static void Cctor() {
            ActorUtils.__f_IGNORED_POI_TAGS() = new EActorTag[] { EActorTag.Vegetation };
        }

        [Restores(AU, "RootHasModule")]
        public static bool RootHasModule<T>(int a_actorId) where T : ActorModule {
            return Actor.TryGetModule<T>(Actor.GetRootActor(a_actorId), out T _);
        }

        [Restores(AU, "IsBlockedByPlayer")]
        public static bool IsBlockedByPlayer(int a_actorId, int a_playerToIgnore) {
            return ActorInfoRuntimeData.IsInUseByPlayer(a_actorId, a_playerToIgnore);
        }

        [Restores(AU, "HasRootActorMatch")]
        public static bool HasRootActorMatch(int a_actorIdA, int a_actorIdB) {
            if (a_actorIdA <= 0 || a_actorIdB <= 0) return false;
            return Actor.GetRootActor(a_actorIdA) == Actor.GetRootActor(a_actorIdB);
        }

        [Restores(AU, "GetQuantity")]
        public static int GetQuantity(ScriptableObjectWithGUID a_item) {
            if (a_item is IDiscoverable discoverable) return IDiscoverable.GetNumDiscovered(discoverable);
            return 0;
        }

        [Restores(AU, "IsInTouristLevel")]
        public static bool IsInTouristLevel(int a_actorId) {
            if (!AUR_PosC.Components.TryGet(a_actorId, out AUR_PosC posC)) return false;
            // PositionModule.Component.GetGridRef(), inlined.
            ref AUR_LevelPosition levelPosition = ref AUR_PosC.__f_m_levelPosition(ref posC);
            return GridOf(AUR_LevelPosition.__f_m_level(ref levelPosition)).IsTouristLevel;
        }

        [Restores(AU, "CanBlatActor")]
        public static bool CanBlatActor(Actor a_actor, bool a_isConstruction) {
            if (!a_isConstruction) return false;
            // ActorType.IsAny(Vegetation, BlatOnConstruction), inlined.
            ActorType type = Actor.__f_m_actorType(a_actor);
            EActorTag[] tags = new EActorTag[] { EActorTag.Vegetation, EActorTag.BlatOnConstruction };
            bool any = false;
            for (int i = 0; i < tags.Length && !any; i++) {
                EActorTag[] typeTags = type.m_tags;
                for (int j = 0; j < typeTags.Length; j++) {
                    if (typeTags[j] == tags[i]) { any = true; break; }
                }
            }
            if (!any) return false;
            if (ActionsModule.Components.TryGet(Actor.__f_m_id(a_actor), out ActionsModule.Component actionsC)
                && actionsC.CurrentActiveActors != null && actionsC.CurrentActiveActors.Count > 0)
                return false;
            return true;
        }

        [Restores(AU, "CanBeReplacedBy")]
        public static bool CanBeReplacedBy<T>(Actor a_target, ref T a_replacement) where T : IActorProxy {
            if (Actor.__f_m_actorType(a_target) is PropActorType targetProp
                && a_replacement.ActorType is PropActorType replacementProp
                && targetProp.CanBeReplacedBy != null
                && Enumerable.Contains(targetProp.CanBeReplacedBy, replacementProp))
                return ActorUtils.OccupySameSpace(Actor.__f_m_id(a_target), ref a_replacement);
            return false;
        }

        [Restores(AU, "AlreadyHasUniqueActor")]
        public static bool AlreadyHasUniqueActor(PropActorType[] a_uniqueTypes, int a_zoneId, Actor a_existingActor, ActorType a_type) {
            if (!Enumerable.Contains<ActorType>(a_uniqueTypes, a_type)) return false;
            int ignore = -1;
            if (a_existingActor != null) {
                if (Zones(a_existingActor).Contains(a_zoneId)) return false;
                ignore = Actor.__f_m_id(a_existingActor);
            }
            return ActorUtils.ZoneContainsActorType(a_zoneId, a_type, ignore);
        }

        [Restores(AU, "IsDerivedFrom")]
        public static bool IsDerivedFrom(TypeRef[] a_types, ActorType a_actorType) {
            Type type = a_actorType.GetType();
            for (int i = 0; i < a_types.Length; i++) {
                // approx: native reads TypeRef.m_type directly (inlined getter); the restored getter also re-resolves a blanked type.
                if (type.InheritsFrom(a_types[i].Type)) return true;
            }
            return false;
        }

        [Restores(AU, "GetActorsOfType")]
        public static void GetActorsOfType(ActorType[] a_actors, List<int> a_toCheck, ref HashSet<int> a_returnList) {
            for (int i = a_toCheck.Count - 1; i >= 0; i--) {
                int id = a_toCheck[i];
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) {
                    if (!Enumerable.Contains(a_actors, Actor.__f_m_actorType(actor))) continue;
                    a_returnList.Add(id);
                }
                a_toCheck.RemoveAt(i);
            }
        }

        [Restores(AU, "GetActorsWithComponents")]
        public static void GetActorsWithComponents(TypeRef[] a_components, List<int> a_toCheck, ref HashSet<int> a_returnList) {
            for (int i = a_toCheck.Count - 1; i >= 0; i--) {
                int id = a_toCheck[i];
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) {
                    if (!actor.HasAnyComponents(a_components)) continue;
                    a_returnList.Add(id);
                }
                a_toCheck.RemoveAt(i);
            }
        }

        [Restores(AU, "ContainsAny")]
        public static bool ContainsAny(HashSet<int> a_cellActors, PropActorType[] a_zoneModuleAllowedSubActors) {
            foreach (int id in a_cellActors) {
                if (SingletonManager<ActorManager>.Instance.GetActorType(id) is PropActorType prop
                    && Enumerable.Contains(a_zoneModuleAllowedSubActors, prop))
                    return true;
            }
            return false;
        }

        [Restores(AU, "GetActorsDerivedFrom")]
        public static void GetActorsDerivedFrom(TypeRef[] a_types, List<int> a_toCheck, ref HashSet<int> a_returnList) {
            for (int i = a_toCheck.Count - 1; i >= 0; i--) {
                int id = a_toCheck[i];
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) {
                    // IsDerivedFrom(a_types, actor.ActorType), inlined.
                    Type type = Actor.__f_m_actorType(actor).GetType();
                    bool derived = false;
                    for (int j = 0; j < a_types.Length; j++) {
                        // approx: as in IsDerivedFrom, TypeRef.Type instead of the raw m_type field.
                        if (type.InheritsFrom(a_types[j].Type)) { derived = true; break; }
                    }
                    if (!derived) continue;
                    a_returnList.Add(id);
                }
                a_toCheck.RemoveAt(i);
            }
        }

        [Restores(AU, "ZoneContainsActorType")]
        public static bool ZoneContainsActorType(int a_zoneId, ActorType a_actor, int a_toIgnore) {
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(a_actor, out HashSet<int> ofType)) return false;
            foreach (int id in ofType) {
                if (id == a_toIgnore) continue;
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Zones(actor).Contains(a_zoneId)) return true;
            }
            return false;
        }

        [Restores(AU, "TryGetNearbyPointOfInterest")]
        public static bool TryGetNearbyPointOfInterest(int a_agentId, int a_sourceId, AUR_LevelPosition a_position, int a_radius, out int a_poiId, out AUR_LevelPosition a_poiPosition) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceId, out Actor source)) {
                a_poiId = -1;
                a_poiPosition = default;
                return false;
            }
            if (Actor.__f_m_actorType(source) is PropActorType) {
                a_poiId = a_sourceId;
                a_poiPosition = a_position;
                return true;
            }
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfTypeSpatial<PropActorType>(a_position, a_radius, ref actors, true);
                return ActorUtils.GetBestPointOfInterest(actors, out a_poiId, out a_poiPosition);
            }
        }

        // ActorUtils.<>c.<GetBestPointOfInterest>b__22_0: buildings (shell / fitout) sort after everything else.
        static readonly Comparison<Actor> s_poiSort = (a, b) => {
            ActorType typeA = Actor.__f_m_actorType(a);
            ActorType typeB = Actor.__f_m_actorType(b);
            if (typeA == typeB) return 0;
            bool buildingA = typeA is BuildingShellActorType || typeA is BuildingFitoutActorType;
            bool buildingB = typeB is BuildingShellActorType || typeB is BuildingFitoutActorType;
            return buildingA.CompareTo(buildingB);
        };

        [Restores(AU, "GetBestPointOfInterest")]
        public static bool GetBestPointOfInterest(List<Actor> a_actors, out int a_poiId, out AUR_LevelPosition a_poiPosition) {
            if (a_actors.Count != 0) {
                for (int i = a_actors.Count - 1; i >= 0; i--) {
                    // ActorType.IsAny(IGNORED_POI_TAGS), inlined.
                    ActorType type = Actor.__f_m_actorType(a_actors[i]);
                    EActorTag[] ignored = ActorUtils.__f_IGNORED_POI_TAGS();
                    bool any = false;
                    for (int j = 0; j < ignored.Length && !any; j++) {
                        EActorTag[] typeTags = type.m_tags;
                        for (int k = 0; k < typeTags.Length; k++) {
                            if (typeTags[k] == ignored[j]) { any = true; break; }
                        }
                    }
                    if (any || Actor.__f_m_actorType(a_actors[i]) is ZonedPropActorType) a_actors.RemoveAt(i);
                }
                if (a_actors.Count != 0) {
                    a_actors.Sort(s_poiSort);
                    a_poiId = Actor.__f_m_id(a_actors[0]);
                    AUR_PosC posC = AUR_PosC.Components.Get(a_poiId);
                    a_poiPosition = AUR_PosC.__f_m_levelPosition(ref posC);
                    return true;
                }
            }
            a_poiId = -1;
            a_poiPosition = default;
            return false;
        }

        [Restores(AU, "GetActorDebugString")]
        public static string GetActorDebugString(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor))
                return string.Format("Null Actor: {0}", a_actorId);
            return actor.ToString();
        }

        [Restores(AU, "GetHierarchy")]
        public static string GetHierarchy(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_actorId, true))
                return string.Format("No Actor {0}", a_actorId);
            using (Core.Pooling.StringBuilderPool.Get(out StringBuilder builder)) {
                int root = Actor.GetRootActor(a_actorId);
                ActorUtils.GetHierarchy(root, ref builder);
                return builder.ToString();
            }
        }

        [Restores(AU, "GetHierarchy")]
        public static void GetHierarchy(int a_actorId, ref StringBuilder a_builder) {
            a_builder.Append(string.Format("{{id:{0}|", a_actorId));
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) {
                a_builder.Append("type:unknown|");
            } else {
                a_builder.Append("type:" + Actor.__f_m_actorType(actor).name + "|");
                a_builder.Append("children:{|");
                foreach (int child in Actor.__f_m_children(actor)) ActorUtils.GetHierarchy(child, ref a_builder);
                a_builder.Append("}|");
            }
            a_builder.Append("}|");
        }

        [Restores(AU, "CanPlaceOnTopOfVehicle")]
        public static bool CanPlaceOnTopOfVehicle<T>(ref T a_proxy, int a_vehicleId) where T : IActorProxy {
            if (!(a_proxy is ActorProxy)) return false;
            ActorProxy actorProxy = (ActorProxy)(object)a_proxy;
            if (VehicleDockModule.Components.HasInChildren(actorProxy.Id)) return true;
            foreach (KeyValuePair<int, GarageModule.Component> pair in GarageModule.Components.Actors) {
                GarageModule.Component garageC = pair.Value;
                if (garageC.ReservedVehicleActorId != a_vehicleId && garageC.VehicleActorId != a_vehicleId) continue;
                if (a_proxy.HasRootActorMatch(garageC.ActorId)) return true;
            }
            return false;
        }

        [Restores(AU, "CanPlaceActorInCell")]
        public static bool CanPlaceActorInCell(GridCell a_cell, bool a_isConstruction) {
            foreach (int id in a_cell.Actors) {
                if (MaintenanceModule.Component.Components.TryGet(id, out MaintenanceModule.Component maintenanceC)
                    && maintenanceC.MaintenanceInfo.State == Core.Maintenance.MaintenanceState.DAMAGED)
                    return false;
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor);
                ActorType type = Actor.__f_m_actorType(actor);
                if ((object)type == null) continue;
                if (type is PropActorType) {
                    if (type is ZonedPropActorType) continue;
                } else if (!(type is ConstructionActorType) && !(type is VehicleActorType)) continue;
                if (Actor.__f_m_actorType(actor).Is(EActorTag.CanBuildOn)) continue;
                if (ActorUtils.CanBlatActor(actor, a_isConstruction)) continue;
                return false;
            }
            return true;
        }

        // GridManager.Instance.m_indexToGrid[level] (PositionModule.Component.GetGridRef and friends), inlined natively.
        static GridManager.Grid GridOf(LevelData.Level a_level) {
            return SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
        }

        [Restores(AU, "GetActorName")]
        public static Core.Localization.LocalizedString GetActorName(int a_actorId, bool a_resolveConstruction) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor))
                return Core.Localization.LocalizedString.Empty;
            if (Actor.__f_m_actorType(actor) is ModuleActorType && Actor.__f_m_parentId(actor) > 0)
                a_actorId = Actor.__f_m_parentId(actor);
            if (!Core.Actors.Components.ActorComponent.Components.TryGet(a_actorId, out Core.Actors.Components.ActorComponent actorC))
                return Core.Localization.LocalizedString.Empty;
            if (Actor.__f_m_actorType(actor) is Core.Actors.Treasure.TreasureProxyActorType
                && Core.Actors.Treasure.TreasureProxyActorType.Component.Components.TryGet(a_actorId, out Core.Actors.Treasure.TreasureProxyActorType.Component treasureC))
                return treasureC.TreasureType.m_displayName;
            if (a_resolveConstruction) {
                if (Actor.__f_m_actorType(actor) is ConstructionActorType
                    && ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component constructionC))
                    return constructionC.Target.m_displayName;
                if (Actor.__f_m_actorType(actor).HasModule<ZoneAnchorModule>(out ZoneAnchorModule anchor) && anchor.ZoneType != null)
                    return anchor.ZoneType.m_displayName;
            }
            return actorC.DisplayName;
        }

        [Restores(AU, "ClearVegetation")]
        public static void ClearVegetation(GridCell a_cell) {
            List<int> toDestroy = new List<int>();
            foreach (int id in a_cell.Actors) {
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor);
                if (CanBlatActor(actor, true)) toDestroy.Add(id);
            }
            foreach (int id in toDestroy) SingletonManager<ActorManager>.Instance.DestroyActor(id, false);
        }

        [Restores(AU, "ClearVegetation")]
        public static void ClearVegetation(AUR_LevelPosition a_levelPosition, HashSet<Vector2Int> a_footprint) {
            GridManager.Grid grid = GridOf(AUR_LevelPosition.__f_m_level(ref a_levelPosition));
            grid.WorldToGridCoordinates(a_levelPosition.WorldPosition, true, out Vector2Int origin);
            foreach (Vector2Int offset in a_footprint) {
                if (grid.TryGetCellAtCoord(origin.x + offset.x, origin.y + offset.y, out GridCell cell))
                    ActorUtils.ClearVegetation(cell);
            }
        }

        [Restores(AU, "IsFreeLocation")]
        public static bool IsFreeLocation(ActorType a_type, GridCell a_cell, LevelData.Level a_level) {
            FootprintModule footprint = a_type.GetModule<FootprintModule>();
            if (footprint == null) return true;
            // new PotentialActorProxy(a_type, 0, new LevelPosition(a_cell.WorldPosition, a_level)), inlined.
            PotentialActorProxy proxy = default;
            PotentialActorProxy.__f_m_type(ref proxy) = a_type;
            PotentialActorProxy.__f_m_position(ref proxy) = new AUR_LevelPosition(a_cell.WorldPosition, a_level);
            PotentialActorProxy.__f_m_rotation(ref proxy) = 0;
            PotentialActorProxy.__bf_SourceActorId(ref proxy) = -1;
            GridManager.Grid grid = GridOf(a_level);
            foreach (Vector2Int offset in footprint.GridFootprint) {
                Vector2Int coordinates = new Vector2Int(Mathf.FloorToInt(a_cell.WorldPosition.x + offset.x), Mathf.FloorToInt(a_cell.WorldPosition.z + offset.y));
                if (!grid.TryGetCellAtCoord(coordinates, out GridCell cell)) return false;
                if (!ActorUtils.CanPlaceActorInCell(ref proxy, cell, false, false, -1, null)) return false;
            }
            return true;
        }

        [Restores(AU, "CanPlaceActorInZone")]
        public static bool CanPlaceActorInZone(int a_existingId, ActorType a_type, HashSet<ZonedPropActorType> a_zones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_gridCell) {
            if (!(a_type is PropActorType prop)) return true;
            if (prop.m_canOnlyPlaceInStartingLevel && !a_isStartingLevel) return false;
            if (a_canPlaceAnywhere && prop.m_canPlaceAnywhere) return true;
            if (a_zones.Count == 0) return prop.m_canPlaceOutsideZones;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_existingId, out Actor existing);
            foreach (ZonedPropActorType zone in a_zones) {
                if (!Enumerable.Contains<ActorType>(ZoneModule.__f_m_allowedSubActors(zone.GetModule<ZoneModule>()), a_type)) return false;
                if (zone.GetModule<Core.Zones.ZoneBlockerModule>() != null) return false;
            }
            foreach (int id in a_gridCell.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor cellActor)) continue;
                ActorType cellType = Actor.__f_m_actorType(cellActor);
                if (!(cellType is ZonedPropActorType)) continue;
                PropActorType[] unique = ZoneModule.__f_m_uniqueSubActors(cellType.GetModule<ZoneModule>());
                if (unique == null) continue;
                if (ActorUtils.AlreadyHasUniqueActor(unique, id, existing, a_type)) return false;
            }
            return true;
        }

        [Restores(AU, "GetActorsInFootprint")]
        public static void GetActorsInFootprint(AUR_LevelPosition a_origin, List<Vector2Int> a_footprint, ref HashSet<int> a_actors) {
            GridManager.Grid grid = GridOf(AUR_LevelPosition.__f_m_level(ref a_origin));
            if (grid == null) return;
            if (!grid.TryGetCellAtWorldPos(a_origin.WorldPosition, out GridCell originCell)) return;
            foreach (Vector2Int offset in a_footprint) {
                Vector2Int origin = originCell.Coordinates;
                if (grid.TryGetCellAtCoord(origin.x + offset.x, origin.y + offset.y, out GridCell cell))
                    a_actors.AddAll(cell.Actors);
            }
        }

        [Restores(AU, "SetRotation")]
        public static void SetRotation(int a_actorId, int a_rotation, bool a_setLocalRotation) {
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) return;
            footprintC.LocalRotation = a_rotation;
            footprintC.UpdateRotation();
            footprintC.Commit(true);
            AUR_PosC posC = PositionModule.Components.Get(a_actorId);
            AUR_PosC.SetPosition(a_actorId, AUR_PosC.__f_m_levelPosition(ref posC), true, false, true);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor);
            Quaternion rotation = Quaternion.identity;
            if (!(Actor.__f_m_actorType(actor) is ConstructionActorType)) {
                // DockHelper.ToRotation(dockable.DockableType, a_rotation), inlined (a floor rotation without a dockable module).
                if (!Actor.__f_m_actorType(actor).HasModule<Core.Actors.Dockable.DockableModule>(out Core.Actors.Dockable.DockableModule dockable)) {
                    rotation = Quaternion.Euler(0f, a_rotation, 0f);
                } else {
                    switch (dockable.DockableType) {
                        case Core.Actors.Dockable.DockGrid.EDockType.Floor: rotation = Quaternion.Euler(0f, a_rotation, 0f); break;
                        case Core.Actors.Dockable.DockGrid.EDockType.Wall: rotation = Quaternion.Euler(0f, 0f, a_rotation); break;
                        default: throw new ArgumentOutOfRangeException("a_dockType", dockable.DockableType, null);
                    }
                }
            }
            if (!a_setLocalRotation) {
                RotationModule.Component.SetRotation(a_actorId, rotation);
            } else {
                int parent = Actor.GetParentActor(a_actorId);
                if (parent != a_actorId) {
                    RotationModule.Component parentC = RotationModule.Components.Get(parent);
                    RotationModule.Component.SetRotation(a_actorId, parentC.WorldRotation);
                }
                RotationModule.Component.SetLocalRotation(a_actorId, rotation);
            }
            footprintC.Commit(true);
        }

        [Restores(AU, "GetBuiltQuantity")]
        public static int GetBuiltQuantity(PropActorType[] a_actorTypes, bool a_countStaticActors) {
            using (ThreadSafeHashSetPool<PropActorType>.Get(out HashSet<PropActorType> types)) {
                types.AddAll(a_actorTypes);
                using (ThreadSafeListPool<Actor>.Get(out List<Actor> _)) {
                    int count = 0;
                    foreach (PropActorType type in types) {
                        if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(type, out HashSet<int> ids)) continue;
                        foreach (int id in ids) {
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                            if (!a_countStaticActors && Actor.__f_m_staticUID(actor).IsValid()) continue;
                            count++;
                        }
                    }
                    return count;
                }
            }
        }

        [Restores(AU, "GetExpectedReplacementRefund")]
        public static int GetExpectedReplacementRefund(PropActorType a_actor, int a_rotation, AUR_LevelPosition a_position) {
            // new PotentialActorProxy(a_actor, a_rotation, a_position), inlined.
            PotentialActorProxy proxy = default;
            PotentialActorProxy.__f_m_type(ref proxy) = a_actor;
            PotentialActorProxy.__f_m_position(ref proxy) = a_position;
            PotentialActorProxy.__f_m_rotation(ref proxy) = a_rotation;
            PotentialActorProxy.__bf_SourceActorId(ref proxy) = -1;
            List<Vector2Int> footprint = new List<Vector2Int>();
            proxy.GetRotatedFootprint(ref footprint);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                ActorUtils.GetActorsInFootprint(a_position, footprint, ref actors);
                foreach (int id in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (!ActorUtils.CanBeReplacedBy(actor, ref proxy)) continue;
                    if (!(Actor.__f_m_actorType(actor) is PropActorType replaced)) continue;
                    if (Actor.__f_m_staticUID(actor).IsValid()) continue;
                    return Core.Sandbox.SandboxModeHelper.IsSandboxMode ? 0 : replaced.m_placementCost;
                }
                return 0;
            }
        }

        [Restores(AU, "OccupySameSpace")]
        public static bool OccupySameSpace<T>(int a_actorA, ref T a_actorB) where T : IActorProxy {
            AUR_PosC posA = AUR_PosC.Components.Get(a_actorA);
            AUR_LevelPosition positionA = AUR_PosC.__f_m_levelPosition(ref posA);
            AUR_LevelPosition positionB = a_actorB.LevelPosition;
            LevelData.Level level = AUR_LevelPosition.__f_m_level(ref positionA);
            if (level.LevelIndex != AUR_LevelPosition.__f_m_level(ref positionB).LevelIndex) return false;
            GridManager.Grid grid = GridOf(level);
            grid.WorldToGridCoordinates(positionA.WorldPosition, true, out Vector2Int origin);
            // Native also floors a_actorB's world position to grid coordinates here and never reads the result.
            FootprintModule.Component footprintA = FootprintModule.Components.Get(a_actorA);
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> footprintB)) {
                a_actorB.GetRotatedFootprint(ref footprintB);
                if (footprintA.Footprint.Count != footprintB.Count) return false;
                int matches = 0;
                foreach (Vector2Int offset in footprintA.Footprint) {
                    if (!grid.TryGetCellAtCoord(new Vector2Int(origin.x + offset.x, origin.y + offset.y), out GridCell cell)) return false;
                    if (!a_actorB.IsInCell(ref cell)) return false;
                    matches++;
                }
                return matches == footprintB.Count;
            }
        }

        [Restores(AU, "TryReplace")]
        public static bool TryReplace(int a_actorId, out int a_refundAmount) {
            a_refundAmount = 0;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor self)) return false;
            ActorProxy proxy = new ActorProxy(a_actorId, Actor.__f_m_actorType(self));
            AUR_PosC posC = PositionModule.Components.Get(a_actorId);
            FootprintModule.Component footprintC = FootprintModule.Components.Get(a_actorId);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                ActorUtils.GetActorsInFootprint(AUR_PosC.__f_m_levelPosition(ref posC), footprintC.Footprint, ref actors);
                foreach (int id in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor other)) continue;
                    if (!ActorUtils.CanBeReplacedBy(other, ref proxy)) continue;
                    if (Actor.__f_m_actorType(other) is PropActorType replaced && !Actor.__f_m_staticUID(other).IsValid()) {
                        int refund = Core.Sandbox.SandboxModeHelper.IsSandboxMode ? 0 : replaced.m_placementCost;
                        a_refundAmount = refund;
                        Core.GameData.Data.GameData_Coins.AddCoins(refund);
                    }
                    SingletonManager<ActorManager>.Instance.DestroyActor(id, false);
                    return true;
                }
                return false;
            }
        }

        [Restores(AU, "SortByDistance")]
        public static void SortByDistance(int a_agentId, int a_toolId, HashSet<int> a_toolActions, ref List<int> a_actors) {
            if (a_toolActions == null || a_toolActions.Count == 0) {
                ActorUtils.SortByDistance(a_agentId, ref a_actors);
                return;
            }
            if (!PositionModule.Components.TryGet(a_agentId, out AUR_PosC agentPosC)) return;
            if (!PositionModule.Components.TryGet(a_toolId, out AUR_PosC toolPosC)) return;
            AUR_LevelPosition agentPosition = AUR_PosC.__f_m_levelPosition(ref agentPosC);
            AUR_LevelPosition toolPosition = AUR_PosC.__f_m_levelPosition(ref toolPosC);
            if (!GridHelper.TryGetDistance(agentPosition, toolPosition, out int agentToTool)) return;
            using (ThreadSafeDictionaryPool<int, float>.Get(out Dictionary<int, float> distances)) {
                foreach (int id in a_actors) {
                    if (!AUR_PosC.Components.TryGet(id, out AUR_PosC posC)) continue;
                    int distance;
                    if (!a_toolActions.Contains(id)) {
                        if (!GridHelper.TryGetDistance(agentPosition, AUR_PosC.__f_m_levelPosition(ref posC), out distance)) continue;
                    } else {
                        if (!GridHelper.TryGetDistance(toolPosition, AUR_PosC.__f_m_levelPosition(ref posC), out distance)) continue;
                        distance += agentToTool;
                    }
                    distances.Add(id, distance);
                }
                Sorting.BubbleSort(distances, ref a_actors, false);
            }
        }

        [Restores(AU, "IsPotentialZone")]
        public static bool IsPotentialZone<T>(ref T a_proxy, GridCell a_cell) where T : IActorProxy {
            if (Core.Zones.ZoneUtils.IsValidCellForZoneAnchor(ref a_proxy, a_cell, out bool anchorResult)) return anchorResult;
            bool canPlaceAnywhere = SingletonManager<Core.GameData.GameDataManager>.Instance.ActiveWorldData.CanPlacePropsAnywhere(a_cell.LevelData);
            bool isStartingLevel = SingletonManager<Core.GameData.GameDataManager>.Instance.IsStartingLevel(a_cell.LevelData);
            if (a_proxy.ActorType is PropActorType startProp && startProp.m_canOnlyPlaceInStartingLevel && !isStartingLevel) return false;
            a_proxy.TryGetExistingId(out int existingId);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(existingId, out Actor existing);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                ZonedPropActorType.GetZonesInCell(a_cell, ref zones);
                foreach (int zoneId in zones) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(zoneId, out Actor zoneActor)) continue;
                    if (!Actor.__f_m_actorType(zoneActor).HasModule<Core.Zones.ZoneBlockerModule>(out Core.Zones.ZoneBlockerModule blocker)) continue;
                    if (blocker.CanAllow(Actor.__f_m_actorType(zoneActor), a_proxy.ActorType)) continue;
                    return false;
                }
                bool typeAnywhere = a_proxy.ActorType is PropActorType anywhereProp && anywhereProp.m_canPlaceAnywhere;
                if (typeAnywhere && canPlaceAnywhere) return true;
                foreach (int zoneId in zones) {
                    SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(zoneId, out Actor _);
                    if (!ZoneModule.Component.Components.TryGet(zoneId, out ZoneModule.Component zoneC)) continue;
                    if (!ZoneModule.__f_m_isConstructionZone(zoneC.Source)) continue;
                    if (!Enumerable.Contains<ActorType>(ZoneModule.__f_m_allowedSubActors(zoneC.Source), a_proxy.TargetType)) return false;
                    PropActorType[] unique = ZoneModule.__f_m_uniqueSubActors(zoneC.Source);
                    if (unique != null && ActorUtils.AlreadyHasUniqueActor(unique, zoneId, existing, a_proxy.ActorType)) return false;
                    return true;
                }
                if (a_proxy.ActorType is PropActorType outsideProp && !outsideProp.m_canPlaceOutsideZones) return false;
                return true;
            }
        }

        [Restores(AU, "CanPlaceActorInCell")]
        public static bool CanPlaceActorInCell<T>(ref T a_proxy, GridCell a_cell, bool a_checkPotentialZones, bool a_isConstruction, int a_onlyActorId, PropActorType a_requiredActor) where T : IActorProxy {
            if (a_checkPotentialZones && !ActorUtils.IsPotentialZone(ref a_proxy, a_cell)) return false;
            bool foundRequired = false;
            foreach (int id in a_cell.Actors) {
                if (MaintenanceModule.Component.Components.TryGet(id, out MaintenanceModule.Component maintenanceC)
                    && maintenanceC.MaintenanceInfo.State == Core.Maintenance.MaintenanceState.DAMAGED)
                    return false;
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor);
                if (a_proxy.HasRootActorMatch(id)) continue;
                if (a_onlyActorId > 0 && !ActorUtils.HasRootActorMatch(a_onlyActorId, id)) continue;
                if (a_requiredActor != null && Actor.__f_m_actorType(actor) == a_requiredActor) {
                    foundRequired = true;
                    continue;
                }
                if (id > 0 && VehicleModule.Components.Has(id) && !ActorUtils.CanPlaceOnTopOfVehicle(ref a_proxy, id)) continue;
                ActorType type = Actor.__f_m_actorType(actor);
                if ((object)type == null) continue;
                if (type is PropActorType) {
                    if (type is ZonedPropActorType) continue;
                } else if (!(type is ConstructionActorType) && !(type is VehicleActorType)) continue;
                if (GhostingModule.Components.TryGet(Actor.__f_m_id(actor), out GhostingModule.Component ghostC) && ghostC.IsGhostingActive) continue;
                if (Actor.__f_m_actorType(actor).IsAny(new EActorTag[] { EActorTag.CanBuildOn })) continue;
                if (AdditiveProp.CanPlace(Actor.__f_m_id(actor), ref a_proxy)) continue;
                if (ActorUtils.CanBeReplacedBy(actor, ref a_proxy)) continue;
                if (a_proxy.ActorType.IsAll(new EActorTag[] { EActorTag.Garbage })
                    && PlanterModule.Component.Components.TryGet(Actor.__f_m_id(actor), out PlanterModule.Component planterC)) {
                    if (!planterC.IsSlotManaged(0)) continue;
                    return false;
                }
                if (ActorUtils.CanBlatActor(actor, a_isConstruction)) continue;
                return false;
            }
            if (a_requiredActor != null) return foundRequired;
            return true;
        }

        [Restores(AU, "SortByDistance")]
        public static float SortByDistance(int a_actorId, ref List<AUR_LevelPosition> a_dirtyPositions) {
            if (!AUR_PosC.Components.TryGet(a_actorId, out AUR_PosC posC)) return 0f;
            float nearest = 0f;
            using (ThreadSafeDictionaryPool<AUR_LevelPosition, float>.Get(out Dictionary<AUR_LevelPosition, float> distances)) {
                AUR_LevelPosition actorPosition = AUR_PosC.__f_m_levelPosition(ref posC);
                foreach (AUR_LevelPosition position in a_dirtyPositions) {
                    if (!GridHelper.TryGetDistance(position, actorPosition, out int distance)) continue;
                    distances.Add(position, distance);
                }
                Sorting.BubbleSort(distances, ref a_dirtyPositions, false);
                if (a_dirtyPositions.Count > 0) nearest = distances[a_dirtyPositions[0]];
            }
            return nearest;
        }

        [Restores(AU, "SortByDistance")]
        public static float SortByDistance(AUR_LevelPosition a_position, ref List<int> a_actors) {
            float nearest = 0f;
            using (ThreadSafeDictionaryPool<int, float>.Get(out Dictionary<int, float> distances)) {
                foreach (int id in a_actors) {
                    if (!AUR_PosC.Components.TryGet(id, out AUR_PosC posC)) continue;
                    if (!GridHelper.TryGetDistance(a_position, AUR_PosC.__f_m_levelPosition(ref posC), out int distance)) continue;
                    distances.Add(id, distance);
                }
                Sorting.BubbleSort(distances, ref a_actors, false);
                if (a_actors.Count > 0) nearest = distances[a_actors[0]];
            }
            return nearest;
        }
    }
}
