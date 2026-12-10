using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Core.Cameras;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Options;
using Core.Player;
using Core.Types;
using Core.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace GGT.Recovery.States {
    // Time of day / sun / fog / shared render parameters, translated from native code.
    //
    // Per frame, per player camera: CameraRenderBind.BeginRendering -> TimeOfDayManager.EvaluateVisuals
    //   -> EvaluateDayNightGlobal + ResolveTimeOfDayGlobals (first camera only)
    //   -> ResolveTimeOfDay (fills SharedRenderParamsSO.TODParams, sets RenderSettings fog)
    //   -> CommitSceneParams (sun Light colour / rotation / cloud cookie).
    //
    // GGT.Recovery references neither URP nor BetterGradient.dll, so UniversalAdditionalLightData,
    // UniversalRenderPipelineAsset and GradientField are only touched through reflection.
    public static class RestoredLighting {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // ================= GradientField (BetterGradient.dll) =================
        // approx: BetterGradient.dll is an exported stub assembly outside the weaver (GradientField.GetColor
        // returns default there), so GradientField.get_colorKeys / set_colorKeys / GetColor / GetAlpha are
        // translated here and read the serialized keys by reflection. Native caches the converted keys in
        // GradientField.m_colorKeys / m_alphaKeys; this cache is keyed on the GradientField instance instead.
        sealed class GradientKeys {
            public GradientMode mode;
            public GradientColorKey[] colors;
            public GradientAlphaKey[] alphas;
        }

        static readonly ConditionalWeakTable<object, GradientKeys> s_gradients = new ConditionalWeakTable<object, GradientKeys>();
        static readonly FieldInfo s_directLightField = typeof(TimeOfDayDataSO).GetField("directLightField", Any);
        static readonly FieldInfo s_skyLightField = typeof(TimeOfDayDataSO).GetField("skyLightField", Any);
        static FieldInfo s_gradMode, s_gradColorKeys, s_gradAlphaKeys, s_serColor, s_serColorTime, s_serAlpha, s_serAlphaTime;

        static GradientKeys Gradient(object a_field) {
            if (s_gradients.TryGetValue(a_field, out var keys)) return keys;
            if (s_gradMode == null) {
                var type = a_field.GetType();
                s_gradMode = type.GetField("m_mode", Any);
                s_gradColorKeys = type.GetField("m_serializedColorKeys", Any);
                s_gradAlphaKeys = type.GetField("m_serializedAlphaKeys", Any);
                var colorKey = s_gradColorKeys.FieldType.GetElementType();
                s_serColor = colorKey.GetField("color", Any);
                s_serColorTime = colorKey.GetField("time", Any);
                var alphaKey = s_gradAlphaKeys.FieldType.GetElementType();
                s_serAlpha = alphaKey.GetField("alpha", Any);
                s_serAlphaTime = alphaKey.GetField("time", Any);
            }
            keys = new GradientKeys { mode = (GradientMode)s_gradMode.GetValue(a_field) };

            // SerializableColorKey.GetKeys: serialized key times are percentages
            var serColors = (Array)s_gradColorKeys.GetValue(a_field);
            var colors = new GradientColorKey[serColors.Length];
            for (int i = 0; i < colors.Length; i++) {
                var key = serColors.GetValue(i);
                colors[i] = new GradientColorKey((Color)s_serColor.GetValue(key), (float)s_serColorTime.GetValue(key) / 100f);
            }
            // set_colorKeys: nothing for an empty array, a single key becomes a constant gradient, then sort by time
            if (colors.Length != 0) {
                if (colors.Length == 1) colors = new[] { new GradientColorKey(colors[0].color, 0f), new GradientColorKey(colors[0].color, 1f) };
                keys.colors = StableSort(colors, (a, b) => a.time.CompareTo(b.time));
            }

            var serAlphas = (Array)s_gradAlphaKeys.GetValue(a_field);
            var alphas = new GradientAlphaKey[serAlphas.Length];
            for (int i = 0; i < alphas.Length; i++) {
                var key = serAlphas.GetValue(i);
                alphas[i] = new GradientAlphaKey((float)s_serAlpha.GetValue(key), (float)s_serAlphaTime.GetValue(key) / 100f);
            }
            if (alphas.Length != 0) {
                if (alphas.Length == 1) alphas = new[] { new GradientAlphaKey(alphas[0].alpha, 0f), new GradientAlphaKey(alphas[0].alpha, 1f) };
                keys.alphas = StableSort(alphas, (a, b) => a.time.CompareTo(b.time));
            }
            s_gradients.Add(a_field, keys);
            return keys;
        }

        // Enumerable.OrderBy(...).ToArray() is a stable sort; Array.Sort is not.
        static T[] StableSort<T>(T[] a_source, Comparison<T> a_compare) {
            var result = (T[])a_source.Clone();
            for (int i = 1; i < result.Length; i++) {
                var item = result[i];
                int j = i - 1;
                while (j >= 0 && a_compare(result[j], item) > 0) { result[j + 1] = result[j]; j--; }
                result[j + 1] = item;
            }
            return result;
        }

        // GradientField.GetColor (GetNextKey / GetPreviousKey are inlined in the native body)
        static Color GradientColor(GradientKeys a_gradient, float a_time) {
            var keys = a_gradient.colors;
            int nextIndex = -1, i;
            for (i = keys.Length - 1; i >= 0; i--) {
                if (a_time > keys[i].time) break;
                nextIndex = i;
            }
            var next = keys[nextIndex >= 0 ? nextIndex : i];
            if (a_gradient.mode == GradientMode.Fixed) return next.color;
            int prevIndex = -1, j;
            for (j = 0; j < keys.Length; j++) {
                if (keys[j].time > a_time) break;
                prevIndex = j;
            }
            var prev = keys[prevIndex >= 0 ? prevIndex : j];
            float t = prev.time == next.time ? 0f : Mathf.Clamp01((a_time - prev.time) / (next.time - prev.time));
            return new Color(
                (next.color.r - prev.color.r) * t + prev.color.r,
                (next.color.g - prev.color.g) * t + prev.color.g,
                (next.color.b - prev.color.b) * t + prev.color.b,
                (next.color.a - prev.color.a) * t + prev.color.a);
        }

        // GradientField.GetAlpha
        static float GradientAlpha(GradientKeys a_gradient, float a_time) {
            var keys = a_gradient.alphas;
            int nextIndex = -1, i;
            for (i = keys.Length - 1; i >= 0; i--) {
                if (a_time > keys[i].time) break;
                nextIndex = i;
            }
            var next = keys[nextIndex >= 0 ? nextIndex : i];
            if (a_gradient.mode == GradientMode.Fixed) return next.alpha;
            int prevIndex = -1, j;
            for (j = 0; j < keys.Length; j++) {
                if (keys[j].time > a_time) break;
                prevIndex = j;
            }
            var prev = keys[prevIndex >= 0 ? prevIndex : j];
            float t = prev.time == next.time ? 0f : Mathf.Clamp01((a_time - prev.time) / (next.time - prev.time));
            return (next.alpha - prev.alpha) * t + prev.alpha;
        }

        // `field.GetColor(t) * mul` with alpha `mul * field.GetAlpha(t)`, as the native code builds sun and sky colours
        static Color EvaluateLight(object a_gradientField, float a_time, float a_mul) {
            var gradient = Gradient(a_gradientField);
            var color = GradientColor(gradient, a_time);
            float alpha = GradientAlpha(gradient, a_time);
            return new Color(color.r * a_mul, color.g * a_mul, color.b * a_mul, a_mul * alpha);
        }

        // ================= URP objects (reflection only) =================
        static readonly FieldInfo s_sunAdditionalData = typeof(TimeOfDayManager).GetField("m_sunLightAdditionalDataRef", Any);
        static FieldInfo s_cookieSize, s_cookieOffset, s_softShadowQuality;
        static Type s_urpAssetType;
        static FieldInfo s_shadowDistance, s_mainLightShadowResolution;

        static UnityEngine.Object SunAdditionalData(TimeOfDayManager self) {
            var data = (UnityEngine.Object)s_sunAdditionalData.GetValue(self);
            if (s_cookieSize == null && !ReferenceEquals(data, null)) {
                var type = data.GetType();
                s_cookieSize = type.GetField("m_LightCookieSize", Any);
                s_cookieOffset = type.GetField("m_LightCookieOffset", Any);
                s_softShadowQuality = type.GetField("m_SoftShadowQuality", Any);
            }
            return data;
        }

        // `GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset`
        static RenderPipelineAsset UrpAsset() {
            var asset = GraphicsSettings.defaultRenderPipeline;
            if (ReferenceEquals(asset, null)) return null;
            var type = asset.GetType();
            if (type != s_urpAssetType) {
                var urp = type;
                while (urp != null && urp.FullName != "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset") urp = urp.BaseType;
                if (urp == null) return null;
                s_urpAssetType = type;
                s_shadowDistance = urp.GetField("m_ShadowDistance", Any);
                s_mainLightShadowResolution = urp.GetField("m_MainLightShadowmapResolution", Any);
            }
            return asset;
        }

        // ================= TimeOfDayManager =================
        [Restores("Core.Managers.Common.TimeOfDayManager", ".ctor")]
        public static void TimeOfDay_Ctor(TimeOfDayManager self) {
            self.m_debugHazeMul = 1f;
            self.m_smoothCookieLocalRotation = Quaternion.identity;
            self.m_smoothCookieParentToWorld = Matrix4x4.identity;
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", ".cctor")]
        public static void TimeOfDay_Cctor() {
            TimeOfDayManager.s_DirLightProj = Matrix4x4.Ortho(-0.5f, 0.5f, -0.5f, 0.5f, -0.5f, 0.5f);
            TimeOfDayManager.s_updatesAreLocked = false;
            TimeOfDayManager.s_lightBrightnessCurve = 36f;
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "InitInternal")]
        public static void TimeOfDay_InitInternal(TimeOfDayManager self) {
            self.__base_InitInternal();
            self.m_baseTimeOfDayData = RenderManager.GetBaseSharedRenderParams().defaultTimeOfDay;
            self.UpdateShadowQuality();
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "PostInitInternal")]
        public static void TimeOfDay_PostInitInternal(TimeOfDayManager self) {
            // CalendarManager.RegisterTimeOfDayControl, inlined
            Core.Managers.SingletonManager<Core.Calendar.CalendarManager>.Instance.m_timeOfDayControl = self;
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "get_SunLight")]
        public static Light TimeOfDay_get_SunLight(TimeOfDayManager self) => self.m_sunLightRef;

        [Restores("Core.Managers.Common.TimeOfDayManager", "get_SensitivitySunCol")]
        public static Color TimeOfDay_get_SensitivitySunCol(TimeOfDayManager self) => self.m_sensitivitySunCol;

        [Restores("Core.Managers.Common.TimeOfDayManager", "get_SensitivitySkyCol")]
        public static Color TimeOfDay_get_SensitivitySkyCol(TimeOfDayManager self) => self.m_sensitivitySkyCol;

        [Restores("Core.Managers.Common.TimeOfDayManager", "GetDefaultToD")]
        public static TimeOfDayDataSO TimeOfDay_GetDefaultToD(TimeOfDayManager self) => self.m_baseTimeOfDayData;

        [Restores("Core.Managers.Common.TimeOfDayManager", "get_GlobalSunColor")]
        public static Color TimeOfDay_get_GlobalSunColor(TimeOfDayManager self) => self.m_globalDefaultSunColor;

        [Restores("Core.Managers.Common.TimeOfDayManager", "get_GlobalSkyColor")]
        public static Color TimeOfDay_get_GlobalSkyColor(TimeOfDayManager self) => self.m_globalDefaultSkyColor;

        [Restores("Core.Managers.Common.TimeOfDayManager", "GetDebugHazeOverride")]
        public static float TimeOfDay_GetDebugHazeOverride(TimeOfDayManager self) => self.m_debugHazeMul;

        [Restores("Core.Managers.Common.TimeOfDayManager", "SetDebugHazeOverride")]
        public static void TimeOfDay_SetDebugHazeOverride(TimeOfDayManager self, float a_newVal) => self.m_debugHazeMul = a_newVal;

        [Restores("Core.Managers.Common.TimeOfDayManager", "SetTimeOfDay")]
        public static void TimeOfDay_SetTimeOfDay(TimeOfDayManager self, float timeOfDay) =>
            self.m_normalizedVisualTime = Frac(Mathf.Abs(timeOfDay));

        [Restores("Core.Managers.Common.TimeOfDayManager", "LockUpdates")]
        public static void TimeOfDay_LockUpdates(bool a_set) => TimeOfDayManager.s_updatesAreLocked = a_set;

        [Restores("Core.Managers.Common.TimeOfDayManager", "EvaluateVisuals")]
        public static void TimeOfDay_EvaluateVisuals(TimeOfDayManager self, PlayerWrapper_Local a_player, SharedRenderParamsSO a_sharedRenderParams, bool a_DoSharedGlobals) {
            if (PlayerManager.Instance == null) return;
            float visTime = self.m_normalizedVisualTime;
            if (a_DoSharedGlobals) {
                self.EvaluateDayNightGlobal(visTime);
                self.ResolveTimeOfDayGlobals(visTime, self.m_baseTimeOfDayData);
            }
            var localId = a_player.LocalId;
            if (!GridManager.Instance.m_activeGrids.TryGetValue(localId, out var grid)) return;
            // GridManager.GetGridUnityOffset, inlined
            if (!GridManager.Instance.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(grid), out Vector3 levelOffset))
                throw new Exception(string.Format("Unable to find world offset for {0}", grid));
            // PlayerEnviro.ActiveTimeOfDayData, inlined
            var timeOfDayData = PlayerEnviro.__f_m_overrideTimeOfDayData(a_player.m_enviroModule);
            if (timeOfDayData == null) timeOfDayData = TimeOfDayManager.Instance.m_baseTimeOfDayData;
            TimeOfDayManager.ResolveTimeOfDay(visTime, self.m_dayNightTrans, self.m_isNightOffset, timeOfDayData, a_sharedRenderParams, true);
            var camera = a_player.m_cameraModule.Camera;
            camera.backgroundColor = RenderSettings.fogColor;
            self.CommitSceneParams(timeOfDayData, a_sharedRenderParams, levelOffset);

            // approx: natively the "SetGlobals" renderer feature queues GlobalsPass at RenderPassEvent.BeforeRendering,
            // and that pass calls SharedRenderParamsSO.BindGlobals(cmd, camera) (plus the cookie matrix override)
            // inside the camera's render graph. SetGlobals / GlobalsPass derive from URP types and BindGlobals takes
            // a RasterCommandBuffer, none of which this assembly can reference, so the same values are pushed with
            // Shader.SetGlobal* here, right before the camera renders.
            var active = RenderManager.GetActiveSharedRenderParams();
            if (active != null && camera != null) {
                BindGlobalsImmediate(active, camera);
                if (TimeOfDayManager.Instance != null && TimeOfDayManager.Instance.TryBuildMainLightCookieMatrixOverride(out Matrix4x4 cookieMatrix))
                    Shader.SetGlobalMatrix(s_mainLightWorldToLight, cookieMatrix);
            }
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "EvaluateDayNightGlobal")]
        public static void TimeOfDay_EvaluateDayNightGlobal(TimeOfDayManager self, float a_visTime) {
            self.m_dayNightTrans = 0f;
            self.m_isNightOffset = false;
            float value;
            if (a_visTime < 0.25f) {
                value = Mathf.Clamp01(a_visTime * 4f);
                self.m_isNightOffset = true;
            } else if (a_visTime < 0.5f) {
                value = 1f - Mathf.Clamp01((a_visTime - 0.25f) * 4f);
            } else if (a_visTime < 0.75f) {
                value = Mathf.Clamp01((a_visTime - 0.5f) * 4f);
            } else {
                value = 1f - Mathf.Clamp01((a_visTime - 0.75f) * 4f);
                self.m_isNightOffset = true;
            }
            self.m_dayNightTrans = Mathf.Pow(value, TimeOfDayManager.s_lightBrightnessCurve);
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "ResolveTimeOfDayGlobals")]
        public static void TimeOfDay_ResolveTimeOfDayGlobals(TimeOfDayManager self, float a_visTime, TimeOfDayDataSO a_timeOfDayData) {
            float time = Mathf.Clamp01(a_visTime);
            var sun = EvaluateLight(s_directLightField.GetValue(a_timeOfDayData), time, a_timeOfDayData.directLightMul);
            self.m_globalDefaultSunColor = sun;
            var sky = EvaluateLight(s_skyLightField.GetValue(a_timeOfDayData), time, a_timeOfDayData.skyLightMul);
            float trans = self.m_dayNightTrans;
            self.m_globalDefaultSkyColor = new Color(trans * sun.r + sky.r, trans * sun.g + sky.g, trans * sun.b + sky.b, trans * sun.a + sky.a);
            float day = 1f - self.m_dayNightTrans;
            self.m_globalDefaultSunColor = new Color(day * sun.r, day * sun.g, day * sun.b, day * sun.a);
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "ResolveTimeOfDay")]
        public static void TimeOfDay_ResolveTimeOfDay(float a_visTime, float a_dayNightTrans, bool a_isNightOffset, TimeOfDayDataSO a_timeOfDayData, SharedRenderParamsSO a_renderParams, bool a_applyInGameOptions) {
            var latLong = a_isNightOffset ? a_timeOfDayData.moonLatLong : a_timeOfDayData.sunLatLong;
            SharedRenderParamsSO.TODParams p;
            if (a_timeOfDayData.bLightMovementAllowed && a_timeOfDayData.lightMovementLerpRange > 0f) {
                p = a_renderParams.m_timeOfDayParams;
                p.sunDirQ = Quaternion.Euler(0f, latLong.x, 0f)
                    * Quaternion.Euler(new Vector3(Frac(a_visTime + 0.75f) * 360f, 0f, 0f))
                    * Quaternion.AngleAxis(latLong.y, Vector3.up);
                if (a_timeOfDayData.lightMovementLerpRange < 1f) {
                    p = a_renderParams.m_timeOfDayParams;
                    p.sunDirQ = Quaternion.Slerp(Quaternion.Euler(latLong.y, latLong.x, 0f), p.sunDirQ, a_timeOfDayData.lightMovementLerpRange);
                }
            } else {
                a_renderParams.m_timeOfDayParams.sunDirQ = Quaternion.Euler(new Vector3(latLong.y, latLong.x, 0f));
            }
            p = a_renderParams.m_timeOfDayParams;
            p.sunDirV3 = QuaternionToVector3(p.sunDirQ);
            p.realSunDirV3 = p.sunDirV3;
            if (a_isNightOffset) p.sunDirV3 = p.sunDirV3 * -1f;
            p.sunDirV3.y = (1f - a_timeOfDayData.lightElevationClamp) * p.sunDirV3.y - a_timeOfDayData.lightElevationClamp;
            p.sunDirV3.Normalize();
            p.sunDirQ = Quaternion.FromToRotation(Vector3.forward, p.sunDirV3);

            // only move the shadow-casting orientation once the sun has turned by more than one shadow texel
            float snapAngle = TimeOfDayManager.ComputeShadowTexelSnapAngleDegrees(a_renderParams.shadowSunSnapTexelMultiplier);
            if (snapAngle <= 0f || Quaternion.Angle(p.sunDirQ, p.opSunDirQ) > snapAngle) p.opSunDirQ = p.sunDirQ;

            p.dayNightValue = Mathf.Clamp01((a_visTime - 0.26f) / (0.24f - 0.26f)) + Mathf.Clamp01((a_visTime - 0.74f) / (0.76f - 0.74f));

            float time = Mathf.Clamp01(a_visTime);
            p.sunCol = EvaluateLight(s_directLightField.GetValue(a_timeOfDayData), time, a_timeOfDayData.directLightMul);
            p.skyCol = EvaluateLight(s_skyLightField.GetValue(a_timeOfDayData), time, a_timeOfDayData.skyLightMul);
            float horizonMul = a_timeOfDayData.horizonMul;
            p.horizonCol = new Color(
                (p.sunCol.r + p.skyCol.r) * 0.5f * horizonMul, (p.sunCol.g + p.skyCol.g) * 0.5f * horizonMul,
                (p.sunCol.b + p.skyCol.b) * 0.5f * horizonMul, (p.sunCol.a + p.skyCol.a) * 0.5f * horizonMul);

            // EOptionsKeys 72: light-sensitivity accessibility option
            if (a_applyInGameOptions && GameOptions.Options.GetOption((EOptionsKeys)72, 0) == 1) {
                p.sunCol = LerpUnclamped(p.sunCol, TimeOfDayManager.Instance.m_sensitivitySunCol, 0.75f);
                p.skyCol = LerpUnclamped(p.skyCol, TimeOfDayManager.Instance.m_sensitivitySkyCol, 0.75f);
                var mid = new Color((p.sunCol.r + p.skyCol.r) * 0.5f, (p.sunCol.g + p.skyCol.g) * 0.5f, (p.sunCol.b + p.skyCol.b) * 0.5f, (p.sunCol.a + p.skyCol.a) * 0.5f);
                p.horizonCol = LerpUnclamped(p.horizonCol, mid, 0.75f);
            }

            // around sunrise / sunset the direct light is handed over to sky and horizon
            p.skyCol = new Color(p.sunCol.r * a_dayNightTrans + p.skyCol.r, p.sunCol.g * a_dayNightTrans + p.skyCol.g, p.sunCol.b * a_dayNightTrans + p.skyCol.b, p.sunCol.a * a_dayNightTrans + p.skyCol.a);
            p.horizonCol = new Color(p.sunCol.r * a_dayNightTrans + p.horizonCol.r, p.sunCol.g * a_dayNightTrans + p.horizonCol.g, p.sunCol.b * a_dayNightTrans + p.horizonCol.b, p.sunCol.a * a_dayNightTrans + p.horizonCol.a);
            float day = 1f - a_dayNightTrans;
            p.sunCol = new Color(day * p.sunCol.r, day * p.sunCol.g, day * p.sunCol.b, day * p.sunCol.a);
            p.packedParams.x = a_timeOfDayData.LXGroundBounce * 8f;
            p.packedParams.y = 0f;
            p.packedParams.z = 0f;
            p.cheapLightCol = new Color(p.sunCol.r + p.skyCol.r + p.horizonCol.r, p.sunCol.g + p.skyCol.g + p.horizonCol.g, p.sunCol.b + p.skyCol.b + p.horizonCol.b, p.sunCol.a + p.skyCol.a + p.horizonCol.a);

            var tint = a_timeOfDayData.fogTinting;
            var lit = new Color(
                (p.skyCol.r * 0.666f + p.sunCol.r * 0.334f) * tint.r, (p.skyCol.g * 0.666f + p.sunCol.g * 0.334f) * tint.g,
                (p.skyCol.b * 0.666f + p.sunCol.b * 0.334f) * tint.b, (p.skyCol.a * 0.666f + p.sunCol.a * 0.334f) * tint.a);
            RenderSettings.fogColor = LerpUnclamped(lit, tint, Mathf.Clamp01(tint.a));

            float haze = TimeOfDayManager.Instance != null ? TimeOfDayManager.Instance.m_debugHazeMul : 99999f;
            RenderSettings.fogStartDistance = haze * a_timeOfDayData.fogStartEnd.x;
            RenderSettings.fogEndDistance = haze * a_timeOfDayData.fogStartEnd.y;
        }

        static Color LerpUnclamped(Color a, Color b, float t) =>
            new Color((b.r - a.r) * t + a.r, (b.g - a.g) * t + a.g, (b.b - a.b) * t + a.b, (b.a - a.a) * t + a.a);

        [Restores("Core.Managers.Common.TimeOfDayManager", "CommitSceneParams")]
        public static void TimeOfDay_CommitSceneParams(TimeOfDayManager self, TimeOfDayDataSO a_timeOfDayData, SharedRenderParamsSO a_sharedRenderParams, Vector3 a_levelOffset) {
            switch (a_timeOfDayData.lightCloudMovement) {
                case TimeOfDayDataSO.LightCloudMovement.PAN:
                    a_sharedRenderParams.m_timeOfDayParams.cloudParams.x =
                        Frac(TimeManager.Instance.AppTime_SinceStart * a_timeOfDayData.lightCloudMapMovementSpeed);
                    break;
                case TimeOfDayDataSO.LightCloudMovement.WOBBLE:
                    a_sharedRenderParams.m_timeOfDayParams.cloudParams.x =
                        Mathf.PerlinNoise1D(TimeManager.Instance.AppTime_SinceStart * a_timeOfDayData.lightCloudMapMovementSpeed) * a_timeOfDayData.lightCloudMapMovementAmp;
                    break;
                case TimeOfDayDataSO.LightCloudMovement.FORCED_NONE:
                    a_sharedRenderParams.m_timeOfDayParams.cloudParams.x = 0f;
                    break;
            }
            var p = a_sharedRenderParams.m_timeOfDayParams;
            p.cloudParams.y = a_timeOfDayData.lightCloudMapSize;
            p.cloudParams.z = a_timeOfDayData.lightCloudMapSize * 0.0005f * a_timeOfDayData.lightCloudReflectDist;
            p.cloudParams.w = (int)a_timeOfDayData.lightCloudTypeMask;
            p.cloudTexture = a_timeOfDayData.lightCloudMap;

            self.m_sunLightRef.cookie = a_timeOfDayData.lightCloudMap;
            self.m_sunLightRef.cookieSize = a_timeOfDayData.lightCloudMapSize;
            var additional = SunAdditionalData(self);
            s_cookieSize.SetValue(additional, new Vector2(Vector2.one.x * a_timeOfDayData.lightCloudMapSize, Vector2.one.y * a_timeOfDayData.lightCloudMapSize));
            float pan = a_sharedRenderParams.m_timeOfDayParams.cloudParams.x;
            s_cookieOffset.SetValue(additional, new Vector2(pan * Vector2.one.x * a_timeOfDayData.lightCloudMapSize, pan * Vector2.one.y * a_timeOfDayData.lightCloudMapSize));

            // unsnapped light pose, used by TryBuildMainLightCookieMatrixOverride so the cloud cookie moves smoothly
            self.m_smoothCookieLocalRotation = a_sharedRenderParams.m_timeOfDayParams.sunDirQ;
            self.m_smoothCookieLocalPos = a_levelOffset;
            var parent = self.m_sunLightRef.transform.parent;
            self.m_smoothCookieParentToWorld = parent != null ? parent.localToWorldMatrix : Matrix4x4.identity;
            self.m_smoothCookieDataValid = true;

            self.m_sunLightRef.color = a_sharedRenderParams.m_timeOfDayParams.sunCol;
            var snapped = a_sharedRenderParams.m_timeOfDayParams.opSunDirQ;
            float angle = Quaternion.Angle(self.m_sunLightRef.transform.localRotation, snapped);
            var offset = self.m_sunLightRef.transform.localPosition - a_levelOffset;
            if (offset.sqrMagnitude >= 1E-06f || angle >= 0.001f) {
                self.m_sunLightRef.transform.localRotation = snapped;
                self.m_sunLightRef.transform.localPosition = a_levelOffset;
            }
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "TryBuildMainLightCookieMatrixOverride")]
        public static bool TimeOfDay_TryBuildMainLightCookieMatrixOverride(TimeOfDayManager self, out Matrix4x4 a_matrix) {
            a_matrix = Matrix4x4.identity;
            if (!self.m_smoothCookieDataValid) return false;
            if (self.m_sunLightRef == null) return false;
            var additional = SunAdditionalData(self);
            if (additional == null) return false;
            if (self.m_sunLightRef.cookie == null) return false;
            var size = (Vector2)s_cookieSize.GetValue(additional);
            var offset = (Vector2)s_cookieOffset.GetValue(additional);
            if (size.x == 0f || size.y == 0f) return false;
            float scaleX = 1f / size.x, scaleY = 1f / size.y;
            var uv = new Matrix4x4();
            uv.m00 = scaleX;
            uv.m11 = scaleY;
            uv.m22 = 1f;
            uv.m03 = -offset.x * scaleX;
            uv.m13 = -offset.y * scaleY;
            uv.m33 = 1f;
            var lightToWorld = self.m_smoothCookieParentToWorld * Matrix4x4.TRS(self.m_smoothCookieLocalPos, self.m_smoothCookieLocalRotation, Vector3.one);
            a_matrix = TimeOfDayManager.s_DirLightProj * uv * lightToWorld.inverse;
            return true;
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "ComputeShadowTexelSnapAngleDegrees")]
        public static float TimeOfDay_ComputeShadowTexelSnapAngleDegrees(float a_texelMultiplier) {
            if (a_texelMultiplier <= 0f) return 0f;
            var asset = UrpAsset();
            if (asset == null) return 0f;
            float shadowDistance = (float)s_shadowDistance.GetValue(asset);
            if (shadowDistance <= 0f) return 0f;
            int resolution = Convert.ToInt32(s_mainLightShadowResolution.GetValue(asset));   // ShadowResolution enum
            if (resolution <= 0) return 0f;
            return (shadowDistance + shadowDistance) / resolution * a_texelMultiplier / shadowDistance * 57.29578f;
        }

        [Restores("Core.Managers.Common.TimeOfDayManager", "UpdateShadowQuality")]
        public static void TimeOfDay_UpdateShadowQuality(TimeOfDayManager self) {
            // EOptionsKeys 7: shadowquality
            int quality = GameOptions.Options.GetOption((EOptionsKeys)7, 4);
            int softShadowQuality;   // UnityEngine.Rendering.Universal.SoftShadowQuality: 1 Low, 2 Medium, 3 High
            switch (quality) {
                case 0: self.m_sunLightRef.shadows = LightShadows.None; softShadowQuality = 1; break;
                case 1: self.m_sunLightRef.shadows = LightShadows.Soft; softShadowQuality = 1; break;
                case 2: self.m_sunLightRef.shadows = LightShadows.Soft; softShadowQuality = 2; break;
                default: self.m_sunLightRef.shadows = LightShadows.Soft; softShadowQuality = 3; break;
            }
            var additional = SunAdditionalData(self);
            s_softShadowQuality.SetValue(additional, Enum.ToObject(s_softShadowQuality.FieldType, softShadowQuality));
        }

        // ================= SharedRenderParamsSO =================
        [Restores("SharedRenderParamsSO", ".ctor")]
        public static void SharedRenderParams_Ctor(SharedRenderParamsSO self) {
            self.shadowSunSnapTexelMultiplier = 1f;
            self.m_timeOfDayParams = new SharedRenderParamsSO.TODParams();
        }

        [Restores("SharedRenderParamsSO/TODParams", ".ctor")]
        public static void TODParams_Ctor(SharedRenderParamsSO.TODParams self) {
            self.sunDirQ = Quaternion.identity;
            self.opSunDirQ = Quaternion.identity;
        }

        [Restores("SharedRenderParamsSO", ".cctor")]
        public static void SharedRenderParams_Cctor() {
            SharedRenderParamsSO.s_SV_RealSunDir = Shader.PropertyToID("_RealSunDir");
            SharedRenderParamsSO.s_SV_SunDir = Shader.PropertyToID("_SunDir");
            SharedRenderParamsSO.s_SV_SunColor = Shader.PropertyToID("_SunColor");
            SharedRenderParamsSO.s_SV_CheapLightColor = Shader.PropertyToID("_CheapLightColor");
            SharedRenderParamsSO.s_SV_SkyColor = Shader.PropertyToID("_SkyColor");
            SharedRenderParamsSO.s_SV_HorizonColor = Shader.PropertyToID("_HorizonColor");
            SharedRenderParamsSO.s_SV_LightPackedParams = Shader.PropertyToID("_LightPackedParams");
            SharedRenderParamsSO.s_SV_FogRanges = Shader.PropertyToID("_FogRanges");
            SharedRenderParamsSO.s_SV_UnscaledTime = Shader.PropertyToID("_UnscaledTime");
            SharedRenderParamsSO.s_SV_PlayerVisMask = Shader.PropertyToID("_PlayerVisMask");
            SharedRenderParamsSO.s_SV_PlayerViewParams = Shader.PropertyToID("_PlayerViewParams");
            SharedRenderParamsSO.s_SV_FadePosition = Shader.PropertyToID("_FadePosition");
        }

        [Restores("SharedRenderParamsSO", "get_TimeOfDayParams")]
        public static SharedRenderParamsSO.TODParams SharedRenderParams_get_TimeOfDayParams(SharedRenderParamsSO self) => self.m_timeOfDayParams;

        [Restores("SharedRenderParamsSO", "get_PlayerID")]
        public static ELocalPlayerId SharedRenderParams_get_PlayerID(SharedRenderParamsSO self) => self.m_playerID;

        [Restores("SharedRenderParamsSO", "InitInstance")]
        public static void SharedRenderParams_InitInstance(SharedRenderParamsSO self, ELocalPlayerId a_playerID) => self.m_playerID = a_playerID;

        // GlobalsPass.s_MainLightWorldToLight (GlobalsPass..cctor); the type derives from a URP class
        static readonly int s_mainLightWorldToLight = Shader.PropertyToID("_MainLightWorldToLight");

        // Translation of SharedRenderParamsSO.BindGlobals(RasterCommandBuffer a_cmd, Camera a_camera) with every
        // a_cmd.SetGlobalX replaced by Shader.SetGlobalX (see the approx note in TimeOfDay_EvaluateVisuals).
        static void BindGlobalsImmediate(SharedRenderParamsSO self, Camera a_camera) {
            if (PlayerCamera.__f_m_PlayerCameraLookup().TryGetValue(a_camera, out var playerCamera))
                Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_FadePosition, PlayerCamera.__f_m_placementPosition(playerCamera));
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_RealSunDir, self.m_timeOfDayParams.realSunDirV3);
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_SunDir, self.m_timeOfDayParams.sunDirV3);
            Shader.SetGlobalColor(SharedRenderParamsSO.s_SV_SunColor, self.m_timeOfDayParams.sunCol);
            Shader.SetGlobalColor(SharedRenderParamsSO.s_SV_CheapLightColor, self.m_timeOfDayParams.cheapLightCol);
            Shader.SetGlobalColor(SharedRenderParamsSO.s_SV_SkyColor, self.m_timeOfDayParams.skyCol);
            Shader.SetGlobalColor(SharedRenderParamsSO.s_SV_HorizonColor, self.m_timeOfDayParams.horizonCol);
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_LightPackedParams, self.m_timeOfDayParams.packedParams);
            var fogRanges = Vector4.zero;
            fogRanges.x = -1f / (RenderSettings.fogEndDistance - RenderSettings.fogStartDistance);
            fogRanges.y = RenderSettings.fogEndDistance / (RenderSettings.fogEndDistance - RenderSettings.fogStartDistance);
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_FogRanges, fogRanges);
            float unscaledTime = TimeManager.Instance != null ? TimeManager.Instance.AppTime_UnscaledSinceStart : Time.unscaledTime;
            Shader.SetGlobalFloat(SharedRenderParamsSO.s_SV_UnscaledTime, unscaledTime);
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_PlayerVisMask, RenderManager.GetPlayerVisMask((int)self.m_playerID));
            self.m_playerViewParams.x = a_camera.pixelWidth;
            self.m_playerViewParams.y = a_camera.pixelHeight;
            self.m_playerViewParams.z = self.m_playerViewParams.y / self.m_playerViewParams.x;
            Shader.SetGlobalVector(SharedRenderParamsSO.s_SV_PlayerViewParams, self.m_playerViewParams);
        }

        // ================= Calendar -> time of day =================
        [Restores("Core.Calendar.CalendarManager", "get_NormalizedTimeOfDay")]
        public static float Calendar_get_NormalizedTimeOfDay(Core.Calendar.CalendarManager self) => self.m_time.GetNormalisedTimeOfDay(self.m_data);

        [Restores("Core.Calendar.CalendarManager", "get_Data")]
        public static Core.Calendar.CalendarData Calendar_get_Data(Core.Calendar.CalendarManager self) => self.m_data;

        [Restores("Core.Calendar.CalendarManager", "get_Time")]
        public static Core.Calendar.CalendarTime Calendar_get_Time(Core.Calendar.CalendarManager self) => self.m_time;

        [Restores("Core.Calendar.CalendarManager", "get_PauseTimeOfDay")]
        public static Core.Common.StateHandler<bool> Calendar_get_PauseTimeOfDay(Core.Calendar.CalendarManager self) => self.m_pauseTimeOfDay;

        [Restores("Core.Calendar.CalendarManager", "SetData")]
        public static void Calendar_SetData(Core.Calendar.CalendarManager self, Core.Calendar.CalendarData a_data) {
            self.m_data = a_data;
            self.m_time.TotalTimeInSeconds = (double)((float)(a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay) * a_data.StartingTime);
            self.m_time.Refresh(self.m_data);
        }

        [Restores("Core.Calendar.CalendarManager", "RegisterTimeOfDayControl")]
        public static void Calendar_RegisterTimeOfDayControl(Core.Calendar.CalendarManager self, Core.Calendar.ITimeOfDayControl a_control) =>
            self.m_timeOfDayControl = a_control;

        [Restores("Core.Calendar.CalendarManager", "SetTimeOfDayVisualOverride")]
        public static void Calendar_SetTimeOfDayVisualOverride(Core.Calendar.CalendarManager self, bool a_isOverriding, float a_normalizedTimeOfDay) {
            self.m_overrideToDValue = a_normalizedTimeOfDay;
            self.m_isOverridingToDVisual = a_isOverriding;
        }

        [Restores("Core.Calendar.CalendarManager", "IsTimeOfDayPaused")]
        public static bool Calendar_IsTimeOfDayPaused(Core.Calendar.CalendarManager self, IEnumerable<bool> a_arg) {
            foreach (bool paused in a_arg)
                if (paused) return true;
            return false;
        }

        [Restores("Core.Calendar.CalendarManager", "DoUpdate")]
        public static void Calendar_DoUpdate(Core.Calendar.CalendarManager self, float a_deltaTime) {
            self.__base_DoUpdate(a_deltaTime);
            if (self.m_data == null) return;
            int minuteCount = self.m_time.MinuteCount;
            int dayCount = self.m_time.DayCount;
            var data = self.m_data;
            bool paused = self.m_pauseTimeOfDay.GetValue();
            float delta = a_deltaTime * data.GameTimePerSeconds;
            self.m_time.LastDeltaSeconds = delta;
            self.m_time.LastDeltaMinutes = delta / (float)data.SecondsPerMinute;
            self.m_time.TotalTimeInSeconds = (double)delta + self.m_time.TotalTimeInSeconds;
            if (!paused) self.m_time.Refresh(data);
            if (self.m_acceleratingTime) {
                self.m_acceleratedTimeDuration -= self.m_time.LastDeltaSeconds;
                if (!(0f < self.m_acceleratedTimeDuration)) {
                    self.m_acceleratingTime = false;
                    TimeManager.Instance.m_timeScaleOverrides.Clear(self.m_timeScaleHandle);
                }
            }
            self.PushTimeOfDay();
            if (minuteCount != self.m_time.MinuteCount && self.OnNewMinute != null) self.OnNewMinute.Invoke();
            if (dayCount != self.m_time.DayCount && self.OnNewDay != null) self.OnNewDay.Invoke();
        }

        [Restores("Core.Calendar.CalendarManager", "PushTimeOfDay")]
        public static void Calendar_PushTimeOfDay(Core.Calendar.CalendarManager self) {
            if (self.m_timeOfDayControl == null) return;
            var control = self.m_timeOfDayControl;
            control.SetTimeOfDay(self.m_isOverridingToDVisual ? self.m_overrideToDValue : self.m_time.GetNormalisedTimeOfDay(self.m_data));
        }

        [Restores("Core.Calendar.CalendarTime", "GetNormalisedTimeOfDay")]
        public static float CalendarTime_GetNormalisedTimeOfDay(ref Core.Calendar.CalendarTime self, Core.Calendar.CalendarData a_data) {
            if (a_data == null) return 0f;
            float value = Mathf.Abs(self.TimeOfDayInSeconds / (float)(a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay));
            return value - Mathf.Floor(value);
        }

        // ================= LXManager (light-voxel grid) =================
        // Only construction / init state is restored. The per-frame builders (ResetAllLXGridCullOp,
        // BeginUpdateGridData, UpdateGridData, GetLoxelGridOps, AddGridLoxel, AddInjectionLoxel, SetInjection,
        // CleanInactiveResources) stay placeholders: their only consumer is the LXDraw renderer feature, whose
        // instance methods take URP types and cannot be bound from this assembly.
        [Restores("Core.Managers.Common.LXManager", ".ctor")]
        public static void LX_Ctor(LXManager self) {
            self.m_loxelGridOpsDict = new Dictionary<GridManager.Grid, List<LXManager.LoxelGridOps>>();
            self.m_lastFrameUpdate = -1;
        }

        [Restores("Core.Managers.Common.LXManager", ".cctor")]
        public static void LX_Cctor() {
            LXManager.s_maxGridSize = 256;
            LXManager.s_baseMaxOps = 4096;
            LXManager.s_beginGridData = new Unity.Profiling.ProfilerMarker("LXDraw.BeginUpdateGridData");
            LXManager.s_updateGridData = new Unity.Profiling.ProfilerMarker("LXDraw.Update Grid Data");
        }

        [Restores("Core.Managers.Common.LXManager", "InitInternal")]
        public static void LX_InitInternal(LXManager self) {
            self.__base_InitInternal();
            self.m_loxelDataSize = 20;
        }

        [Restores("Core.Managers.Common.LXManager", "OnGameStart")]
        public static void LX_OnGameStart(LXManager self, bool a_isNewGame) => self.__base_OnGameStart(a_isNewGame);

        [Restores("Core.Managers.Common.LXManager", "get_LoxelDataSize")]
        public static int LX_get_LoxelDataSize(LXManager self) => self.m_loxelDataSize;

        [Restores("Core.Managers.Common.LXManager", "ResetLXGridCullOp")]
        public static void LX_ResetLXGridCullOp(LXManager self, LXManager.LoxelGridOps a_op) {
            a_op.m_activeLoxelNum = 0;
            a_op.m_injectionLoxelNum = 0;
        }

        [Restores("Core.Managers.Common.LXManager/LoxelGridOps", ".ctor")]
        public static void LX_LoxelGridOps_Ctor(LXManager.LoxelGridOps self) {
            self.loxelGridData = new LXManager.Loxel[LXManager.s_baseMaxOps];
            self.loxelInjectData = new LXManager.Loxel[LXManager.s_baseMaxOps];
        }

        // ================= leaf utilities =================
        static float Frac(float x) => x - Mathf.Floor(x);

        [Restores("Core.Utils.BaseExtensions", "Frac")]
        public static float BaseExtensions_Frac(float x) => x - Mathf.Floor(x);

        static Vector3 QuaternionToVector3(Quaternion x) => x * Vector3.forward;

        [Restores("Core.Utils.BaseExtensions", "QuaternionToVector3")]
        public static Vector3 BaseExtensions_QuaternionToVector3(Quaternion x) => x * Vector3.forward;

        [Restores("Core.Types.FloatRange", "get_Scope")]
        public static float FloatRange_get_Scope(ref FloatRange self) => self.Max - self.Min;

        [Restores("Core.Types.FloatRange", ".ctor")]
        public static void FloatRange_Ctor(ref FloatRange self, float a_min, float a_max) {
            self.Min = a_min;
            self.Max = a_max;
            FloatRange_Validate(ref self);
        }

        [Restores("Core.Types.FloatRange", "Validate")]
        public static void FloatRange_Validate(ref FloatRange self) {
            if (self.Min > self.Max) {
                float min = self.Max;
                self.Max = self.Min;
                self.Min = min;
            }
        }

        [Restores("Core.Types.FloatRange", "InRange")]
        public static bool FloatRange_InRange(ref FloatRange self, float a_value) {
            FloatRange_Validate(ref self);
            return a_value >= self.Min && self.Max >= a_value;
        }

        [Restores("Core.Types.FloatRange", "Evaluate")]
        public static float FloatRange_Evaluate(ref FloatRange self, float a_percent) {
            FloatRange_Validate(ref self);
            return (self.Max - self.Min) * a_percent + self.Min;
        }

        [Restores("Core.Types.FloatRange", "MapValueToPercentage")]
        public static float FloatRange_MapValueToPercentage(ref FloatRange self, float a_value, float a_min, float a_max) =>
            (Math.Max(a_min, Math.Min(a_max, a_value)) - a_min) / (a_max - a_min);

        [Restores("Core.Types.FloatRange", "Evaluate")]
        public static float FloatRange_Evaluate(ref FloatRange self, float a_value, float a_min, float a_max) =>
            FloatRange_Evaluate(ref self, FloatRange_MapValueToPercentage(ref self, a_value, a_min, a_max));
    }
}
