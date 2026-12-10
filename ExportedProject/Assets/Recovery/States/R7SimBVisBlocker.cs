using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Sim;
using Core.Sim.Systems;
using Core.Utils;
using Core.Tools.Extensions;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.VisBlockerSystem (+PerPlayerData): fades a per-player see-through mask in when props block the view between
    // the camera target and the camera. Translated from isil-annotated/VisBlockerSystem*.txt and the objdis output of TickInternal /
    // UpdateVisBlockObjectState (0x180610E10 = Vector3.ClampMagnitude, 0x1805D9AB0 = Vector3.Distance, 0x180575850 = tanf).
    public static class R7SimBVisBlocker {
        const string T = "Core.Sim.Systems.VisBlockerSystem";
        const string PPD = "Core.Sim.Systems.VisBlockerSystem/PerPlayerData";

        static Dictionary<ELocalPlayerId, VisBlockerSystem.PerPlayerData> Dict => VisBlockerSystem.__f_m_perPlayerDataDict();

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(VisBlockerSystem self) {
            VisBlockerSystem.__f_m_visBlockMaskSize(self) = 0.5f;
            VisBlockerSystem.__f_m_visBlockMaskSpeed(self) = 2.5f;
            // base("Visibility Blocking"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Visibility Blocking";
            self.ProfileMarker = new ProfilerMarker("Visibility Blocking System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            VisBlockerSystem.__f_m_perPlayerDataDict() = new Dictionary<ELocalPlayerId, VisBlockerSystem.PerPlayerData>();
            VisBlockerSystem.__f_m_debugDrawAllVisBlock() = false;
            VisBlockerSystem.__f_s_maxTestDistance() = 5;
        }

        // ---------------- per player data ----------------

        [Restores(T, "GetPerPlayerData")]
        public static VisBlockerSystem.PerPlayerData GetPerPlayerData(VisBlockerSystem self, ELocalPlayerId a_playerId) {
            if (Dict.TryGetValue(a_playerId, out VisBlockerSystem.PerPlayerData ppd)) return ppd;
            ppd = new VisBlockerSystem.PerPlayerData(VisBlockerSystem.__f_m_visBlockObjectPrefab(self), a_playerId);
            Dict.Add(a_playerId, ppd);
            return ppd;
        }

        [Restores(T, "TryGetPerPlayerData")]
        public static bool TryGetPerPlayerData(ELocalPlayerId a_playerId, out VisBlockerSystem.PerPlayerData a_outPPD) =>
            Dict.TryGetValue(a_playerId, out a_outPPD);

        [Restores(T, "GetDebugDrawAllVisBlock")]
        public static bool GetDebugDrawAllVisBlock() => VisBlockerSystem.__f_m_debugDrawAllVisBlock();

        [Restores(T, "SetDebugDrawAllVisBlock")]
        public static void SetDebugDrawAllVisBlock(bool a_newVal) => VisBlockerSystem.__f_m_debugDrawAllVisBlock() = a_newVal;

        [Restores(PPD, ".ctor")]
        public static void PPD_Ctor(VisBlockerSystem.PerPlayerData self, GameObject a_visBlockMaskPrefab, ELocalPlayerId a_playerId) {
            GameObject go = UnityEngine.Object.Instantiate(a_visBlockMaskPrefab);
            self.m_visBlockMask = go.GetComponent<VisBlockMask>();
            self.m_visBlockObject = go.transform;
            self.m_TransScaler = 0f;
            VisBlockMask mask = self.m_visBlockMask;
            mask.m_boundPlayerID = a_playerId;
            // Inlined UpdateManager.Add(this, PER_CAMERA_BEGIN).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref mask.HandleGroup.m_perCameraBeginsHandle, mask, updates.m_perCameraBegins);
        }

        [Restores(PPD, "Release")]
        public static void PPD_Release(VisBlockerSystem.PerPlayerData self) {
            VisBlockMask mask = self.m_visBlockMask;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref mask.HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
            GameObject go = self.m_visBlockObject.gameObject;
            if (go) self.m_visBlockObject.gameObject.SafeDestroy();
        }

        // ---------------- lifecycle ----------------

        // No base call natively.
        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(VisBlockerSystem self, bool a_isNewGame) {
            SingletonManager<CameraManager>.Instance.OnActiveCameraMove.AddListener(self.UpdateVisBlockObjectState);
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.AddListener(self.EVENT_OnPlayerLeft);
        }

        // No base call natively.
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(VisBlockerSystem self) {
            foreach (VisBlockerSystem.PerPlayerData ppd in Dict.Values) ppd.Release();
            Dict.Clear();
            SingletonManager<CameraManager>.Instance.OnActiveCameraMove.RemoveListener(self.UpdateVisBlockObjectState);
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.RemoveListener(self.EVENT_OnPlayerLeft);
        }

        [Restores(T, "EVENT_OnPlayerLeft")]
        public static void EVENT_OnPlayerLeft(VisBlockerSystem self, ELocalPlayerId a_actorId) {
            if (!Dict.TryGetValue(a_actorId, out VisBlockerSystem.PerPlayerData ppd)) return;
            ppd.Release();
            Dict.Remove(a_actorId);
        }

        // ---------------- tick ----------------

        // No base call natively.
        [Restores(T, "TickInternal")]
        public static void TickInternal(VisBlockerSystem self) {
            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastUnscaledDelta;
            foreach (PlayerWrapper_Local player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                self.Data.ActorCache.Clear();
                VisBlockerSystem.PerPlayerData ppd = self.GetPerPlayerData(player.LocalId);
                if (!player.m_cameraModule.IsBuildCamera() || VisBlockerSystem.__f_m_debugDrawAllVisBlock()) {
                    PlayerCamera playerCam = player.m_cameraModule;
                    Vector3 target = playerCam.ViewingCameraTargetPosition;
                    Vector3 solverPos = playerCam.Solver.Position;
                    Vector3 toCamera = new Vector3(solverPos.x - target.x, solverPos.y - target.y, solverPos.z - target.z);
                    Vector3 clamped = Vector3.ClampMagnitude(toCamera, VisBlockerSystem.__f_s_maxTestDistance());
                    Vector3 end = new Vector3(target.x + clamped.x, target.y + clamped.y, target.z + clamped.z);
                    GridManager.Grid grid = SingletonManager<GridManager>.Instance.GetActiveGrid(player.LocalId);
                    Vector2Int startCell = ClampedGridCell(grid, target);
                    Vector2Int endCell = ClampedGridCell(grid, end);
                    grid.LineWalkSimple(startCell, endCell, VisBlockerSystem.__f_s_maxTestDistance(), self.FindCellObstruction);
                }
                float scaler = ppd.m_TransScaler;
                float step = self.Data.ActorCache.Count > 0 ? deltaTime : -deltaTime;
                float value = step * VisBlockerSystem.__f_m_visBlockMaskSpeed(self) + scaler;
                ppd.m_TransScaler = value;
                if (0f > value) ppd.m_TransScaler = 0f;
                else if (value > 1f) ppd.m_TransScaler = 1f;
                else ppd.m_TransScaler = value;
            }
        }

        // UnityWorldToGridSpace, FloorToInt on x/z, then clamp each to [0, size - 1] (negative -> 0).
        static Vector2Int ClampedGridCell(GridManager.Grid grid, Vector3 a_world) {
            Vector3 gridSpace = GridHelper.UnityWorldToGridSpace(grid, a_world);
            int x = Mathf.FloorToInt(gridSpace.x);
            int y = Mathf.FloorToInt(gridSpace.z);
            int maxX = grid.Width - 1;
            x = x < 0 ? 0 : (x > maxX ? maxX : x);
            int maxY = grid.Height - 1;
            y = y < 0 ? 0 : (y > maxY ? maxY : y);
            return new Vector2Int(x, y);
        }

        [Restores(T, "IsMaskActiveForPlayer")]
        public static bool IsMaskActiveForPlayer(ELocalPlayerId a_localPlayerId) {
            if (!Dict.TryGetValue(a_localPlayerId, out VisBlockerSystem.PerPlayerData ppd)) return false;
            return ppd.m_TransScaler > 0.001f;
        }

        [Restores(T, "IsAnyMaskActive")]
        public static bool IsAnyMaskActive() {
            if (VisBlockerSystem.__f_m_debugDrawAllVisBlock()) return true;
            foreach (VisBlockerSystem.PerPlayerData ppd in Dict.Values) {
                if (ppd.m_TransScaler > 0.001f) return true;
            }
            return false;
        }

        // Always returns false so the line walk visits every cell; blocking actors are collected into Data.ActorCache.
        // IsBlockingOnCell is inlined natively.
        [Restores(T, "FindCellObstruction")]
        public static bool FindCellObstruction(VisBlockerSystem self, GridManager.Grid a_grid, GridCell a_cell, int a_cellDist) {
            if (a_cellDist <= 0) return false;
            foreach (int actorId in a_cell.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (!VisBlockerModule.Component.Components.TryGet(actorId, out VisBlockerModule.Component blockerC)) continue;
                if (blockerC.Source.m_blockerCellDistance < a_cellDist) continue;
                if (self.IsBlockingOnCell(actor, blockerC, a_cell)) self.Data.ActorCache.Add(actorId);
            }
            return false;
        }

        [Restores(T, "IsBlockingOnCell")]
        public static bool IsBlockingOnCell(VisBlockerSystem self, Actor a_actor, VisBlockerModule.Component a_comp, GridCell a_cell) {
            Vector2Int[] coords = VisBlockerModule.__f_m_visBlockerData(a_comp.Source).m_localCoordinates;
            if (coords == null || coords.Length == 0) return true;
            if (!PositionModule.Component.TryGetGridPosition(a_actor.Id, out Vector2Int gridPos, out _)) return false;
            if (!FootprintModule.Component.Components.TryGet(a_actor.Id, out FootprintModule.Component footprintC)) return false;
            Vector2Int offset = new Vector2Int(a_cell.Coordinates.x - gridPos.x, a_cell.Coordinates.y - gridPos.y);
            Vector2Int local = FootprintModule.Component.RotateCoordAround(offset, -footprintC.LocalRotation, Vector2Int.zero);
            for (int i = 0; i < coords.Length; i++) {
                if (coords[i].x == local.x && coords[i].y == local.y) return true;
            }
            return false;
        }

        [Restores(T, "UpdateVisBlockObjectState")]
        public static void UpdateVisBlockObjectState(VisBlockerSystem self) {
            foreach (PlayerWrapper_Local player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                VisBlockerSystem.PerPlayerData ppd = self.GetPerPlayerData(player.LocalId);
                Camera cam = player.m_cameraModule.Camera;
                Vector3 viewPos = self.GetViewPosOfPlayer(cam, player.ActorId);
                Transform maskTransform = ppd.m_visBlockObject;
                maskTransform.position = viewPos;
                maskTransform.rotation = cam.transform.rotation;
                if (!VisBlockerSystem.__f_m_debugDrawAllVisBlock()) {
                    PlayerCamera playerCam = player.m_cameraModule;
                    PlayerCameraSolver solver = playerCam.Solver;
                    float dist = Vector3.Distance(solver.Position, playerCam.ViewingCameraTargetPosition);
                    if (!(dist > 1e-4f)) dist = 1e-4f;
                    float size = Mathf.Tan(cam.fieldOfView * 0.017453292f * 0.5f) / dist;
                    float inv = 1f - ppd.m_TransScaler;
                    float eased = 1f - inv * inv;
                    size = size * 40f * eased * VisBlockerSystem.__f_m_visBlockMaskSize(self);
                    Vector3 one = Vector3.one;
                    maskTransform.localScale = new Vector3(one.x * size, one.y * size, one.z * size);
                } else {
                    float maskSize = VisBlockerSystem.__f_m_visBlockMaskSize(self);
                    Vector3 one = Vector3.one;
                    maskTransform.localScale = new Vector3(one.x * maskSize * 64f, one.y * maskSize * 64f, one.z * maskSize * 64f);
                }
            }
        }

        [Restores(T, "GetViewPosOfPlayer")]
        public static Vector3 GetViewPosOfPlayer(VisBlockerSystem self, Camera cam, int playerId) {
            if (PositionModule.Component.Components.TryGet(playerId, out PositionModule.Component posC)) {
                Vector3 world = posC.UnityWorldPosition;
                Vector3 viewport = cam.WorldToViewportPoint(world, Camera.MonoOrStereoscopicEye.Mono);
                if (viewport.z > 0f) {
                    float near = cam.nearClipPlane + 0.001f;
                    return cam.ViewportToWorldPoint(new Vector3(viewport.x, viewport.y, near), Camera.MonoOrStereoscopicEye.Mono);
                }
            }
            Vector3 camPos = cam.transform.position;
            Vector3 forward = cam.transform.forward;
            float d = cam.nearClipPlane + 0.001f;
            return new Vector3(d * forward.x + camPos.x, d * forward.y + camPos.y, d * forward.z + camPos.z);
        }
    }
}
