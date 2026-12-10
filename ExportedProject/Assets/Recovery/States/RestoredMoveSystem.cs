using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Visuals;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MoveType = Core.Actors.Modules.MoveableModule.Component.MoveType;

namespace GGT.Recovery.States {
    // MoveSystem core tick: the sim system that, once per sim tick, runs every mover's motor
    // (MoveableModule.Component.EvaluateMotor -> committed Velocity) and applies the result to its PositionModule
    // position (MoveDestination / MoveHeading / MoveHeadingCollide -> PositionModule.Component.SetPosition).
    //
    // MoveSystem.CanRunOnThread is true, so SimManager.DoUpdate (main thread pass) skips it: it is ticked by the
    // sim thread pass, SimManager.OnPreLateUpdate -> "SimThread" -> ThreadExecute -> DoUpdateInternal(dt, true),
    // which the main thread joins again in SimManager.OnEarlyUpdate. That thread plumbing is restored at the end of
    // this file because nothing reached MoveSystem.TickInternal without it.
    //
    // Not here (other areas): the pathing half of MoveSystem (PathImmediately, PathActor, EndPath,
    // ClearPathingAndMovement, OnPathComplete, ProcessPathingResults, GeneratePath, TickStep, NextStep) and
    // everything on MoveableModule / MoveableModule.Component.
    public static class RestoredMoveSystem {
        const string MS = "Core.Sim.Systems.MoveSystem";
        const string SM = "Core.Sim.SimManager";

        static MoveSystem.InstData Inst(MoveSystem self) => SimSystem<MoveSystem.InstData>.__f_m_instanceData(self);

        static LevelData.Level LevelOf(ref PositionModule.Component a_pos) =>
            LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref a_pos));

        // LevelPosition.WorldPosition (inlined everywhere natively): the raw position unless a local offset rotation is set.
        static Vector3 WorldOf(ref PositionModule.Component a_pos) {
            ref var position = ref PositionModule.Component.__f_m_levelPosition(ref a_pos);
            return LevelPosition.__f_m_localOffsetRotation(ref position) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref position)
                : LevelPosition.__bf_RotatedWorldPosition(ref position);
        }

        // new LevelPosition(a_position, a_level), inlined natively at each SetPosition call.
        static LevelPosition MakeLevelPosition(Vector3 a_position, LevelData.Level a_level) {
            var position = default(LevelPosition);
            LevelPosition.__f_m_position(ref position) = a_position;
            LevelPosition.__f_m_localOffsets(ref position) = Vector3.zero;
            LevelPosition.__f_m_localOffsetRotation(ref position) = 0;
            LevelPosition.__f_m_level(ref position) = a_level;
            LevelPosition.__bf_RawWorldPosition(ref position) = a_position + Vector3.zero;
            LevelPosition.__bf_RotatedWorldPosition(ref position) = a_position + Vector3.zero;
            return position;
        }

        // ================================================================ construction / data

        [Restores(MS, ".ctor")]
        public static void MoveSystem_Ctor(MoveSystem self) {
            MoveSystem.__f_m_pathingResults(self) = new ConcurrentQueue<PathFindingManager.PathResult>();
            MoveSystem.__f_m_lodObjects(self) = new Dictionary<int, MoveSystem.LodObject>();
            MoveSystem.__f_m_lodUpdateBuckets(self) = new List<MoveSystem.LodObject>[MoveSystem.LodBucketSize];
            // base("Move"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Move";
            self.ProfileMarker = new ProfilerMarker("Move System");
        }

        [Restores(MS, ".cctor")]
        public static void MoveSystem_Cctor() {
            MoveSystem.__f_s_posCloseEnough() = 0.001f;
            MoveSystem.__f_s_lookAtCloseEnough() = 0.999f;
        }

        // Also where the static Instance is assigned (SimManager.Init calls CreateData once per registered system).
        [Restores(MS, "CreateData")]
        public static SimSystem.InstanceData MoveSystem_CreateData(MoveSystem self) {
            MoveSystem.Instance = self;
            return self.__base_CreateData(); // SimSystem<InstData>.CreateData: m_instanceData = new InstData()
        }

        // InstData..ctor only chains to InstanceData..ctor (already restored), so it needs no helper.
        [Restores(MS + "/InstData", "SerializeChild")]
        public static void InstData_SerializeChild(MoveSystem.InstData self, Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer);
            a_serializer.AddInt(14, ref self.SpeedMultiplierHandleIndex, 0);
            a_serializer.AddInt(14, ref self.AccelerationMultiplierHandleIndex, 0);
        }

        [Restores(MS + "/LodObject", ".ctor")]
        public static void LodObject_Ctor(MoveSystem.LodObject self) {
            self.LodLevel = -1;
            self.BucketIndex = -1;
        }

        [Restores(MS, "GetNextSpeedMultiplierHandleIndex")]
        public static int MoveSystem_GetNextSpeedMultiplierHandleIndex(MoveSystem self) => ++Inst(self).SpeedMultiplierHandleIndex;

        [Restores(MS, "GetNextAccelerationMultiplierHandleIndex")]
        public static int MoveSystem_GetNextAccelerationMultiplierHandleIndex(MoveSystem self) => ++Inst(self).AccelerationMultiplierHandleIndex;

        // ================================================================ tick

        // Builds the list of movers this machine simulates, then updates them by LOD: an actor with a visible visual
        // (or, on a co-op host, near a remote player or that player's camera) is LOD 0 and updates every tick with the
        // time accumulated since its last update; everything else is spread over the 60 LOD buckets, one bucket per tick.
        [Restores(MS, "TickInternal")]
        public static void MoveSystem_TickInternal(MoveSystem self) {
            self.Data.ActorCache.Clear();
            if (NetworkState.IsOnlineCoop) {
                if (NetworkState.IsHostMachine) {
                    // Host: everything except what the clients simulate themselves (their player, the vehicle it drives).
                    MoveableModule.Component.Components.GetActors(self.Data.ActorCache);
                    foreach (int playerId in SingletonManager<PlayerManager>.Instance.m_players.Keys) {
                        if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(playerId)) {
                            if (!VehicleDriverModule.Component.Components.TryGet(playerId, out var localDriver)) continue;
                            if (localDriver.VehicleActorId <= 0) continue;
                            if (!VehicleModule.Component.Components.TryGet(localDriver.VehicleActorId, out var riddenVehicle)) continue;
                            if (!riddenVehicle.PassengersActorInfo.ContainsKey(playerId)) continue;
                            self.Data.ActorCache.Remove(playerId);
                        } else {
                            if (VehicleDriverModule.Component.Components.TryGet(playerId, out var remoteDriver)
                                && remoteDriver.VehicleActorId > 0
                                && VehicleModule.Component.Components.TryGet(remoteDriver.VehicleActorId, out var drivenVehicle)
                                && drivenVehicle.DriverActorId == playerId)
                                self.Data.ActorCache.Remove(remoteDriver.VehicleActorId);
                            self.Data.ActorCache.Remove(playerId);
                        }
                    }
                } else {
                    // Client: only the local players and the vehicles they are driving.
                    foreach (var pair in SingletonManager<PlayerManager>.Instance.m_localPlayers) {
                        var wrapper = pair.Value;
                        if (wrapper.ActorId == -1) continue;
                        self.Data.ActorCache.Add(wrapper.ActorId);
                        if (VehicleDriverModule.Component.Components.TryGet(wrapper.ActorId, out var driver)
                            && VehicleDriverModule.Component.__f_m_isDriving(ref driver))
                            self.Data.ActorCache.Add(driver.VehicleActorId);
                    }
                }
            } else {
                MoveableModule.Component.Components.GetActors(self.Data.ActorCache);
            }

            if (!NetworkState.IsOnlineCoopClient) self.ProcessPathingResults();

            SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out var actorVisuals);
            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            var lodObjects = MoveSystem.__f_m_lodObjects(self);

            foreach (int actorId in self.Data.ActorCache) {
                var position = PositionModule.Component.Components.Get(actorId);
                var level = LevelOf(ref position);

                int lodLevel;
                if (actorVisuals.m_data.TryGetValue(level, out var gridData) && gridData.ActiveVisuals.ContainsKey(actorId)) {
                    lodLevel = 0;
                } else {
                    lodLevel = 1;
                    if (NetworkState.IsHostMachine && NetworkState.IsOnlineCoop) {
                        Vector3 world = WorldOf(ref position);
                        foreach (int playerId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(playerId)) continue;
                            if (!PositionModule.Component.Components.TryGet(playerId, out var playerPosition)) continue;
                            if (LevelOf(ref playerPosition).LevelIndex != level.LevelIndex) continue;
                            if ((WorldOf(ref playerPosition) - world).sqrMagnitude < 400f) { lodLevel = 0; break; }
                            if (!SingletonManager<ServerManager>.Instance.TryGetClientPlayerCameraGridPos(playerId, out Vector2 cameraGridPos)) continue;
                            float dx = cameraGridPos.x - world.x;
                            float dz = cameraGridPos.y - world.z;
                            if (dx * dx + dz * dz < 400f) { lodLevel = 0; break; }
                        }
                    }
                }

                if (lodObjects.TryGetValue(actorId, out var lodObject)) {
                    lodObject.LodLevel = lodLevel;
                } else {
                    lodObject = new MoveSystem.LodObject { ActorId = actorId, LodLevel = lodLevel };
                    lodObjects[actorId] = lodObject;
                }
                lodObject.AccumulatedDt += deltaTime;

                if (lodLevel == 0) {
                    self.DoUpdate(actorId, lodObject.AccumulatedDt);
                    lodObject.AccumulatedDt = 0f;
                    lodObject.BucketIndex = -1;
                } else if (lodObject.BucketIndex < 0) {
                    var buckets = MoveSystem.__f_m_lodUpdateBuckets(self);
                    int addIndex = MoveSystem.__f_m_lodBucketAddIndex(self)++;
                    lodObject.BucketIndex = addIndex % buckets.Length;
                    var bucket = buckets[lodObject.BucketIndex];
                    if (bucket == null) {
                        bucket = new List<MoveSystem.LodObject>();
                        buckets[lodObject.BucketIndex] = bucket;
                    }
                    bucket.Add(lodObject);
                }
            }

            {
                var buckets = MoveSystem.__f_m_lodUpdateBuckets(self);
                int updateIndex = MoveSystem.__f_m_lodBucketUpdateIndex(self)++;
                var bucket = buckets[updateIndex % buckets.Length];
                if (bucket == null) return;
                foreach (var lodObject in bucket) {
                    if (MoveableModule.Component.Components.Has(lodObject.ActorId) && lodObject.LodLevel > 0)
                        self.DoUpdate(lodObject.ActorId, lodObject.AccumulatedDt);
                    lodObject.BucketIndex = -1;
                    lodObject.AccumulatedDt = 0f;
                }
                bucket.Clear();
            }
        }

        [Restores(MS, "DoUpdate")]
        public static void MoveSystem_DoUpdate(MoveSystem self, int a_actorId, float a_deltaTime) {
            self.EvaluateMotorForActor(a_deltaTime, a_actorId);
            self.ApplyMovementToPosition(a_deltaTime, a_actorId);
        }

        // Runs the motor (move input -> Velocity / look state) and commits the component when it changed.
        // A stationary mover, or a walker in a DESTINATION mode whose path step is not in progress, has its Velocity
        // zeroed instead. Returns whether the actor is moving.
        [Restores(MS, "EvaluateMotorForActor")]
        public static bool MoveSystem_EvaluateMotorForActor(MoveSystem self, float a_deltaTime, int a_id) {
            var moveable = MoveableModule.Component.Components.Get(a_id);
            if (moveable.m_moveType != MoveType.STATIONARY) {
                bool waitingForPathStep = moveable.Source.pathingAgentType == PathFilter.WALKABLE
                    && (moveable.m_moveType == MoveType.DESTINATION || moveable.m_moveType == MoveType.DESTINATION_ROAD)
                    && PathingComponent.Components.TryGet(a_id, out var pathing)
                    && !pathing.IsMoveInProgress;
                if (!waitingForPathStep) {
                    if (moveable.EvaluateMotor(a_deltaTime, a_id)) {
                        moveable.Commit(true);
                        return true;
                    }
                    return moveable.Velocity.x * moveable.Velocity.x + moveable.Velocity.z * moveable.Velocity.z > float.Epsilon;
                }
            }
            if (moveable.Velocity == Vector3.zero) return false;
            moveable.Velocity = Vector3.zero;
            moveable.Commit(true);
            return false;
        }

        // Empty natively.
        [Restores(MS, "UpdateMaintenancePos")]
        public static void MoveSystem_UpdateMaintenancePos(MoveSystem self, int a_id, Vector3 a_pos) { }

        static int s_destinationLoopWarnings;

        // Turns the mover's Velocity / destination into a new PositionModule position for this tick.
        [Restores(MS, "ApplyMovementToPosition")]
        public static void MoveSystem_ApplyMovementToPosition(MoveSystem self, float a_deltaTime, int a_id) {
            // Players (actor ids 1..4) do not move while a flux operator holds them or while attached to another actor.
            if (a_id >= 1 && a_id <= 4) {
                if (FluxModule.Component.Components.TryGet(a_id, out var flux) && flux.DisableMovement) return;
                if (VisualTransformAttachModule.Component.Components.TryGet(a_id, out var attach) && VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref attach) > 0) return;
            }

            self.PathActor(a_id);
            var pathing = PathingComponent.Components.Get(a_id);
            if (pathing.ActivePathResult != null && pathing.ActivePathResult.Status == PathFindingManager.PathStatus.PROCESSING) return;
            if (pathing.IsMoveInProgress && pathing.Path == null) return;

            var moveable = MoveableModule.Component.Components.Get(a_id);
            switch (moveable.m_moveType) {
                case MoveType.DESTINATION:
                case MoveType.DESTINATION_ROAD: {
                    // Walk along the path: each MoveDestination call consumes time towards the current step; when the
                    // step ends early PathActor advances to the next one and the rest of the tick is spent on it.
                    var position = PositionModule.Component.Components.Get(a_id);
                    Vector3 origin = WorldOf(ref position);
                    float ogDistance = (moveable.Velocity * a_deltaTime).magnitude;
                    float remaining = a_deltaTime;
                    int iterations = 0;
                    while (true) {
                        bool finished = moveable.MoveDestination(ref position, origin, ogDistance, a_deltaTime, ref remaining, out Vector3 outPos);
                        PositionModule.Component.SetPosition(a_id, MakeLevelPosition(outPos, LevelOf(ref position)), true, false, false);
                        if (finished) return;
                        if (!self.PathActor(a_id)) return;
                        // approx: native has no iteration limit here. If MoveDestination never reports the tick as
                        // finished (e.g. it is still a placeholder) while PathActor keeps returning true, the native
                        // loop would spin forever on the sim thread and the main thread would hang in
                        // WaitForUpdateThreadToFinish; bail out loudly instead.
                        if (++iterations >= 1000) {
                            if (s_destinationLoopWarnings++ < 10)
                                Debug.LogError(string.Format("[Recovery] MoveSystem.ApplyMovementToPosition: actor {0} did not finish its DESTINATION move after {1} steps in one tick", a_id, iterations));
                            return;
                        }
                        position = PositionModule.Component.Components.Get(a_id);
                        moveable = MoveableModule.Component.Components.Get(a_id);
                        origin = WorldOf(ref position);
                    }
                }

                case MoveType.HEADING: {
                    var position = PositionModule.Component.Components.Get(a_id);
                    Vector3 newPos = WorldOf(ref position);
                    if (moveable.ActiveActionMapAllowsMovement) {
                        newPos += moveable.Velocity * a_deltaTime;
                        moveable.ClampToWorldBounds(ref newPos, ref position);
                    }
                    PositionModule.Component.SetPosition(a_id, MakeLevelPosition(newPos, LevelOf(ref position)), true, false, false);
                    return;
                }

                case MoveType.HEADING_COLLIDABLE: {
                    // Sub-stepped at 30 Hz (1..24 steps) over the smoothed frame time, not over a_deltaTime.
                    float smoothDelta = SingletonManager<TimeManager>.Instance.AppTime_LastSmoothDelta;
                    if (smoothDelta <= 0f) smoothDelta = a_deltaTime;
                    int steps = Mathf.CeilToInt(smoothDelta * MoveSystem.s_physicsTargetStepHz);
                    if (steps < 1) steps = 1;
                    else if (steps > MoveSystem.s_physicsMaxSteps) steps = MoveSystem.s_physicsMaxSteps;
                    float stepDelta = smoothDelta / steps;
                    for (int i = 0; i < steps; i++) {
                        var position = PositionModule.Component.Components.Get(a_id);
                        Vector3 origin = WorldOf(ref position);
                        moveable.MoveHeadingCollide(ref position, stepDelta, out Vector3 outPos);
                        PositionModule.Component.SetPosition(a_id, MakeLevelPosition(outPos, LevelOf(ref position)), true, false, false);
                        // A vehicle adds the ground distance covered to its driver's odometer.
                        float travelled = new Vector3(outPos.x - origin.x, 0f, outPos.z - origin.z).magnitude;
                        if (travelled > Mathf.Epsilon
                            && VehicleModule.Component.Components.TryGet(a_id, out var vehicle)
                            && VehicleDriverModule.Component.Components.TryGet(vehicle.DriverActorId, out var driver)) {
                            driver.DistanceTravelled += travelled;
                            driver.Commit(true);
                        }
                    }
                    if (MoveableModule.Component.__f_m_drift(ref moveable)) {
                        moveable.DriftingTime += smoothDelta;
                    } else {
                        if (moveable.DriftingTime == 0f) return;
                        moveable.DriftingTime = 0f;
                    }
                    moveable.Commit(true);
                    return;
                }

                default: // STATIONARY, LOOKAT: no position change
                    return;
            }
        }

        // ================================================================ reset / LOD bookkeeping

        [Restores(MS, "ResetSystemInternal")]
        public static void MoveSystem_ResetSystemInternal(MoveSystem self) {
            MoveSystem.__f_m_pathingResults(self).Clear();
            PathFindingManager.Reset();
            PathGridIslands.WaitForUpdateToComplete();
            self.ClearLodData(); // inlined natively
        }

        [Restores(MS, "GetActorLodLevel")]
        public static int MoveSystem_GetActorLodLevel(MoveSystem self, int a_actorId) =>
            MoveSystem.__f_m_lodObjects(self).TryGetValue(a_actorId, out var lodObject) ? lodObject.LodLevel : -1;

        [Restores(MS, "OnMoveableDestroyed")]
        public static void MoveSystem_OnMoveableDestroyed(MoveSystem self, int a_actorId) {
            var lodObjects = MoveSystem.__f_m_lodObjects(self);
            if (lodObjects.TryGetValue(a_actorId, out var lodObject) && lodObject.BucketIndex >= 0) {
                var bucket = MoveSystem.__f_m_lodUpdateBuckets(self)[lodObject.BucketIndex];
                if (bucket != null) bucket.Remove(lodObject);
            }
            lodObjects.Remove(a_actorId);
        }

        [Restores(MS, "ClearLodData")]
        public static void MoveSystem_ClearLodData(MoveSystem self) {
            MoveSystem.__f_m_lodObjects(self).Clear();
            var buckets = MoveSystem.__f_m_lodUpdateBuckets(self);
            for (int i = 0; i < buckets.Length; i++) {
                if (buckets[i] != null) buckets[i].Clear();
            }
            MoveSystem.__f_m_lodBucketAddIndex(self) = 0;
            MoveSystem.__f_m_lodBucketUpdateIndex(self) = 0;
        }

        // ================================================================ SimManager: the sim thread pass
        // (leaf dependencies outside the movement areas; without them no CanRunOnThread system ever ticks)

        [Restores(SM, ".cctor")]
        public static void SimManager_Cctor() {
            SimManager.TIMING_HISTORY = 200;
            SimManager.StoreTimings = false;
            SimManager.s_waitForThreadToFinish = new ProfilerMarker("WaitForUpdateThreadToFinish");
        }

        // Start of frame (CustomPlayerLoopSystem.OnBeforeEverythingUpdate, inserted first): publish the values the sim
        // thread may not read from Unity itself, then join last frame's threaded pass.
        [Restores(SM, "OnEarlyUpdate")]
        public static void SimManager_OnEarlyUpdate(SimManager self) {
            if (!Application.isPlaying) return;
            SimThreadSafeVars.SetVars();
            self.WaitForUpdateThreadToFinish();
        }

        // End of frame (CustomPlayerLoopSystem.OnPostLateUpdate): hand this frame's delta to the sim thread, creating
        // the thread on first use. The threaded systems run while the main thread renders.
        [Restores(SM, "OnPreLateUpdate")]
        public static void SimManager_OnPreLateUpdate(SimManager self) {
            if (!Application.isPlaying) return;
            if (!GameManager.Instance) return;
            if (!GameManager.Instance.ShouldRunUpdate) return;
            if (self.m_thread == null) {
                self.m_thread = new Thread(new ThreadStart(self.ThreadExecute)) {
                    IsBackground = true,
                    Priority = System.Threading.ThreadPriority.Highest,
                    Name = "SimThread",
                };
                self.m_thread.Start();
            }
            self.m_jobIsDone.Reset();
            self.m_jobIsReadyStart.Set();
        }

        [Restores(SM, "ThreadExecute")]
        public static void SimManager_ThreadExecute(SimManager self) {
            while (!Volatile.Read(ref self.m_stopThread)) {
                try {
                    self.m_jobIsReadyStart.WaitOne();
                    if (Volatile.Read(ref self.m_stopThread)) {
                        self.m_jobIsDone.Set();
                        return;
                    }
                    self.DoUpdateInternal(self.m_dtUpdate, true);
                } catch (Exception e) {
                    // Native catch block: one failing system ends this frame's threaded pass, the thread keeps running.
                    Debug.LogException(e);
                } finally {
                    self.m_jobIsDone.Set();
                }
            }
        }

        [Restores(SM, "get_IsRunningThreadSim")]
        public static bool SimManager_get_IsRunningThreadSim(SimManager self) => !self.m_jobIsDone.IsSet;

        [Restores(SM, "WaitForUpdateThreadToFinish")]
        public static void SimManager_WaitForUpdateThreadToFinish(SimManager self) {
            using (SimManager.s_waitForThreadToFinish.Auto()) {
                if (self.m_thread != null) self.m_jobIsDone.Wait();
            }
        }

        [Restores(SM, "ShutdownThread")]
        public static void SimManager_ShutdownThread(SimManager self) {
            if (self.m_thread == null) return;
            Volatile.Write(ref self.m_stopThread, true);
            self.m_jobIsReadyStart.Set();
            self.m_thread.Join();
            self.m_thread = null;
            self.m_jobIsReadyStart.Dispose();
            self.m_jobIsDone.Dispose();
        }

        [Restores(SM, "DisposeInternal")]
        public static void SimManager_DisposeInternal(SimManager self) {
            self.__base_DisposeInternal();
            self.ShutdownThread();
        }

        // Native does not call base.OnDestroy here.
        [Restores(SM, "OnDestroy")]
        public static void SimManager_OnDestroy(SimManager self) {
            self.ShutdownThread();
            PathFindingManager.Reset();
        }

        // Leaving the game: join the threaded pass, unhook both player-loop callbacks, reset every enabled system and
        // drop the system list (SimManager.Init registers them again for the next game).
        [Restores(SM, "OnGameExitInternal")]
        public static void SimManager_OnGameExitInternal(SimManager self) {
            self.WaitForUpdateThreadToFinish();
            CustomPlayerLoopSystem.OnBeforeEverythingUpdate.RemoveListener(new Action(self.OnEarlyUpdate));
            CustomPlayerLoopSystem.OnPostLateUpdate.RemoveListener(new Action(self.OnPreLateUpdate));
            var systems = SimManager.__bf_Systems(self);
            foreach (var system in systems) system.ResetSystem(); // inlined natively
            systems.Clear();
        }

        [Restores("Core.Sim.Systems.SimSystem", "ResetSystem")]
        public static void SimSystem_ResetSystem(SimSystem self) {
            if (!self.m_enabled) return;
            self.Data.Reset(self.m_tickRate); // inlined natively
            self.ResetSystemInternal();
        }

        [Restores("Core.Sim.Systems.SimSystem/InstanceData", "Reset")]
        public static void InstanceData_Reset(SimSystem.InstanceData self, int a_tickRate) {
            self.TimeUntilNextTick = a_tickRate;
            self.LocalTime = new TimeManager.LocalTimeTicker();
            self.ActorCache.Clear();
            self.ResetInternal();
        }

        [Restores("Core.Sim.SimThreadSafeVars", "SetVars")]
        public static void SimThreadSafeVars_SetVars() {
            SimThreadSafeVars.FrameCount = Time.frameCount;
            SimThreadSafeVars.UnscaledTime = Time.unscaledTime;
            SimThreadSafeVars.ApplicationVersion = Application.version;
        }
    }
}
