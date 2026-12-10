using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.GFX;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Player;
using Core.Visuals;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GGT.Recovery.States {
    // Player camera layer: CameraManager (creates/sorts/lays out per-player cameras and ticks them in
    // LateUpdate), PlayerCamera (camera module on each local player wrapper), CameraGridCull (frustum ->
    // visible grid cells, quad-tree job) and PlayerCameraSolver (solver stack + blend).
    public static partial class RestoredCamera {
        // ================= CameraManager =================
        [Restores("Core.Cameras.CameraManager", ".cctor")]
        public static void CameraManager_Cctor() {
            CameraManager.SIZE_FULL = new Vector2(1f, 1f);
            CameraManager.SIZE_PORTRAIT = new Vector2(0.5f, 1f);
            CameraManager.SIZE_SMALL = new Vector2(0.5f, 0.5f);
            CameraManager.TL = new Vector2(0f, 0f);
            CameraManager.TR = new Vector2(0.5f, 0f);
            CameraManager.BL = new Vector2(0f, 0.5f);
            CameraManager.BR = new Vector2(0.5f, 0.5f);
        }

        [Restores("Core.Cameras.CameraManager", ".ctor")]
        public static void CameraManager_Ctor(CameraManager self) {
            self.m_cachedCameras = new List<Camera>();
            self.OnActiveCameraMove = new Core.Utils.Callback();
        }

        [Restores("Core.Cameras.CameraManager", "InitInternal")]
        public static void CameraManager_InitInternal(CameraManager self) {
            self.__base_InitInternal();
            var players = PlayerManager.Instance;
            players.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.HandleOnLocalPlayerChanged));
            players.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.HandleOnLocalPlayerChanged));
        }

        [Restores("Core.Cameras.CameraManager", "AddModulesInternal")]
        public static void CameraManager_AddModulesInternal(CameraManager self) {
            if (!self.TryGetModule<CameraSolverManager>(out self.m_solverManager))
                throw new Exception("Camera Manager is missing CameraSolverManager");
        }

        [Restores("Core.Cameras.CameraManager", "PostInitInternal")]
        public static void CameraManager_PostInitInternal(CameraManager self) {
            var players = PlayerManager.Instance;
            foreach (var wrapper in players.ActiveLocalActors) wrapper.m_cameraModule.Solver.SetDefault();
            CameraManager.__bf_PrimaryCamera(self) = PlayerManager.__bf_LocalPrimaryPlayerWrapper(players).m_cameraModule;
            GridManager.Instance.OnLevelChanged.AddListener(new Action<ELocalPlayerId, LevelData.Level>(self.OnLevelChanged));
        }

        [Restores("Core.Cameras.CameraManager", "OnGameExitInternal")]
        public static void CameraManager_OnGameExitInternal(CameraManager self) { }

        [Restores("Core.Cameras.CameraManager", "get_Solvers")]
        public static CameraSolverManager CameraManager_get_Solvers(CameraManager self) => self.m_solverManager;

        [Restores("Core.Cameras.CameraManager", "get_PrimaryCamera")]
        public static PlayerCamera CameraManager_get_PrimaryCamera(CameraManager self) => CameraManager.__bf_PrimaryCamera(self);

        [Restores("Core.Cameras.CameraManager", "set_PrimaryCamera")]
        public static void CameraManager_set_PrimaryCamera(CameraManager self, PlayerCamera value) => CameraManager.__bf_PrimaryCamera(self) = value;

        [Restores("Core.Cameras.CameraManager", "get_MasterCameraPrefab")]
        public static GameObject CameraManager_get_MasterCameraPrefab(CameraManager self) => self.m_masterCameraPrefab;

        [Restores("Core.Cameras.CameraManager", "HandleOnLocalPlayerChanged")]
        public static void CameraManager_HandleOnLocalPlayerChanged(CameraManager self, ELocalPlayerId a_obj) => self.LayoutCameras();

        [Restores("Core.Cameras.CameraManager", "CreateCamera")]
        public static Camera CameraManager_CreateCamera(CameraManager self, ELocalPlayerId a_localPlayerId) {
            Camera camera;
            if (self.m_cachedCameras.Count <= 0) {
                var go = UnityEngine.Object.Instantiate(CameraManager.Instance.m_masterCameraPrefab);
                camera = go.GetComponent<Camera>();
            } else {
                camera = self.m_cachedCameras[0];
                self.m_cachedCameras.RemoveAt(0);
                camera.gameObject.SetActive(true);
            }
            camera.gameObject.name = string.Format("GameCamera_P{0}", a_localPlayerId);
            camera.depth = (4 - (int)a_localPlayerId) * 10f + 10f;
            return camera;
        }

        [Restores("Core.Cameras.CameraManager", "ReturnCamera")]
        public static void CameraManager_ReturnCamera(CameraManager self, Camera a_camera) {
            self.m_cachedCameras.Add(a_camera);
            a_camera.gameObject.SetActive(false);
        }

        [Restores("Core.Cameras.CameraManager", "RefreshCameraSort")]
        public static void CameraManager_RefreshCameraSort(CameraManager self, Dictionary<Camera, PlayerCamera> a_PlayerCameraLookup) {
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            foreach (var pair in a_PlayerCameraLookup) {
                float depth = pair.Key.depth;
                if (min > depth) { self.m_firstDrawnCamera = pair.Value; min = pair.Key.depth; }
                if (pair.Key.depth > max) { self.m_lastDrawnCamera = pair.Value; max = pair.Key.depth; }
            }
        }

        [Restores("Core.Cameras.CameraManager", "UpdateAAMode")]
        public static void CameraManager_UpdateAAMode(CameraManager self) {
            var players = PlayerManager.Instance;
            foreach (var id in players.LocalPlayerIds)
                if (players.m_localPlayers.TryGetValue(id, out var wrapper) && wrapper.m_cameraModule != null)
                    self.UpdateAAMode(wrapper.m_cameraModule.Camera);
        }

        [Restores("Core.Cameras.CameraManager", "UpdateAAMode")]
        public static void CameraManager_UpdateAAMode(CameraManager self, Camera a_specificCam) {
            int mode = GameOptions.Options.GetOption((EOptionsKeys)15, 3);
            bool enabled = mode == 1 || mode == 2 || mode == 3;
            if (a_specificCam == null) return;
            var data = a_specificCam.GetComponentInChildren<TAACameraData>(true);
            if (data == null) return;
            data.SetAAEnabled(enabled);
        }

        [Restores("Core.Cameras.CameraManager", "IsFirstDrawnCamera")]
        public static bool CameraManager_IsFirstDrawnCamera(CameraManager self, PlayerCamera a_playerCamera) => a_playerCamera == self.m_firstDrawnCamera;

        [Restores("Core.Cameras.CameraManager", "IsFinalDrawnCamera")]
        public static bool CameraManager_IsFinalDrawnCamera(CameraManager self, PlayerCamera a_playerCamera) => a_playerCamera == self.m_lastDrawnCamera;

        [Restores("Core.Cameras.CameraManager", "TryGetCamera")]
        public static bool CameraManager_TryGetCamera(CameraManager self, ELocalPlayerId a_id, out PlayerCamera a_camera) {
            a_camera = null;
            var players = PlayerManager.Instance;
            if (players.LocalPlayerIds.Count == 0 || !players.LocalPlayerIds.Contains(a_id)) return false;
            if (!players.m_localPlayers.TryGetValue(a_id, out var wrapper)) return false;
            if (PlayerWrapperBase.__bf_ActorId(wrapper) == -1) return false;
            a_camera = wrapper.m_cameraModule;
            return true;
        }

        [Restores("Core.Cameras.CameraManager", "LayoutCameras")]
        public static void CameraManager_LayoutCameras(CameraManager self) {
            foreach (var id in PlayerManager.Instance.LocalPlayerIds)
                if (self.TryGetCamera(id, out var camera)) camera.SetLayout(self.GetRectForPlayer(id));
        }

        [Restores("Core.Cameras.CameraManager", "get_POS_2")]
        public static Vector2[] CameraManager_get_POS_2(CameraManager self) => new[] { CameraManager.TL, CameraManager.TR };

        [Restores("Core.Cameras.CameraManager", "get_SIZE_2")]
        public static Vector2[] CameraManager_get_SIZE_2(CameraManager self) => new[] { CameraManager.SIZE_PORTRAIT, CameraManager.SIZE_PORTRAIT };

        [Restores("Core.Cameras.CameraManager", "get_POS_4")]
        public static Vector2[] CameraManager_get_POS_4(CameraManager self) => new[] { CameraManager.BL, CameraManager.BR, CameraManager.TL, CameraManager.TR };

        [Restores("Core.Cameras.CameraManager", "get_SIZE_4")]
        public static Vector2[] CameraManager_get_SIZE_4(CameraManager self) =>
            new[] { CameraManager.SIZE_SMALL, CameraManager.SIZE_SMALL, CameraManager.SIZE_SMALL, CameraManager.SIZE_SMALL };

        [Restores("Core.Cameras.CameraManager", "GetRectForPlayer")]
        public static Rect CameraManager_GetRectForPlayer(CameraManager self, ELocalPlayerId a_playerId) {
            var ids = PlayerManager.Instance.LocalPlayerIds;
            return self.GetRectForIndex(ids.IndexOf(a_playerId), ids.Count);
        }

        [Restores("Core.Cameras.CameraManager", "GetRectForIndex")]
        public static Rect CameraManager_GetRectForIndex(CameraManager self, int a_index, int a_count) {
            Vector2[] pos, size;
            switch (a_count) {
                case 1: return new Rect(CameraManager.TL, CameraManager.SIZE_FULL);
                case 2: pos = self.POS_2; size = self.SIZE_2; break;
                case 3:
                case 4: pos = self.POS_4; size = self.SIZE_4; break;
                default: throw new ArgumentOutOfRangeException();
            }
            return new Rect(pos[a_index], size[a_index]);
        }

        [Restores("Core.Cameras.CameraManager", "OnLevelChanged")]
        public static void CameraManager_OnLevelChanged(CameraManager self, ELocalPlayerId a_playerId, LevelData.Level a_obj) {
            if (PlayerManager.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper))
                wrapper.m_cameraModule.OnLevelChanged(a_obj);
        }

        [Restores("Core.Cameras.CameraManager", "DoLateUpdate")]
        public static void CameraManager_DoLateUpdate(CameraManager self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            var players = PlayerManager.Instance;
            foreach (var wrapper in players.ActiveLocalActors) wrapper.m_cameraModule.UpdateCamera(a_deltaTime, false);
            JobHandle.ScheduleBatchedJobs();
            LXManager.Instance.ResetAllLXGridCullOp();
            foreach (var wrapper in players.ActiveLocalActors) {
                var camera = wrapper.m_cameraModule;
                PlayerCamera.__f_m_cameraGridCull(camera).CompleteJob();
                PlayerCamera.__f_m_LXGridCull(camera).CompleteJob();
                LXManager.Instance.BeginUpdateGridData(camera);
            }
            self.OnActiveCameraMove?.Invoke();
        }

        [Restores("Core.Cameras.CameraManager", "PositionVisible")]
        public static bool CameraManager_PositionVisible(CameraManager self, PositionModule.Component.LevelPosition a_position) {
            var grid = GridManager.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref a_position).LevelIndex];
            if (grid == null) return false;
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref a_position) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref a_position)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref a_position);
            if (!grid.TryGetCellAtCoord(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z), out GridCell cell)) return false;
            return self.GridIndexVisible(GridCell.__bf_Index(ref cell));
        }

        [Restores("Core.Cameras.CameraManager", "PositionVisible")]
        public static bool CameraManager_PositionVisible(CameraManager self, GridManager.Grid a_grid, Vector3 a_gridPosition) {
            if (a_grid == null) return false;
            if (!a_grid.TryGetCellAtCoord(Mathf.FloorToInt(a_gridPosition.x), Mathf.FloorToInt(a_gridPosition.z), out GridCell cell)) return false;
            return self.GridIndexVisible(GridCell.__bf_Index(ref cell));
        }

        [Restores("Core.Cameras.CameraManager", "GridIndexVisible")]
        public static bool CameraManager_GridIndexVisible(CameraManager self, ELocalPlayerId a_playerID, int a_gridIndex) {
            if (!PlayerManager.Instance.m_localPlayers.TryGetValue(a_playerID, out var wrapper)) return false;
            return wrapper.m_cameraModule.GridIndexVisible(a_gridIndex);
        }

        [Restores("Core.Cameras.CameraManager", "GridIndexVisible")]
        public static bool CameraManager_GridIndexVisible(CameraManager self, int a_gridIndex) {
            var players = PlayerManager.Instance;
            foreach (var id in players.LocalPlayerIds)
                if (players.m_localPlayers[id].m_cameraModule.GridIndexVisible(a_gridIndex)) return true;
            return false;
        }

        [Restores("Core.Cameras.CameraManager", "EaseOrCut")]
        public static CameraTransition CameraManager_EaseOrCut(Quaternion a_cameraARotation, Quaternion a_cameraBRotation) =>
            Mathf.Abs(Mathf.DeltaAngle(a_cameraARotation.eulerAngles.y, a_cameraBRotation.eulerAngles.y)) > 90f
                ? CameraTransition.Cut : CameraTransition.EaseInOut_1;

        [Restores("Core.Cameras.CameraManager", "IsYawDifferenceOverThreshold")]
        public static bool CameraManager_IsYawDifferenceOverThreshold(Quaternion a_cameraARotation, Quaternion a_cameraBRotation, float a_thresholdDegrees) =>
            Mathf.Abs(Mathf.DeltaAngle(a_cameraARotation.eulerAngles.y, a_cameraBRotation.eulerAngles.y)) > a_thresholdDegrees;

        [Restores("Core.Cameras.CameraManager", "OrientInputToCameraDirection")]
        public static Vector2 CameraManager_OrientInputToCameraDirection(CameraManager self, ELocalPlayerId a_playerId, Vector2 a_moveVal) {
            if (!self.TryGetCamera(a_playerId, out var camera)) return a_moveVal;
            return camera.OrientInputToCameraDirection(a_moveVal);
        }

        [Restores("Core.Cameras.CameraManager", "TryGetSolver")]
        public static bool CameraManager_TryGetSolver(CameraManager self, ELocalPlayerId a_playerId, out PlayerCameraSolver a_solver) {
            if (self.TryGetCamera(a_playerId, out var camera)) { a_solver = camera.Solver; return true; }
            throw new Exception(string.Format("Unable to find camera for {0}", a_playerId));
        }

        // ================= PlayerCamera =================
        [Restores("Core.Cameras.PlayerCamera", ".cctor")]
        public static void PlayerCamera_Cctor() {
            PlayerCamera.__f_m_PlayerCameraLookup() = new Dictionary<Camera, PlayerCamera>();
            // static readonly and not publicized: set through reflection.
            typeof(PlayerCamera).GetField("s_buildCameraID", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, "BUILD");
            PlayerCamera.__f_s_removedStartupCamera() = false;
            PlayerCamera.__f_s_lxCustomPadding() = new float[] { 5f, 5f, 3.5f, 1f, 1f, 2f };
            PlayerCamera.__f_s_lxProfileId() = "LX GridCull CPU";
        }

        [Restores("Core.Cameras.PlayerCamera", "get_GetPlayerCameraLookupDict")]
        public static Dictionary<Camera, PlayerCamera> PlayerCamera_get_GetPlayerCameraLookupDict() => PlayerCamera.__f_m_PlayerCameraLookup();

        [Restores("Core.Cameras.PlayerCamera", "TryGetPlayerCamera")]
        public static bool PlayerCamera_TryGetPlayerCamera(Camera a_camera, out PlayerCamera a_playerCameraOut) =>
            PlayerCamera.__f_m_PlayerCameraLookup().TryGetValue(a_camera, out a_playerCameraOut);

        [Restores("Core.Cameras.PlayerCamera", "IsBuildCamera")]
        public static bool PlayerCamera_IsBuildCamera(PlayerCamera self) {
            var grid = GridManager.Instance[PlayerWrapper_Local.__bf_LocalId(self.LocalSource)];
            var levelSO = SingletonManager<Core.Assets.AssetManager>.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid).LevelIndex, null);
            string id = PlayerCamera.s_buildCameraID;
            if (levelSO.TryGetCustomCamera(out var custom)) id = custom;
            var active = PlayerCameraSolver.__bf_ActiveSolver(self.Solver);
            return active != null && CameraSolver.__bf_Id(active) == id;
        }

        [Restores("Core.Cameras.PlayerCamera", "get_CameraGridCull")]
        public static CameraGridCull PlayerCamera_get_CameraGridCull(PlayerCamera self) => PlayerCamera.__f_m_cameraGridCull(self);

        [Restores("Core.Cameras.PlayerCamera", "get_LXGridCull")]
        public static CameraGridCull PlayerCamera_get_LXGridCull(PlayerCamera self) => PlayerCamera.__f_m_LXGridCull(self);

        [Restores("Core.Cameras.PlayerCamera", "SetPlacementPosition")]
        public static void PlayerCamera_SetPlacementPosition(PlayerCamera self, Vector3 a_set) => PlayerCamera.__f_m_placementPosition(self) = a_set;

        [Restores("Core.Cameras.PlayerCamera", "get_PlacementPosition")]
        public static Vector3 PlayerCamera_get_PlacementPosition(PlayerCamera self) => PlayerCamera.__f_m_placementPosition(self);

        [Restores("Core.Cameras.PlayerCamera", "get_GridSpaceFrustumPlanes")]
        public static Plane[] PlayerCamera_get_GridSpaceFrustumPlanes(PlayerCamera self) => PlayerCamera.__f_m_gridSpaceFrustumPlanes(self);

        [Restores("Core.Cameras.PlayerCamera", "get_ViewingCameraPosition")]
        public static Vector3 PlayerCamera_get_ViewingCameraPosition(PlayerCamera self) => PlayerCameraSolver.__bf_Position(self.Solver);

        [Restores("Core.Cameras.PlayerCamera", "get_ViewingCameraTargetPosition")]
        public static Vector3 PlayerCamera_get_ViewingCameraTargetPosition(PlayerCamera self) => PlayerCamera.__bf_ViewingCameraTargetPosition(self);

        [Restores("Core.Cameras.PlayerCamera", "set_ViewingCameraTargetPosition")]
        public static void PlayerCamera_set_ViewingCameraTargetPosition(PlayerCamera self, Vector3 value) => PlayerCamera.__bf_ViewingCameraTargetPosition(self) = value;

        [Restores("Core.Cameras.PlayerCamera", "get_ViewingCameraForward")]
        public static Vector3 PlayerCamera_get_ViewingCameraForward(PlayerCamera self) => PlayerCamera.__bf_ViewingCameraForward(self);

        [Restores("Core.Cameras.PlayerCamera", "set_ViewingCameraForward")]
        public static void PlayerCamera_set_ViewingCameraForward(PlayerCamera self, Vector3 value) => PlayerCamera.__bf_ViewingCameraForward(self) = value;

        [Restores("Core.Cameras.PlayerCamera", "get_ViewingCameraRotation")]
        public static Quaternion PlayerCamera_get_ViewingCameraRotation(PlayerCamera self) => PlayerCameraSolver.__bf_Rotation(self.Solver);

        [Restores("Core.Cameras.PlayerCamera", "get_SharedRenderParams")]
        public static SharedRenderParamsSO PlayerCamera_get_SharedRenderParams(PlayerCamera self) => PlayerCamera.__f_m_sharedRenderParamsInstance(self);

        [Restores("Core.Cameras.PlayerCamera", "IsFirstDrawnCamera")]
        public static bool PlayerCamera_IsFirstDrawnCamera(PlayerCamera self) => self == CameraManager.Instance.m_firstDrawnCamera;

        [Restores("Core.Cameras.PlayerCamera", "IsFinalDrawnCamera")]
        public static bool PlayerCamera_IsFinalDrawnCamera(PlayerCamera self) => self == CameraManager.Instance.m_lastDrawnCamera;

        [Restores("Core.Cameras.PlayerCamera", "FindInAllScenes")]
        public static GameObject PlayerCamera_FindInAllScenes(string tag) {
            for (int s = 0; s < SceneManager.sceneCount; s++) {
                foreach (var root in SceneManager.GetSceneAt(s).GetRootGameObjects()) {
                    if (root.CompareTag(tag)) return root;
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.gameObject.CompareTag(tag)) return t.gameObject;
                }
            }
            return null;
        }

        [Restores("Core.Cameras.PlayerCamera", "OnCreated")]
        public static void PlayerCamera_OnCreated(PlayerCamera self) {
            var localId = PlayerWrapper_Local.__bf_LocalId(self.LocalSource);
            self.Camera = CameraManager.Instance.CreateCamera(localId);
            self.Camera.opaqueSortMode = OpaqueSortMode.NoDistanceSort;
            self.Solver = new PlayerCameraSolver(self);
            self.RenderBind = self.Camera.GetComponent<CameraRenderBind>();
            var bind = self.RenderBind;
            bind.ClearListeners();
            bind.m_cachedPlayerCamera = self;
            RenderPipelineManager.beginCameraRendering += bind.BeginRendering;
            RenderPipelineManager.endCameraRendering += bind.EndRendering;
            PlayerCamera.__f_m_PlayerCameraLookup().Add(self.Camera, self);
            self.InitFrustum();
            ref var shared = ref PlayerCamera.__f_m_sharedRenderParamsInstance(self);
            if (shared == null) {
                var inst = UnityEngine.Object.Instantiate(RenderManager.Instance.m_sharedRenderParamsBase);
                inst.m_playerID = PlayerWrapper_Local.__bf_LocalId(self.LocalSource);
                shared = inst;
            }
            CameraManager.Instance.RefreshCameraSort(PlayerCamera.__f_m_PlayerCameraLookup());
            GFXManager.Instance.EnsureRenderPipeline(self.Camera);
            CameraManager.Instance.UpdateAAMode(self.Camera);
            if (!PlayerCamera.__f_s_removedStartupCamera()) {
                PlayerCamera.__f_s_removedStartupCamera() = true;
                var startup = PlayerCamera.FindInAllScenes("StartupCamera");
                if (startup != null) UnityEngine.Object.Destroy(startup);
            }
            if ((int)RuntimeManager.__bf_RuntimeState(RuntimeManager.Instance) == 2) self.OnGamePreStart();
        }

        [Restores("Core.Cameras.PlayerCamera", "OnDisposed")]
        public static void PlayerCamera_OnDisposed(PlayerCamera self, bool a_isQuitting) {
            PlayerCamera.__f_m_PlayerCameraLookup().Remove(self.Camera);
            var bind = self.RenderBind;
            bind.m_cachedPlayerCamera = null;
            bind.ClearListeners();
            UnityEngine.Object.Destroy(PlayerCamera.__f_m_sharedRenderParamsInstance(self));
            PlayerCamera.__f_m_sharedRenderParamsInstance(self) = null;
            PlayerCamera.__f_m_cameraGridCull(self).Dispose();
            PlayerCamera.__f_m_LXGridCull(self).Dispose();
            var manager = CameraManager.Instance;
            manager.m_cachedCameras.Add(self.Camera);
            self.Camera.gameObject.SetActive(false);
            CameraManager.Instance.RefreshCameraSort(PlayerCamera.__f_m_PlayerCameraLookup());
        }

        [Restores("Core.Cameras.PlayerCamera", "OnCleanInternal")]
        public static void PlayerCamera_OnCleanInternal(PlayerCamera self) {
            self.Solver.PopAll();
            PlayerCamera.__f_m_cameraGridCull(self).Dispose();
            PlayerCamera.__f_m_LXGridCull(self).Dispose();
            self.InitFrustum();
            var t = self.Camera.transform;
            t.position = Vector3.zero;
            t.rotation = Quaternion.identity;
        }

        [Restores("Core.Cameras.PlayerCamera", "OnGameReady")]
        public static void PlayerCamera_OnGameReady(PlayerCamera self) => self.OnGamePreStart();

        [Restores("Core.Cameras.PlayerCamera", "OnGamePreStart")]
        public static void PlayerCamera_OnGamePreStart(PlayerCamera self) => SolverGamePreStart(self.Solver);

        // PlayerCamera.OnGamePreStart inlines PlayerCameraSolver.OnGamePreStart.
        static void SolverGamePreStart(PlayerCameraSolver solver) {
            var wrapper = PlayerWrapperModule.__bf_Source(PlayerCameraSolver.__bf_Source(solver));
            int actorId = PlayerWrapperBase.__bf_ActorId(wrapper);
            if (actorId == -1) return;
            var player = PlayerCameraSolver.__f_m_playerSolver(solver);
            var follow = player as IActorFollowCamera;
            if (follow != null && PlayerCameraSolver.__bf_ActiveSolver(solver) == player) follow.SetEntityTarget(actorId, true);
            if (PlayerCameraSolver.__bf_ActiveSolver(solver) == player) return;
            solver.PushSolver(player);
            if (follow != null) follow.SetEntityTarget(actorId, true);
        }

        [Restores("Core.Cameras.PlayerCamera", "OnPlayerIdSet")]
        public static void PlayerCamera_OnPlayerIdSet(PlayerCamera self) {
            var runtime = RuntimeManager.Instance;
            if (runtime != null && (int)RuntimeManager.__bf_RuntimeState(runtime) == 2) self.OnGamePreStart();
        }

        [Restores("Core.Cameras.PlayerCamera", "InitFrustum")]
        public static void PlayerCamera_InitFrustum(PlayerCamera self) {
            PlayerCamera.__f_m_unitySpaceFrustumPlanes(self) = new Plane[6];
            PlayerCamera.__f_m_gridSpaceFrustumPlanes(self) = new Plane[6];
            PlayerCamera.__f_m_cameraGridCull(self) = new CameraGridCull(CameraGridCull.__f_s_defaultPadding());
            PlayerCamera.__f_m_LXGridCull(self) = new CameraGridCull(PlayerCamera.__f_s_lxCustomPadding());
        }

        [Restores("Core.Cameras.PlayerCamera", "SetLayout")]
        public static void PlayerCamera_SetLayout(PlayerCamera self, Rect a_rect) => self.Camera.rect = a_rect;

        [Restores("Core.Cameras.PlayerCamera", "UpdateCamera")]
        public static void PlayerCamera_UpdateCamera(PlayerCamera self, float a_deltaTime, bool a_ignoreLevelChange) {
            if (PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self)) == -1) return;
            var solver = self.Solver;
            solver.ManualTick(a_deltaTime, a_ignoreLevelChange);
            var camera = self.Camera;
            var t = camera.transform;
            t.position = PlayerCameraSolver.__bf_Position(solver);
            t.rotation = PlayerCameraSolver.__bf_Rotation(solver);
            camera.fieldOfView = PlayerCameraSolver.__bf_FOV(solver);
            var active = PlayerCameraSolver.__bf_ActiveSolver(solver);
            if (active != null) active.PostCameraUpdate(a_deltaTime, camera, t);
            self.CacheOutputs();
        }

        [Restores("Core.Cameras.PlayerCamera", "OnLevelChanged")]
        public static void PlayerCamera_OnLevelChanged(PlayerCamera self, LevelData.Level a_level) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self.Solver);
            if (active == null) return;
            PlayerCamera.__f_m_requiresLXVisUpdate(self) = true;
            active.OnLevelChanged(a_level);
            self.UpdateCamera(0f, true);
            JobHandle.ScheduleBatchedJobs();
            self.CompleteGridCullJob();
        }

        static Vector3 FlatNormalized(Vector3 v) {
            v.y = 0f;
            float mag = v.magnitude;
            return mag > 1E-05f ? v / mag : Vector3.zero;
        }

        [Restores("Core.Cameras.PlayerCamera", "CacheOutputs")]
        public static void PlayerCamera_CacheOutputs(PlayerCamera self) {
            var solver = self.Solver;
            var rotation = PlayerCameraSolver.__bf_Rotation(solver);
            PlayerCamera.__bf_ViewingCameraForward(self) = rotation * Vector3.forward;
            var active = PlayerCameraSolver.__bf_ActiveSolver(solver);
            Vector3 target;
            if (active is LookAtCameraSolver lookAt) target = lookAt.GetTargetPosition();
            else if (active is OrbitCameraPreferences.Solver orbit) target = OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(orbit);
            else target = PlayerCameraSolver.__bf_Position(solver) + PlayerCameraSolver.__bf_Rotation(solver) * Vector3.forward * 10f;
            PlayerCamera.__bf_ViewingCameraTargetPosition(self) = target;
            var t = self.Camera.transform;
            PlayerCamera.__f_m_flatCameraForward(self) = FlatNormalized(t.forward);
            PlayerCamera.__f_m_flatCameraRight(self) = FlatNormalized(t.right);
            self.UpdateFrustum();
        }

        [Restores("Core.Cameras.PlayerCamera", "UpdateFrustum")]
        public static void PlayerCamera_UpdateFrustum(PlayerCamera self) {
            var unityPlanes = PlayerCamera.__f_m_unitySpaceFrustumPlanes(self);
            GeometryUtility.CalculateFrustumPlanes(self.Camera, unityPlanes);
            var grids = GridManager.Instance;
            var grid = grids.GetActiveGrid(PlayerWrapper_Local.__bf_LocalId(self.LocalSource));
            if (grid == null) return;
            var level = Grid2D.__f_m_level(grid);
            if (!grids.m_worldOffsets.TryGetValue(level, out var offset))
                throw new Exception(string.Format("Unable to find world offset for {0}", grid));
            var gridPlanes = PlayerCamera.__f_m_gridSpaceFrustumPlanes(self);
            for (int i = 0; i < gridPlanes.Length; i++) {
                var plane = unityPlanes[i];
                plane.distance += Vector3.Dot(plane.normal, offset);
                gridPlanes[i] = plane;
            }
            int actorId = PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self));
            var cull = PlayerCamera.__f_m_cameraGridCull(self);
            CameraGridCull.__bf_PlayerId(cull) = actorId;
            cull.UpdateVisibleCells(self);
            if (!PlayerCamera.__f_m_requiresLXVisUpdate(self)
                && GFXManager.Instance.m_gfxSyncTimer.EnsureIndex(LXDrawUpdateHzRange()) != 0) return;
            PlayerCamera.__f_m_requiresLXVisUpdate(self) = false;
            var lx = PlayerCamera.__f_m_LXGridCull(self);
            CameraGridCull.__bf_PlayerId(lx) = PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self));
            lx.UpdateVisibleCells(self);
        }

        // LXDraw derives from a URP ScriptableRendererFeature, and GGT.Recovery does not reference URP, so its
        // private static s_updateHzRange is read through reflection.
        static System.Reflection.FieldInfo s_lxHzField;
        static int LXDrawUpdateHzRange() {
            if (s_lxHzField == null)
                s_lxHzField = typeof(PlayerCamera).Assembly.GetType("LXDraw").GetField("s_updateHzRange",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            return (int)s_lxHzField.GetValue(null);
        }

        // Native static initialiser values; without them s_updateHzRange is 0 and the sync timer divides by zero.
        [Restores("LXDraw", ".cctor")]
        public static void LXDraw_Cctor() {
            var type = typeof(PlayerCamera).Assembly.GetType("LXDraw");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            type.GetField("s_updateHzRange", flags).SetValue(null, 6);
            type.GetField("s_updateIDXClear", flags).SetValue(null, 0);
            type.GetField("s_updateIDXScatter", flags).SetValue(null, 2);
            type.GetField("s_updateIDXInject", flags).SetValue(null, 4);
            type.GetField("s_updateHzPropogateOffset", flags).SetValue(null, 1);
            type.GetField("s_updateHzPropogate", flags).SetValue(null, 2);
        }

        [Restores("Core.Cameras.PlayerCamera", "CompleteGridCullJob")]
        public static void PlayerCamera_CompleteGridCullJob(PlayerCamera self) {
            PlayerCamera.__f_m_cameraGridCull(self).CompleteJob();
            PlayerCamera.__f_m_LXGridCull(self).CompleteJob();
            LXManager.Instance.BeginUpdateGridData(self);
        }

        [Restores("Core.Cameras.PlayerCamera", "IsActorVisibleToPlayer")]
        public static bool PlayerCamera_IsActorVisibleToPlayer(ELocalPlayerId a_playerId, int a_messagePlayer) {
            if (!PlayerManager.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return false;
            if (!PositionModule.Component.Components.TryGet(a_messagePlayer, out PositionModule.Component position)) return false;
            if (!GridHelper.GetClosestIndexAtLevelPosition(PositionModule.Component.__f_m_levelPosition(ref position), out int index)) return false;
            return wrapper.m_cameraModule.GridIndexVisible(index);
        }

        [Restores("Core.Cameras.PlayerCamera", "GridIndexVisible")]
        public static bool PlayerCamera_GridIndexVisible(PlayerCamera self, int a_gridIndex) =>
            CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(self)).ContainsKey(a_gridIndex);

        [Restores("Core.Cameras.PlayerCamera", "GatherVisibleGridCells")]
        public static NativeParallelHashMap<int, int> PlayerCamera_GatherVisibleGridCells(PlayerCamera self) =>
            CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(self));

        [Restores("Core.Cameras.PlayerCamera", "GatherVisibleLXGridCells")]
        public static NativeParallelHashMap<int, int> PlayerCamera_GatherVisibleLXGridCells(PlayerCamera self) =>
            CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_LXGridCull(self));

        [Restores("Core.Cameras.PlayerCamera", "OrientInputToCameraDirection")]
        public static Vector2 PlayerCamera_OrientInputToCameraDirection(PlayerCamera self, Vector2 a_input) {
            var fwd = PlayerCamera.__f_m_flatCameraForward(self);
            var right = PlayerCamera.__f_m_flatCameraRight(self);
            return new Vector2(a_input.x * right.x + a_input.y * fwd.x, a_input.x * right.z + a_input.y * fwd.z);
        }

        [Restores("Core.Cameras.PlayerCamera", "WithinPercentOfScreen")]
        public static bool PlayerCamera_WithinPercentOfScreen(PlayerCamera self, Vector3 a_worldPos, float a_distPercent) {
            var vp = self.Camera.WorldToViewportPoint(a_worldPos, Camera.MonoOrStereoscopicEye.Mono);
            if (vp.z < 0f) return false;
            return vp.x > -a_distPercent && a_distPercent + 1f > vp.x && vp.y > -a_distPercent && a_distPercent + 1f > vp.y;
        }

        [Restores("Core.Cameras.PlayerCamera", "WithinScreen")]
        public static bool PlayerCamera_WithinScreen(PlayerCamera self, Vector3 a_worldPos) {
            var vp = self.Camera.WorldToViewportPoint(a_worldPos, Camera.MonoOrStereoscopicEye.Mono);
            return vp.z >= 0f && vp.x >= 0f && 1f >= vp.x && vp.y >= 0f && 1f >= vp.y;
        }

        [Restores("Core.Cameras.PlayerCamera", "GetPercentWithinScreen")]
        public static float PlayerCamera_GetPercentWithinScreen(PlayerCamera self, Vector3 a_worldPos) {
            var vp = self.Camera.WorldToViewportPoint(a_worldPos, Camera.MonoOrStereoscopicEye.Mono);
            if (vp.z < 0f) return float.PositiveInfinity;
            float x = Mathf.Abs(vp.x + vp.x - 1f), y = Mathf.Abs(vp.y + vp.y - 1f);
            return (x > y ? x : y) - 1f;
        }

        [Restores("Core.Cameras.PlayerCamera", "IntersectLineToCameraFrustum")]
        public static bool PlayerCamera_IntersectLineToCameraFrustum(PlayerCamera self, Ray a_ray, float a_fallbackDist, out Vector3 a_result, float a_frustumDilate) {
            var planes = PlayerCamera.__f_m_unitySpaceFrustumPlanes(self);
            float best = float.PositiveInfinity;
            bool hit = false;
            for (int i = 0; i < planes.Length; i++) {
                var n = planes[i].normal;
                float denom = Vector3.Dot(a_ray.direction, n);
                float t = -Vector3.Dot(a_ray.origin, n) - planes[i].distance;
                // Mathf.Approximately(denom, 0)
                float m = Mathf.Max(Mathf.Abs(denom), 0f) * 1E-06f;
                float eps = Mathf.Epsilon * 8f;
                if (Mathf.Abs(0f - denom) < Mathf.Max(m, eps)) continue;
                t /= denom;
                if (t > 0f) { hit = true; if (!(t > best)) best = t; }
            }
            if (!hit) best = a_fallbackDist;
            best += a_frustumDilate;
            a_result = a_ray.origin + a_ray.direction * best;
            return hit;
        }

        // ================= CameraGridCull =================
        [Restores("CameraGridCull", ".cctor")]
        public static void CameraGridCull_Cctor() {
            CameraGridCull.__f_s_defaultPadding() = new float[] { 3f, 3f, 1.5f, 0.5f, 2f, 2f };
            CameraGridCull.__f_s_quadSize() = 32;
        }

        [Restores("CameraGridCull", ".ctor")]
        public static void CameraGridCull_Ctor(CameraGridCull self) => CameraGridCull_Ctor(self, CameraGridCull.__f_s_defaultPadding());

        [Restores("CameraGridCull", ".ctor")]
        public static void CameraGridCull_Ctor(CameraGridCull self, float[] a_customPadding) {
            CameraGridCull.__f_m_visibleCells(self) = new NativeParallelHashMap<int, int>(1, Allocator.Persistent);
            CameraGridCull.__f_m_planes(self) = new NativeArray<Plane>(6, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            CameraGridCull.__f_m_visibilityJob(self) = default;
            CameraGridCull.__f_m_opPadding(self) = a_customPadding;
        }

        [Restores("CameraGridCull", "get_VisibleList")]
        public static NativeParallelHashMap<int, int> CameraGridCull_get_VisibleList(CameraGridCull self) => CameraGridCull.__f_m_visibleCells(self);

        [Restores("CameraGridCull", "get_PlayerId")]
        public static int CameraGridCull_get_PlayerId(CameraGridCull self) => CameraGridCull.__bf_PlayerId(self);

        [Restores("CameraGridCull", "set_PlayerId")]
        public static void CameraGridCull_set_PlayerId(CameraGridCull self, int value) => CameraGridCull.__bf_PlayerId(self) = value;

        [Restores("CameraGridCull", "Dispose")]
        public static void CameraGridCull_Dispose(CameraGridCull self) {
            ref var cells = ref CameraGridCull.__f_m_visibleCells(self);
            if (cells.IsCreated) cells.Dispose();
            ref var planes = ref CameraGridCull.__f_m_planes(self);
            if (planes.IsCreated) planes.Dispose();
        }

        [Restores("CameraGridCull", "UpdateVisibleCells")]
        public static void CameraGridCull_UpdateVisibleCells(CameraGridCull self, PlayerCamera a_camera) {
            ref var cells = ref CameraGridCull.__f_m_visibleCells(self);
            cells.Clear();
            var grids = GridManager.Instance;
            if (grids == null) return;
            if (!grids.m_activeGrids.TryGetValue(PlayerWrapper_Local.__bf_LocalId(a_camera.LocalSource), out var grid)) return;
            var source = PlayerCamera.__f_m_gridSpaceFrustumPlanes(a_camera);
            var padding = CameraGridCull.__f_m_opPadding(self);
            var planes = CameraGridCull.__f_m_planes(self);
            for (int i = 0; i < source.Length; i++) {
                var plane = source[i];
                var n = plane.normal;
                float pad = padding[i];
                planes[i] = new Plane { normal = n, distance = plane.distance + (n.y * pad * n.y + n.x * pad * n.x + n.z * pad * n.z) };
            }
            int width = Grid2D.__bf_Width(grid), height = Grid2D.__bf_Height(grid);
            int cellCount = height * width;
            if (cells.Capacity < cellCount) {
                cells.Dispose();
                cells = new NativeParallelHashMap<int, int>(cellCount, Allocator.Persistent);
            }
            var world = GameModeData.ExpectedWorldData;
            bool tutorial = world != null && world.m_isTutorial;
            ref var job = ref CameraGridCull.__f_m_visibilityJob(self);
            job.VisibleCells = cells.AsParallelWriter();
            job.Planes = planes;
            job.GridWidth = width;
            job.GridHeight = height;
            job.ForceVisible = tutorial || CameraGridCull.ForceVisible;
            int quad = CameraGridCull.__f_s_quadSize();
            int count = ((height + 1) / quad + 1) * ((width + 1) / quad + 1);
            CameraGridCull.__f_m_visibilityJobHandle(self) = job.Schedule(count, 1);
        }

        [Restores("CameraGridCull", "CompleteJob")]
        public static void CameraGridCull_CompleteJob(CameraGridCull self) {
            CameraGridCull.__f_m_visibilityJobHandle(self).Complete();
            self.ForceVisibleCells();
        }

        [Restores("CameraGridCull", "ForceVisibleCells")]
        public static void CameraGridCull_ForceVisibleCells(CameraGridCull self) {
            if (!PositionModule.Component.Components.TryGet(CameraGridCull.__bf_PlayerId(self), out PositionModule.Component playerPos)) return;
            var grids = GridManager.Instance;
            var playerGrid = grids.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref playerPos)).LevelIndex];
            ref var cells = ref CameraGridCull.__f_m_visibleCells(self);
            foreach (int actorId in ForceVisualVisibleModule.Component.Components.Actors.Keys) {
                if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component pos)) continue;
                ref var levelPos = ref PositionModule.Component.__f_m_levelPosition(ref pos);
                var grid = grids.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                if (grid == null || grid != playerGrid) continue;
                Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref levelPos) == 0
                    ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref levelPos)
                    : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref levelPos);
                if (!grid.TryGetCellAtCoord(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z), out GridCell cell)) continue;
                cells.TryAdd(GridCell.__bf_Index(ref cell), 1);
            }
        }

        [Restores("CameraGridCull", "IsVisible")]
        public static bool CameraGridCull_IsVisible(CameraGridCull self, int a_gridCellIndex) =>
            CameraGridCull.__f_m_visibleCells(self).ContainsKey(a_gridCellIndex);

        [Restores("CameraGridCull/UpdateVisibilityJob", "Execute")]
        public static void UpdateVisibilityJob_Execute(ref CameraGridCull.UpdateVisibilityJob self, int index) {
            int quad = CameraGridCull.__f_s_quadSize();
            int rowLength = (self.GridWidth + 1) / quad + 1;
            int y = Mathf.FloorToInt(index / (float)rowLength);
            int x = index - rowLength * y;
            self.RecursiveCullQuad(quad, x, y);
        }

        [Restores("CameraGridCull/UpdateVisibilityJob", "RecursiveCullQuad")]
        public static void UpdateVisibilityJob_RecursiveCullQuad(ref CameraGridCull.UpdateVisibilityJob self, int quadSize, int x, int y) {
            int cx = quadSize * x, cy = quadSize * y;
            if (cx < 0 || cx >= self.GridWidth || cy < 0 || cy >= self.GridHeight) return;
            if (!self.ForceVisible) {
                float half = quadSize * 0.5f;
                float centerX = cx + half, centerZ = cy + half;
                float negRadius = -(quadSize * 1.4142135f);
                foreach (var plane in self.Planes) {
                    var n = plane.normal;
                    float dist = 0f * n.y + centerX * n.x + centerZ * n.z + plane.distance;
                    if (negRadius > dist) return;
                }
            }
            if (quadSize == 1) {
                self.VisibleCells.TryAdd(x + y * self.GridWidth, 1);
                return;
            }
            int x2 = x + x, y2 = y + y, h = quadSize / 2;
            self.RecursiveCullQuad(h, x2, y2);
            self.RecursiveCullQuad(h, x2 + 1, y2);
            self.RecursiveCullQuad(h, x2, y2 + 1);
            self.RecursiveCullQuad(h, x2 + 1, y2 + 1);
        }
    }

    public static partial class RestoredCamera {
        // ================= PlayerCameraSolver =================
        [Restores("Core.Cameras.PlayerCameraSolver", ".ctor")]
        public static void PlayerCameraSolver_Ctor(PlayerCameraSolver self, PlayerCamera a_source) {
            PlayerCameraSolver.__f_m_solverStack(self) = new List<CameraSolver>();
            PlayerCameraSolver.__f_m_solvers(self) = new Dictionary<string, CameraSolver>();
            PlayerCameraSolver.__bf_Source(self) = a_source;
            self.InitSolvers();
            var blend = new CameraBlend();
            PlayerCameraSolver.__f_m_blend(self) = blend;
            CameraBlend.__bf_SetClearColor(blend) = new CameraBlend.SetColorDelegate(self.SetCameraClearColor);
            CameraBlend.__bf_SetFOV(blend) = new CameraBlend.SetFloatDelegate(self.SetCameraFoV);
            CameraBlend.__bf_SetPosition(blend) = new CameraBlend.SetVectorDelegate(self.SetCameraPosition);
            CameraBlend.__bf_SetRotation(blend) = new CameraBlend.SetQuaternionDelegate(self.SetCameraRotation);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "get_Position")]
        public static Vector3 PlayerCameraSolver_get_Position(PlayerCameraSolver self) => PlayerCameraSolver.__bf_Position(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "set_Position")]
        public static void PlayerCameraSolver_set_Position(PlayerCameraSolver self, Vector3 value) => PlayerCameraSolver.__bf_Position(self) = value;
        [Restores("Core.Cameras.PlayerCameraSolver", "get_Rotation")]
        public static Quaternion PlayerCameraSolver_get_Rotation(PlayerCameraSolver self) => PlayerCameraSolver.__bf_Rotation(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "set_Rotation")]
        public static void PlayerCameraSolver_set_Rotation(PlayerCameraSolver self, Quaternion value) => PlayerCameraSolver.__bf_Rotation(self) = value;
        [Restores("Core.Cameras.PlayerCameraSolver", "get_FOV")]
        public static float PlayerCameraSolver_get_FOV(PlayerCameraSolver self) => PlayerCameraSolver.__bf_FOV(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "set_FOV")]
        public static void PlayerCameraSolver_set_FOV(PlayerCameraSolver self, float value) => PlayerCameraSolver.__bf_FOV(self) = value;
        [Restores("Core.Cameras.PlayerCameraSolver", "get_ClearCol")]
        public static Color PlayerCameraSolver_get_ClearCol(PlayerCameraSolver self) => PlayerCameraSolver.__bf_ClearCol(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "set_ClearCol")]
        public static void PlayerCameraSolver_set_ClearCol(PlayerCameraSolver self, Color value) => PlayerCameraSolver.__bf_ClearCol(self) = value;
        [Restores("Core.Cameras.PlayerCameraSolver", "get_DefaultSolver")]
        public static CameraSolver PlayerCameraSolver_get_DefaultSolver(PlayerCameraSolver self) => PlayerCameraSolver.__f_m_playerSolver(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "get_ActiveSolverId")]
        public static string PlayerCameraSolver_get_ActiveSolverId(PlayerCameraSolver self) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            return active != null ? CameraSolver.__bf_Id(active) : null;
        }
        [Restores("Core.Cameras.PlayerCameraSolver", "get_ActiveSolver")]
        public static CameraSolver PlayerCameraSolver_get_ActiveSolver(PlayerCameraSolver self) => PlayerCameraSolver.__bf_ActiveSolver(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "set_ActiveSolver")]
        public static void PlayerCameraSolver_set_ActiveSolver(PlayerCameraSolver self, CameraSolver value) => PlayerCameraSolver.__bf_ActiveSolver(self) = value;
        [Restores("Core.Cameras.PlayerCameraSolver", "get_Stack")]
        public static List<CameraSolver> PlayerCameraSolver_get_Stack(PlayerCameraSolver self) => PlayerCameraSolver.__f_m_solverStack(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "get_Source")]
        public static PlayerCamera PlayerCameraSolver_get_Source(PlayerCameraSolver self) => PlayerCameraSolver.__bf_Source(self);
        [Restores("Core.Cameras.PlayerCameraSolver", "get_Blend")]
        public static CameraBlend PlayerCameraSolver_get_Blend(PlayerCameraSolver self) => PlayerCameraSolver.__f_m_blend(self);

        [Restores("Core.Cameras.PlayerCameraSolver", "InitSolvers")]
        public static void PlayerCameraSolver_InitSolvers(PlayerCameraSolver self) {
            var manager = CameraManager.Instance.m_solverManager;
            var solvers = PlayerCameraSolver.__f_m_solvers(self);
            var source = PlayerCameraSolver.__bf_Source(self);
            foreach (var def in manager.m_cameraDefinitions) {
                var solver = def.Preferences.CreateSolver(def.Id, source);
                solvers.Add(CameraSolver.__bf_Id(solver), solver);
            }
            if (solvers.Count == 0) throw new Exception("Must have at least one camera solver");
            solvers.TryGetValue(CameraManager.Instance.m_solverManager.m_playerCameraId, out PlayerCameraSolver.__f_m_playerSolver(self));
            if (PlayerCameraSolver.__f_m_playerSolver(self) == null) throw new Exception("Unable to find player or coop solver");
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "OnGamePreStart")]
        public static void PlayerCameraSolver_OnGamePreStart(PlayerCameraSolver self) => SolverGamePreStart(self);

        [Restores("Core.Cameras.PlayerCameraSolver", "SetDefault")]
        public static void PlayerCameraSolver_SetDefault(PlayerCameraSolver self) {
            foreach (var solver in PlayerCameraSolver.__f_m_solvers(self).Values) solver.Reset();
            PlayerCameraSolver.__f_m_solverStack(self).Clear();
            self.PushSolver(PlayerCameraSolver.__f_m_playerSolver(self), CameraTransition.Cut);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "PushSolver")]
        public static void PlayerCameraSolver_PushSolver(PlayerCameraSolver self, CameraSolver a_solver) => self.PushSolver(a_solver, CameraTransition.Cut);

        [Restores("Core.Cameras.PlayerCameraSolver", "PushSolver")]
        public static void PlayerCameraSolver_PushSolver(PlayerCameraSolver self, CameraSolver a_solver, CameraTransition a_transition) {
            if (a_solver == null) a_solver = PlayerCameraSolver.__f_m_playerSolver(self);
            if (a_solver == PlayerCameraSolver.__bf_ActiveSolver(self)) return;
            var stack = PlayerCameraSolver.__f_m_solverStack(self);
            if (stack.Count > 0) a_solver.Copy(PlayerCameraSolver.__bf_ActiveSolver(self));
            stack.Add(a_solver);
            PlayerCameraSolver.__bf_ActiveSolver(self) = a_solver;
            CameraSolver.__bf_IsActive(a_solver) = true;
            a_solver.OnActivateInternal();
            if ((int)a_transition.Transition > 1)
                PlayerCameraSolver.__f_m_blend(self).BlendTo(PlayerCameraSolver.__bf_Source(self).Camera, a_solver, a_transition, null);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "PopSolver")]
        public static void PlayerCameraSolver_PopSolver(PlayerCameraSolver self, CameraSolver a_solver) => self.PopSolver(a_solver, CameraTransition.Cut);

        [Restores("Core.Cameras.PlayerCameraSolver", "PopSolver")]
        public static void PlayerCameraSolver_PopSolver(PlayerCameraSolver self, CameraSolver a_solver, CameraTransition a_transition) {
            var stack = PlayerCameraSolver.__f_m_solverStack(self);
            for (int i = stack.Count - 1; i >= 0; i--) {
                if (stack[i] != a_solver) continue;
                var popped = stack[i];
                CameraSolver.__bf_IsActive(popped) = false;
                popped.OnDeactivateInternal();
                if (PlayerCameraSolver.__bf_ActiveSolver(self) == stack[i]) {
                    PlayerCameraSolver.__bf_ActiveSolver(self) = self.FindNextActive();
                    var next = PlayerCameraSolver.__bf_ActiveSolver(self);
                    CameraSolver.__bf_IsActive(next) = true;
                    next.OnActivateInternal();
                    if ((int)a_transition.Transition > 1)
                        PlayerCameraSolver.__f_m_blend(self).BlendTo(PlayerCameraSolver.__bf_Source(self).Camera, next, a_transition, null);
                }
                stack.RemoveAt(i);
                return;
            }
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "PopAll")]
        public static void PlayerCameraSolver_PopAll(PlayerCameraSolver self) {
            var stack = PlayerCameraSolver.__f_m_solverStack(self);
            while (stack.Count > 0) {
                int last = stack.Count - 1;
                var solver = stack[last];
                CameraSolver.__bf_IsActive(solver) = false;
                solver.OnDeactivateInternal();
                solver.Reset();
                stack.RemoveAt(last);
            }
            PlayerCameraSolver.__bf_ActiveSolver(self) = null;
            PlayerCameraSolver.__bf_Position(self) = Vector3.zero;
            PlayerCameraSolver.__bf_Rotation(self) = Quaternion.identity;
            PlayerCameraSolver.__f_m_blend(self).Complete();
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "FindNextActive")]
        public static CameraSolver PlayerCameraSolver_FindNextActive(PlayerCameraSolver self) {
            var stack = PlayerCameraSolver.__f_m_solverStack(self);
            for (int i = stack.Count - 1; i >= 0; i--)
                if (CameraSolver.__bf_IsActive(stack[i])) return stack[i];
            return null;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPopSolver_EaseOrCut")]
        public static void PlayerCameraSolver_TryPopSolver_EaseOrCut(PlayerCameraSolver self, string a_id) {
            var transition = CameraTransition.EaseInOut_1;
            var stack = PlayerCameraSolver.__f_m_solverStack(self);
            if (stack.Count > 1)
                transition = CameraManager.EaseOrCut(CameraSolver.__bf_Rotation(stack[stack.Count - 1]), CameraSolver.__bf_Rotation(stack[stack.Count - 2]));
            if (PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out var solver)) self.PopSolver(solver, transition);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPopSolver")]
        public static void PlayerCameraSolver_TryPopSolver(PlayerCameraSolver self, string a_id) {
            if (PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out var solver)) self.PopSolver(solver, CameraTransition.Cut);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPopSolver")]
        public static void PlayerCameraSolver_TryPopSolver(PlayerCameraSolver self, string a_id, CameraTransition a_transition) {
            if (PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out var solver)) self.PopSolver(solver, a_transition);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPushSolver")]
        public static bool PlayerCameraSolver_TryPushSolver(PlayerCameraSolver self, string a_id, out CameraSolver a_solver) {
            if (!PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out a_solver)) return false;
            self.PushSolver(a_solver, CameraTransition.Cut);
            return true;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPushSolver_EaseOrCut")]
        public static bool PlayerCameraSolver_TryPushSolver_EaseOrCut(PlayerCameraSolver self, string a_id, out CameraSolver a_solver) {
            var transition = CameraTransition.EaseInOut_1;
            if (PlayerCameraSolver.__bf_ActiveSolver(self) is OrbitCameraPreferences.Solver orbit)
                transition = CameraManager.EaseOrCut(Quaternion.identity, CameraSolver.__bf_Rotation(orbit));
            if (!PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out a_solver)) return false;
            self.PushSolver(a_solver, transition);
            return true;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TryPushSolver")]
        public static bool PlayerCameraSolver_TryPushSolver(PlayerCameraSolver self, string a_id, out CameraSolver a_solver, CameraTransition a_transition) {
            if (!PlayerCameraSolver.__f_m_solvers(self).TryGetValue(a_id, out a_solver)) return false;
            self.PushSolver(a_solver, a_transition);
            return true;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "IsActiveSolver")]
        public static bool PlayerCameraSolver_IsActiveSolver(PlayerCameraSolver self, string a_id) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            return active != null && CameraSolver.__bf_Id(active) == a_id;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "TransitionTo")]
        public static void PlayerCameraSolver_TransitionTo(PlayerCameraSolver self, CameraSolver a_solver, CameraTransition a_transition) {
            CameraSolver.__bf_IsActive(a_solver) = true;
            a_solver.OnActivateInternal();
            if (a_transition.Transition == CameraTransition.E_CameraTransition.Cut || a_transition.Transition == CameraTransition.E_CameraTransition.None) return;
            PlayerCameraSolver.__f_m_blend(self).BlendTo(PlayerCameraSolver.__bf_Source(self).Camera, a_solver, a_transition, null);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "Transition")]
        public static void PlayerCameraSolver_Transition(PlayerCameraSolver self, CameraSolver a_from, CameraSolver a_to, CameraTransition a_transition) {
            CameraSolver.__bf_IsActive(a_to) = true;
            a_to.OnActivateInternal();
            if (a_from == null) return;
            if (a_transition.Transition == CameraTransition.E_CameraTransition.Cut || a_transition.Transition == CameraTransition.E_CameraTransition.None) return;
            PlayerCameraSolver.__f_m_blend(self).Blend(a_from, a_to, a_transition, null);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "ActiveSolverIs")]
        public static bool PlayerCameraSolver_ActiveSolverIs<T>(PlayerCameraSolver self, string a_id, out T a_solver) where T : CameraSolver {
            a_solver = null;
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            if (active == null || CameraSolver.__bf_Id(active) != a_id) return false;
            a_solver = active as T;
            return true;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "ManualTick")]
        public static void PlayerCameraSolver_ManualTick(PlayerCameraSolver self, float a_deltaTime, bool a_ignoreLevelChange) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            if (active == null) return;
            if (!a_ignoreLevelChange && active is IActorFollowCamera follow && follow.CameraTarget.HasLevelChange(a_deltaTime)) return;
            float dt = a_deltaTime;
            if (CameraSolver.__bf_UseUnscaledTime(active)) dt = TimeManager.__bf_AppTime_LastUnscaledDelta(TimeManager.Instance);
            active.Tick(dt);
            active = PlayerCameraSolver.__bf_ActiveSolver(self);
            if (CameraSolver.__bf_UseUnscaledTime(active)) dt = TimeManager.__bf_AppTime_LastUnscaledDelta(TimeManager.Instance);
            var blend = PlayerCameraSolver.__f_m_blend(self);
            if (!CameraBlend.__bf_IsBlending(blend)) {
                PlayerCameraSolver.__bf_Position(self) = CameraSolver.__bf_Position(active);
                PlayerCameraSolver.__bf_Rotation(self) = CameraSolver.__bf_Rotation(active);
                PlayerCameraSolver.__bf_ClearCol(self) = active.GetCameraClearColor();
                PlayerCameraSolver.__bf_FOV(self) = CameraSolver.__bf_FoV(active);
                return;
            }
            ref float current = ref CameraBlend.__f_current(blend);
            current += dt;
            float progress = current / CameraBlend.__f_duration(blend);
            if (progress >= 1f) blend.Complete();
            else blend.Evaluate(progress);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "PostCameraUpdate")]
        public static bool PlayerCameraSolver_PostCameraUpdate(PlayerCameraSolver self, float a_deltaTime, Camera a_camera, Transform a_cameraTransform) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            return active != null && active.PostCameraUpdate(a_deltaTime, a_camera, a_cameraTransform);
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "GetCurrentTargetPos")]
        public static Vector3 PlayerCameraSolver_GetCurrentTargetPos(PlayerCameraSolver self) {
            var active = PlayerCameraSolver.__bf_ActiveSolver(self);
            if (active is LookAtCameraSolver lookAt) return lookAt.GetTargetPosition();
            if (active is OrbitCameraPreferences.Solver orbit) return OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(orbit);
            return PlayerCameraSolver.__bf_Position(self) + PlayerCameraSolver.__bf_Rotation(self) * Vector3.forward * 10f;
        }

        [Restores("Core.Cameras.PlayerCameraSolver", "OnLevelChanged")]
        public static void PlayerCameraSolver_OnLevelChanged(PlayerCameraSolver self, LevelData.Level a_level) =>
            PlayerCameraSolver.__bf_ActiveSolver(self)?.OnLevelChanged(a_level);

        [Restores("Core.Cameras.PlayerCameraSolver", "SetCameraClearColor")]
        public static void PlayerCameraSolver_SetCameraClearColor(PlayerCameraSolver self, Color a_colour) => PlayerCameraSolver.__bf_ClearCol(self) = a_colour;
        [Restores("Core.Cameras.PlayerCameraSolver", "SetCameraFoV")]
        public static void PlayerCameraSolver_SetCameraFoV(PlayerCameraSolver self, float a_value) => PlayerCameraSolver.__bf_FOV(self) = a_value;
        [Restores("Core.Cameras.PlayerCameraSolver", "SetCameraPosition")]
        public static void PlayerCameraSolver_SetCameraPosition(PlayerCameraSolver self, Vector3 a_position) => PlayerCameraSolver.__bf_Position(self) = a_position;
        [Restores("Core.Cameras.PlayerCameraSolver", "SetCameraRotation")]
        public static void PlayerCameraSolver_SetCameraRotation(PlayerCameraSolver self, Quaternion a_rotation) => PlayerCameraSolver.__bf_Rotation(self) = a_rotation;

        // ================= CameraSolver / CameraSolver<T> =================
        [Restores("Core.Cameras.Solvers.CameraSolver", "GetPosition")]
        public static Vector3 CameraSolver_GetPosition(CameraSolver self) => CameraSolver.__bf_Position(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "GetRotation")]
        public static Quaternion CameraSolver_GetRotation(CameraSolver self) => CameraSolver.__bf_Rotation(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "GetFOV")]
        public static float CameraSolver_GetFOV(CameraSolver self) => CameraSolver.__bf_FoV(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "GetClearColor")]
        public static Color CameraSolver_GetClearColor(CameraSolver self) => self.GetCameraClearColor();
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_IsActive")]
        public static bool CameraSolver_get_IsActive(CameraSolver self) => CameraSolver.__bf_IsActive(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_IsActive")]
        public static void CameraSolver_set_IsActive(CameraSolver self, bool value) => CameraSolver.__bf_IsActive(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_Position")]
        public static Vector3 CameraSolver_get_Position(CameraSolver self) => CameraSolver.__bf_Position(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_Position")]
        public static void CameraSolver_set_Position(CameraSolver self, Vector3 value) => CameraSolver.__bf_Position(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_Rotation")]
        public static Quaternion CameraSolver_get_Rotation(CameraSolver self) => CameraSolver.__bf_Rotation(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_Rotation")]
        public static void CameraSolver_set_Rotation(CameraSolver self, Quaternion value) => CameraSolver.__bf_Rotation(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_FoV")]
        public static float CameraSolver_get_FoV(CameraSolver self) => CameraSolver.__bf_FoV(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_FoV")]
        public static void CameraSolver_set_FoV(CameraSolver self, float value) => CameraSolver.__bf_FoV(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_Id")]
        public static string CameraSolver_get_Id(CameraSolver self) => CameraSolver.__bf_Id(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_UseUnscaledTime")]
        public static bool CameraSolver_get_UseUnscaledTime(CameraSolver self) => CameraSolver.__bf_UseUnscaledTime(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_UseUnscaledTime")]
        public static void CameraSolver_set_UseUnscaledTime(CameraSolver self, bool value) => CameraSolver.__bf_UseUnscaledTime(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_IsDebugSolver")]
        public static bool CameraSolver_get_IsDebugSolver(CameraSolver self) => CameraSolver.__bf_IsDebugSolver(self);
        [Restores("Core.Cameras.Solvers.CameraSolver", "set_IsDebugSolver")]
        public static void CameraSolver_set_IsDebugSolver(CameraSolver self, bool value) => CameraSolver.__bf_IsDebugSolver(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver", "get_Source")]
        public static PlayerCamera CameraSolver_get_Source(CameraSolver self) => CameraSolver.__bf_Source(self);

        static void InitSolverBase(CameraSolver self, string a_id, PlayerCamera a_source) {
            CameraSolver.__bf_Id(self) = a_id;
            CameraSolver.__bf_Source(self) = a_source;
        }

        [Restores("Core.Cameras.Solvers.CameraSolver", ".ctor")]
        public static void CameraSolver_Ctor(CameraSolver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);

        [Restores("Core.Cameras.Solvers.CameraSolver", "Reset")]
        public static void CameraSolver_Reset(CameraSolver self) {
            CameraSolver.__bf_Rotation(self) = Quaternion.identity;
            if (self is IBlendable blendable) {
                blendable.IsBlending = false;
                blendable.HasCustomTransition = false;
                blendable.CustomTransition = default;
                blendable.BlendTime = blendable.CurrentBlendDuration;
            }
            self.ResetInternal();
        }

        [Restores("Core.Cameras.Solvers.CameraSolver", "Activate")]
        public static void CameraSolver_Activate(CameraSolver self) { CameraSolver.__bf_IsActive(self) = true; self.OnActivateInternal(); }

        [Restores("Core.Cameras.Solvers.CameraSolver", "Deactivate")]
        public static void CameraSolver_Deactivate(CameraSolver self) { CameraSolver.__bf_IsActive(self) = false; self.OnDeactivateInternal(); }

        [Restores("Core.Cameras.Solvers.CameraSolver", "Copy")]
        public static void CameraSolver_Copy(CameraSolver self, CameraSolver a_solver) {
            if (a_solver != null) {
                CameraSolver.__bf_Position(self) = CameraSolver.__bf_Position(a_solver);
                CameraSolver.__bf_Rotation(self) = CameraSolver.__bf_Rotation(a_solver);
                CameraSolver.__bf_FoV(self) = CameraSolver.__bf_FoV(a_solver);
            }
            self.CopyInternal(a_solver);
        }

        [Restores("Core.Cameras.Solvers.CameraSolver", "SetCameraPosition")]
        public static void CameraSolver_SetCameraPosition(CameraSolver self, Vector3 a_position) => CameraSolver.__bf_Position(self) = a_position;
        [Restores("Core.Cameras.Solvers.CameraSolver", "SetCameraRotation")]
        public static void CameraSolver_SetCameraRotation(CameraSolver self, Quaternion a_rotation) => CameraSolver.__bf_Rotation(self) = a_rotation;
        [Restores("Core.Cameras.Solvers.CameraSolver", "SetCameraFOV")]
        public static void CameraSolver_SetCameraFOV(CameraSolver self, float a_value) => CameraSolver.__bf_FoV(self) = a_value;

        [Restores("Core.Cameras.Solvers.CameraSolver`1", ".ctor")]
        public static void CameraSolverT_Ctor<T>(CameraSolver<T> self, string a_id, PlayerCamera a_source) where T : CameraPreferences =>
            InitSolverBase(self, a_id, a_source);
        [Restores("Core.Cameras.Solvers.CameraSolver`1", "get_Preferences")]
        public static T CameraSolverT_get_Preferences<T>(CameraSolver<T> self) where T : CameraPreferences => CameraSolver<T>.__bf_Preferences(self);
        [Restores("Core.Cameras.Solvers.CameraSolver`1", "set_Preferences")]
        public static void CameraSolverT_set_Preferences<T>(CameraSolver<T> self, T value) where T : CameraPreferences => CameraSolver<T>.__bf_Preferences(self) = value;
        [Restores("Core.Cameras.Solvers.CameraSolver`1", "Init")]
        public static void CameraSolverT_Init<T>(CameraSolver<T> self, T a_preferences) where T : CameraPreferences {
            CameraSolver<T>.__bf_Preferences(self) = a_preferences;
            self.InitInternal();
        }
        [Restores("Core.Cameras.Solvers.CameraSolver`1", "GetActiveListenerType")]
        public static CameraPreferences.AudioListenerType CameraSolverT_GetActiveListenerType<T>(CameraSolver<T> self) where T : CameraPreferences =>
            CameraSolver<T>.__bf_Preferences(self).audioListenerType;

        // ================= CameraPreferences.CreateSolver + solver ctors =================
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "CreateSolver")]
        public static CameraSolver Orbit_CreateSolver(OrbitCameraPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new OrbitCameraPreferences.Solver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences", "CreateSolver")]
        public static CameraSolver LookAtGroup_CreateSolver(LookAtGroupSolverPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new LookAtGroupSolverPreferences.Solver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences", "CreateSolver")]
        public static CameraSolver SmoothedLookAt_CreateSolver(SmoothedLookAtCameraPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new SmoothedLookAtCameraPreferences.Solver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.LookAtCameraPreferences", "CreateSolver")]
        public static CameraSolver LookAt_CreateSolver(LookAtCameraPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new LookAtCameraSolver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.FreeCameraSolverPreferences", "CreateSolver")]
        public static CameraSolver Free_CreateSolver(FreeCameraSolverPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new FreeCameraSolver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.CineCameraPreferences", "CreateSolver")]
        public static CameraSolver Cine_CreateSolver(CineCameraPreferences self, string a_id, PlayerCamera a_source) {
            var solver = new CineCameraSolver(a_id, a_source);
            solver.Init(self);
            return solver;
        }
        [Restores("Core.Cameras.Solvers.FixedPositionCamera", "CreateSolver")]
        public static CameraSolver Fixed_CreateSolver(FixedPositionCamera self, string a_id, PlayerCamera a_source) {
            var solver = new FixedPositionCamera.Solver(a_id, a_source);
            solver.Init(self);
            return solver;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", ".ctor")]
        public static void OrbitSolver_Ctor(OrbitCameraPreferences.Solver self, string a_id, PlayerCamera a_source) {
            InitSolverBase(self, a_id, a_source);
            var mod = new Core.Types.InterpolatedFloat(1f);
            Core.Types.InterpolatedValue<float>.__f_m_complete(mod) = true;
            Core.Types.InterpolatedValue<float>.__f_m_startValue(mod) = 1f;
            Core.Types.InterpolatedValue<float>.__f_m_target(mod) = 1f;
            Core.Types.InterpolatedValue<float>.__bf_Value(mod) = 1f;
            OrbitCameraPreferences.Solver.__f_m_alphaMod(self) = mod;
        }
        [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver", ".ctor")]
        public static void LookAtGroupSolver_Ctor(LookAtGroupSolverPreferences.Solver self, string a_id, PlayerCamera a_source) {
            LookAtGroupSolverPreferences.Solver.__f_m_targets(self) = new List<int>();
            InitSolverBase(self, a_id, a_source);
        }
        [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver", ".ctor")]
        public static void SmoothedLookAtSolver_Ctor(SmoothedLookAtCameraPreferences.Solver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver", ".ctor")]
        public static void LookAtSolver_Ctor(LookAtCameraSolver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);
        [Restores("Core.Cameras.Solvers.FreeCameraSolver", ".ctor")]
        public static void FreeSolver_Ctor(FreeCameraSolver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);
        [Restores("Core.Cameras.Solvers.CineCameraSolver", ".ctor")]
        public static void CineSolver_Ctor(CineCameraSolver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);
        [Restores("Core.Cameras.Solvers.FixedPositionCamera/Solver", ".ctor")]
        public static void FixedSolver_Ctor(FixedPositionCamera.Solver self, string a_id, PlayerCamera a_source) => InitSolverBase(self, a_id, a_source);

        // ================= CameraTransition / CameraBlend =================
        [Restores("Core.Cameras.CameraTransition", ".cctor")]
        public static void CameraTransition_Cctor() {
            CameraTransition.Cut = new CameraTransition { Transition = CameraTransition.E_CameraTransition.Cut };
            CameraTransition.EaseInOut_1 = new CameraTransition { Transition = CameraTransition.E_CameraTransition.EaseInOut, TransitionTime = 1f };
        }
        [Restores("Core.Cameras.CameraTransition", "ResetsExposure")]
        public static bool CameraTransition_ResetsExposure(ref CameraTransition self) => self.Transition == CameraTransition.E_CameraTransition.Cut;
        [Restores("Core.Cameras.CameraTransition", "GetTime")]
        public static float CameraTransition_GetTime(ref CameraTransition self) =>
            self.Transition == CameraTransition.E_CameraTransition.None || self.Transition == CameraTransition.E_CameraTransition.Cut ? 0f : self.TransitionTime;
        [Restores("Core.Cameras.CameraTransition", "Evaluate")]
        public static float CameraTransition_Evaluate(ref CameraTransition self, float value) {
            switch (self.Transition) {
                case CameraTransition.E_CameraTransition.Linear: return value;
                case CameraTransition.E_CameraTransition.EaseInOut: return (3f - (value + value)) * (value * value);
                case CameraTransition.E_CameraTransition.EaseIn: return -(Mathf.Sqrt(1f - value * value) - 1f);
                case CameraTransition.E_CameraTransition.EaseOut: { float v = value - 1f; return Mathf.Sqrt(1f - v * v); }
                case CameraTransition.E_CameraTransition.ElasticOut:
                    return Mathf.Sin((value - 0.075f) * 6.2831855f / 0.3f) * Mathf.Pow(2f, -10f * value) + 1f;
                case CameraTransition.E_CameraTransition.Curve: return self.Curve.Evaluate(value);
                default: return value;
            }
        }

        [Restores("Core.Cameras.CameraBlend", "get_SetClearColor")]
        public static CameraBlend.SetColorDelegate CameraBlend_get_SetClearColor(CameraBlend self) => CameraBlend.__bf_SetClearColor(self);
        [Restores("Core.Cameras.CameraBlend", "set_SetClearColor")]
        public static void CameraBlend_set_SetClearColor(CameraBlend self, CameraBlend.SetColorDelegate value) => CameraBlend.__bf_SetClearColor(self) = value;
        [Restores("Core.Cameras.CameraBlend", "get_SetFOV")]
        public static CameraBlend.SetFloatDelegate CameraBlend_get_SetFOV(CameraBlend self) => CameraBlend.__bf_SetFOV(self);
        [Restores("Core.Cameras.CameraBlend", "set_SetFOV")]
        public static void CameraBlend_set_SetFOV(CameraBlend self, CameraBlend.SetFloatDelegate value) => CameraBlend.__bf_SetFOV(self) = value;
        [Restores("Core.Cameras.CameraBlend", "get_SetPosition")]
        public static CameraBlend.SetVectorDelegate CameraBlend_get_SetPosition(CameraBlend self) => CameraBlend.__bf_SetPosition(self);
        [Restores("Core.Cameras.CameraBlend", "set_SetPosition")]
        public static void CameraBlend_set_SetPosition(CameraBlend self, CameraBlend.SetVectorDelegate value) => CameraBlend.__bf_SetPosition(self) = value;
        [Restores("Core.Cameras.CameraBlend", "get_SetRotation")]
        public static CameraBlend.SetQuaternionDelegate CameraBlend_get_SetRotation(CameraBlend self) => CameraBlend.__bf_SetRotation(self);
        [Restores("Core.Cameras.CameraBlend", "set_SetRotation")]
        public static void CameraBlend_set_SetRotation(CameraBlend self, CameraBlend.SetQuaternionDelegate value) => CameraBlend.__bf_SetRotation(self) = value;
        [Restores("Core.Cameras.CameraBlend", "get_FromPos")]
        public static Vector3 CameraBlend_get_FromPos(CameraBlend self) { var from = CameraBlend.__f_from(self); return from != null ? from.GetPosition() : default; }
        [Restores("Core.Cameras.CameraBlend", "get_ToPos")]
        public static Vector3 CameraBlend_get_ToPos(CameraBlend self) { var to = CameraBlend.__f_to(self); return to != null ? to.GetPosition() : default; }
        [Restores("Core.Cameras.CameraBlend", "get_Progress")]
        public static float CameraBlend_get_Progress(CameraBlend self) => CameraBlend.__f_current(self) / CameraBlend.__f_duration(self);
        [Restores("Core.Cameras.CameraBlend", "get_IsBlending")]
        public static bool CameraBlend_get_IsBlending(CameraBlend self) => CameraBlend.__bf_IsBlending(self);
        [Restores("Core.Cameras.CameraBlend", "set_IsBlending")]
        public static void CameraBlend_set_IsBlending(CameraBlend self, bool value) => CameraBlend.__bf_IsBlending(self) = value;

        [Restores("Core.Cameras.CameraBlend", "Blend")]
        public static void CameraBlend_Blend(CameraBlend self, CameraBlend.ICameraProperties a_from, CameraBlend.ICameraProperties a_to, CameraTransition a_transition, Action a_onComplete) {
            if (CameraBlend.__bf_IsBlending(self)) self.Complete();
            CameraBlend.__f_from(self) = a_from;
            CameraBlend.__f_to(self) = a_to;
            CameraBlend.__f_activeTransition(self) = a_transition;
            CameraBlend.__f_onComplete(self) = a_onComplete;
            self.Init();
        }

        [Restores("Core.Cameras.CameraBlend", "BlendTo")]
        public static void CameraBlend_BlendTo(CameraBlend self, Camera a_camera, CameraBlend.ICameraProperties a_to, CameraTransition a_transition, Action a_onComplete) {
            if (CameraBlend.__bf_IsBlending(self)) self.Complete();
            CameraBlend.__f_cachedFrom(self) = new CameraBlend.BlendProperties(a_camera);
            CameraBlend.__f_from(self) = CameraBlend.__f_cachedFrom(self);
            CameraBlend.__f_to(self) = a_to;
            CameraBlend.__f_activeTransition(self) = a_transition;
            CameraBlend.__f_onComplete(self) = a_onComplete;
            self.Init();
        }

        [Restores("Core.Cameras.CameraBlend", "Init")]
        public static void CameraBlend_Init(CameraBlend self) {
            CameraBlend.__bf_IsBlending(self) = true;
            CameraBlend.__f_current(self) = 0f;
            var transition = CameraBlend.__f_activeTransition(self);
            CameraBlend.__f_duration(self) = transition.TransitionTime;
            if (!(0f < transition.TransitionTime) || transition.Transition == CameraTransition.E_CameraTransition.None
                || transition.Transition == CameraTransition.E_CameraTransition.Cut) self.Complete();
        }

        static void ApplyTarget(CameraBlend self) {
            var to = CameraBlend.__f_to(self);
            CameraBlend.__bf_SetClearColor(self)(to.GetClearColor());
            CameraBlend.__bf_SetFOV(self)(to.GetFOV());
            CameraBlend.__bf_SetPosition(self)(to.GetPosition());
            CameraBlend.__bf_SetRotation(self)(to.GetRotation());
        }

        [Restores("Core.Cameras.CameraBlend", "Clear")]
        public static void CameraBlend_Clear(CameraBlend self) {
            if (!CameraBlend.__bf_IsBlending(self)) return;
            ApplyTarget(self);
            CameraBlend.__f_onComplete(self) = null;
            CameraBlend.__bf_IsBlending(self) = false;
        }

        [Restores("Core.Cameras.CameraBlend", "Complete")]
        public static void CameraBlend_Complete(CameraBlend self) {
            if (!CameraBlend.__bf_IsBlending(self)) return;
            ApplyTarget(self);
            var onComplete = CameraBlend.__f_onComplete(self);
            CameraBlend.__f_onComplete(self) = null;
            CameraBlend.__bf_IsBlending(self) = false;
            onComplete?.Invoke();
        }

        [Restores("Core.Cameras.CameraBlend", "Evaluate")]
        public static void CameraBlend_Evaluate(CameraBlend self, float progress) {
            float t = CameraBlend.__f_activeTransition(self).Evaluate(progress);
            var from = CameraBlend.__f_from(self);
            var to = CameraBlend.__f_to(self);
            float c = Mathf.Clamp01(t);
            Color a = from.GetClearColor(), b = to.GetClearColor();
            CameraBlend.__bf_SetClearColor(self)(new Color(a.r + (b.r - a.r) * c, a.g + (b.g - a.g) * c, a.b + (b.b - a.b) * c, a.a + (b.a - a.a) * c));
            float fa = from.GetFOV(), fb = to.GetFOV();
            CameraBlend.__bf_SetFOV(self)(fa + (fb - fa) * Mathf.Clamp01(t));
            Vector3 pa = from.GetPosition(), pb = to.GetPosition();
            float c2 = Mathf.Clamp01(t);
            CameraBlend.__bf_SetPosition(self)(new Vector3(pa.x + (pb.x - pa.x) * c2, pa.y + (pb.y - pa.y) * c2, pa.z + (pb.z - pa.z) * c2));
            CameraBlend.__bf_SetRotation(self)(Quaternion.Lerp(from.GetRotation(), to.GetRotation(), t));
        }

        [Restores("Core.Cameras.CameraBlend", "Evaluate")]
        public static Vector3 CameraBlend_Evaluate(CameraBlend self, Vector3 a_from, Vector3 a_to) {
            if (!CameraBlend.__bf_IsBlending(self)) return a_to;
            float t = Mathf.Clamp01(CameraBlend.__f_activeTransition(self).Evaluate(CameraBlend.__f_current(self) / CameraBlend.__f_duration(self)));
            return new Vector3(a_from.x + (a_to.x - a_from.x) * t, a_from.y + (a_to.y - a_from.y) * t, a_from.z + (a_to.z - a_from.z) * t);
        }

        [Restores("Core.Cameras.CameraBlend", "Tick")]
        public static float CameraBlend_Tick(CameraBlend self, float deltaTime) {
            if (!CameraBlend.__bf_IsBlending(self)) return 1f;
            ref float current = ref CameraBlend.__f_current(self);
            current += deltaTime;
            float progress = current / CameraBlend.__f_duration(self);
            if (progress < 1f) { self.Evaluate(progress); return progress; }
            self.Complete();
            return 1f;
        }

        [Restores("Core.Cameras.CameraBlend/BlendProperties", ".ctor")]
        public static void BlendProperties_Ctor(ref CameraBlend.BlendProperties self, Camera a_camera) {
            var t = a_camera.transform;
            CameraBlend.BlendProperties.__f_m_position(ref self) = t.position;
            CameraBlend.BlendProperties.__f_m_rotation(ref self) = t.rotation;
            CameraBlend.BlendProperties.__f_m_fov(ref self) = a_camera.fieldOfView;
            CameraBlend.BlendProperties.__f_m_clearColor(ref self) = a_camera.backgroundColor;
        }
        [Restores("Core.Cameras.CameraBlend/BlendProperties", "GetPosition")]
        public static Vector3 BlendProperties_GetPosition(ref CameraBlend.BlendProperties self) => CameraBlend.BlendProperties.__f_m_position(ref self);
        [Restores("Core.Cameras.CameraBlend/BlendProperties", "GetRotation")]
        public static Quaternion BlendProperties_GetRotation(ref CameraBlend.BlendProperties self) => CameraBlend.BlendProperties.__f_m_rotation(ref self);
        [Restores("Core.Cameras.CameraBlend/BlendProperties", "GetFOV")]
        public static float BlendProperties_GetFOV(ref CameraBlend.BlendProperties self) => CameraBlend.BlendProperties.__f_m_fov(ref self);
        [Restores("Core.Cameras.CameraBlend/BlendProperties", "GetClearColor")]
        public static Color BlendProperties_GetClearColor(ref CameraBlend.BlendProperties self) => CameraBlend.BlendProperties.__f_m_clearColor(ref self);

        // ================= IBlendable / IActorFollowCamera default members =================
        [Restores("Core.Cameras.Solvers.IBlendable", "get_CurrentBlendDuration")]
        public static float IBlendable_get_CurrentBlendDuration(IBlendable self) => self.HasCustomTransition ? self.CustomTransition.TransitionTime : 1f;

        [Restores("Core.Cameras.Solvers.IBlendable", "StartBlend")]
        public static void IBlendable_StartBlend(IBlendable self, Vector3 a_blendStartPos) {
            self.IsBlending = true;
            self.BlendTime = 0f;
            self.BlendStartPos = a_blendStartPos;
            self.HasCustomTransition = false;
            self.CustomTransition = default;
        }

        [Restores("Core.Cameras.Solvers.IBlendable", "StartBlend")]
        public static void IBlendable_StartBlend(IBlendable self, CameraTransition a_customTransition, Vector3 a_blendStartPos) {
            self.IsBlending = true;
            self.BlendTime = 0f;
            self.BlendStartPos = a_blendStartPos;
            self.HasCustomTransition = true;
            self.CustomTransition = a_customTransition;
        }

        [Restores("Core.Cameras.Solvers.IBlendable", "TryProcessBlend")]
        public static void IBlendable_TryProcessBlend(IBlendable self, float a_deltaTime, ref Vector3 a_position) {
            if (!self.IsBlending) return;
            self.BlendTime = self.BlendTime + a_deltaTime;
            if (self.BlendTime >= self.CurrentBlendDuration) {
                self.IsBlending = false;
                self.HasCustomTransition = false;
                self.CustomTransition = default;
                return;
            }
            float t;
            if (!self.HasCustomTransition) {
                float x = self.BlendTime / self.CurrentBlendDuration;
                t = (3f - (x + x)) * (x * x);
            } else {
                var transition = self.CustomTransition;
                t = transition.Evaluate(self.BlendTime / self.CurrentBlendDuration);
            }
            var start = self.BlendStartPos;
            t = Mathf.Clamp01(t);
            a_position = new Vector3(start.x + (a_position.x - start.x) * t, start.y + (a_position.y - start.y) * t, start.z + (a_position.z - start.z) * t);
        }

        static void ResetHolderTarget(CameraTargetHolder holder, int a_mode, int a_actor) {
            CameraTargetHolder.__f_m_mode(holder) = (CameraTargetHolder.EMode)a_mode;
            CameraTargetHolder.__f_m_actorTarget(holder) = a_actor;
            CameraTargetHolder.__f_m_worldTarget(holder) = default;
            CameraTargetHolder.__f_m_updateMode(holder) = 0;
        }

        [Restores("Core.Cameras.Solvers.IActorFollowCamera", "SetEntityTarget")]
        public static void IActorFollowCamera_SetEntityTarget(IActorFollowCamera self, int a_targetId, CameraTransition a_customTransition) {
            var holder = self.CameraTarget;
            if (holder == null) return;
            ResetHolderTarget(holder, 1, a_targetId);
            holder.OnTargetSet(a_customTransition);
        }

        [Restores("Core.Cameras.Solvers.IActorFollowCamera", "SetEntityTarget")]
        public static void IActorFollowCamera_SetEntityTarget(IActorFollowCamera self, int a_targetId, bool a_snap) {
            var holder = self.CameraTarget;
            if (holder == null) return;
            ResetHolderTarget(holder, 1, a_targetId);
            holder.OnTargetSet(a_snap);
        }

        [Restores("Core.Cameras.Solvers.IActorFollowCamera", "SetWorldTarget")]
        public static void IActorFollowCamera_SetWorldTarget(IActorFollowCamera self, PositionModule.Component.LevelPosition a_targetPosition, bool a_snap) {
            var holder = self.CameraTarget;
            if (holder == null) return;
            holder.SetWorldTarget(a_targetPosition, a_snap);
        }

        // ================= CameraTargetHolder =================
        [Restores("Core.Cameras.Solvers.CameraTargetHolder", ".ctor")]
        public static void CameraTargetHolder_Ctor(CameraTargetHolder self, IActorFollowCamera a_solver) => CameraTargetHolder.__f_m_solver(self) = a_solver;

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "get_HasActorTarget")]
        public static bool CameraTargetHolder_get_HasActorTarget(CameraTargetHolder self) => (int)CameraTargetHolder.__f_m_mode(self) == 1 && CameraTargetHolder.__f_m_actorTarget(self) > 0;
        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "get_TargetId")]
        public static int CameraTargetHolder_get_TargetId(CameraTargetHolder self) => CameraTargetHolder.__f_m_actorTarget(self);
        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "get_IsChangingLevel")]
        public static bool CameraTargetHolder_get_IsChangingLevel(CameraTargetHolder self) => CameraTargetHolder.__f_m_performingLevelChangeSequence(self) || self.RequiresLevelChange();

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "Copy")]
        public static void CameraTargetHolder_Copy(CameraTargetHolder self, CameraTargetHolder a_followCamera) {
            if (a_followCamera == null) return;
            CameraTargetHolder.__f_m_mode(self) = CameraTargetHolder.__f_m_mode(a_followCamera);
            CameraTargetHolder.__f_m_actorTarget(self) = CameraTargetHolder.__f_m_actorTarget(a_followCamera);
            CameraTargetHolder.__f_m_worldTarget(self) = CameraTargetHolder.__f_m_worldTarget(a_followCamera);
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "Reset")]
        public static void CameraTargetHolder_Reset(CameraTargetHolder self) {
            CameraTargetHolder.__f_m_mode(self) = 0;
            CameraTargetHolder.__f_m_actorTarget(self) = -1;
            CameraTargetHolder.__f_m_worldTarget(self) = default;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "GetActiveLevel")]
        public static LevelData.Level CameraTargetHolder_GetActiveLevel(CameraTargetHolder self) {
            var grids = GridManager.Instance;
            var owner = CameraTargetHolder.__f_m_solver(self).OwnerPlayerId;
            if (!grids.m_activeGrids.TryGetValue(owner, out var grid)) return default;
            return Grid2D.__f_m_level(grid);
        }

        static LevelData.Level LevelOf(ref PositionModule.Component.LevelPosition pos) => PositionModule.Component.LevelPosition.__f_m_level(ref pos);

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "GetTargetLevel")]
        public static LevelData.Level CameraTargetHolder_GetTargetLevel(CameraTargetHolder self) {
            switch ((int)CameraTargetHolder.__f_m_mode(self)) {
                case 0: return self.GetActiveLevel();
                case 1:
                    if (CameraTargetHolder.__f_m_actorTarget(self) > 0 && PositionModule.Component.Components.TryGet(CameraTargetHolder.__f_m_actorTarget(self), out PositionModule.Component pos))
                        return LevelOf(ref PositionModule.Component.__f_m_levelPosition(ref pos));
                    return self.GetActiveLevel();
                case 2: return LevelOf(ref CameraTargetHolder.__f_m_worldTarget(self));
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "SetActiveLevel")]
        public static void CameraTargetHolder_SetActiveLevel(CameraTargetHolder self, LevelData.Level a_level) {
            if (self.GetActiveLevel() == a_level) return;
            GridManager.Instance.SetActiveLevel(CameraTargetHolder.__f_m_solver(self).OwnerPlayerId, a_level);
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "HasLevelChange")]
        public static bool CameraTargetHolder_HasLevelChange(CameraTargetHolder self, float a_deltaTime) {
            if ((int)CameraTargetHolder.__f_m_mode(self) == 0) return false;
            if (!CameraTargetHolder.__f_m_performingLevelChangeSequence(self) && self.RequiresLevelChange()) {
                if ((int)CameraTargetHolder.__f_m_mode(self) == 1) CameraTargetHolder.__f_m_levelChangeSequence(self) = new Core.Cinematics.LevelChangeSequence.Info(CameraTargetHolder.__f_m_actorTarget(self), CameraTargetHolder.__f_m_solver(self).OwnerPlayerId);
                else if ((int)CameraTargetHolder.__f_m_mode(self) == 2) CameraTargetHolder.__f_m_levelChangeSequence(self) = new Core.Cinematics.LevelChangeSequence.Info(CameraTargetHolder.__f_m_worldTarget(self), CameraTargetHolder.__f_m_solver(self).OwnerPlayerId);
                CameraTargetHolder.__f_m_performingLevelChangeSequence(self) = true;
            }
            if (!CameraTargetHolder.__f_m_performingLevelChangeSequence(self) || CameraTargetHolder.__f_m_levelChangeSequence(self).IsExecuting) return false;
            if (Core.Cinematics.LevelChangeSequence.Process(a_deltaTime, ref CameraTargetHolder.__f_m_levelChangeSequence(self))) {
                CameraTargetHolder.__f_m_performingLevelChangeSequence(self) = false;
                return false;
            }
            return (int)CameraTargetHolder.__f_m_levelChangeSequence(self).Phase != 4;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "RequiresLevelChange")]
        public static bool CameraTargetHolder_RequiresLevelChange(CameraTargetHolder self) {
            if ((int)CameraTargetHolder.__f_m_mode(self) == 0) return false;
            var active = self.GetActiveLevel();
            if (active.LevelIndex == 0) return false;
            return active != self.GetTargetLevel();
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "SetWorldTarget")]
        public static void CameraTargetHolder_SetWorldTarget(CameraTargetHolder self, PositionModule.Component.LevelPosition a_worldTarget, bool a_snap) {
            CameraTargetHolder.__f_m_mode(self) = (CameraTargetHolder.EMode)2;
            CameraTargetHolder.__f_m_worldTarget(self) = a_worldTarget;
            CameraTargetHolder.__f_m_actorTarget(self) = -1;
            CameraTargetHolder.__f_m_updateMode(self) = 0;
            self.OnTargetSet(a_snap);
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "SetEntityTarget")]
        public static void CameraTargetHolder_SetEntityTarget(CameraTargetHolder self, int a_targetId, CameraTransition a_customTransition) {
            ResetHolderTarget(self, 1, a_targetId);
            self.OnTargetSet(a_customTransition);
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "SetEntityTarget")]
        public static void CameraTargetHolder_SetEntityTarget(CameraTargetHolder self, int a_targetId, bool a_snap) {
            ResetHolderTarget(self, 1, a_targetId);
            self.OnTargetSet(a_snap);
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "OnTargetSet")]
        public static bool CameraTargetHolder_OnTargetSet(CameraTargetHolder self) {
            LevelData.Level level;
            if (CameraTargetHolder.__f_m_actorTarget(self) > 0 && PositionModule.Component.Components.TryGet(CameraTargetHolder.__f_m_actorTarget(self), out PositionModule.Component pos))
                level = LevelOf(ref PositionModule.Component.__f_m_levelPosition(ref pos));
            else level = LevelOf(ref CameraTargetHolder.__f_m_worldTarget(self));
            var active = self.GetActiveLevel();
            if (!(active.LevelIndex > 0) && self.GetActiveLevel() != level)
                GridManager.Instance.SetActiveLevel(CameraTargetHolder.__f_m_solver(self).OwnerPlayerId, level);
            if (active == level) return true;
            if (CameraTargetHolder.__f_m_solver(self) is CameraSolver solver && CameraSolver.__bf_Source(solver)?.Solver != null)
                PlayerCameraSolver.__f_m_blend(CameraSolver.__bf_Source(solver).Solver).Complete();
            return false;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "OnTargetSet")]
        public static void CameraTargetHolder_OnTargetSet(CameraTargetHolder self, CameraTransition a_customTransition) {
            if (!self.OnTargetSet()) return;
            var solver = CameraTargetHolder.__f_m_solver(self);
            if (solver != null) ((IBlendable)solver).StartBlend(a_customTransition, solver.CurrentTargetPosition);
            var target = self.GetWorldTarget();
            CameraTargetHolder.__f_m_solver(self).CurrentTargetPosition = target;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "OnTargetSet")]
        public static void CameraTargetHolder_OnTargetSet(CameraTargetHolder self, bool a_snap) {
            if (!self.OnTargetSet()) return;
            var solver = CameraTargetHolder.__f_m_solver(self);
            if (a_snap) { if (solver != null) ((IBlendable)solver).IsBlending = false; }
            else if (solver != null) ((IBlendable)solver).StartBlend(solver.CurrentTargetPosition);
            var target = self.GetWorldTarget();
            CameraTargetHolder.__f_m_solver(self).CurrentTargetPosition = target;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "GetWorldTarget")]
        public static Vector3 CameraTargetHolder_GetWorldTarget(CameraTargetHolder self) {
            switch ((int)CameraTargetHolder.__f_m_mode(self)) {
                case 0: return Vector3.zero;
                case 2: {
                    ref var w = ref CameraTargetHolder.__f_m_worldTarget(self);
                    Vector3 p = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref w) == 0
                        ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref w)
                        : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref w);
                    return GridManager.Instance.GridToUnityWorldSpace(LevelOf(ref w), p);
                }
            }
            var prevMode = CameraTargetHolder.__f_m_updateMode(self);
            if (self.TryCacheActorVisuals(ref CameraTargetHolder.__f_m_cachedActorVisuals(self))
                && CameraTargetHolder.__f_m_cachedActorVisuals(self).TryGetVisualForActor(CameraTargetHolder.__f_m_actorTarget(self), out Core.Visuals.Types.ActorVisual visual)) {
                if (prevMode != visual.TransformUpdateMode && CameraTargetHolder.__f_m_solver(self) != null)
                    ((IBlendable)CameraTargetHolder.__f_m_solver(self)).StartBlend(CameraTargetHolder.__f_m_solver(self).CurrentTargetPosition);
                CameraTargetHolder.__f_m_updateMode(self) = visual.TransformUpdateMode;
                if ((int)visual.TransformUpdateMode != 1) {
                    var c = visual.CameraTargetPosition;
                    return new Vector3(c.x, 0f, c.z);
                }
            } else CameraTargetHolder.__f_m_updateMode(self) = prevMode;
            if (PositionModule.Component.Components.TryGet(CameraTargetHolder.__f_m_actorTarget(self), out PositionModule.Component pos)) return pos.UnityWorldPosition;
            return Vector3.zero;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "TryCacheActorVisuals")]
        public static bool CameraTargetHolder_TryCacheActorVisuals(CameraTargetHolder self, ref ActorVisuals a_actorVisuals) {
            if (a_actorVisuals != null) return true;
            var manager = VisualManager.Instance;
            if (manager == null) return false;
            VisualManager.Instance.TryGetModule<ActorVisuals>(out a_actorVisuals);
            return a_actorVisuals != null;
        }

        [Restores("Core.Cameras.Solvers.CameraTargetHolder", "GetCurrentLevel")]
        public static LevelData.Level CameraTargetHolder_GetCurrentLevel(CameraTargetHolder self) {
            if (CameraTargetHolder.__f_m_actorTarget(self) > 0 && PositionModule.Component.Components.TryGet(CameraTargetHolder.__f_m_actorTarget(self), out PositionModule.Component pos))
                return LevelOf(ref PositionModule.Component.__f_m_levelPosition(ref pos));
            return LevelOf(ref CameraTargetHolder.__f_m_worldTarget(self));
        }
    }

    public static partial class RestoredCamera {
        // ================= OrbitCameraPreferences (default PLAYER camera) =================
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "GetOffset")]
        public static Vector3 OrbitPrefs_GetOffset(OrbitCameraPreferences self, float low, float mid, float high, Vector3 dir, float alpha, bool invert) {
            float first = invert ? high : low, last = invert ? low : high;
            float inv = 1f - alpha;
            float w0 = inv * inv, w1 = (alpha + alpha) * (1f - alpha), w2 = alpha * alpha;
            return dir * first * w0 + dir * mid * w1 + dir * last * w2;
        }
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "GetLookOffset")]
        public static Vector3 OrbitPrefs_GetLookOffset(OrbitCameraPreferences self, float a_alpha, bool a_invert) =>
            self.GetOffset(self.LookOffset_Low, self.LookOffset_Mid, self.LookOffset_High, Vector3.up, a_alpha, a_invert);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "GetHeightOffset")]
        public static Vector3 OrbitPrefs_GetHeightOffset(OrbitCameraPreferences self, float a_alpha, bool a_invert) =>
            self.GetOffset(self.HeightOffset_Low, self.HeightOffset_Mid, self.HeightOffset_High, Vector3.up, a_alpha, a_invert);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "GetDistanceOffset")]
        public static Vector3 OrbitPrefs_GetDistanceOffset(OrbitCameraPreferences self, float a_alpha, bool a_invert) =>
            self.GetOffset(self.DistOffset_Low, self.DistOffset_Mid, self.DistOffset_High, Vector3.forward, a_alpha, a_invert);

        static OrbitCameraPreferences Prefs(OrbitCameraPreferences.Solver self) => CameraSolver<OrbitCameraPreferences>.__bf_Preferences(self);
        static float AppTime() => TimeManager.__bf_AppTime_Last(TimeManager.Instance);

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", ".cctor")]
        public static void OrbitSolver_Cctor() {
            OrbitCameraPreferences.Solver.__f_s_rayXVPPos() = new Vector3(-1f, 0f, 1f);
            OrbitCameraPreferences.Solver.__f_s_rayYVPPos() = new Vector3(0f, -1f, 1f);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_VertAlpha")]
        public static float OrbitSolver_get_VertAlpha(OrbitCameraPreferences.Solver self) {
            var prefs = Prefs(self);
            float alpha = prefs.Alpha;
            float mod = Core.Types.InterpolatedValue<float>.__bf_Value(OrbitCameraPreferences.Solver.__f_m_alphaMod(self));
            float lo = prefs.ZoomRange.Min, hi = prefs.ZoomRange.Max;
            if (lo > hi) { float tmp = lo; lo = hi; hi = tmp; }
            float t = (Math.Clamp(OrbitCameraPreferences.Solver.__f_m_zoom(self), -1f, 1f) - -1f) * 0.5f;
            return Mathf.Clamp01((hi - lo) * t + lo + mod * alpha);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_Zoom")]
        public static float OrbitSolver_get_Zoom(OrbitCameraPreferences.Solver self) => self.VertAlpha;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_PrevTargetPos")]
        public static Vector3 OrbitSolver_get_PrevTargetPos(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_ZoomAction")]
        public static UnityEngine.InputSystem.InputAction OrbitSolver_get_ZoomAction(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_ZoomAction(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "set_ZoomAction")]
        public static void OrbitSolver_set_ZoomAction(OrbitCameraPreferences.Solver self, UnityEngine.InputSystem.InputAction value) => OrbitCameraPreferences.Solver.__bf_ZoomAction(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_LookAction")]
        public static UnityEngine.InputSystem.InputAction OrbitSolver_get_LookAction(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_LookAction(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "set_LookAction")]
        public static void OrbitSolver_set_LookAction(OrbitCameraPreferences.Solver self, UnityEngine.InputSystem.InputAction value) => OrbitCameraPreferences.Solver.__bf_LookAction(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_ResetMode")]
        public static OrbitCameraPreferences.EInputResetMode OrbitSolver_get_ResetMode(OrbitCameraPreferences.Solver self) =>
            (OrbitCameraPreferences.EInputResetMode)GameOptions.Options.GetOption((EOptionsKeys)27, 0);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_Pan")]
        public static float OrbitSolver_get_Pan(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_pan(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_RawZoom")]
        public static float OrbitSolver_get_RawZoom(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_zoom(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_IsFullOrbit")]
        public static bool OrbitSolver_get_IsFullOrbit(OrbitCameraPreferences.Solver self) => Prefs(self).FreeRotation;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "PauseInput")]
        public static void OrbitSolver_PauseInput(OrbitCameraPreferences.Solver self, bool a_value) => OrbitCameraPreferences.Solver.__f_m_pauseInput(self) = a_value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "GetPosition")]
        public static Vector3 OrbitSolver_GetPosition(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_modifiedPosition(self);

        static UnityEngine.InputSystem.InputActionAsset ActionsOf(OrbitCameraPreferences.Solver self) =>
            PlayerWrapper_Local.__bf_PlayerInput(CameraSolver.__bf_Source(self).LocalSource).actions;

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "InitInternal")]
        public static void OrbitSolver_InitInternal(OrbitCameraPreferences.Solver self) {
            var prefs = Prefs(self);
            if (prefs.ZoomAction != null) OrbitCameraPreferences.Solver.__bf_ZoomAction(self) = ActionsOf(self).FindAction(prefs.ZoomAction.action.id);
            if (prefs.LookAction != null) OrbitCameraPreferences.Solver.__bf_LookAction(self) = ActionsOf(self).FindAction(prefs.LookAction.action.id);
            OrbitCameraPreferences.Solver.__f_m_pan(self) = prefs.Pan;
            OrbitCameraPreferences.Solver.__f_m_zoom(self) = 0f;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "OnActivateInternal")]
        public static void OrbitSolver_OnActivateInternal(OrbitCameraPreferences.Solver self) {
            OrbitCameraPreferences.Solver.__f_m_lastInputTime(self) = AppTime();
            var prefs = Prefs(self);
            if (!prefs.AllowInput) return;
            var map = ActionsOf(self).FindActionMap(prefs.CameraActionMapReference.Map.id);
            if (map == null) return;
            map.Enable();
            var actions = CameraSolver.__bf_Source(self).LocalSource.m_actions;
            var reset = prefs.PanResetAction != null ? prefs.PanResetAction.action : null;
            actions.AddEventListener(reset, new PlayerInputActions.InputDelegate(self.EVENT_OnReset), (PlayerInputActions.EEventType)4, false);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "OnDeactivateInternal")]
        public static void OrbitSolver_OnDeactivateInternal(OrbitCameraPreferences.Solver self) {
            var prefs = Prefs(self);
            if (!prefs.AllowInput) return;
            var map = ActionsOf(self).FindActionMap(prefs.CameraActionMapReference.Map.id);
            if (map == null) return;
            map.Disable();
            var actions = CameraSolver.__bf_Source(self).LocalSource.m_actions;
            var reset = prefs.PanResetAction != null ? prefs.PanResetAction.action : null;
            actions.RemoveEventListener(reset, new PlayerInputActions.InputDelegate(self.EVENT_OnReset), (PlayerInputActions.EEventType)4, false);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "SetZoom")]
        public static void OrbitSolver_SetZoom(OrbitCameraPreferences.Solver self, float a_value, Core.Utils.CurveHelper.CurveType a_curveType, float a_duration) {
            var mod = OrbitCameraPreferences.Solver.__f_m_alphaMod(self);
            if (Mathf.Epsilon > Mathf.Abs(Core.Types.InterpolatedValue<float>.__f_m_target(mod) - a_value)) return;
            if (0f >= a_duration) {
                Core.Types.InterpolatedValue<float>.__f_m_startValue(mod) = a_value;
                Core.Types.InterpolatedValue<float>.__f_m_target(mod) = a_value;
                Core.Types.InterpolatedValue<float>.__bf_Value(mod) = a_value;
                Core.Types.InterpolatedValue<float>.__f_m_complete(mod) = true;
                return;
            }
            Core.Types.InterpolatedValue<float>.__f_m_startValue(mod) = Core.Types.InterpolatedValue<float>.__bf_Value(mod);
            Core.Types.InterpolatedValue<float>.__f_m_target(mod) = a_value;
            Core.Types.InterpolatedValue<float>.__f_m_duration(mod) = a_duration;
            Core.Types.InterpolatedValue<float>.__f_m_curveType(mod) = a_curveType;
            Core.Types.InterpolatedValue<float>.__f_m_time(mod) = 0f;
            Core.Types.InterpolatedValue<float>.__f_m_complete(mod) = false;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "ResetInternal")]
        public static void OrbitSolver_ResetInternal(OrbitCameraPreferences.Solver self) {
            var holder = OrbitCameraPreferences.Solver.__f_m_cameraTarget(self);
            if (holder == null) return;
            ResetHolderTargetNoUpdateMode(holder);
            var mod = OrbitCameraPreferences.Solver.__f_m_alphaMod(self);
            Core.Types.InterpolatedValue<float>.__f_m_complete(mod) = true;
            Core.Types.InterpolatedValue<float>.__f_m_startValue(mod) = 1f;
            Core.Types.InterpolatedValue<float>.__f_m_target(mod) = 1f;
            Core.Types.InterpolatedValue<float>.__bf_Value(mod) = 1f;
            OrbitCameraPreferences.Solver.__f_m_zoom(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_lastZoomTime(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_panVelocity(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_pan(self) = Prefs(self).Pan;
            var target = self.GetTarget();
            OrbitCameraPreferences.Solver.__f_m_smoothedTargetPos(self) = target;
            OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self) = target;
            OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = target;
            OrbitCameraPreferences.Solver.__f_m_modifiedPosition(self) = target;
        }

        static void ResetHolderTargetNoUpdateMode(CameraTargetHolder holder) {
            CameraTargetHolder.__f_m_actorTarget(holder) = -1;
            CameraTargetHolder.__f_m_mode(holder) = 0;
            CameraTargetHolder.__f_m_worldTarget(holder) = default;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "OnLevelChanged")]
        public static void OrbitSolver_OnLevelChanged(OrbitCameraPreferences.Solver self, LevelData.Level a_level) {
            var target = self.GetTarget();
            OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self) = target;
            OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = target;
            OrbitCameraPreferences.Solver.__f_m_smoothedTargetPos(self) = target;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "CopyInternal")]
        public static void OrbitSolver_CopyInternal(OrbitCameraPreferences.Solver self, CameraSolver a_solver) {
            if (a_solver == null) return;
            if (a_solver is LookAtCameraSolver lookAt)
                OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = LookAtCameraSolver.__f_m_prevTargetPos(lookAt);
            else if (a_solver is LookAtGroupSolverPreferences.Solver group)
                OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = LookAtGroupSolverPreferences.Solver.__f_m_prevTargetPos(group);
            else if (a_solver is OrbitCameraPreferences.Solver orbit) {
                OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(orbit);
                if (Prefs(self).InheritRotationAndZoom) {
                    OrbitCameraPreferences.Solver.__f_m_zoom(self) = OrbitCameraPreferences.Solver.__f_m_zoom(orbit);
                    OrbitCameraPreferences.Solver.__f_m_pan(self) = OrbitCameraPreferences.Solver.__f_m_pan(orbit);
                }
            }
            if (a_solver is IActorFollowCamera follow) {
                var mine = self.CameraTarget;
                var theirs = follow.CameraTarget;
                if (mine == null || theirs == null) return;
                CameraTargetHolder.__f_m_mode(mine) = CameraTargetHolder.__f_m_mode(theirs);
                CameraTargetHolder.__f_m_actorTarget(mine) = CameraTargetHolder.__f_m_actorTarget(theirs);
                CameraTargetHolder.__f_m_worldTarget(mine) = CameraTargetHolder.__f_m_worldTarget(theirs);
            }
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "AllowInput")]
        public static bool OrbitSolver_AllowInput(OrbitCameraPreferences.Solver self) {
            if (OrbitCameraPreferences.Solver.__f_m_pauseInput(self)) return false;
            var prefs = Prefs(self);
            if (!prefs.AllowInput) return false;
            if (GameOptions.Options.GetOption((EOptionsKeys)23, 0) != 1) {
                OrbitCameraPreferences.Solver.__f_m_pan(self) = prefs.Pan;
                OrbitCameraPreferences.Solver.__f_m_zoom(self) = 0f;
                return false;
            }
            var local = CameraSolver.__bf_Source(self).LocalSource;
            if (!PlayerWrapper_Local.__bf_PlayerInput(local).inputIsActive) return false;
            var data = Core.Player.PlayerInputSubManager.Instance.GetInputData(PlayerWrapper_Local.__bf_LocalId(local));
            if (data == null || data.Action == null) return false;
            if (!data.Action.CanAcceptInput) return false;
            return data.Action.ActionSource.AllowCameraInput;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "EVENT_OnReset")]
        public static bool OrbitSolver_EVENT_OnReset(OrbitCameraPreferences.Solver self, UnityEngine.InputSystem.InputAction.CallbackContext a_context) {
            if (a_context.action == null || !self.AllowInput()) return false;
            OrbitCameraPreferences.Solver.__f_m_forceReset(self) = true;
            OrbitCameraPreferences.Solver.__f_m_panVelocity(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self) = 0f;
            self.StoreResetValues();
            return true;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "ProcessInput")]
        public static void OrbitSolver_ProcessInput(OrbitCameraPreferences.Solver self, float a_deltaTime) {
            if (!self.AllowInput()) return;
            var prefs = Prefs(self);
            var local = CameraSolver.__bf_Source(self).LocalSource;
            if (prefs.IgnoreInputIfOverUI && Core.UISelection.PlayerSelection.__bf_WasMouseBlockedLastFrame(SingletonManager<Core.UISelection.SelectionManager>.Instance.Get(PlayerWrapper_Local.__bf_LocalId(local)))) return;
            ref float zoom = ref OrbitCameraPreferences.Solver.__f_m_zoom(self);
            ref float pan = ref OrbitCameraPreferences.Solver.__f_m_pan(self);
            ref float zoomVelocity = ref OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self);
            ref float panVelocity = ref OrbitCameraPreferences.Solver.__f_m_panVelocity(self);
            bool controller = (int)PlayerWrapper_Local.__bf_ActiveControllerType(local) == 2;

            // Zoom
            var zoomAction = OrbitCameraPreferences.Solver.__bf_ZoomAction(self);
            float zoomInput = zoomAction.ReadValue<float>();
            OrbitCameraPreferences.Solver.__f_m_isZoomHeld(self) = self.IsHeld(zoomAction);
            var resetMode = self.ResetMode;
            if (OrbitCameraPreferences.Solver.__f_m_forceReset(self)) zoomInput = 0f;
            if (Mathf.Approximately(zoomInput, 0f)) {
                self.DecayInputVelocity(ref zoomVelocity, a_deltaTime);
                if (!Mathf.Approximately(zoomVelocity, 0f)) zoom = Mathf.Clamp(zoom + zoomVelocity, -1f, 1f);
            } else {
                if (GameOptions.Options.GetOption((EOptionsKeys)18, 0) == 1) zoomInput *= -1f;
                if ((int)resetMode == 2) { zoom = zoomInput; zoomVelocity = 0f; }
                else {
                    var range = controller ? prefs.ZoomSpeedRange_Controller : prefs.ZoomSpeedRange;
                    var key = controller ? prefs.ZoomSpeedOption_Controller : prefs.ZoomSpeedOption;
                    float speed = range.Evaluate(GameOptions.Options.GetOption(key, 0.5f));
                    self.ApplyEasedInput(ref zoomVelocity, speed * zoomInput * a_deltaTime, a_deltaTime);
                    zoom = zoom + zoomVelocity;
                }
                zoom = Mathf.Clamp(zoom, -1f, 1f);
                OrbitCameraPreferences.Solver.__f_m_lastZoomTime(self) = AppTime();
            }

            // Look / pan
            var lookAction = OrbitCameraPreferences.Solver.__bf_LookAction(self);
            float lookInput = lookAction.ReadValue<float>();
            OrbitCameraPreferences.Solver.__f_m_isLookHeld(self) = self.IsHeld(lookAction);
            if (OrbitCameraPreferences.Solver.__f_m_forceReset(self)) lookInput = 0f;
            if (Mathf.Approximately(lookInput, 0f)) {
                self.DecayInputVelocity(ref panVelocity, a_deltaTime);
                if (!Mathf.Approximately(panVelocity, 0f)) {
                    pan += panVelocity;
                    pan = self.IsFullOrbit ? Core.Utils.MathsHelper.Wrap(pan, 0f, 360f) : Mathf.Clamp(pan, -1f, 1f);
                }
            } else {
                if (GameOptions.Options.GetOption((EOptionsKeys)22, 0) == 1) lookInput *= -1f;
                if ((int)resetMode == 2) {
                    float v = lookInput;
                    if (self.IsFullOrbit) v *= 180f;
                    pan = v;
                    panVelocity = 0f;
                } else {
                    var range = controller ? prefs.LookSpeedRange_Controller : prefs.LookSpeedRange;
                    var key = controller ? prefs.LookSpeedOption_Controller : prefs.LookSpeedOption;
                    float speed = range.Evaluate(GameOptions.Options.GetOption(key, 0.5f));
                    if (!self.IsFullOrbit) speed /= prefs.RotationDegrees;
                    self.ApplyEasedInput(ref panVelocity, speed * lookInput * a_deltaTime, a_deltaTime);
                    pan += panVelocity;
                }
                pan = self.IsFullOrbit ? Core.Utils.MathsHelper.Wrap(pan, 0f, 360f) : Mathf.Clamp(pan, -1f, 1f);
                OrbitCameraPreferences.Solver.__f_m_lastPanTime(self) = AppTime();
            }

            if (!Mathf.Approximately(zoomInput, 0f) || !Mathf.Approximately(lookInput, 0f))
                OrbitCameraPreferences.Solver.__f_m_lastInputTime(self) = AppTime();
            self.TryResetCamera(lookInput, zoomInput, a_deltaTime);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "IsHeld")]
        public static bool OrbitSolver_IsHeld(OrbitCameraPreferences.Solver self, UnityEngine.InputSystem.InputAction a_action) {
            if (a_action == null) return false;
            foreach (var control in a_action.controls)
                if (UnityEngine.InputSystem.InputControlExtensions.IsPressed(control, 0f)) return true;
            return false;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "ApplyEasedInput")]
        public static void OrbitSolver_ApplyEasedInput(OrbitCameraPreferences.Solver self, ref float a_velocity, float a_targetSpeed, float a_deltaTime) {
            float smoothing = GameOptions.Options.GetOption((EOptionsKeys)145, 0f);
            if (Mathf.Approximately(smoothing, 0f)) { a_velocity = a_targetSpeed; return; }
            float t = Mathf.Clamp01(1f - Mathf.Exp(a_deltaTime * -4f / smoothing));
            a_velocity = (a_targetSpeed - a_velocity) * t + a_velocity;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "DecayInputVelocity")]
        public static void OrbitSolver_DecayInputVelocity(OrbitCameraPreferences.Solver self, ref float a_velocity, float a_deltaTime) {
            if (Mathf.Approximately(a_velocity, 0f)) return;
            float smoothing = GameOptions.Options.GetOption((EOptionsKeys)145, 0f);
            if (Mathf.Approximately(smoothing, 0f)) { a_velocity = 0f; return; }
            float t = Mathf.Clamp01(1f - Mathf.Exp(a_deltaTime * -6f / smoothing));
            a_velocity = (0f - a_velocity) * t + a_velocity;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "BeginAutoReset")]
        public static void OrbitSolver_BeginAutoReset(OrbitCameraPreferences.Solver self) {
            if (OrbitCameraPreferences.Solver.__f_m_autoReset(self)) return;
            OrbitCameraPreferences.Solver.__f_m_autoReset(self) = true;
            OrbitCameraPreferences.Solver.__f_m_panVelocity(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self) = 0f;
            self.StoreResetValues();
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "EndAutoReset")]
        public static void OrbitSolver_EndAutoReset(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_autoReset(self) = false;

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "BeginReset")]
        public static void OrbitSolver_BeginReset(OrbitCameraPreferences.Solver self) {
            OrbitCameraPreferences.Solver.__f_m_forceReset(self) = true;
            OrbitCameraPreferences.Solver.__f_m_panVelocity(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self) = 0f;
            self.StoreResetValues();
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "GetPanTarget")]
        public static float OrbitSolver_GetPanTarget(OrbitCameraPreferences.Solver self) =>
            Prefs(self).FreeRotation && !(180f > OrbitCameraPreferences.Solver.__f_m_pan(self)) ? 360f : 0f;

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "StoreResetValues")]
        public static void OrbitSolver_StoreResetValues(OrbitCameraPreferences.Solver self) {
            OrbitCameraPreferences.Solver.__f_m_resetPanPos(self) = OrbitCameraPreferences.Solver.__f_m_pan(self);
            OrbitCameraPreferences.Solver.__f_m_resetZoomPos(self) = OrbitCameraPreferences.Solver.__f_m_zoom(self);
            OrbitCameraPreferences.Solver.__f_m_resetTime(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_resetPanTarget(self) =
                Prefs(self).FreeRotation && !(180f > OrbitCameraPreferences.Solver.__f_m_pan(self)) ? 360f : 0f;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "TryResetCamera")]
        public static void OrbitSolver_TryResetCamera(OrbitCameraPreferences.Solver self, float a_lastPanMovement, float a_lastZoomMovement, float a_deltaTime) {
            var options = GameOptions.Options;
            int panOpt = options.GetOption((EOptionsKeys)21, 0);
            bool resetPan = panOpt == 1;
            int zoomOpt = options.GetOption((EOptionsKeys)24, 0);
            bool resetZoom = zoomOpt == 1;
            bool forcePan = options.GetOption((EOptionsKeys)26, 0) == 1;
            bool forceZoom = options.GetOption((EOptionsKeys)25, 0) == 1;
            ref bool autoReset = ref OrbitCameraPreferences.Solver.__f_m_autoReset(self);
            if (OrbitCameraPreferences.Solver.__f_m_forceReset(self)) {
                if (!forcePan && !forceZoom) { OrbitCameraPreferences.Solver.__f_m_forceReset(self) = false; return; }
                if (self.ResetPanAndZoom(a_deltaTime, forcePan, forceZoom)) {
                    OrbitCameraPreferences.Solver.__f_m_pan(self) = 0f;
                    OrbitCameraPreferences.Solver.__f_m_zoom(self) = 0f;
                    OrbitCameraPreferences.Solver.__f_m_forceReset(self) = false;
                }
                return;
            }
            if ((int)self.ResetMode != 1) return;
            if (panOpt == 1) {
                if (OrbitCameraPreferences.Solver.__f_m_isLookHeld(self)) { autoReset = false; return; }
                if (zoomOpt == 1 && OrbitCameraPreferences.Solver.__f_m_isZoomHeld(self)) { autoReset = false; return; }
                if (!Mathf.Approximately(a_lastPanMovement, 0f)) { autoReset = false; return; }
            } else {
                if (zoomOpt != 1) { autoReset = false; return; }
                if (OrbitCameraPreferences.Solver.__f_m_isZoomHeld(self)) { autoReset = false; return; }
            }
            if (zoomOpt == 1 && !Mathf.Approximately(a_lastZoomMovement, 0f)) { autoReset = false; return; }
            float resetTime = Prefs(self).ResetTime;
            if (resetPan != resetZoom && resetTime > AppTime() - OrbitCameraPreferences.Solver.__f_m_lastInputTime(self)) { autoReset = false; return; }
            if (panOpt == 1 && resetTime > AppTime() - OrbitCameraPreferences.Solver.__f_m_lastPanTime(self)) { autoReset = false; return; }
            if (zoomOpt == 1 && resetTime > AppTime() - OrbitCameraPreferences.Solver.__f_m_lastZoomTime(self)) { autoReset = false; return; }
            if (!autoReset) {
                autoReset = true;
                OrbitCameraPreferences.Solver.__f_m_panVelocity(self) = 0f;
                OrbitCameraPreferences.Solver.__f_m_zoomVelocity(self) = 0f;
                self.StoreResetValues();
            }
            self.ResetPanAndZoom(a_deltaTime, resetPan, resetZoom);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "ResetPanAndZoom")]
        public static bool OrbitSolver_ResetPanAndZoom(OrbitCameraPreferences.Solver self, float a_deltaTime, bool a_resetPan, bool a_resetZoom) {
            ref float time = ref OrbitCameraPreferences.Solver.__f_m_resetTime(self);
            time += a_deltaTime;
            float duration = Prefs(self).ResetDuration;
            if (a_resetPan) {
                float from = OrbitCameraPreferences.Solver.__f_m_resetPanPos(self);
                float t = Mathf.Clamp01(time / duration);
                OrbitCameraPreferences.Solver.__f_m_pan(self) = (OrbitCameraPreferences.Solver.__f_m_resetPanTarget(self) - from) * t + from;
            }
            if (a_resetZoom) {
                float from = OrbitCameraPreferences.Solver.__f_m_resetZoomPos(self);
                float t = Mathf.Clamp01(time / duration);
                OrbitCameraPreferences.Solver.__f_m_zoom(self) = (0f - from) * t + from;
            }
            return time >= Prefs(self).ResetDuration;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Tick")]
        public static void OrbitSolver_Tick(OrbitCameraPreferences.Solver self, float a_deltaTime) {
            self.ProcessInput(a_deltaTime);
            self.UpdateCameraPosition(a_deltaTime);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "UpdateCameraPosition")]
        public static void OrbitSolver_UpdateCameraPosition(OrbitCameraPreferences.Solver self, float a_deltaTime) {
            // m_alphaMod.DoUpdate(dt), inlined.
            var mod = OrbitCameraPreferences.Solver.__f_m_alphaMod(self);
            if (!Core.Types.InterpolatedValue<float>.__f_m_complete(mod)) {
                ref float time = ref Core.Types.InterpolatedValue<float>.__f_m_time(mod);
                time += a_deltaTime;
                float p = time / Core.Types.InterpolatedValue<float>.__f_m_duration(mod);
                if (p < 1f) {
                    float curve = Core.Utils.CurveHelper.CurveByType(p, Core.Types.InterpolatedValue<float>.__f_m_curveType(mod));
                    Core.Types.InterpolatedValue<float>.__bf_Value(mod) = mod.Interpolate(curve);
                } else {
                    Core.Types.InterpolatedValue<float>.__bf_Value(mod) = Core.Types.InterpolatedValue<float>.__f_m_target(mod);
                    Core.Types.InterpolatedValue<float>.__f_m_complete(mod) = true;
                }
            }
            var prefs = Prefs(self);
            Vector3 lookOffset = prefs.GetLookOffset(self.VertAlpha, false);
            float a = self.VertAlpha;
            float w0 = (1f - a) * (1f - a), w1 = (a + a) * (1f - a), w2 = a * a;
            Vector3 height = Vector3.up * prefs.HeightOffset_Low * w0 + Vector3.up * prefs.HeightOffset_Mid * w1 + Vector3.up * prefs.HeightOffset_High * w2;
            a = self.VertAlpha;
            w0 = (1f - a) * (1f - a); w1 = (a + a) * (1f - a); w2 = a * a;
            Vector3 distance = Vector3.forward * prefs.DistOffset_Low * w0 + Vector3.forward * prefs.DistOffset_Mid * w1 + Vector3.forward * prefs.DistOffset_High * w2;
            float pan = OrbitCameraPreferences.Solver.__f_m_pan(self);
            float yaw = prefs.FreeRotation ? 180f - pan : 180f - prefs.RotationDegrees * pan;
            Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 target = self.GetTarget();
            ((IBlendable)self).TryProcessBlend(a_deltaTime, ref target);
            OrbitCameraPreferences.Solver.__f_m_smoothedTargetPos(self) = target;
            a = self.VertAlpha;
            float fovLow = prefs.FoV_Low > 0f ? prefs.FoV_Low : prefs.FieldOfView;
            float fovMid = prefs.FoV_Mid > 0f ? prefs.FoV_Mid : prefs.FieldOfView;
            float fovHigh = prefs.FoV_High > 0f ? prefs.FoV_High : prefs.FieldOfView;
            CameraSolver.__bf_FoV(self) = (1f - a) * (1f - a) * fovLow + (a + a) * (1f - a) * fovMid + a * a * fovHigh;
            Vector3 position = target + height + yawRotation * distance;
            Vector3 dir = (lookOffset + target) - position;
            float mag = dir.magnitude;
            dir = mag > 1E-05f ? dir / mag : Vector3.zero;
            CameraSolver.__bf_Rotation(self) = Quaternion.LookRotation(dir, Vector3.up);
            OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = target;
            CameraSolver.__bf_Position(self) = position;
            OrbitCameraPreferences.Solver.__f_m_modifiedPosition(self) = position;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "RayPlaneIntersect")]
        public static bool OrbitSolver_RayPlaneIntersect(Ray a_ray, Vector3 a_planePos, Vector3 a_planeNormal, out float a_outIntersectDistance) {
            float denom = Vector3.Dot(a_ray.direction, a_planeNormal);
            if (Mathf.Abs(denom) > 1E-06f) {
                float t = Vector3.Dot(a_planePos - a_ray.origin, a_planeNormal) / denom;
                if (!(t < 0f)) { a_outIntersectDistance = t; return true; }
            }
            a_outIntersectDistance = float.PositiveInfinity;
            return false;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "SetScreenOffsetOverride")]
        public static void OrbitSolver_SetScreenOffsetOverride(OrbitCameraPreferences.Solver self, Vector2 a_override) {
            var current = self.ScreenOffset;
            OrbitCameraPreferences.Solver.__f_m_screenOffsetOverride(self) = a_override;
            OrbitCameraPreferences.Solver.__f_m_oldOffsetValue(self) = current;
            OrbitCameraPreferences.Solver.__f_m_screenOffsetBlendTime(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self) = true;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "ClearScreenOffsetOverride")]
        public static void OrbitSolver_ClearScreenOffsetOverride(OrbitCameraPreferences.Solver self) {
            OrbitCameraPreferences.Solver.__f_m_oldOffsetValue(self) = Prefs(self).ScreenOffset;
            OrbitCameraPreferences.Solver.__f_m_screenOffsetBlendTime(self) = 0f;
            OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self) = false;
            OrbitCameraPreferences.Solver.__f_m_screenOffsetOverride(self) = Vector2.zero;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "TryGetScreenOffset")]
        public static bool OrbitSolver_TryGetScreenOffset(OrbitCameraPreferences.Solver self, out Vector2 a_result) {
            a_result = Vector2.zero;
            var offset = self.ScreenOffset;
            if (!OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self) && Core.Tools.Extensions.Vector2Extensions.IsBasically(offset, Vector2.zero)) return false;
            a_result = offset;
            return true;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_ScreenOffset")]
        public static Vector2 OrbitSolver_get_ScreenOffset(OrbitCameraPreferences.Solver self) {
            if (!OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self)) return Prefs(self).ScreenOffset;
            float t = Mathf.Clamp01(OrbitCameraPreferences.Solver.__f_m_screenOffsetBlendTime(self) / 0.3f);
            float v = t - 1f;
            float e = Mathf.Clamp01(Mathf.Sqrt(1f - v * v));
            var from = OrbitCameraPreferences.Solver.__f_m_oldOffsetValue(self);
            var to = OrbitCameraPreferences.Solver.__f_m_screenOffsetOverride(self);
            return new Vector2((to.x - from.x) * e + from.x, (to.y - from.y) * e + from.y);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "GetCameraClearColor")]
        public static Color OrbitSolver_GetCameraClearColor(OrbitCameraPreferences.Solver self) => Prefs(self).cameraClearColor;

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "GetTarget")]
        public static Vector3 OrbitSolver_GetTarget(OrbitCameraPreferences.Solver self) {
            int mode = (int)OrbitCameraPreferences.Solver.__f_m_mode(self);
            if (mode == 0) return OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self);
            if (mode - 1 > 1) throw new ArgumentOutOfRangeException();
            self.TrySetZoom();
            var holder = self.CameraTarget;
            return holder.GetWorldTarget();
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "TrySetZoom")]
        public static void OrbitSolver_TrySetZoom(OrbitCameraPreferences.Solver self) {
            var holder = self.CameraTarget;
            if (holder == null) return;
            if ((int)CameraTargetHolder.__f_m_mode(holder) == 1 && CameraTargetHolder.__f_m_actorTarget(holder) > 0
                && VehicleDriverModule.Component.Components.TryGet(CameraTargetHolder.__f_m_actorTarget(holder), out VehicleDriverModule.Component driver)
                && VehicleDriverModule.Component.__f_m_isDriving(ref driver)
                && VehicleModule.Component.Components.TryGet(driver.VehicleActorId, out VehicleModule.Component vehicle)) {
                var source = VehicleModule.Component.__bf_Source(ref vehicle);
                if (source.CameraZoomMod > 0f) { self.SetZoom(source.CameraZoomMod, (Core.Utils.CurveHelper.CurveType)1, 0.5f); return; }
            }
            self.SetZoom(1f, (Core.Utils.CurveHelper.CurveType)1, 0.5f);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "SetWorldTarget")]
        public static void OrbitSolver_SetWorldTarget(OrbitCameraPreferences.Solver self, Vector3 a_worldTarget) {
            OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self) = a_worldTarget;
            OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self) = a_worldTarget;
            OrbitCameraPreferences.Solver.__f_m_mode(self) = 0;
            OrbitCameraPreferences.Solver.__bf_IsBlending(self) = false;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "SetWorldTarget")]
        public static void OrbitSolver_SetWorldTarget(OrbitCameraPreferences.Solver self, PositionModule.Component.LevelPosition a_worldTarget, bool a_snap) {
            OrbitCameraPreferences.Solver.__f_m_mode(self) = (OrbitCameraPreferences.Solver.EMode)1;
            var holder = self.CameraTarget;
            if (holder == null) return;
            holder.SetWorldTarget(a_worldTarget, a_snap);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "SetEntityTarget")]
        public static void OrbitSolver_SetEntityTarget(OrbitCameraPreferences.Solver self, int a_targetId, bool a_snap) {
            OrbitCameraPreferences.Solver.__f_m_mode(self) = (OrbitCameraPreferences.Solver.EMode)2;
            var holder = self.CameraTarget;
            if (holder == null) return;
            ResetHolderTarget(holder, 1, a_targetId);
            holder.OnTargetSet(a_snap);
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_CameraTarget")]
        public static CameraTargetHolder OrbitSolver_get_CameraTarget(OrbitCameraPreferences.Solver self) {
            ref var holder = ref OrbitCameraPreferences.Solver.__f_m_cameraTarget(self);
            if (holder == null) holder = new CameraTargetHolder(self);
            return holder;
        }

        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "get_IsBlending")]
        public static bool OrbitSolver_get_IsBlending(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_IsBlending(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "set_IsBlending")]
        public static void OrbitSolver_set_IsBlending(OrbitCameraPreferences.Solver self, bool value) => OrbitCameraPreferences.Solver.__bf_IsBlending(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.get_BlendTime")]
        public static float OrbitSolver_get_BlendTime(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_BlendTime(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.set_BlendTime")]
        public static void OrbitSolver_set_BlendTime(OrbitCameraPreferences.Solver self, float value) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_BlendTime(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.get_BlendStartPos")]
        public static Vector3 OrbitSolver_get_BlendStartPos(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_BlendStartPos(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.set_BlendStartPos")]
        public static void OrbitSolver_set_BlendStartPos(OrbitCameraPreferences.Solver self, Vector3 value) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_BlendStartPos(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.get_HasCustomTransition")]
        public static bool OrbitSolver_get_HasCustomTransition(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_HasCustomTransition(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.set_HasCustomTransition")]
        public static void OrbitSolver_set_HasCustomTransition(OrbitCameraPreferences.Solver self, bool value) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_HasCustomTransition(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.get_CustomTransition")]
        public static CameraTransition OrbitSolver_get_CustomTransition(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_CustomTransition(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IBlendable.set_CustomTransition")]
        public static void OrbitSolver_set_CustomTransition(OrbitCameraPreferences.Solver self, CameraTransition value) => OrbitCameraPreferences.Solver.__bf_Core_Cameras_Solvers_IBlendable_CustomTransition(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IActorFollowCamera.get_CurrentTargetPosition")]
        public static Vector3 OrbitSolver_get_CurrentTargetPosition(OrbitCameraPreferences.Solver self) => OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self);
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IActorFollowCamera.set_CurrentTargetPosition")]
        public static void OrbitSolver_set_CurrentTargetPosition(OrbitCameraPreferences.Solver self, Vector3 value) => OrbitCameraPreferences.Solver.__f_m_currentTargetWorldPosition(self) = value;
        [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "Core.Cameras.Solvers.IActorFollowCamera.get_OwnerPlayerId")]
        public static ELocalPlayerId OrbitSolver_get_OwnerPlayerId(OrbitCameraPreferences.Solver self) =>
            PlayerWrapper_Local.__bf_LocalId(CameraSolver.__bf_Source(self).LocalSource);
    }

    public static partial class RestoredCamera {
        // ================= CameraRenderBind =================
        [Restores("Core.Cameras.CameraRenderBind", "get_BoundPlayerCamera")]
        public static PlayerCamera CameraRenderBind_get_BoundPlayerCamera(CameraRenderBind self) => self.m_cachedPlayerCamera;

        [Restores("Core.Cameras.CameraRenderBind", "OnCreated")]
        public static void CameraRenderBind_OnCreated(CameraRenderBind self, PlayerCamera a_playerCameraIn) {
            self.ClearListeners();
            if (a_playerCameraIn == null) Core.Debugging.Log.Error("ERROR: a_playerCameraIn is null", null);
            self.m_cachedPlayerCamera = a_playerCameraIn;
            RenderPipelineManager.beginCameraRendering += self.BeginRendering;
            RenderPipelineManager.endCameraRendering += self.EndRendering;
        }

        [Restores("Core.Cameras.CameraRenderBind", "OnDisposed")]
        public static void CameraRenderBind_OnDisposed(CameraRenderBind self) {
            self.m_cachedPlayerCamera = null;
            self.ClearListeners();
        }

        [Restores("Core.Cameras.CameraRenderBind", "ClearListeners")]
        public static void CameraRenderBind_ClearListeners(CameraRenderBind self) {
            RenderPipelineManager.beginCameraRendering -= self.BeginRendering;
            RenderPipelineManager.endCameraRendering -= self.EndRendering;
        }

        [Restores("Core.Cameras.CameraRenderBind", "BeginRendering")]
        public static void CameraRenderBind_BeginRendering(CameraRenderBind self, ScriptableRenderContext a_context, Camera a_camera) {
            if (self.m_cameraRef != a_camera) return;
            var render = RenderManager.Instance;
            var playerCamera = self.m_cachedPlayerCamera;
            render.m_activeSharedRenderParams = PlayerCamera.__f_m_sharedRenderParamsInstance(playerCamera);
            var tod = TimeOfDayManager.Instance;
            var local = playerCamera.LocalSource;
            var shared = render.m_activeSharedRenderParams;
            bool first = playerCamera == CameraManager.Instance.m_firstDrawnCamera;
            tod.EvaluateVisuals(local, shared, first);
            UpdateManager.Instance.DoPerCameraBegin(playerCamera);
            // approx: the LXDraw and ReflectionDraw renderer features (BeforeRenderingGbuffer) run here, right before
            // the camera renders, once this frame's globals and LXProbe injections are in place; see the drivers.
            GGT.Recovery.Rendering.LXDriver.Execute(a_camera);
            GGT.Recovery.Rendering.EnviroReflectionDriver.Execute(a_camera);
        }

        [Restores("Core.Cameras.CameraRenderBind", "EndRendering")]
        public static void CameraRenderBind_EndRendering(CameraRenderBind self, ScriptableRenderContext a_context, Camera a_camera) {
            if (self.m_cameraRef != a_camera) return;
            var render = RenderManager.Instance; // native only null-checks the manager here
        }

        // ================= PlayerEnviro =================
        [Restores("Core.Cameras.PlayerEnviro", "OnDisposed")]
        public static void PlayerEnviro_OnDisposed(PlayerEnviro self, bool a_isQuitting) => self.TearDownEnviro();
        [Restores("Core.Cameras.PlayerEnviro", "OnCleanInternal")]
        public static void PlayerEnviro_OnCleanInternal(PlayerEnviro self) => self.TearDownEnviro();
        [Restores("Core.Cameras.PlayerEnviro", "get_ActiveEnviro")]
        public static EnviroDataSO PlayerEnviro_get_ActiveEnviro(PlayerEnviro self) => PlayerEnviro.__f_m_activeEnviroData(self);

        [Restores("Core.Cameras.PlayerEnviro", "SetEnviro")]
        public static void PlayerEnviro_SetEnviro(PlayerEnviro self, EnviroDataSO a_enviroIn) {
            var enviro = a_enviroIn;
            if (enviro == null) enviro = self.GetDefaultEnvironment();
            if (PlayerEnviro.__f_m_activeEnviroData(self) == enviro) return;
            self.TearDownEnviro();
            PlayerEnviro.__f_m_activeEnviroData(self) = enviro;
            self.RebuildEnviro();
        }

        [Restores("Core.Cameras.PlayerEnviro", "GetDefaultEnvironment")]
        public static EnviroDataSO PlayerEnviro_GetDefaultEnvironment(PlayerEnviro self) {
            var grid = GridManager.Instance.GetActiveGrid(PlayerWrapper_Local.__bf_LocalId(self.LocalSource));
            var levelSO = SingletonManager<Core.Assets.AssetManager>.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid).LevelIndex, null);
            var enviro = levelSO.m_enviro;
            if (enviro != null) return enviro;
            return EnviroManager.Instance.m_defaultEnviro;
        }

        [Restores("Core.Cameras.PlayerEnviro", "OverrideTimeOfDayData")]
        public static void PlayerEnviro_OverrideTimeOfDayData(PlayerEnviro self, TimeOfDayDataSO a_overrideTimeOfDayData) =>
            PlayerEnviro.__f_m_overrideTimeOfDayData(self) = a_overrideTimeOfDayData;

        [Restores("Core.Cameras.PlayerEnviro", "get_ActiveTimeOfDayData")]
        public static TimeOfDayDataSO PlayerEnviro_get_ActiveTimeOfDayData(PlayerEnviro self) {
            var overrideData = PlayerEnviro.__f_m_overrideTimeOfDayData(self);
            if (overrideData != null) return overrideData;
            var tod = TimeOfDayManager.Instance;
            return tod != null ? tod.m_baseTimeOfDayData : null;
        }

        [Restores("Core.Cameras.PlayerEnviro", "TearDownEnviro")]
        public static void PlayerEnviro_TearDownEnviro(PlayerEnviro self) {
            ref var ambient = ref PlayerEnviro.__f_m_ambientFX(self);
            if (ambient != null) { UnityEngine.Object.Destroy(ambient); ambient = null; }
            ref var background = ref PlayerEnviro.__f_m_backgroundSceneBase(self);
            if (background != null) { UnityEngine.Object.Destroy(background); background = null; }
            PlayerEnviro.__f_m_activeEnviroData(self) = null;
            PlayerEnviro.__f_m_overrideTimeOfDayData(self) = null;
        }

        [Restores("Core.Cameras.PlayerEnviro", "RebuildEnviro")]
        public static void PlayerEnviro_RebuildEnviro(PlayerEnviro self) {
            var enviro = PlayerEnviro.__f_m_activeEnviroData(self);
            if (enviro == null) return;
            if (enviro.m_backgroundScenePrefab != null) {
                PlayerEnviro.__f_m_backgroundSceneBase(self) = UnityEngine.Object.Instantiate(enviro.m_backgroundScenePrefab);
                self.BindObjectToCam(PlayerEnviro.__f_m_backgroundSceneBase(self));
            }
            if (enviro.m_ambientFXPrefab != null) {
                PlayerEnviro.__f_m_ambientFX(self) = UnityEngine.Object.Instantiate(enviro.m_ambientFXPrefab);
                self.BindObjectToCam(PlayerEnviro.__f_m_ambientFX(self));
            }
            if (enviro.m_overrideTODSettings != null) self.OverrideTimeOfDayData(enviro.m_overrideTODSettings);
        }

        [Restores("Core.Cameras.PlayerEnviro", "BindObjectToCam")]
        public static void PlayerEnviro_BindObjectToCam(PlayerEnviro self, GameObject a_gameObject) {
            if (a_gameObject == null) return;
            if (!a_gameObject.TryGetComponent<PerCameraDrawingOptions>(out var options)) return;
            options.AddBindToPlayerCamera(PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self)), null);
        }
    }

    public static partial class RestoredCamera {
        // Core.Actors.InputActions.InputActionMapReference (needed by the orbit solver's map enable/disable).
        [Restores("Core.Actors.InputActions.InputActionMapReference", "get_Asset")]
        public static UnityEngine.InputSystem.InputActionAsset InputActionMapReference_get_Asset(ref Core.Actors.InputActions.InputActionMapReference self) =>
            Core.Actors.InputActions.InputActionMapReference.__f_m_asset(ref self);

        [Restores("Core.Actors.InputActions.InputActionMapReference", "get_Map")]
        public static UnityEngine.InputSystem.InputActionMap InputActionMapReference_get_Map(ref Core.Actors.InputActions.InputActionMapReference self) {
            ref var map = ref Core.Actors.InputActions.InputActionMapReference.__f_m_map(ref self);
            if (map != null) return map;
            var asset = Core.Actors.InputActions.InputActionMapReference.__f_m_asset(ref self);
            if (asset == null) return null;
            map = asset.FindActionMap(new Guid(Core.Actors.InputActions.InputActionMapReference.__f_m_mapId(ref self)));
            return map;
        }

        [Restores("Core.Actors.InputActions.InputActionMapReference", "op_Implicit")]
        public static UnityEngine.InputSystem.InputActionMap InputActionMapReference_op_Implicit(Core.Actors.InputActions.InputActionMapReference a_reference) => a_reference.Map;
    }

    public static partial class RestoredCamera {
        public static bool OrbitSolver_PostCameraUpdate(OrbitCameraPreferences.Solver self, float a_deltaTime, Camera a_camera, Transform a_cameraTransform) {
            var offset = self.ScreenOffset;
            bool hasOverride = OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self);
            if (!hasOverride && Core.Tools.Extensions.Vector2Extensions.IsBasically(offset, Vector2.zero)) return false;
            ref float blendTime = ref OrbitCameraPreferences.Solver.__f_m_screenOffsetBlendTime(self);
            if (hasOverride && 0.3f > blendTime) blendTime += a_deltaTime;
            // approx: native then re-frames the camera so the look target sits at the screen offset (two
            // ViewportPointToRay casts against the target plane, blended through CameraBlend.Evaluate, then
            // Transform.set_position). Not restored yet; the PLAYER orbit preset has ScreenOffset (0,0), so
            // only screen-offset overrides (dialogue/UI framing) are affected.
            return false;
        }
    }
}
