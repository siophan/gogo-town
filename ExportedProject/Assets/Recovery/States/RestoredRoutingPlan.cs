using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Unity.Profiling;
using UnityEngine;
using RP_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using RP_PosC = Core.Actors.Modules.PositionModule.Component;
using RP_Route = Core.Sim.Systems.RoutingSystem.Component.Route;
using RP_RouteC = Core.Sim.Systems.RoutingSystem.Component;
using RP_Step = Core.Sim.Systems.RoutingSystem.Component.Step;
using RP_StepType = Core.Sim.Systems.RoutingSystem.Component.Step.EStepType;

namespace GGT.Recovery.States {
    // Route planning half of RoutingSystem, translated from native code.
    //
    //   RoutingSystem.PlanRoute (called for a component in ERouteStatus.Init) clears Routes and fills it:
    //     BlockedByObstacleCount <= 3: PlanVehicleRoute; when that returns false PlanDefaultRoute as well.
    //     BlockedByObstacleCount  > 3: VehicleSystem.DetachDriver(actor) and PlanDefaultRoute only.
    //     Then Status = Pathfinding.
    //   PlanDefaultRoute: one Route with one OnFoot step from the actor's position to FinalDestination.EndPosition.
    //   PlanVehicleRoute: only for actors whose VehicleDriverModule.Component has a ReservedVehicleId; one Route
    //     [ToVehicle / ToVehicle_Garage (skipped when already driving)], Vehicle, OnFoot. Returns "already driving",
    //     so a driver that still has to walk to the vehicle gets the vehicle route AND the default route
    //     (RoutingSystem.GetBestPath picks one later).
    //
    //   Leaves used by the routing chain: VehicleSystem (.ctor / .cctor / OnCreatedInternal, which is what sets
    //   VehicleSystem.Instance; IsVehicleMovingInBuildMode; TryGetVehicle), Actor.ActorHasParent,
    //   Grid.TryGetNearestPathablePos (both overloads) with Grid.CanPath and
    //   Grid.TryGetNearestSurroundingPathablePosition, Vector2IntExtensions.Rotate.
    public static class RestoredRoutingPlan {
        const string RS = "Core.Sim.Systems.RoutingSystem";
        const string VS = "Core.Sim.Systems.VehicleSystem";
        const string GRID = "Core.Grids.GridManager/Grid";

        // ================================================================ RoutingSystem: planning

        // PathDestination..ctor(LevelPosition a_startPosition, PathDestination a_destination), inlined natively:
        // everything from a_destination except the start position.
        static PathDestination DestinationFrom(RP_LevelPosition a_startPosition, PathDestination a_destination) {
            PathDestination dest = a_destination;
            dest.StartPosition = a_startPosition;
            return dest;
        }

        // PathDestination..ctor(LevelPosition a_startPosition, LevelPosition a_targetPosition) with its default
        // arguments (no filters, distance 0), inlined natively.
        static PathDestination DestinationTo(RP_LevelPosition a_startPosition, RP_LevelPosition a_targetPosition) {
            PathDestination dest = default;
            dest.StartPosition = a_startPosition;
            dest.EndPosition = a_targetPosition;
            dest.HasLookAt = false;
            dest.LookAt = Vector3.zero;
            dest.DistanceToTarget = 0f;
            dest.OverridePathFilter = PathFilter.NONE;
            dest.OverridePathFilterEndGoal = PathFilter.NONE;
            return dest;
        }

        [Restores(RS, "PlanRoute")]
        public static void RoutingSystem_PlanRoute(RoutingSystem self, ref RP_RouteC a_component) {
            if (a_component.Routes == null) a_component.Routes = new List<RP_Route>();
            a_component.Routes.Clear();
            if (a_component.BlockedByObstacleCount > 3) {
                // Blocked too often: give up on the vehicle and walk.
                VehicleSystem.DetachDriver(a_component.ActorId, false, false, true);
                self.PlanDefaultRoute(ref a_component);
            } else if (!self.PlanVehicleRoute(ref a_component)) {
                self.PlanDefaultRoute(ref a_component);
            }
            a_component.Status = RP_RouteC.ERouteStatus.Pathfinding;
        }

        [Restores(RS, "PlanDefaultRoute")]
        public static void RoutingSystem_PlanDefaultRoute(RoutingSystem self, ref RP_RouteC a_component) {
            RP_PosC position = RP_PosC.Components.Get(a_component.ActorId);
            RP_Route route = new RP_Route();
            List<RP_Step> steps = new List<RP_Step>();
            steps.Add(new RP_Step(a_component.ActorId,
                DestinationFrom(RP_PosC.__f_m_levelPosition(ref position), a_component.FinalDestination),
                RP_StepType.OnFoot, -1));
            route.Steps = steps;
            a_component.Routes.Add(route);
        }

        [Restores(RS, "PlanVehicleRoute")]
        public static bool RoutingSystem_PlanVehicleRoute(RoutingSystem self, ref RP_RouteC a_component) {
            if (!VehicleDriverModule.Component.Components.TryGet(a_component.ActorId, out VehicleDriverModule.Component driverC)) return false;
            if (driverC.ReservedVehicleId <= 0) return false;
            VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(driverC.ReservedVehicleId);
            RP_PosC actorPos = RP_PosC.Components.Get(a_component.ActorId);
            RP_Route route = new RP_Route();
            route.Steps = new List<RP_Step>();
            int vehicleId = vehicleC.ActorId;
            RP_PosC vehiclePos = RP_PosC.Components.Get(vehicleId);
            RP_LevelPosition actorLevelPos = RP_PosC.__f_m_levelPosition(ref actorPos);
            RP_LevelPosition vehicleLevelPos = RP_PosC.__f_m_levelPosition(ref vehiclePos);

            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) {
                route.Steps.Add(new RP_Step(a_component.ActorId,
                    DestinationTo(actorLevelPos, vehicleLevelPos),
                    vehicleC.GarageId > 0 ? RP_StepType.ToVehicle_Garage : RP_StepType.ToVehicle, vehicleId));
            }
            route.Steps.Add(new RP_Step(a_component.ActorId,
                DestinationFrom(vehicleLevelPos, a_component.FinalDestination),
                RP_StepType.Vehicle, vehicleId));
            // The last leg is planned from the actor's current position (as native does): the real start is
            // supplied when the step is plotted.
            route.Steps.Add(new RP_Step(a_component.ActorId,
                DestinationFrom(actorLevelPos, a_component.FinalDestination),
                RP_StepType.OnFoot, -1));
            a_component.Routes.Add(route);
            return VehicleDriverModule.Component.__f_m_isDriving(ref driverC);
        }

        // ================================================================ VehicleSystem: creation + the two queries

        [Restores(VS, ".cctor")]
        public static void VehicleSystem_Cctor() {
            VehicleSystem.__f_ObstacleTimeUntilUpdatePath() = 3f;
            VehicleSystem.__f_s_previousDistanceTravelled() = new Dictionary<int, int>();
            VehicleSystem.__f_s_previousDriftValue() = new Dictionary<int, int>();
            VehicleSystem.__f_s_gridCellCache() = new List<int>();
            VehicleSystem.__f_s_gridCellActorCache() = new HashSet<int>();
        }

        [Restores(VS, ".ctor")]
        public static void VehicleSystem_Ctor(VehicleSystem self) {
            VehicleSystem.__f_m_obstacles(self) = new Dictionary<int, VehicleSystem.ObstacleInfo>();
            VehicleSystem.__f_m_obstaclesToDeleteScratch(self) = new List<VehicleSystem.ObstacleInfo>();
            VehicleSystem.__f_m_waitForHitOnHostToBegin(self) = new Dictionary<int, VehicleSystem.HitInfo>();
            VehicleSystem.__f_m_activeClientSideHits(self) = new Dictionary<int, int>();
            VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(self) = new HashSet<int>();
            VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(self) = new Dictionary<int, int>();
            // base("Vehicle"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Vehicle";
            self.ProfileMarker = new ProfilerMarker("Vehicle System");
        }

        // Called by SimManager.Init right after the system's instance data is created. This is the only native
        // writer of VehicleSystem.Instance.
        [Restores(VS, "OnCreatedInternal")]
        public static void VehicleSystem_OnCreatedInternal(VehicleSystem self) {
            VehicleSystem.Instance = self;
        }

        // True while the vehicle an actor drives / is / parks is being carried (has a parent actor) in build mode.
        [Restores(VS, "IsVehicleMovingInBuildMode")]
        public static bool VehicleSystem_IsVehicleMovingInBuildMode(VehicleSystem self, int a_actorId) {
            if (VehicleDriverModule.Component.Components.TryGet(a_actorId, out VehicleDriverModule.Component driverC)) {
                if (!VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) return false;
                return Actor.ActorHasParent(driverC.VehicleActorId);
            }
            if (VehicleModule.Component.Components.Has(a_actorId)) return Actor.ActorHasParent(a_actorId);
            if (GarageModule.Component.Components.TryGet(a_actorId, out GarageModule.Component garageC)) {
                if (garageC.VehicleActorId > 0) return Actor.ActorHasParent(garageC.VehicleActorId);
                if (garageC.ReservedVehicleActorId > 0) return Actor.ActorHasParent(garageC.ReservedVehicleActorId);
            }
            return false;
        }

        // Vehicle for an actor that is a vehicle, a garage holding one, or a driver with a reserved one; -1 if none.
        [Restores(VS, "TryGetVehicle")]
        public static int VehicleSystem_TryGetVehicle(int a_targetActor, out VehicleModule.Component a_vehicle) {
            if (VehicleModule.Component.Components.TryGet(a_targetActor, out a_vehicle)) return a_targetActor;
            if (GarageModule.Component.Components.TryGet(a_targetActor, out GarageModule.Component garageC) && garageC.VehicleActorId > 0) {
                a_targetActor = garageC.VehicleActorId;
                if (VehicleModule.Component.Components.TryGet(a_targetActor, out a_vehicle)) return a_targetActor;
            }
            if (VehicleDriverModule.Component.Components.TryGet(a_targetActor, out VehicleDriverModule.Component driverC)) {
                a_targetActor = driverC.ReservedVehicleId;
                if (a_targetActor > 0 && VehicleModule.Component.Components.TryGet(a_targetActor, out a_vehicle)) return a_targetActor;
            }
            a_vehicle = default;
            return -1;
        }

        [Restores("Core.Actors.Actor", "ActorHasParent")]
        public static bool Actor_ActorHasParent(int a_actorId) =>
            Actor.__f_m_parentId(SingletonManager<ActorManager>.Instance.m_actors[a_actorId]) > 0;

        [Restores("Core.Tools.Extensions.Vector2IntExtensions", "Rotate")]
        public static Vector2Int Vector2IntExtensions_Rotate(Vector2Int a_value, int a_angle) {
            float radians = a_angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2Int(Mathf.RoundToInt(a_value.x * cos - a_value.y * sin), Mathf.RoundToInt(a_value.x * sin + a_value.y * cos));
        }

        // ================================================================ Grid: nearest pathable position

        // Cell index of a grid-space position clamped onto the grid (GridHelper code inlined natively).
        static int ClampedIndex(GridManager.Grid a_grid, float a_x, float a_z) {
            float x = Mathf.Clamp(a_x, 0f, a_grid.Width - 1);
            float z = Mathf.Clamp(a_z, 0f, a_grid.Height - 1);
            return (int)z * a_grid.Width + (int)x;
        }

        // Whether an agent of a_pathFilter may stand in a cell: the node must be pathable for the filter, then the
        // optional exclusions (actors in the cell, props, actor types, one specific actor, terrain types) apply.
        // ZonedPropActorType actors never block.
        [Restores(GRID, "CanPath")]
        public static bool Grid_CanPath(GridManager.Grid self, int a_cellIndex, PathFilter a_pathFilter, int a_ignoreActorId,
            TerrainType[] a_ignoreTerrainTypes, bool a_noActorsInCell, bool a_noProps, Type[] ignoreActorTypes) {
            if (!PathGrid.__f_m_nodes(self.PathGrid)[a_cellIndex].IsPathableType(a_pathFilter)) return false;
            HashSet<int> actors = Grid2D<GridCell>.__f_m_cells(self)[a_cellIndex].Actors;
            if (a_noActorsInCell && actors.Count > 0) {
                foreach (int actorId in actors) {
                    if (SingletonManager<ActorManager>.Instance.GetActorType(actorId) is ZonedPropActorType) continue;
                    return false;
                }
            }
            if (a_noProps && actors.Count > 0) {
                foreach (int actorId in actors) {
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                    if (type == null || type is ZonedPropActorType) continue;
                    if (type is PropActorType) return false;
                }
            }
            if (ignoreActorTypes != null && actors.Count > 0) {
                foreach (int actorId in actors) {
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                    if (type is ZonedPropActorType) continue;
                    for (int i = 0; i < ignoreActorTypes.Length; i++) {
                        if (ignoreActorTypes[i].IsAssignableFrom(type.GetType())) return false;
                    }
                }
            }
            if (a_ignoreActorId > 0 && actors.Contains(a_ignoreActorId)) return false;
            if (a_ignoreTerrainTypes != null && a_ignoreTerrainTypes.Length != 0)
                return !a_ignoreTerrainTypes.Contains(Grid2D<GridCell>.__f_m_cells(self)[a_cellIndex].Terrain);
            return true;
        }

        // posOut = pos when its own cell is pathable; otherwise (a_noActorsInCell only) the nearest pathable "safe
        // space" of the actors occupying the cell; otherwise the nearest pathable cell on the rings around it.
        // False (posOut = pos) when the position is off the grid or nothing pathable exists.
        [Restores(GRID, "TryGetNearestPathablePos")]
        public static bool Grid_TryGetNearestPathablePos(GridManager.Grid self, RP_LevelPosition pos, out RP_LevelPosition posOut,
            PathFilter pathFilter, int a_ignoreActorId, TerrainType[] a_ignoreTerrainTypes, bool a_noActorsInCell, int a_sourceActorId,
            bool a_noProps, Type[] a_ignoreActorTypes) {
            Vector3 world = pos.WorldPosition;
            int index = ClampedIndex(self, world.x, world.z);
            if (index < 0 || index >= self.TotalCells) {
                posOut = pos;
                return false;
            }
            if (self.CanPath(index, pathFilter, a_ignoreActorId, a_ignoreTerrainTypes, a_noActorsInCell, a_noProps, a_ignoreActorTypes)) {
                posOut = pos;
                return true;
            }
            PathNode bestNode = null;
            if (a_noActorsInCell) {
                float bestDistSq = float.MaxValue;
                HashSet<int> actors = Grid2D<GridCell>.__f_m_cells(self)[index].Actors;
                if (actors.Count > 0) {
                    foreach (int actorId in actors) {
                        ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                        if (type is ZonedPropActorType) continue;
                        if (!FootprintModule.Component.Components.TryGet(actorId, out FootprintModule.Component footprintC)) continue;
                        if (!RP_PosC.Components.TryGet(actorId, out RP_PosC actorPos)) continue;
                        if (!self.TryGetCellAtWorldPos(RP_PosC.__f_m_levelPosition(ref actorPos).WorldPosition, out GridCell cell)) continue;
                        if (footprintC.Source == null) continue;
                        List<Vector2Int> safeSpaces = footprintC.Source.SafeSpaces;
                        if (safeSpaces == null) continue;
                        // Players (actor ids 1..4) may not use the safe spaces of types flagged this way.
                        if (type.DoNotAllowPlayerInSafeSpace && a_sourceActorId > 0 && a_sourceActorId <= 4) continue;
                        foreach (Vector2Int safeSpace in safeSpaces) {
                            Vector2Int offset = safeSpace;
                            if (footprintC.LocalRotation != 0) offset = offset.Rotate(-footprintC.LocalRotation);
                            Vector2Int coord = new Vector2Int(cell.Coordinates.x + offset.x, cell.Coordinates.y + offset.y);
                            PathNode node = self.PathGrid.GetNode(coord);
                            int cellIndex = ClampedIndex(self, coord.x, coord.y);
                            if (cellIndex < 0 || cellIndex >= self.TotalCells) continue;
                            if (!self.CanPath(cellIndex, pathFilter, a_ignoreActorId, a_ignoreTerrainTypes, false, false, a_ignoreActorTypes)) continue;
                            float distSq = (node.LevelPosition.WorldPosition - world).sqrMagnitude;
                            if (bestDistSq > distSq) {
                                bestNode = node;
                                bestDistSq = distSq;
                            }
                        }
                    }
                    if (bestNode != null) {
                        posOut = bestNode.LevelPosition;
                        return true;
                    }
                }
            }
            if (!self.TryGetNearestSurroundingPathablePosition(index, world, out bestNode, pathFilter, a_ignoreActorId, a_ignoreTerrainTypes,
                    a_noActorsInCell, a_noProps, a_ignoreActorTypes) || bestNode == null) {
                posOut = pos;
                return false;
            }
            posOut = bestNode.LevelPosition;
            return true;
        }

        // Captured locals of TryGetNearestSurroundingPathablePosition (native <>c__DisplayClass55_0, a struct).
        struct TestCellState {
            public PathFilter pathFilter;
            public int a_ignoreActorId;
            public TerrainType[] a_ignoreTerrainTypes;
            public bool a_noActorsInCell;
            public bool a_noProps;
            public Type[] a_ignoreActorTypes;
            public Vector3 a_worldPos;
            public float bestDistSq;
            public PathNode bestNode;
        }

        // Local function <TryGetNearestSurroundingPathablePosition>g__TestCell|55_0.
        static void TestCell(GridManager.Grid self, int a_x, int a_y, ref TestCellState a_state) {
            if (!GridHelper.GetIndexForCoordinates(a_x, a_y, self.Width, self.Height, self.TotalCells, out int index)) return;
            if (!self.CanPath(index, a_state.pathFilter, a_state.a_ignoreActorId, a_state.a_ignoreTerrainTypes, a_state.a_noActorsInCell,
                    a_state.a_noProps, a_state.a_ignoreActorTypes)) return;
            PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[index];
            float distSq = (node.LevelPosition.WorldPosition - a_state.a_worldPos).sqrMagnitude;
            if (a_state.bestDistSq > distSq) {
                a_state.bestNode = node;
                a_state.bestDistSq = distSq;
            }
        }

        // Searches square rings of growing radius around the cell; the nearest pathable node of the first ring that
        // has one wins (ring 1 only when nothing on ring 2 could be closer).
        [Restores(GRID, "TryGetNearestSurroundingPathablePosition")]
        public static bool Grid_TryGetNearestSurroundingPathablePosition(GridManager.Grid self, int a_index, Vector3 a_worldPos, out PathNode a_bestNode,
            PathFilter pathFilter, int a_ignoreActorId, TerrainType[] a_ignoreTerrainTypes, bool a_noActorsInCell, bool a_noProps, Type[] a_ignoreActorTypes) {
            TestCellState state = default;
            state.pathFilter = pathFilter;
            state.a_ignoreActorId = a_ignoreActorId;
            state.a_ignoreTerrainTypes = a_ignoreTerrainTypes;
            state.a_noActorsInCell = a_noActorsInCell;
            state.a_noProps = a_noProps;
            state.a_ignoreActorTypes = a_ignoreActorTypes;
            state.a_worldPos = a_worldPos;
            // GridHelper.GetCoordinatesAtIndex, inlined natively.
            if (a_index < 0 || a_index >= self.TotalCells) {
                a_bestNode = null;
                return false;
            }
            int y = Mathf.FloorToInt((float)a_index / self.Width);
            int x = a_index - y * self.Width;
            state.bestNode = null;
            state.bestDistSq = float.MaxValue;
            int maxRadius = Mathf.Max(self.Width, self.Height);
            for (int radius = 1; radius < maxRadius; radius++) {
                int minX = x - radius, maxX = x + radius;
                int minY = y - radius, maxY = y + radius;
                for (int cx = minX; cx <= maxX; cx++) {
                    TestCell(self, cx, minY, ref state);
                    TestCell(self, cx, maxY, ref state);
                }
                for (int cy = minY + 1; cy < maxY; cy++) {
                    TestCell(self, minX, cy, ref state);
                    TestCell(self, maxX, cy, ref state);
                }
                if (state.bestNode != null) {
                    float reach = radius + 0.5f;
                    if (radius > 1 || reach * reach >= state.bestDistSq) {
                        a_bestNode = state.bestNode;
                        return true;
                    }
                }
            }
            a_bestNode = state.bestNode;
            return state.bestNode != null;
        }

        // World-position variant: no exclusions, brute-force nearest pathable node over the whole grid. The result
        // is the node's cell corner (node position minus the half cell extent). False only when off the grid.
        [Restores(GRID, "TryGetNearestPathablePos")]
        public static bool Grid_TryGetNearestPathablePosWorld(GridManager.Grid self, Vector3 worldPos, out Vector3 posOut, PathFilter pathFilter) {
            posOut = worldPos;
            // GridHelper.GetIndexAtWorldPos, inlined natively.
            if (0f > worldPos.x || worldPos.x >= self.Width || 0f > worldPos.z || worldPos.z >= self.Height) return false;
            int index = (int)worldPos.z * self.Width + (int)worldPos.x;
            if (index < 0 || index >= self.TotalCells) return false;
            PathNode[] nodes = PathGrid.__f_m_nodes(self.PathGrid);
            if (nodes[index].IsPathableType(pathFilter)) return true;
            float bestDistSq = float.MaxValue;
            PathNode bestNode = null;
            for (int i = 0; i < Grid2D<GridCell>.__f_m_cells(self).Length; i++) {
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[i];
                if (!node.IsPathableType(pathFilter)) continue; // inlined natively
                float distSq = (node.LevelPosition.WorldPosition - worldPos).sqrMagnitude;
                if (bestDistSq > distSq) {
                    bestNode = node;
                    bestDistSq = distSq;
                }
            }
            if (bestNode == null) return true; // native: reports success with the unchanged position
            Vector3 nodePos = bestNode.LevelPosition.WorldPosition;
            nodePos.x -= GridCell.s_cellAABBHalfExtentV3.x;
            nodePos.z -= GridCell.s_cellAABBHalfExtentV3.z;
            posOut = nodePos;
            return true;
        }
    }
}
