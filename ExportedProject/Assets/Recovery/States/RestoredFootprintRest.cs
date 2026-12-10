using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Utils;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Tools.Extensions;
using UnityEngine;
using FPR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using FPR_PosC = Core.Actors.Modules.PositionModule.Component;
using FPR_FootC = Core.Actors.Modules.FootprintModule.Component;

namespace GGT.Recovery.States {
    // The rest of the footprint code (ISIL FootprintModule.txt, PotentialActorProxy.txt, AdditiveProp.txt,
    // FootprintModuleUtils.txt): grid-space footprints of existing and potential actors, footprint bounds /
    // front / size queries, the FootprintData list helpers and the additive prop placement rules.
    public static class RestoredFootprintRest {
        const string FM = "Core.Actors.Modules.FootprintModule";
        const string FMU = "Core.Actors.Modules.Utils.FootprintModuleUtils";
        const string PAP = "Core.Actors.PotentialActorProxy";
        const string AP = "Core.Actors.AdditiveProp";

        // TerrainType.Category is Land or Road and walking agents may path over it (inlined in native).
        static bool IsWalkableTerrain(TerrainType a_terrain) =>
            (a_terrain.m_category == TerrainType.ECategory.Land || a_terrain.m_category == TerrainType.ECategory.Road)
            && (a_terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;

        // ================= FootprintModule (statics) =================

        // Cells the actor's (rotated) footprint covers on its grid; cells outside the grid are dropped.
        [Restores(FM, "GetGridSpaceFootprint")]
        public static void FootprintModule_GetGridSpaceFootprint(int a_actorId, ref List<Vector2Int> a_cells) {
            FPR_PosC posC = FPR_PosC.Components.Get(a_actorId);
            FPR_FootC footprintC = FPR_FootC.Components.Get(a_actorId);
            FPR_LevelPosition position = FPR_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[position.Level.LevelIndex];
            GridHelper.WorldToGridCoordinates(grid, position.WorldPosition, true, out Vector2Int origin);
            foreach (Vector2Int offset in footprintC.Footprint) {
                if (grid.TryGetCellAtCoord(new Vector2Int(origin.x + offset.x, origin.y + offset.y), out GridCell cell))
                    a_cells.Add(cell.Coordinates);
            }
        }

        [Restores(FM, "GetCentreOffset")]
        public static Vector2 FootprintModule_GetCentreOffsetType(ActorType a_type) {
            if (a_type is AgentActorType || a_type is ItemActorType || a_type is PlayerActorType || a_type is VehicleActorType
                || a_type is TreasureActorType || a_type is TreasureProxyActorType)
                return Vector2.zero;
            FootprintModule module = a_type.GetModule<FootprintModule>();
            if (module == null) return Vector2.zero;
            RectInt bounds = FootprintModule.GetBounds(module.GridFootprint, true);
            return new Vector2(bounds.width * 0.5f + bounds.x, bounds.height * 0.5f + bounds.y);
        }

        // Same walk as the List overload: every cell contributes [cell, cell + 1]; includeZero seeds the origin cell.
        [Restores(FM, "GetBounds")]
        public static RectInt FootprintModule_GetBoundsEnumerable(IEnumerable<Vector2Int> a_footprint, bool a_includeZero) {
            using (FootprintModule.__f_s_getFootprintBounds().Auto()) {
                RectInt rect = default;
                bool started = false;
                if (a_includeZero) {
                    rect = new RectInt(Vector2Int.zero, Vector2Int.one);
                    started = true;
                }
                foreach (Vector2Int cell in a_footprint) {
                    if (started) {
                        rect = RectExtensions.Encapsulate(rect, cell);
                    } else {
                        rect = new RectInt(cell, Vector2Int.one);
                        started = true;
                    }
                    rect = RectExtensions.Encapsulate(rect, new Vector2Int(cell.x + 1, cell.y + 1));
                }
                return rect;
            }
        }

        [Restores(FM, "BoundsToFootprint")]
        public static List<Vector2Int> FootprintModule_BoundsToFootprint(RectInt a_rect) {
            var footprint = new List<Vector2Int>();
            for (int y = a_rect.yMin; y < a_rect.yMax; y++) {
                for (int x = a_rect.xMin; x < a_rect.xMax; x++)
                    footprint.Add(new Vector2Int(x, y));
            }
            return footprint;
        }

        // Front row = the cells with the lowest y. Left / right are its x extents, centre the cell half way.
        [Restores(FM, "GetFront")]
        public static void FootprintModule_GetFrontRow(List<Vector2Int> a_footprint, out Vector2Int a_left, out Vector2Int a_right,
                out Vector2Int a_centre, out bool a_isEven) {
            int front = FootprintModule.GetFront(a_footprint);
            a_left = new Vector2Int(int.MaxValue, front);
            a_right = new Vector2Int(0, front);
            foreach (Vector2Int cell in a_footprint) {
                if (cell.y != front) continue;
                a_left.x = Mathf.Min(a_left.x, cell.x);
                a_right.x = Mathf.Max(a_right.x, cell.x);
            }
            int span = a_right.x - a_left.x;
            int half = Mathf.FloorToInt(span * 0.5f);
            a_isEven = (span & 1) == 0;
            a_centre = new Vector2Int(half + a_left.x, front);
        }

        [Restores(FM, "GetFront")]
        public static int FootprintModule_GetFront(List<Vector2Int> a_front) {
            int front = int.MaxValue;
            foreach (Vector2Int cell in a_front) front = Mathf.Min(front, cell.y);
            return front;
        }

        // Extents of the type's footprint cells including the origin (max - min, not a cell count).
        [Restores(FM, "GetSize")]
        public static Vector2Int FootprintModule_GetSize(ActorType a_type) {
            int minX = 0, minY = 0, maxX = 0, maxY = 0;
            FootprintModule module = a_type.GetModule<FootprintModule>();
            if (module == null) return Vector2Int.one;
            foreach (Vector2Int cell in module.GridFootprint) {
                minX = Mathf.Min(minX, cell.x);
                minY = Mathf.Min(minY, cell.y);
                maxX = Mathf.Max(maxX, cell.x);
                maxY = Mathf.Max(maxY, cell.y);
            }
            return new Vector2Int(maxX - minX, maxY - minY);
        }

        [Restores(FM, "GetFootprintRotation")]
        public static Quaternion FootprintModule_GetFootprintRotation(int a_actorId) {
            if (!FPR_FootC.Components.TryGet(a_actorId, out FPR_FootC footprintC)) return Quaternion.identity;
            return Quaternion.Euler(0f, footprintC.LocalRotation, 0f);
        }

        [Restores(FM, "GetGridSpaceBounds")]
        public static Rect FootprintModule_GetGridSpaceBounds(int a_actorId) {
            FPR_PosC posC = FPR_PosC.Components.Get(a_actorId);
            FPR_FootC footprintC = FPR_FootC.Components.Get(a_actorId);
            Vector2Int size = FootprintModule.GetBounds(footprintC.Footprint, true).size;
            Vector3 position = posC.GridWorldPosition;
            return new Rect(position.x, position.z, size.x, size.y);
        }

        [Restores(FM, "GetUnitySpaceBounds")]
        public static Rect FootprintModule_GetUnitySpaceBounds(int a_actorId) {
            FPR_PosC posC = FPR_PosC.Components.Get(a_actorId);
            FPR_FootC footprintC = FPR_FootC.Components.Get(a_actorId);
            Vector2Int size = FootprintModule.GetBounds(footprintC.Footprint, true).size;
            Vector3 position = posC.UnityWorldPosition;
            return new Rect(position.x, position.z, size.x, size.y);
        }

        // ================= FootprintModuleUtils (per-cell data lists) =================

        [Restores(FMU, "HasValue")]
        public static bool FootprintModuleUtils_HasValue<T>(ref List<FootprintModule.FootprintData<T>> a_data, Vector2Int a_coords) {
            foreach (FootprintModule.FootprintData<T> entry in a_data) {
                if (entry.Coordinate == a_coords) return true;
            }
            return false;
        }

        [Restores(FMU, "Add")]
        public static void FootprintModuleUtils_Add<T>(ref List<FootprintModule.FootprintData<T>> a_data, Vector2Int a_coords, T a_value,
                Func<FootprintModule.FootprintData<T>> a_createFunc) {
            FootprintModule.FootprintData<T> entry = a_createFunc();
            entry.Coordinate = a_coords;
            entry.Data = a_value;
            a_data.Add(entry);
        }

        [Restores(FMU, "Remove")]
        public static void FootprintModuleUtils_Remove<T>(ref List<FootprintModule.FootprintData<T>> a_data, Vector2Int a_coords) {
            for (int i = a_data.Count - 1; i >= 0; i--) {
                if (a_data[i].Coordinate == a_coords) a_data.RemoveAt(i);
            }
        }

        [Restores(FMU, "GetOrDefault")]
        public static T FootprintModuleUtils_GetOrDefault<T>(ref List<FootprintModule.FootprintData<T>> a_data, Vector2Int a_coords, T a_default) {
            foreach (FootprintModule.FootprintData<T> entry in a_data) {
                if (entry.Coordinate == a_coords) return entry.Data;
            }
            return a_default;
        }

        [Restores(FMU, "Set")]
        public static void FootprintModuleUtils_Set<T>(ref List<FootprintModule.FootprintData<T>> a_data, Vector2Int a_coords, T a_value,
                Func<FootprintModule.FootprintData<T>> a_createFunc) {
            for (int i = 0; i < a_data.Count; i++) {
                if (a_data[i].Coordinate == a_coords) {
                    a_data[i].Data = a_value;
                    return;
                }
            }
            if (a_createFunc != null) FootprintModuleUtils.Add(ref a_data, a_coords, a_value, a_createFunc);
        }

        // ================= PotentialActorProxy (an actor that is about to be placed) =================

        // Native has no body of its own: the struct's vtable slot is IActorProxy's default TargetType => ActorType.
        // The exported struct carries an explicit stub that would shadow the interface default, so it is bound too.
        [Restores(PAP, "Core.Actors.IActorProxy.get_TargetType")]
        public static ActorType PotentialActorProxy_get_TargetType(ref PotentialActorProxy self) => self.ActorType;

        [Restores("Core.Actors.IActorProxy", "get_TargetType")]
        public static ActorType IActorProxy_get_TargetType(IActorProxy self) => self.ActorType;

        [Restores(PAP, "GetGridSpaceFootprint")]
        public static void PotentialActorProxy_GetGridSpaceFootprint(ref PotentialActorProxy self, ref List<Vector2Int> a_footprint) {
            FPR_LevelPosition position = PotentialActorProxy.__f_m_position(ref self);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[position.Level.LevelIndex];
            GridHelper.WorldToGridCoordinates(grid, position.WorldPosition, true, out Vector2Int origin);
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> rotated)) {
                self.GetRotatedFootprint(ref rotated);
                foreach (Vector2Int offset in rotated) {
                    if (grid.TryGetCellAtCoord(new Vector2Int(origin.x + offset.x, origin.y + offset.y), out GridCell cell))
                        a_footprint.Add(cell.Coordinates);
                }
            }
        }

        // True when one of the cells the potential actor would cover is a_cell (same level, same cell index).
        [Restores(PAP, "IsInCell")]
        public static bool PotentialActorProxy_IsInCell(ref PotentialActorProxy self, ref GridCell a_cell) {
            FPR_LevelPosition position = PotentialActorProxy.__f_m_position(ref self);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[position.Level.LevelIndex];
            if (grid == null) return false;
            if (!grid.TryGetCellAtWorldPos(position.WorldPosition, out GridCell origin)) return false;
            if (a_cell.LevelData != origin.LevelData) return false;
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> rotated)) {
                self.GetRotatedFootprint(ref rotated);
                foreach (Vector2Int offset in rotated) {
                    Vector2Int coord = origin.Coordinates;
                    if (!grid.TryGetCellAtCoord(new Vector2Int(coord.x + offset.x, coord.y + offset.y), out GridCell cell)) continue;
                    if (cell.Index == a_cell.Index) return true;
                }
                return false;
            }
        }

        // ================= AdditiveProp (props that may share cells: floors, walls, single-tile props) =================

        [Restores(AP, "OnlyCoversOneCell")]
        public static bool AdditiveProp_OnlyCoversOneCellActor<T>(int a_wallActor, ref T a_actorToCheck, bool a_inverseCheck) where T : IActorProxy {
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> wallCells))
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> checkCells)) {
                FootprintModule.GetGridSpaceFootprint(a_wallActor, ref wallCells);
                a_actorToCheck.GetGridSpaceFootprint(ref checkCells);
                return a_inverseCheck
                    ? AdditiveProp.OnlyCoversOneCell(checkCells, wallCells)
                    : AdditiveProp.OnlyCoversOneCell(wallCells, checkCells);
            }
        }

        // Exactly one cell of a_listA is also in a_listB.
        [Restores(AP, "OnlyCoversOneCell")]
        public static bool AdditiveProp_OnlyCoversOneCell(List<Vector2Int> a_listA, List<Vector2Int> a_listB) {
            int shared = 0;
            foreach (Vector2Int cell in a_listA) {
                if (a_listB.Contains(cell)) shared++;
                if (shared > 1) return false;
            }
            return shared == 1;
        }

        [Restores(AP, "CanPlace")]
        public static bool AdditiveProp_CanPlace<T>(int a_cellActor, ref T a_potentialActor) where T : IActorProxy {
            ActorType cellType = ActorManager.Instance.GetActorType(a_cellActor);
            ActorType potentialType = a_potentialActor.ActorType;
            bool cellIsAdditive = AdditiveProp.IsAdditiveProp(cellType, out PropActorType cellProp);
            bool potentialIsAdditive = AdditiveProp.IsAdditiveProp(potentialType, out PropActorType potentialProp);
            if (cellIsAdditive && potentialIsAdditive)
                return AdditiveProp.AdditiveToAdditiveCheck(a_cellActor, cellProp, ref a_potentialActor, potentialProp);
            if (cellIsAdditive)
                return AdditiveProp.TargetIsAdditiveCheck(a_cellActor, cellProp, ref a_potentialActor, potentialProp);
            if (potentialIsAdditive)
                return AdditiveProp.PotentialIsAdditiveCheck(a_cellActor, cellProp, ref a_potentialActor, potentialProp);
            return false;
        }

        // Side-collision props may only share a cell when they face different ways.
        static bool RotationDiffers<T>(int a_cellActor, ref T a_potentialActor) where T : IActorProxy =>
            FPR_FootC.Components.Get(a_cellActor).LocalRotation != a_potentialActor.Rotation;

        [Restores(AP, "AdditiveToAdditiveCheck")]
        public static bool AdditiveProp_AdditiveToAdditiveCheck<T>(int a_cellActor, PropActorType a_cellProp, ref T a_potentialActor,
                PropActorType a_potentialProp) where T : IActorProxy {
            switch (a_cellProp.AdditivePropTag) {
                case EAdditivePropTag.Auto_SingleTile:
                case EAdditivePropTag.Single:
                    switch (a_potentialProp.AdditivePropTag) {
                        case EAdditivePropTag.Single_SideCollision:
                        case EAdditivePropTag.Floor:
                            return true;
                        case EAdditivePropTag.Wall:
                            return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                        default:
                            return false;
                    }
                case EAdditivePropTag.Single_SideCollision:
                    switch (a_potentialProp.AdditivePropTag) {
                        case EAdditivePropTag.Auto_SingleTile:
                        case EAdditivePropTag.Single:
                        case EAdditivePropTag.Floor:
                            return true;
                        case EAdditivePropTag.Single_SideCollision:
                        case EAdditivePropTag.NoSingle_SideCollision:
                            return RotationDiffers(a_cellActor, ref a_potentialActor);
                        case EAdditivePropTag.Wall:
                            return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                        default:
                            return false;
                    }
                case EAdditivePropTag.NoSingle_SideCollision:
                    switch (a_potentialProp.AdditivePropTag) {
                        case EAdditivePropTag.Single_SideCollision:
                        case EAdditivePropTag.NoSingle_SideCollision:
                            return RotationDiffers(a_cellActor, ref a_potentialActor);
                        case EAdditivePropTag.Floor:
                            return true;
                        case EAdditivePropTag.Wall:
                            return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                        default:
                            return false;
                    }
                case EAdditivePropTag.Floor:
                    if (a_potentialProp.AdditivePropTag == EAdditivePropTag.Wall)
                        return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                    return a_potentialProp.AdditivePropTag != EAdditivePropTag.Floor;
                case EAdditivePropTag.Wall:
                    return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                default:
                    return false;
            }
        }

        [Restores(AP, "TargetIsAdditiveCheck")]
        public static bool AdditiveProp_TargetIsAdditiveCheck<T>(int a_cellActor, PropActorType a_cellProp, ref T a_potentialActor,
                PropActorType a_potentialProp) where T : IActorProxy {
            switch (a_cellProp.AdditivePropTag) {
                case EAdditivePropTag.Auto_SingleTile:
                case EAdditivePropTag.None:
                case EAdditivePropTag.Single:
                case EAdditivePropTag.Single_SideCollision:
                case EAdditivePropTag.NoSingle_SideCollision:
                    return false;
                case EAdditivePropTag.Floor:
                    return true;
                case EAdditivePropTag.Wall:
                    return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, false);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(AP, "PotentialIsAdditiveCheck")]
        public static bool AdditiveProp_PotentialIsAdditiveCheck<T>(int a_cellActor, PropActorType a_cellProp, ref T a_potentialActor,
                PropActorType a_potentialProp) where T : IActorProxy {
            switch (a_potentialProp.AdditivePropTag) {
                case EAdditivePropTag.Auto_SingleTile:
                case EAdditivePropTag.None:
                case EAdditivePropTag.Single:
                case EAdditivePropTag.Single_SideCollision:
                case EAdditivePropTag.NoSingle_SideCollision:
                    return false;
                case EAdditivePropTag.Floor:
                    return true;
                case EAdditivePropTag.Wall:
                    return AdditiveProp.OnlyCoversOneCell(a_cellActor, ref a_potentialActor, true);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Floors and walls are always additive; other tagged props only when their footprint is a single cell.
        [Restores(AP, "IsAdditiveProp")]
        public static bool AdditiveProp_IsAdditiveProp(ActorType a_type, out PropActorType a_prop) {
            a_prop = null;
            if (a_type == null) return false;
            if (!(a_type is PropActorType prop)) return false;
            a_prop = prop;
            if (a_type is ZonedPropActorType) return false;
            if (a_prop.AdditivePropTag == EAdditivePropTag.None) return false;
            if (a_prop.AdditivePropTag == EAdditivePropTag.Floor || a_prop.AdditivePropTag == EAdditivePropTag.Wall) return true;
            if (!a_type.HasModule<FootprintModule>(out FootprintModule footprint)) return false;
            return footprint.GridFootprint.Count == 1;
        }

        [Restores(AP, "IsFullyWalkable")]
        public static bool AdditiveProp_IsFullyWalkableActor(int a_targetActorId) {
            FPR_FootC footprintC = FPR_FootC.Components.Get(a_targetActorId);
            FPR_PosC posC = FPR_PosC.Components.Get(a_targetActorId);
            return AdditiveProp.IsFullyWalkable(FPR_PosC.__f_m_levelPosition(ref posC), footprintC.Footprint);
        }

        // Every footprint cell that is on the grid must be walkable land / road.
        [Restores(AP, "IsFullyWalkable")]
        public static bool AdditiveProp_IsFullyWalkable(FPR_LevelPosition a_position, List<Vector2Int> a_footprint) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_position.Level.LevelIndex];
            if (!grid.TryGetCellAtWorldPos(a_position.WorldPosition, out GridCell origin)) return false;
            foreach (Vector2Int offset in a_footprint) {
                Vector2Int coord = origin.Coordinates;
                if (!grid.TryGetCellAtCoord(new Vector2Int(coord.x + offset.x, coord.y + offset.y), out GridCell cell)) continue;
                if (!IsWalkableTerrain(cell.Terrain)) return false;
            }
            return true;
        }

        [Restores(AP, "IsAtLeastOneCellWalkable")]
        public static bool AdditiveProp_IsAtLeastOneCellWalkable<T>(ref T a_proxy, Vector2Int a_localCoord, out bool a_localIsWalkable)
                where T : IActorProxy {
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> rotated)) {
                a_proxy.GetRotatedFootprint(ref rotated);
                GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_proxy.LevelPosition.Level.LevelIndex];
                a_localIsWalkable = false;
                if (!grid.TryGetCellAtWorldPos(a_proxy.LevelPosition.WorldPosition, out GridCell origin)) return false;
                bool anyWalkable = false;
                foreach (Vector2Int offset in rotated) {
                    Vector2Int coord = origin.Coordinates;
                    if (!grid.TryGetCellAtCoord(coord.x + offset.x, coord.y + offset.y, out GridCell cell)) continue;
                    if (!IsWalkableTerrain(cell.Terrain)) continue;
                    if (offset == a_localCoord) a_localIsWalkable = true;
                    anyWalkable = true;
                }
                return anyWalkable;
            }
        }
    }
}
