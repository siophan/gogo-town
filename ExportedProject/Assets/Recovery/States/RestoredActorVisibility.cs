using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Cameras;
using Unity.Collections;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Visuals;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using AV = Core.Visuals.ActorVisibility;

namespace GGT.Recovery.States {
    // Core.Visuals.ActorVisibility: cell-based actor visibility (camera-visible grid cells -> visible actor set,
    // pending show/hide queues, per-player preload). Restored from native ISIL.
    public static class RestoredActorVisibility {
        static Vector3 WorldPos(ref LevelPosition lp) =>
            LevelPosition.__f_m_localOffsetRotation(ref lp) == 0 ? LevelPosition.__bf_RawWorldPosition(ref lp) : LevelPosition.__bf_RotatedWorldPosition(ref lp);

        // approx: native pools rented sets in ActorVisibility.s_cellSetPool (Stack<T>, whose mscorlib type ref does not
        // resolve against netstandard here); an equivalent private stack is used, it is only touched by Rent/Return.
        static readonly Stack<HashSet<int>> s_cellSetPool = new Stack<HashSet<int>>();

        // Native iterates CameraGridCull.m_visibleCells directly; here its keys are copied to a temp NativeArray first.
        static bool TryGetVisibleCellKeys(CameraGridCull a_cull, out NativeArray<int> a_keys) {
            a_keys = default;
            if (a_cull == null) return false;
            var map = CameraGridCull.__f_m_visibleCells(a_cull);
            if (!map.IsCreated) return false;
            a_keys = map.GetKeyArray(Allocator.Temp);
            if (a_keys.Length == 0) { a_keys.Dispose(); return false; }
            return true;
        }

        static bool Enabled(ref VisualModule.Component c) =>
            !VisualModule.Component.__f_ShouldHide(ref c) && !VisualModule.Component.__f_ShouldHideSelf(ref c);

        [Restores("Core.Visuals.ActorVisibility", ".cctor")]
        public static void Cctor() {
            AV.__f_s_visibleActors() = new List<int>();
            AV.__f_s_newVisibleActors() = new List<int>();
            AV.__f_s_hiddenActors() = new List<int>();
            AV.__f_s_actors() = new List<int>();
            AV.__f_s_visibleSet() = new HashSet<int>();
            AV.__f_s_pendingVisibleActors() = new HashSet<int>();
            AV.__f_s_dirtyActors() = new HashSet<int>();
            AV.__f_s_pendingHideActors() = new HashSet<int>();
            AV.s_preloadedVisuals = new HashSet<int>();
            AV.__f_s_visibleCellsByGrid() = new Dictionary<GridManager.Grid, HashSet<int>>();
            AV.__f_s_currVisibleCellsByGrid() = new Dictionary<GridManager.Grid, HashSet<int>>();
            AV.__f_s_visibleCellBoundsByGrid() = new Dictionary<GridManager.Grid, AV.VisibleCellBounds>();
            AV.__f_s_playerPreload() = new Dictionary<ELocalPlayerId, AV.PlayerPreloadState>();
            AV.__f_s_activePreloadGrids() = new HashSet<GridManager.Grid>();
            AV.__f_s_preloadReconcileActors() = new HashSet<int>();
            AV.__f_s_distanceForceImmediateLoadSq() = 225;
            AV.__f_s_minHideCountPerFrame() = 8;
            AV.__f_s_hidesPerFrameDivisor() = 8;
            AV.__f_s_buildCurrVisibleCells() = new ProfilerMarker("ActorVisibility.BuildCurrVisibleCells");
            AV.__f_s_processCellsAdded() = new ProfilerMarker("ActorVisibility.ProcessCellsAdded");
            AV.__f_s_processCellsRemoved() = new ProfilerMarker("ActorVisibility.ProcessCellsRemoved");
            AV.__f_s_processDirtyActors() = new ProfilerMarker("ActorVisibility.ProcessDirtyActors");
            AV.__f_s_processPendingHides() = new ProfilerMarker("ActorVisibility.ProcessPendingHides");
            AV.__f_s_preloadReconcile() = new ProfilerMarker("ActorVisibility.PreloadReconcile");
            AV.__f_s_promotePending() = new ProfilerMarker("ActorVisibility.PromotePending");
            AV.__f_s_preload() = new ProfilerMarker("ActorVisibility.Preload");
        }

        // ---- cell-set pool ----

        [Restores("Core.Visuals.ActorVisibility", "RentCellSet")]
        public static HashSet<int> RentCellSet() =>
            s_cellSetPool.Count > 0 ? s_cellSetPool.Pop() : new HashSet<int>();

        [Restores("Core.Visuals.ActorVisibility", "ReturnCellSet")]
        public static void ReturnCellSet(HashSet<int> a_set) {
            a_set.Clear();
            s_cellSetPool.Push(a_set);
        }

        [Restores("Core.Visuals.ActorVisibility", "ReturnAllCellSets")]
        public static void ReturnAllCellSets(Dictionary<GridManager.Grid, HashSet<int>> a_dict) {
            foreach (var kv in a_dict) {
                kv.Value.Clear();
                s_cellSetPool.Push(kv.Value);
            }
            a_dict.Clear();
        }

        // ---- queries ----

        [Restores("Core.Visuals.ActorVisibility", "HasDeferredLoads")]
        public static bool HasDeferredLoads(ELocalPlayerId a_playerId) {
            if (!AV.__f_s_playerPreload().TryGetValue(a_playerId, out var state)) return false;
            return state.LastLoadCount > 0 || state.SwapTimer > 0;
        }

        [Restores("Core.Visuals.ActorVisibility", "HasAnyDeferredLoads")]
        public static bool HasAnyDeferredLoads() {
            foreach (var kv in AV.__f_s_playerPreload())
                if (kv.Value.LastLoadCount > 0 || kv.Value.SwapTimer > 0) return true;
            return false;
        }

        [Restores("Core.Visuals.ActorVisibility", "HasPendingUnloads")]
        public static bool HasPendingUnloads() =>
            AV.__f_s_preloadReconcileActors().Count > 0 || AV.__f_s_pendingHideActors().Count > 0;

        [Restores("Core.Visuals.ActorVisibility", "GetVisibilityState")]
        public static AV.VisibleState GetVisibilityState(ELocalPlayerId a_playerId) =>
            AV.__f_s_playerPreload().TryGetValue(a_playerId, out var state) ? state.State : AV.VisibleState.NORMAL;

        [Restores("Core.Visuals.ActorVisibility", "IsAnyPreloading")]
        public static bool IsAnyPreloading() {
            foreach (var kv in AV.__f_s_playerPreload())
                if (kv.Value.State == AV.VisibleState.PRELOAD) return true;
            return false;
        }

        [Restores("Core.Visuals.ActorVisibility", "IsVisibleToLocalPlayer")]
        public static bool IsVisibleToLocalPlayer(ELocalPlayerId a_playerId, LevelData.Level a_level, Vector3 a_worldPosition) {
            var grids = SingletonManager<GridManager>.Instance;
            var grid = grids.m_indexToGrid[(int)a_level];
            if (grid == null) return false;
            if (!grids.TryGetCellForWorldPosition(grid, a_worldPosition, out GridCell cell)) return false;
            if (!SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return false;
            if (Grid2D.__f_m_level(SingletonManager<GridManager>.Instance.m_activeGrids[a_playerId]) != a_level) return false;
            return wrapper.m_cameraModule.GridIndexVisible(cell.Index);
        }

        // ---- lifecycle / events ----

        [Restores("Core.Visuals.ActorVisibility", "OnGamePreStart")]
        public static void OnGamePreStart() {
            if (AV.__f_s_eventsRegistered()) return;
            SingletonManager<GridManager>.Instance.OnActorMoved.AddListener(AV.EVENT_OnActorMoved);
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(AV.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<VisualModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(AV.EVENT_OnVisualComponentChanged));
            AV.__f_s_eventsRegistered() = true;
        }

        [Restores("Core.Visuals.ActorVisibility", "OnGameExit")]
        public static void OnGameExit() {
            if (AV.__f_s_eventsRegistered()) {
                SingletonManager<GridManager>.Instance.OnActorMoved.RemoveListener(AV.EVENT_OnActorMoved);
                SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(AV.EVENT_OnActorCreated);
                SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<VisualModule.Component>(
                    new ComponentManagerEvents.ComponentEvents.Delegate(AV.EVENT_OnVisualComponentChanged));
                AV.__f_s_eventsRegistered() = false;
            }
            AV.__f_s_visibleActors().Clear();
            AV.__f_s_newVisibleActors().Clear();
            AV.__f_s_hiddenActors().Clear();
            AV.__f_s_actors().Clear();
            AV.__f_s_visibleSet().Clear();
            AV.__f_s_pendingVisibleActors().Clear();
            AV.__f_s_dirtyActors().Clear();
            AV.__f_s_pendingHideActors().Clear();
            AV.s_preloadedVisuals.Clear();
            AV.__f_s_activePreloadGrids().Clear();
            AV.__f_s_preloadReconcileActors().Clear();
            AV.__f_s_reconcileKeptTotal() = 0;
            AV.__f_s_reconcileQueuedTotal() = 0;
            AV.__f_s_playerPreload().Clear();
            AV.s_lastVisualLoadCount = 0;
            AV.__f_s_priorityCameraContext() = default;
            AV.__f_s_prevPriorityCameraPosition() = Vector3.zero;
            AV.__f_s_hasPrevPriorityCameraPosition() = false;
            ReturnAllCellSets(AV.__f_s_visibleCellsByGrid());
            ReturnAllCellSets(AV.__f_s_currVisibleCellsByGrid());
            AV.__f_s_visibleCellBoundsByGrid().Clear();
        }

        [Restores("Core.Visuals.ActorVisibility", "OnLevelChanged")]
        public static void OnLevelChanged() {
            ReturnAllCellSets(AV.__f_s_visibleCellsByGrid());
            foreach (int id in AV.__f_s_visibleSet()) AV.__f_s_dirtyActors().Add(id);
        }

        [Restores("Core.Visuals.ActorVisibility", "OnActorDestroyed")]
        public static void OnActorDestroyed(int a_actorId) {
            AV.__f_s_visibleSet().Remove(a_actorId);
            AV.__f_s_pendingVisibleActors().Remove(a_actorId);
            AV.__f_s_dirtyActors().Remove(a_actorId);
            AV.__f_s_pendingHideActors().Remove(a_actorId);
            AV.__f_s_preloadReconcileActors().Remove(a_actorId);
        }

        [Restores("Core.Visuals.ActorVisibility", "EVENT_OnActorMoved")]
        public static void EVENT_OnActorMoved(int a_actorId, GridManager.Grid a_from, GridManager.Grid a_to) => AV.__f_s_dirtyActors().Add(a_actorId);

        [Restores("Core.Visuals.ActorVisibility", "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(Actor a_actor) {
            if (a_actor == null) return;
            AV.__f_s_dirtyActors().Add(a_actor.Id);
        }

        [Restores("Core.Visuals.ActorVisibility", "EVENT_OnVisualComponentChanged")]
        public static void EVENT_OnVisualComponentChanged(int a_actorId) => AV.__f_s_dirtyActors().Add(a_actorId);

        // ---- per-player preload state ----

        [Restores("Core.Visuals.ActorVisibility", "ForceImmediateLoadAllPlayers")]
        public static void ForceImmediateLoadAllPlayers() {
            var players = SingletonManager<PlayerManager>.Instance;
            if (players == null) return;
            foreach (var wrapper in players.m_localPlayers.Values)
                if (wrapper != null) wrapper.ActorVisibilityCheckNeedsImmediateLoad = true;
        }

        [Restores("Core.Visuals.ActorVisibility", "SetVisibilityState")]
        public static void SetVisibilityState(ELocalPlayerId a_playerId, AV.VisibleState a_state) {
            AV.__f_s_playerPreload().TryGetValue(a_playerId, out var state);
            if (state.State != a_state) {
                if (a_state == AV.VisibleState.PRELOAD) state.TotalLoaded = 0;
                state.State = a_state;
                state.SwapTimer = 5;
            }
            AV.__f_s_playerPreload()[a_playerId] = state;
        }

        [Restores("Core.Visuals.ActorVisibility", "SetVisibilityStateAllPlayers")]
        public static void SetVisibilityStateAllPlayers(AV.VisibleState a_state) {
            var players = SingletonManager<PlayerManager>.Instance;
            if (players == null) return;
            foreach (var wrapper in players.m_localPlayers.Values)
                if (wrapper != null) AV.SetVisibilityState(PlayerWrapper_Local.__bf_LocalId(wrapper), a_state);
        }

        // ---- per-frame entry points ----

        [Restores("Core.Visuals.ActorVisibility", "RecalculateActiveActors")]
        public static void RecalculateActiveActors(bool a_flushUnloads) {
            AV.__f_s_visibleActors().Clear();
            AV.__f_s_newVisibleActors().Clear();
            AV.__f_s_hiddenActors().Clear();
            AV.__f_s_actors().Clear();
            AV.CalcVisible(a_flushUnloads);
            var visuals = SingletonManager<VisualManager>.Instance;
            if (visuals != null) visuals.OnVisualSystemTick(AV.__f_s_visibleActors(), AV.__f_s_newVisibleActors(), AV.__f_s_hiddenActors());
        }

        [Restores("Core.Visuals.ActorVisibility", "RefreshActorVisibility")]
        public static void RefreshActorVisibility(bool a_flushUnloads) {
            AV.__f_s_visibleActors().Clear();
            AV.__f_s_newVisibleActors().Clear();
            AV.__f_s_hiddenActors().Clear();
            AV.__f_s_actors().Clear();
            AV.CalcVisible(a_flushUnloads);
        }

        [Restores("Core.Visuals.ActorVisibility", "CalcVisible")]
        public static void CalcVisible(bool a_flushUnloads) {
            var visualC = default(VisualModule.Component);
            AV.__f_s_activePreloadGrids().Clear();

            // Per-player preload ticking.
            if (AV.__f_s_playerPreload().Count > 0) {
                using (ThreadSafeListPool<ELocalPlayerId>.Get(out var ids)) {
                    foreach (var key in AV.__f_s_playerPreload().Keys) ids.Add(key);
                    foreach (var id in ids) {
                        var state = AV.__f_s_playerPreload()[id];
                        if (state.SwapTimer > 0) state.SwapTimer--;
                        if (state.State == AV.VisibleState.PRELOAD) {
                            if (SingletonManager<PlayerManager>.Instance.TryGetLocalWrapper(id, out _)) {
                                if (SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(id, out var preloadGrid) && preloadGrid != null)
                                    AV.__f_s_activePreloadGrids().Add(preloadGrid);
                                using (AV.__f_s_preload().Auto()) state.LastLoadCount = AV.DoPreloadForPlayer(id, ref visualC);
                                state.TotalLoaded += state.LastLoadCount;
                            } else {
                                state.State = AV.VisibleState.NORMAL;
                                state.LastLoadCount = 0;
                            }
                        } else {
                            state.LastLoadCount = 0;
                        }
                        AV.__f_s_playerPreload()[id] = state;
                    }
                }
            }

            // Gather the camera-visible grid cells of every non-preloading local player.
            bool anyImmediate = false;
            using (AV.__f_s_buildCurrVisibleCells().Auto()) {
                AV.ReturnAllCellSets(AV.__f_s_currVisibleCellsByGrid());
                AV.__f_s_visibleCellBoundsByGrid().Clear();
                foreach (var wrapper in SingletonManager<PlayerManager>.Instance.m_localPlayers.Values) {
                    var localId = PlayerWrapper_Local.__bf_LocalId(wrapper);
                    if (AV.GetVisibilityState(localId) == AV.VisibleState.PRELOAD) continue;
                    if (!PositionModule.Component.Components.TryGet(wrapper.ActorId, out var posC)) continue;
                    ref var pos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                    if (!wrapper.ActorVisibilityCheckNeedsImmediateLoad) {
                        var cache = wrapper.ActorVisibilityCheckPosCache;
                        if (LevelPosition.__f_m_level(ref cache) != LevelPosition.__f_m_level(ref pos)) {
                            wrapper.ActorVisibilityCheckNeedsImmediateLoad = true;
                        } else if ((WorldPos(ref cache) - WorldPos(ref pos)).sqrMagnitude > (float)AV.__f_s_distanceForceImmediateLoadSq()) {
                            wrapper.ActorVisibilityCheckNeedsImmediateLoad = true;
                        }
                    }
                    wrapper.ActorVisibilityCheckPosCache = pos;
                    if (wrapper.ActorVisibilityCheckNeedsImmediateLoad) anyImmediate = true;

                    if (!SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(localId, out var grid) || grid == null) continue;
                    if (!TryGetVisibleCellKeys(PlayerCamera.__f_m_cameraGridCull(wrapper.m_cameraModule), out var cells)) continue;
                    if (!AV.__f_s_currVisibleCellsByGrid().TryGetValue(grid, out var set)) {
                        set = AV.RentCellSet();
                        AV.__f_s_currVisibleCellsByGrid()[grid] = set;
                    }
                    if (!AV.__f_s_visibleCellBoundsByGrid().TryGetValue(grid, out var bounds)) {
                        bounds.Min = new Vector2Int(int.MaxValue, int.MaxValue);
                        bounds.Max = new Vector2Int(int.MinValue, int.MinValue);
                    }
                    foreach (int cellIndex in cells) {
                        set.Add(cellIndex);
                        if (GridHelper.GetGridCoordinatesAtIndex(grid, cellIndex, out Vector2Int coord)) {
                            bounds.Min = Vector2Int.Min(bounds.Min, coord);
                            bounds.Max = Vector2Int.Max(bounds.Max, coord);
                        }
                    }
                    cells.Dispose();
                    AV.__f_s_visibleCellBoundsByGrid()[grid] = bounds;
                }
            }

            using (AV.__f_s_processCellsAdded().Auto()) {
                foreach (var kv in AV.__f_s_currVisibleCellsByGrid()) {
                    AV.__f_s_visibleCellsByGrid().TryGetValue(kv.Key, out var prev);
                    AV.ProcessCellsAdded(kv.Key, kv.Value, prev, ref visualC);
                }
            }
            using (AV.__f_s_processCellsRemoved().Auto()) {
                foreach (var kv in AV.__f_s_visibleCellsByGrid()) {
                    AV.__f_s_currVisibleCellsByGrid().TryGetValue(kv.Key, out var curr);
                    AV.ProcessCellsRemoved(kv.Key, curr, kv.Value, ref visualC);
                }
            }
            using (AV.__f_s_processDirtyActors().Auto()) AV.ProcessDirtyActors(ref visualC);
            using (AV.__f_s_processPendingHides().Auto())
                AV.ProcessPendingHides(ref visualC, anyImmediate || a_flushUnloads || CameraGridCull.ForceVisible);
            using (AV.__f_s_preloadReconcile().Auto()) AV.ProcessPreloadReconcile(ref visualC, a_flushUnloads);
            using (AV.__f_s_promotePending().Auto()) AV.PromotePending(ref visualC, anyImmediate);

            if (anyImmediate) {
                foreach (var wrapper in SingletonManager<PlayerManager>.Instance.m_localPlayers.Values) {
                    if (wrapper == null) continue;
                    if (AV.GetVisibilityState(PlayerWrapper_Local.__bf_LocalId(wrapper)) == AV.VisibleState.PRELOAD) continue;
                    wrapper.ActorVisibilityCheckNeedsImmediateLoad = false;
                }
            }

            var swap = AV.__f_s_visibleCellsByGrid();
            AV.__f_s_visibleCellsByGrid() = AV.__f_s_currVisibleCellsByGrid();
            AV.__f_s_currVisibleCellsByGrid() = swap;
        }

        [Restores("Core.Visuals.ActorVisibility", "DoPreloadForPlayer")]
        public static int DoPreloadForPlayer(ELocalPlayerId a_playerId, ref VisualModule.Component visualC) {
            int loaded = 0;
            if (!SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(a_playerId, out var grid) || grid == null) return 0;
            var level = Grid2D.__f_m_level(grid);
            using (ThreadSafeListPool<int>.Get(out var actors)) {
                VisualModule.Component.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (!visualC.TryGet(actorId)) continue;
                    if (!PositionModule.Component.Components.TryGet(actorId, out var posC)) continue;
                    if (LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)) != level) continue;
                    if (!Enabled(ref visualC)) continue;
                    if (!AV.s_preloadedVisuals.Add(actorId)) continue;
                    if (AV.__f_s_visibleSet().Add(actorId)) AV.__f_s_pendingVisibleActors().Remove(actorId);
                    AV.__f_s_pendingHideActors().Remove(actorId);
                    AV.__f_s_preloadReconcileActors().Add(actorId);
                    AV.SetActorVisible(actorId, ref visualC);
                    if (++loaded >= 256) break;
                }
            }
            return loaded;
        }

        [Restores("Core.Visuals.ActorVisibility", "IsActorOnActivePreloadGrid")]
        public static bool IsActorOnActivePreloadGrid(int a_actorId) {
            if (AV.__f_s_activePreloadGrids().Count == 0) return false;
            if (!GridHelper.TryGetGrid(a_actorId, out var grid) || grid == null) return false;
            return AV.__f_s_activePreloadGrids().Contains(grid);
        }

        [Restores("Core.Visuals.ActorVisibility", "ProcessPreloadReconcile")]
        public static void ProcessPreloadReconcile(ref VisualModule.Component a_visualC, bool a_flushAll) {
            if (AV.__f_s_preloadReconcileActors().Count == 0) return;
            int budget = a_flushAll ? int.MaxValue : 128;
            using (ThreadSafeListPool<int>.Get(out var list)) {
                list.AddRange(AV.__f_s_preloadReconcileActors());
                int processed = 0;
                foreach (int actorId in list) {
                    if (processed >= budget) break;
                    if (AV.IsActorOnActivePreloadGrid(actorId)) continue;
                    processed++;
                    AV.__f_s_preloadReconcileActors().Remove(actorId);
                    if (a_visualC.TryGet(actorId) && Enabled(ref a_visualC) && AV.IsActorInAnyVisibleCellIndex(actorId)) {
                        AV.__f_s_reconcileKeptTotal()++;
                        continue;
                    }
                    AV.__f_s_reconcileQueuedTotal()++;
                    AV.HideActor(actorId, ref a_visualC, true);
                }
                // Totals only feed a LOGGING-conditional summary; reset once the reconcile set drains.
                if (AV.__f_s_preloadReconcileActors().Count == 0 && (AV.__f_s_reconcileKeptTotal() > 0 || AV.__f_s_reconcileQueuedTotal() > 0)) {
                    AV.__f_s_reconcileKeptTotal() = 0;
                    AV.__f_s_reconcileQueuedTotal() = 0;
                }
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "ProcessCellsAdded")]
        public static void ProcessCellsAdded(GridManager.Grid a_grid, HashSet<int> a_currCells, HashSet<int> a_prevCells, ref VisualModule.Component a_visualC) {
            foreach (int cellIndex in a_currCells) {
                if (a_prevCells != null && a_prevCells.Contains(cellIndex)) continue;
                var cells = Grid2D<GridCell>.__f_m_cells(a_grid);
                if (cellIndex < 0 || cellIndex >= cells.Length) continue;
                foreach (int actorId in cells[cellIndex].Actors) {
                    if (AV.__f_s_visibleSet().Contains(actorId)) continue;
                    if (!a_visualC.TryGet(actorId)) continue;
                    if (!Enabled(ref a_visualC)) continue;
                    AV.__f_s_visibleSet().Add(actorId);
                    AV.__f_s_pendingHideActors().Remove(actorId);
                    if (a_visualC.State == VisualModule.Component.EState.Visible) continue;
                    AV.__f_s_pendingVisibleActors().Add(actorId);
                }
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "ProcessCellsRemoved")]
        public static void ProcessCellsRemoved(GridManager.Grid a_grid, HashSet<int> a_currCells, HashSet<int> a_prevCells, ref VisualModule.Component a_visualC) {
            using (ThreadSafeHashSetPool<int>.Get(out var seen)) {
                foreach (int cellIndex in a_prevCells) {
                    if (a_currCells != null && a_currCells.Contains(cellIndex)) continue;
                    var cells = Grid2D<GridCell>.__f_m_cells(a_grid);
                    if (cellIndex < 0 || cellIndex >= cells.Length) continue;
                    foreach (int actorId in cells[cellIndex].Actors) {
                        if (!AV.__f_s_visibleSet().Contains(actorId)) continue;
                        if (!seen.Add(actorId)) continue;
                        if (AV.IsActorInAnyVisibleCellIndex(actorId)) continue;
                        if (AV.IsActorOnActivePreloadGrid(actorId)) {
                            AV.__f_s_preloadReconcileActors().Add(actorId);
                            continue;
                        }
                        AV.HideActor(actorId, ref a_visualC, true);
                    }
                }
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "ProcessDirtyActors")]
        public static void ProcessDirtyActors(ref VisualModule.Component a_visualC) {
            if (AV.__f_s_dirtyActors().Count == 0) return;
            using (ThreadSafeListPool<int>.Get(out var list)) {
                list.AddRange(AV.__f_s_dirtyActors());
                AV.__f_s_dirtyActors().Clear();
                for (int i = 0; i < list.Count; i++) {
                    int actorId = list[i];
                    if (AV.IsActorOnActivePreloadGrid(actorId)) {
                        AV.__f_s_preloadReconcileActors().Add(actorId);
                        continue;
                    }
                    bool wasVisible = AV.__f_s_visibleSet().Contains(actorId);
                    if (a_visualC.TryGet(actorId)) {
                        bool shouldBeVisible = false;
                        if (Enabled(ref a_visualC)) {
                            shouldBeVisible = AV.IsActorInAnyVisibleCellIndex(actorId);
                            if (shouldBeVisible && !wasVisible) {
                                AV.__f_s_visibleSet().Add(actorId);
                                AV.__f_s_pendingHideActors().Remove(actorId);
                                if (a_visualC.State != VisualModule.Component.EState.Visible) AV.__f_s_pendingVisibleActors().Add(actorId);
                                continue;
                            }
                        }
                        if (wasVisible && !shouldBeVisible) AV.HideActor(actorId, ref a_visualC, false);
                    } else {
                        if (wasVisible) {
                            AV.__f_s_visibleSet().Remove(actorId);
                            AV.__f_s_pendingVisibleActors().Remove(actorId);
                        }
                        AV.__f_s_pendingHideActors().Remove(actorId);
                    }
                }
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "HideActor")]
        public static void HideActor(int a_actorId, ref VisualModule.Component a_visualC, bool a_defer) {
            AV.__f_s_visibleSet().Remove(a_actorId);
            AV.__f_s_pendingVisibleActors().Remove(a_actorId);
            if (!a_visualC.TryGet(a_actorId) || a_visualC.State != VisualModule.Component.EState.Visible) return;
            if (a_defer) {
                AV.__f_s_pendingHideActors().Add(a_actorId);
                return;
            }
            AV.__f_s_pendingHideActors().Remove(a_actorId);
            if (AV.SetHidden(a_actorId, ref a_visualC)) AV.__f_s_hiddenActors().Add(a_actorId);
        }

        [Restores("Core.Visuals.ActorVisibility", "ProcessPendingHides")]
        public static void ProcessPendingHides(ref VisualModule.Component a_visualC, bool a_hideAll) {
            if (AV.__f_s_pendingHideActors().Count == 0) return;
            int budget = a_hideAll
                ? AV.__f_s_pendingHideActors().Count
                : Math.Max(AV.__f_s_minHideCountPerFrame(), AV.__f_s_pendingHideActors().Count / AV.__f_s_hidesPerFrameDivisor());
            using (ThreadSafeListPool<int>.Get(out var processed)) {
                foreach (int actorId in AV.__f_s_pendingHideActors()) {
                    if (processed.Count >= budget) break;
                    processed.Add(actorId);
                    if (AV.__f_s_visibleSet().Contains(actorId)) continue;
                    if (!a_visualC.TryGet(actorId) || a_visualC.State != VisualModule.Component.EState.Visible) continue;
                    if (AV.SetHidden(actorId, ref a_visualC)) AV.__f_s_hiddenActors().Add(actorId);
                }
                foreach (int actorId in processed) AV.__f_s_pendingHideActors().Remove(actorId);
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "IsActorInAnyVisibleCellIndex")]
        public static bool IsActorInAnyVisibleCellIndex(int a_actorId) {
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var posC)) return false;
            var grids = SingletonManager<GridManager>.Instance;
            if (!grids.IsActiveLevel(LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)))) return false;
            if (!GridHelper.TryGetGrid(a_actorId, out var grid) || grid == null) return false;
            if (!AV.__f_s_currVisibleCellsByGrid().TryGetValue(grid, out var cells)) return false;
            if (AV.__f_s_visibleCellBoundsByGrid().TryGetValue(grid, out var bounds)
                && SingletonManager<GridManager>.Instance.TryGetActorCellBounds(a_actorId, out var min, out var max)) {
                if (max.x < bounds.Min.x || min.x > bounds.Max.x || max.y < bounds.Min.y || min.y > bounds.Max.y) return false;
            }
            return SingletonManager<GridManager>.Instance.IsActorInAnyOfCells(a_actorId, cells);
        }

        [Restores("Core.Visuals.ActorVisibility", "PromotePending")]
        public static void PromotePending(ref VisualModule.Component a_visualC, bool a_forceImmediate) {
            AV.s_lastVisualLoadCount = 0;
            if (AV.__f_s_pendingVisibleActors().Count == 0) return;
            using (ThreadSafeListPool<AV.ScoredActor>.Get(out var scored)) {
                foreach (int actorId in AV.__f_s_pendingVisibleActors()) scored.Add(new AV.ScoredActor { ActorId = actorId, Score = 0f });
                AV.BuildPriorityCameraContext();
                for (int i = 0; i < scored.Count; i++) {
                    var entry = scored[i];
                    entry.Score = AV.GetActorVisibilityScore(entry.ActorId);
                    scored[i] = entry;
                }
                scored.Sort(new Comparison<AV.ScoredActor>(AV.CompareScoredActor));
                int count = (a_forceImmediate || CameraGridCull.ForceVisible) ? scored.Count : Math.Min(scored.Count, 8);
                for (int i = 0; i < count; i++) {
                    int actorId = scored[i].ActorId;
                    if (VisualModule.Component.Components.TryGet(actorId, out a_visualC) && AV.IsActorInAnyVisibleCellIndex(actorId)) {
                        AV.SetActorVisible(actorId, ref a_visualC);
                        AV.__f_s_pendingVisibleActors().Remove(actorId);
                        AV.s_lastVisualLoadCount++;
                    } else {
                        AV.__f_s_pendingVisibleActors().Remove(actorId);
                        AV.__f_s_visibleSet().Remove(actorId);
                    }
                }
            }
        }

        [Restores("Core.Visuals.ActorVisibility", "SetActorVisible")]
        public static void SetActorVisible(int actorId, ref VisualModule.Component visualC) {
            var runtime = SingletonManager<RuntimeManager>.Instance;
            bool freshlyCreated = RuntimeManager.__bf_RuntimeState(runtime) == RuntimeManager.ERuntimeState.Ready
                && visualC.State == VisualModule.Component.EState.Created;
            if (visualC.State != VisualModule.Component.EState.Visible) {
                visualC.State = VisualModule.Component.EState.Visible;
                VisualModule.Component.Components.Commit(visualC, true);
            }
            if (freshlyCreated) AV.__f_s_newVisibleActors().Add(actorId);
            else AV.__f_s_visibleActors().Add(actorId);
        }

        [Restores("Core.Visuals.ActorVisibility", "SetVisible")]
        public static bool SetVisible(int a_actorId, ref VisualModule.Component a_visualC) {
            if (a_visualC.State == VisualModule.Component.EState.Visible) return false;
            a_visualC.State = VisualModule.Component.EState.Visible;
            VisualModule.Component.Components.Commit(a_visualC, true);
            return true;
        }

        [Restores("Core.Visuals.ActorVisibility", "SetHidden")]
        public static bool SetHidden(int a_actorId, ref VisualModule.Component a_visualC) {
            if (a_visualC.State == VisualModule.Component.EState.Hidden) return false;
            a_visualC.State = VisualModule.Component.EState.Hidden;
            VisualModule.Component.Components.Commit(a_visualC, true);
            return true;
        }

        // ---- load prioritisation ----

        [Restores("Core.Visuals.ActorVisibility", "CompareScoredActor")]
        public static int CompareScoredActor(AV.ScoredActor a, AV.ScoredActor b) {
            int c = a.Score.CompareTo(b.Score);
            return c != 0 ? c : a.ActorId.CompareTo(b.ActorId);
        }

        [Restores("Core.Visuals.ActorVisibility", "BuildPriorityCameraContext")]
        public static void BuildPriorityCameraContext() {
            AV.__f_s_priorityCameraContext() = default;
            var wrapper = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;
            if (wrapper == null) return;
            var camera = wrapper.m_cameraModule.Camera;
            if (camera == null) return;
            var transform = camera.transform;
            var position = transform.position;
            AV.__f_s_priorityCameraContext().Position = position;
            AV.__f_s_priorityCameraContext().Forward = transform.forward;
            if (!AV.__f_s_hasPrevPriorityCameraPosition()) {
                AV.__f_s_priorityCameraContext().Velocity = Vector3.zero;
                AV.__f_s_hasPrevPriorityCameraPosition() = true;
            } else {
                AV.__f_s_priorityCameraContext().Velocity = position - AV.__f_s_prevPriorityCameraPosition();
            }
            AV.__f_s_prevPriorityCameraPosition() = position;
            AV.__f_s_priorityCameraContext().Valid = true;
        }

        [Restores("Core.Visuals.ActorVisibility", "GetActorVisibilityScore")]
        public static float GetActorVisibilityScore(int a_actorId) {
            var type = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId);
            float band = (int)type.VisPriority * 10000f;
            var ctx = AV.__f_s_priorityCameraContext();
            if (!ctx.Valid) return band;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var posC)) return band + 9999f;
            var actorPos = WorldPos(ref PositionModule.Component.__f_m_levelPosition(ref posC));

            Vector3 toActor = actorPos - ctx.Position;
            float distance = toActor.magnitude;
            float depth = ctx.Forward.x * toActor.x + ctx.Forward.y * toActor.y + ctx.Forward.z * toActor.z;
            if (depth <= 0.01f) return band + 100000f + distance;
            float centre = (toActor - ctx.Forward * depth).magnitude / Mathf.Max(depth, 0.001f);

            Vector3 ahead = ctx.Velocity * 0.2f + ctx.Position;
            Vector3 toAhead = actorPos - ahead;
            float aheadDepth = toAhead.y * ctx.Forward.y + toAhead.x * ctx.Forward.x + toAhead.z * ctx.Forward.z;
            float lookAhead = aheadDepth > 0.01f
                ? (toAhead - ctx.Forward * aheadDepth).magnitude / Mathf.Max(aheadDepth, 0.001f)
                : 1000f;
            return distance + band + centre * 40f + lookAhead * 20f;
        }
    }
}
