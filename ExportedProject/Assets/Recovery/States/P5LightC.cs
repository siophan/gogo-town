using System;
using System.Collections.Generic;
using Core.Cameras;
using Core.GFX;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GGT.Recovery.States {
    // Pass par5, area "light": SharedRenderParamsSO.BindGlobals (per-camera global shader values), the ocean
    // clip-to-grid component and the GFXManager option handlers. Translated from Ghidra pseudocode.
    public static class P5LightC {
        // ==== SharedRenderParamsSO ================================================================
        // @ 0x180822100: time-of-day colours, fog ranges, time, player mask and view size for one camera.
        [Restores("SharedRenderParamsSO", "BindGlobals")]
        public static void SharedRenderParams_BindGlobals(SharedRenderParamsSO self, RasterCommandBuffer a_cmd, Camera a_camera) {
            if (PlayerCamera.__f_m_PlayerCameraLookup().TryGetValue(a_camera, out PlayerCamera playerCamera)) {
                a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_FadePosition, PlayerCamera.__f_m_placementPosition(playerCamera));
            }
            a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_RealSunDir, self.m_timeOfDayParams.realSunDirV3);
            a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_SunDir, self.m_timeOfDayParams.sunDirV3);
            a_cmd.SetGlobalColor(SharedRenderParamsSO.s_SV_SunColor, self.m_timeOfDayParams.sunCol);
            a_cmd.SetGlobalColor(SharedRenderParamsSO.s_SV_CheapLightColor, self.m_timeOfDayParams.cheapLightCol);
            a_cmd.SetGlobalColor(SharedRenderParamsSO.s_SV_SkyColor, self.m_timeOfDayParams.skyCol);
            a_cmd.SetGlobalColor(SharedRenderParamsSO.s_SV_HorizonColor, self.m_timeOfDayParams.horizonCol);
            a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_LightPackedParams, self.m_timeOfDayParams.packedParams);

            Vector4 fogRanges = Vector4.zero;
            fogRanges.x = -1f / (RenderSettings.fogEndDistance - RenderSettings.fogStartDistance);
            fogRanges.y = RenderSettings.fogEndDistance / (RenderSettings.fogEndDistance - RenderSettings.fogStartDistance);
            a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_FogRanges, fogRanges);

            int unscaledTimeId = SharedRenderParamsSO.s_SV_UnscaledTime;
            float unscaledTime;
            if (SingletonManager<TimeManager>.Instance != null) unscaledTime = SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart;
            else unscaledTime = Time.unscaledTime;
            a_cmd.SetGlobalFloat(unscaledTimeId, unscaledTime);

            // RenderManager.GetPlayerVisMask(int) inlined: ids 1..4 index the mask table, anything else is all-ones.
            int playerId = (int)self.m_playerID;
            int visMaskId = SharedRenderParamsSO.s_SV_PlayerVisMask;
            Vector4 visMask;
            if (playerId == 1) visMask = RenderManager.s_playerVisMask[0];
            else if (playerId == 2) visMask = RenderManager.s_playerVisMask[1];
            else if (playerId == 3) visMask = RenderManager.s_playerVisMask[2];
            else if (playerId == 4) visMask = RenderManager.s_playerVisMask[3];
            else visMask = Vector4.one;
            a_cmd.SetGlobalVector(visMaskId, visMask);

            self.m_playerViewParams.x = a_camera.pixelWidth;
            int pixelHeight = a_camera.pixelHeight;
            self.m_playerViewParams.y = pixelHeight;
            self.m_playerViewParams.z = (float)pixelHeight / self.m_playerViewParams.x;
            a_cmd.SetGlobalVector(SharedRenderParamsSO.s_SV_PlayerViewParams, self.m_playerViewParams);
        }

        // ==== OceanClipToGridPerCamera ============================================================
        // @ 0x180B72C20: clips the ocean mesh to the active grid of the camera's player.
        [Restores("OceanClipToGridPerCamera", "OnPerCameraBegin")]
        public static void OceanClip_OnPerCameraBegin(OceanClipToGridPerCamera self, PlayerCamera a_playerCamera) {
            // approx: inlined PerCameraDrawingOptions.OnPerCameraBegin (same statements as the restored base method)
            self.__base_OnPerCameraBegin(a_playerCamera);
            PlayerWrapper_Local localSource = a_playerCamera.LocalSource;
            if (localSource == null) return;
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            if (gridManager == null) return;
            if (!gridManager.m_activeGrids.TryGetValue(localSource.LocalId, out GridManager.Grid grid)) return;
            Vector3 worldOffset = gridManager.m_worldOffsets[Grid2D.__f_m_level(grid)];
            float minX = worldOffset.x + 0.5f;
            float minZ = worldOffset.z + 0.5f;
            float maxX = (float)grid.Width + worldOffset.x - 0.5f;
            float maxZ = (float)grid.Height + worldOffset.z - 0.5f;
            if (self.m_matInst == null) {
                self.m_matInst = new Material(self.m_oceanMR.sharedMaterial);
                self.m_oceanMR.sharedMaterial = self.m_matInst;
            }
            self.m_matInst.SetVector(OceanClipToGridPerCamera.s_clipExtentSV, new Vector4(minX, minZ, maxX, maxZ));
        }

        // ==== Core.GFX.GFXManager: option callbacks ================================================
        // @ 0x180B34820
        [Restores("Core.GFX.GFXManager", "OnLODChange")]
        public static void GFXManager_OnLODChange(GFXManager self, EOptionsKeys obj) {
            int quality = GameOptions.Options.GetOption(EOptionsKeys.lodquality, 2);
            if (quality == 0) { QualitySettings.lodBias = 0.2f; return; }
            if (quality == 1) { QualitySettings.lodBias = 0.5f; return; }
            if (quality == 2) { QualitySettings.lodBias = 1f; return; }
            QualitySettings.lodBias = 4f;
        }

        // @ 0x180B34920
        [Restores("Core.GFX.GFXManager", "OnShadowChange")]
        public static void GFXManager_OnShadowChange(GFXManager self, EOptionsKeys obj) {
            int quality = GameOptions.Options.GetOption(EOptionsKeys.shadowquality, 4);
            UniversalRenderPipelineAsset pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            float shadowDistance;
            if (quality == 0) {
                shadowDistance = 0f;
            } else {
                if (quality == 1 || quality == 2) pipeline.mainLightShadowmapResolution = 1024;
                else if (quality == 3) pipeline.mainLightShadowmapResolution = 2048;
                else pipeline.mainLightShadowmapResolution = 4096;
                pipeline.shadowCascadeCount = 1;
                shadowDistance = 25f;
            }
            pipeline.shadowDistance = shadowDistance;
            if (SingletonManager<TimeOfDayManager>.Instance != null) SingletonManager<TimeOfDayManager>.Instance.UpdateShadowQuality();
        }

        // @ 0x180B34B70
        [Restores("Core.GFX.GFXManager", "OnLightingChange")]
        public static void GFXManager_OnLightingChange(GFXManager self, EOptionsKeys obj) {
            int quality = GameOptions.Options.GetOption(EOptionsKeys.lightingquality, 3);
            Shader.SetKeyword(GFXManager.s_lightQualityLowKW, quality == 0);
            Shader.SetKeyword(GFXManager.s_lightQualityMediumKW, quality == 1);
            Shader.SetKeyword(GFXManager.s_lightQualityHighKW, quality == 2);
            Shader.SetKeyword(GFXManager.s_lightQualityUltraKW, quality == 3);
        }

        // @ 0x180B34DB0
        [Restores("Core.GFX.GFXManager", "OnSSBNChange")]
        public static void GFXManager_OnSSBNChange(GFXManager self, EOptionsKeys obj) {
            int quality = GameOptions.Options.GetOption(EOptionsKeys.SSBNquality, 3);
            switch (quality) {
                case 0:
                    self.m_ssbnOptions.bEnabled = false;
                    self.m_ssbnOptions.bDownsampled = true;
                    self.m_ssbnOptions.sampleType = SSBNSettings.AOSampleOption.Low;
                    break;
                case 1:
                    self.m_ssbnOptions.bEnabled = true;
                    self.m_ssbnOptions.bDownsampled = true;
                    self.m_ssbnOptions.sampleType = SSBNSettings.AOSampleOption.Low;
                    break;
                case 2:
                    self.m_ssbnOptions.bEnabled = true;
                    self.m_ssbnOptions.bDownsampled = true;
                    self.m_ssbnOptions.sampleType = SSBNSettings.AOSampleOption.High;
                    break;
                case 3:
                    self.m_ssbnOptions.bEnabled = true;
                    self.m_ssbnOptions.bDownsampled = false;
                    self.m_ssbnOptions.sampleType = SSBNSettings.AOSampleOption.High;
                    break;
                case 4:
                    self.m_ssbnOptions.bEnabled = true;
                    self.m_ssbnOptions.bDownsampled = false;
                    self.m_ssbnOptions.sampleType = SSBNSettings.AOSampleOption.High;
                    self.m_ssbnOptions.radiiScaler = 1f;
                    return;
                default:
                    return;
            }
            self.m_ssbnOptions.radiiScaler = 0.5f;
        }

        // @ 0x180B34F50
        [Restores("Core.GFX.GFXManager", "OnAAChange")]
        public static void GFXManager_OnAAChange(GFXManager self, EOptionsKeys obj) {
            int quality = GameOptions.Options.GetOption(EOptionsKeys.antialiasing, 3);
            SingletonManager<CameraManager>.Instance.UpdateAAMode();
            Shader.SetKeyword(GFXManager.s_AAQualityMediumKW, quality == 2);
            Shader.SetKeyword(GFXManager.s_AAQualityHighKW, quality == 3);
        }

        // @ 0x180B35470
        [Restores("Core.GFX.GFXManager", "OnResolutionChange")]
        public static void GFXManager_OnResolutionChange(GFXManager self, EOptionsKeys obj) {
            int resolutionIndex = GameOptions.Options.GetOption(EOptionsKeys.resolution, 0);
            int screenMode = GameOptions.Options.GetOption(EOptionsKeys.screen_mode, 0);
            Vector2Int[] resolutions = GFXManager.GetResolutionArray();
            if (resolutionIndex < 0) return;
            if (resolutionIndex >= resolutions.Length) return;
            Vector2Int resolution = resolutions[resolutionIndex];
            FullScreenMode mode;
            if (screenMode == 0) mode = FullScreenMode.ExclusiveFullScreen;
            else if (screenMode == 1) mode = FullScreenMode.Windowed;
            else mode = FullScreenMode.FullScreenWindow;
            FullScreenMode currentMode = Screen.fullScreenMode;
            Resolution current = Screen.currentResolution;
            if (current.width != resolution.x || current.height != resolution.y || currentMode != mode)
                Screen.SetResolution(resolution.x, resolution.y, mode);
        }
    }
}
