using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Calendar;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Sim;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine;
using EmitC = Core.Actors.GridEmit.GridEmitModuleProvider.Component;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.GridEmitSystem (grid emissions: smells / stat / feeling spread from GridEmitModuleProvider actors),
    // translated from isil-annotated/GridEmitSystem.txt and the objdis output (GameAssembly 0x180c159f0..0x180c19b00).
    // The provider component (AddEmission / TickEmission / CanExecute / OnSuccess / IsComplete / CompleteEmission) is in
    // RestoredMisc4Data.cs. Native inlines ProfilerMarker.Auto() scopes; they are written as using blocks.
    public static class RestoredCollectPoolGridEmit {
        const string T = "Core.Sim.Systems.GridEmitSystem";

        // Inlined LocalTimeTicker.CalendarTime copy of the system's instance data.
        static CalendarTime Now(GridEmitSystem self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(GridEmitSystem self) {
            GridEmitSystem.__f_m_spawnedActorEmitDelay(self) = 10;
            GridEmitSystem.__f_m_gridCellCache(self) = new List<int>();
            GridEmitSystem.__f_m_actorCache(self) = new HashSet<int>();
            // base("Grid Emit"): the placeholder ctor chains with a null id.
            SimSystem.__bf_Id(self) = "Grid Emit";
            self.ProfileMarker = new ProfilerMarker("Grid Emit System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            GridEmitSystem.__f_s_validActors() = new HashSet<int>();
            GridEmitSystem.__f_s_invalidActors() = new HashSet<int>();
            GridEmitSystem.__f_s_processFlowProviders() = new ProfilerMarker("ProcessFlowProviders");
            GridEmitSystem.__f_s_canProcessActor() = new ProfilerMarker("CanProcessActor");
            GridEmitSystem.__f_s_completedEmissions() = new HashSet<GridEmissionSO>();
            GridEmitSystem.__f_profiler_processEmitData() = new ProfilerMarker("GridEmitProcessEmitData");
            GridEmitSystem.__f_profiler_processEmitData_Tick() = new ProfilerMarker("GridEmitProcessEmitData.Tick");
            GridEmitSystem.__f_profiler_processEmitData_TryGetNonDestroyed() = new ProfilerMarker("GridEmitProcessEmitData.TryGetNonDestroyed");
            GridEmitSystem.__f_profiler_IsValidTarget() = new ProfilerMarker("GridEmitIsValidTarget");
            GridEmitSystem.__f_profiler_GetAffectedCells() = new ProfilerMarker("GridEmitGetAffectedCells");
        }

        [Restores(T, "get_SpawnedActorEmitDelay")]
        public static int get_SpawnedActorEmitDelay() =>
            GridEmitSystem.__f_m_spawnedActorEmitDelay(SingletonManager<SimManager>.Instance.GetSystem<GridEmitSystem>());

        // No base call natively.
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(GridEmitSystem self) {
            GridEmitSystem.__f_m_gridCellCache(self).Clear();
            GridEmitSystem.__f_m_actorCache(self).Clear();
        }

        // ---------------- tick ----------------

        [Restores(T, "TickInternal")]
        public static void TickInternal(GridEmitSystem self) => self.ProcessFlowProviders();

        [Restores(T, "ProcessFlowProviders")]
        public static void ProcessFlowProviders(GridEmitSystem self) {
            using (GridEmitSystem.__f_s_processFlowProviders().Auto()) {
                self.Data.ActorCache.Clear();
                GridEmitSystem.__f_s_validActors().Clear();
                GridEmitSystem.__f_s_invalidActors().Clear();
                EmitC.Components.GetActors(self.Data.ActorCache);
                foreach (int actorId in self.Data.ActorCache) {
                    if (!self.CanProcessActor(actorId, out Actor actor)) continue;
                    EmitC emitC = EmitC.Components.Get(actorId);
                    if (!self.ProcessProvider(ref emitC)) continue;
                    EmitC.Components.Commit(emitC, true);
                    // Emit actors (pure emitters) are destroyed once every emission has completed.
                    if (Actor.__f_m_actorType(actor) is EmitActorType && emitC.ActiveEmissions.Count == 0)
                        SingletonManager<ActorManager>.Instance.DestroyActor(actor.Id, false);
                }
            }
        }

        // Native reads ActorManager.m_actors / m_actorsToDestroy and the ActorComponent flags inline (not
        // TryGetNonDestroyedActor: there is no id check, and IsActive is required here).
        [Restores(T, "CanProcessActor")]
        public static bool CanProcessActor(GridEmitSystem self, int a_actorId, out Actor a_actor) {
            using (GridEmitSystem.__f_s_canProcessActor().Auto()) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out a_actor)) return false;
                if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(a_actorId)) return false;
                if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent actorC)) return false;
                if (actorC.IsDestroyed || !actorC.IsActive) return false;
                if (VisualModule.Component.Components.TryGet(a_actorId, out VisualModule.Component visualC)
                    && (VisualModule.Component.__f_ShouldHide(ref visualC) || VisualModule.Component.__f_ShouldHideSelf(ref visualC)))
                    return false;
                return true;
            }
        }

        [Restores(T, "ProcessProvider")]
        public static bool ProcessProvider(GridEmitSystem self, ref EmitC a_flowData) {
            bool changed = self.ProcessStaticEmitData(a_flowData.ActorId, a_flowData.Source.EmissionData, ref a_flowData);
            if (a_flowData.ActiveEmissions != null)
                changed |= self.ProcessEmitData(a_flowData.ActorId, a_flowData.ActiveEmissions, ref a_flowData);
            return changed;
        }

        [Restores(T, "ProcessStaticEmitData")]
        public static bool ProcessStaticEmitData(GridEmitSystem self, int a_actorId, List<GridEmissionSO> a_flowData, ref EmitC a_module) {
            bool added = false;
            foreach (GridEmissionSO emission in a_flowData) {
                if (a_module.CompletedEmissions != null && a_module.CompletedEmissions.Contains(emission.GUID)) continue;
                if (a_module.ActiveEmissions != null && a_module.ActiveEmissions.Contains(emission)) continue;
                if (emission.OnlyPlayerCanEmit && !PlayerManager.IsPlayerOrUsedByPlayer(a_actorId)) continue;
                a_module.AddEmission(emission, true);
                added = true;
            }
            return added;
        }

        // Native inlines CalendarTime.GetTotalTimeInMinutes(CalendarManager.Instance.m_data) on the spawn arrival time.
        [Restores(T, "IgnoreEmissions")]
        public static bool IgnoreEmissions(int a_actorId, int a_timeInMinutes, int a_emitDelay) {
            if (!SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawnedC)) return false;
            int arrival = spawnedC.ArrivalTime.GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data);
            return a_timeInMinutes - arrival < a_emitDelay;
        }

        // Native inlines IgnoreEmissions (identical body, called here) and Actor.GetRootActor(Actor) for the target.
        // A null / deprecated emission or one whose lifetime ran out ends the emission loop (native `break`, not `continue`).
        [Restores(T, "ProcessEmitData")]
        public static bool ProcessEmitData(GridEmitSystem self, int a_actorId, List<GridEmissionSO> a_flowData, ref EmitC a_module) {
            using (GridEmitSystem.__f_profiler_processEmitData().Auto()) {
                bool changed = false;
                HashSet<GridEmissionSO> completed = GridEmitSystem.__f_s_completedEmissions();
                completed.Clear();
                int nowMinutes = Now(self).GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data);
                bool ignore = GridEmitSystem.IgnoreEmissions(a_actorId, nowMinutes, GridEmitSystem.__f_m_spawnedActorEmitDelay(self));
                foreach (GridEmissionSO emission in a_flowData) {
                    if (emission == null || emission.DEPRECATED) {
                        completed.Add(emission);
                        break;
                    }
                    if (emission.OnlyPlayerCanEmit && !PlayerManager.IsPlayerOrUsedByPlayer(a_actorId)) continue;
                    if (a_module.TickEmission(emission, Now(self))) {
                        completed.Add(emission);
                        break;
                    }
                    if (ignore) continue;

                    GridEmitPassiveOperation[] passive = emission.Operations.PassiveOperations;
                    if (passive != null && passive.Length != 0) {
                        RotationModule.Component rotC = RotationModule.Component.Components.Get(a_actorId);
                        for (int i = 0; i < emission.Operations.PassiveOperations.Length; i++) {
                            GridEmitPassiveOperation operation = emission.Operations.PassiveOperations[i];
                            operation.Apply(Now(self), a_actorId, rotC.Heading);
                        }
                    }

                    GridEmitSystem.GetAffectedCells(a_actorId, emission.AgentsOnly, emission.Shape, out Vector3 worldOrigin,
                        out GridManager.Grid _, ref GridEmitSystem.__f_m_gridCellCache(self), ref GridEmitSystem.__f_m_actorCache(self), false);
                    using (GridEmitSystem.__f_profiler_processEmitData_Tick().Auto()) {
                        foreach (int targetId in GridEmitSystem.__f_m_actorCache(self)) {
                            if (!GridEmitSystem.IsValid(targetId, out Actor target)) continue;
                            if (!self.IsValidTarget(emission, target)) continue;
                            if (target.Id == a_actorId) continue;
                            int sourceRoot = Actor.GetRootActor(a_actorId);
                            int targetParent = Actor.__f_m_parentId(target);
                            int targetRoot = targetParent > 0 ? Actor.GetRootActor(targetParent) : target.Id;
                            if (sourceRoot == targetRoot) continue;
                            if (!a_module.CanExecute(targetId, emission, Now(self))) continue;
                            if (!self.TryApply(target, a_actorId, worldOrigin, emission)) continue;
                            a_module.OnSuccess(targetId, emission, Now(self));
                            changed = true;
                            if (a_module.IsComplete(emission, Now(self))) {
                                completed.Add(emission);
                                break;
                            }
                        }
                    }
                }
                foreach (GridEmissionSO emission in completed)
                    a_module.CompleteEmission(emission);
                return changed || completed.Count > 0;
            }
        }

        // Valid / invalid ids are cached per tick (cleared in ProcessFlowProviders). Native inlines TypeCanRecieveEmits.
        [Restores(T, "IsValid")]
        public static bool IsValid(int a_actor, out Actor a_nonDestroyedActor) {
            if (GridEmitSystem.__f_s_validActors().Contains(a_actor)
                && SingletonManager<ActorManager>.Instance.TryGetNonDestroyedActor(a_actor, out a_nonDestroyedActor))
                return true;
            if (GridEmitSystem.__f_s_invalidActors().Contains(a_actor)) {
                a_nonDestroyedActor = null;
                return false;
            }
            if (SingletonManager<ActorManager>.Instance.TryGetNonDestroyedActor(a_actor, out a_nonDestroyedActor)
                && GridEmitSystem.TypeCanRecieveEmits(Actor.__f_m_actorType(a_nonDestroyedActor))) {
                GridEmitSystem.__f_s_validActors().Add(a_actor);
                return true;
            }
            GridEmitSystem.__f_s_invalidActors().Add(a_actor);
            return false;
        }

        [Restores(T, "TypeCanRecieveEmits")]
        public static bool TypeCanRecieveEmits(ActorType a_type) {
            if (a_type is PropActorType) return !(a_type is ZonedPropActorType);
            if (a_type is AgentActorType) return true;
            return a_type is PlayerActorType;
        }

        // SpecificTargets (actor types) win over ValidTargets (type refs); with neither every actor is valid.
        [Restores(T, "IsValidTarget")]
        public static bool IsValidTarget(GridEmitSystem self, GridEmissionSO a_emission, Actor a_actor) {
            using (GridEmitSystem.__f_profiler_IsValidTarget().Auto()) {
                if (a_emission.SpecificTargets != null && a_emission.SpecificTargets.Length != 0) {
                    for (int i = 0; i < a_emission.SpecificTargets.Length; i++) {
                        if (a_emission.SpecificTargets[i] == Actor.__f_m_actorType(a_actor)) return true;
                    }
                    return false;
                }
                if (a_emission.ValidTargets != null && a_emission.ValidTargets.Length != 0) {
                    Type actorType = Actor.__f_m_actorType(a_actor).GetType();
                    for (int i = 0; i < a_emission.ValidTargets.Length; i++) {
                        if (a_emission.ValidTargets[i].Type == actorType) return true;
                    }
                    return false;
                }
                return true;
            }
        }

        // Coop host: a driven vehicle uses the driver's interpolated snapshot. Otherwise the inlined LevelPosition.WorldPosition.
        [Restores(T, "GetLatestSnapshotPosition")]
        public static Vector3 GetLatestSnapshotPosition(int a_actorId) {
            if (NetworkState.IsOnlineCoopHost
                && VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicleC)
                && vehicleC.DriverActorId > 0) {
                ServerManager.ConnectionInfo info = SingletonManager<ServerManager>.Instance.GetConnectionInfo(vehicleC.DriverActorId);
                if (info != null) {
                    Interpolator interpolator = SingletonManager<ServerManager>.Instance.m_interpolator;
                    interpolator.RemoteTime = info.RemoteTime;
                    interpolator.StartingLocalTime = info.StartingLocalTime;
                    interpolator.StartingRemoteTime = info.StartingRemoteTime;
                    return SingletonManager<ServerManager>.Instance.m_interpolator.GetLatestSnapshotPosition(a_actorId);
                }
            }
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            return PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;
        }

        // Native: both supported shapes (EShape 0 and 1) collect the cells in radius Distance; other values throw.
        [Restores(T, "GetAffectedCells")]
        public static void GetAffectedCells(int a_sourceActor, bool a_agentsOnly, GridEmitShapeSO a_emissionShape, out Vector3 a_worldOrigin,
            out GridManager.Grid a_grid, ref List<int> a_gridCache, ref HashSet<int> a_actorCache, bool a_useLatestSnapshotInCoop) {
            using (GridEmitSystem.__f_profiler_GetAffectedCells().Auto()) {
                a_gridCache.Clear();
                a_actorCache.Clear();
                PositionModule.Component posC = PositionModule.Component.Components.Get(a_sourceActor);
                ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                a_grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                a_worldOrigin = a_useLatestSnapshotInCoop ? GridEmitSystem.GetLatestSnapshotPosition(a_sourceActor) : levelPos.WorldPosition;
                switch ((int)a_emissionShape.Shape) {
                    case 0:
                    case 1:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
                GridHelper.GetCellsInRadius(a_grid, a_worldOrigin, a_emissionShape.Distance, ref a_gridCache);
                foreach (int cellIndex in a_gridCache) {
                    if (!a_grid.TryGetCellAtIndex(cellIndex, out GridCell cell)) continue;
                    HashSet<int> actors = a_agentsOnly ? cell.Agents : cell.Actors;
                    foreach (int actorId in actors) {
                        if (actorId == a_sourceActor) continue;
                        a_actorCache.Add(actorId);
                    }
                }
            }
        }

        // Native inlines GetCentrePosition(a_targetActor) (identical body, called here). The facing check uses the target's
        // heading; the sample uses the source heading. Sample's return value is ignored natively (only the strength is read).
        [Restores(T, "TryApply")]
        public static bool TryApply(GridEmitSystem self, Actor a_targetActor, int a_sourceActorId, Vector3 a_worldOrigin, GridEmissionSO a_data) {
            RotationModule.Component sourceRotC = RotationModule.Component.Components.Get(a_sourceActorId);
            bool hasTargetRot = RotationModule.Component.Components.TryGet(a_targetActor.Id, out RotationModule.Component targetRotC);
            Vector3 centre = GridEmitSystem.GetCentrePosition(a_targetActor);
            GridEmitShapeSO shape = a_data.Shape;
            Vector3 heading;
            if (!hasTargetRot) {
                heading = sourceRotC.Heading;
            } else {
                heading = sourceRotC.Heading;
                Vector3 targetHeading = targetRotC.Heading;
                if (shape.m_mustBeFacingSource) {
                    Vector2 toSource = new Vector2(a_worldOrigin.x - centre.x, a_worldOrigin.z - centre.z);
                    float angle = Vector2.Angle(new Vector2(targetHeading.x, targetHeading.z), toSource);
                    if (angle > shape.m_facingAngle) return false;
                }
            }
            shape.Sample(heading, new Vector2(centre.x, centre.z), new Vector2(a_worldOrigin.x, a_worldOrigin.z), out float strength);
            if (0f >= strength) return false;
            bool applied = false;
            GridEmitOperation[] operations = a_data.Operations.Operations;
            for (int i = 0; i < operations.Length; i++) {
                GridEmitOperation operation = operations[i];
                // Native builds this heading from the x and y components (not z).
                Vector2 offset = new Vector2(a_worldOrigin.x - centre.x, a_worldOrigin.y - centre.y);
                applied = operation.Apply(Now(self), a_targetActor.Id, a_sourceActorId, offset, strength) | applied;
            }
            return applied;
        }

        [Restores(T, "GetCentrePosition")]
        public static Vector3 GetCentrePosition(Actor a_actor) {
            Vector3 position = GridEmitSystem.GetLatestSnapshotPosition(a_actor.Id);
            ActorType type = Actor.__f_m_actorType(a_actor);
            Vector2 offset = type is PropActorType ? FootprintModule.GetCentreOffset(type) : type.Pivot;
            return position + new Vector3(offset.x, 0f, offset.y);
        }
    }
}
