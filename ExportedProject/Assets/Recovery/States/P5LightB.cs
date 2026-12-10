using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Enviro;
using Core.GFX;
using Core.GFX.Colours;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GGT.Recovery.States {
    // Pass par5, area "light": camera solver base members, field-initialising constructors and the small
    // global-namespace components of the area. Translated from native code (ISIL + objdump; addresses in comments).
    public static class P5LightB {
        // ==== Core.Cameras.Solvers.CameraSolver (natively empty virtuals) ==========================
        [Restores("Core.Cameras.Solvers.CameraSolver", "ResetInternal")]
        public static void CameraSolver_ResetInternal(CameraSolver self) { }

        [Restores("Core.Cameras.Solvers.CameraSolver", "OnActivateInternal")]
        public static void CameraSolver_OnActivateInternal(CameraSolver self) { }

        [Restores("Core.Cameras.Solvers.CameraSolver", "OnDeactivateInternal")]
        public static void CameraSolver_OnDeactivateInternal(CameraSolver self) { }

        [Restores("Core.Cameras.Solvers.CameraSolver", "CopyInternal")]
        public static void CameraSolver_CopyInternal(CameraSolver self, CameraSolver a_solver) { }

        [Restores("Core.Cameras.Solvers.CameraSolver", "GetActiveListenerType")]
        public static CameraPreferences.AudioListenerType CameraSolver_GetActiveListenerType(CameraSolver self) =>
            CameraPreferences.AudioListenerType.ATTACHED_TO_CAMERA;

        [Restores("Core.Cameras.Solvers.CameraSolver", "OnLevelChanged")]
        public static void CameraSolver_OnLevelChanged(CameraSolver self, LevelData.Level a_level) { }

        [Restores("Core.Cameras.Solvers.CameraSolver", "PostCameraUpdate")]
        public static bool CameraSolver_PostCameraUpdate(CameraSolver self, float a_deltaTime, Camera a_camera, Transform a_cameraTransform) => false;

        [Restores("Core.Cameras.Solvers.CameraSolver`1", "InitInternal")]
        public static void CameraSolverT_InitInternal<T>(CameraSolver<T> self) where T : CameraPreferences { }

        // ==== Core.Cameras.Solvers.CineCameraSolver (natively empty) ===============================
        [Restores("Core.Cameras.Solvers.CineCameraSolver", "OnActivateInternal")]
        public static void CineCameraSolver_OnActivateInternal(CineCameraSolver self) { }

        [Restores("Core.Cameras.Solvers.CineCameraSolver", "OnDeactivateInternal")]
        public static void CineCameraSolver_OnDeactivateInternal(CineCameraSolver self) { }

        [Restores("Core.Cameras.Solvers.CineCameraSolver", "OnLevelChanged")]
        public static void CineCameraSolver_OnLevelChanged(CineCameraSolver self, LevelData.Level a_level) { }

        [Restores("Core.Cameras.Solvers.CineCameraSolver", "CopyInternal")]
        public static void CineCameraSolver_CopyInternal(CineCameraSolver self, CameraSolver a_solver) { }

        [Restores("Core.Cameras.Solvers.CineCameraSolver", "ProcessInput")]
        public static void CineCameraSolver_ProcessInput(CineCameraSolver self, float a_deltaTime) { }

        // ==== Core.Cameras.CameraSolverManager / PlayerEnviro (natively empty) =====================
        [Restores("Core.Cameras.CameraSolverManager", "OnGameExitInternal")]
        public static void CameraSolverManager_OnGameExitInternal(CameraSolverManager self) { }

        [Restores("Core.Cameras.PlayerEnviro", "OnCreated")]
        public static void PlayerEnviro_OnCreated(PlayerEnviro self) { }

        [Restores("Core.Cameras.PlayerEnviro", "TickEnviro")]
        public static void PlayerEnviro_TickEnviro(PlayerEnviro self, float a_deltaTime) { }

        // ==== Core.GFX =============================================================================
        [Restores("Core.GFX.GFXManager", "OnGameExitInternal")]
        public static void GFXManager_OnGameExitInternal(GFXManager self) { }

        [Restores("Core.GFX.GFXManager/SSBNOptions", ".ctor")]
        public static void SSBNOptions_ctor(GFXManager.SSBNOptions self) {
            self.radiiScaler = 0.5f;
        }

        // @ 0x180B371F0
        [Restores("Core.GFX.IconStudioLightingProfileSO", ".ctor")]
        public static void IconStudioLightingProfile_ctor(IconStudioLightingProfileSO self) {
            self.m_sunDirQ = Quaternion.identity;
            self.m_opSunDirQ = Quaternion.identity;
            self.m_sunCol = Color.white;
            self.m_cheapLightCol = Color.white;
            self.m_skyCol = Color.white;
            self.m_enviroLXParams = new Vector4(0.125f, 0.125f, 0f, 0f);
            self.m_horizonCol = Color.white;
        }

        // Swatch is a serialised struct: the setter stores the id, DebugName is Colour.ToString().
        [Restores("Core.GFX.Colours.ColourSwatchCollectionSO/Swatch", "set_ID")]
        public static void Swatch_set_ID(ref ColourSwatchCollectionSO.Swatch self, UID value) {
            ColourSwatchCollectionSO.Swatch.__f_m_id(ref self) = value;
        }

        // @ 0x180B372F0
        [Restores("Core.GFX.Colours.ColourSwatchCollectionSO/Swatch", "get_DebugName")]
        public static string Swatch_get_DebugName(ref ColourSwatchCollectionSO.Swatch self) => self.Colour.ToString();

        // ==== data assets: field initialisers =====================================================
        // Inlined ActorType field initialisers (same three writes as every ActorType-derived .ctor).
        [Restores("CinematicStageActorType", ".ctor")]
        public static void CinematicStageActorType_ctor(CinematicStageActorType self) {
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = ActorType.VisiblityPriority.MEDIUM;
        }

        [Restores("TimeOfDayDataSO", ".ctor")]
        public static void TimeOfDayData_ctor(TimeOfDayDataSO self) {
            self.lightElevationClamp = 0.45f;
            self.lightMovementLerpRange = 1f;
            self.bLightMovementAllowed = true;
            self.fogStartEnd = new Vector2(15f, 40f);
            self.lightCloudReflectDist = 1f;
        }

        [Restores("Core.Enviro.WeatherDataSO", ".ctor")]
        public static void WeatherData_ctor(WeatherDataSO self) {
            self.m_transitionTime = 5f;
        }

        [Restores("IKTarget", ".ctor")]
        public static void IKTarget_ctor(IKTarget self) {
            self.m_blendWeightTarget = 1f;
            self.m_lastBoneMatchRotation = true;
        }

        // RawImage's own initialisers (uv rect, legacy mesh flag) run in the base constructor.
        [Restores("ImageUVTileAspectRatio", ".ctor")]
        public static void ImageUVTileAspectRatio_ctor(ImageUVTileAspectRatio self) {
            self.m_UVAspectRatio = 1f;
        }

        // @ 0x180B2EA10 (code shared with UpdatableObject..ctor)
        [Restores("ActorVisualDynamic/PerCameraDraw", ".ctor")]
        public static void PerCameraDraw_ctor(ActorVisualDynamic.PerCameraDraw self) {
            self.m_handleGroup = new UpdateControllerHandleGroup();
        }

        // ==== CurrentAppType ======================================================================
        [Restores("CurrentAppType", ".cctor")]
        public static void CurrentAppType_cctor() {
            CurrentAppType.AppType = AppTypeEnum.SHOW_DEMO;
        }

        // @ 0x1809DF460: shows the object only for the SKU's app type (or hides it for that type).
        [Restores("CurrentAppTypeShowHide", "Start")]
        public static void CurrentAppTypeShowHide_Start(CurrentAppTypeShowHide self) {
            if (self.m_appType != SingletonManager<GameManager>.Instance.SKU.AppType)
                self.gameObject.SetActive(!self.m_show);
            else
                self.gameObject.SetActive(self.m_show);
        }

        // ==== LocalBoundsModifier =================================================================
        // @ 0x180690F50
        [Restores("LocalBoundsModifier", "Start")]
        public static void LocalBoundsModifier_Start(LocalBoundsModifier self) {
            self.m_rendererRef.localBounds = new Bounds(self.m_boundsCenter, self.m_boundsSize);
        }

        // ==== SplashScreenAnimHook ================================================================
        // @ 0x180817E30
        [Restores("SplashScreenAnimHook", "Start")]
        public static void SplashScreenAnimHook_Start(SplashScreenAnimHook self) {
            UnityEngine.UI.Image image = self.m_imageRef;
            image.material = new Material(image.material);
            self.m_imageRef.SetMaterialDirty();
            self.m_instancedMat = self.m_imageRef.materialForRendering;
            self.m_playSoundRef.Play();
        }

        // @ 0x180817F80
        [Restores("SplashScreenAnimHook", "LateUpdate")]
        public static void SplashScreenAnimHook_LateUpdate(SplashScreenAnimHook self) {
            self.m_instancedMat.SetFloat("_MaskTransitionAlpha", self.m_materialTransitionFade);
            self.m_imageRef.SetMaterialDirty();
        }

        // ==== SetGlobals (renderer feature that queues GlobalsPass) ================================
        // @ 0x180816180
        [Restores("SetGlobals", "Create")]
        public static void SetGlobals_Create(SetGlobals self) {
            self.m_ScriptablePass = new GlobalsPass();
            self.m_ScriptablePass.renderPassEvent = RenderPassEvent.BeforeRendering;
        }

        // @ 0x180816280
        [Restores("SetGlobals", "AddRenderPasses")]
        public static void SetGlobals_AddRenderPasses(SetGlobals self, ScriptableRenderer renderer, ref RenderingData renderingData) {
            renderer.EnqueuePass(self.m_ScriptablePass);
        }

        // ==== OceanClipToGridPerCamera (small members; OnPerCameraBegin is in P5LightC) ============
        [Restores("OceanClipToGridPerCamera", ".cctor")]
        public static void OceanClip_cctor() {
            OceanClipToGridPerCamera.s_clipExtentSV = Shader.PropertyToID("_GridXZExtent");
        }

        // @ 0x180B73260 (code shared with PerCameraDrawingOptions..ctor)
        [Restores("OceanClipToGridPerCamera", ".ctor")]
        public static void OceanClip_ctor(OceanClipToGridPerCamera self) {
            self.m_playerCameraBinds = new Dictionary<int, Func<PlayerCamera, bool>>();
        }

        // @ 0x180B72A90
        [Restores("OceanClipToGridPerCamera", "EnsureMaterial")]
        public static void OceanClip_EnsureMaterial(OceanClipToGridPerCamera self) {
            if (self.m_matInst == null) {
                self.m_matInst = new Material(self.m_oceanMR.sharedMaterial);
                self.m_oceanMR.sharedMaterial = self.m_matInst;
            }
        }
    }
}
