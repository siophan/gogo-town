using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Common.Data;
using Core.Common.Data.Types;
using Core.Events;
using Core.GameData;
using Core.Grids;
using Core.Level;
using Core.Networking;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Transitions;
using Core.Utils;
using Core.Zones;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // ZonedPropActorType: zone actor type getters and the static zone queries (cell -> zones, actor -> zones).
    public static class RestoredZonedPropType {
        const string T = "Core.Actors.Types.ZonedPropActorType";

        [Restores(T, ".ctor")]
        public static void Ctor(ZonedPropActorType self) {
            self.CostPerTile = new DataSource<DataSourceValue<int>.Data>.Ref(ZonedPropActorType.GLOBAL_INT_DATA_SOURCE, ZonedPropActorType.DEFAULT_COST);
            self.MaxZoneSize = new DataSource<DataSourceValue<int>.Data>.Ref(ZonedPropActorType.GLOBAL_INT_DATA_SOURCE, ZonedPropActorType.DEFAULT_MAX);
            self.MaxZoneWidth = new DataSource<DataSourceValue<int>.Data>.Ref(ZonedPropActorType.GLOBAL_INT_DATA_SOURCE, ZonedPropActorType.DEFAULT_MAX_WIDTH);
            self.MaxZoneHeight = new DataSource<DataSourceValue<int>.Data>.Ref(ZonedPropActorType.GLOBAL_INT_DATA_SOURCE, ZonedPropActorType.DEFAULT_MAX_HEIGHT);
            // Field initialisers of PropActorType / ActorType, inlined natively into this constructor.
            self.WholeFootprintMustBeWalkable = true;
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        [Restores(T, "get_DefaultModules")]
        public static Type[] get_DefaultModules(ZonedPropActorType self) => new Type[] {
            typeof(PositionModule), typeof(RotationModule), typeof(FootprintModule), typeof(ColourModule), typeof(ZoneModule)
        };

        [Restores(T, "get_SampleY")] public static bool get_SampleY(ZonedPropActorType self) => false;
        [Restores(T, "get_CanDelete")] public static bool get_CanDelete(ZonedPropActorType self) => false;
        [Restores(T, "get_CanMove")] public static bool get_CanMove(ZonedPropActorType self) => false;
        [Restores(T, "get_CanRotate")] public static bool get_CanRotate(ZonedPropActorType self) => false;

        [Restores(T, "get_DebugColour")]
        public static Color get_DebugColour(ZonedPropActorType self) => self.GetModule<ColourModule>().Colour;

        [Restores(T, "OnValidateInternal")]
        public static void OnValidateInternal(ZonedPropActorType self) => self.__base_OnValidateInternal();

        [Restores(T, "Is")]
        public static bool Is(ZonedPropActorType self, HashSet<int> a_actorZones) {
            foreach (int id in a_actorZones) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if ((UnityEngine.Object)Actor.__f_m_actorType(actor) == (UnityEngine.Object)self) return true;
            }
            return false;
        }

        [Restores(T, "GetZoneAtPosition")]
        public static (int, ZoneModule) GetZoneAtPosition(Vector2Int a_gridPosition, LevelData.Level a_level) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid.TryGetCellAtCoord(a_gridPosition, out GridCell cell)) {
                foreach (int id in cell.Actors) {
                    if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType)) continue;
                    ZoneModule.Components.TryGet(Actor.__f_m_id(actor), out ZoneModule.Component zoneC);
                    return (id, zoneC.Source);
                }
            }
            return (-1, null);
        }

        [Restores(T, "GetZonesInCell")]
        public static void GetZonesInCell(GridCell a_cell, ref HashSet<int> a_zones) {
            foreach (int id in a_cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) is ZonedPropActorType) a_zones.Add(id);
            }
        }

        [Restores(T, "GetZoneTypesInCell")]
        public static void GetZoneTypesInCell(GridCell a_cell, ref HashSet<ZonedPropActorType> a_zones) {
            foreach (int id in a_cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType) a_zones.Add(zoneType);
            }
        }

        [Restores(T, "IsInSameZone")]
        public static bool IsInSameZone(int a_actorA, int a_actorB, bool a_includeLinkedZones) {
            PosC posA = PosC.Components.Get(a_actorA);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zonesA)) {
                ZonedPropActorType.GetZonesAtPosition(PosC.__f_m_levelPosition(ref posA), a_includeLinkedZones, ref zonesA, false);
                if (ActorManager.Instance.m_actors.TryGetValue(a_actorB, out Actor actorB)
                    && Actor.__f_m_actorType(actorB) is ZonedPropActorType) {
                    // B is itself a zone: A must stand in it.
                    return zonesA.Contains(a_actorB);
                }
                PosC posB = PosC.Components.Get(a_actorB);
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zonesB)) {
                    ZonedPropActorType.GetZonesAtPosition(PosC.__f_m_levelPosition(ref posB), false, ref zonesB, false);
                    if (zonesA.Count == 0 && zonesB.Count == 0) return true;
                    foreach (int zone in zonesA) {
                        if (zonesB.Contains(zone)) return true;
                    }
                    return false;
                }
            }
        }

        [Restores(T, "HasAnotherZoneInCell")]
        public static bool HasAnotherZoneInCell(ref GridCell a_cell) {
            foreach (int id in a_cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) continue;
                if (zoneType.PlayerCanModify) return true;
                if (zoneType.HasModule<ZoneModule>(out ZoneModule zoneModule) && ZoneModule.__f_m_isConstructionZone(zoneModule)) return true;
                if (zoneType.HasModule<ZoneBlockerModule>(out ZoneBlockerModule _)) return true;
            }
            return false;
        }

        [Restores(T, "GetConstructionZonesAtPos")]
        public static void GetConstructionZonesAtPos(int a_playerId, Vector2Int a_gridPos, ref HashSet<ZonedPropActorType> a_zones,
            out bool a_isStartingLevel, out bool a_canPlaceAnywhere) {
            a_isStartingLevel = false;
            a_canPlaceAnywhere = false;
            if (!PosC.Components.TryGet(a_playerId, out PosC posC)) return;
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (!grid.TryGetCellAtCoord(a_gridPos, out GridCell cell)) return;
            a_isStartingLevel = GameModeData.Instance.__f_m_primaryLevelData(GameDataManager.Instance.m_worldInstanceData).LevelIndex
                                == Grid2D.__f_m_level(grid).LevelIndex;
            WorldData world = GameModeData.Instance.__f_m_activeWorldData(GameDataManager.Instance.m_worldInstanceData);
            a_canPlaceAnywhere = world.CanPlacePropsAnywhere(AssetManager.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid).LevelIndex));
            foreach (int id in cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) continue;
                ZoneModule.Component zoneC = ZoneModule.Components.Get(id);
                if (ZoneModule.__f_m_isConstructionZone(zoneC.Source)) a_zones.Add(zoneType);
            }
        }

        [Restores(T, "GetAllActorsInZone")]
        public static void GetAllActorsInZone(int a_id, ref HashSet<int> a_actorPool) {
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(a_id);
            PosC posC = PosC.Components.Get(a_id);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            Vector3 world = levelPos.WorldPosition;
            int originX = Mathf.FloorToInt(world.x);
            int originY = Mathf.FloorToInt(world.z);
            originX = Mathf.Clamp(originX, 0, grid.Width - 1);
            originY = Mathf.Clamp(originY, 0, grid.Height - 1);
            foreach (Vector2Int offset in footprintC.Footprint) {
                // Grid2D<GridCell>.TryGetCellAtCoord, inlined natively.
                if (grid.TryGetCellAtCoord(new Vector2Int(originX + offset.x, originY + offset.y), out GridCell cell)) {
                    ListExtensions.AddAll(a_actorPool, cell.Actors);
                }
            }
        }

        [Restores(T, "IsInZone")]
        public static bool IsInZone(int a_id, HashSet<int> a_zones) {
            PosC posC = PosC.Components.Get(a_id);
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(a_id);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (!grid.TryGetCellAtWorldPos(levelPos.WorldPosition, out GridCell origin)) return false;
            foreach (Vector2Int offset in footprintC.Footprint) {
                Vector2Int originCoord = origin.Coordinates;
                if (!grid.TryGetCellAtCoord(new Vector2Int(originCoord.x + offset.x, originCoord.y + offset.y), out GridCell cell)) continue;
                if (ListExtensions.ContainsAny(cell.Actors, a_zones)) return true;
            }
            return false;
        }
    }

    // ZoneUtils: zone cell change notifications, zone anchors and zone links.
    public static class RestoredZonedPropUtils {
        const string U = "Core.Zones.ZoneUtils";

        [Restores(U, "OnZoneCellModified_HOST")]
        public static void OnZoneCellModified_HOST(int a_zoneActor, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) {
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) {
                throw new Exception("ZoneCellModified can only be called by the host");
            }
            GridCell cell = Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex];
            ZoneUtils.DirtyAllActorZones(cell.Actors);
            if (ActorComponent.Components.TryGet(a_zoneActor, out ActorComponent actorC) && !actorC.IsModified) {
                actorC.IsModified = true;
                actorC.Commit(true);
            }
            if (ZoneUtils.AffectsZoneLink(a_zoneActor, ref cell, out int transitionActorId)) {
                TransitionManager.TryRefresh(transitionActorId, a_zoneActor, a_isAdd);
            }
            // GlobalEvents.OnZoneCellModified?.Invoke(...): NetworkCallback`4.Invoke is inlined natively.
            NetworkCallback<int, GridManager.Grid, int, bool> onModified = GlobalEvents.OnZoneCellModified;
            if (onModified != null) {
                onModified.TryRegister();
                NetworkCallback<int, GridManager.Grid, int, bool>.__f_m_callback(onModified).Invoke(a_zoneActor, a_grid, a_cellIndex, a_isAdd);
                onModified.InvokeNetwork(a_zoneActor, a_grid, a_cellIndex, a_isAdd);
            }
            // Native always records the change as EType.Added (constant 0), whatever a_isAdd is.
            ActionKnowledgeSystem.__f_m_data(ActionKnowledgeSystem.Instance).ZoneChanges.AddChange(a_zoneActor, ZoneCellChanges.EType.Added, a_grid, a_cellIndex);
        }

        [Restores(U, "OnZoneCellModified_CLIENT")]
        public static void OnZoneCellModified_CLIENT(int a_zoneActor, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) {
            GridCell cell = Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex];
            if (!a_isAdd) GridManager.Instance.RemoveZoneFromCell(a_grid, a_zoneActor, ref cell);
            else GridManager.Instance.InsertZoneIntoCell(a_grid, a_zoneActor, ref cell);
            // Grid2D<GridCell>.SetCellDirty(cell, index, NO_PATHING), inlined natively.
            a_grid.DirtyCells.Add(new Grid2D<GridCell>.CellUpdateInfo { Index = a_cellIndex, UpdateMode = Grid2D<GridCell>.UpdateCellMode.NO_PATHING });
            ZoneUtils.DirtyAllActorZones(cell.Actors);
            if (ZoneUtils.AffectsZoneLink(a_zoneActor, ref cell, out int transitionActorId)) {
                TransitionManager.TryRefresh(transitionActorId, a_zoneActor, a_isAdd);
            }
        }

        [Restores(U, "OnZoneCreated")]
        public static void OnZoneCreated(int a_createdBy, int a_zoneActor, ZonedPropActorType a_type) {
            GlobalEvents.OnZoneCreated?.Invoke(a_createdBy, a_zoneActor, a_type);
        }

        [Restores(U, "DirtyAllActorZones")]
        public static void DirtyAllActorZones(HashSet<int> a_actorIds) {
            foreach (int id in a_actorIds) {
                if (ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) actor.DirtyZones();
            }
        }

        [Restores(U, "CellContainsAnchor")]
        public static bool CellContainsAnchor(int a_zone, ref GridCell a_cell) {
            foreach (int id in a_cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor _)) continue;
                if (ZoneAnchorModule.Components.TryGet(id, out ZoneAnchorModule.Component anchorC) && anchorC.AnchoredZone == a_zone) return true;
            }
            return false;
        }

        [Restores(U, "TryGetZoneAnchorForZoneManagement")]
        public static bool TryGetZoneAnchorForZoneManagement(int a_actor, out int a_zoneAnchor) {
            a_zoneAnchor = -1;
            if (!ActorManager.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            HashSet<int> zones = actor.Zones; // inlined natively: RefreshZones(true) when dirty, then m_zones
            using (ThreadSafeListPool<int>.Get(out List<int> anchors)) {
                ZoneAnchorModule.Components.GetActors(anchors);
                foreach (int id in anchors) {
                    // Native gives up (returns false) as soon as one listed anchor has no live actor.
                    if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor _)) return false;
                    ZoneAnchorModule.Component anchorC = ZoneAnchorModule.Components.Get(id);
                    if (zones.Contains(anchorC.AnchoredZone)) {
                        a_zoneAnchor = id;
                        return true;
                    }
                }
                return false;
            }
        }

        [Restores(U, "IsValidCellForZoneAnchor")]
        public static bool IsValidCellForZoneAnchor<T>(ref T a_proxy, GridCell a_cell, out bool a_result) where T : IActorProxy {
            a_result = false;
            if (!(a_proxy.ActorType is PropActorType propType)) return false;
            if (!propType.HasModule<ZoneAnchorModule>(out ZoneAnchorModule _)) return false;
            if (a_proxy.TryGetExistingId(out int existingId) && ZoneAnchorModule.Components.TryGet(existingId, out ZoneAnchorModule.Component anchorC)) {
                if (anchorC.AnchoredZone <= 0) return false;
                a_result = a_cell.Actors.Contains(anchorC.AnchoredZone);
                return true;
            }
            foreach (int id in a_cell.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) continue;
                if (!zoneType.HasModule<ZoneModule>(out ZoneModule zoneModule)) continue;
                if (ZoneBlockerModule.Components.Has(id)) {
                    a_result = false;
                    return false;
                }
                if (ZoneModule.__f_m_isConstructionZone(zoneModule)) {
                    a_result = false;
                    return true;
                }
            }
            a_result = true;
            return true;
        }

        [Restores(U, "AffectsZoneLink")]
        public static bool AffectsZoneLink(int a_actor, ref GridCell a_cell, out int a_transitionActorId) {
            a_transitionActorId = -1;
            if (!a_cell.TryGetFirstActorWithComponent<TransitionModule.Component>(out a_transitionActorId)) return false;
            if (!TransitionModule.Components.TryGet(a_transitionActorId, out TransitionModule.Component transitionC)) return false;
            if (!ActorManager.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) return false;
            if ((UnityEngine.Object)transitionC.Source.LinkableZones != (UnityEngine.Object)zoneType) return false;
            PosC posC = PositionModule.Components.Get(a_transitionActorId);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            Vector3 world = levelPos.WorldPosition;
            int x = Mathf.FloorToInt(world.x);
            int y = Mathf.FloorToInt(world.z);
            // Grid2D.VerifyCoordinates, inlined natively.
            if (!(x >= 0 && x < grid.Width && y >= 0 && y < grid.Height)) return false;
            Vector2Int cellCoord = a_cell.Coordinates;
            return x == cellCoord.x && y == cellCoord.y;
        }

        [Restores(U, "IsLinkedZone")]
        public static bool IsLinkedZone(ref GridCell a_cell, ZonedPropActorType a_zoneType, out bool a_canLink) {
            a_canLink = false;
            if (!a_cell.TryGetFirstActorWithComponent<TransitionModule.Component>(out int transitionActorId)) return false;
            if (TransitionModule.Components.TryGet(transitionActorId, out TransitionModule.Component transitionC)) {
                a_canLink = (UnityEngine.Object)transitionC.Source.LinkableZones == (UnityEngine.Object)a_zoneType;
            }
            return true;
        }

        // ---- leaf outside the zone types that the two link queries above depend on ----
        [Restores("Core.Grids.GridCell", "TryGetFirstActorWithComponent")]
        public static bool GridCell_TryGetFirstActorWithComponent<T>(ref GridCell self, out int a_actorId) where T : IActorComponent {
            foreach (int id in self.Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (actor.HasComponent(typeof(T))) {
                    a_actorId = id;
                    return true;
                }
            }
            a_actorId = -1;
            return false;
        }
    }

    // ZoneSourceModule and ZoneCellChanges (per-zone list of cell changes consumed by ActionKnowledgeSystem).
    public static class RestoredZonedPropChanges {
        [Restores("Core.Zones.ZoneSourceModule", ".ctor")]
        public static void ZoneSourceModule_Ctor(ZoneSourceModule self) {
            self.Name = "Zone Source";
        }

        [Restores("Core.Zones.ZoneCellChanges", "Clear")]
        public static void Clear(ZoneCellChanges self) => self.Changes.Clear();

        [Restores("Core.Zones.ZoneCellChanges", "AddChange")]
        public static void AddChange(ZoneCellChanges self, int a_zoneId, ZoneCellChanges.EType a_type, GridManager.Grid a_grid, int a_cellIndex) {
            if (self.Changes.TryGetValue(a_zoneId, out List<ZoneCellChanges.Change> existing)) {
                for (int i = 0; i < existing.Count; i++) {
                    ZoneCellChanges.Change change = existing[i];
                    // Change.Equals(a_grid, a_cellIndex), inlined natively.
                    if (change.Grid != a_grid || change.CellIndex != a_cellIndex) continue;
                    // Same cell already queued: an opposite change cancels it, an identical one is dropped.
                    if (change.Type != a_type) existing.RemoveAt(i);
                    return;
                }
            }
            ZoneCellChanges.Change added = new ZoneCellChanges.Change { Type = a_type, Grid = a_grid, CellIndex = a_cellIndex };
            self.Changes.TryAdd(a_zoneId, new List<ZoneCellChanges.Change>());
            self.Changes[a_zoneId].Add(added);
        }

        [Restores("Core.Zones.ZoneCellChanges/Change", "Equals")]
        public static bool Change_Equals(ref ZoneCellChanges.Change self, GridManager.Grid a_grid, int a_cellIndex) =>
            self.Grid == a_grid && self.CellIndex == a_cellIndex;
    }
}
