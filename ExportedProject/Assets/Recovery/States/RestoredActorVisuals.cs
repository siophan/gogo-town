using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States {
    // Core.Visuals.ActorVisuals (actor visual show/hide/pool module) and its GridVisualSubModule bases.
    public static class RestoredActorVisuals {
        // ---------------- GridVisualSubModule ----------------

        static Transform EnsureRootTransform(GridVisualSubModule self) {
            if (self.m_rootTransform == null) self.m_rootTransform = new GameObject(self.RootTransformName).transform;
            return self.m_rootTransform;
        }

        [Restores("Core.Visuals.GridVisualSubModule", "get_RootTransform")]
        public static Transform GVS_get_RootTransform(GridVisualSubModule self) => EnsureRootTransform(self);

        [Restores("Core.Visuals.GridVisualSubModule", "OnLevelChangedInternal")]
        public static void GVS_OnLevelChangedInternal(GridVisualSubModule self, ELocalPlayerId a_playerId) => EnsureRootTransform(self);

        // ---------------- GridVisualSubModule<T> ----------------

        [Restores("Core.Visuals.GridVisualSubModule`1", ".ctor")]
        public static void GVST_Ctor<T>(GridVisualSubModule<T> self) where T : GridVisualSubModule._Data, new() =>
            self.m_data = new Dictionary<LevelData.Level, T>();

        [Restores("Core.Visuals.GridVisualSubModule`1", "get_Data")]
        public static Dictionary<LevelData.Level, T> GVST_get_Data<T>(GridVisualSubModule<T> self) where T : GridVisualSubModule._Data, new() =>
            self.m_data;

        [Restores("Core.Visuals.GridVisualSubModule`1", "OnGameExitInternal")]
        public static void GVST_OnGameExitInternal<T>(GridVisualSubModule<T> self) where T : GridVisualSubModule._Data, new() {
            foreach (var kv in self.m_data) {
                self.ClearData(kv.Value);
                Object.Destroy(kv.Value.Transform.gameObject);
            }
            self.m_data.Clear();
            MaintenanceSystem.Instance?.Clear();
        }

        [Restores("Core.Visuals.GridVisualSubModule`1", "IsActiveLevel")]
        public static bool GVST_IsActiveLevel<T>(GridVisualSubModule<T> self, LevelData.Level a_level) where T : GridVisualSubModule._Data, new() =>
            self.m_data.ContainsKey(a_level);

        [Restores("Core.Visuals.GridVisualSubModule`1", "TryGetActiveGrid")]
        public static bool GVST_TryGetActiveGrid<T>(GridVisualSubModule<T> self, GridManager.Grid a_grid, out T a_data) where T : GridVisualSubModule._Data, new() {
            a_data = null;
            if (a_grid == null) return false;
            return self.m_data.TryGetValue(Grid2D.__f_m_level(a_grid), out a_data);
        }

        [Restores("Core.Visuals.GridVisualSubModule`1", "TryGetActiveGrid")]
        public static bool GVST_TryGetActiveGrid2D<T>(GridVisualSubModule<T> self, Grid2D a_grid, out T a_data) where T : GridVisualSubModule._Data, new() {
            if (!(a_grid is GridManager.Grid)) throw new Exception("TryGetActiveGrid Requires GridManager.Grid, not Grid2D");
            return self.m_data.TryGetValue(Grid2D.__f_m_level(a_grid), out a_data);
        }

        [Restores("Core.Visuals.GridVisualSubModule`1", "GetOrCreateGridData")]
        public static T GVST_GetOrCreateGridData<T>(GridVisualSubModule<T> self, LevelData.Level a_level) where T : GridVisualSubModule._Data, new() {
            if (self.m_data.TryGetValue(a_level, out var data)) return data;
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return null;
            return GVST_CreateGridData(self, grid);
        }

        [Restores("Core.Visuals.GridVisualSubModule`1", "CreateGridData")]
        public static T GVST_CreateGridData<T>(GridVisualSubModule<T> self, GridManager.Grid a_grid) where T : GridVisualSubModule._Data, new() {
            var level = Grid2D.__f_m_level(a_grid);
            var go = new GameObject(level.ToString());
            go.transform.SetParent(EnsureRootTransform(self), true);
            // Inlined GridManager.GetGridUnityOffset(a_grid).
            if (!GridManager.Instance.m_worldOffsets.TryGetValue(level, out var offset))
                throw new Exception(string.Format("Unable to find world offset for {0}", a_grid));
            go.transform.position = offset;
            var data = new T { Source = a_grid, Transform = go.transform };
            self.m_data.Add(level, data);
            return data;
        }

        // ---------------- ActorVisuals: lifetime ----------------

        // m_actorPool is Dictionary<object, Queue<ActorVisual>>; Queue<> in DWC.Core's metadata points at mscorlib,
        // which does not compile from GGT.Recovery (CS7069), so the field is reached through reflection.
        static readonly System.Reflection.FieldInfo PoolField = typeof(ActorVisuals).GetField("m_actorPool",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        static System.Collections.IDictionary Pool(ActorVisuals self) => (System.Collections.IDictionary)PoolField.GetValue(self);

        [Restores("Core.Visuals.ActorVisuals", ".cctor")]
        public static void Cctor() {
            ActorVisuals.s_getVisibleRoots = new Unity.Profiling.ProfilerMarker("UpdateVisuals.CalcHierarchyRenderLists");
            ActorVisuals.s_updates = new Unity.Profiling.ProfilerMarker("UpdateVisuals.Updates");
            ActorVisuals.s_maxDepth = 10;
        }

        [Restores("Core.Visuals.ActorVisuals", ".ctor")]
        public static void Ctor(ActorVisuals self) {
            PoolField.SetValue(self, new Dictionary<object, Queue<ActorVisual>>());
            self.m_actors = new Dictionary<int, ActorVisual>();
            self.m_cachedDepths = new Dictionary<int, int>();
            self.m_dirtyDepthRoots = new HashSet<int>();
            self.m_lodVisuals = new HashSet<ActorVisual>();
            self.OnActorVisibilityChanged = new Callback<ActorVisual, bool>();
            self.m_actorVisualsHierarchyDepthSorted = new List<ActorVisual>[ActorVisuals.s_maxDepth];
        }

        [Restores("Core.Visuals.ActorVisuals/GridData", ".ctor")]
        public static void GridData_Ctor(ActorVisuals.GridData self) => self.ActiveVisuals = new Dictionary<int, ActorVisual>();

        [Restores("Core.Visuals.ActorVisuals", "get_RootTransformName")]
        public static string get_RootTransformName(ActorVisuals self) => "Actors";

        [Restores("Core.Visuals.ActorVisuals", "get_HasPendingLoads")]
        public static bool get_HasPendingLoads(ActorVisuals self) => self.m_numLoads > 0;

        [Restores("Core.Visuals.ActorVisuals", "get_IsVisualUpdateCycle")]
        public static bool get_IsVisualUpdateCycle() => ActorVisuals.s_isVisualUpdateCycle;

        [Restores("Core.Visuals.ActorVisuals", "ClearData")]
        public static void ClearData(ActorVisuals self, ActorVisuals.GridData a_data) {
            foreach (var id in new List<int>(a_data.ActiveVisuals.Keys)) Return(self, a_data.ActiveVisuals[id]);
        }

        [Restores("Core.Visuals.ActorVisuals", "OnGamePreStart")]
        public static void OnGamePreStart(ActorVisuals self, bool a_isNewGame) {
            self.IsReady = false;
            GridManager.Instance.OnActorMoved.AddListener(self.HandleOnActorMoved);
            ActorManager.Instance.OnParentChanged.AddListener(self.OnActorParentChanged);
            ActorVisibility.ForceImmediateLoadAllPlayers();
        }

        [Restores("Core.Visuals.ActorVisuals", "OnGameExitInternal")]
        public static void OnGameExitInternal(ActorVisuals self) {
            self.__base_OnGameExitInternal();
            GridManager.Instance.OnActorMoved.RemoveListener(self.HandleOnActorMoved);
            ActorManager.Instance.OnParentChanged.RemoveListener(self.OnActorParentChanged);
            var sorting = Singleton<VisualItemSorting>.Instance;
            sorting.WaitForJobsToComplete();
            VisualItemSorting.StorageCachedInfo.__f_s_quitting() = true;
            VisualItemSorting.__f_m_storages(sorting).Clear();
            self.m_cachedDepths.Clear();
            self.m_dirtyDepthRoots.Clear();
            ClearPool(self);
            OcclusionQuerySystem.ResetState();
            PFXHelper.ClearCache();
        }

        [Restores("Core.Visuals.ActorVisuals", "OnActorParentChanged")]
        public static void OnActorParentChanged(ActorVisuals self, Actor a_actor, int a_oldParent, int a_newParent) =>
            self.m_dirtyDepthRoots.Add(Actor.__f_m_id(a_actor));

        [Restores("Core.Visuals.ActorVisuals", "OnLevelChangedInternal")]
        public static void OnLevelChangedInternal(ActorVisuals self, ELocalPlayerId a_playerId) {
            self.__base_OnLevelChangedInternal(a_playerId);
            ActorVisibility.ForceImmediateLoadAllPlayers();
        }

        // ---------------- ActorVisuals: grid moves ----------------

        static LevelData.Level PositionLevel(int a_actorId) {
            var pos = PositionModule.Component.Components.Get(a_actorId);
            return LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref pos));
        }

        [Restores("Core.Visuals.ActorVisuals", "HandleOnActorMoved")]
        public static void HandleOnActorMoved(ActorVisuals self, int a_actorId, GridManager.Grid a_from, GridManager.Grid a_to) {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out var visualC)) return;
            ActorVisual visual = null;
            if (self.m_data.TryGetValue(Grid2D.__f_m_level(a_from), out var fromData)
                && fromData.ActiveVisuals.TryGetValue(a_actorId, out visual)) {
                fromData.ActiveVisuals.Remove(a_actorId);
                RemoveVisualFromDepthList(self, visual);
            }
            if (visualC.State != VisualModule.Component.EState.Visible) {
                if (visual != null) Return(self, visual);
                return;
            }
            if (visual == null) {
                Show(self, a_actorId, visualC, false);
                return;
            }
            var data = GVST_GetOrCreateGridData(self, PositionLevel(a_actorId));
            if (data == null) { Return(self, visual); return; }
            visual.transform.SetParent(data.Transform, true);
            data.ActiveVisuals.Add(a_actorId, visual);
            AddVisualToDepthList(self, visual);
            visual.SetGrid(data.Source);
        }

        [Restores("Core.Visuals.ActorVisuals", "MoveToActiveGrid")]
        public static void MoveToActiveGrid(ActorVisuals self, int a_playerId) {
            // The parameter is an actor id despite its name.
            var level = PositionLevel(a_playerId);
            ActorVisual visual = null;
            bool alreadyOnGrid = false;
            foreach (var kv in self.m_data) {
                if (kv.Key == level && kv.Value.ActiveVisuals.ContainsKey(a_playerId)) { alreadyOnGrid = true; continue; }
                if (!kv.Value.ActiveVisuals.TryGetValue(a_playerId, out var found)) continue;
                if (visual != null) throw new Exception("Two visuals?!");
                visual = found;
                kv.Value.ActiveVisuals.Remove(a_playerId);
                RemoveVisualFromDepthList(self, visual);
            }
            if (alreadyOnGrid || visual == null) return;
            var data = GVST_GetOrCreateGridData(self, level);
            if (data == null) { Return(self, visual); return; }
            visual.SetGrid(data.Source);
            visual.transform.SetParent(data.Transform, true);
            data.ActiveVisuals.Add(a_playerId, visual);
            AddVisualToDepthList(self, visual);
        }

        [Restores("Core.Visuals.ActorVisuals", "ToggleActive")]
        public static void ToggleActive(ActorVisuals self) {
            if (!self.m_disabled) {
                self.m_disabled = true;
                foreach (var kv in self.m_data) {
                    var list = kv.Value.ActiveVisuals.Values.ToList();
                    for (int i = list.Count - 1; i >= 0; i--) Return(self, list[i]);
                }
                return;
            }
            self.m_disabled = false;
            var visible = new List<int>();
            var created = new List<int>();
            var hidden = new List<int>();
            foreach (var kv in VisualModule.Component.Components.Actors) {
                if (kv.Value.State == VisualModule.Component.EState.Created) created.Add(kv.Key);
                else if (kv.Value.State == VisualModule.Component.EState.Visible) visible.Add(kv.Key);
            }
            self.OnVisualSystemTick(visible, created, hidden);
        }

        // ---------------- ActorVisuals: show / hide ----------------

        [Restores("Core.Visuals.ActorVisuals", "OnVisualSystemTick")]
        public static void OnVisualSystemTick(ActorVisuals self, List<int> a_visibleActors, List<int> a_createdVisibleActors, List<int> a_hiddenActors) {
            if (self.m_disabled) return;
            if (a_visibleActors.Count == 0 && a_createdVisibleActors.Count == 0 && a_hiddenActors.Count == 0) return;
            HideActors(self, a_hiddenActors);
            ShowActors(self, a_visibleActors);
            CreateActors(self, a_createdVisibleActors);
            self.IsReady = true;
        }

        [Restores("Core.Visuals.ActorVisuals", "ShowActors")]
        public static void ShowActors(ActorVisuals self, List<int> a_actorIds) {
            foreach (var id in a_actorIds) ShowActor(self, id, false);
        }

        [Restores("Core.Visuals.ActorVisuals", "ShowActor")]
        public static void ShowActor(ActorVisuals self, int a_actorId, bool a_isFreshlyCreated) =>
            Show(self, a_actorId, VisualModule.Component.Components.Get(a_actorId), a_isFreshlyCreated);

        [Restores("Core.Visuals.ActorVisuals", "CreateActors")]
        public static void CreateActors(ActorVisuals self, List<int> a_actorIds) {
            foreach (var id in a_actorIds) ShowActor(self, id, true);
        }

        [Restores("Core.Visuals.ActorVisuals", "HideActors")]
        public static void HideActors(ActorVisuals self, List<int> a_actorIds) {
            foreach (var id in a_actorIds) Hide(self, id);
        }

        [Restores("Core.Visuals.ActorVisuals", "OnActorDestroyed")]
        public static void OnActorDestroyed(ActorVisuals self, int a_actorId) {
            Hide(self, a_actorId);
            if (self.m_actors.Remove(a_actorId, out var visual) && visual != null && visual.gameObject != null)
                ReleaseInstance(visual.gameObject);
        }

        [Restores("Core.Visuals.ActorVisuals", "Show")]
        public static void Show(ActorVisuals self, int a_id, VisualModule.Component a_component, bool a_isFreshlyCreated) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_id, out var actor)) return;
            if (TryGetVisualForActor(self, a_id, out _)) return;
            var asset = a_component.Override;
            if (asset == null || !asset.RuntimeKeyIsValid()) return;
            var data = GVST_GetOrCreateGridData(self, PositionLevel(a_id));
            if (data == null) return;
            var type = Actor.__f_m_actorType(actor);
            ActorVisual visual;
            if (type is AgentActorType || type is PlayerActorType) {
                // Inlined GetActorVisual(int, ActorType, AssetReference).
                if (self.m_actors.TryGetValue(a_id, out visual) && visual != null) self.m_actors.Remove(a_id);
                else visual = InstantiateVisual(self, type, asset);
                visual.FromPoolType = (ActorVisual.PoolType)1;
                visual.IsPooled = false;
            } else {
                visual = GetActorVisual(self, type, asset);
            }
            data.ActiveVisuals.Add(a_id, visual);
            if (visual.transform.parent != data.Transform) visual.transform.SetParent(data.Transform, false);
            visual.gameObject.SetActive(true);
            visual.SetActorBind(data.Source, a_id, a_isFreshlyCreated);
            AddVisualToDepthList(self, visual);
            if (visual.OcclusionBoundsLocalExtents != Vector3.zero) {
                OcclusionQuerySystem.Register(a_id, visual);
                self.m_lodVisuals.Add(visual);
            }
            visual.RectifyVisual();
            self.OnActorVisibilityChanged?.Invoke(visual, true);
        }

        [Restores("Core.Visuals.ActorVisuals", "Hide")]
        public static bool Hide(ActorVisuals self, int a_id) {
            bool hidden = false;
            foreach (var data in self.m_data.Values) {
                if (!data.ActiveVisuals.TryGetValue(a_id, out var visual)) continue;
                Return(self, visual);
                hidden = true;
            }
            return hidden;
        }

        [Restores("Core.Visuals.ActorVisuals", "Return")]
        public static void Return(ActorVisuals self, ActorVisual a_visual) {
            if (a_visual.IsPooled)
                throw new Exception(string.Format("Attempting to return already pooled visual: {0} : {1}", a_visual.Id, a_visual.GetEntityId()));
            self.OnActorVisibilityChanged?.Invoke(a_visual, false);
            int id = a_visual.Id;
            if (a_visual.Grid != null && self.m_data.TryGetValue(Grid2D.__f_m_level(a_visual.Grid), out var data))
                data.ActiveVisuals.Remove(id);
            RemoveVisualFromDepthList(self, a_visual);
            OcclusionQuerySystem.Unregister(id);
            self.m_lodVisuals.Remove(a_visual);
            a_visual.ReturnVisual();
            if (a_visual.NeedsScaleReset) {
                a_visual.transform.localScale = Vector3.one;
                a_visual.NeedsScaleReset = false;
            }
            a_visual.gameObject.SetActive(false);
            if (a_visual.FromPoolType != 0) self.m_actors[id] = a_visual;
            else GetPool(self, a_visual.RuntimeKey).Enqueue(a_visual);
        }

        [Restores("Core.Visuals.ActorVisuals", "GetPool")]
        public static Queue<ActorVisual> GetPool(ActorVisuals self, string a_runtimeKey) {
            var pool = Pool(self);
            if (!pool.Contains(a_runtimeKey)) pool[a_runtimeKey] = new Queue<ActorVisual>();
            return (Queue<ActorVisual>)pool[a_runtimeKey];
        }

        [Restores("Core.Visuals.ActorVisuals", "ClearPool")]
        public static void ClearPool(ActorVisuals self) {
            var pool = Pool(self);
            foreach (Queue<ActorVisual> queue in pool.Values)
                foreach (var visual in queue)
                    if (visual != null && visual.gameObject != null) ReleaseInstance(visual.gameObject);
            pool.Clear();
            foreach (var visual in self.m_actors.Values)
                if (visual != null && visual.gameObject != null) ReleaseInstance(visual.gameObject);
            self.m_actors.Clear();
            Resources.UnloadUnusedAssets();
            GC.Collect();
        }

        // ---------------- ActorVisuals: instancing ----------------

        [Restores("Core.Visuals.ActorVisuals", "GetActorVisual")]
        public static ActorVisual GetActorVisualForActor(ActorVisuals self, int a_actorId, ActorType a_type, AssetReference a_asset) {
            if (!(self.m_actors.TryGetValue(a_actorId, out var visual) && visual != null && self.m_actors.Remove(a_actorId)))
                visual = InstantiateVisual(self, a_type, a_asset);
            visual.FromPoolType = (ActorVisual.PoolType)1;
            visual.IsPooled = false;
            return visual;
        }

        [Restores("Core.Visuals.ActorVisuals", "GetActorVisual")]
        public static ActorVisual GetActorVisual(ActorVisuals self, ActorType a_type, AssetReference a_asset) {
            var key = a_asset.RuntimeKey;
            if (key == null) return null;
            var pool = GetPool(self, key.ToString());
            ActorVisual visual;
            if (pool.Count > 0) {
                visual = pool.Dequeue();
            } else {
                self.m_numLoads++;
                visual = InstantiateVisual(self, a_type, a_asset);
                self.m_numLoads--;
            }
            visual.FromPoolType = 0;
            visual.IsPooled = false;
            return visual;
        }

        [Restores("Core.Visuals.ActorVisuals", "InstantiateVisual")]
        public static ActorVisual InstantiateVisual(ActorVisuals self, ActorType a_type, AssetReference a_asset) {
            // approx: native does a_asset.InstantiateAsync(null, false).WaitForCompletion(); the export has no
            // Addressables catalog, so the prefab is resolved through the exported-asset provider and instantiated.
            GameObject instance;
            try {
                instance = Object.Instantiate(ExportedAssets.Load<GameObject>(a_asset));
            } catch (Exception e) {
                throw new Exception(string.Format("Error loading visual {0} for {1}", a_asset, a_type), e);
            }
            var visual = instance.GetComponent<ActorVisual>();
            if (visual == null)
                throw new Exception(string.Format("ActorVisual mono component not found {0} for {1}", a_asset, a_type));
            visual.Init(self, a_type, a_asset.RuntimeKey.ToString());
            return visual;
        }

        // approx: Addressables.ReleaseInstance on an instance that was not created by Addressables only destroys it.
        static void ReleaseInstance(GameObject a_instance) => Object.Destroy(a_instance);

        // ---------------- ActorVisuals: per-frame updates ----------------

        [Restores("Core.Visuals.ActorVisuals", "DoUpdate")]
        public static void DoUpdate(ActorVisuals self, float a_deltaTime) {
            ActorVisuals.s_isVisualUpdateCycle = true;
            FluxVisuals.FluxPreUpdate();
            UpdateVisuals(self, false);
            ActorVisuals.s_isVisualUpdateCycle = false;
        }

        [Restores("Core.Visuals.ActorVisuals", "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisuals self, float a_deltaTime) {
            ActorVisuals.s_isVisualUpdateCycle = true;
            UpdateVisuals(self, true);
            ActorVisuals.s_isVisualUpdateCycle = false;
        }

        [Restores("Core.Visuals.ActorVisuals", "UpdateVisuals")]
        public static void UpdateVisuals(ActorVisuals self, bool a_lateUpdate) {
            if (!a_lateUpdate) {
                VisualLODCamera.Rebuild();
                OcclusionQuerySystem.Tick();
            }
            using (ActorVisuals.s_getVisibleRoots.Auto()) RebuildHierarchyDepthLists(self);
            if (!a_lateUpdate) ApplyOcclusionLOD(self);
            using (ActorVisuals.s_updates.Auto()) {
                Singleton<VisualItemSorting>.Instance.WaitForJobsToComplete();
                var depths = self.m_actorVisualsHierarchyDepthSorted;
                for (int d = 0; d < depths.Length; d++) {
                    var list = depths[d];
                    if (list == null) continue;
                    foreach (var visual in list) {
                        if (visual.IsOccluded) {
                            if (!a_lateUpdate) visual.SyncTransformWithMode(visual.m_transformUpdateMode);
                        } else if (a_lateUpdate) visual.DoLateUpdate();
                        else visual.DoUpdate();
                    }
                }
            }
        }

        [Restores("Core.Visuals.ActorVisuals", "ApplyOcclusionLOD")]
        public static void ApplyOcclusionLOD(ActorVisuals self) {
            bool forceVisible = GameModeData.ExpectedWorldData != null && GameModeData.ExpectedWorldData.m_isTutorial;
            foreach (var visual in self.m_lodVisuals) {
                if (visual.OverrideLOD) continue;
                bool visible;
                if (forceVisible || !visual.UsesOcclusionLOD) visible = true;
                else if (!VisualLODCamera.IsPositionInView(visual.transform.position)) visible = false;
                else visible = OcclusionQuerySystem.IsVisible(visual.Id);
                visual.IsOccluded = !visible;
                if (visual.gameObject.activeSelf == visible) continue;
                visual.gameObject.SetActive(visible);
                if (visible) visual.OnUnoccluded();
            }
        }

        // ---------------- ActorVisuals: hierarchy depth lists ----------------

        [Restores("Core.Visuals.ActorVisuals", "RebuildHierarchyDepthLists")]
        public static void RebuildHierarchyDepthLists(ActorVisuals self) {
            if (self.m_dirtyDepthRoots.Count == 0) return;
            // Native rents the scratch list from ThreadSafeListPool<int>; a local list is equivalent.
            var ids = new List<int>();
            foreach (var root in self.m_dirtyDepthRoots) {
                ids.Add(root);
                Actor.GetChildrenNested(root, ref ids);
            }
            self.m_dirtyDepthRoots.Clear();
            for (int i = 0; i < ids.Count; i++) {
                int id = ids[i];
                if (!self.m_cachedDepths.ContainsKey(id)) continue;
                if (!TryGetVisualForActor(self, id, out var visual)) { self.m_cachedDepths.Remove(id); continue; }
                RemoveVisualFromDepthList(self, visual);
                int visualId = visual.Id;
                if (!self.m_cachedDepths.TryGetValue(visualId, out var depth)) {
                    depth = GetParentDepth(self, visualId);
                    self.m_cachedDepths[visualId] = depth;
                }
                InsertAtDepth(self, visual, depth);
            }
        }

        static void InsertAtDepth(ActorVisuals self, ActorVisual a_visual, int a_depth) {
            var depths = self.m_actorVisualsHierarchyDepthSorted;
            a_depth = Math.Min(a_depth, depths.Length - 1);
            if (a_depth < 0) return;
            (depths[a_depth] ??= new List<ActorVisual>()).Add(a_visual);
        }

        [Restores("Core.Visuals.ActorVisuals", "AddVisualToDepthList")]
        public static void AddVisualToDepthList(ActorVisuals self, ActorVisual a_visual) {
            int id = a_visual.Id;
            if (!self.m_cachedDepths.TryGetValue(id, out var depth)) {
                depth = GetParentDepth(self, id);
                self.m_cachedDepths[id] = depth;
            }
            InsertAtDepth(self, a_visual, depth);
        }

        [Restores("Core.Visuals.ActorVisuals", "RemoveVisualFromDepthList")]
        public static void RemoveVisualFromDepthList(ActorVisuals self, ActorVisual a_visual) {
            int id = a_visual.Id;
            if (!self.m_cachedDepths.TryGetValue(id, out var depth)) return;
            var depths = self.m_actorVisualsHierarchyDepthSorted;
            depth = Math.Min(depth, depths.Length - 1);
            if (depth >= 0) depths[depth]?.Remove(a_visual);
            self.m_cachedDepths.Remove(id);
        }

        [Restores("Core.Visuals.ActorVisuals", "GetParentDepth")]
        public static int GetParentDepth(ActorVisuals self, int a_actorId) {
            int depth = -1;
            var actors = ActorManager.Instance.m_actors;
            for (int id = a_actorId; id > 0;) {
                if (!actors.TryGetValue(id, out var actor)) break;
                depth++;
                id = Actor.__f_m_parentId(actor);
            }
            return depth;
        }

        // ---------------- ActorVisuals: lookup ----------------

        [Restores("Core.Visuals.ActorVisuals", "TryGetVisual")]
        public static bool TryGetVisual(int a_actorId, out ActorVisual a_visual) {
            a_visual = null;
            var manager = VisualManager.Instance;
            if (manager == null || !manager.TryGetModule<ActorVisuals>(out var visuals)) return false;
            return TryGetVisualForActor(visuals, a_actorId, out a_visual);
        }

        [Restores("Core.Visuals.ActorVisuals", "TryGetVisualForActor")]
        public static bool TryGetVisualForActor(ActorVisuals self, int a_actorId, out ActorVisual a_visual) {
            foreach (var data in self.m_data.Values)
                if (data.ActiveVisuals.TryGetValue(a_actorId, out a_visual)) return true;
            a_visual = null;
            return false;
        }

        [Restores("Core.Visuals.ActorVisuals", "TryGetVisualForActor")]
        public static bool TryGetVisualForActorWithData(ActorVisuals self, int a_actorId, out ActorVisual a_visual, out ActorVisuals.GridData a_data) {
            foreach (var data in self.m_data.Values) {
                if (!data.ActiveVisuals.TryGetValue(a_actorId, out a_visual)) continue;
                a_data = data;
                return true;
            }
            a_visual = null;
            a_data = null;
            return false;
        }

        [Restores("Core.Visuals.ActorVisuals", "RebuildVisual")]
        public static void RebuildVisual(ActorVisual a_visual) {
            var manager = VisualManager.Instance;
            if (manager == null || !manager.TryGetModule<ActorVisuals>(out var visuals)) return;
            int id = a_visual.Id;
            if (!Hide(visuals, id)) return;
            Show(visuals, id, VisualModule.Component.Components.Get(id), false);
        }
    }
}
