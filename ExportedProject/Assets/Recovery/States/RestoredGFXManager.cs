using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Core.Cameras;
using Core.GFX;
using Core.Options;
using UnityEngine;
using UnityEngine.Rendering;

namespace GGT.Recovery.States {
    // GFXManager start-up (singleton bind, frame-sync timer, quality keywords), renderer-feature cache,
    // frame-rate mode and its GFXSyncTimer, translated from native code. The quality option handlers
    // (OnShadowChange, OnLightingChange, OnAAChange, OnLODChange, OnSSBNChange, OnResolutionChange) are still
    // placeholders: BootGraphics.Apply stands in for them.
    public static class RestoredGFXManager {
        // m_featureCache is Dictionary<Type, ScriptableRendererFeature>; GGT.Recovery does not reference URP,
        // so the field is only touched through reflection.
        static readonly FieldInfo s_featureCache = typeof(GFXManager).GetField("m_featureCache",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        [Restores("Core.GFX.GFXManager", ".ctor")]
        public static void Ctor(GFXManager self) {
            s_featureCache.SetValue(self, Activator.CreateInstance(s_featureCache.FieldType));
            self.m_ssbnOptions = new GFXManager.SSBNOptions { radiiScaler = 0.5f };
        }

        [Restores("Core.GFX.GFXManager", "InitInternal")]
        public static void InitInternal(GFXManager self) {
            self.__base_InitInternal();
            ((IDictionary)s_featureCache.GetValue(self)).Clear();
            self.m_gfxSyncTimer = new GFXManager.GFXSyncTimer();
            GFXManager.s_AAQualityMediumKW = GlobalKeyword.Create("AAQUALITY_MEDIUM");
            GFXManager.s_AAQualityHighKW = GlobalKeyword.Create("AAQUALITY_HIGH");
            GFXManager.s_lightQualityLowKW = GlobalKeyword.Create("LIGHTQUALITY_LOW");
            GFXManager.s_lightQualityMediumKW = GlobalKeyword.Create("LIGHTQUALITY_MEDIUM");
            GFXManager.s_lightQualityHighKW = GlobalKeyword.Create("LIGHTQUALITY_HIGH");
            GFXManager.s_lightQualityUltraKW = GlobalKeyword.Create("LIGHTQUALITY_ULTRA");
        }

        [Restores("Core.GFX.GFXManager", ".cctor")]
        public static void Cctor() {
            GFXManager.MIN_RES_WIDTH = 1024;
            GFXManager.MIN_RES_HEIGHT = 720;
        }

        [Restores("Core.GFX.GFXManager", "PostInitInternal")]
        public static void PostInitInternal(GFXManager self) {
            self.ApplyFrameRateMode(GFXManager.EFrameRateMode.UNCAPPED);
            self.OnFrameRateChange((EOptionsKeys)68);
        }

        // EOptionsKeys 68: frame-rate mode option
        [Restores("Core.GFX.GFXManager", "OnFrameRateChange")]
        public static void OnFrameRateChange(GFXManager self, EOptionsKeys obj) =>
            self.ApplyFrameRateMode((GFXManager.EFrameRateMode)GameOptions.Options.GetOption((EOptionsKeys)68, 2));

        [Restores("Core.GFX.GFXManager", "ApplyFrameRateMode")]
        public static void ApplyFrameRateMode(GFXManager self, GFXManager.EFrameRateMode a_frameRateMode) {
            QualitySettings.maxQueuedFrames = 2;
            switch (a_frameRateMode) {
                case GFXManager.EFrameRateMode.UNCAPPED:
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    break;
                case GFXManager.EFrameRateMode.DISPLAY_LIMITED:
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
                    break;
                case GFXManager.EFrameRateMode.VSYNC:
                    QualitySettings.vSyncCount = 1;
                    Application.targetFrameRate = -1;
                    break;
            }
        }

        // ---- renderer-feature cache. Every type involved (UniversalAdditionalCameraData, ScriptableRenderer,
        // ScriptableRendererFeature) lives in URP, which GGT.Recovery does not reference: reflection only. ----
        static MethodInfo s_getCameraData;
        static PropertyInfo s_scriptableRenderer, s_rendererFeatures;

        [Restores("Core.GFX.GFXManager", "EnsureRenderPipeline")]
        public static void EnsureRenderPipeline(GFXManager self, Camera a_camera) {
            var cache = (IDictionary)s_featureCache.GetValue(self);
            if (cache.Count > 0) return;
            if (s_getCameraData == null) {
                var urp = s_featureCache.FieldType.GetGenericArguments()[1].Assembly;
                s_getCameraData = urp.GetType("UnityEngine.Rendering.Universal.CameraExtensions").GetMethod("GetUniversalAdditionalCameraData");
                s_scriptableRenderer = urp.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData").GetProperty("scriptableRenderer");
                // native reads the non-public property through reflection as well
                s_rendererFeatures = urp.GetType("UnityEngine.Rendering.Universal.ScriptableRenderer").GetProperty("rendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
            }
            var cameraData = s_getCameraData.Invoke(null, new object[] { a_camera });
            var renderer = s_scriptableRenderer.GetValue(cameraData);
            if (renderer == null) {
                Core.Debugging.Log.Error("ERROR: Could not retrieve ScriptableRenderer from primary camera");
                return;
            }
            var features = s_rendererFeatures.GetValue(renderer) as IList;
            if (features == null) {
                Core.Debugging.Log.Error("ERROR: Could not retrieve render features list");
                return;
            }
            for (int i = 0; i < features.Count; i++) {
                var feature = features[i] as UnityEngine.Object;
                if (feature == null) continue;
                string name = feature.name;
                if (name == null || name.Length <= 0) continue;
                var type = feature.GetType();
                if (type.FullName == null) continue;
                cache[type] = feature;
            }
        }

        [Restores("Core.GFX.GFXManager", "TryGetRendererFeature")]
        public static bool TryGetRendererFeature<T>(GFXManager self, out T feature) {
            var cache = (IDictionary)s_featureCache.GetValue(self);
            if (!cache.Contains(typeof(T))) {
                feature = default;
                return false;
            }
            feature = (T)cache[typeof(T)];
            return true;
        }

        [Restores("Core.GFX.GFXManager", "NotifyCameraCreated")]
        public static void NotifyCameraCreated(GFXManager self, Camera a_camera, PlayerCamera a_playerCamera) {
            self.EnsureRenderPipeline(a_camera);
            CameraManager.Instance.UpdateAAMode(a_camera);
        }

        [Restores("Core.GFX.GFXManager", "DoUpdate")]
        public static void DoUpdate(GFXManager self, float a_deltaTime) {
            self.__base_DoUpdate(a_deltaTime);
            self.m_gfxSyncTimer.TickTimer();
        }

        [Restores("Core.GFX.GFXManager", "get_SyncTimer")]
        public static GFXManager.GFXSyncTimer get_SyncTimer(GFXManager self) => self.m_gfxSyncTimer;

        [Restores("Core.GFX.GFXManager", "GetSSBNOptions")]
        public static GFXManager.SSBNOptions GetSSBNOptions(GFXManager self) => self.m_ssbnOptions;

        // ---- GFXSyncTimer: one wrapping frame counter per update frequency ----
        [Restores("Core.GFX.GFXManager/GFXSyncTimer", ".ctor")]
        public static void Timer_Ctor(GFXManager.GFXSyncTimer self) {
            GFXManager.GFXSyncTimer.__f_m_frameSync(self) = new Dictionary<int, int>(16);
            GFXManager.GFXSyncTimer.__f_m_keys(self) = new List<int>(16);
        }

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "TickTimer")]
        public static void Timer_TickTimer(GFXManager.GFXSyncTimer self) {
            self.m_globalFrame++;
            var keys = GFXManager.GFXSyncTimer.__f_m_keys(self);
            for (int i = 0; i < keys.Count; i++) {
                int hz = keys[i];
                int next = GFXManager.GFXSyncTimer.__f_m_frameSync(self)[hz] + 1;
                GFXManager.GFXSyncTimer.__f_m_frameSync(self)[hz] = next != hz ? next : 0;
            }
        }

        static int Ensure(GFXManager.GFXSyncTimer self, int hz, int offset) {
            if (GFXManager.GFXSyncTimer.__f_m_frameSync(self).TryGetValue(hz, out int index)) return index;
            index = (int)((self.m_globalFrame + offset) % hz);
            GFXManager.GFXSyncTimer.__f_m_frameSync(self).Add(hz, index);
            GFXManager.GFXSyncTimer.__f_m_keys(self).Add(hz);
            return index;
        }

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "EnsureIndex")]
        public static int Timer_EnsureIndex(GFXManager.GFXSyncTimer self, int hz) => Ensure(self, hz, 0);

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "IsModulusCycle")]
        public static bool Timer_IsModulusCycle(GFXManager.GFXSyncTimer self, string name, int hz) => Ensure(self, hz, 0) == 0;

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "IsAlignedIndexToCycle")]
        public static bool Timer_IsAlignedIndexToCycle(GFXManager.GFXSyncTimer self, string name, int hz, int idx) => Ensure(self, hz, 0) == idx;

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "IsModulusCycleOffset")]
        public static bool Timer_IsModulusCycleOffset(GFXManager.GFXSyncTimer self, string name, int hz, int offset) => Ensure(self, hz, offset) == 0;

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "SeedForFrequency")]
        public static int Timer_SeedForFrequency(GFXManager.GFXSyncTimer self, int hz, int offset) => (int)((self.m_globalFrame + offset) % hz);

        [Restores("Core.GFX.GFXManager/GFXSyncTimer", "GetCurrentIndex")]
        public static int Timer_GetCurrentIndex(GFXManager.GFXSyncTimer self, int hz) => Ensure(self, hz, 0);
    }
}
