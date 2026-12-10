using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Assets;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Commands;
using Core.Grids;
using Core.Input;
using Core.Input.Wrapper;
using Core.Level;
using Core.Map;
using Core.Options;
using Core.Saving;
using Core.UI;
using Core.UI.Menus.PlaceStructure;
using Core.UISelection;
using UnityEngine;
using UnityEngine.InputSystem;
using EState = Core.UI.UIBehaviour.EState;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.Menus {
    // UIMenu_PlaceStructure (ISIL UIMenu_PlaceStructure.txt + objdis for every float path).
    // Fields: +0xD8 m_inventory, +0xE0 m_moveAxisReference, +0xE8 m_cursor, +0xF0 m_moveSpeedRange, +0xF8 MaxScrollSpeed,
    // +0xFC ScrollScreenBounds, +0x108 m_cameraSolver, +0x110 m_prevControllerType, +0x114 m_prevZoom, +0x118 m_prevMousePos,
    // +0x120 m_cursorScreenPos, +0x128 m_cameraTargetPosition, +0x134 m_cursorTargetPosition, +0x144 m_edgeScrollDirection.
    // ITargetableCamera interface slots: 0 PauseInput, 1 SetWorldTarget, 2 get_Zoom.
    // 0x1805D9940 = Mathf.Approximately, 0x1806BC5F0 = Mouse.get_current, 0x180611300 = Vector3.magnitude.
    public static class R9PlaceMenu {
        const string T = "Core.UI.Menus.PlaceStructure.UIMenu_PlaceStructure";
        const InputManager.EControlType MKB = InputManager.EControlType.MKB;

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PlaceStructure self) {
            self.MaxScrollSpeed = 4f;
            self.ScrollScreenBounds = new Vector2(100f, 100f);
        }

        [Restores(T, "get_CanPause")]
        public static bool get_CanPause(UIMenu_PlaceStructure self) {
            return false;
        }

        [Restores(T, "get_CameraName")]
        public static string get_CameraName(UIMenu_PlaceStructure self) {
            GridManager.Grid grid = GridManager.Instance[self.OwnerPlayerId];
            int level = grid.Level.LevelIndex;
            LevelData data = AssetManager.Instance.GetLevelSOByLevelIndex(level, null);
            if (data.TryGetCustomCamera(out string custom)) return custom;
            return PlayerCamera.s_buildCameraID;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PlaceStructure self, bool a_saveDesiredState) {
            CameraSolver pushed = null;
            self.__base_OnActivateInternal(a_saveDesiredState); // ActionMapMenu.OnActivateInternal, inlined
            MoveableModule.Component moveC = MoveableModule.Component.Components.Get(self.OwnerPlayer.ActorId);
            moveC.ClearMovement();
            moveC.Commit(true);
            PlayerCamera playerCamera = self.GetPlayerCamera();
            PlayerCameraSolver solver = playerCamera.Solver;
            string cameraName = self.CameraName;
            // inlined PlayerCameraSolver.TryPushSolver(name, out solver, CameraTransition.EaseInOut_1)
            if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(cameraName, out pushed))
                solver.PushSolver(pushed, CameraTransition.EaseInOut_1);
            if (self.m_moveAxisReference != null && self.m_moveAxisReference.action != null)
                self.OwnerPlayer.GetAction(self.m_moveAxisReference).Enable();
            PosC posC = PosC.Components.Get(self.OwnerActorId);
            PosC.LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            Vector3 world = levelPos.WorldPosition; // inlined (rotation == 0 ? raw : rotated)
            Vector3 gridPos = new Vector3(world.x, 0f, world.z);
            self.m_inventory.SetPosition(gridPos, levelPos.Level);
            GridManager.Grid grid = GridManager.Instance[self.OwnerPlayerId];
            Vector3 unityPos = GridHelper.GridToUnityWorldSpace(grid, gridPos);
            Vector3 screen = playerCamera.Camera.WorldToScreenPoint(unityPos);
            if (self.OwnerPlayer.ActiveControllerType == MKB) {
                InputManager.Instance.MouseModule.RefreshCursor();
                Mouse.current.WarpCursorPosition(new Vector2(screen.x, screen.y));
            }
            self.m_prevControllerType = self.OwnerPlayer.ActiveControllerType;
            self.m_cameraSolver = pushed as ITargetableCamera;
            if (self.m_cameraSolver != null) self.m_cameraSolver.SetWorldTarget(unityPos);
            self.m_cameraTargetPosition = unityPos;
            self.m_cursorTargetPosition = unityPos;
            self.m_prevMousePos = new Vector2(screen.x, screen.y);
            self.m_cursorScreenPos = new Vector2(screen.x, screen.y);
            LoadSaveManager.Instance.m_saveOnExit = true;
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PlaceStructure self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // ActionMapMenu.OnDeactivateInternal, inlined
            PlayerCameraSolver solver = self.GetPlayerCamera().Solver;
            string cameraName = self.CameraName;
            // inlined PlayerCameraSolver.TryPopSolver(name, CameraTransition.Cut)
            if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(cameraName, out CameraSolver active))
                solver.PopSolver(active, CameraTransition.Cut);
            if (!self.m_isDestroyed)
                MapManager.Instance.GetPlayerDrawResources(self.OwnerPlayerId); // result unused natively
            if (self.m_moveAxisReference != null && self.m_moveAxisReference.action != null)
                self.OwnerPlayer.GetAction(self.m_moveAxisReference).Disable();
            CMD_MarkAsSeen.SendPendingSeen(self.OwnerActorId);
        }

        [Restores(T, "OnHideForScreenshot")]
        public static void OnHideForScreenshot(UIMenu_PlaceStructure self, bool a_isHidden) {
            self.m_inventory.ValidVisual.gameObject.SetActive(!a_isHidden);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PlaceStructure self) {
            self.__base_RegisterEventsInternal();
            CameraManager.Instance.OnActiveCameraMove.AddListener(self.EVENT_OnActiveCameraMove);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PlaceStructure self) {
            self.__base_DeregisterEventsInternal();
            CameraManager.Instance.OnActiveCameraMove.RemoveListener(self.EVENT_OnActiveCameraMove); // inlined
        }

        [Restores(T, "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(UIMenu_PlaceStructure self, InputAction.CallbackContext a_obj) {
            if (self.m_focus == EState.True) {
                if (self.m_inventory.m_activeMode.TryCancel())
                    return self.TryClose();
            }
            return false;
        }

        [Restores(T, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIMenu_PlaceStructure self, float a_deltaTime) {
            self.__base_DoUpdateInternal(a_deltaTime);
            if (self.m_focus == EState.True && !self.m_inventory.Paused)
                self.RefreshPosition(a_deltaTime);
        }

        [Restores(T, "PauseCamera")]
        public static void PauseCamera(UIMenu_PlaceStructure self, bool a_pause) {
            self.m_cameraSolver.PauseInput(a_pause);
        }

        [Restores(T, "JumpCursorTo")]
        public static void JumpCursorTo(UIMenu_PlaceStructure self, Vector3 a_unityPosition) {
            Vector3 screen = self.GetPlayerCamera().Camera.WorldToScreenPoint(a_unityPosition);
            if (self.m_prevControllerType == MKB) {
                self.m_cursorScreenPos = new Vector2(screen.x, screen.y);
                Mouse.current.WarpCursorPosition(new Vector2(screen.x, screen.y));
            }
        }

        [Restores(T, "SetWorldTarget")]
        public static void SetWorldTarget(UIMenu_PlaceStructure self, Vector3 a_target, bool a_andUpdateCamera) {
            self.m_cameraTargetPosition = a_target;
            self.m_cursorTargetPosition = a_target;
            if (a_andUpdateCamera) self.m_cameraSolver.SetWorldTarget(a_target);
        }

        [Restores(T, "RefreshPosition")]
        public static void RefreshPosition(UIMenu_PlaceStructure self, float a_deltaTime) {
            // PlayerInput +0x9C m_InputActive (inputIsActive is a plain read of it); native returns when it is false
            if (!PlayerWrapper_Local.__bf_PlayerInput(self.OwnerPlayer).inputIsActive) return;
            bool zoomChanged = !Mathf.Approximately(self.m_prevZoom, self.m_cameraSolver.Zoom);
            self.m_prevZoom = self.m_cameraSolver.Zoom;
            Vector2 move = self.OwnerPlayer.GetAction(self.m_moveAxisReference).ReadValue<Vector2>();
            bool moved = !Mathf.Approximately(0f, move.x) || !Mathf.Approximately(0f, move.y);
            if (zoomChanged || moved) {
                move = CameraManager.Instance.OrientInputToCameraDirection(self.OwnerPlayerId, move);
                float setting = GameOptions.Options.GetOption(EOptionsKeys.camera_move_speed, 0f);
                float speed = self.m_moveSpeedRange.Evaluate(setting) * a_deltaTime;
                self.m_cameraTargetPosition.x = speed * move.x + self.m_cameraTargetPosition.x;
                self.m_cameraTargetPosition.z = speed * move.y + self.m_cameraTargetPosition.z;
            }
            self.ProcessEdgeScroll(a_deltaTime); // inlined
            self.ClampCameraBounds(GridManager.Instance[self.OwnerPlayerId]);
            self.m_prevControllerType = self.OwnerPlayer.ActiveControllerType;
            self.m_cameraSolver.SetWorldTarget(self.m_cameraTargetPosition);
        }

        [Restores(T, "EVENT_OnActiveCameraMove")]
        public static void EVENT_OnActiveCameraMove(UIMenu_PlaceStructure self) {
            PosC posC = PosC.Components.Get(self.OwnerActorId);
            GridManager.Grid grid = GridManager.Instance[self.OwnerPlayerId];
            PlayerCamera playerCamera = self.GetPlayerCamera();
            self.TrySetCursorPosition(playerCamera, out bool cursorPositionChanged);
            self.TryEdgeScroll(playerCamera);
            self.ClampCameraBounds(grid);
            UIMenu_PlaceStructure.TryProject(playerCamera.Camera, self.m_cursorScreenPos, ref self.m_cursorTargetPosition);
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, self.m_cursorTargetPosition);
            self.m_inventory.SetPosition(gridPos, PosC.__f_m_levelPosition(ref posC).Level);
            self.m_cursor.gameObject.SetActive(self.m_prevControllerType != MKB);
            RectTransform container = self.Stack.m_container;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(container, self.m_cursorScreenPos, null, out Vector2 local);
            self.m_cursor.anchoredPosition = local;
        }

        [Restores(T, "OnDrawGizmos")]
        public static void OnDrawGizmos(UIMenu_PlaceStructure self) {
            Gizmos.color = new Color(0.99f, 1f, 0.96f, 1f);
            Gizmos.DrawWireSphere(self.m_cursorTargetPosition, 0.1f);
        }

        [Restores(T, "TryProject")]
        public static bool TryProject(Camera a_camera, Vector2 a_screenPoint, ref Vector3 a_result) {
            Ray ray = a_camera.ScreenPointToRay(a_screenPoint);
            Plane plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float enter)) { // inlined
                a_result = ray.GetPoint(enter);
                return true;
            }
            return false;
        }

        [Restores(T, "TrySetCursorPosition")]
        public static void TrySetCursorPosition(UIMenu_PlaceStructure self, PlayerCamera a_camera, out bool a_cursorPositionChanged) {
            Vector2 prev = self.m_cursorScreenPos;
            Vector2 pos;
            if (self.OwnerPlayer.ActiveControllerType != MKB) {
                Vector3 centre = a_camera.Camera.ViewportToScreenPoint(new Vector3(0.5f, 0.5f, 0f));
                pos = new Vector2(centre.x, centre.y);
            } else if (self.m_prevControllerType == MKB) {
                pos = Mouse.current.position.ReadValue();
            } else {
                Vector3 screen = a_camera.Camera.WorldToScreenPoint(self.m_cursorTargetPosition);
                Mouse.current.WarpCursorPosition(new Vector2(screen.x, screen.y));
                pos = new Vector2(screen.x, screen.y);
            }
            self.m_cursorScreenPos = pos;
            // native compares the previous position against 0 (not against the new one)
            a_cursorPositionChanged = !Mathf.Approximately(0f, prev.x) || !Mathf.Approximately(0f, prev.y);
        }

        [Restores(T, "TryEdgeScroll")]
        public static void TryEdgeScroll(UIMenu_PlaceStructure self, PlayerCamera a_playerCamera) {
            self.m_edgeScrollDirection = Vector3.zero;
            if (!Application.isFocused) return;
            if (SelectionManager.Instance.Get(self.OwnerPlayerId).WasMouseBlockedLastFrame) return;
            if (self.OwnerPlayer.ActiveControllerType != MKB) return;
            if (GameOptions.Options.GetOption(EOptionsKeys.camera_edge_scroll, 1) != 1) return;
            Vector2 mouse = Mouse.current.position.ReadValue();
            Plane plane = new Plane(Vector3.up, Vector3.zero);
            Ray ray = a_playerCamera.Camera.ScreenPointToRay(new Vector3(mouse.x, mouse.y, 0f));
            if (!plane.Raycast(ray, out float enter)) return;
            Vector3 worldMouse = ray.GetPoint(enter);
            Camera camera = a_playerCamera.Camera;
            Vector3 viewport = camera.WorldToViewportPoint(worldMouse);
            float boundsX = self.ScrollScreenBounds.x / camera.pixelWidth;
            float boundsY = self.ScrollScreenBounds.y / camera.pixelHeight;
            float clampedX = Mathf.Clamp(viewport.x, boundsX, (1f - (boundsX + boundsX)) + boundsX);
            float clampedY = Mathf.Clamp(viewport.y, boundsY, (1f - (boundsY + boundsY)) + boundsY);
            if (viewport == new Vector3(clampedX, clampedY, viewport.z)) return;
            Ray clampedRay = camera.ViewportPointToRay(new Vector3(clampedX, clampedY, 0f));
            if (!plane.Raycast(clampedRay, out float clampedEnter)) return;
            Vector3 edge = clampedRay.GetPoint(clampedEnter);
            self.m_edgeScrollDirection = (edge - self.m_cameraTargetPosition).normalized;
            self.m_cursorTargetPosition = edge;
        }

        [Restores(T, "ProcessEdgeScroll")]
        public static void ProcessEdgeScroll(UIMenu_PlaceStructure self, float a_deltaTime) {
            self.m_cameraTargetPosition = self.m_edgeScrollDirection * (a_deltaTime * self.MaxScrollSpeed) + self.m_cameraTargetPosition;
        }

        [Restores(T, "ClampCameraBounds")]
        public static void ClampCameraBounds(UIMenu_PlaceStructure self, GridManager.Grid a_grid) {
            RectInt border = GridManager.Instance.TryGetLevelData(a_grid.Level, out LevelData data)
                ? data.m_buildModeCameraBorderBounds : default(RectInt);
            a_grid.TryGetCellAtCoord(new Vector2Int(0, 0), out GridCell minCell);
            a_grid.TryGetCellAtCoord(new Vector2Int(a_grid.Width - 1, a_grid.Height - 1), out GridCell maxCell);
            Vector3 min = GridHelper.GridToUnityWorldSpace(a_grid, minCell.WorldPosition);
            Vector3 max = GridHelper.GridToUnityWorldSpace(a_grid, maxCell.WorldPosition);
            float maxX = (max.x + 0.9f) - border.width;
            float maxZ = (max.z + 0.9f) - border.height;
            self.m_cameraTargetPosition.x = Mathf.Clamp(self.m_cameraTargetPosition.x, border.xMin + min.x, maxX);
            self.m_cameraTargetPosition.z = Mathf.Clamp(self.m_cameraTargetPosition.z, border.yMin + min.z, maxZ);
        }
    }
}
