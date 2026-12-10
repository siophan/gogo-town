using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Common;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine;
using RT_CellInfo = Core.Grids.Grid2D<Core.Grids.GridCell>.CellUpdateInfo;
using RT_CellMode = Core.Grids.Grid2D<Core.Grids.GridCell>.UpdateCellMode;
using RT_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using RT_PathStatus = Core.Grids.Pathing.PathFindingManager.PathStatus;
using RT_RC = Core.Sim.Systems.RoutingSystem.Component;
using RT_Route = Core.Sim.Systems.RoutingSystem.Component.Route;
using RT_RouteState = Core.Sim.Systems.RoutingSystem.Component.Route.PathFindState;
using RT_Status = Core.Sim.Systems.RoutingSystem.Component.ERouteStatus;
using RT_Step = Core.Sim.Systems.RoutingSystem.Component.Step;
using RT_StepType = Core.Sim.Systems.RoutingSystem.Component.Step.EStepType;

namespace GGT.Recovery.States {
    // RoutingSystem: the per-route state machine below the tick shell (the shell, RoutingSystem.TickInternal, lives in
    // RestoredMovePathing.cs: it calls ProcessRoute for every component whose Status != None and commits the
    // component once when ProcessRoute reports a change).
    //
    //   Status Init            -> PlanRoute          (RestoredRoutingPlan.cs) builds Routes / Steps
    //   Status Pathfinding     -> UpdatePathFinding  every Route.UpdatePath (async A* per step); when no route is still
    //                                                searching: BeginTravel = cheapest non-failed route, CurrentStep -1,
    //                                                NextStep
    //   Status Travelling      -> TickRoute          watches the mover's PathingComponent (MoveSystem.PathActor walks
    //                                                the path); IsMoveInProgress false -> WaypointReached
    //   Status WaypointReached -> NextStep           hands the next step's path to the PathingComponent of the mover
    //                                                (the actor, or the vehicle for a Vehicle step) -> Travelling;
    //                                                no step left -> Complete
    //   Status Complete/Failed -> nothing (the component stays in the collection, the caller resets it)
    //
    // Everything runs on the SimThread; `a_component` is the tick shell's local copy all the way down.
    public static class RestoredRouting {
        const string RS = "Core.Sim.Systems.RoutingSystem";
        const string DA = "Core.Actors.DisabledActors";
        const string ASC = "Core.Actors.Schedules.ActorSchedule/Component";

        // ================================================================ RoutingSystem: route state machine

        [Restores(RS, "IsComplete")]
        public static bool RoutingSystem_IsComplete(RT_RC a_component) =>
            a_component.Status == RT_Status.Complete || a_component.Status == RT_Status.Failed;

        [Restores(RS, "ProcessRoute")]
        public static void RoutingSystem_ProcessRoute(RoutingSystem self, ref RT_RC a_component, out bool a_changed) {
            a_changed = false;
            switch (a_component.Status) {
                case RT_Status.Init:
                    self.PlanRoute(ref a_component);
                    a_changed = true;
                    break;
                case RT_Status.Pathfinding:
                    self.UpdatePathFinding(ref a_component);
                    a_changed = true;
                    break;
                case RT_Status.Travelling:
                    if (self.TickRoute(ref a_component)) a_changed = true;
                    break;
                case RT_Status.WaypointReached:
                    self.NextStep(ref a_component);
                    a_changed = true;
                    break;
                case RT_Status.Complete:
                case RT_Status.Failed:
                    break;
                default: // None (the tick shell never passes it) or an unknown value
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        // One tick of a route that is being walked. True when the component changed (the shell then commits it).
        [Restores(RS, "TickRoute")]
        public static bool RoutingSystem_TickRoute(RoutingSystem self, ref RT_RC a_component) {
            int moverId = a_component.ActorId;
            RT_Step step = a_component.ActiveStep;
            if (step == null) {
                a_component.Status = RT_Status.Failed;
                return true;
            }
            if (step.StepType == RT_StepType.Vehicle) moverId = step.TargetActorId;
            PathingComponent pathingC = PathingComponent.Components.Get(moverId);
            int actorId = a_component.ActorId;
            if (step.StepType != RT_StepType.Vehicle) {
                // any step that is not driven: an actor that is still at the wheel gets out first
                if (VehicleDriverModule.Component.Components.TryGet(actorId, out VehicleDriverModule.Component driverC)
                    && VehicleDriverModule.Component.__f_m_isDriving(ref driverC))
                    VehicleSystem.DetachDriver(actorId, false, false, true);
            } else {
                // driven step: take the wheel of the reserved vehicle when nobody drives it yet
                int vehicleId = VehicleSystem.TryGetVehicle(moverId, out VehicleModule.Component _);
                if (vehicleId > 0 && VehicleModule.Component.Components.TryGet(vehicleId, out VehicleModule.Component vehicleC)
                    && vehicleC.DriverActorId <= 0 && vehicleC.ReservedById == actorId)
                    VehicleSystem.AttachDriver(vehicleId, actorId);
            }
            if (!pathingC.IsMoveInProgress) {
                a_component.Status = RT_Status.WaypointReached;
                a_component.BlockedByObstacleCount = 0;
                return true;
            }
            List<RT_LevelPosition> path = pathingC.Path;
            if (path == null || path.Count == 0) {
                a_component.Status = RT_Status.Failed;
                return true;
            }
            if (step.StepType == RT_StepType.ToVehicle_Garage) {
                // walking to a vehicle parked in a garage: give up when the garage stops processing actions
                int vehicleId = VehicleSystem.TryGetVehicle(moverId, out VehicleModule.Component _);
                if (vehicleId > 0 && VehicleModule.Component.Components.TryGet(vehicleId, out VehicleModule.Component vehicleC)
                    && vehicleC.GarageId > 0) {
                    int garageRootId = Actor.GetRootActor(vehicleC.GarageId);
                    if (!DisabledActors.CanProcessActions(garageRootId, false)) {
                        a_component.Status = RT_Status.Failed;
                        return true;
                    }
                }
            }
            if (pathingC.LastResultStatus == RT_PathStatus.FAIL || pathingC.LastResultStatus == RT_PathStatus.PARTIAL) {
                RT_LevelPosition last = path[path.Count - 1];
                PathNode lastNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref last);
                if (RoutingSystem.UpdateCheckPathingFailed(a_component.ActorId, ref a_component, pathingC.LastResultStatus, lastNode,
                        ref pathingC.From, ref pathingC.To, step.StepType)) {
                    a_component.Status = RT_Status.Failed;
                    return true;
                }
            }
            if (pathingC.TimeStalled >= RoutingSystem.__f_MinWaitingForRepathTime()) {
                // stalled for too long: plan the whole route again
                pathingC.TimeStalled = 0f;
                PathingComponent.Components.Commit(pathingC, true);
                a_component.BlockedByObstacleCount++;
                a_component.Status = RT_Status.Init;
                return true;
            }
            if (step.StepType != RT_StepType.ToVehicle) return false;
            // walking to a vehicle: within one unit of the path end counts as arrived
            if (!PositionModule.Component.Components.TryGet(a_component.ActorId, out PositionModule.Component posC)) return false;
            Vector3 pathEnd = pathingC.Path[pathingC.Path.Count - 1].WorldPosition;
            Vector3 actorPos = PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;
            if ((pathEnd - actorPos).sqrMagnitude < 1f) {
                a_component.Status = RT_Status.WaypointReached;
                a_component.BlockedByObstacleCount = 0;
                return true;
            }
            return false;
        }

        // How far (in cells, per axis) a partial path may end from its goal and still be accepted: the agent type's
        // override of the default (0), raised by the largest override among the actor's schedules.
        [Restores(RS, "GetPartialPathMaxDistance")]
        public static int RoutingSystem_GetPartialPathMaxDistance(int a_actorId) {
            int result = RoutingSystem.PartialPathMaxDistanceDefault;
            if (SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is AgentActorType agentType) {
                // OverrideValue<int>.GetOrElse(result), inlined natively
                if (agentType.PartialPathMaxDistance.Override) result = OverrideValue<int>.__f_m_value(ref agentType.PartialPathMaxDistance);
            }
            if (ActorSchedule.Component.Components.TryGet(a_actorId, out ActorSchedule.Component scheduleC)) {
                // ActorSchedule.Component.UniqueSchedules (lazy: RefreshUniqueSchedules on the local copy), inlined natively
                if (UniqueSchedulesOf(ref scheduleC) != null) {
                    foreach (ActorSchedule schedule in UniqueSchedulesOf(ref scheduleC)) {
                        if (!schedule.PartialPathMaxDistance.Override) continue;
                        int value = OverrideValue<int>.__f_m_value(ref schedule.PartialPathMaxDistance);
                        if (value > result) result = value;
                    }
                }
            }
            return result;
        }

        static HashSet<ActorSchedule> UniqueSchedulesOf(ref ActorSchedule.Component a_scheduleC) {
            if (ActorSchedule.Component.__f_m_uniqueSchedules(ref a_scheduleC) == null) a_scheduleC.RefreshUniqueSchedules();
            return ActorSchedule.Component.__f_m_uniqueSchedules(ref a_scheduleC);
        }

        // True when the path the mover got is not good enough (failed, or partial and ending too far from the goal).
        // Also maintains LastPathToVehicleFailed for ToVehicle steps.
        [Restores(RS, "UpdateCheckPathingFailed")]
        public static bool RoutingSystem_UpdateCheckPathingFailed(int a_actorId, ref RT_RC a_component, RT_PathStatus a_pathStatus, PathNode a_lastPathNode,
            ref RT_LevelPosition a_from, ref RT_LevelPosition a_to, RT_StepType a_stepType) {
            if (a_stepType == RT_StepType.ToVehicle) a_component.LastPathToVehicleFailed = false;
            if (a_pathStatus == RT_PathStatus.PARTIAL) {
                if (a_stepType == RT_StepType.Vehicle) return false;
                int maxDistance = RoutingSystem.GetPartialPathMaxDistance(a_actorId);
                if (a_lastPathNode == null || maxDistance <= 0) return true;
                RT_LevelPosition to = a_to;
                PathNode toNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref to);
                if (toNode == null) return true;
                if (toNode.Grid != a_lastPathNode.Grid) return true;
                int dx = Mathf.Abs(toNode.GridCoord.x - a_lastPathNode.GridCoord.x);
                int dy = Mathf.Abs(toNode.GridCoord.y - a_lastPathNode.GridCoord.y);
                if (dx <= maxDistance && dy <= maxDistance) return false;
            } else if (a_pathStatus != RT_PathStatus.FAIL) {
                return false;
            }
            if (a_stepType == RT_StepType.ToVehicle) a_component.LastPathToVehicleFailed = true;
            return true;
        }

        // Status Pathfinding: advance every candidate route's path search; once none is searching, start travelling.
        [Restores(RS, "UpdatePathFinding")]
        public static void RoutingSystem_UpdatePathFinding(RoutingSystem self, ref RT_RC a_component) {
            foreach (RT_Route route in a_component.Routes) route.UpdatePath(ref a_component);
            if (!self.HasFinishedPathing(ref a_component)) return;
            RoutingSystem_BeginTravel(self, ref a_component); // inlined in native
        }

        // True when every route's path search has ended (SUCCESS or FAIL).
        [Restores(RS, "HasFinishedPathing")]
        public static bool RoutingSystem_HasFinishedPathing(RoutingSystem self, ref RT_RC a_component) {
            foreach (RT_Route route in a_component.Routes) {
                RT_RouteState state = RT_Route.__f_m_pathfindingState(route);
                if (state != RT_RouteState.SUCCESS && state != RT_RouteState.FAIL) return false;
            }
            return true;
        }

        [Restores(RS, "BeginTravel")]
        public static void RoutingSystem_BeginTravel(RoutingSystem self, ref RT_RC a_component) {
            int best = RoutingSystem_GetBestPath(self, ref a_component); // inlined in native
            a_component.CurrentRoute = best;
            if (best == -1) {
                a_component.Status = RT_Status.Failed;
                return;
            }
            a_component.CurrentStep = -1;
            self.NextStep(ref a_component);
        }

        // Index of the cheapest route that did not fail, -1 when there is none.
        [Restores(RS, "GetBestPath")]
        public static int RoutingSystem_GetBestPath(RoutingSystem self, ref RT_RC a_component) {
            int best = -1;
            float bestCost = int.MaxValue;
            for (int i = 0; i < a_component.Routes.Count; i++) {
                // Route.HasFailed, inlined natively
                if (RT_Route.__f_m_pathfindingState(a_component.Routes[i]) == RT_RouteState.FAIL) continue;
                float cost = a_component.Routes[i].GetCost(a_component.ActorId);
                if (bestCost > cost) {
                    best = i;
                    bestCost = cost;
                }
            }
            return best;
        }

        // Starts the next step of the current route: its destination and finished path go into the mover's
        // PathingComponent (the vehicle for a Vehicle step) and MoveSystem.NextStep aims the motor at the first leg.
        [Restores(RS, "NextStep")]
        public static void RoutingSystem_NextStep(RoutingSystem self, ref RT_RC a_component) {
            a_component.CurrentStep++;
            if (a_component.CurrentStep >= a_component.Routes[a_component.CurrentRoute].Steps.Count) {
                a_component.Status = RT_Status.Complete;
                return;
            }
            RT_Step step = a_component.Routes[a_component.CurrentRoute].Steps[a_component.CurrentStep];
            PathFindingManager.PathResult result = step.Result;
            int moverId = step.StepType == RT_StepType.Vehicle ? step.TargetActorId : a_component.ActorId;
            PathingComponent pathingC = PathingComponent.Components.Get(moverId);
            pathingC.SetNewDestination(step.Destination);
            pathingC.Path = step.Path; // the list itself is shared with the step
            pathingC.StepIndex = -1;
            pathingC.LastResultStatus = result.Status;
            PathingComponent.Components.Commit(pathingC, true);
            MoveSystem.NextStep(pathingC.ActorId);
            a_component.Status = RT_Status.Travelling;
        }

        // ================================================================ RoutingSystem: path graph changed

        // Called from GridManager's dirty-cell update after the path graph was rebuilt: every active route whose
        // remaining path crosses a fully updated cell is terminated and routed again to its final destination.
        [Restores(RS, "ValidateDirtyRoutePaths")]
        public static void RoutingSystem_ValidateDirtyRoutePaths() {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                RT_RC.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (!RT_RC.Components.TryGet(actorId, out RT_RC routeC)) continue;
                    if (!PathingComponent.Components.TryGet(actorId, out PathingComponent pathingC)) continue;
                    if (VehicleSystem.Instance.IsVehicleMovingInBuildMode(actorId)) continue;
                    if (RoutingSystem.ValidateDirtyRoutePath(ref pathingC, ref routeC)) routeC.Commit(true);
                }
            }
        }

        // True when a node of the route's remaining path (current step onwards, and every later route) lies on a
        // cell that is queued for a FULL_UPDATE in its grid.
        [Restores(RS, "IsDirtyRoute")]
        public static bool RoutingSystem_IsDirtyRoute(ref RT_RC a_routeC) {
            if (a_routeC.Routes == null || a_routeC.CurrentRoute < 0 || a_routeC.CurrentStep < 0) return false;
            for (int r = a_routeC.CurrentRoute; r < a_routeC.Routes.Count; r++) {
                RT_Route route = a_routeC.Routes[r];
                int s = r == a_routeC.CurrentRoute ? a_routeC.CurrentStep : 0;
                if (route.Steps == null) continue;
                for (; s < route.Steps.Count; s++) {
                    List<PathNode> nodes = route.Steps[s].Result.Path;
                    if (nodes == null) continue;
                    foreach (PathNode node in nodes) {
                        GridManager.Grid grid = node.Grid.Grid;
                        if (grid == null) continue;
                        if (!grid.IsDirty()) continue;
                        HashSet<RT_CellInfo> dirtyCells = grid.DirtyCells;
                        if (!GridHelper.GetIndexForCoordinates(grid, node.GridCoord, out int cellIndex)) continue;
                        foreach (RT_CellInfo info in dirtyCells) {
                            if (info.Index == cellIndex && info.UpdateMode == RT_CellMode.FULL_UPDATE) return true;
                        }
                    }
                }
            }
            return false;
        }

        // Re-routes one active route when its path is dirty. True when a_routeC was replaced by the restarted route.
        [Restores(RS, "ValidateDirtyRoutePath")]
        public static bool RoutingSystem_ValidateDirtyRoutePath(ref PathingComponent a_pathingC, ref RT_RC a_routeC) {
            if (a_routeC.Status == RT_Status.None || a_routeC.Status == RT_Status.Complete || a_routeC.Status == RT_Status.Failed) return false;
            if (!RoutingSystem.IsDirtyRoute(ref a_routeC)) return false;
            RT_RC.Terminate(ref a_routeC);
            a_routeC.Commit(true);
            RT_RC.RouteTo(a_pathingC.ActorId, a_routeC.FinalDestination);
            a_routeC = RT_RC.Components.Get(a_routeC.ActorId);
            return true;
        }

        // ================================================================ leaves: DisabledActors

        [Restores(DA, ".cctor")]
        public static void DisabledActors_Cctor() {
            DisabledActors.__f_s_canProcessActionsMarker() = new ProfilerMarker("DisabledActors.CanProcessActions");
        }

        [Restores(DA, "CanProcessActions")]
        public static bool DisabledActors_CanProcessActions(int a_actorId, bool a_trueIfNoActions) {
            using (DisabledActors.__f_s_canProcessActionsMarker().Auto()) {
                if (!DisabledActors.IsVisualModuleActive(a_actorId)) return false;
                return DisabledActors.IsActionsModuleActive(a_actorId, a_trueIfNoActions);
            }
        }

        // True unless the actor's visual is hidden (actors without a VisualModule count as active).
        [Restores(DA, "IsVisualModuleActive")]
        public static bool DisabledActors_IsVisualModuleActive(int a_actorId) {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out VisualModule.Component visualC)) return true;
            if (VisualModule.Component.__f_ShouldHide(ref visualC)) return false;
            return !VisualModule.Component.__f_ShouldHideSelf(ref visualC);
        }

        [Restores(DA, "IsActionsModuleActive")]
        public static bool DisabledActors_IsActionsModuleActive(int a_actorId, bool a_trueIfNoActions) {
            if (GhostingModule.Component.Components.Has(a_actorId)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return false;
            if (ActorComponent.Components.TryGet(a_actorId, out ActorComponent actorC) && !actorC.HasActions) return a_trueIfNoActions;
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            // approx: native has no null test here (GetOrCreateMPData always yields the data object). In this export
            // RuntimeDataManager.GetOrCreateMPData is still a placeholder that returns null, and with it nothing can
            // have been added to m_disabledActions (DisabledActors.SetActions is a placeholder too), so a missing data
            // object is read as "no actor has its actions disabled".
            if (info == null) return true;
            return !ActorInfoRuntimeData.__f_m_disabledActions(info).Contains(a_actorId);
        }

        // ================================================================ leaves: ActorSchedule.Component

        // Rebuilds the set of schedules the actor can currently draw from: its own schedule (unless only injected
        // ones may be used) plus every injected and timed schedule.
        [Restores(ASC, "RefreshUniqueSchedules")]
        public static void ActorSchedule_Component_RefreshUniqueSchedules(ref ActorSchedule.Component self) {
            if (ActorSchedule.Component.__f_m_uniqueSchedules(ref self) == null)
                ActorSchedule.Component.__f_m_uniqueSchedules(ref self) = new HashSet<ActorSchedule>();
            else
                ActorSchedule.Component.__f_m_uniqueSchedules(ref self).Clear();
            HashSet<ActorSchedule> unique = ActorSchedule.Component.__f_m_uniqueSchedules(ref self);
            if (!self.OnlyUseInjectedSchedules) unique.Add(self.Source);
            if (self.InjectedSchedules != null) {
                foreach (KeyValuePair<ActorSchedule, int> entry in self.InjectedSchedules) unique.Add(entry.Key);
            }
            if (self.TimedSchedules != null) {
                foreach (KeyValuePair<ActorSchedule, int> entry in self.TimedSchedules) unique.Add(entry.Key);
            }
            ActorSchedule.Component.__f_m_generatedPartialMaxPath(ref self) = false;
        }
    }
}
