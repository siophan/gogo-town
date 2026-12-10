using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using RC_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using RC_MC = Core.Actors.Modules.MoveableModule.Component;
using RC_PathResult = Core.Grids.Pathing.PathFindingManager.PathResult;
using RC_PathStatus = Core.Grids.Pathing.PathFindingManager.PathStatus;
using RC_PosC = Core.Actors.Modules.PositionModule.Component;
using RC_RC = Core.Sim.Systems.RoutingSystem.Component;
using RC_ResultInfo = Core.Sim.Systems.RoutingSystem.Component.Step.PathResultInfo;
using RC_Route = Core.Sim.Systems.RoutingSystem.Component.Route;
using RC_RouteState = Core.Sim.Systems.RoutingSystem.Component.Route.PathFindState;
using RC_Status = Core.Sim.Systems.RoutingSystem.Component.ERouteStatus;
using RC_Step = Core.Sim.Systems.RoutingSystem.Component.Step;
using RC_StepType = Core.Sim.Systems.RoutingSystem.Component.Step.EStepType;

namespace GGT.Recovery.States {
    // RoutingSystem.Component (the per-actor route request), its Route / Step objects, PathDestination, and the
    // logic element that issues route requests for NPCs (LogicElement_MoveTo).
    //
    //   RoutingSystem.Component.RouteTo(actor, destination)      any thread (LogicElement_MoveTo: main thread)
    //     checks the actor has PathingComponent + MoveableModule.Component + RoutingSystem.Component, then
    //     Begin(destination): FinalDestination = destination, Status = Init, CurrentRoute = CurrentStep = 0; commit.
    //     Routes is NOT touched here: RoutingSystem.PlanRoute (RestoredRoutingPlan.cs) rebuilds it on the next tick.
    //   Route.UpdatePath(ref component)                           SimThread, from RoutingSystem.UpdatePathFinding
    //     INIT                          new result queue (first time), new result handle, step index 0 -> GENERATE
    //     GENERATE_STEP_PATH            start of step i = step 0: its own Destination.StartPosition, later steps: the
    //                                   last point of the previous step's Path, Vehicle steps: the vehicle's position;
    //                                   Step.Plot (inlined natively) snaps the start to the nearest pathable cell and
    //                                   queues the A* request -> WAITING
    //     WAITING_FOR_STEP_PATH_RESULTS drains the result queue: stale handles are dropped, a FAIL result -> FAIL,
    //                                   otherwise Step.Initialise turns the node list into Step.Path and
    //                                   RoutingSystem.UpdateCheckPathingFailed decides FAIL / next step
    //                                   (GENERATE_STEP_PATH) / SUCCESS after the last step
    //   The A* result arrives through the delegate given to PathFindingManager.AsyncCalculatePath: on the caller's
    //   thread for the trivial cases, otherwise on the path-finding ThreadPool worker. The delegate only enqueues a
    //   PathResultInfo (result + handle) into the route's ConcurrentQueue.
    //
    // approx (whole file): where native reads a component collection through the module-level static getter
    // (PositionModule.Components, MoveableModule.Components) the component's own static `Components` field is used:
    // the getters return that same object.
    public static class RestoredRoutingComponent {
        const string RC = "Core.Sim.Systems.RoutingSystem/Component";
        const string ROUTE = "Core.Sim.Systems.RoutingSystem/Component/Route";
        const string STEP = "Core.Sim.Systems.RoutingSystem/Component/Step";
        const string INFO = "Core.Sim.Systems.RoutingSystem/Component/Step/PathResultInfo";
        const string PD = "Core.Grids.Pathing.PathDestination";
        const string MT = "Core.GameLogic.Logic.Elements.LogicElement_MoveTo";
        const string MTSD = "Core.GameLogic.Logic.Elements.LogicElement_MoveTo/LogicStateData";

        // ================================================================ RoutingSystem.Component: plumbing

        [Restores(RC, ".cctor")]
        public static void Component_Cctor() {
            var collection = new ComponentCollection<RC_RC>();
            collection.SerializedComponentId = (Core.Networking.SerializedComponentId)(-1);
            RC_RC.Components = collection;
        }

        [Restores(RC, "get_SystemType")]
        public static Type Component_get_SystemType(ref RC_RC self) => typeof(RC_RC);

        [Restores(RC, "TryGet")]
        public static bool Component_TryGet(ref RC_RC self, int a_actorId) => RC_RC.Components.TryGet(a_actorId, out self);

        [Restores(RC, "Remove")]
        public static void Component_Remove(ref RC_RC self, int a_actorId) => RC_RC.Components.Remove(a_actorId);

        [Restores(RC, "Add")]
        public static void Component_Add(ref RC_RC self, int a_actorId, bool a_replaceIfExists) =>
            RC_RC.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(RC, "Commit")]
        public static void Component_Commit(ref RC_RC self, bool a_triggerChangeEvent) =>
            RC_RC.Components.Commit(self, a_triggerChangeEvent);

        [Restores(RC, "TryGetInChildren")]
        public static bool Component_TryGetInChildren(ref RC_RC self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = RC_RC.Components.TryGetInChildren(a_parentId, out RC_RC child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(RC, "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Component_GetComponentsCopy(ref RC_RC self) =>
            ComponentCollection<RC_RC>.GetComponentsCopy(RC_RC.Components);

        [Restores(RC, "WriteComponents")]
        public static void Component_WriteComponents(ref RC_RC self, Serializer a_serializer, int a_version) =>
            ComponentCollection<RC_RC>.WriteComponents(RC_RC.Components, a_serializer, a_version);

        [Restores(RC, "SetComponents")]
        public static void Component_SetComponents(ref RC_RC self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<RC_RC>.SetComponents(RC_RC.Components, a_components);

        [Restores(RC, "ClearComponents")]
        public static void Component_ClearComponents(ref RC_RC self) => RC_RC.Components.ClearComponents();

        [Restores(RC, "Dispose")]
        public static void Component_Dispose(ref RC_RC self) => self.Commit(true);

        [Restores(RC, "Serialize")]
        public static void Component_Serialize(ref RC_RC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Saved: the destination and the status. Routes / CurrentRoute / CurrentStep are not saved, so a route that
        // was being planned or travelled when the game was saved restarts from Init after loading.
        // approx: native has AddChildSerialize<PathDestination> and AddEnum<ERouteStatus> inlined; the Serializer
        // methods are called instead (same stream layout: child struct, then the status as an encoded int, both
        // added in version 14, status default Init).
        [Restores(RC, "SerializeChild")]
        public static void Component_SerializeChild(ref RC_RC self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(14, ref self.FinalDestination);
            a_serializer.AddEnum(14, ref self.Status, RC_Status.Init);
            if (!Serializer.__f_m_isReading(a_serializer)) return;
            if (self.Status == RC_Status.Pathfinding || self.Status == RC_Status.Travelling || self.Status == RC_Status.WaypointReached) {
                self.Status = RC_Status.Init;
            }
        }

        [Restores(RC, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref RC_RC self) { }

        // ================================================================ RoutingSystem.Component: route request

        // The step the actor is currently travelling: Routes[CurrentRoute].Steps[CurrentStep], null when either
        // index is out of range (CurrentStep is -1 between BeginTravel and the first NextStep).
        [Restores(RC, "get_ActiveStep")]
        public static RC_Step Component_get_ActiveStep(ref RC_RC self) {
            if (self.Routes == null) return null;
            if (self.CurrentRoute < 0 || self.CurrentRoute >= self.Routes.Count) return null;
            RC_Route route = self.Routes[self.CurrentRoute];
            if (route.Steps == null) return null;
            if (self.CurrentStep < 0 || self.CurrentStep >= route.Steps.Count) return null;
            return route.Steps[self.CurrentStep];
        }

        [Restores(RC, "get_InProgress")]
        public static bool Component_get_InProgress(ref RC_RC self) =>
            self.Status != RC_Status.None && self.Status != RC_Status.Complete && self.Status != RC_Status.Failed;

        [Restores(RC, "Begin")]
        public static void Component_Begin(ref RC_RC self, PathDestination a_destination) {
            self.Status = RC_Status.Init;
            self.FinalDestination = a_destination;
            self.CurrentRoute = 0;
            self.CurrentStep = 0;
        }

        // Starts a route request for a_actor. Only the routing component is written (PathingComponent and
        // MoveableModule.Component are checked for existence, their values are not used): RoutingSystem picks the
        // request up on its next tick through Status == Init.
        [Restores(RC, "RouteTo")]
        public static void Component_RouteTo(int a_actor, PathDestination a_destination) {
            if (!PathingComponent.Components.TryGet(a_actor, out PathingComponent _)) {
                throw new Exception(string.Format("Routing requires PathingComponent, unable to find on {0}", a_actor));
            }
            if (!RC_MC.Components.TryGet(a_actor, out RC_MC _)) {
                throw new Exception(string.Format("Routing requires MoveableModule.Component, unable to find on {0}", a_actor));
            }
            if (!RC_RC.Components.TryGet(a_actor, out RC_RC routeC)) {
                throw new Exception(string.Format("Routing requires RoutingComponent, unable to find on {0}", a_actor));
            }
            routeC.Begin(a_destination); // inlined in native
            RC_RC.Components.Commit(routeC, true);
        }

        // Cancels the route: stops the actor's current move (PathingComponent of the routed actor itself, committed
        // here) and resets a_routeC, which the caller commits. Routes is cleared in place (the list is shared by
        // every copy of the component).
        [Restores(RC, "Terminate")]
        public static void Component_Terminate(ref RC_RC a_routeC) {
            PathingComponent pathingC = PathingComponent.Components.Get(a_routeC.ActorId);
            pathingC.IsMoveInProgress = false;
            if (pathingC.Path != null) pathingC.Path.Clear();
            PathingComponent.Components.Commit(pathingC, true);
            a_routeC.Status = RC_Status.None;
            a_routeC.CurrentRoute = 0;
            a_routeC.CurrentStep = 0;
            if (a_routeC.Routes != null) a_routeC.Routes.Clear();
        }

        [Restores(RC, "Terminate")]
        public static void Component_TerminateActor(int a_actor) {
            if (!RC_RC.Components.TryGet(a_actor, out RC_RC routeC)) return;
            RC_RC.Terminate(ref routeC);
            RC_RC.Components.Commit(routeC, true);
        }

        // ================================================================ RoutingSystem.Component.Route

        // Native .ctor is empty: Steps is assigned by RoutingSystem.Plan*Route, the result queue by UpdatePath (INIT).
        [Restores(ROUTE, ".ctor")]
        public static void Route_Ctor(RC_Route self) { }

        [Restores(ROUTE, "get_IsPathComplete")]
        public static bool Route_get_IsPathComplete(RC_Route self) {
            RC_RouteState state = RC_Route.__f_m_pathfindingState(self);
            return state == RC_RouteState.SUCCESS || state == RC_RouteState.FAIL;
        }

        [Restores(ROUTE, "get_HasFailed")]
        public static bool Route_get_HasFailed(RC_Route self) => RC_Route.__f_m_pathfindingState(self) == RC_RouteState.FAIL;

        // Route cost used by RoutingSystem.GetBestPath (lowest wins): walking steps cost their point count, a drive
        // costs a flat 2, a drive of 5 points or fewer costs 1000 (not worth taking the vehicle); the walk to the
        // vehicle (ToVehicle / ToVehicle_Garage) is free. a_actorId is unused.
        [Restores(ROUTE, "GetCost")]
        public static int Route_GetCost(RC_Route self, int a_actorId) {
            int cost = 0;
            foreach (RC_Step step in self.Steps) {
                if (step.StepType == RC_StepType.ToVehicle || step.StepType == RC_StepType.ToVehicle_Garage) continue;
                if (step.StepType == RC_StepType.Vehicle && step.Path.Count <= 5) {
                    cost += 1000;
                    continue;
                }
                if (step.Path.Count < 2) continue;
                if (step.StepType == RC_StepType.Vehicle) cost += 2;
                else cost += step.Path.Count;
            }
            return cost;
        }

        // One path-finding tick of this route (see the state table in the class comment). Steps are searched one at
        // a time, in order; nothing here writes a_component except through RoutingSystem.UpdateCheckPathingFailed.
        [Restores(ROUTE, "UpdatePath")]
        public static void Route_UpdatePath(RC_Route self, ref RC_RC a_component) {
            switch (RC_Route.__f_m_pathfindingState(self)) {
                case RC_RouteState.INIT: {
                    if (RC_Route.__f_m_pathingResults(self) == null) {
                        RC_Route.__f_m_pathingResults(self) = new ConcurrentQueue<RC_ResultInfo>();
                    }
                    // a new handle per search: results of an earlier search of this route are recognised and dropped
                    RC_Route.__f_m_pathResultHandle(self) = RC_Route.__f_s_pathResultHandleCounter()++;
                    RC_Route.__f_m_activePathGenStepIndex(self) = 0;
                    RC_Route.__f_m_pathfindingState(self) = RC_RouteState.GENERATE_STEP_PATH;
                    return;
                }
                case RC_RouteState.GENERATE_STEP_PATH: {
                    int index = RC_Route.__f_m_activePathGenStepIndex(self);
                    RC_Step step = self.Steps[index];
                    RC_LevelPosition start;
                    if (step.StepType == RC_StepType.Vehicle) {
                        RC_PosC vehiclePosC = RC_PosC.Components.Get(step.TargetActorId);
                        start = RC_PosC.__f_m_levelPosition(ref vehiclePosC);
                    } else if (index > 0) {
                        List<RC_LevelPosition> previousPath = self.Steps[index - 1].Path;
                        start = previousPath[previousPath.Count - 1];
                    } else {
                        start = step.Destination.StartPosition;
                    }
                    // native closure <>c__DisplayClass13_0 { pathingResults, pathResultsInfo }
                    ConcurrentQueue<RC_ResultInfo> pathingResults = RC_Route.__f_m_pathingResults(self);
                    RC_ResultInfo pathResultsInfo = new RC_ResultInfo();
                    pathResultsInfo.Result = step.Result;
                    pathResultsInfo.PathResultsHandle = RC_Route.__f_m_pathResultHandle(self);
                    RC_Route.__f_m_pathfindingState(self) = RC_RouteState.WAITING_FOR_STEP_PATH_RESULTS;
                    // Runs where AsyncCalculatePath reports: right here for the trivial cases, else on the
                    // path-finding worker thread. The search fills step.Result itself; `res` is not used.
                    Action<RC_PathResult> onComplete = res => pathingResults.Enqueue(pathResultsInfo);
                    step.Plot(start, step.StepType == RC_StepType.Vehicle, onComplete); // inlined in native
                    return;
                }
                case RC_RouteState.WAITING_FOR_STEP_PATH_RESULTS: {
                    // The state written inside the loop is not re-read by it: every queued result is processed
                    // against the step index current at that moment.
                    while (!RC_Route.__f_m_pathingResults(self).IsEmpty) {
                        if (!RC_Route.__f_m_pathingResults(self).TryDequeue(out RC_ResultInfo info)) continue;
                        if (info.PathResultsHandle != RC_Route.__f_m_pathResultHandle(self)) continue;
                        if (info.Result.Status == RC_PathStatus.FAIL) {
                            RC_Route.__f_m_pathfindingState(self) = RC_RouteState.FAIL;
                            continue;
                        }
                        RC_Step step = self.Steps[RC_Route.__f_m_activePathGenStepIndex(self)];
                        step.Initialise();
                        if (step.StepType == RC_StepType.Vehicle && step.Path != null && step.Path.Count > 1) {
                            // a drive stops 10% short of its last point (measured from the point before it)
                            RC_LevelPosition last = step.Path[step.Path.Count - 1];
                            RC_LevelPosition beforeLast = step.Path[step.Path.Count - 2];
                            Vector3 from = beforeLast.WorldPosition;
                            Vector3 delta = last.WorldPosition - beforeLast.WorldPosition;
                            last.Set(new Vector3(delta.x * 0.9f + from.x, delta.y * 0.9f + from.y, delta.z * 0.9f + from.z)); // LevelPosition.Set(Vector3), inlined natively
                            step.Path[step.Path.Count - 1] = last;
                        }
                        RC_LevelPosition end = step.Path[step.Path.Count - 1];
                        PathNode lastNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref end);
                        if (RoutingSystem.UpdateCheckPathingFailed(a_component.ActorId, ref a_component, info.Result.Status, lastNode,
                                ref step.Destination.StartPosition, ref step.Destination.EndPosition, step.StepType)) {
                            RC_Route.__f_m_pathfindingState(self) = RC_RouteState.FAIL;
                            continue;
                        }
                        int next = ++RC_Route.__f_m_activePathGenStepIndex(self);
                        RC_Route.__f_m_pathfindingState(self) = next >= self.Steps.Count ? RC_RouteState.SUCCESS : RC_RouteState.GENERATE_STEP_PATH;
                    }
                    return;
                }
                default: // SUCCESS, FAIL
                    return;
            }
        }

        // ================================================================ RoutingSystem.Component.Step

        [Restores(INFO, ".ctor")]
        public static void PathResultInfo_Ctor(RC_ResultInfo self) { }

        [Restores(STEP, "get_Status")]
        public static RC_PathStatus Step_get_Status(RC_Step self) => self.Result.Status;

        // a_actorId is the routed actor. The search result (and through it PathFindingManager.InitialisePath, which
        // reads the mover's MoveableModule) belongs to the mover of this step: the vehicle for a Vehicle step.
        // A Vehicle step never has a look-at and paths on roads: ROAD while the vehicle carries something in its
        // storage, ROAD | GARAGE_PATH when it is empty or has no storage.
        [Restores(STEP, ".ctor")]
        public static void Step_Ctor(RC_Step self, int a_actorId, PathDestination a_destination, RC_StepType a_type, int a_targetActorId) {
            self.TargetActorId = a_targetActorId;
            self.StepType = a_type;
            self.Destination = a_destination;
            self.Result = new RC_PathResult(a_type == RC_StepType.Vehicle ? a_targetActorId : a_actorId);
            self.Path = new List<RC_LevelPosition>();
            if (self.StepType != RC_StepType.Vehicle) return;
            self.Destination.HasLookAt = false;
            if (StorageModule.GetStorage(a_targetActorId, out StorageModule.Component storageC)) {
                // ItemStorage<T>.Count, inlined natively: m_items == null ? 0 : m_items.Count
                var items = Core.Items.ItemStorage<Core.Actors.Types.ItemActorType>.__f_m_items(storageC.StoredItems);
                if (items != null && items.Count != 0) {
                    self.Destination.OverridePathFilter = PathFilter.ROAD;
                    return;
                }
            }
            self.Destination.OverridePathFilter = PathFilter.ROAD | PathFilter.GARAGE_PATH;
        }

        // Queues the A* search of this step from a_startPosition (snapped to the nearest cell the step's filter can
        // path on; kept as given when there is none) to Destination.EndPosition. The result object is this.Result;
        // a_onComplete is called by PathFindingManager (see Route.UpdatePath for the thread).
        [Restores(STEP, "Plot")]
        public static void Step_Plot(RC_Step self, RC_LevelPosition a_startPosition, bool a_isVehicle, Action<RC_PathResult> a_onComplete) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[RC_LevelPosition.__f_m_level(ref a_startPosition).LevelIndex];
            // PathDestination.PathFilter (inlined natively, both times): OverridePathFilter, WALKABLE when it is NONE
            PathFilter filter = self.Destination.OverridePathFilter != PathFilter.NONE ? self.Destination.OverridePathFilter : PathFilter.WALKABLE;
            if (grid.TryGetNearestPathablePos(a_startPosition, out RC_LevelPosition nearest, filter)) {
                self.Destination.StartPosition = nearest;
            } else {
                self.Destination.StartPosition = a_startPosition;
            }
            PathFindingManager pathFinding = GridManager.Instance.m_pathFinding;
            filter = self.Destination.OverridePathFilter != PathFilter.NONE ? self.Destination.OverridePathFilter : PathFilter.WALKABLE;
            pathFinding.AsyncCalculatePath(self.Destination.StartPosition, self.Destination.EndPosition, self.Result, a_onComplete, filter,
                self.Destination.OverridePathFilterEndGoal, a_isVehicle, self.Destination.DistanceToTarget);
        }

        // Search result (node list) -> Path (world points), appended to the Path list created by the constructor.
        [Restores(STEP, "Initialise")]
        public static void Step_Initialise(RC_Step self) {
            PathFindingManager.InitialisePath(self.Result, self.Destination.StartPosition, self.Destination.EndPosition, ref self.Path, true, true);
        }

        // ================================================================ PathDestination (leaf outside the area)
        // What a route / move request carries: where from, where to, optional look-at at the end, how far from the
        // target to stop (PathResult.MinDistance) and the two path filter overrides (NONE = the default: walkable
        // cells for the path, no special rule for the end cell).

        [Restores(PD, "get_PathFilter")]
        public static PathFilter PathDestination_get_PathFilter(ref PathDestination self) =>
            self.OverridePathFilter != PathFilter.NONE ? self.OverridePathFilter : PathFilter.WALKABLE;

        [Restores(PD, "get_PathFilterEndGoal")]
        public static PathFilter PathDestination_get_PathFilterEndGoal(ref PathDestination self) => self.OverridePathFilterEndGoal;

        // Same destination, new start.
        [Restores(PD, ".ctor")]
        public static void PathDestination_CtorRestart(ref PathDestination self, RC_LevelPosition a_startPosition, PathDestination a_destination) {
            self.StartPosition = a_startPosition;
            self.EndPosition = a_destination.EndPosition;
            self.HasLookAt = a_destination.HasLookAt;
            self.LookAt = a_destination.LookAt;
            self.OverridePathFilter = a_destination.OverridePathFilter;
            self.OverridePathFilterEndGoal = a_destination.OverridePathFilterEndGoal;
            self.DistanceToTarget = a_destination.DistanceToTarget;
        }

        [Restores(PD, ".ctor")]
        public static void PathDestination_Ctor(ref PathDestination self, RC_LevelPosition a_startPosition, RC_LevelPosition a_targetPosition,
            PathFilter a_overridePathFilter, PathFilter a_overridePathFilterEndGoal, float a_distanceToTarget) {
            self.HasLookAt = false;
            self.StartPosition = a_startPosition;
            self.EndPosition = a_targetPosition;
            self.LookAt = Vector3.zero;
            self.DistanceToTarget = a_distanceToTarget;
            self.OverridePathFilterEndGoal = a_overridePathFilterEndGoal;
            self.OverridePathFilter = a_overridePathFilter;
        }

        [Restores(PD, ".ctor")]
        public static void PathDestination_CtorLookAt(ref PathDestination self, RC_LevelPosition a_startPosition, RC_LevelPosition a_targetPosition,
            Vector3 a_worldSpaceDestinationLookAt, PathFilter a_overridePathFilter, PathFilter a_overridePathFilterEndGoal, float a_distanceToTarget) {
            self.HasLookAt = true;
            self.StartPosition = a_startPosition;
            self.EndPosition = a_targetPosition;
            self.LookAt = a_worldSpaceDestinationLookAt;
            self.OverridePathFilter = a_overridePathFilter;
            self.OverridePathFilterEndGoal = a_overridePathFilterEndGoal;
            self.DistanceToTarget = a_distanceToTarget;
        }

        [Restores(PD, "ToString")]
        public static string PathDestination_ToString(ref PathDestination self) =>
            string.Format("From {0} to {1}", self.StartPosition, self.EndPosition);

        [Restores(PD, "Serialize")]
        public static void PathDestination_Serialize(ref PathDestination self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // approx: native has AddVec3 inlined (three AddInternalFloat calls with Vector3.zero as default) and calls
        // constant-propagated copies of AddFlags<PathFilter>(14, ref value, NONE); the Serializer methods are called
        // instead (same stream layout).
        [Restores(PD, "SerializeChild")]
        public static void PathDestination_SerializeChild(ref PathDestination self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(14, ref self.StartPosition);
            a_serializer.AddChildSerialize(14, ref self.EndPosition);
            a_serializer.AddBool(14, ref self.HasLookAt, false);
            a_serializer.AddVec3(14, ref self.LookAt, Vector3.zero);
            a_serializer.AddFlags(14, ref self.OverridePathFilter, PathFilter.NONE);
            a_serializer.AddFlags(14, ref self.OverridePathFilterEndGoal, PathFilter.NONE);
            a_serializer.AddFloat(24, ref self.DistanceToTarget, 0f);
        }

        [Restores(PD, "SetDefaultValues")]
        public static void PathDestination_SetDefaultValues(ref PathDestination self) { }

        // ================================================================ LogicElement_MoveTo
        // Logic element "walk (or drive) to a position / actor": the first Execute issues RoutingSystem.Component.RouteTo
        // for the mover, later ticks wait for the route to end. Runs from LogicSystem (main thread).

        // Field initialisers (the element is created by Unity's SerializeReference deserialisation).
        [Restores(MT, ".ctor")]
        public static void MoveTo_Ctor(LogicElement_MoveTo self) {
            LogicElement_MoveTo.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
            LogicElement_MoveTo.__f_m_targetActor(self) = new VariableActor.Ref();
        }

        // Compiler-generated iterator <get_ExposedVariables>d__9 in native: yields the target actor reference only.
        [Restores(MT, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> MoveTo_get_ExposedVariables(LogicElement_MoveTo self) {
            yield return LogicElement_MoveTo.__f_m_targetActor(self);
        }

        // A fresh (zeroed) state struct, boxed; Blackboard.Instance stores one per element id.
        [Restores(MT, "GetLogicData")]
        public static ILogicStateData MoveTo_GetLogicData(LogicElement_MoveTo self) => default(LogicElement_MoveTo.LogicStateData);

        [Restores(MT, "CanTerminateInternal")]
        public static bool MoveTo_CanTerminateInternal<T>(LogicElement_MoveTo self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner => true;

        // Terminated while moving: cancel the route and stop the agent. Note that this addresses the logic agent
        // itself (a_owner.Agent), not GetAgentId (the vehicle when the agent is driving).
        [Restores(MT, "ExecuteOnTerminate")]
        public static void MoveTo_ExecuteOnTerminate<T>(LogicElement_MoveTo self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner {
            if (a_state != LogicElementBase.ExecutionState.Executing) return;
            RC_RC.Terminate(a_owner.Agent);
            if (RC_MC.Components.TryGet(a_owner.Agent, out RC_MC moveableC)) {
                moveableC.ClearMovement();
                moveableC.Commit(true);
            }
        }

        // Not while the logic owner (the actor whose action / schedule runs this logic) is in a dialogue.
        [Restores(MT, "CanExecute")]
        public static bool MoveTo_CanExecute<T>(LogicElement_MoveTo self, T a_owner) where T : ILogicOwner {
            if (DialogueModule.Component.Components.TryGet(a_owner.Owner, out DialogueModule.Component dialogueC)) {
                return dialogueC.OwnerId == 0;
            }
            return true;
        }

        // The actor that actually moves: the vehicle while the agent is driving one, else the agent.
        [Restores(MT, "GetAgentId")]
        public static int MoveTo_GetAgentId<T>(LogicElement_MoveTo self, T a_owner) where T : ILogicOwner {
            int agentId = a_owner.Agent;
            if (VehicleDriverModule.Component.Components.TryGet(agentId, out VehicleDriverModule.Component driverC)
                && VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) {
                return driverC.VehicleActorId;
            }
            return agentId;
        }

        // Returns true when the element is finished. a_success: the route ended with Status Complete (false for
        // Failed, for None = a route that was terminated from elsewhere, and when CanExecute fails).
        [Restores(MT, "Execute")]
        public static bool MoveTo_Execute<T>(LogicElement_MoveTo self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            // approx: the callee is a generic call resolved through the method's rgctx (signature bool(T) on this
            // element), its target cannot be read from the code: read as CanExecute.
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int agentId = self.GetAgentId(a_owner);
            ref LogicElement_MoveTo.LogicStateData state =
                ref a_owner.Blackboard.GetStateDataRef<LogicElement_MoveTo.LogicStateData>(LogicElementBase.__f_m_id(self));
            if (!state.Started) {
                self.BeginTravel(a_owner);
                state.Started = true;
            }
            RC_RC routeC = RoutingSystem.Components.Get(agentId);
            RC_Status status = routeC.Status;
            if (status != RC_Status.None && status != RC_Status.Complete && status != RC_Status.Failed) return false;
            a_success = status == RC_Status.Complete;
            return true;
        }

        // Builds the destination and issues the route request for the mover (GetAgentId):
        //   target   = position of m_targetActor when it resolves to an actor (> 0), else m_targetPosition;
        //   end      = the target's world position on the target's level (local offsets folded in), with m_randomRange
        //              pulled back towards the mover by a random distance in [m_range.x, m_range.y];
        //   look-at  = none, the target position (m_lookAtTarget), or a random point in a 50 x 50 square around the
        //              world origin (m_randomLookAt).
        [Restores(MT, "BeginTravel")]
        public static void MoveTo_BeginTravel<T>(LogicElement_MoveTo self, T a_owner) where T : ILogicOwner {
            int agentId = self.GetAgentId(a_owner);
            int targetActorId = LogicElement_MoveTo.__f_m_targetActor(self).GetValue(a_owner);
            RC_PosC.Components.TryGet(agentId, out RC_PosC agentPosC);
            RC_LevelPosition target;
            if (targetActorId > 0) {
                RC_PosC.Components.TryGet(targetActorId, out RC_PosC targetPosC);
                target = RC_PosC.__f_m_levelPosition(ref targetPosC);
            } else {
                target = LogicElement_MoveTo.__f_m_targetPosition(self).GetValue(a_owner);
            }
            Vector3 targetWorld = target.WorldPosition;
            // LevelPosition(LevelPosition): world position, zero local offsets, same level (inlined natively)
            RC_LevelPosition end = new RC_LevelPosition(target);
            if (LogicElement_MoveTo.__f_m_randomRange(self)) {
                Vector3 agentWorld = RC_PosC.__f_m_levelPosition(ref agentPosC).WorldPosition;
                Vector3 direction = (targetWorld - agentWorld).normalized;
                Vector2 range = LogicElement_MoveTo.__f_m_range(self);
                float distance = Rando.transitory.NextFloat(range.x, range.y); // inlined in native
                end.Set(new Vector3(targetWorld.x - direction.x * distance, targetWorld.y - direction.y * distance,
                    targetWorld.z - direction.z * distance)); // LevelPosition.Set(Vector3), inlined natively
            }
            RC_LevelPosition startPosition = RC_PosC.__f_m_levelPosition(ref agentPosC);
            PathFilter overridePathFilter = LogicElement_MoveTo.__f_m_overridePathFilter(self);
            PathFilter overridePathFilterFinalPosition = LogicElement_MoveTo.__f_m_overridePathFilterFinalPosition(self);
            PathDestination destination;
            if (!LogicElement_MoveTo.__f_m_randomLookAt(self) && !LogicElement_MoveTo.__f_m_lookAtTarget(self)) {
                destination = new PathDestination(startPosition, end, overridePathFilter, overridePathFilterFinalPosition, 0f);
            } else {
                Vector3 lookAt = targetWorld;
                if (LogicElement_MoveTo.__f_m_randomLookAt(self)) {
                    float x = UnityEngine.Random.value * 50f - 25f;
                    float z = UnityEngine.Random.value * 50f - 25f;
                    lookAt = new Vector3(x, 0f, z);
                }
                destination = new PathDestination(startPosition, end, lookAt, overridePathFilter, overridePathFilterFinalPosition, 0f);
            }
            RC_RC.RouteTo(agentId, destination);
        }

        // ---- LogicElement_MoveTo.LogicStateData ----

        [Restores(MTSD, "Serialize")]
        public static void MoveToState_Serialize(ref LogicElement_MoveTo.LogicStateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(MTSD, "SerializeChild")]
        public static void MoveToState_SerializeChild(ref LogicElement_MoveTo.LogicStateData self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref self.Started, false);

        [Restores(MTSD, "SetDefaultValues")]
        public static void MoveToState_SetDefaultValues(ref LogicElement_MoveTo.LogicStateData self) { }
    }

    // Read side of the logic-variable references LogicElement_MoveTo resolves its targets through (leaves outside
    // the routing area): a VariableRef<T> is either a constant, a blackboard variable (looked up by guid in the
    // owner's Blackboard.Instance, falling back to the source Blackboard's default), or overridden per logic group
    // by an ExposedVariable<T> (value / blackboard / path). Nothing here creates variables or blackboards.
    public static class RestoredRoutingComponentLogicVars {
        const string VR = "Core.GameLogic.Variables.VariableRef";
        const string VR1 = "Core.GameLogic.Variables.VariableRef`1";
        const string VAR = "Core.GameLogic.Variables.Types.VariableActor/Ref";
        const string VLR = "Core.GameLogic.Variables.Types.VariableLevelPosition/Ref";
        const string EV = "Core.GameLogic.Variables.ExposedVariable";
        const string EV1 = "Core.GameLogic.Variables.ExposedVariable`1";
        const string EVS = "Core.GameLogic.Variables.ExposedVariables";
        const string V = "Core.GameLogic.Variables.Variable";
        const string V1 = "Core.GameLogic.Variables.Variable`1";
        const string VI1 = "Core.GameLogic.Variables.VariableInstance`1";
        const string BB = "Core.GameLogic.Blackboard";
        const string BBI = "Core.GameLogic.Blackboard/Instance";

        // ---- VariableRef / VariableRef<T> ----

        [Restores(VR, "get_GUID")]
        public static int VariableRef_get_GUID(VariableRef self) => VariableRef.__f_m_guid(self);

        [Restores(VR, "get_UseBlackboard")]
        public static bool VariableRef_get_UseBlackboard(VariableRef self) => VariableRef.__f_m_useBlackboard(self);

        [Restores(VR1, "get_ValueType")]
        public static Type VariableRefT_get_ValueType<T>(VariableRef<T> self) => typeof(T);

        [Restores(VR1, "get_Value")]
        public static T VariableRefT_get_Value<T>(VariableRef<T> self) => VariableRef<T>.__f_m_value(self);

        [Restores(VR1, "set_Value")]
        public static void VariableRefT_set_Value<T>(VariableRef<T> self, T value) => VariableRef<T>.__f_m_value(self) = value;

        [Restores(VR1, ".ctor")]
        public static void VariableRefT_Ctor<T>(VariableRef<T> self, int a_guid, T a_value) {
            VariableRef.__f_m_guid(self) = a_guid;
            VariableRef<T>.__f_m_value(self) = a_value;
        }

        [Restores(VR1, "GetValue")]
        public static T VariableRefT_GetValue<T>(VariableRef<T> self, Blackboard.Instance a_blackboardInstance) {
            if (!VariableRef.__f_m_useBlackboard(self)) return VariableRef<T>.__f_m_value(self);
            return a_blackboardInstance.GetOrDefault(VariableRef.__f_m_guid(self), VariableRef<T>.__f_m_value(self));
        }

        // An exposed variable of the owner's logic group with this reference's guid (and value type) overrides the
        // reference; otherwise the reference resolves against the owner's blackboard.
        [Restores(VR1, "GetValue")]
        public static T VariableRefT_GetValueOwner<T, TLogicOwner>(VariableRef<T> self, TLogicOwner a_logicOwner) where TLogicOwner : ILogicOwner {
            if (!a_logicOwner.Source.ExposedVariables.TryGet(self, out ExposedVariable<T> exposed)) {
                return self.GetValue(a_logicOwner.Blackboard);
            }
            return exposed.GetValue(a_logicOwner); // inlined in native
        }

        // ---- VariableActor.Ref ----
        // (the placeholder constructors chain to the base constructor with default arguments, so the derived
        // constructors redo the base work)

        [Restores(VAR, ".ctor")]
        public static void VariableActorRef_Ctor(VariableActor.Ref self, int a_guid, int a_value) {
            VariableRef.__f_m_guid(self) = a_guid;
            VariableRef<int>.__f_m_value(self) = a_value;
        }

        [Restores(VAR, ".ctor")]
        public static void VariableActorRef_CtorType(VariableActor.Ref self, VariableActor.Ref.EType a_type) {
            VariableActor.Ref.__f_m_type(self) = a_type;
        }

        [Restores(VAR, "CanWrite")]
        public static bool VariableActorRef_CanWrite(VariableActor.Ref self) =>
            VariableActor.Ref.__f_m_type(self) == VariableActor.Ref.EType.Variable && VariableRef.__f_m_guid(self) != 0;

        [Restores(VAR, "CanRead")]
        public static bool VariableActorRef_CanRead(VariableActor.Ref self) {
            switch (VariableActor.Ref.__f_m_type(self)) {
                case VariableActor.Ref.EType.Variable: return VariableRef.__f_m_guid(self) != 0;
                case VariableActor.Ref.EType.Owner:
                case VariableActor.Ref.EType.Agent:
                case VariableActor.Ref.EType.OwnerRoot: return true;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // approx: the native body is the fully shared generic instantiation: the three ILogicOwner calls go through
        // rgctx slots whose targets cannot be read from the code. Read from the EType names and the slot sharing
        // (Owner and OwnerRoot use the same slot, Agent the next one): Owner -> a_logicOwner.Owner,
        // Agent -> a_logicOwner.Agent, OwnerRoot -> Actor.GetRootActor(a_logicOwner.Owner) (that call is explicit),
        // Variable -> the base VariableRef<int>.GetValue<TLogicOwner>.
        [Restores(VAR, "GetValue")]
        public static int VariableActorRef_GetValueOwner<TLogicOwner>(VariableActor.Ref self, TLogicOwner a_logicOwner) where TLogicOwner : ILogicOwner {
            switch (VariableActor.Ref.__f_m_type(self)) {
                case VariableActor.Ref.EType.Variable: return VariableRefT_GetValueOwner<int, TLogicOwner>(self, a_logicOwner);
                case VariableActor.Ref.EType.Owner: return a_logicOwner.Owner;
                case VariableActor.Ref.EType.Agent: return a_logicOwner.Agent;
                case VariableActor.Ref.EType.OwnerRoot: return Actor.GetRootActor(a_logicOwner.Owner);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // Without a logic owner every non-Variable type resolves to the host player's actor.
        [Restores(VAR, "GetValue")]
        public static int VariableActorRef_GetValue(VariableActor.Ref self, Blackboard.Instance a_blackboardInstance) {
            if (VariableActor.Ref.__f_m_type(self) != VariableActor.Ref.EType.Variable) {
                return Core.Player.PlayerManager.Instance.HostPlayerWrapper.ActorId;
            }
            // base.GetValue(a_blackboardInstance), inlined in native
            if (!VariableRef.__f_m_useBlackboard(self)) return VariableRef<int>.__f_m_value(self);
            return a_blackboardInstance.GetOrDefault(VariableRef.__f_m_guid(self), VariableRef<int>.__f_m_value(self));
        }

        [Restores(VAR, "GetValue")]
        public static int VariableActorRef_GetValueStory(VariableActor.Ref self, Core.Story.StoryExecutor a_executor) {
            VariableActor.Ref.EType type = VariableActor.Ref.__f_m_type(self);
            if (type == VariableActor.Ref.EType.Variable) return self.GetValue(a_executor.Blackboard);
            if (type == VariableActor.Ref.EType.Agent) return Core.Player.PlayerManager.Instance.HostPlayerWrapper.ActorId;
            return a_executor.TargetActor;
        }

        // ---- VariableLevelPosition.Ref ----

        [Restores(VLR, ".ctor")]
        public static void VariableLevelPositionRef_Ctor(VariableLevelPosition.Ref self, int a_guid, RC_LevelPosition a_value) {
            VariableRef.__f_m_guid(self) = a_guid;
            VariableRef<RC_LevelPosition>.__f_m_value(self) = a_value;
        }

        // ---- ExposedVariable / ExposedVariable<T> / ExposedVariables ----

        [Restores(EV, "get_GUID")]
        public static int ExposedVariable_get_GUID(ExposedVariable self) => ExposedVariable.__f_m_guid(self);

        [Restores(EV, "set_GUID")]
        public static void ExposedVariable_set_GUID(ExposedVariable self, int value) => ExposedVariable.__f_m_guid(self) = value;

        [Restores(EV, "get_Type")]
        public static ExposedVariable.EType ExposedVariable_get_Type(ExposedVariable self) => ExposedVariable.__f_m_type(self);

        [Restores(EV1, "get_ValueType")]
        public static Type ExposedVariableT_get_ValueType<T>(ExposedVariable<T> self) => typeof(T);

        [Restores(EV1, "get_Value")]
        public static T ExposedVariableT_get_Value<T>(ExposedVariable<T> self) => ExposedVariable<T>.__f_m_value(self);

        [Restores(EV1, "set_Value")]
        public static void ExposedVariableT_set_Value<T>(ExposedVariable<T> self, T value) => ExposedVariable<T>.__f_m_value(self) = value;

        [Restores(EV1, "GetValue")]
        public static T ExposedVariableT_GetValue<T, TOwner>(ExposedVariable<T> self, TOwner a_logicOwner) where TOwner : ILogicOwner {
            switch (ExposedVariable.__f_m_type(self)) {
                case ExposedVariable.EType.Value:
                    return ExposedVariable<T>.__f_m_value(self);
                case ExposedVariable.EType.Blackboard:
                    return a_logicOwner.Blackboard.GetOrDefault(ExposedVariable.__f_m_guid(self), ExposedVariable<T>.__f_m_value(self));
                case ExposedVariable.EType.Path:
                    return self.ResolvePath(a_logicOwner);
                default: // Query included
                    throw new ArgumentOutOfRangeException();
            }
        }

        // First exposed variable with the reference's guid whose type is ExposedVariable<T>.
        [Restores(EVS, "TryGet")]
        public static bool ExposedVariables_TryGet<T>(ExposedVariables self, VariableRef<T> a_variableRef, out ExposedVariable<T> a_variable) {
            foreach (ExposedVariable exposed in ExposedVariables.__f_m_exposedVariables(self)) {
                if (ExposedVariable.__f_m_guid(exposed) != VariableRef.__f_m_guid(a_variableRef)) continue;
                if (exposed is ExposedVariable<T> typed) {
                    a_variable = typed;
                    return true;
                }
            }
            a_variable = null;
            return false;
        }

        // ---- Variable / Variable<T> / VariableInstance<T> ----

        [Restores(V, "get_Name")]
        public static string Variable_get_Name(Variable self) => Variable.__f_m_name(self);

        [Restores(V, "get_GUID")]
        public static int Variable_get_GUID(Variable self) => Variable.__f_m_guid(self);

        [Restores(V, "get_Hidden")]
        public static bool Variable_get_Hidden(Variable self) => Variable.__f_m_hidden(self);

        [Restores(V, "set_Hidden")]
        public static void Variable_set_Hidden(Variable self, bool value) => Variable.__f_m_hidden(self) = value;

        [Restores(V, "SetName")]
        public static void Variable_SetName(Variable self, string a_name) => Variable.__f_m_name(self) = a_name;

        [Restores(V1, "get_Value")]
        public static T VariableT_get_Value<T>(Variable<T> self) => Variable<T>.__f_m_value(self);

        [Restores(V1, "get_ValueType")]
        public static Type VariableT_get_ValueType<T>(Variable<T> self) => typeof(T);

        [Restores(VI1, "get_GUID")]
        public static int VariableInstanceT_get_GUID<T>(VariableInstance<T> self) => Variable.__f_m_guid(VariableInstance<T>.__f_m_variable(self));

        [Restores(VI1, "get_Value")]
        public static T VariableInstanceT_get_Value<T>(VariableInstance<T> self) => VariableInstance<T>.__f_m_value(self);

        [Restores(VI1, "set_Value")]
        public static void VariableInstanceT_set_Value<T>(VariableInstance<T> self, T value) => VariableInstance<T>.__f_m_value(self) = value;

        [Restores(VI1, "SetDefaultValues")]
        public static void VariableInstanceT_SetDefaultValues<T>(VariableInstance<T> self) =>
            VariableInstance<T>.__f_m_value(self) = Variable<T>.__f_m_value(VariableInstance<T>.__f_m_variable(self));

        // ---- Blackboard / Blackboard.Instance: variable lookup ----

        // The variable definition with this guid: public variables first, then the hidden ones.
        [Restores(BB, "TryGetVariable")]
        public static bool Blackboard_TryGetVariable(Blackboard self, int a_guid, out Variable a_variable) {
            Variable[] variables = Blackboard.__f_m_variables(self);
            if (variables != null) {
                for (int i = 0; i < variables.Length; i++) {
                    Variable variable = variables[i];
                    if (variable != null && Variable.__f_m_guid(variable) == a_guid) {
                        a_variable = variable;
                        return true;
                    }
                }
            }
            Variable[] hidden = Blackboard.__f_m_hiddenVariables(self);
            if (hidden != null) {
                for (int i = 0; i < hidden.Length; i++) {
                    Variable variable = hidden[i];
                    if (variable != null && Variable.__f_m_guid(variable) == a_guid) {
                        a_variable = variable;
                        return true;
                    }
                }
            }
            a_variable = null;
            return false;
        }

        // The definition's default value (a_instance is unused).
        [Restores(BB, "GetOrDefault")]
        public static T Blackboard_GetOrDefault<T>(Blackboard self, Blackboard.Instance a_instance, int a_guid, T a_default) {
            if (self.TryGetVariable(a_guid, out Variable variable) && variable is Variable<T> typed) return Variable<T>.__f_m_value(typed);
            return a_default;
        }

        // The instance's current value of the variable, else the definition's default from the source blackboard,
        // else a_default.
        [Restores(BBI, "GetOrDefault")]
        public static T BlackboardInstance_GetOrDefault<T>(Blackboard.Instance self, int a_guid, T a_default) {
            List<IVariableInstance> variables = Blackboard.Instance.__f_m_variables(self);
            if (variables != null) {
                foreach (IVariableInstance variable in variables) {
                    if (variable.GUID != a_guid) continue;
                    if (variable is VariableInstance<T> typed) return VariableInstance<T>.__f_m_value(typed);
                }
            }
            return Blackboard.Instance.__f_m_source(self).GetOrDefault(self, a_guid, a_default); // inlined in native
        }
    }
}
