using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections;
using System.Threading;
using System;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors;
using Core.Debugging;
using Core.Grids.Pathing;
using Core.Grids.Roads;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Vegetation;
using Unity.Profiling;
using UnityEngine;
using GG_CellInfo = Core.Grids.Grid2D<Core.Grids.GridCell>.CellUpdateInfo;
using GG_CellMode = Core.Grids.Grid2D<Core.Grids.GridCell>.UpdateCellMode;
using GG_ColliderFlag = Core.Actors.Modules.FootprintModule.FootprintColliderFlag;
using GG_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using GG_PosC = Core.Actors.Modules.PositionModule.Component;
using MP_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MP_MC = Core.Actors.Modules.MoveableModule.Component;
using MP_PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Pathing: how an actor with a destination gets a path and follows it step by step.
    //
    //   MoveSystem.PathActor (called per mover from MoveSystem.DoUpdate)
    //     -> path empty: actors WITH a RoutingSystem.Component (every MoveableModule actor gets one in
    //        MoveableModule.InitInternal) only have their movement cleared: their path is produced by RoutingSystem.
    //        Actors without one call MoveSystem.GeneratePath -> PathFindingManager.AsyncCalculatePath.
    //     -> path present: TickStep (steer at the current step, true when reached) -> NextStep (advance) and, when
    //        there is no further step, clear the path and IsMoveInProgress.
    //   PathFindingManager: requests are queued (ConcurrentQueue) and searched one at a time by a single ThreadPool
    //     work item (ProcessPathRequestThread, A* over PathNode / PathNodeNeighbour with the shared G/F/Closed fields
    //     on the nodes). Results come back through the request's OnComplete delegate on the worker thread;
    //     MoveSystem.OnPathComplete only enqueues them and MoveSystem.ProcessPathingResults (sim tick) turns them into
    //     PathingComponent.Path via PathFindingManager.InitialisePathingComponent.
    //   The node graph itself (PathGrid / PathNode) is created by Grid.GeneratePathNodes and maintained from
    //   GridManager.DoLateUpdate (classes RestoredMovePathingGridGraph / RestoredMovePathingGridUpdate below).
    public static class RestoredMovePathing {
        const string MS = "Core.Sim.Systems.MoveSystem";
        const string PFM = "Core.Grids.Pathing.PathFindingManager";
        const string PDATA = "Core.Grids.Pathing.PathFindingManager/PathingData";
        const string PRES = "Core.Grids.Pathing.PathFindingManager/PathResult";
        const string PN = "Core.Grids.Pathing.PathNode";
        const string PNN = "Core.Grids.Pathing.PathNodeNeighbour";
        const string PG = "Core.Grids.Pathing.PathGrid";
        const string PU = "Core.Grids.Pathing.PathingUtils";
        const string PUD = "Core.Grids.Pathing.PathingUtils/PathData";
        const string PUP = "Core.Grids.Pathing.PathingUtils/NodePair";
        const string PC = "Core.Actors.Components.PathingComponent";
        const string RS = "Core.Sim.Systems.RoutingSystem";

        // LevelPosition.WorldPosition of a PositionModule.Component (inlined natively).
        static Vector3 WorldOf(ref MP_PosC a_pos) => MP_PosC.__f_m_levelPosition(ref a_pos).WorldPosition;

        static int LevelIndexOf(ref MP_LevelPosition a_pos) => MP_LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        static void SetStaticReadonly(Type a_type, string a_name, object a_value) =>
            a_type.GetField(a_name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, a_value);

        // MoveableModule.Component.SetDestination, inlined natively in TickStep / NextStep.
        static void SetDestinationInline(ref MP_MC a_mc, Vector3 a_pos) {
            MP_MC.__f_m_moveInput(ref a_mc) = a_pos;
            a_mc.m_moveType = MP_MC.MoveType.DESTINATION;
            a_mc.LookState = MP_MC.ELookState.None;
        }

        // ================================================================ MoveSystem: pathing half

        // Snaps the actor onto the end of its current step (used when a path has to be applied without simulating it).
        [Restores(MS, "PathImmediately")]
        public static void MoveSystem_PathImmediately(MoveSystem self, int a_id) {
            PathingComponent.Components.TryGet(a_id, out PathingComponent pc);
            if (!pc.IsMoveInProgress) return;
            if (!pc.PathFinding) return;
            if (pc.ActivePathResult != null && pc.ActivePathResult.Status == PathFindingManager.PathStatus.PROCESSING) return;
            if (pc.Path == null || pc.Path.Count == 0) return;
            MP_PosC.SetPosition(a_id, pc.CurrentStep_To, true, false, false);
        }

        // One pathing tick for a mover. True while it is still travelling along its path.
        [Restores(MS, "PathActor")]
        public static bool MoveSystem_PathActor(MoveSystem self, int a_id) {
            PathingComponent.Components.TryGet(a_id, out PathingComponent pc);
            if (!pc.IsMoveInProgress) return false;
            if (!pc.PathFinding) return false;
            if (pc.ActivePathResult != null && pc.ActivePathResult.Status == PathFindingManager.PathStatus.PROCESSING) return false;
            if (pc.Path == null || pc.Path.Count == 0) {
                // Routed actors never generate their own path: RoutingSystem fills PathingComponent.Path for them.
                if (RoutingSystem.Component.Components.Has(a_id)) {
                    MP_MC mcStop = MP_MC.Components.Get(a_id);
                    mcStop.ClearMovement();
                    mcStop.Commit(true);
                    return false;
                }
                self.GeneratePath(a_id);
                // native re-tests the stale local copy here before re-reading the component
                if (pc.ActivePathResult != null && pc.ActivePathResult.Status == PathFindingManager.PathStatus.PROCESSING) return false;
                pc = PathingComponent.Components.Get(a_id);
                if (pc.Path == null || pc.Path.Count == 0) return false;
            }
            if (pc.ActivePathResult != null && pc.ActivePathResult.Status == PathFindingManager.PathStatus.PROCESSING) return false;
            if (!self.TickStep(a_id)) return true;
            if (MoveSystem.NextStep(a_id)) return true;
            PathingComponent done = PathingComponent.Components.Get(a_id);
            done.Path.Clear();
            done.IsMoveInProgress = false;
            PathingComponent.Components.Commit(done, true);
            return false;
        }

        [Restores(MS, "EndPath")]
        public static void MoveSystem_EndPath(MoveSystem self, int a_id) {
            PathingComponent pc = PathingComponent.Components.Get(a_id);
            pc.Path.Clear();
            pc.IsMoveInProgress = false;
            PathingComponent.Components.Commit(pc, true);
        }

        [Restores(MS, "ClearPathingAndMovement")]
        public static void MoveSystem_ClearPathingAndMovement(int a_actorId) {
            if (PathingComponent.Components.TryGet(a_actorId, out PathingComponent pc)) {
                if (pc.Path != null) pc.Path.Clear();
                pc.IsMoveInProgress = false;
                PathingComponent.Components.Commit(pc, true);
            }
            if (MP_MC.Components.TryGet(a_actorId, out MP_MC mc)) {
                mc.ClearMovement();
                mc.Commit(true);
            }
        }

        // Runs on the path-finding worker thread: only hands the result over to the sim tick.
        [Restores(MS, "OnPathComplete")]
        public static void MoveSystem_OnPathComplete(MoveSystem self, PathFindingManager.PathResult result) {
            MoveSystem.__f_m_pathingResults(self).Enqueue(result);
        }

        // Sim tick: turns finished searches into PathingComponent.Path and starts the first step.
        [Restores(MS, "ProcessPathingResults")]
        public static void MoveSystem_ProcessPathingResults(MoveSystem self) {
            while (!MoveSystem.__f_m_pathingResults(self).IsEmpty) {
                if (!MoveSystem.__f_m_pathingResults(self).TryDequeue(out PathFindingManager.PathResult result)) break;
                // a result that arrives while the graph is waiting for a rebuild is dropped
                if (GridManager.Instance.IsPathUpdateDirty()) continue;
                if (!SingletonManager<ActorManager>.Instance.HasActor(result.ActorId, true)) continue;
                PathFindingManager.InitialisePathingComponent(result);
                MoveSystem.NextStep(result.ActorId);
            }
        }

        // Path request for an actor that has no RoutingSystem.Component (see PathActor).
        [Restores(MS, "GeneratePath")]
        public static void MoveSystem_GeneratePath(MoveSystem self, int a_id) {
            PathingComponent.Components.TryGet(a_id, out PathingComponent pc);
            MP_MC mc = MP_MC.Components.Get(a_id);
            MP_LevelPosition from = pc.From;
            MP_LevelPosition to = pc.To;
            var result = new PathFindingManager.PathResult(a_id);
            pc.ActivePathResult = result;
            PathingComponent.Components.Commit(pc, true);
            PathFilter filter = mc.Source.pathingAgentType;
            if (pc.OverridePathFilter != PathFilter.NONE) filter = pc.OverridePathFilter;
            bool isVehicle = false;
            if (VehicleModule.Component.Components.Has(a_id)) isVehicle = true;
            else if (VehicleDriverModule.Component.Components.TryGet(a_id, out VehicleDriverModule.Component driverC))
                isVehicle = VehicleDriverModule.Component.__f_m_isDriving(ref driverC);
            PathFindingManager pathFinding = GridManager.Instance.m_pathFinding;
            var onComplete = new Action<PathFindingManager.PathResult>(self.OnPathComplete);
            pathFinding.AsyncCalculatePath(from, to, result, onComplete, filter, pc.OverridePathFilterEndGoal, isVehicle, 0f);
        }

        // Steers the mover at the end of its current step. True when the step is finished (position within
        // s_posCloseEnough on XZ and, on the last step with a look-at, the look-at turn is done).
        [Restores(MS, "TickStep")]
        public static bool MoveSystem_TickStep(MoveSystem self, int a_id) {
            PathingComponent.Components.TryGet(a_id, out PathingComponent pc);
            MP_PosC.Components.TryGet(a_id, out MP_PosC posC);
            MP_MC.Components.TryGet(a_id, out MP_MC mc);
            Vector3 cur = WorldOf(ref posC);
            Vector3 stepTo = pc.CurrentStep_To.WorldPosition;
            float dz = cur.z - stepTo.z;
            float dx = cur.x - stepTo.x;
            float distSq = dx * dx + dz * dz;
            if (MoveSystem.__f_s_posCloseEnough() > distSq) {
                if (!pc.m_hasDestinationLookAt) return true;
                if (pc.StepIndex + 2 < pc.Path.Count) return true;
                MP_MC.ELookState look = mc.LookState;
                if (look != MP_MC.ELookState.None) return look != MP_MC.ELookState.InProgress;
                if (!RotationModule.Component.Components.TryGet(a_id, out RotationModule.Component rotC)) return true;
                Vector3 lookAt = pc.m_worldSpaceDestinationLookAt;
                Vector3 dir = new Vector3(lookAt.x - cur.x, 0f, lookAt.z - cur.z).normalized;
                Vector3 fwd = (rotC.WorldRotation * Vector3.forward).normalized;
                if (!(dir == Vector3.zero) && MoveSystem.__f_s_lookAtCloseEnough() > fwd.z * dir.z + fwd.x * dir.x) {
                    // MoveableModule.Component.SetLookAt, inlined natively
                    MP_MC.__f_m_lookAtInput(ref mc) = lookAt;
                    mc.m_moveType = MP_MC.MoveType.LOOKAT;
                    mc.LookState = MP_MC.ELookState.InProgress;
                    MP_MC.Components.Commit(mc, true);
                    return false;
                }
                mc.LookState = MP_MC.ELookState.Complete;
                MP_MC.Components.Commit(mc, true);
                return true;
            }

            // Walkers slow down behind another walker that is heading the same way on the next cell.
            if (pc.Path != null && pc.StepIndex + 2 < pc.Path.Count && (mc.Source.pathingAgentType & PathFilter.WALKABLE) != 0) {
                float speed = 1f;
                HashSet<int> actors = GridManager.Instance.GetActorsAtPos(ref pc.CurrentStep_To);
                if (actors != null) {
                    foreach (int otherId in actors) {
                        if (!MP_MC.Components.TryGet(otherId, out MP_MC otherMc)) continue;
                        if (!PathingComponent.Components.TryGet(otherId, out PathingComponent otherPc)) continue;
                        if (!MP_PosC.Components.TryGet(otherId, out MP_PosC otherPos)) continue;
                        if ((otherMc.Source.pathingAgentType & PathFilter.WALKABLE) == 0) continue;
                        if (otherPc.ActorId == a_id) continue;
                        if (!otherPc.IsMoveInProgress) continue;
                        Vector3 myDir = mc.Velocity.normalized;
                        Vector3 otherDir = otherMc.Velocity.normalized;
                        if (!(otherDir.y * myDir.y + otherDir.x * myDir.x + otherDir.z * myDir.z > 0.8f)) continue;
                        Vector3 toOther = WorldOf(ref otherPos) - WorldOf(ref posC);
                        float sq = toOther.x * toOther.x + toOther.y * toOther.y + toOther.z * toOther.z;
                        bool ahead;
                        if (sq > 0.01f) {
                            Vector3 n = toOther.normalized;
                            ahead = myDir.y * n.y + myDir.x * n.x + myDir.z * n.z > 0.7f;
                        } else {
                            ahead = a_id < otherId;
                        }
                        if (!ahead) continue;
                        speed = Mathf.Lerp(0.05f, 1f, Mathf.Sqrt(sq));
                        break;
                    }
                }
                mc.Speed = speed;
            }
            SetDestinationInline(ref mc, pc.CurrentStep_To.WorldPosition);
            MP_MC.Components.Commit(mc, true);
            return false;
        }

        // Advances to the next path step and aims the motor at it. False when there is no further step.
        [Restores(MS, "NextStep")]
        public static bool MoveSystem_NextStep(int a_id) {
            PathingComponent.Components.TryGet(a_id, out PathingComponent pc);
            MP_PosC.Components.TryGet(a_id, out MP_PosC posC);
            if (pc.Path != null && pc.StepIndex + 2 < pc.Path.Count) {
                pc.StepIndex++;
                pc.CurrentStep_From = pc.Path[pc.StepIndex];
                pc.CurrentStep_To = pc.Path[pc.StepIndex + 1];
                MP_LevelPosition to = pc.CurrentStep_To;
                // a step that ends on another level (grid link) teleports the actor there
                if (LevelIndexOf(ref MP_PosC.__f_m_levelPosition(ref posC)) != LevelIndexOf(ref to))
                    MP_PosC.SetPosition(a_id, to, true, false, false);
                PathingComponent.Components.Commit(pc, true);
                MP_MC.Components.TryGet(a_id, out MP_MC mc);
                SetDestinationInline(ref mc, pc.CurrentStep_To.WorldPosition);
                MP_MC.Components.Commit(mc, true);
                return true;
            }
            MP_LevelPosition here = MP_PosC.__f_m_levelPosition(ref posC);
            pc.CurrentStep_To = here;
            pc.CurrentStep_From = here;
            PathingComponent.Components.Commit(pc, true);
            return false;
        }

        // ================================================================ PathingComponent

        [Restores(PC, ".cctor")]
        public static void PathingComponent_Cctor() {
            var collection = new ComponentCollection<PathingComponent>();
            collection.SerializedComponentId = (Core.Networking.SerializedComponentId)(-1);
            PathingComponent.Components = collection;
        }

        [Restores(PC, "TryGet")]
        public static bool PathingComponent_TryGet(ref PathingComponent self, int a_actorId) => PathingComponent.Components.TryGet(a_actorId, out self);

        [Restores(PC, "Remove")]
        public static void PathingComponent_Remove(ref PathingComponent self, int a_actorId) => PathingComponent.Components.Remove(a_actorId);

        [Restores(PC, "Add")]
        public static void PathingComponent_Add(ref PathingComponent self, int a_actorId, bool a_replaceIfExists) =>
            PathingComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(PC, "Commit")]
        public static void PathingComponent_Commit(ref PathingComponent self, bool a_triggerChangeEvent) =>
            PathingComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(PC, "TryGetInChildren")]
        public static bool PathingComponent_TryGetInChildren(ref PathingComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = PathingComponent.Components.TryGetInChildren(a_parentId, out PathingComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(PC, "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PathingComponent_GetComponentsCopy(ref PathingComponent self) =>
            ComponentCollection<PathingComponent>.GetComponentsCopy(PathingComponent.Components);

        [Restores(PC, "WriteComponents")]
        public static void PathingComponent_WriteComponents(ref PathingComponent self, Serializer a_serializer, int a_version) =>
            ComponentCollection<PathingComponent>.WriteComponents(PathingComponent.Components, a_serializer, a_version);

        [Restores(PC, "SetComponents")]
        public static void PathingComponent_SetComponents(ref PathingComponent self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<PathingComponent>.SetComponents(PathingComponent.Components, a_components);

        [Restores(PC, "ClearComponents")]
        public static void PathingComponent_ClearComponents(ref PathingComponent self) => PathingComponent.Components.ClearComponents();

        [Restores(PC, "Dispose")]
        public static void PathingComponent_Dispose(ref PathingComponent self) => PathingComponent.Components.Commit(self, true);

        // Starts a move: MoveSystem.PathActor / RoutingSystem pick it up through IsMoveInProgress. PathFinding and
        // ActivePathResult are left as they are.
        [Restores(PC, "SetNewDestination")]
        public static void PathingComponent_SetNewDestination(ref PathingComponent self, MP_LevelPosition a_startPosition, MP_LevelPosition a_targetPosition,
            PathFilter a_overridePathFilter, PathFilter a_overridePathFilterEndGoal) {
            self.IsMoveInProgress = true;
            self.From = a_startPosition;
            self.LastResultStatus = PathFindingManager.PathStatus.NONE;
            self.To = a_targetPosition;
            self.Path = new List<MP_LevelPosition>();
            self.StepIndex = 0;
            self.m_hasDestinationLookAt = false;
            self.OverridePathFilter = a_overridePathFilter;
            self.OverridePathFilterEndGoal = a_overridePathFilterEndGoal;
        }

        [Restores(PC, "SetNewDestination")]
        public static void PathingComponent_SetNewDestinationLookAt(ref PathingComponent self, MP_LevelPosition a_startPosition, MP_LevelPosition a_targetPosition,
            Vector3 a_worldSpaceDestinationLookAt, PathFilter a_overridePathFilter, PathFilter a_overridePathFilterEndGoal) {
            self.SetNewDestination(a_startPosition, a_targetPosition, a_overridePathFilter, a_overridePathFilterEndGoal);
            self.m_worldSpaceDestinationLookAt = new Vector3(a_worldSpaceDestinationLookAt.x, 0f, a_worldSpaceDestinationLookAt.z);
            self.m_hasDestinationLookAt = true;
        }

        [Restores(PC, "SetNewDestination")]
        public static void PathingComponent_SetNewDestinationDest(ref PathingComponent self, PathDestination a_destination) {
            self.SetNewDestination(a_destination.StartPosition, a_destination.EndPosition, a_destination.OverridePathFilter, a_destination.OverridePathFilterEndGoal);
            self.m_worldSpaceDestinationLookAt = a_destination.LookAt;
            self.m_hasDestinationLookAt = a_destination.HasLookAt;
        }

        // ================================================================ PathFindingManager

        [Restores(PFM, ".cctor")]
        public static void PathFindingManager_Cctor() {
            // public static readonly: no accessor, so they are written through reflection
            SetStaticReadonly(typeof(PathFindingManager), "COST_STRAIGHT", 5);
            SetStaticReadonly(typeof(PathFindingManager), "COST_DIAGONAL", 7);
            SetStaticReadonly(typeof(PathFindingManager), "COST_HEAVY", 500);
            SetStaticReadonly(typeof(PathFindingManager), "COST_SUPER_HEAVY", 10000);
            PathFindingManager.__f_s_pathRequestsAfterRebuild() = new List<PathFindingManager.PathingData>();
            PathFindingManager.__f_s_processPathRequestThread() = new ProfilerMarker("ProcessPathRequestThread");
            PathFindingManager.__f_s_pathData() = new PathingUtils.PathData();
        }

        [Restores(PFM, "Reset")]
        public static void PathFindingManager_Reset() {
            PathFindingManager.CancelAllRequests();
            PathFindingManager.__f_s_quitting() = true; // ends the worker; the next request starts a new one
            PathFindingManager.__f_s_pathRequestsAfterRebuild().Clear();
        }

        [Restores(PFM, "ClearForGameExit")]
        public static void PathFindingManager_ClearForGameExit() {
            PathFindingManager.CancelAllRequests();
            PathFindingManager.__f_s_pathRequestsAfterRebuild().Clear();
            PathingUtils.PathData threadData = PathingUtils.__f_s_pathingThreadPathData();
            if (threadData != null) threadData.ClearAll();
            PathingUtils.PathData mainData = PathingUtils.__f_s_mainThreadPathData();
            if (mainData != null) mainData.ClearAll();
        }

        // Queues a search. The result object is reported through a_onComplete: synchronously for the trivial cases
        // (FAIL when an end has no node or the start is not pathable, COMPLETE when start == goal), otherwise from the
        // worker thread. The first request (or the first after Reset) starts the worker.
        [Restores(PFM, "AsyncCalculatePath")]
        public static bool PathFindingManager_AsyncCalculatePath(PathFindingManager self, MP_LevelPosition a_from, MP_LevelPosition a_to,
            PathFindingManager.PathResult a_result, Action<PathFindingManager.PathResult> a_onComplete, PathFilter pathFilter,
            PathFilter finalGoalPathFilterOverride, bool a_isVehicle, float a_minDistance) {
            var data = new PathFindingManager.PathingData();
            data.PathFilter = pathFilter;
            data.PathFilterFinalGoalOverride = finalGoalPathFilterOverride;
            data.Result = a_result;
            data.IsVehicle = a_isVehicle;
            data.MinDistance = Mathf.RoundToInt(a_minDistance);
            PathNode fromNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref a_from);
            PathNode toNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref a_to);
            data.Result.Path.Clear();
            data.Result.Path.Add(fromNode);
            data.Result.Status = PathFindingManager.PathStatus.PROCESSING;
            if (fromNode == null || toNode == null || !fromNode.IsPathableType(pathFilter)) {
                data.Result.Status = PathFindingManager.PathStatus.FAIL;
                if (a_onComplete != null) a_onComplete(data.Result);
                return false;
            }
            data.FromNode = fromNode;
            data.ToNode = toNode;
            data.OnComplete = a_onComplete;
            if (fromNode == toNode && data.MinDistance == 0) {
                data.Result.Status = PathFindingManager.PathStatus.COMPLETE;
                if (data.OnComplete != null) data.OnComplete(data.Result);
                return true;
            }
            if (PathFindingManager.__f_s_pathRequestQueue() == null) {
                PathFindingManager.__f_s_quitting() = false;
                PathFindingManager.__f_s_pathRequestQueue() = new ConcurrentQueue<PathFindingManager.PathingData>();
                ThreadPool.QueueUserWorkItem(new WaitCallback(self.ProcessPathRequestThread), null);
            }
            Interlocked.Increment(ref PathFindingManager.__f_s_activeRequest());
            PathFindingManager.__f_s_pathRequestQueue().Enqueue(data);
            return true;
        }

        // Re-queues the requests that were cut short by CancelAllRequests (graph rebuild).
        [Restores(PFM, "UpdatePendingRequests")]
        public static void PathFindingManager_UpdatePendingRequests() {
            foreach (PathFindingManager.PathingData data in PathFindingManager.__f_s_pathRequestsAfterRebuild()) {
                PathFindingManager.__f_s_pathRequestQueue().Enqueue(data);
                Interlocked.Increment(ref PathFindingManager.__f_s_activeRequest());
            }
            PathFindingManager.__f_s_pathRequestsAfterRebuild().Clear();
        }

        [Restores(PFM, "ThreadWait")]
        public static void PathFindingManager_ThreadWait() => Thread.Sleep(1);

        // Blocks the caller until the worker has drained the queue; searches in flight are aborted (s_cancelRequests)
        // and parked in s_pathRequestsAfterRebuild.
        [Restores(PFM, "CancelAllRequests")]
        public static void PathFindingManager_CancelAllRequests() {
            if (PathFindingManager.__f_s_pathRequestQueue() == null) return;
            PathFindingManager.__f_s_cancelRequests() = true;
            while (!PathFindingManager.__f_s_pathRequestQueue().IsEmpty) Thread.Sleep(1);
            while (Interlocked.CompareExchange(ref PathFindingManager.__f_s_activeRequest(), 0, 0) != 0) Thread.Sleep(1);
            PathFindingManager.__f_s_cancelRequests() = false;
        }

        // Worker (ThreadPool work item, as in native): one search at a time until s_quitting. The catch and the
        // finally are native's own.
        [Restores(PFM, "ProcessPathRequestThread")]
        public static void PathFindingManager_ProcessPathRequestThread(PathFindingManager self, object o) {
            while (!PathFindingManager.__f_s_quitting()) {
                if (!PathFindingManager.__f_s_pathRequestQueue().TryDequeue(out PathFindingManager.PathingData data)) {
                    Thread.Sleep(1);
                    continue;
                }
                try {
                    PathFindingManager.PathResult result = data.Result;
                    PathFindingManager.PathStatus status = self.FindPath(data.FromNode, data.ToNode, data, out List<PathNode> path, true);
                    result.Status = status;
                    if (PathFindingManager.__f_s_cancelRequests()) {
                        result.Status = PathFindingManager.PathStatus.PROCESSING;
                        result.Path = null;
                        PathFindingManager.__f_s_pathRequestsAfterRebuild().Add(data);
                    } else {
                        result.Path = path;
                        result.MinDistance = data.MinDistance;
                        if (result.Path == null) {
                            var list = new List<PathNode>();
                            list.Add(data.FromNode);
                            result.Path = list;
                        } else {
                            result.Path.Insert(0, data.FromNode);
                        }
                        if (data.OnComplete != null) data.OnComplete(result);
                    }
                } catch (Exception e) {
                    Log.Error("Error while pathfinding, it's all over boys", null);
                    Debug.LogException(e);
                } finally {
                    Interlocked.Decrement(ref PathFindingManager.__f_s_activeRequest());
                }
            }
            PathFindingManager.__f_s_activeRequest() = 0;
            PathFindingManager.__f_s_pathRequestQueue() = null;
        }

        // A*: G/F/Closed/BestPathLink live on the shared PathNodes (hence one search at a time), every touched node is
        // remembered in ModifiedPathNodes and reset before returning. When the goal cannot be reached and
        // buildPartialPath is set, a second search runs to the pathable node that came closest and reports PARTIAL.
        [Restores(PFM, "FindPath")]
        public static PathFindingManager.PathStatus PathFindingManager_FindPath(PathFindingManager self, PathNode a_startNode, PathNode a_endNode,
            PathFindingManager.PathingData pathingData, out List<PathNode> a_pathOut, bool buildPartialPath) {
            if (PathFindingManager.__f_s_cancelRequests()) {
                pathingData.ResetModifiedPathNodes();
                a_pathOut = null;
                return PathFindingManager.PathStatus.FAIL;
            }
            pathingData.Open.Add(a_startNode);
            a_startNode.G = 0;
            PathingUtils.TryGetShortestDistance_PathFindingThread(a_startNode, a_endNode, out a_startNode.F);
            pathingData.ModifiedPathNodes.Add(a_startNode);
            if (buildPartialPath) {
                pathingData.closestNode = a_startNode;
                pathingData.closestDistance = a_startNode.F;
            }
            int minDistance = pathingData.MinDistance;
            while (pathingData.Open.Count > 0) {
                if (PathFindingManager.__f_s_cancelRequests()) {
                    pathingData.ResetModifiedPathNodes();
                    a_pathOut = null;
                    return PathFindingManager.PathStatus.FAIL;
                }
                PathNode current = self.NextBest(pathingData);
                Vector2Int delta = current.GridCoord - a_endNode.GridCoord;
                int dist = Math.Max(Math.Abs(delta.x), Math.Abs(delta.y));
                if (dist == minDistance && LevelIndexOf(ref current.LevelPosition) == LevelIndexOf(ref a_endNode.LevelPosition)) {
                    PathNode link = current.BestPathLink;
                    if (link == null || !link.HasCollision(current) || (link == a_startNode && link.HasFullyEnclosedCollider)) {
                        a_pathOut = self.BuildPath(current, pathingData);
                        pathingData.ResetModifiedPathNodes();
                        return buildPartialPath ? PathFindingManager.PathStatus.COMPLETE : PathFindingManager.PathStatus.PARTIAL;
                    }
                }
                pathingData.Open.Remove(current);
                current.Closed = true;
                pathingData.ModifiedPathNodes.Add(current);
                PathFilter finalFilter = pathingData.PathFilterFinalGoalOverride != PathFilter.NONE ? pathingData.PathFilterFinalGoalOverride : pathingData.PathFilter;
                List<PathNodeNeighbour> neighbours = (pathingData.PathFilter & PathFilter.ROAD_FLAGS) != 0
                    ? PathNode.__f_m_roadNeighbours(current)
                    : PathNode.__f_m_neighbours(current); // PathNode.GetNeighbours, inlined
                // a start node boxed in by colliders may leave through them, at a very high cost
                bool startEnclosed = current == a_startNode && current.HasFullyEnclosedCollider;
                foreach (PathNodeNeighbour n in neighbours) {
                    if (PathFindingManager.__f_s_cancelRequests()) {
                        pathingData.ResetModifiedPathNodes();
                        a_pathOut = null;
                        return PathFindingManager.PathStatus.FAIL;
                    }
                    PathFilter filter = pathingData.PathFilter;
                    PathNode node = n.PathNode;
                    if (!node.IsPathableType(node.Equals(a_endNode) ? finalFilter : filter)) continue;
                    if (node.Closed) continue;
                    bool collision = n.Collision;
                    if (!startEnclosed && !pathingData.IsVehicle && collision) continue;
                    int cost = n.CostToNeighbour + node.Cost;
                    if (pathingData.AllowPathRandomisation && node.CostRandomRange > 0)
                        cost += UnityEngine.Random.Range(0, node.CostRandomRange + 1);
                    if (startEnclosed && collision) cost = PathFindingManager.COST_SUPER_HEAVY;
                    int g = current.G + cost;
                    if (!pathingData.Open.Add(node) && g >= node.G) continue;
                    PathingUtils.TryGetShortestDistance_PathFindingThread(node, a_endNode, out int h);
                    if (buildPartialPath && h < pathingData.closestDistance && node.IsPathableType(finalFilter)) {
                        pathingData.closestDistance = h;
                        pathingData.closestNode = node;
                    }
                    node.BestPathLink = current;
                    node.G = g;
                    node.F = h + g;
                    pathingData.ModifiedPathNodes.Add(node);
                }
            }
            if (buildPartialPath && pathingData.closestNode != null) {
                PathNode closest = pathingData.closestNode;
                PathFilter filter = pathingData.PathFilter;
                PathFilter finalOverride = pathingData.PathFilterFinalGoalOverride;
                PathFindingManager.PathResult result = pathingData.Result;
                Action<PathFindingManager.PathResult> onComplete = pathingData.OnComplete;
                bool isVehicle = pathingData.IsVehicle;
                int minDist = pathingData.MinDistance;
                pathingData.ResetModifiedPathNodes();
                bool randomise = pathingData.AllowPathRandomisation;
                var partial = new PathFindingManager.PathingData();
                partial.PathFilter = filter;
                partial.PathFilterFinalGoalOverride = finalOverride;
                partial.AllowPathRandomisation = randomise;
                partial.Result = result;
                partial.OnComplete = onComplete;
                partial.IsVehicle = isVehicle;
                partial.MinDistance = minDist;
                return self.FindPath(a_startNode, closest, partial, out a_pathOut, false);
            }
            pathingData.ResetModifiedPathNodes();
            a_pathOut = null;
            return PathFindingManager.PathStatus.FAIL;
        }

        // Goal back to (excluding) the start node, reversed. The worker inserts the start node at index 0 afterwards.
        [Restores(PFM, "BuildPath")]
        public static List<PathNode> PathFindingManager_BuildPath(PathFindingManager self, PathNode a_currentNode, PathFindingManager.PathingData pathingData) {
            var path = new List<PathNode>();
            PathNode node = a_currentNode;
            while (node.BestPathLink != null) {
                path.Add(node);
                node = node.BestPathLink;
            }
            path.Reverse();
            return path;
        }

        [Restores(PFM, "NextBest")]
        public static PathNode PathFindingManager_NextBest(PathFindingManager self, PathFindingManager.PathingData pathingData) {
            int bestF = int.MaxValue;
            PathNode best = null;
            foreach (PathNode node in pathingData.Open) {
                if (node.F < bestF) {
                    best = node;
                    bestF = node.F;
                }
            }
            return best;
        }

        // Octile distance in path cost units.
        [Restores(PFM, "NodeDistance")]
        public static int PathFindingManager_NodeDistance(Vector2Int a_posA, Vector2Int a_posB) {
            int dx = Math.Abs(a_posA.x - a_posB.x);
            int dy = Math.Abs(a_posA.y - a_posB.y);
            int min = dx < dy ? dx : dy;
            return min * (PathFindingManager.COST_DIAGONAL - 2 * PathFindingManager.COST_STRAIGHT) + (dx + dy) * PathFindingManager.COST_STRAIGHT;
        }

        // Node list -> world path. Walkers keep 0.25 to one side of the cell centres (perpendicular to the step
        // direction) on every node but the last; the first entry becomes the exact start and the last the exact goal
        // (pulled back by MinDistance) when the search completed.
        [Restores(PFM, "InitialisePath")]
        public static void PathFindingManager_InitialisePath(PathFindingManager.PathResult a_result, MP_LevelPosition a_from, MP_LevelPosition a_to,
            ref List<MP_LevelPosition> a_path, bool a_updateStart, bool a_updateEnd) {
            if (a_result.Path != null && a_result.Path.Count > 0) {
                MP_MC mc = MP_MC.Components.Get(a_result.ActorId);
                PathNode prev = a_result.Path[0];
                MoveableModule source = mc.Source;
                for (int i = 0; i < a_result.Path.Count; i++) {
                    PathNode node = a_result.Path[i];
                    MP_LevelPosition position = node.LevelPosition;
                    if ((source.pathingAgentType & PathFilter.WALKABLE) != 0 && i < a_result.Path.Count - 1) {
                        Vector3 world = node.LevelPosition.WorldPosition;
                        Vector2Int step = node.GridCoord - prev.GridCoord;
                        prev = node;
                        float z = world.z;
                        if (step.x < 0) z -= 0.25f;
                        else if (step.x > 0) z += 0.25f;
                        float x = world.x;
                        if (step.y > 0) x -= 0.25f;
                        else if (step.y < 0) x += 0.25f;
                        position.Set(new Vector3(x, world.y, z)); // LevelPosition.Set(Vector3), inlined natively
                    }
                    a_path.Add(position);
                }
            }
            if (a_path.Count < 1) return;
            if (a_updateStart) a_path[0] = a_from;
            if (!a_updateEnd) return;
            if (a_result.Status != PathFindingManager.PathStatus.COMPLETE) return;
            MP_LevelPosition last = a_path[a_path.Count - 1];
            PathNode toNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref a_to);
            PathNode lastNode = GridManager.Instance.GetPathNodeFromLevelPosition(ref last);
            MP_LevelPosition end = a_to;
            if (toNode != lastNode) {
                if (a_result.MinDistance > 0f) {
                    Vector3 dir = (last.WorldPosition - a_to.WorldPosition).normalized;
                    Vector3 basePos = end.WorldPosition;
                    float d = a_result.MinDistance;
                    end.Set(new Vector3(d * dir.x + basePos.x, d * dir.y + basePos.y, d * dir.z + basePos.z)); // LevelPosition.Set(Vector3), inlined natively
                }
                if (GridManager.Instance.GetPathNodeFromLevelPosition(ref end) != lastNode) end = last;
            }
            if (a_path.Count >= 2) a_path[a_path.Count - 1] = end;
            else a_path.Add(end);
        }

        [Restores(PFM, "InitialisePathingComponent")]
        public static void PathFindingManager_InitialisePathingComponent(PathFindingManager.PathResult a_result) {
            PathingComponent pc = PathingComponent.Components.Get(a_result.ActorId);
            if (!pc.PathFinding) return;
            pc.StepIndex = -1;
            if (pc.Path != null) pc.Path.Clear();
            else pc.Path = new List<MP_LevelPosition>();
            pc.LastResultStatus = a_result.Status;
            PathFindingManager.InitialisePath(a_result, pc.From, pc.To, ref pc.Path, true, true);
            PathingComponent.Components.Commit(pc, true);
        }

        [Restores(PDATA, ".ctor")]
        public static void PathingData_Ctor(PathFindingManager.PathingData self) {
            self.Open = new HashSet<PathNode>();
            self.ModifiedPathNodes = new HashSet<PathNode>();
        }

        [Restores(PDATA, "ResetModifiedPathNodes")]
        public static void PathingData_ResetModifiedPathNodes(PathFindingManager.PathingData self) {
            foreach (PathNode node in self.ModifiedPathNodes) {
                node.G = 0;
                node.F = 0;
                node.Closed = false;
                node.BestPathLink = null;
            }
            self.ModifiedPathNodes.Clear();
        }

        [Restores(PRES, ".ctor")]
        public static void PathResult_Ctor(PathFindingManager.PathResult self, int a_actorId) {
            self.Path = new List<PathNode>();
            self.ActorId = a_actorId;
        }

        [Restores(PRES, "Reset")]
        public static void PathResult_Reset(PathFindingManager.PathResult self, int a_actorId) {
            self.ActorId = a_actorId;
            self.Path.Clear();
            self.Status = PathFindingManager.PathStatus.NONE;
        }

        // ================================================================ PathNode

        [Restores(PN, ".ctor")]
        public static void PathNode_Ctor(PathNode self) {
            PathNode.__f_m_neighbours(self) = new List<PathNodeNeighbour>();
            PathNode.__f_m_obstacles(self) = new List<int>();
        }

        [Restores(PN, "HasCollision")]
        public static bool PathNode_HasCollision(PathNode self, PathNode a_otherPathNode) {
            foreach (PathNodeNeighbour n in PathNode.__f_m_neighbours(self))
                if (n.PathNode == a_otherPathNode) return n.Collision;
            return false;
        }

        [Restores(PN, "ClearCollision")]
        public static void PathNode_ClearCollision(PathNode self) {
            for (int i = 0; i < PathNode.__f_m_neighbours(self).Count; i++) {
                List<PathNodeNeighbour> list = PathNode.__f_m_neighbours(self);
                PathNodeNeighbour n = list[i];
                n.Collision = false;
                list[i] = n;
            }
            PathNode.__f_m_numCollisions(self) = 0;
        }

        [Restores(PN, "AddCollision")]
        public static void PathNode_AddCollision(PathNode self, PathNode a_pathNode) {
            List<PathNodeNeighbour> list = PathNode.__f_m_neighbours(self);
            int count = list.Count;
            for (int i = 0; i < count; i++) {
                PathNodeNeighbour n = list[i];
                if (n.PathNode != a_pathNode || n.Collision) continue;
                n.Collision = true;
                list[i] = n;
                PathNode.__f_m_numCollisions(self)++;
                return;
            }
        }

        [Restores(PN, "RemoveCollision")]
        public static bool PathNode_RemoveCollision(PathNode self, PathNode a_pathNode) {
            List<PathNodeNeighbour> list = PathNode.__f_m_neighbours(self);
            int count = list.Count;
            for (int i = 0; i < count; i++) {
                PathNodeNeighbour n = list[i];
                if (n.PathNode != a_pathNode || !n.Collision) continue;
                n.Collision = false;
                list[i] = n;
                PathNode.__f_m_numCollisions(self)--;
                return true;
            }
            return false;
        }

        [Restores(PN, "get_HasFullyEnclosedCollider")]
        public static bool PathNode_get_HasFullyEnclosedCollider(PathNode self) {
            if (PathNode.__f_m_numCollisions(self) >= 8) return true;
            foreach (PathNodeNeighbour n in PathNode.__f_m_neighbours(self))
                if (!n.Collision) return false;
            return true;
        }

        [Restores(PN, "ToString")]
        public static string PathNode_ToString(PathNode self) => string.Format("{0}:{1}", self.LevelPosition, self.GridCoord);

        [Restores(PN, "AddObstacle")]
        public static void PathNode_AddObstacle(PathNode self, int a_actorId) {
            List<int> obstacles = PathNode.__f_m_obstacles(self);
            if (obstacles.Count != 0 && obstacles.Contains(a_actorId)) return;
            obstacles.Add(a_actorId);
            Interlocked.Increment(ref PathNode.__f_m_obstacleCount(self));
        }

        [Restores(PN, "RemoveObstacle")]
        public static void PathNode_RemoveObstacle(PathNode self, int a_actorId) {
            if (PathNode.__f_m_obstacles(self).Remove(a_actorId)) Interlocked.Decrement(ref PathNode.__f_m_obstacleCount(self));
        }

        [Restores(PN, "get_ObstacleCount")]
        public static int PathNode_get_ObstacleCount(PathNode self) => Interlocked.CompareExchange(ref PathNode.__f_m_obstacleCount(self), 0, 0);

        [Restores(PN, "AllocateRoadInfo")]
        public static void PathNode_AllocateRoadInfo(PathNode self) => PathNode.__f_m_roadNeighbours(self) = new List<PathNodeNeighbour>();

        [Restores(PN, "GetNeighbours")]
        public static List<PathNodeNeighbour> PathNode_GetNeighbours(PathNode self, PathFilter pathFilter) =>
            (pathFilter & PathFilter.ROAD_FLAGS) != 0 ? PathNode.__f_m_roadNeighbours(self) : PathNode.__f_m_neighbours(self);

        [Restores(PN, "get_Neighbours")]
        public static List<PathNodeNeighbour> PathNode_get_Neighbours(PathNode self) => PathNode.__f_m_neighbours(self);

        [Restores(PN, "GetRoadNeighbours")]
        public static List<PathNodeNeighbour> PathNode_GetRoadNeighbours(PathNode self) => PathNode.__f_m_roadNeighbours(self);

        // Pathable for an agent type: no obstacle on the node, at least one neighbour in the matching list
        // (road list for road filters) and the terrain allows one of the agent's flags.
        [Restores(PN, "IsPathableType")]
        public static bool PathNode_IsPathableType(PathNode self, PathFilter pathFilter) {
            if (Interlocked.CompareExchange(ref PathNode.__f_m_obstacleCount(self), 0, 0) > 0) return false;
            List<PathNodeNeighbour> list = (pathFilter & PathFilter.ROAD_FLAGS) != 0 ? PathNode.__f_m_roadNeighbours(self) : PathNode.__f_m_neighbours(self);
            if (list == null || list.Count == 0) return false;
            return (self.AllowedPathingAgents & pathFilter) != 0;
        }

        [Restores(PN, "IsNeighbourDiagonal")]
        public static bool PathNode_IsNeighbourDiagonal(PathNode self, PathNode a_node) {
            if (self.GridCoord.x == a_node.GridCoord.x) return false;
            return self.GridCoord.y != a_node.GridCoord.y;
        }

        [Restores(PN, "AddNeighbour")]
        public static void PathNode_AddNeighbour(PathNode self, PathNode a_node) => self.AddNeighbourInternal(a_node, PathNode.__f_m_neighbours(self), -1);

        [Restores(PN, "RemoveNeighbour")]
        public static void PathNode_RemoveNeighbour(PathNode self, PathNode a_node) {
            if (a_node == null) return;
            for (int i = 0; i < PathNode.__f_m_neighbours(self).Count; i++) {
                if (PathNode.__f_m_neighbours(self)[i].PathNode == a_node) PathNode.__f_m_neighbours(self).RemoveAt(i);
            }
        }

        [Restores(PN, "ClearNeighbours")]
        public static void PathNode_ClearNeighbours(PathNode self) {
            if (PathNode.__f_m_neighbours(self) != null) PathNode.__f_m_neighbours(self).Clear();
            if (PathNode.__f_m_roadNeighbours(self) != null) PathNode.__f_m_roadNeighbours(self).Clear();
        }

        [Restores(PN, "ClearRoadNeighbours")]
        public static void PathNode_ClearRoadNeighbours(PathNode self) {
            if (PathNode.__f_m_roadNeighbours(self) != null) PathNode.__f_m_roadNeighbours(self).Clear();
        }

        [Restores(PN, "HasNeighbour")]
        public static bool PathNode_HasNeighbour(PathNode self, PathNode node) {
            if (node == null) return false;
            foreach (PathNodeNeighbour n in PathNode.__f_m_neighbours(self))
                if (n.PathNode == node) return true;
            return false;
        }

        [Restores(PN, "AddRoadNeighbour")]
        public static void PathNode_AddRoadNeighbour(PathNode self, PathNode a_node, int a_overrideCost) {
            if (PathNode.__f_m_roadNeighbours(self) == null) self.AllocateRoadInfo();
            self.AddNeighbourInternal(a_node, PathNode.__f_m_roadNeighbours(self), a_overrideCost);
        }

        [Restores(PN, "HasRoadNeighbour")]
        public static bool PathNode_HasRoadNeighbour(PathNode self, PathNode node) {
            foreach (PathNodeNeighbour n in PathNode.__f_m_roadNeighbours(self))
                if (n.PathNode == node) return true;
            return false;
        }

        // Edge cost: COST_STRAIGHT / COST_DIAGONAL on the same level, 0 across levels (grid links), or the override.
        [Restores(PN, "AddNeighbourInternal")]
        public static void PathNode_AddNeighbourInternal(PathNode self, PathNode a_node, List<PathNodeNeighbour> neighbours, int a_overrideCost) {
            int cost;
            if (a_overrideCost >= 0) cost = a_overrideCost;
            else if (LevelIndexOf(ref a_node.LevelPosition) != LevelIndexOf(ref self.LevelPosition)) cost = 0;
            else if (self.GridCoord.x == a_node.GridCoord.x || self.GridCoord.y == a_node.GridCoord.y) cost = PathFindingManager.COST_STRAIGHT;
            else cost = PathFindingManager.COST_DIAGONAL;
            neighbours.Add(new PathNodeNeighbour { PathNode = a_node, CostToNeighbour = cost, Collision = false });
        }

        // ================================================================ PathNodeNeighbour

        [Restores(PNN, "CanPath")]
        public static bool PathNodeNeighbour_CanPath(ref PathNodeNeighbour self, PathFilter pathingAgent) => self.PathNode.IsPathableType(pathingAgent);

        [Restores(PNN, "get_Cost")]
        public static int PathNodeNeighbour_get_Cost(ref PathNodeNeighbour self) => self.PathNode.Cost + self.CostToNeighbour;

        [Restores(PNN, "get_CostWithPotentialRandomRange")]
        public static int PathNodeNeighbour_get_CostWithPotentialRandomRange(ref PathNodeNeighbour self) {
            int cost = self.PathNode.Cost + self.CostToNeighbour;
            if (self.PathNode.CostRandomRange <= 0) return cost;
            return UnityEngine.Random.Range(0, self.PathNode.CostRandomRange + 1) + cost;
        }

        // ================================================================ PathGrid

        [Restores(PG, ".ctor")]
        public static void PathGrid_Ctor(PathGrid self, int a_width, int a_height) {
            PathGrid.__f_m_gridLinks(self) = new List<PathGridLink>();
            self.RoadIntersections = new List<RoadNetwork.RoadIntersection>();
            self.Width = a_width;
            self.Height = a_height;
            PathGrid.__f_m_nodes(self) = new PathNode[a_width * a_height];
        }

        [Restores(PG, "get_Nodes")]
        public static PathNode[] PathGrid_get_Nodes(PathGrid self) => PathGrid.__f_m_nodes(self);

        [Restores(PG, "get_GridLinks")]
        public static List<PathGridLink> PathGrid_get_GridLinks(PathGrid self) => PathGrid.__f_m_gridLinks(self);

        [Restores(PG, "IsLastLink")]
        public static bool PathGrid_IsLastLink(PathGrid self, int a_cellIndex) {
            List<PathGridLink> links = PathGrid.__f_m_gridLinks(self);
            if (links.Count != 1) return false;
            PathGridLink link = links[0];
            if (link.From.Grid == self && link.From.CellIndex == a_cellIndex) return true;
            return link.To.Grid == self && link.To.CellIndex == a_cellIndex;
        }

        [Restores(PG, "AddPathGridLink")]
        public static void PathGrid_AddPathGridLink(PathGrid self, PathNode a_from, PathNode a_to) {
            if (self.HasLink(a_from, a_to)) return;
            PathGrid.__f_m_gridLinks(self).Add(new PathGridLink { From = a_from, To = a_to });
            a_from.AddNeighbourInternal(a_to, PathNode.__f_m_neighbours(a_from), -1); // PathNode.AddNeighbour, inlined
        }

        [Restores(PG, "HasLink")]
        public static bool PathGrid_HasLink(PathGrid self, PathNode a_from, PathNode a_to) {
            foreach (PathGridLink link in PathGrid.__f_m_gridLinks(self)) {
                if (link.From == a_from && link.To == a_to) return true;
                if (link.To == a_from && link.From == a_to) return true;
            }
            return false;
        }

        [Restores(PG, "ClearLinks")]
        public static void PathGrid_ClearLinks(PathGrid self) {
            foreach (PathGridLink link in PathGrid.__f_m_gridLinks(self)) {
                PathNode from = link.From;
                PathNode to = link.To;
                // PathNode.RemoveNeighbour(to), inlined
                if (to == null) continue;
                for (int i = 0; i < PathNode.__f_m_neighbours(from).Count; i++) {
                    if (PathNode.__f_m_neighbours(from)[i].PathNode == to) PathNode.__f_m_neighbours(from).RemoveAt(i);
                }
            }
            PathGrid.__f_m_gridLinks(self).Clear();
        }

        [Restores(PG, "GetNode")]
        public static PathNode PathGrid_GetNodeXY(PathGrid self, int x, int y) {
            if (x < 0 || x >= self.Width || y < 0 || y >= self.Height) return null;
            return PathGrid.__f_m_nodes(self)[y * self.Width + x];
        }

        [Restores(PG, "GetNode")]
        public static PathNode PathGrid_GetNodeCoord(PathGrid self, Vector2Int coord) {
            if (coord.x < 0 || coord.x >= self.Width || coord.y < 0 || coord.y >= self.Height) return null;
            return PathGrid.__f_m_nodes(self)[coord.y * self.Width + coord.x];
        }

        [Restores(PG, "GetNode")]
        public static PathNode PathGrid_GetNodeIndex(PathGrid self, int index) => PathGrid.__f_m_nodes(self)[index];

        [Restores(PG, "IsValidIndex")]
        public static bool PathGrid_IsValidIndex(PathGrid self, int index) => index >= 0 && index < PathGrid.__f_m_nodes(self).Length;

        [Restores(PG, "IsValidCoords")]
        public static bool PathGrid_IsValidCoords(PathGrid self, int x, int y) => x >= 0 && x < self.Width && y >= 0 && y < self.Height;

        [Restores(PG, "SetNode")]
        public static void PathGrid_SetNode(PathGrid self, int x, int y, PathNode node) => PathGrid.__f_m_nodes(self)[y * self.Width + x] = node;

        [Restores(PG, "ToIndex")]
        public static int PathGrid_ToIndex(PathGrid self, int x, int y) => x + y * self.Width;

        // ================================================================ PathingUtils (search heuristic)

        [Restores(PU, ".cctor")]
        public static void PathingUtils_Cctor() {
            PathingUtils.__f_s_profilerMarker_CalcShortestDistance() = new ProfilerMarker("CalcShortestDistance");
            PathingUtils.__f_s_profilerMarker_TryCalcShortestDistance() = new ProfilerMarker("TryGetShortestDistance");
            PathingUtils.__f_s_pathingThreadPathData() = new PathingUtils.PathData();
            PathingUtils.__f_s_mainThreadPathData() = new PathingUtils.PathData();
        }

        [Restores(PU, "Reset")]
        public static void PathingUtils_Reset() {
            PathingUtils.PathData threadData = PathingUtils.__f_s_pathingThreadPathData();
            if (threadData != null) threadData.ClearAll();
            PathingUtils.PathData mainData = PathingUtils.__f_s_mainThreadPathData();
            if (mainData != null) mainData.ClearAll();
        }

        // Marks every cached link-to-link distance as stale (-2): it is recomputed on its next use.
        [Restores(PU, "ClearDistanceCache")]
        public static void PathingUtils_ClearDistanceCache() {
            PathingUtils.PathData threadData = PathingUtils.__f_s_pathingThreadPathData();
            if (threadData != null && threadData.DistanceToOtherGridLinksCache != null)
                foreach (PathingUtils.NodeToNodeDistance d in threadData.DistanceToOtherGridLinksCache.Values) d.Distance = -2;
            PathingUtils.PathData mainData = PathingUtils.__f_s_mainThreadPathData();
            if (mainData != null && mainData.DistanceToOtherGridLinksCache != null)
                foreach (PathingUtils.NodeToNodeDistance d in mainData.DistanceToOtherGridLinksCache.Values) d.Distance = -2;
        }

        [Restores(PU, "TryGetShortestDistance_PathFindingThread")]
        public static bool PathingUtils_TryGetShortestDistance_PathFindingThread(PathNode a_nodeA, PathNode a_nodeB, out int a_distance) =>
            PathingUtils.TryGetShortestDistance(a_nodeA, a_nodeB, out a_distance, PathingUtils.__f_s_pathingThreadPathData());

        [Restores(PU, "TryGetShortestDistance")]
        public static bool PathingUtils_TryGetShortestDistance(PathNode a_nodeA, PathNode a_nodeB, out int a_distance) =>
            PathingUtils.TryGetShortestDistance(a_nodeA, a_nodeB, out a_distance, PathingUtils.__f_s_mainThreadPathData());

        // Lower bound between two nodes: the octile distance on the same grid, or the best route through one grid link
        // of each grid (link-to-link distances are cached per PathData). 0xCCCCCCC and false when neither exists.
        [Restores(PU, "TryGetShortestDistance")]
        public static bool PathingUtils_TryGetShortestDistanceData(PathNode a_nodeA, PathNode a_nodeB, out int a_distance, PathingUtils.PathData a_data) {
            using (PathingUtils.__f_s_profilerMarker_TryCalcShortestDistance().Auto()) {
                bool found = false;
                int best = 0xCCCCCCC;
                if (a_nodeA.Grid == a_nodeB.Grid) {
                    best = PathFindingManager.NodeDistance(a_nodeA.GridCoord, a_nodeB.GridCoord);
                    found = true;
                }
                PathGrid gridB = a_nodeB.Grid;
                foreach (PathGridLink linkA in PathGrid.__f_m_gridLinks(a_nodeA.Grid)) {
                    PathNode fromA = linkA.From;
                    int toLinkA = PathFindingManager.NodeDistance(a_nodeA.GridCoord, fromA.GridCoord);
                    if (toLinkA < 0 || toLinkA > best) continue;
                    foreach (PathGridLink linkB in PathGrid.__f_m_gridLinks(gridB)) {
                        PathNode fromB = linkB.From;
                        PathingUtils.NodePair pair = fromA.CellIndex < fromB.CellIndex
                            ? new PathingUtils.NodePair { a = fromA, b = fromB }
                            : new PathingUtils.NodePair { a = fromB, b = fromA };
                        int between;
                        if (a_data.DistanceToOtherGridLinksCache.TryGetValue(pair, out PathingUtils.NodeToNodeDistance cached)) {
                            if (cached.Distance == -2) {
                                between = PathingUtils.GetShortestDistanceSlow(fromA, fromB, a_data);
                                cached.Distance = between;
                            } else {
                                between = cached.Distance;
                            }
                        } else {
                            between = PathingUtils.GetShortestDistanceSlow(fromA, fromB, a_data);
                            a_data.DistanceToOtherGridLinksCache[pair] = new PathingUtils.NodeToNodeDistance(between) { Distance = between };
                        }
                        if (between < 0) continue;
                        int total = between + toLinkA;
                        if (total > best) continue;
                        int fromLinkB = PathFindingManager.NodeDistance(fromB.GridCoord, a_nodeB.GridCoord);
                        if (fromLinkB < 0) continue;
                        total += fromLinkB;
                        if (total >= best) continue;
                        best = total;
                        found = true;
                    }
                }
                a_distance = best;
                return found;
            }
        }

        [Restores(PUD, ".ctor")]
        public static void PathData_Ctor(PathingUtils.PathData self) {
            self.Queue = new Core.Types.PriorityQueue<PathGridLink, int>();
            self.From = new PathGridLink();
            self.To = new PathGridLink();
            self.Distances = new Dictionary<PathGridLink, int>();
            self.DistanceToOtherGridLinksCache = new Dictionary<PathingUtils.NodePair, PathingUtils.NodeToNodeDistance>();
        }

        [Restores(PUD, "Clear")]
        public static void PathData_Clear(PathingUtils.PathData self) {
            self.Queue.Clear();
            self.Distances.Clear();
        }

        [Restores(PUD, "ClearAll")]
        public static void PathData_ClearAll(PathingUtils.PathData self) {
            self.Clear();
            self.DistanceToOtherGridLinksCache.Clear();
            self.From.From = null;
            self.From.To = null;
            self.To.From = null;
            self.To.To = null;
        }

        [Restores(PUD, "Set")]
        public static void PathData_Set(PathingUtils.PathData self, PathNode a_nodeA, PathNode a_nodeB) {
            self.From.From = a_nodeA;
            self.From.To = a_nodeA;
            self.To.From = a_nodeB;
            self.To.To = a_nodeB;
            self.Distances[self.From] = 0;
            self.Queue.Enqueue(self.From, 0);
        }

        [Restores(PUP, "Equals")]
        public static bool NodePair_Equals(ref PathingUtils.NodePair self, PathingUtils.NodePair other) => Equals(self.a, other.a) && Equals(self.b, other.b);

        [Restores(PUP, "Equals")]
        public static bool NodePair_EqualsObject(ref PathingUtils.NodePair self, object obj) =>
            obj is PathingUtils.NodePair other && Equals(self.a, other.a) && Equals(self.b, other.b);

        [Restores(PUP, "GetHashCode")]
        public static int NodePair_GetHashCode(ref PathingUtils.NodePair self) => HashCode.Combine(self.a, self.b);

        [Restores("Core.Grids.Pathing.PathingUtils/NodeToNodeDistance", ".ctor")]
        public static void NodeToNodeDistance_Ctor(PathingUtils.NodeToNodeDistance self, int a_distance) => self.Distance = a_distance;

        // ================================================================ grid side of the search

        // Creates the PathGrid and one PathNode per cell (terrain data comes from Grid.UpdateDirtyCell(FULL_UPDATE));
        // neighbours are linked later, by Grid.UpdateNeighbours from GridManager.DoLateUpdate.
        [Restores("Core.Grids.GridManager/Grid", "GeneratePathNodes")]
        public static void Grid_GeneratePathNodes(GridManager.Grid self) {
            var pathGrid = new PathGrid(self.Width, self.Height);
            pathGrid.Grid = self;
            self.PathGrid = pathGrid;
            for (int x = 0; x < self.Width; x++) {
                for (int y = 0; y < self.Height; y++) {
                    var node = new PathNode();
                    node.GridCoord = new Vector2Int(x, y);
                    node.CellIndex = y * self.Width + x;
                    node.Grid = self.PathGrid;
                    self.PathGrid.SetNode(x, y, node);
                    GridHelper.GetIndexForCoordinates(self, node.GridCoord, out int index);
                    self.UpdateDirtyCell(new Grid2D<GridCell>.CellUpdateInfo {
                        Index = index,
                        UpdateMode = Grid2D<GridCell>.UpdateCellMode.FULL_UPDATE
                    });
                    node.LevelPosition = new MP_LevelPosition(new Vector3(node.GridCoord.x + 0.5f, 0f, node.GridCoord.y + 0.5f), Vector3.zero, Grid2D.__f_m_level(self));
                }
            }
        }

        [Restores("Core.Grids.GridManager", "get_PathFinding")]
        public static PathFindingManager GridManager_get_PathFinding(GridManager self) => self.m_pathFinding;

        // The path node of the cell under a level position; null off the grid or when the level has no grid.
        [Restores("Core.Grids.GridManager", "GetPathNodeFromLevelPosition")]
        public static PathNode GridManager_GetPathNodeFromLevelPosition(GridManager self, ref MP_LevelPosition a_levelPos) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref a_levelPos)];
            if (grid == null) return null;
            Vector3 world = a_levelPos.WorldPosition;
            int index = -1;
            if (world.x >= 0f && world.x < grid.Width && world.z >= 0f && world.z < grid.Height) index = (int)world.z * grid.Width + (int)world.x;
            PathNode[] nodes = PathGrid.__f_m_nodes(grid.PathGrid);
            if (index < 0 || index >= nodes.Length) return null;
            return nodes[index];
        }

        // The actor set of the cell under a level position (the live set, not a copy); null off the grid.
        [Restores("Core.Grids.GridManager", "GetActorsAtPos")]
        public static HashSet<int> GridManager_GetActorsAtPos(GridManager self, ref MP_LevelPosition pos) {
            GridManager.Grid grid = self.m_indexToGrid[LevelIndexOf(ref pos)];
            if (grid == null) return null;
            Vector3 world = pos.WorldPosition;
            if (!(world.x >= 0f && world.x < grid.Width && world.z >= 0f && world.z < grid.Height)) return null;
            int index = (int)world.z * grid.Width + (int)world.x;
            if (index < 0 || index >= grid.TotalCells) return null;
            return Grid2D<GridCell>.__f_m_cells(grid)[index].Actors;
        }

        // ================================================================ RoutingSystem: the tick shell only
        // RoutingSystem.TickInternal is the only native caller of PathFindingManager.UpdatePendingRequests. The route
        // logic itself (ProcessRoute and everything below it) is not restored: ProcessRoute stays a placeholder, so
        // nothing is committed here yet.

        [Restores(RS, ".cctor")]
        public static void RoutingSystem_Cctor() {
            SetStaticReadonly(typeof(RoutingSystem), "PartialPathMaxDistanceDefault", 0);
            RoutingSystem.__f_MinWaitingForRepathTime() = 5f;
        }

        [Restores(RS, ".ctor")]
        public static void RoutingSystem_Ctor(RoutingSystem self) {
            // base("Routing"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Routing";
            self.ProfileMarker = new ProfilerMarker("Routing System");
        }

        [Restores(RS, "get_Components")]
        public static ComponentCollection<RoutingSystem.Component> RoutingSystem_get_Components() => RoutingSystem.Component.Components;

        [Restores(RS, "TickInternal")]
        public static void RoutingSystem_TickInternal(RoutingSystem self) {
            PathFindingManager.UpdatePendingRequests();
            self.Data.ActorCache.Clear();
            RoutingSystem.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                RoutingSystem.Component route = RoutingSystem.Component.Components.Get(actorId);
                if (route.Status == RoutingSystem.Component.ERouteStatus.None) continue;
                if (VehicleSystem.Instance.IsVehicleMovingInBuildMode(actorId)) continue;
                self.ProcessRoute(ref route, out bool changed);
                if (changed) RoutingSystem.Component.Components.Commit(route, true);
            }
        }
    }
}

namespace GGT.Recovery.States {
    // Per-grid path-node graph build of Core.Grids.GridManager.Grid: dirty cell -> PathNode filter/cost,
    // neighbour lists (cardinal + diagonal), footprint edge collisions between nodes, road rebuild entry.
    // Runs on the main thread from GridManager.DoLateUpdate.
    public static class RestoredMovePathingGridGraph {
        const string GG_GRID = "Core.Grids.GridManager/Grid";

        // ---------------------------------------------------------------- shared inlines

        // PathGrid.GetNode(x, y) as native inlines it: IsValidCoords ? m_nodes[y * Width + x] : null.
        static PathNode GG_Node(PathGrid a_grid, int a_x, int a_y) {
            if (a_x < 0 || a_x >= a_grid.Width || a_y < 0 || a_y >= a_grid.Height) return null;
            return PathGrid.__f_m_nodes(a_grid)[a_y * a_grid.Width + a_x];
        }

        // LevelPosition.get_WorldPosition as native inlines it.
        static Vector3 GG_WorldPosition(ref GG_PosC a_pos) {
            ref GG_LevelPosition lp = ref GG_PosC.__f_m_levelPosition(ref a_pos);
            return GG_LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? GG_LevelPosition.__bf_RawWorldPosition(ref lp)
                : GG_LevelPosition.__bf_RotatedWorldPosition(ref lp);
        }

        // Inlined body of PathNode.ClearCollision(): every neighbour entry loses its Collision flag.
        static void GG_ClearCollision(PathNode a_node) {
            List<PathNodeNeighbour> neighbours = PathNode.__f_m_neighbours(a_node);
            for (int i = 0; i < neighbours.Count; i++) {
                PathNodeNeighbour neighbour = neighbours[i];
                neighbour.Collision = false;
                neighbours[i] = neighbour;
            }
            PathNode.__f_m_numCollisions(a_node) = 0;
        }

        // Shared by UpdateNeighbours / UpdateCollision: remember which neighbour links carried a collision
        // before the neighbour list is rebuilt.
        static void GG_StashCollisions(GridManager.Grid self, PathNode a_node) {
            Dictionary<PathNode, List<PathNode>> scratch = GridManager.Grid.__f_m_collisionsScratch(self);
            foreach (PathNodeNeighbour neighbour in PathNode.__f_m_neighbours(a_node)) {
                if (!neighbour.Collision) continue;
                if (!scratch.TryGetValue(a_node, out List<PathNode> collided)) {
                    collided = new List<PathNode>();
                    scratch[a_node] = collided;
                }
                collided.Add(neighbour.PathNode);
            }
        }

        // Shared by UpdateNeighbours / UpdateCollision: put the Collision flag back on the rebuilt links.
        static void GG_RestoreCollisions(GridManager.Grid self) {
            foreach (KeyValuePair<PathNode, List<PathNode>> entry in GridManager.Grid.__f_m_collisionsScratch(self)) {
                List<PathNode> collided = entry.Value;
                List<PathNodeNeighbour> neighbours = PathNode.__f_m_neighbours(entry.Key);
                for (int i = 0; i < neighbours.Count; i++) {
                    PathNodeNeighbour neighbour = neighbours[i];
                    foreach (PathNode node in collided) {
                        if (neighbour.PathNode == node) {
                            neighbour.Collision = true;
                            break;
                        }
                    }
                    neighbours[i] = neighbour;
                }
            }
        }

        // Shared by both actor passes of UpdateCollision: collect the actors of a cell, skipping the ones
        // whose root actor is a ghost in create mode (placement preview).
        static void GG_CollectCellActors(GridManager.Grid self, PathNode a_node, HashSet<int> a_actors) {
            HashSet<int> cellActors = GridCell.__bf_Actors(ref Grid2D<GridCell>.__f_m_cells(self)[a_node.CellIndex]);
            foreach (int actorId in cellActors) {
                int rootId = Actor.GetRootActor(actorId);
                if (GhostingModule.Component.Components.TryGet(rootId, out GhostingModule.Component ghost) && ghost.IsCreateMode) continue;
                a_actors.Add(actorId);
            }
        }

        // ---------------------------------------------------------------- dirty cells

        static bool s_gg_warnedVegetation;

        [Restores(GG_GRID, "UpdateDirtyCell")]
        public static void Grid_UpdateDirtyCell(GridManager.Grid self, GG_CellInfo a_updateCellInfo) {
            int index = a_updateCellInfo.Index;
            self.TryGetCellAtIndex(index, out GridCell cell);

            if (a_updateCellInfo.UpdateMode == GG_CellMode.FULL_UPDATE) {
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[index];
                TerrainType terrain = GridCell.__bf_Terrain(ref cell);
                // TerrainType.AllowedPathingAgents / WalkCost / WalkCostRandomRange are inlined field reads.
                node.AllowedPathingAgents = terrain.m_allowedPathingAgents;
                if ((terrain.m_allowedPathingAgents & (PathFilter.ROAD | PathFilter.GARAGE_PATH)) != 0) node.AllocateRoadInfo();
                node.Cost = terrain.m_walkCost;
                node.CostRandomRange = terrain.m_walkCostRandomRange;

                foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                    GG_PosC pos = GG_PosC.Components.Get(actorId);
                    pos.ResampleY(false);
                    GG_PosC.Components.Commit(pos, true);

                    if (node.AllowedPathingAgents == PathFilter.NONE) continue;

                    // Native reads the module-level static getters (PathCollisionModule.Components, ...);
                    // they return the same Component.Components collections.
                    if (PathCollisionModule.Component.Components.TryGet(actorId, out PathCollisionModule.Component pathCollision) && pathCollision.Source != null) {
                        if (pathCollision.Source.OverridePathCosts > 0) {
                            node.Cost = pathCollision.Source.OverridePathCosts;
                        } else {
                            // A path-collision actor without a cost override blocks the cell for everyone.
                            node.AllowedPathingAgents = PathFilter.NONE;
                            break;
                        }
                    }

                    if (!FootprintModule.Component.Components.TryGet(actorId, out FootprintModule.Component footprint)) continue;
                    if (footprint.Source == null) continue;
                    List<FootprintModule.FootprintData<int>> costs = footprint.Source.Costs;
                    if (costs == null) continue;

                    Vector3 worldPos = GG_WorldPosition(ref pos);
                    int originX = Mathf.FloorToInt(worldPos.x);
                    int originY = Mathf.FloorToInt(worldPos.z);
                    if (originX < 0 || originX >= self.Width || originY < 0 || originY >= self.Height) continue;

                    for (int i = 0; i < costs.Count; i++) {
                        int cost = costs[i].Data;
                        if (cost == 0) continue;
                        Vector2Int offset = costs[i].Coordinate;
                        Vector2Int cellCoord = GridCell.__bf_Coordinates(ref cell);
                        if (offset.x + originX == cellCoord.x && offset.y + originY == cellCoord.y) node.Cost += cost;
                    }
                }
            } else {
                foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                    GG_PosC pos = GG_PosC.Components.Get(actorId);
                    pos.ResampleY(false);
                    GG_PosC.Components.Commit(pos, true);
                }
            }

            cell.UpdateRadiosityParams();

            // approx: native dereferences VegetationSystem.Instance.m_rules.m_rules unconditionally (a missing
            // system or rules asset is a NullReferenceException there). Here a missing system only skips the
            // vegetation removal step (logged once), so the path graph still gets built in this export.
            VegetationSystem vegetation = VegetationSystem.Instance;
            VegetationRules rules = vegetation != null ? VegetationSystem.__f_m_rules(vegetation) : null;
            if (rules != null && rules.m_rules != null) {
                VegetationRules.Rule[] ruleList = rules.m_rules;
                for (int i = 0; i < ruleList.Length; i++) {
                    VegetationRules.Rule rule = ruleList[i];
                    if (!((IList)rule.TerrainTypes).Contains(GridCell.__bf_Terrain(ref cell))) rules.TryRemove(rule, cell);
                }
            } else if (!s_gg_warnedVegetation) {
                s_gg_warnedVegetation = true;
                Debug.LogWarning("[Recovery] Grid.UpdateDirtyCell: VegetationSystem.Instance or its rules are missing; vegetation removal skipped.");
            }

            Grid2D<GridCell>.__f_m_cells(self)[index] = cell;
            GridManager.Instance.OnCellUpdated?.Invoke(Grid2D.__f_m_level(self), index);
        }

        [Restores(GG_GRID, "HasFullyUpdateDirtyCell")]
        public static bool Grid_HasFullyUpdateDirtyCell(GridManager.Grid self) {
            if (self.DirtyCells.Count > 0) {
                foreach (GG_CellInfo info in self.DirtyCells) {
                    if (info.UpdateMode == GG_CellMode.FULL_UPDATE) return true;
                }
            }
            return false;
        }

        [Restores(GG_GRID, "ClearDirtyCells")]
        public static void Grid_ClearDirtyCells(GridManager.Grid self) => self.DirtyCells.Clear();

        [Restores(GG_GRID, "UpdateDirtyCells")]
        public static void Grid_UpdateDirtyCells(GridManager.Grid self) {
            if (self.DirtyCells.Count <= 0) return;
            self.OnBeforeUpdateDirtyCells?.Invoke(self, self.DirtyCells);
            using (GridManager.Grid.__f_updateDirtyCells(self).Auto()) {
                foreach (GG_CellInfo info in self.DirtyCells) self.UpdateDirtyCell(info);
            }
        }

        [Restores(GG_GRID, "IsDirty")]
        public static bool Grid_IsDirty(GridManager.Grid self) => self.DirtyCells.Count > 0;

        // ---------------------------------------------------------------- neighbours

        [Restores(GG_GRID, "AddNeighbour")]
        public static void Grid_AddNeighbour(GridManager.Grid self, PathNode a_node, int a_x, int a_y, List<PathNode> a_requiredWalkableNodes, bool a_checkDiagonals) {
            PathNode other = GG_Node(self.PathGrid, a_x, a_y);
            if (a_node.HasNeighbour(other)) return;
            if (other == null) return;
            if (a_checkDiagonals) {
                if (!self.CanPathDiagonally(a_node)) return;
                if (!self.CanPathDiagonally(other)) return;
            }
            if (a_requiredWalkableNodes != null) {
                foreach (PathNode required in a_requiredWalkableNodes) {
                    if (required != null && !required.IsPathableType(PathFilter.WALKABLE)) return;
                }
            }
            if ((other.AllowedPathingAgents & a_node.AllowedPathingAgents & PathFilter.WALKABLE) == 0) return;
            // Inlined PathNode.AddNeighbour(other).
            a_node.AddNeighbourInternal(other, PathNode.__f_m_neighbours(a_node), -1);
        }

        [Restores(GG_GRID, "CanPathDiagonally")]
        public static bool Grid_CanPathDiagonally(GridManager.Grid self, PathNode a_node) {
            List<int> actors = GridManager.m_actorsCache;
            actors.Clear();
            GridManager.Instance.GetActorsAtPathNode(a_node, actors, typeof(FootprintModule.Component));
            foreach (int actorId in GridManager.m_actorsCache) {
                if (!FootprintModule.Component.Components.TryGet(actorId, out FootprintModule.Component footprint)) continue;
                if (footprint.Colliders == null) continue;
                GG_PosC pos = GG_PosC.Components.Get(actorId);
                Vector3 worldPos = GG_WorldPosition(ref pos);
                int originX = Mathf.FloorToInt(worldPos.x);
                int originY = Mathf.FloorToInt(worldPos.z);
                if (originX < 0 || originX >= self.Width || originY < 0 || originY >= self.Height) continue;
                for (int i = 0; i < footprint.Colliders.Count; i++) {
                    FootprintModule.FootprintData<GG_ColliderFlag> collider = footprint.Colliders[i];
                    if ((collider.Data & GG_ColliderFlag.NO_DIAGONALS) == 0) continue;
                    Vector2Int coord = collider.Coordinate;
                    if (coord.x + originX == a_node.GridCoord.x && coord.y + originY == a_node.GridCoord.y) return false;
                }
            }
            return true;
        }

        [Restores(GG_GRID, "UpdateCellNeighbours")]
        public static void Grid_UpdateCellNeighbours(GridManager.Grid self, PathNode a_node) {
            if (a_node == null) return;
            int x = a_node.GridCoord.x, y = a_node.GridCoord.y;
            self.AddNeighbour(a_node, x, y - 1, null, false);
            self.AddNeighbour(a_node, x - 1, y, null, false);
            self.AddNeighbour(a_node, x + 1, y, null, false);
            self.AddNeighbour(a_node, x, y + 1, null, false);
        }

        [Restores(GG_GRID, "UpdateCellNeighboursDiagonals")]
        public static void Grid_UpdateCellNeighboursDiagonals(GridManager.Grid self, PathNode a_node) {
            if (a_node == null) return;
            int x = a_node.GridCoord.x, y = a_node.GridCoord.y;
            // A diagonal step needs both cells it squeezes between to be walkable (missing cells are null and skipped).
            List<PathNode> required = new List<PathNode>();
            required.Add(GG_Node(self.PathGrid, x - 1, y));
            required.Add(GG_Node(self.PathGrid, x, y - 1));
            self.AddNeighbour(a_node, x - 1, y - 1, required, true);

            required = new List<PathNode>();
            required.Add(GG_Node(self.PathGrid, x + 1, y));
            required.Add(GG_Node(self.PathGrid, x, y - 1));
            self.AddNeighbour(a_node, x + 1, y - 1, required, true);

            required = new List<PathNode>();
            required.Add(GG_Node(self.PathGrid, x - 1, y));
            required.Add(GG_Node(self.PathGrid, x, y + 1));
            self.AddNeighbour(a_node, x - 1, y + 1, required, true);

            required = new List<PathNode>();
            required.Add(GG_Node(self.PathGrid, x, y + 1));
            required.Add(GG_Node(self.PathGrid, x + 1, y));
            self.AddNeighbour(a_node, x + 1, y + 1, required, true);
        }

        // Full rebuild of every node's neighbour list; runs once per PathGrid (BuiltPathNodes latch).
        [Restores(GG_GRID, "UpdateNeighbours")]
        public static void Grid_UpdateNeighbours(GridManager.Grid self) {
            PathGrid pathGrid = self.PathGrid;
            if (pathGrid.BuiltPathNodes) return;
            pathGrid.BuiltPathNodes = true;

            GridManager.Grid.__f_m_collisionsScratch(self).Clear();
            for (int i = 0; i < self.TotalCells; i++) {
                PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[i];
                GG_StashCollisions(self, node);
                node.ClearNeighbours();
            }
            for (int x = 0; x < self.Width; x++) {
                for (int y = 0; y < self.Height; y++) self.UpdateCellNeighbours(self.PathGrid.GetNode(x, y));
            }
            for (int x = 0; x < self.Width; x++) {
                for (int y = 0; y < self.Height; y++) self.UpdateCellNeighboursDiagonals(self.PathGrid.GetNode(x, y));
            }
            GG_RestoreCollisions(self);
            GridManager.Grid.__f_m_collisionsScratch(self).Clear();
        }

        // ---------------------------------------------------------------- collisions

        [Restores(GG_GRID, "AddNeighbourCollision")]
        public static void Grid_AddNeighbourCollision(GridManager.Grid self, GG_ColliderFlag collider, GG_ColliderFlag removeFlag, Vector2Int coord, Vector2Int[] offsetCoordsSrc, Vector2Int[] offsetCoordsDst) {
            if ((collider & removeFlag) == 0) return;
            for (int i = 0; i < offsetCoordsSrc.Length; i++) {
                Vector2Int src = offsetCoordsSrc[i];
                Vector2Int dst = offsetCoordsDst[i];
                PathNode from = GG_Node(self.PathGrid, coord.x + src.x, coord.y + src.y);
                PathNode to = GG_Node(self.PathGrid, coord.x + dst.x, coord.y + dst.y);
                if (to == null || from == null) continue;
                from.AddCollision(to);
                to.AddCollision(from);
            }
        }

        // Incremental rebuild around the dirty cells: neighbour lists of the dirty nodes and their 8 neighbours,
        // then the footprint edge colliders (N/S/E/W flags) of every actor standing on those cells.
        [Restores(GG_GRID, "UpdateCollision")]
        public static void Grid_UpdateCollision(GridManager.Grid self) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors))
            using (ThreadSafeHashSetPool<PathNode>.Get(out HashSet<PathNode> neighbourNodes))
            using (ThreadSafeHashSetPool<PathNode>.Get(out HashSet<PathNode> dirtyNodes))
            using (ThreadSafeHashSetPool<PathNode>.Get(out HashSet<PathNode> allNodes)) {
                foreach (GG_CellInfo info in self.DirtyCells) {
                    PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[info.Index];
                    GG_ClearCollision(node);
                    GG_CollectCellActors(self, node, actors);
                    dirtyNodes.Add(node);
                    allNodes.Add(node);
                    Vector2Int[] offsets = GridManager.s_allNeighbours;
                    for (int i = 0; i < offsets.Length; i++) {
                        PathNode neighbour = self.PathGrid.GetNode(node.GridCoord + offsets[i]);
                        if (neighbour == null) continue;
                        allNodes.Add(neighbour);
                        neighbourNodes.Add(neighbour);
                    }
                }

                GridManager.Grid.__f_m_collisionsScratch(self).Clear();
                foreach (PathNode node in allNodes) {
                    GG_StashCollisions(self, node);
                    node.ClearNeighbours();
                }
                foreach (PathNode node in allNodes) self.UpdateCellNeighbours(node);
                foreach (PathNode node in allNodes) self.UpdateCellNeighboursDiagonals(node);
                GG_RestoreCollisions(self);
                GridManager.Grid.__f_m_collisionsScratch(self).Clear();

                foreach (PathNode node in neighbourNodes) {
                    if (dirtyNodes.Contains(node)) continue;
                    foreach (PathNode dirty in dirtyNodes) node.RemoveCollision(dirty);
                    GG_CollectCellActors(self, node, actors);
                }

                foreach (int actorId in actors) {
                    if (!FootprintModule.Component.Components.TryGet(actorId, out FootprintModule.Component footprint)) continue;
                    if (!GG_PosC.Components.TryGet(actorId, out GG_PosC pos)) continue;
                    ref GG_LevelPosition levelPosition = ref GG_PosC.__f_m_levelPosition(ref pos);
                    if (GG_LevelPosition.__f_m_level(ref levelPosition).LevelIndex != Grid2D.__f_m_level(self).LevelIndex) continue;
                    List<FootprintModule.FootprintData<GG_ColliderFlag>> colliders = footprint.Colliders;
                    if (colliders == null || colliders.Count == 0) continue;
                    if (!GridHelper.WorldToGridCoordinates(self, GG_WorldPosition(ref pos), false, out Vector2Int origin)) continue;
                    foreach (FootprintModule.FootprintData<GG_ColliderFlag> collider in colliders) {
                        GG_ColliderFlag flag = collider.Data;
                        if ((flag & GG_ColliderFlag.ALL) == 0) continue;
                        Vector2Int coord = new Vector2Int(origin.x + collider.Coordinate.x, origin.y + collider.Coordinate.y);
                        self.AddNeighbourCollision(flag, GG_ColliderFlag.N, coord, GridManager.Grid.__f_s_nOffsetSrc(), GridManager.Grid.__f_s_nOffsetDst());
                        self.AddNeighbourCollision(flag, GG_ColliderFlag.S, coord, GridManager.Grid.__f_s_sOffsetSrc(), GridManager.Grid.__f_s_sOffsetDst());
                        self.AddNeighbourCollision(flag, GG_ColliderFlag.E, coord, GridManager.Grid.__f_s_eOffsetSrc(), GridManager.Grid.__f_s_eOffsetDst());
                        self.AddNeighbourCollision(flag, GG_ColliderFlag.W, coord, GridManager.Grid.__f_s_wOffsetSrc(), GridManager.Grid.__f_s_wOffsetDst());
                    }
                }
            }
        }

        // ---------------------------------------------------------------- roads

        // Only the two-line wrapper: RoadNetwork.Build (and the rest of Core.Grids.Roads.RoadNetwork) is still a
        // placeholder, so RoadNetworks ends up as a fresh empty list.
        [Restores(GG_GRID, "UpdateRoads")]
        public static void Grid_UpdateRoads(GridManager.Grid self) {
            self.RoadNetworks = new List<RoadNetwork>();
            RoadNetwork.Build(self, self.RoadNetworks);
        }

        // ---------------------------------------------------------------- statics

        // Node pairs (coord + Src[i], coord + Dst[i]) that an edge collider on side N/S/E/W of a cell separates:
        // the straight step across the edge, the two diagonals from the cell across it, and the two diagonals
        // that cut the edge's corners from the side cells.
        [Restores(GG_GRID, ".cctor")]
        public static void Grid_Cctor() {
            GridManager.Grid.__f_s_nOffsetSrc() = new[] { new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(1, 0) };
            GridManager.Grid.__f_s_nOffsetDst() = new[] { new Vector2Int(0, 1), new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(0, 1), new Vector2Int(0, 1) };
            GridManager.Grid.__f_s_sOffsetSrc() = new[] { new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(1, 0) };
            GridManager.Grid.__f_s_sOffsetDst() = new[] { new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(0, -1), new Vector2Int(0, -1) };
            GridManager.Grid.__f_s_eOffsetSrc() = new[] { new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, -1), new Vector2Int(0, 1) };
            GridManager.Grid.__f_s_eOffsetDst() = new[] { new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(1, 0), new Vector2Int(1, 0) };
            GridManager.Grid.__f_s_wOffsetSrc() = new[] { new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            GridManager.Grid.__f_s_wOffsetDst() = new[] { new Vector2Int(-1, 1), new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 0) };
        }

        // ---------------------------------------------------------------- leaf dependencies outside Grid

        [Restores("Core.Grids.GridManager", "GetActorsAtPathNode")]
        public static bool GridManager_GetActorsAtPathNode(GridManager self, PathNode pathNode, List<int> a_returnList, Type a_componentTypes) {
            if (!pathNode.Grid.Grid.TryGetCellAtCoord(pathNode.GridCoord, out GridCell cell)) return false;
            foreach (int actorId in GridCell.__bf_Actors(ref cell)) {
                ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                if (a_componentTypes != null && !actor.HasComponent(a_componentTypes)) continue;
                a_returnList.Add(actorId);
            }
            return true;
        }

        [Restores("Core.Actors.Actor", "HasComponent")]
        public static bool Actor_HasComponent(Actor self, Type a_component) => self.ComponentTypes.Contains(a_component);

        [Restores("Core.Sim.Systems.VegetationSystem", ".ctor")]
        public static void VegetationSystem_Ctor(VegetationSystem self) {
            VegetationSystem.__f_m_levelVisitedCache(self) = new HashSet<int>();
            // base("Vegetation"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Vegetation";
            self.ProfileMarker = new ProfilerMarker("Vegetation System");
            VegetationSystem.Instance = self;
        }
    }
}

namespace GGT.Recovery.States {
    // Per-frame path-graph rebuild driver (GridManager.DoLateUpdate and its helpers) and the path-island flood fill
    // (PathGridIslands), which native runs on a ThreadPool worker.
    public static class RestoredMovePathingGridUpdate {
        const string GU_GM = "Core.Grids.GridManager";
        const string GU_PGI = "Core.Grids.Pathing.PathGridIslands";

        // ======================= GridManager =======================

        // Leaf: no other file restores it. s_allNeighbours / m_bootActorsScratch / m_actorsCache are read by other
        // GridManager and Grid methods, the markers by DoLateUpdate.
        [Restores(GU_GM, ".cctor")]
        public static void GM_Cctor() {
            GridManager.m_actorsCache = new List<int>();
            GridManager.m_bootActorsScratch = new List<int>();
            GridManager.generateTransitionPathNodes_Clear = new ProfilerMarker("GenerateTransitionPathNodes.Clear");
            GridManager.generateTransitionPathNodes_GetActors = new ProfilerMarker("GenerateTransitionPathNodes.GetActors");
            GridManager.generateTransitionPathNodes_LinkTransition = new ProfilerMarker("GenerateTransitionPathNodes.LinkTransition");
            GridManager.generateTransitionPathNodes = new ProfilerMarker("GenerateTransitionPathNodes");
            GridManager.updateDirtyCells = new ProfilerMarker("updateDirtyCells");
            GridManager.determiningDirtyCells = new ProfilerMarker("determiningDirtyCells");
            GridManager.updatePathingDistanceCache = new ProfilerMarker("UpdatePathingDistanceCache");
            GridManager.waitForPathingThreads = new ProfilerMarker("waitForPathingThreads");
            GridManager.s_updateRoadProfilerMarker = new ProfilerMarker("Build Roads");
            GridManager.s_updateCollisionProfilerMarker = new ProfilerMarker("Build Collision");
            GridManager.s_updateNeighboursProfilerMarker = new ProfilerMarker("Build Neighbours");
            GridManager.s_allNeighbours = new[] {
                new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1), new Vector2Int(-1, -1),
            };
        }

        [Restores(GU_GM, "DoLateUpdate")]
        public static void GM_DoLateUpdate(GridManager self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            using (ThreadSafeListPool<GridManager.Grid>.Get(out List<GridManager.Grid> pathDirtyGrids)) {
                using (GridManager.determiningDirtyCells.Auto()) {
                    foreach (GridManager.Grid grid in self.m_grids.Values) {
                        if (!grid.PathGrid.BuiltPathNodes || grid.HasFullyUpdateDirtyCell()) pathDirtyGrids.Add(grid);
                    }
                }
                int pathDirtyCount = pathDirtyGrids.Count;
                using (GridManager.waitForPathingThreads.Auto()) {
                    if (pathDirtyCount > 0) {
                        PathFindingManager.CancelAllRequests();
                        PathGridIslands.WaitForUpdateToComplete();
                    }
                }
                using (GridManager.updateDirtyCells.Auto()) {
                    foreach (GridManager.Grid grid in self.m_grids.Values) grid.UpdateDirtyCells();
                }
                foreach (GridManager.Grid grid in pathDirtyGrids) {
                    using (GridManager.s_updateNeighboursProfilerMarker.Auto()) grid.UpdateNeighbours();
                }
                foreach (GridManager.Grid grid in pathDirtyGrids) {
                    using (GridManager.s_updateCollisionProfilerMarker.Auto()) grid.UpdateCollision();
                }
                foreach (GridManager.Grid grid in pathDirtyGrids) {
                    using (GridManager.s_updateRoadProfilerMarker.Auto()) grid.UpdateRoads();
                }
                if (pathDirtyCount > 0) {
                    using (GridManager.generateTransitionPathNodes.Auto()) self.GenerateTransitionPathNodes();
                    self.UpdatePathingDistanceCache();
                    self.UpdatePathingActors();
                    PathGridIslands.BeginUpdatePathingIslands(self.m_grids);
                    RoutingSystem.ValidateDirtyRoutePaths();
                }
                // Native inlines HashSet.Clear here (what Grid.ClearDirtyCells does).
                foreach (GridManager.Grid grid in self.m_grids.Values) grid.DirtyCells.Clear();
                self.BootActors();
                self.UpdateDisabledWhileOverlapped();
            }
        }

        [Restores(GU_GM, "IsDirty")]
        public static bool GM_IsDirty(GridManager self) {
            foreach (KeyValuePair<LevelData.Level, GridManager.Grid> kv in self.m_grids) {
                if (kv.Value.DirtyCells.Count > 0) return true;
            }
            return false;
        }

        [Restores(GU_GM, "IsPathUpdateDirty")]
        public static bool GM_IsPathUpdateDirty(GridManager self) {
            foreach (GridManager.Grid grid in self.m_grids.Values) {
                if (grid.HasFullyUpdateDirtyCell()) return true;
            }
            return false;
        }

        // After a graph rebuild: every non-player, non-vehicle pathing actor whose cell is no longer pathable is moved
        // to the nearest pathable cell and has its path and movement cleared.
        [Restores(GU_GM, "UpdatePathingActors")]
        public static void GM_UpdatePathingActors(GridManager self) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PathingComponent.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (actorId >= 1 && actorId <= 4) continue; // player actor ids
                    if (VehicleModule.Component.Components.Has(actorId)) continue;
                    if (!PathingComponent.Components.TryGet(actorId, out PathingComponent pathC)) continue;
                    if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component posC)) continue;
                    PositionModule.Component.LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
                    GridManager.Grid grid = GridManager.Instance.m_indexToGrid[pos.Level.LevelIndex];
                    if (grid == null) continue;
                    if (!grid.TryGetNearestPathablePos(pos, out PositionModule.Component.LevelPosition newPos, PathFilter.WALKABLE,
                            -1, null, false, -1, false, Array.Empty<Type>())) continue;
                    // Inlined GridHelper.WorldToGridCoordinates(grid, worldPos, a_clamp: true, out coord) for both positions.
                    GridHelper.WorldToGridCoordinates(grid, pos.WorldPosition, true, out Vector2Int oldCoord);
                    GridHelper.WorldToGridCoordinates(grid, newPos.WorldPosition, true, out Vector2Int newCoord);
                    if (oldCoord.x == newCoord.x && oldCoord.y == newCoord.y) continue;
                    PositionModule.Component.SetPosition(actorId, newPos, true, false, false);
                    pathC.Path = null;
                    pathC.From = newPos;
                    PathingComponent.Components.Commit(pathC, true);
                    // Native ignores the TryGet result (a missing component is cleared and committed as default).
                    MoveableModule.Component.Components.TryGet(actorId, out MoveableModule.Component moveC);
                    moveC.ClearMovement();
                    MoveableModule.Component.Components.Commit(moveC, true);
                }
            }
        }

        // The node-to-node distance cache is only valid while the set of level links (transition nodes) is unchanged:
        // compare it with m_cachedGridLinks and clear the cache when anything differs.
        [Restores(GU_GM, "UpdatePathingDistanceCache")]
        public static void GM_UpdatePathingDistanceCache(GridManager self) {
            using (ThreadSafeHashSetPool<PathNode>.Get(out HashSet<PathNode> linkNodes)) {
                bool changed = false;
                foreach (KeyValuePair<LevelData.Level, GridManager.Grid> kv in self.m_grids) {
                    foreach (PathGridLink link in PathGrid.__f_m_gridLinks(kv.Value.PathGrid)) {
                        if (!self.m_cachedGridLinks.TryGetValue(link.To, out int toIndex) || toIndex != link.To.CellIndex) {
                            changed = true;
                            break;
                        }
                        if (!self.m_cachedGridLinks.TryGetValue(link.From, out int fromIndex) || fromIndex != link.From.CellIndex) {
                            changed = true;
                            break;
                        }
                        linkNodes.Add(link.From);
                        linkNodes.Add(link.To);
                    }
                    if (changed) break;
                }
                if (!changed) {
                    if (linkNodes.Count != self.m_cachedGridLinks.Count) {
                        changed = true;
                    } else {
                        foreach (PathNode node in linkNodes) {
                            if (!self.m_cachedGridLinks.ContainsKey(node)) {
                                changed = true;
                                break;
                            }
                        }
                    }
                    if (!changed) return;
                }
                self.m_cachedGridLinks.Clear();
                foreach (KeyValuePair<LevelData.Level, GridManager.Grid> kv in self.m_grids) {
                    foreach (PathGridLink link in PathGrid.__f_m_gridLinks(kv.Value.PathGrid)) {
                        self.m_cachedGridLinks[link.To] = link.To.CellIndex;
                        self.m_cachedGridLinks[link.From] = link.From.CellIndex;
                    }
                }
                PathingUtils.ClearDistanceCache();
            }
        }

        // Not called by anything in this file (tiny; needs s_allNeighbours from the .cctor above).
        [Restores(GU_GM, "GetAllNeighbours")]
        public static void GM_GetAllNeighbours(GridManager self, PathNode a_node, List<PathNode> a_allNeighbours) {
            PathGrid pathGrid = a_node.Grid;
            Vector2Int[] offsets = GridManager.s_allNeighbours;
            for (int i = 0; i < offsets.Length; i++) {
                int x = offsets[i].x + a_node.GridCoord.x;
                int y = offsets[i].y + a_node.GridCoord.y;
                // Inlined PathGrid.GetNode(coord): null outside the grid.
                if (x < 0 || x >= pathGrid.Width || y < 0 || y >= pathGrid.Height) continue;
                PathNode node = PathGrid.__f_m_nodes(pathGrid)[y * pathGrid.Width + x];
                if (node != null) a_allNeighbours.Add(node);
            }
        }

        // ======================= PathGridIslands =======================

        [Restores(GU_PGI, ".cctor")]
        public static void PGI_Cctor() {
            PathGridIslands.__f_s_pathIslandIdThreadProfilerMarker() = new ProfilerMarker("Build Path Island Ids - Thread");
            PathGridIslands.__f_s_pathIslandIdProfilerMarker() = new ProfilerMarker("Build Path Island Ids - Main");
            PathGridIslands.__f_s_grids() = new List<GridManager.Grid>();
            PathGridIslands.__f_s_nextIslandId() = 1;
        }

        // Sizes the shared flood-fill stack: 8 entries (one per neighbour direction) per cell of every grid.
        [Restores(GU_PGI, "InitIslandData")]
        public static void PGI_InitIslandData(Dictionary<LevelData.Level, GridManager.Grid> a_grids) {
            int totalCells = 0;
            foreach (GridManager.Grid grid in a_grids.Values) totalCells += Grid2D<GridCell>.__f_m_cells(grid).Length;
            int needed = totalCells * 8;
            ref PathNode[] stack = ref PathGridIslands.__f_s_stack();
            if (stack == null || stack.Length < needed) stack = new PathNode[needed];
            PathGridIslands.__f_s_stackCount() = 0;
        }

        [Restores(GU_PGI, "FloodFillIslandIdToConnectedNodes")]
        public static void PGI_FloodFillIslandIdToConnectedNodes(int a_islandId) {
            ref int stackCount = ref PathGridIslands.__f_s_stackCount();
            while (stackCount > 0) {
                PathNode[] stack = PathGridIslands.__f_s_stack();
                PathNode node = stack[--stackCount];
                if (node.PathIslandIdUpdate > 0) continue;
                List<PathNodeNeighbour> neighbours = PathNode.__f_m_neighbours(node);
                if (neighbours.Count == 0) continue;
                node.PathIslandIdUpdate = a_islandId;
                foreach (PathNodeNeighbour neighbour in neighbours) {
                    if (neighbour.PathNode.PathIslandIdUpdate != 0 || neighbour.Collision) continue;
                    PathGridIslands.__f_s_stack()[stackCount++] = neighbour.PathNode;
                }
            }
        }

        [Restores(GU_PGI, "WaitForUpdateToComplete")]
        public static void PGI_WaitForUpdateToComplete() {
            while (PathGridIslands.__f_s_updating()) Thread.Sleep(1);
        }

        [Restores(GU_PGI, "get_IsUpdating")]
        public static bool PGI_get_IsUpdating() => PathGridIslands.__f_s_updating();

        [Restores(GU_PGI, "Reset")]
        public static void PGI_Reset() => PathGridIslands.WaitForUpdateToComplete();

        // Main thread: snapshots the grid list and queues the island rebuild on the ThreadPool (as native does).
        [Restores(GU_PGI, "BeginUpdatePathingIslands")]
        public static void PGI_BeginUpdatePathingIslands(Dictionary<LevelData.Level, GridManager.Grid> a_grids) {
            using (PathGridIslands.__f_s_pathIslandIdProfilerMarker().Auto()) {
                PathGridIslands.WaitForUpdateToComplete();
                PathGridIslands.InitIslandData(a_grids);
                List<GridManager.Grid> grids = PathGridIslands.__f_s_grids();
                grids.Clear();
                foreach (GridManager.Grid grid in a_grids.Values) PathGridIslands.__f_s_grids().Add(grid);
                if (PathGridIslands.__f_s_grids().Count > 0) {
                    PathGridIslands.__f_s_updating() = true;
                    ThreadPool.QueueUserWorkItem(new WaitCallback(PathGridIslands.UpdatePathingIslandsThread));
                }
            }
        }

        // ThreadPool worker: recomputes PathIslandIdUpdate for every node, then publishes it to PathIslandId.
        [Restores(GU_PGI, "UpdatePathingIslandsThread")]
        public static void PGI_UpdatePathingIslandsThread(object o) {
            try {
                List<GridManager.Grid> grids = PathGridIslands.__f_s_grids();
                foreach (GridManager.Grid grid in grids) {
                    PathNode[] nodes = PathGrid.__f_m_nodes(grid.PathGrid);
                    for (int i = 0; i < nodes.Length; i++) nodes[i].PathIslandIdUpdate = 0;
                }
                PathGridIslands.__f_s_nextIslandId() = 1;
                foreach (GridManager.Grid grid in grids) PathGridIslands.UpdatePathingIslands(grid);
                foreach (GridManager.Grid grid in grids) {
                    PathNode[] nodes = PathGrid.__f_m_nodes(grid.PathGrid);
                    for (int i = 0; i < nodes.Length; i++) nodes[i].PathIslandId = nodes[i].PathIslandIdUpdate;
                }
            } catch (Exception e) {
                Debug.LogException(e); // native has this catch
            } finally {
                PathGridIslands.__f_s_updating() = false;
            }
        }

        [Restores(GU_PGI, "UpdatePathingIslands")]
        public static void PGI_UpdatePathingIslands(GridManager.Grid a_grid) {
            using (PathGridIslands.__f_s_pathIslandIdThreadProfilerMarker().Auto()) {
                PathNode[] nodes = PathGrid.__f_m_nodes(a_grid.PathGrid);
                for (int i = 0; i < nodes.Length; i++) {
                    PathNode node = nodes[i];
                    if (node.PathIslandIdUpdate > 0) continue;
                    int islandId = PathGridIslands.__f_s_nextIslandId()++;
                    node.PathIslandIdUpdate = islandId;
                    foreach (PathNodeNeighbour neighbour in PathNode.__f_m_neighbours(node)) {
                        if (neighbour.PathNode.PathIslandIdUpdate != 0 || neighbour.Collision) continue;
                        PathGridIslands.__f_s_stack()[PathGridIslands.__f_s_stackCount()++] = neighbour.PathNode;
                        PathGridIslands.FloodFillIslandIdToConnectedNodes(islandId);
                    }
                }
            }
        }
    }
}
