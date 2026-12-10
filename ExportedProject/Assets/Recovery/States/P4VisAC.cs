using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cameras;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.UI.WorldSpace.Validation;
using Core.Visuals;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Visuals pass 4, part C: VisualRaycastHelper, the build-mode cursor picking. The candidates are the actors
    // standing on the cells the player's camera currently sees (CameraGridCull); the pick is the closest ray hit on
    // their bounds.
    public static class P4VisAC {
        [Restores("Core.Visuals.VisualRaycastHelper", ".cctor")]
        public static void Ray_Cctor() {
            VisualRaycastHelper.__f_s_tryGetVisibleActors() = new ProfilerMarker("VisualRaycastHelper.TryGetVisibleActors");
            VisualRaycastHelper.__f_s_tryGetVisibleActorsWithModule() = new ProfilerMarker("VisualRaycastHelper.TryGetVisibleActorsWithModule");
            VisualRaycastHelper.__f_s_tryGetVisibleActorsWithComponent() = new ProfilerMarker("VisualRaycastHelper.TryGetVisibleActorsWithComponent");
            VisualRaycastHelper.__f_s_doRaycast() = new ProfilerMarker("VisualRaycastHelper.DoRaycast");
            VisualRaycastHelper.__f_s_doRaycast_ActorBounds() = new ProfilerMarker("VisualRaycastHelper.DoRaycast.ActorBounds");
            VisualRaycastHelper.__f_s_doRaycast_Dockable() = new ProfilerMarker("VisualRaycastHelper.DoRaycast.Dockale");
            VisualRaycastHelper.__f_s_doRaycast_Prop() = new ProfilerMarker("VisualRaycastHelper.DoRaycast.Prop");
            VisualRaycastHelper.__f_s_doRaycast_Raycast() = new ProfilerMarker("VisualRaycastHelper.DoRaycast.Raycast");
        }

        // The five TryGetVisibleActors* methods share this prologue in native code (each has its own copy): the cells
        // the player's camera sees, and the grid of the player's level.
        static bool TryGetVisibleCells(int a_playerId, out NativeParallelHashMap<int, int> a_visible) {
            a_visible = default;
            if (!SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_playerId, out PlayerWrapper_Local wrapper)) return false;
            a_visible = CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(wrapper.m_cameraModule)); // inlined VisibleList
            if (!a_visible.IsCreated || a_visible.IsEmpty) return false;
            return true;
        }

        [Restores("Core.Visuals.VisualRaycastHelper", "TryGetVisibleActorsOfType")]
        public static void Ray_TryGetVisibleActorsOfType<T>(int a_playerId, ref HashSet<int> a_actors) where T : ActorType {
            if (!TryGetVisibleCells(a_playerId, out NativeParallelHashMap<int, int> visible)) return;
            if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> seen)) {
                foreach (KeyValue<int, int> pair in visible) {
                    foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[pair.Key].Actors) {
                        if (!seen.Add(actorId)) continue;
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                        if (!(Actor.__f_m_actorType(actor) is T)) continue;
                        if (Actor.__f_m_actorType(actor) is ZonedPropActorType) continue;
                        if (!DisabledActors.CanSelectInBuildMode(actorId, a_playerId, true)) continue;
                        a_actors.Add(actorId);
                    }
                }
            }
        }

        [Restores("Core.Visuals.VisualRaycastHelper", "TryGetVisibleActors")]
        public static void Ray_TryGetVisibleActors(int a_playerId, ref HashSet<int> a_actors) {
            using (VisualRaycastHelper.__f_s_tryGetVisibleActors().Auto()) {
                if (!TryGetVisibleCells(a_playerId, out NativeParallelHashMap<int, int> visible)) return;
                if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return;
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> seen)) {
                    foreach (KeyValue<int, int> pair in visible) {
                        foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[pair.Key].Actors) {
                            if (!seen.Add(actorId)) continue;
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                            if (Actor.__f_m_actorType(actor) is ZonedPropActorType) continue;
                            if (!DisabledActors.CanSelectInBuildMode(actorId, a_playerId, true)) continue;
                            a_actors.Add(actorId);
                        }
                    }
                }
            }
        }

        [Restores("Core.Visuals.VisualRaycastHelper", "TryGetVisibleActorsWithModule")]
        public static void Ray_TryGetVisibleActorsWithModule<T>(int a_playerId, ref HashSet<int> a_actors) where T : ActorModule {
            using (VisualRaycastHelper.__f_s_tryGetVisibleActorsWithModule().Auto()) {
                if (!TryGetVisibleCells(a_playerId, out NativeParallelHashMap<int, int> visible)) return;
                if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return;
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> seen)) {
                    foreach (KeyValue<int, int> pair in visible) {
                        foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[pair.Key].Actors) {
                            if (!seen.Add(actorId)) continue;
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                            if (!Actor.__f_m_actorType(actor).HasModule<T>(out T _)) continue;
                            if (!DisabledActors.CanSelectInBuildMode(actorId, a_playerId, true)) continue;
                            a_actors.Add(actorId);
                        }
                    }
                }
            }
        }

        [Restores("Core.Visuals.VisualRaycastHelper", "TryGetVisibleActorsWithComponent")]
        public static void Ray_TryGetVisibleActorsWithComponent<T>(int a_playerId, ref HashSet<int> a_actors, Func<int, bool> a_validationFunc) where T : IActorComponent {
            using (VisualRaycastHelper.__f_s_tryGetVisibleActorsWithComponent().Auto()) {
                if (!TryGetVisibleCells(a_playerId, out NativeParallelHashMap<int, int> visible)) return;
                if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return;
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> seen)) {
                    foreach (KeyValue<int, int> pair in visible) {
                        foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[pair.Key].Actors) {
                            if (!seen.Add(actorId)) continue;
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                            if (!actor.HasComponent(typeof(T))) continue;
                            if (!DisabledActors.CanSelectInBuildMode(actorId, a_playerId, true)) continue;
                            if (a_validationFunc != null && !a_validationFunc(actorId)) continue;
                            a_actors.Add(actorId);
                        }
                    }
                }
            }
        }

        [Restores("Core.Visuals.VisualRaycastHelper", "TryGetVisibleActorsWithComponent")]
        public static void Ray_TryGetVisibleActorsWithComponent<T>(int a_playerId, ref HashSet<int> a_actors) where T : IActorComponent {
            using (VisualRaycastHelper.__f_s_tryGetVisibleActorsWithComponent().Auto()) {
                if (!TryGetVisibleCells(a_playerId, out NativeParallelHashMap<int, int> visible)) return;
                if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return;
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> seen)) {
                    foreach (KeyValue<int, int> pair in visible) {
                        foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[pair.Key].Actors) {
                            if (!seen.Add(actorId)) continue;
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                            if (!actor.HasComponent(typeof(T))) continue;
                            if (!DisabledActors.CanSelectInBuildMode(actorId, a_playerId, true)) continue;
                            a_actors.Add(actorId);
                        }
                    }
                }
            }
        }

        // Closest ray hit among the candidates. Actors with an ActorBoundsModule are tested box by box (a_id = the
        // name of the box hit); dockables use their dock raycast bounds and are skipped when their dock faces away
        // from the camera; everything else uses the prop bounds.
        [Restores("Core.Visuals.VisualRaycastHelper", "DoRaycast")]
        public static bool Ray_DoRaycast(Camera a_camera, Vector3 a_screenPoint, HashSet<int> a_actors, out int a_target, out string a_id) {
            using (VisualRaycastHelper.__f_s_doRaycast().Auto()) {
                a_screenPoint.z = 0f;
                float closest = float.PositiveInfinity;
                Ray ray = a_camera.ScreenPointToRay(a_screenPoint);
                Vector3 toCamera = (a_camera.transform.position - ray.origin).normalized;
                a_target = -1;
                a_id = string.Empty;

                foreach (int actorId in a_actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;

                    if (Actor.__f_m_actorType(actor).HasModule(typeof(ActorBoundsModule))) {
                        using (VisualRaycastHelper.__f_s_doRaycast_ActorBounds().Auto())
                        using (ThreadSafeListPool<ActorBoundsModule.RuntimeBounds>.Get(out List<ActorBoundsModule.RuntimeBounds> runtimeBounds)) {
                            if (!ActorBoundsModule.TryGetUnityWorldBounds(actorId, ref runtimeBounds)) continue;
                            foreach (ActorBoundsModule.RuntimeBounds entry in runtimeBounds) {
                                Bounds box = entry.Bounds;
                                if (box.IntersectRay(ray, out float boxDistance) && closest > boxDistance) {
                                    a_target = actorId;
                                    closest = boxDistance;
                                    a_id = entry.Name;
                                }
                            }
                        }
                        continue;
                    }

                    Bounds bounds;
                    if (Actor.__f_m_actorType(actor) is DockableActorType) {
                        using (VisualRaycastHelper.__f_s_doRaycast_Dockable().Auto()) {
                            if (Actor.__f_m_parentId(actor) > 0 // inlined HasParent
                                && DockModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out DockModule.Component dock)
                                && !PlacementValidation_Dockable.IsDockFacing(ref dock, toCamera, 0f))
                                continue;
                            bounds = DockHelper.GetRaycastBoundsInUnitySpace(actorId);
                        }
                    } else {
                        using (VisualRaycastHelper.__f_s_doRaycast_Prop().Auto()) {
                            bounds = ActorBoundsModule.GetBoundsForProp(actorId);
                        }
                    }

                    using (VisualRaycastHelper.__f_s_doRaycast_Raycast().Auto()) {
                        if (bounds.IntersectRay(ray, out float distance) && closest > distance) {
                            a_target = actorId;
                            closest = distance;
                            a_id = "";
                        }
                    }
                }

                return a_target > 0;
            }
        }
    }
}
