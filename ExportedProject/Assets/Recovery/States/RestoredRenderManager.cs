using Core.Cameras;
using Core.Input.Wrapper;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States {
    // RenderManager: owns the base SharedRenderParamsSO and tracks which per-player copy is active
    // while a camera renders. Its InitInternal was a placeholder, so the singleton never bound.
    public static class RestoredRenderManager {
        [Restores("Core.Managers.Common.RenderManager", ".cctor")]
        public static void Cctor() {
            RenderManager.s_playerVisMask = new[] {
                new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 0f),
                new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, 0f, 0f, 1f),
            };
        }

        [Restores("Core.Managers.Common.RenderManager", "InitInternal")]
        public static void InitInternal(RenderManager self) {
            self.__base_InitInternal();
            self.m_activeSharedRenderParams = self.m_sharedRenderParamsBase;
        }

        [Restores("Core.Managers.Common.RenderManager", "OnGameStart")]
        public static void OnGameStart(RenderManager self, bool a_isNewGame) => self.__base_OnGameStart(a_isNewGame);

        [Restores("Core.Managers.Common.RenderManager", "DisposeInternal")]
        public static void DisposeInternal(RenderManager self) => self.__base_DisposeInternal();

        [Restores("Core.Managers.Common.RenderManager", "GetActiveSharedRenderParams")]
        public static SharedRenderParamsSO GetActiveSharedRenderParams() {
            var instance = RenderManager.Instance;
            return instance != null ? instance.m_activeSharedRenderParams : null;
        }

        [Restores("Core.Managers.Common.RenderManager", "GetBaseSharedRenderParams")]
        public static SharedRenderParamsSO GetBaseSharedRenderParams() {
            var instance = RenderManager.Instance;
            return instance != null ? instance.m_sharedRenderParamsBase : null;
        }

        [Restores("Core.Managers.Common.RenderManager", "SetActiveSharedRenderParams")]
        public static void SetActiveSharedRenderParams(RenderManager self, SharedRenderParamsSO a_sharedParams) =>
            self.m_activeSharedRenderParams = a_sharedParams;

        [Restores("Core.Managers.Common.RenderManager", "CreateSharedRenderParamsInstance")]
        public static SharedRenderParamsSO CreateSharedRenderParamsInstance(RenderManager self, ELocalPlayerId a_playerID) {
            var instance = Object.Instantiate(self.m_sharedRenderParamsBase);
            instance.m_playerID = a_playerID;
            return instance;
        }

        [Restores("Core.Managers.Common.RenderManager", "GetPlayerVisMask")]
        public static Vector4 GetPlayerVisMask(int a_playerId) {
            if (a_playerId >= 1 && a_playerId <= 4) return RenderManager.s_playerVisMask[a_playerId - 1];
            return Vector4.one;
        }

        [Restores("Core.Managers.Common.RenderManager", "NotifyCameraBeginRender")]
        public static void NotifyCameraBeginRender(RenderManager self, PlayerCamera a_playerCamera) {
            self.m_activeSharedRenderParams = PlayerCamera.__f_m_sharedRenderParamsInstance(a_playerCamera);
            var timeOfDay = TimeOfDayManager.Instance;
            bool first = a_playerCamera == CameraManager.Instance.m_firstDrawnCamera;
            timeOfDay.EvaluateVisuals(a_playerCamera.LocalSource, self.m_activeSharedRenderParams, first);
            UpdateManager.Instance.DoPerCameraBegin(a_playerCamera);
        }
    }
}
