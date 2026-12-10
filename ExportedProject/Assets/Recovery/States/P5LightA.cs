using System;
using Core.Audio;
using Core.Calendar;
using Core.Cameras;
using Core.Colours;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Pass par5, area "light": LightMod (per-light day/night behaviour stack), its LightData*SO behaviours,
    // LightTransitionCurveSO and the two LightMod listener components. Translated from native code
    // (Ghidra pseudocode + objdump of GameAssembly.dll; addresses in the comments).
    public static class P5LightA {
        // ==== LightMod ============================================================================
        // @ 0x18068FC60
        [Restores("LightMod", ".ctor")]
        public static void LightMod_ctor(LightMod self) {
            self.m_codeHookDefaultState = true;
            self.m_codeHookEnabled = true;
        }

        // @ 0x18068DC10
        [Restores("LightMod", "InitInternal")]
        public static void LightMod_InitInternal(LightMod self) {
            self.m_codeHookEnabled = self.m_codeHookDefaultState;
            self.m_activeTransition = null;
            self.m_randomValue = UnityEngine.Random.value;
            self.ModVals = default;
            self.ModVals.bEnabled = self.m_lightRef.enabled;
            self.m_cachedIntensity = self.m_lightRef.intensity;
            self.m_cachedColor = self.m_lightRef.color;
            self.m_requiresUpdatePerCamera = false;
            LightDataBaseSO[] behaviours = self.lightBehaviours;
            for (int i = 0; i < behaviours.Length; i++) {
                if (behaviours[i].RequiresUpdatePerCamera()) {
                    self.m_requiresUpdatePerCamera = true;
                    return;
                }
            }
        }

        // @ 0x18068DF10: registers in the per-camera list when a behaviour needs it, else in the update list.
        [Restores("LightMod", "OnSetBindsInternal")]
        public static void LightMod_OnSetBindsInternal(LightMod self, bool a_isFreshlyCreated) {
            UpdateManager updateManager = SingletonManager<UpdateManager>.Instance;
            if (!self.m_requiresUpdatePerCamera)
                updateManager.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updateManager.m_updates);
            else
                updateManager.Add(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, self, updateManager.m_perCameraBegins);
            LightDataBaseSO[] behaviours = self.lightBehaviours;
            for (int i = 0; i < behaviours.Length; i++) behaviours[i].OnSetBindsInternal(self, a_isFreshlyCreated);
            self.UpdateLight(SingletonManager<TimeManager>.Instance.AppTime_LastDelta, true, true);
        }

        // @ 0x18068E0C0
        [Restores("LightMod", "OnClearBindsInternal")]
        public static void LightMod_OnClearBindsInternal(LightMod self) {
            UpdateManager updateManager = SingletonManager<UpdateManager>.Instance;
            if (!self.m_requiresUpdatePerCamera)
                updateManager.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updateManager.m_updates);
            else
                updateManager.Remove(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, updateManager.m_perCameraBegins);
            LightDataBaseSO[] behaviours = self.lightBehaviours;
            for (int i = 0; i < behaviours.Length; i++) behaviours[i].OnClearBindsInternal(self);
        }

        // @ 0x18068E210
        [Restores("LightMod", "get_LightTransform")]
        public static Transform LightMod_get_LightTransform(LightMod self) => self.m_lightRef.transform;

        [Restores("LightMod", "OnAfterDeserialize")]
        public static void LightMod_OnAfterDeserialize(LightMod self) { }

        [Restores("LightMod", "OnBeforeSerialize")]
        public static void LightMod_OnBeforeSerialize(LightMod self) { }

        // @ 0x18068E230
        [Restores("LightMod", "OnUpdate")]
        public static void LightMod_OnUpdate(LightMod self) {
            self.UpdateLight(SingletonManager<TimeManager>.Instance.AppTime_LastDelta, false, true);
        }

        // @ 0x18068E290
        [Restores("LightMod", "OnPerCameraBegin")]
        public static void LightMod_OnPerCameraBegin(LightMod self, PlayerCamera a_playerCamera) {
            self.UpdateLight(SingletonManager<TimeManager>.Instance.AppTime_LastDelta, false, false);
        }

        // @ 0x18068E2F0
        [Restores("LightMod", "SetBaseColor")]
        public static void LightMod_SetBaseColor(LightMod self, Color a_newColor) {
            self.m_cachedColor = a_newColor;
        }

        // @ 0x18068E330
        [Restores("LightMod", "UpdateLight")]
        public static void LightMod_UpdateLight(LightMod self, float a_timeDelta, bool a_isRectify, bool a_updateComponentData) {
            bool wasEnabled = self.ModVals.bEnabled;
            self.ModVals.bEnabled = true;
            self.ModVals.intensity = self.m_cachedIntensity;
            self.ModVals.color = self.m_cachedColor;
            if (a_updateComponentData) {
                if (PosC.Components.TryGet(self.m_actorId, out PosC positionC)) {
                    LevelData.Level level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref positionC));
                    if (SingletonManager<GridManager>.Instance.TryGetLevelData(level, out LevelData levelData)) {
                        self.IsInterior = levelData.IsInterior;
                        self.m_gridRef = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
                    }
                }
            }
            LightDataBaseSO[] behaviours = self.lightBehaviours;
            for (int i = 0; i < behaviours.Length; i++) behaviours[i].Tick(self, a_timeDelta, self.m_randomValue);
            self.ModVals.bEnabled &= self.m_codeHookEnabled;
            bool isEnabled = self.ModVals.bEnabled;
            if (!a_isRectify) {
                if (isEnabled != wasEnabled) self.SetTransition(isEnabled);
            } else {
                Action<bool> callback = isEnabled ? self.OnLightTurnOn : self.OnLightTurnOff;
                if (callback != null) callback(true);
            }
            if (self.m_transitionAlpha < 1f) self.ApplyTransition(a_timeDelta, a_isRectify);
            behaviours = self.lightBehaviours;
            for (int i = 0; i < behaviours.Length; i++) behaviours[i].PostTick(self, a_timeDelta, self.m_randomValue);
            self.SetLightComponent();
        }

        // @ 0x18068E660
        [Restores("LightMod", "IsLightActive")]
        public static bool LightMod_IsLightActive(LightMod self) {
            if (!self.ModVals.bEnabled) return self.m_transitionAlpha < 1f;
            return true;
        }

        // @ 0x18068E680
        [Restores("LightMod", "IsInTransition")]
        public static bool LightMod_IsInTransition(LightMod self) => self.m_transitionAlpha < 1f;

        // @ 0x18068E6A0: picks a random turn-on / turn-off transition, tells the listeners, begins it.
        [Restores("LightMod", "SetTransition")]
        public static void LightMod_SetTransition(LightMod self, bool a_enabledState) {
            self.m_transitionAlpha = 0f;
            if (!a_enabledState) {
                LightTransitionBaseSO transition = null;
                LightTransitionBaseSO[] list = self.lightTurnOff;
                if (list != null && list.Length != 0) transition = list[Rando.global.Next(0, self.lightTurnOff.Length)];
                self.m_activeTransition = transition;
                Action<bool> callback = self.OnLightTurnOff;
                if (callback != null) callback(false);
            } else {
                LightTransitionBaseSO transition = null;
                LightTransitionBaseSO[] list = self.lightTurnOn;
                if (list != null && list.Length != 0) transition = list[Rando.global.Next(0, self.lightTurnOn.Length)];
                self.m_activeTransition = transition;
                Action<bool> callback = self.OnLightTurnOn;
                if (callback != null) callback(false);
            }
            if (self.m_activeTransition != null) self.m_activeTransition.Begin(self);
        }

        // @ 0x18068E990
        [Restores("LightMod", "ApplyTransition")]
        public static void LightMod_ApplyTransition(LightMod self, float a_timeDelta, bool a_isRectify) {
            if (self.m_activeTransition != null) {
                float alpha = self.m_transitionAlpha;
                float step;
                if (!a_isRectify) step = a_timeDelta / self.m_activeTransition.GetTransitionTimeframe();
                else step = 1f;
                alpha += step;
                self.m_transitionAlpha = alpha;
                self.m_activeTransition.Tick(self, Mathf.Clamp01(alpha), self.m_randomValue);
                if (self.m_transitionAlpha < 1f) return;
                self.m_activeTransition = null;
                return;
            }
            if (a_isRectify) a_timeDelta = 1f;
            a_timeDelta += self.m_transitionAlpha;
            self.m_transitionAlpha = a_timeDelta;
            float intensity = self.ModVals.intensity;
            if (!self.ModVals.bEnabled) self.ModVals.intensity = (1f - Mathf.Clamp01(a_timeDelta)) * intensity;
            else self.ModVals.intensity = Mathf.Clamp01(a_timeDelta) * intensity;
        }

        // @ 0x18068EC20: colours brighter than 1 are normalised and the excess moves into the intensity.
        [Restores("LightMod", "SetLightComponent")]
        public static void LightMod_SetLightComponent(LightMod self) {
            if (!self.ModVals.bEnabled && self.m_transitionAlpha >= 1f) {
                self.m_lightRef.enabled = false;
                return;
            }
            self.m_lightRef.enabled = true;
            self.ModVals.color.a = 1f;
            float max = Mathf.Max(new float[] { self.ModVals.color.r, self.ModVals.color.g, self.ModVals.color.b });
            if (max > 1f) {
                self.ModVals.color.r /= max;
                self.ModVals.color.g /= max;
                self.ModVals.color.b /= max;
                self.m_lightRef.intensity = max * self.ModVals.intensity;
                self.m_lightRef.color = self.ModVals.color;
            } else {
                self.m_lightRef.intensity = self.ModVals.intensity;
                self.m_lightRef.color = self.ModVals.color;
            }
        }

        // @ 0x18068EF10
        [Restores("LightMod", "OnCodeDrivenBegin")]
        public static void LightMod_OnCodeDrivenBegin(LightMod self) {
            self.m_codeHookEnabled = true;
        }

        // @ 0x18068EF20
        [Restores("LightMod", "OnCodeDrivenEnd")]
        public static void LightMod_OnCodeDrivenEnd(LightMod self) {
            self.m_codeHookEnabled = false;
        }

        // @ 0x18068EF30
        [Restores("LightMod", "OnCodeDrivenRectify")]
        public static void LightMod_OnCodeDrivenRectify(LightMod self, bool a_isLightActive) {
            self.m_codeHookEnabled = a_isLightActive;
            self.UpdateLight(SingletonManager<TimeManager>.Instance.AppTime_LastDelta, true, true);
        }

        // @ 0x18068EFA0. Native logs the missing-bind error (Log.Error(object, Object)) and carries on.
        [Restores("LightMod", "SetTriColSync")]
        public static void LightMod_SetTriColSync(LightMod self, LightDataTriColSyncSO a_triColSyncRef) {
            if (self.m_triColSync == null) {
                VisualSpiceBind spiceBind = self.GetComponent<VisualSpiceBind>();
                if (spiceBind == null) Log.Error((object)"ERROR: no VisualSpiceBind found!", null);
                self.m_triColSync = new LightMod.TriColSyncData {
                    m_triColLatest = Color.white,
                    m_triColLatestSecondary = Color.white,
                    m_triColRef = spiceBind,
                    m_triColSyncRef = a_triColSyncRef
                };
            }
            self.m_triColSync.m_triColRef.m_OnPaletteChange -= self.UpdateTriColLatest;
            self.m_triColSync.m_triColRef.m_OnPaletteChange += self.UpdateTriColLatest;
            VisualSpiceBind bind = self.m_triColSync.m_triColRef;
            bind.EvaluateMaterialParams(bind.MaterialSeed);
        }

        // @ 0x18068F4A0
        [Restores("LightMod", "ClearTriColSync")]
        public static void LightMod_ClearTriColSync(LightMod self) {
            self.m_triColSync.m_triColRef.m_OnPaletteChange -= self.UpdateTriColLatest;
        }

        // @ 0x18068F610
        [Restores("LightMod", "UpdateTriColLatest")]
        public static void LightMod_UpdateTriColLatest(LightMod self, ColourPalette a_palette) {
            switch (self.m_triColSync.m_triColSyncRef.m_triColIndex) {
                case LightDataTriColSyncSO.TriColIndex.R_Primary:
                    self.m_triColSync.m_triColLatest = ColourPalette.__f_m_colour1(ref a_palette);
                    break;
                case LightDataTriColSyncSO.TriColIndex.G_Secondary:
                    self.m_triColSync.m_triColLatest = ColourPalette.__f_m_colour2(ref a_palette);
                    break;
                case LightDataTriColSyncSO.TriColIndex.B_Tertiary:
                    self.m_triColSync.m_triColLatest = ColourPalette.__f_m_colour3(ref a_palette);
                    break;
                case LightDataTriColSyncSO.TriColIndex.MIX_G_B:
                    self.m_triColSync.m_triColLatest =
                        Color.Lerp(ColourPalette.__f_m_colour2(ref a_palette), ColourPalette.__f_m_colour3(ref a_palette), 0.5f);
                    break;
                case LightDataTriColSyncSO.TriColIndex.ANIM_G_B:
                    self.m_triColSync.m_triColLatest = ColourPalette.__f_m_colour2(ref a_palette);
                    self.m_triColSync.m_triColLatestSecondary = ColourPalette.__f_m_colour3(ref a_palette);
                    break;
            }
        }

        // @ 0x18068F9A0
        [Restores("LightMod", "ApplyTriColSync")]
        public static void LightMod_ApplyTriColSync(LightMod self) {
            LightDataTriColSyncSO.TriColIndex index = self.m_triColSync.m_triColSyncRef.m_triColIndex;
            if ((uint)index < 4u) {
                self.ModVals.color = self.ModVals.color * self.m_triColSync.m_triColLatest;
                return;
            }
            if (index != LightDataTriColSyncSO.TriColIndex.ANIM_G_B) return;
            LightDataTriColSyncSO sync = self.m_triColSync.m_triColSyncRef;
            float time = SingletonManager<TimeManager>.Instance.AppTime_Last * sync.m_animSpeed;
            if (sync.m_randomPhase) time += self.m_randomValue;
            float curve = self.m_triColSync.m_triColSyncRef.m_animCurve.Evaluate(time - Mathf.Floor(time));
            LightMod.TriColSyncData data = self.m_triColSync;
            self.ModVals.color = Color.Lerp(data.m_triColLatest, data.m_triColLatestSecondary, curve) * self.ModVals.color;
        }

        // ==== LightDataBaseSO =====================================================================
        [Restores("LightDataBaseSO", "get_m_orderOfOperation")]
        public static int LightDataBase_get_m_orderOfOperation(LightDataBaseSO self) => 0;

        [Restores("LightDataBaseSO", "OnSetBindsInternal")]
        public static void LightDataBase_OnSetBindsInternal(LightDataBaseSO self, LightMod a_lightMod, bool a_isFreshlyCreated) { }

        [Restores("LightDataBaseSO", "OnClearBindsInternal")]
        public static void LightDataBase_OnClearBindsInternal(LightDataBaseSO self, LightMod a_lightMod) { }

        // ==== LightDataAnimatedSO =================================================================
        [Restores("LightDataAnimatedSO", "RequiresUpdatePerCamera")]
        public static bool LightDataAnimated_RequiresUpdatePerCamera(LightDataAnimatedSO self) => false;

        // @ 0x18068D020: multiplies the light colour by a looping gradient.
        [Restores("LightDataAnimatedSO", "Tick")]
        public static void LightDataAnimated_Tick(LightDataAnimatedSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) {
            float time = SingletonManager<TimeManager>.Instance.AppTime_Last * self.m_timeRange;
            if (self.m_randomisePhasePerInstance) time += a_instanceRandVal;
            Color gradient = self.m_colorGradient.Evaluate(time - Mathf.Floor(time));
            a_lightMod.ModVals.color = a_lightMod.ModVals.color * gradient;
        }

        [Restores("LightDataAnimatedSO", "PostTick")]
        public static void LightDataAnimated_PostTick(LightDataAnimatedSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) { }

        // ==== LightDataLXRadiosityInjectionSO =====================================================
        [Restores("LightDataLXRadiosityInjectionSO", "RequiresUpdatePerCamera")]
        public static bool LightDataLX_RequiresUpdatePerCamera(LightDataLXRadiosityInjectionSO self) => false;

        [Restores("LightDataLXRadiosityInjectionSO", "Tick")]
        public static void LightDataLX_Tick(LightDataLXRadiosityInjectionSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) { }

        // ==== LightDataSkyPortalSO ================================================================
        // @ 0x18068D8A0
        [Restores("LightDataSkyPortalSO", ".ctor")]
        public static void LightDataSkyPortal_ctor(LightDataSkyPortalSO self) {
            self.m_sunStrength = 1f;
            self.m_skyStrength = 1f;
        }

        // @ 0x18068D510: sun + sky colour of the active camera's time of day (or the global defaults).
        [Restores("LightDataSkyPortalSO", "Tick")]
        public static void LightDataSkyPortal_Tick(LightDataSkyPortalSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) {
            switch (self.m_PortalOpType) {
                case LightDataSkyPortalSO.OpType.DISABLED_OUTSIDE:
                    a_lightMod.ModVals.bEnabled = a_lightMod.IsInterior;
                    break;
                case LightDataSkyPortalSO.OpType.DISABLED_INSIDE:
                    a_lightMod.ModVals.bEnabled = !a_lightMod.IsInterior;
                    break;
            }
            if (!self.m_UseGlobalToD) {
                SharedRenderParamsSO renderParams = RenderManager.GetActiveSharedRenderParams();
                if (renderParams != null) {
                    Color current = a_lightMod.ModVals.color;
                    SharedRenderParamsSO.TODParams tod = renderParams.m_timeOfDayParams;
                    a_lightMod.ModVals.color = (tod.sunCol * self.m_sunStrength + tod.skyCol * self.m_skyStrength) * current;
                }
                return;
            }
            Color baseColor = a_lightMod.ModVals.color;
            Color sun = self.m_sunStrength * SingletonManager<TimeOfDayManager>.Instance.m_globalDefaultSunColor;
            Color sky = self.m_skyStrength * SingletonManager<TimeOfDayManager>.Instance.m_globalDefaultSkyColor;
            a_lightMod.ModVals.color = (sun + sky) * baseColor;
        }

        [Restores("LightDataSkyPortalSO", "PostTick")]
        public static void LightDataSkyPortal_PostTick(LightDataSkyPortalSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) { }

        // ==== LightDataTimeOfDaySO ================================================================
        // @ 0x18068DA20
        [Restores("LightDataTimeOfDaySO", ".ctor")]
        public static void LightDataTimeOfDay_ctor(LightDataTimeOfDaySO self) {
            self.m_alwaysOnIndoors = true;
        }

        [Restores("LightDataTimeOfDaySO", "RequiresUpdatePerCamera")]
        public static bool LightDataTimeOfDay_RequiresUpdatePerCamera(LightDataTimeOfDaySO self) => false;

        // @ 0x18068D8C0
        [Restores("LightDataTimeOfDaySO", "Tick")]
        public static void LightDataTimeOfDay_Tick(LightDataTimeOfDaySO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) {
            if (self.m_alwaysOnIndoors && a_lightMod.IsInterior) {
                a_lightMod.ModVals.bEnabled = true;
                return;
            }
            float variance = a_instanceRandVal * self.m_secondVariance;
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            // approx: inlined TimeWindow.IsInTimeWindow(CalendarData, float, CalendarTime) (same statements as the restored callee)
            a_lightMod.ModVals.bEnabled = self.m_timeWindow.IsInTimeWindow(calendar.m_data, variance, calendar.m_time);
        }

        [Restores("LightDataTimeOfDaySO", "PostTick")]
        public static void LightDataTimeOfDay_PostTick(LightDataTimeOfDaySO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) { }

        // ==== LightDataTriColSyncSO ===============================================================
        // @ 0x18068DBF0
        [Restores("LightDataTriColSyncSO", ".ctor")]
        public static void LightDataTriColSync_ctor(LightDataTriColSyncSO self) {
            self.m_animSpeed = 1f;
            self.m_randomPhase = true;
        }

        [Restores("LightDataTriColSyncSO", "RequiresUpdatePerCamera")]
        public static bool LightDataTriColSync_RequiresUpdatePerCamera(LightDataTriColSyncSO self) => false;

        // @ 0x18068DA30
        [Restores("LightDataTriColSyncSO", "OnSetBindsInternal")]
        public static void LightDataTriColSync_OnSetBindsInternal(LightDataTriColSyncSO self, LightMod a_lightMod, bool a_isFreshlyCreated) {
            a_lightMod.SetTriColSync(self);
        }

        // @ 0x18068DA60: LightMod.ClearTriColSync inlined (unhooks the palette listener).
        [Restores("LightDataTriColSyncSO", "OnClearBindsInternal")]
        public static void LightDataTriColSync_OnClearBindsInternal(LightDataTriColSyncSO self, LightMod a_lightMod) {
            a_lightMod.m_triColSync.m_triColRef.m_OnPaletteChange -= a_lightMod.UpdateTriColLatest;
        }

        // @ 0x18068DBD0
        [Restores("LightDataTriColSyncSO", "Tick")]
        public static void LightDataTriColSync_Tick(LightDataTriColSyncSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) {
            a_lightMod.ApplyTriColSync();
        }

        [Restores("LightDataTriColSyncSO", "PostTick")]
        public static void LightDataTriColSync_PostTick(LightDataTriColSyncSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) { }

        // ==== LightTransitionCurveSO ==============================================================
        // @ 0x1806906A0
        [Restores("LightTransitionCurveSO", ".ctor")]
        public static void LightTransitionCurve_ctor(LightTransitionCurveSO self) {
            self.m_transitionLifeTime = 1f;
            self.m_transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        // @ 0x1806903F0
        [Restores("LightTransitionCurveSO", "Begin")]
        public static void LightTransitionCurve_Begin(LightTransitionCurveSO self, LightMod a_lightMod) {
            if (self.m_soundOnTransition != null) {
                AudioManager audioManager = SingletonManager<AudioManager>.Instance;
                audioManager.PlaySoundPositional(a_lightMod.transform.position, self.m_soundOnTransition, true, false);
            }
        }

        // @ 0x1806905F0
        [Restores("LightTransitionCurveSO", "Tick")]
        public static void LightTransitionCurve_Tick(LightTransitionCurveSO self, LightMod a_lightMod, float a_transitionAlpha, float a_instanceRandVal) {
            float intensity = a_lightMod.ModVals.intensity;
            a_lightMod.ModVals.intensity = self.m_transitionCurve.Evaluate(a_transitionAlpha) * intensity;
        }

        // ==== LightModObjectEnableDisable =========================================================
        // @ 0x18068FC80
        [Restores("LightModObjectEnableDisable", "Awake")]
        public static void LightModObject_Awake(LightModObjectEnableDisable self) {
            self.m_lightModRef.OnLightTurnOn += self.TurnOn;
            self.m_lightModRef.OnLightTurnOff += self.TurnOff;
        }

        // @ 0x18068FF00
        [Restores("LightModObjectEnableDisable", "TurnOn")]
        public static void LightModObject_TurnOn(LightModObjectEnableDisable self, bool a_isRectify) {
            GameObject[] targets = self.m_targetObjects;
            for (int i = 0; i < targets.Length; i++) targets[i].SetActive(true);
        }

        // @ 0x180690000
        [Restores("LightModObjectEnableDisable", "TurnOff")]
        public static void LightModObject_TurnOff(LightModObjectEnableDisable self, bool a_isRectify) {
            GameObject[] targets = self.m_targetObjects;
            for (int i = 0; i < targets.Length; i++) targets[i].SetActive(false);
        }

        // ==== LightModParticleEnableDisable =======================================================
        // @ 0x180690100
        [Restores("LightModParticleEnableDisable", "Awake")]
        public static void LightModParticle_Awake(LightModParticleEnableDisable self) {
            self.m_lightModRef.OnLightTurnOn += self.TurnOn;
            self.m_lightModRef.OnLightTurnOff += self.TurnOff;
        }

        // @ 0x180690380
        [Restores("LightModParticleEnableDisable", "TurnOn")]
        public static void LightModParticle_TurnOn(LightModParticleEnableDisable self, bool a_isRectify) {
            self.m_rootParticleSystem.Play(true);
        }

        // @ 0x1806903B0: a rectify (state restore) also clears the live particles.
        [Restores("LightModParticleEnableDisable", "TurnOff")]
        public static void LightModParticle_TurnOff(LightModParticleEnableDisable self, bool a_isRectify) {
            if (!a_isRectify) self.m_rootParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            else self.m_rootParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
