using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Audio;
using Core.Calendar;
using Core.Sim.Systems;
using Core.Managers;
using Core.Managers.Common;
using Core.Visuals.Types.Components;
using Core.Tools.Extensions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): construction visuals (scaffold / ribbon / tarp state binds, construction tarp and frame).
    public static class R8VisBindAConstruct {
        const string TS = "Core.Visuals.Types.Components.ConstructionStateBind";

        // =====================================================================================
        // ConstructionStateBind (0x180af7750..0x180af9260)
        // =====================================================================================
        [Restores(TS, ".ctor")]
        public static void State_Ctor(ConstructionStateBind self) { }

        [Restores(TS, ".cctor")]
        public static void State_Cctor() => ConstructionStateBind.s_animDilate = 0.5f;

        // Caches the rest pose of both scaffold levels.
        [Restores(TS, "Awake")]
        public static void State_Awake(ConstructionStateBind self) {
            self.m_cachedRotLevel1 = new Quaternion[self.m_scaffRefLevel1.Length];
            self.m_cachedRotLevel2 = new Quaternion[self.m_scaffRefLevel2.Length];
            self.m_cachedPosLevel1 = new Vector3[self.m_scaffRefLevel1.Length];
            self.m_cachedPosLevel2 = new Vector3[self.m_scaffRefLevel2.Length];
            for (int i = 0; i < self.m_scaffRefLevel1.Length; i++) {
                self.m_cachedRotLevel1[i] = self.m_scaffRefLevel1[i].localRotation;
                self.m_cachedPosLevel1[i] = self.m_scaffRefLevel1[i].localPosition;
            }
            for (int i = 0; i < self.m_scaffRefLevel2.Length; i++) {
                self.m_cachedRotLevel2[i] = self.m_scaffRefLevel2[i].localRotation;
                self.m_cachedPosLevel2[i] = self.m_scaffRefLevel2[i].localPosition;
            }
        }

        [Restores(TS, "PrimeAnimState")]
        public static void State_PrimeAnimState(ConstructionStateBind self, int a_elementIndex, int a_numElements) {
            self.m_baseAnimOffset = (float)a_elementIndex / (float)a_numElements;
            self.SetRibbonAnimState(false, true);
        }

        [Restores(TS, "SetRibbonAnimState")]
        public static void State_SetRibbonAnimState(ConstructionStateBind self, bool a_isRibbonVisible, bool a_isInstant) {
            if (self.m_ribbonAnimRef == null) return;
            if (!a_isInstant) {
                if (a_isRibbonVisible) self.m_ribbonAnimRef.AnimateIn(true, 0f, null);
                else self.m_ribbonAnimRef.AnimateOut(false, 0f, null);
            } else {
                if (a_isRibbonVisible) self.m_ribbonAnimRef.SnapToActive();
                else self.m_ribbonAnimRef.SnapToInactive();
            }
        }

        [Restores(TS, "SetTarpAnimState")]
        public static void State_SetTarpAnimState(ConstructionStateBind self, Vector3 a_localTarpPos, Vector3 a_localTarpScale) {
            if (self.m_tarpRef == null) return;
            self.m_tarpRef.localPosition = a_localTarpPos;
            self.m_tarpRef.localScale = a_localTarpScale;
        }

        // Scaffold poles rise / tilt along the anim-param curves (group 0 = level 1, group 1 = level 2); a beat sound plays
        // whenever the alpha crosses one of the thresholds.
        [Restores(TS, "SetScaffAnimState")]
        public static void State_SetScaffAnimState(ConstructionStateBind self, float a_animAlpha, bool a_isInstant) {
            float alpha = Mathf.Clamp01(a_animAlpha / ConstructionStateBind.s_animDilate - self.m_baseAnimOffset);
            if (!a_isInstant && self.m_constructBeatSound != null) {
                float[] thresholds = self.m_soundThresholds;
                for (int i = 0; i < thresholds.Length; i++) {
                    float t = thresholds[i];
                    float prev = self.m_prevAlpha;
                    if ((prev > t && t >= alpha) || (t >= prev && alpha > t))
                        SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_constructBeatSound, true, false);
                }
            }
            self.m_prevAlpha = alpha;
            if (self.m_scaffRefLevel1 != null && self.m_scaffRefLevel1.Length != 0) {
                Vector3 offset = Vector3.zero;
                ConstructionAnimParamsSO.AnimGroup group = self.m_constructAnimParams.m_animGroupByDepth[0];
                offset.y = group.m_localPosY.Evaluate(alpha);
                Quaternion rot = Quaternion.Euler(self.m_constructAnimParams.m_animGroupByDepth[0].m_localRotX.Evaluate(alpha), 0f, 0f);
                for (int i = 0; i < self.m_scaffRefLevel1.Length; i++) {
                    Transform t = self.m_scaffRefLevel1[i];
                    t.localPosition = self.m_cachedPosLevel1[i] + offset;
                    self.m_scaffRefLevel1[i].localRotation = self.m_cachedRotLevel1[i] * rot;
                }
            }
            if (self.m_scaffRefLevel2 != null && self.m_scaffRefLevel2.Length != 0) {
                Vector3 offset = Vector3.zero;
                ConstructionAnimParamsSO.AnimGroup group = self.m_constructAnimParams.m_animGroupByDepth[1];
                offset.y = group.m_localPosY.Evaluate(alpha);
                Quaternion rot = Quaternion.Euler(self.m_constructAnimParams.m_animGroupByDepth[1].m_localRotX.Evaluate(alpha), 0f, 0f);
                for (int i = 0; i < self.m_scaffRefLevel2.Length; i++) {
                    Transform t = self.m_scaffRefLevel2[i];
                    t.localPosition = self.m_cachedPosLevel2[i] + offset;
                    self.m_scaffRefLevel2[i].localRotation = self.m_cachedRotLevel2[i] * rot;
                }
            }
        }

        [Restores(TS, "OnComponentUpdated")]
        public static void State_OnComponentUpdated(ConstructionStateBind self, int a_actorId) => self.Refresh(false);

        [Restores(TS, "Refresh")]
        public static void State_Refresh(ConstructionStateBind self, bool a_force) {
            ConstructionActorType.Component conC = ConstructionActorType.Component.Components.Get(self.m_actorId);
            ConstructionActorType.Component.EState state = conC.State;
            if (!a_force && self.m_prevState.HasValue && self.m_prevState.Value == state) return;
            self.InformActions(self.m_targetState == state, a_force);
            self.m_prevState = state;
        }

        [Restores(TS, "OnSetBindsInternal")]
        public static void State_OnSetBindsInternal(ConstructionStateBind self, bool a_isFreshlyCreated) {
            ComponentManager.Instance.Events.AddEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnComponentUpdated));
            self.Refresh(true);
        }

        [Restores(TS, "OnClearBindsInternal")]
        public static void State_OnClearBindsInternal(ConstructionStateBind self) {
            ComponentManager.Instance.Events.RemoveEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnComponentUpdated));
            self.m_prevState = null;
        }
    
        // =====================================================================================
        // ConstructionTarp (0x180af92a0..0x180afbb60): tarp tiles laid over the footprint while a prop is built.
        // =====================================================================================
        const string TT = "Core.Visuals.Types.Components.ConstructionTarp";

        [Restores(TT, ".ctor")]
        public static void Tarp_Ctor(ConstructionTarp self) => self.m_childBinds = new List<ConstructionStateBind>();

        [Restores(TT, "Teardown")]
        public static void Tarp_Teardown(ConstructionTarp self) {
            self.m_isVisualActive = false;
            // Inlined ConstructVisAnim.Reset().
            self.m_constructVisAnim.Reset();
            foreach (ConstructionStateBind bind in self.m_childBinds) {
                bind.SetRibbonAnimState(false, true);
                bind.Clear();
                bind.gameObject.SafeDestroy();
            }
            self.m_childBinds.Clear();
            if (self.m_hideVisualsOnActive != null) self.m_hideVisualsOnActive.SetActive(true);
        }

        // Corner / side / centre tiles around the footprint bounds (1-wide strips use the 1x pieces), then the build and
        // ribbon-cut particle anchors are placed around the centre.
        [Restores(TT, "CreateVisual")]
        public static void Tarp_CreateVisual(ConstructionTarp self, List<Vector2Int> a_footprint) {
            if (self.m_isVisualActive) return;
            self.m_isVisualActive = true;
            self.m_constructVisAnim.Reset();
            RectInt bounds = FootprintModule.GetBounds(a_footprint, true);
            if (bounds.height == 1 || bounds.width == 1) {
                if (bounds.height == 1 && bounds.width == 1) {
                    self.Place(self.m_1x1Asset, new Vector2Int(bounds.x, bounds.y), 0f);
                } else {
                    float rot = 0f;
                    if (bounds.height > 1) rot = -90f;
                    self.Place(self.m_1xSideAsset, new Vector2Int(bounds.xMin, bounds.yMin), rot);
                    self.Place(self.m_1xSideAsset, new Vector2Int(bounds.xMax - 1, bounds.yMax - 1), rot + 180f);
                    if (bounds.height == 1) {
                        for (int x = bounds.xMin + 1; x < bounds.xMax - 1; x++)
                            self.Place(self.m_1xCentreAsset, new Vector2Int(x, bounds.yMin), rot);
                    } else if (bounds.width == 1) {
                        for (int y = bounds.yMin + 1; y < bounds.yMax - 1; y++)
                            self.Place(self.m_1xCentreAsset, new Vector2Int(bounds.xMin, y), rot);
                    }
                }
            } else {
                self.Place(self.m_cornerAsset, new Vector2Int(bounds.xMax - 1, bounds.yMin), 0f);
                self.Place(self.m_cornerAsset, new Vector2Int(bounds.xMin, bounds.yMin), 90f);
                self.Place(self.m_cornerAsset, new Vector2Int(bounds.xMin, bounds.yMax - 1), 180f);
                self.Place(self.m_cornerAsset, new Vector2Int(bounds.xMax - 1, bounds.yMax - 1), 270f);
                for (int x = bounds.xMin + 1; x < bounds.xMax - 1; x++) {
                    self.Place(self.m_sideAsset, new Vector2Int(x, bounds.yMin), 0f);
                    self.Place(self.m_sideAsset, new Vector2Int(x, bounds.yMax - 1), 180f);
                }
                for (int y = bounds.yMin + 1; y < bounds.yMax - 1; y++) {
                    self.Place(self.m_sideAsset, new Vector2Int(bounds.xMin, y), 90f);
                    self.Place(self.m_sideAsset, new Vector2Int(bounds.xMax - 1, y), 270f);
                }
                for (int y = bounds.yMin + 1; y < bounds.yMax - 1; y++)
                    for (int x = bounds.xMin + 1; x < bounds.xMax - 1; x++)
                        self.Place(self.m_centreAsset, new Vector2Int(x, y), 0f);
            }
            self.transform.localPosition = Core.Grids.GridCell.s_cellAABBHalfExtentV3;
            self.m_childBinds.Shuffle();
            for (int i = 0; i < self.m_childBinds.Count; i++)
                self.m_childBinds[i].PrimeAnimState(i + 1, self.m_childBinds.Count);
            if (self.m_hideVisualsOnActive != null) self.m_hideVisualsOnActive.SetActive(false);
            Vector3 half = Core.Grids.GridCell.s_cellAABBHalfExtentV3;
            // Inlined RectInt.center.
            float cx = ((float)bounds.width * 0.5f + (float)bounds.x) - half.x;
            float cz = ((float)bounds.height * 0.5f + (float)bounds.y) - half.z;
            self.m_buildParticleTransform.localPosition = new Vector3(cx, 0f, cz);
            self.m_buildParticleTransform.localScale = new Vector3(bounds.xMax - bounds.xMin + 1, 1f, bounds.yMax - bounds.yMin + 1);
            self.m_ribbonCutParticlesTransform[0].localPosition = new Vector3(((-cx + -cx) - 0.1f) + cx, 0f, ((-cz + -cz) - 0.1f) + cz);
            self.m_ribbonCutParticlesTransform[1].localPosition = new Vector3(((cx + cx) + 0.1f) + cx, 0f, ((-cz + -cz) - 0.1f) + cz);
        }

        [Restores(TT, "Place")]
        public static void Tarp_Place(ConstructionTarp self, AssetReferenceGameObject a_asset, Vector2Int a_location, float a_rotation) {
            // Native inlines Create(a_asset) here.
            GameObject go = self.Create(a_asset);
            go.transform.SetParent(self.transform, false);
            go.transform.localPosition = new Vector3(a_location.x, 0f, a_location.y);
            go.transform.localRotation = Quaternion.AngleAxis(a_rotation, Vector3.up);
            ConstructionStateBind bind = go.GetComponent<ConstructionStateBind>();
            self.m_childBinds.Add(bind);
            // Inlined ActorVisualBind.Bind(m_actorId, false).
            bind.Bind(self.m_actorId, false);
        }

        [Restores(TT, "Create")]
        public static GameObject Tarp_Create(ConstructionTarp self, AssetReferenceGameObject a_asset) => InstantiateNow(a_asset);

        // Native: a_asset.InstantiateAsync(null, false) + WaitForCompletion() + Result.
        internal static GameObject InstantiateNow(AssetReferenceGameObject a_asset) {
#if UNITY_EDITOR
            // approx: the export has no Addressables catalog, so in the Editor the prefab is resolved through the exported-asset
            // provider and instantiated (same as ActorVisuals.InstantiateVisual).
            return UnityEngine.Object.Instantiate(GGT.Recovery.ExportedAssets.Load<GameObject>(a_asset));
#else
            var handle = a_asset.InstantiateAsync(null, false);
            handle.WaitForCompletion();
            return handle.Result;
#endif
        }

        static bool Tarp_IsBuilding(ConstructionActorType.Component.EState a_state) =>
            (uint)(a_state - ConstructionActorType.Component.EState.UnderConstruction_Up) <= 3u;

        [Restores(TT, "OnSetBindsInternal")]
        public static void Tarp_OnSetBindsInternal(ConstructionTarp self, bool a_isFreshlyCreated) {
            ConstructionActorType.Component conC = ConstructionActorType.Component.Components.Get(self.m_actorId);
            if (Tarp_IsBuilding(conC.State)) self.UpdateVisual(!a_isFreshlyCreated);
            // Inlined UpdateManager.Add(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            ComponentManager.Instance.Events.AddEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnConstructionUpdated));
            ComponentManager.Instance.Events.AddEventListener<FootprintModule.Component>(self.m_actorId, new EventDelegate(self.OnFootprintUpdated));
        }

        [Restores(TT, "OnFootprintUpdated")]
        public static void Tarp_OnFootprintUpdated(ConstructionTarp self, int a_actorId) {
            ConstructionActorType.Component conC = ConstructionActorType.Component.Components.Get(a_actorId);
            if (!Tarp_IsBuilding(conC.State)) return;
            self.Teardown();
            self.UpdateVisual(true);
        }

        [Restores(TT, "OnConstructionUpdated")]
        public static void Tarp_OnConstructionUpdated(ConstructionTarp self, int a_actorId) {
            ConstructionActorType.Component conC = ConstructionActorType.Component.Components.Get(a_actorId);
            if (conC.State != ConstructionActorType.Component.EState.ReadyToComplete) return;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            audio.PlaySoundPositional(self.m_buildParticleTransform.position, self.m_ribbonReadyToCutSound, true, false);
        }

        [Restores(TT, "OnClearBindsInternal")]
        public static void Tarp_OnClearBindsInternal(ConstructionTarp self) {
            self.Teardown();
            // Inlined UpdateManager.Remove(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            ComponentManager.Instance.Events.RemoveEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnConstructionUpdated));
            ComponentManager.Instance.Events.RemoveEventListener<FootprintModule.Component>(self.m_actorId, new EventDelegate(self.OnFootprintUpdated));
        }

        [Restores(TT, "OnUpdate")]
        public static void Tarp_OnUpdate(ConstructionTarp self) => self.UpdateVisual(false);

        [Restores(TT, "UpdateVisual")]
        public static void Tarp_UpdateVisual(ConstructionTarp self, bool a_isInstant) {
            ConstructionActorType.Component conC = ConstructionActorType.Component.Components.Get(self.m_actorId);
            if (!Tarp_IsBuilding(conC.State)) {
                self.Teardown();
                return;
            }
            if (!self.m_isVisualActive) {
                FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.m_actorId);
                self.CreateVisual(footprintC.Footprint);
            }
            self.m_constructVisAnim.UpdateVisual(a_isInstant, self.m_childBinds, self.m_buildParticleTransform, self.m_beginTarpConstructSound,
                self.m_ribbonCutParticlesTransform, self.m_ribbonCutSound, self.m_cheerSound, self.m_buildParticlesPrefab,
                self.m_ribbonCutParticlesPrefab, ref conC);
        }

        // =====================================================================================
        // ConstructVisAnim
        // =====================================================================================
        const string TA = "Core.Visuals.Types.Components.ConstructVisAnim";

        [Restores(TA, ".ctor")]
        public static void Anim_Ctor(ConstructVisAnim self) { }

        // Drives the tarp tiles from the build timer (rise / scaffold curves), the construct-in FX + sound when building starts,
        // and the ribbon (shown while ReadyToComplete; cutting it plays the ribbon FX, ribbon-cut sound and cheer).
        [Restores(TA, "UpdateVisual")]
        public static void Anim_UpdateVisual(ConstructVisAnim self, bool a_isInstant, List<ConstructionStateBind> a_childBinds, Transform a_constructInParticlesT,
                SoundData a_beginTarpConstructSound, Transform[] a_ribbonCutParticlesT, SoundData a_ribbonCutSound, SoundData a_cheerSound,
                GameObject a_constructFX, GameObject a_ribbonCutFX, ref ConstructionActorType.Component conC) {
            ConstructionActorType.Component.EState state = conC.State;
            float alpha;
            if (state == ConstructionActorType.Component.EState.UnderConstruction_Wait || state == ConstructionActorType.Component.EState.ReadyToComplete) {
                alpha = 1f;
            } else {
                float percent = conC.TimeRemaining.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
                if (conC.State == ConstructionActorType.Component.EState.UnderConstruction_Down) {
                    alpha = 1f - percent;
                } else {
                    alpha = percent;
                    if (conC.State == ConstructionActorType.Component.EState.UnderConstruction_Up && ConstructVisAnim.__f_m_prevAlpha(self) <= 0f && percent > 0f) {
                        Vector3 position = a_constructInParticlesT.position;
                        Quaternion rotation = a_constructInParticlesT.rotation;
                        GenericPooling.PoolObject_Particles fx = GenericPooling.GetParticleObjectFromPool(a_constructFX, position, rotation, true, 1);
                        fx.GO.transform.localScale = a_constructInParticlesT.localScale;
                        if (a_beginTarpConstructSound != null)
                            SingletonManager<AudioManager>.Instance.PlaySoundPositional(position, a_beginTarpConstructSound, true, false);
                    }
                }
            }
            if (!Mathf.Approximately(ConstructVisAnim.__f_m_prevAlpha(self), alpha)) {
                Vector3 scale = Vector3.one;
                scale.y = ConstructVisAnim.__f_m_animScaleY(self).Evaluate(alpha);
                Vector3 offset = Vector3.zero;
                offset.y = ConstructVisAnim.__f_m_animPosY(self).Evaluate(alpha);
                foreach (ConstructionStateBind bind in a_childBinds) {
                    bind.SetTarpAnimState(offset, scale);
                    bind.SetScaffAnimState(alpha, a_isInstant);
                }
            }
            state = conC.State;
            bool ribbonVisible = state == ConstructionActorType.Component.EState.ReadyToComplete;
            if (a_isInstant || ConstructVisAnim.__f_m_prevRibbonVis(self) != ribbonVisible) {
                ConstructVisAnim.__f_m_prevRibbonVis(self) = ribbonVisible;
                foreach (ConstructionStateBind bind in a_childBinds) bind.SetRibbonAnimState(ribbonVisible, a_isInstant);
                if (!a_isInstant && state != ConstructionActorType.Component.EState.ReadyToComplete) {
                    for (int i = 0; i < a_ribbonCutParticlesT.Length; i++) {
                        Transform t = a_ribbonCutParticlesT[i];
                        GenericPooling.GetParticleObjectFromPool(a_ribbonCutFX, t.position, t.rotation, true, 1);
                    }
                    // Native inlines AudioManager.PlaySoundPositional(Vector3, SoundData, true, false) for both sounds.
                    if (a_ribbonCutSound != null) {
                        AudioManager audio = SingletonManager<AudioManager>.Instance;
                        audio.PlaySoundPositional(a_constructInParticlesT.position, null, a_ribbonCutSound.GetClip(), a_ribbonCutSound.GetVolume(),
                            a_ribbonCutSound.GetPitch(), a_ribbonCutSound.GetDistMul(), true, false);
                    }
                    if (a_cheerSound != null) {
                        AudioManager audio = SingletonManager<AudioManager>.Instance;
                        audio.PlaySoundPositional(a_constructInParticlesT.position, null, a_cheerSound.GetClip(), a_cheerSound.GetVolume(),
                            a_cheerSound.GetPitch(), a_cheerSound.GetDistMul(), true, false);
                    }
                }
            }
            ConstructVisAnim.__f_m_prevAlpha(self) = alpha;
        }

        [Restores(TA, "Reset")]
        public static void Anim_Reset(ConstructVisAnim self) {
            ConstructVisAnim.__f_m_prevAlpha(self) = -1f;
            ConstructVisAnim.__f_m_prevRibbonVis(self) = false;
        }

        // =====================================================================================
        // ConstructionFrameBind (0x180af4fd0..0x180af7590): wooden frame pieces per finished bench interaction.
        // Its <>c__DisplayClass10_0 closure is the C# lambda in ReturnAll.
        // =====================================================================================
        const string TF = "Core.Visuals.Types.Components.ConstructionFrameBind";

        [Restores(TF, ".ctor")]
        public static void Frame_Ctor(ConstructionFrameBind self) => self.m_framePool = new List<GameObject>();

        [Restores(TF, "OnSetBindsInternal")]
        public static void Frame_OnSetBindsInternal(ConstructionFrameBind self, bool a_isFreshlyCreated) {
            ComponentManager.Instance.Events.AddEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnConstructionUpdated));
            self.UpdateVisual(!a_isFreshlyCreated);
        }

        [Restores(TF, "OnClearBindsInternal")]
        public static void Frame_OnClearBindsInternal(ConstructionFrameBind self) {
            ComponentManager.Instance.Events.RemoveEventListener<ConstructionActorType.Component>(self.m_actorId, new EventDelegate(self.OnConstructionUpdated));
            self.ReturnAll(true);
            foreach (GameObject go in self.m_framePool) {
                if (go != null) go.SafeDestroy();
            }
            self.m_framePool.Clear();
        }

        [Restores(TF, "OnConstructionUpdated")]
        public static void Frame_OnConstructionUpdated(ConstructionFrameBind self, int a_actorid) => self.UpdateVisual(false);

        [Restores(TF, "CanBeVisible")]
        public static bool Frame_CanBeVisible(ConstructionFrameBind self, ref ConstructionActorType.Component a_constructionC) {
            if (a_constructionC.State != ConstructionActorType.Component.EState.InteractWithBenches &&
                a_constructionC.State != ConstructionActorType.Component.EState.BenchesComplete) return false;
            return a_constructionC.Interactions != null && a_constructionC.InteractionsComplete != null && a_constructionC.InteractionsComplete.Count != 0;
        }

        [Restores(TF, "AnimateInFrame")]
        public static void Frame_AnimateInFrame(ConstructionFrameBind self, bool a_isInstant, GameObject a_go) {
            TransformAnimator animator = a_go.GetComponent<TransformAnimator>();
            if (!a_isInstant) {
                // Snap out, re-cache, then transition in (TRANSITION_IN) with no end action.
                animator.SnapToInactive();
                animator.InitAndCache();
                animator.m_state = TransformAnimator.State.TRANSITION_IN;
                animator.m_onEndAction.SetListener(null);
                animator.BeginAnim(0f);
                Core.Debugging.Log.Error((object)"FRAME ANIM IN", null);
            } else {
                animator.SnapToActive();
            }
        }

        // One frame piece per side flag (N, S, E, W) of every footprint cell of each construction zone whose bench interaction
        // is complete; each new piece plays the construct beat.
        [Restores(TF, "UpdateVisual")]
        public static void Frame_UpdateVisual(ConstructionFrameBind self, bool a_isInstant) {
            if (!ConstructionActorType.Component.Components.TryGet(self.m_actorId, out ConstructionActorType.Component conC)) return;
            if (self.m_cellData == null) {
                self.m_cellData = new Dictionary<Vector2Int, Dictionary<Vector2Int, GameObject[]>>();
                if (conC.ConstructionZones != null) {
                    foreach (PropActorType.ConstructionZone zone in conC.ConstructionZones)
                        self.m_cellData.Add(zone.Position, new Dictionary<Vector2Int, GameObject[]>());
                }
            }
            // Inlined CanBeVisible(ref conC).
            if ((uint)(conC.State - ConstructionActorType.Component.EState.InteractWithBenches) > 1u || conC.Interactions == null ||
                conC.InteractionsComplete == null || conC.InteractionsComplete.Count == 0) {
                self.ReturnAll(a_isInstant);
                return;
            }
            for (int i = 0; i < conC.Interactions.Count; i++) {
                if (!conC.InteractionsComplete.Contains(conC.Interactions[i])) continue;
                PropActorType.ConstructionZone zone = conC.ConstructionZones[i];
                Vector2Int key = zone.Position;
                if (!self.m_cellData.ContainsKey(key)) self.m_cellData[key] = new Dictionary<Vector2Int, GameObject[]>();
                foreach (FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag> data in zone.FrameLocations) {
                    if (!self.m_cellData[key].ContainsKey(data.Coordinate)) self.m_cellData[key][data.Coordinate] = new GameObject[4];
                    GameObject[] frames = self.m_cellData[key][data.Coordinate];
                    if ((data.Data & FootprintModule.FootprintColliderFlag.N) != 0 && frames[0] == null) {
                        GameObject go = self.GetFrame();
                        go.transform.localPosition = new Vector3(data.Coordinate.x + 1f, 0f, data.Coordinate.y + 1f);
                        go.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up);
                        frames[0] = go;
                        go.SetActive(true);
                        self.AnimateInFrame(a_isInstant, go);
                    }
                    if ((data.Data & FootprintModule.FootprintColliderFlag.S) != 0 && frames[1] == null) {
                        GameObject go = self.GetFrame();
                        go.transform.localPosition = new Vector3(data.Coordinate.x, 0f, data.Coordinate.y);
                        frames[1] = go;
                        go.SetActive(true);
                        self.AnimateInFrame(a_isInstant, go);
                    }
                    if ((data.Data & FootprintModule.FootprintColliderFlag.E) != 0 && frames[2] == null) {
                        GameObject go = self.GetFrame();
                        go.transform.localPosition = new Vector3(data.Coordinate.x + 1f, 0f, data.Coordinate.y + 0f);
                        go.transform.localRotation = Quaternion.AngleAxis(270f, Vector3.up);
                        frames[2] = go;
                        go.SetActive(true);
                        self.AnimateInFrame(a_isInstant, go);
                    }
                    if ((data.Data & FootprintModule.FootprintColliderFlag.W) != 0 && frames[3] == null) {
                        GameObject go = self.GetFrame();
                        go.transform.localPosition = new Vector3(data.Coordinate.x + 0f, 0f, data.Coordinate.y + 1f);
                        go.transform.localRotation = Quaternion.AngleAxis(90f, Vector3.up);
                        frames[3] = go;
                        go.SetActive(true);
                        self.AnimateInFrame(a_isInstant, go);
                    }
                }
                if (!a_isInstant && self.m_constructBeatSound != null)
                    SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_constructBeatSound, true, false);
            }
        }

        // Every placed piece goes back to the pool, animating out one after another (0.15 s apart) unless instant.
        [Restores(TF, "ReturnAll")]
        public static void Frame_ReturnAll(ConstructionFrameBind self, bool a_isInstant) {
            if (self.m_cellData == null) return;
            int index = 0;
            foreach (KeyValuePair<Vector2Int, Dictionary<Vector2Int, GameObject[]>> zone in self.m_cellData) {
                foreach (KeyValuePair<Vector2Int, GameObject[]> cell in zone.Value) {
                    GameObject[] frames = cell.Value;
                    for (int i = 0; i < frames.Length; i++) {
                        GameObject go = frames[i];
                        if (go == null) continue;
                        self.m_framePool.Add(go);
                        if (!a_isInstant) {
                            TransformAnimator animator = go.GetComponent<TransformAnimator>();
                            animator.AnimateOut(false, (float)index * 0.15f, () => self.HideOnEnd(go));
                        } else {
                            go.SetActive(false);
                        }
                        index++;
                    }
                }
            }
            self.m_cellData = null;
        }

        [Restores(TF, "HideOnEnd")]
        public static void Frame_HideOnEnd(ConstructionFrameBind self, GameObject a_gameObject) {
            if (a_gameObject != null) a_gameObject.SetActive(false);
        }

        [Restores(TF, "GetFrame")]
        public static GameObject Frame_GetFrame(ConstructionFrameBind self) {
            if (self.m_framePool.Count > 0) {
                GameObject pooled = self.m_framePool[0];
                self.m_framePool.RemoveAt(0);
                pooled.transform.localPosition = Vector3.zero;
                pooled.transform.localRotation = Quaternion.identity;
                return pooled;
            }
            GameObject go = InstantiateNow(self.m_frameGO);
            go.transform.SetParent(self.transform, false);
            return go;
        }
}
}
