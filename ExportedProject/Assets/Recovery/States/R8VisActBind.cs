using System;
using Animancer;
using Core.Actors;
using Core.Actors.Modules;
using Core.Addressable;
using Core.Debugging;
using Core.Managers.Common;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions: the ActorVisualBind-based actions VisualBindAction_Icon, _EdgeHighlighting,
    // _VehicleAnimOnMove, _Pest and VisTrigger_AnimancerAnim. Translated from isil-annotated/VisualBindAction_*.txt,
    // VisTrigger_AnimancerAnim.txt and objdis of UpdatePositionVehicle / Pest.RefreshPest.
    public static class R8VisActBind {
        const string NS = "Core.Visuals.Types.Components.Actions.";
        const string IC = NS + "VisualBindAction_Icon";
        const string EH = NS + "VisualBindAction_EdgeHighlighting";
        const string VA = NS + "VisualBindAction_VehicleAnimOnMove";
        const string AA = NS + "VisTrigger_AnimancerAnim";
        const string PE = NS + "VisualBindAction_Pest";

        // ======================= VisualBindAction_Icon =======================

        [Restores(IC, "EnsureOpMaterial")]
        public static void Icon_EnsureOpMaterial(VisualBindAction_Icon self) {
            if (self.m_material != null) return;
            if (self.m_materialIndex >= 0 && self.m_materialIndex < self.m_renderer.sharedMaterials.Length) {
                self.m_material = new Material(self.m_renderer.sharedMaterials[self.m_materialIndex]);
                self.SetMaterial(self.m_material);
                return;
            }
            Log.Error((object)string.Format("Material index is out of range :: {0} vs {1}", self.m_materialIndex,
                self.m_renderer.sharedMaterials.Length), self);
        }

        [Restores(IC, "SetMaterial")]
        public static void Icon_SetMaterial(VisualBindAction_Icon self, Material a_material) {
            if (self.m_materialIndex >= 0 && self.m_materialIndex < self.m_renderer.sharedMaterials.Length) {
                Material[] mats = self.m_renderer.sharedMaterials;
                mats[self.m_materialIndex] = a_material;
                self.m_renderer.sharedMaterials = mats;
                return;
            }
            Log.Error((object)string.Format("Material index is out of range :: {0} vs {1}", self.m_materialIndex,
                self.m_renderer.sharedMaterials.Length), self);
        }

        // Finds the bound actor's first component implementing IconModule.IIconProvider and shows its sprite.
        [Restores(IC, "OnSetBindsInternal")]
        public static void Icon_OnSetBindsInternal(VisualBindAction_Icon self, bool a_isFreshlyCreated) {
            self.EnsureOpMaterial();
            if (self.m_spriteLoader == null)
                self.m_spriteLoader = new SpriteLoader();
            self.m_spriteLoader.OnLoadComplete.AddListener(self.OnSpriteLoaded);
            ActorManager.Instance.m_actors.TryGetValue(self.m_actorId, out Actor actor);
            foreach (Type type in actor.ComponentTypes) {
                if (!type.InheritsFrom(typeof(IconModule.IIconProvider))) continue;
                if (!ComponentCache.TryGet(type, out IActorComponent prototype)) continue;
                if (!prototype.TryGet(self.m_actorId)) continue; // fills the cached boxed component
                self.Set(prototype as IconModule.IIconProvider);
                break;
            }
        }

        [Restores(IC, "OnClearBindsInternal")]
        public static void Icon_OnClearBindsInternal(VisualBindAction_Icon self) {
            if (self.m_spriteLoader != null)
                self.m_spriteLoader.OnLoadComplete.RemoveListener(self.OnSpriteLoaded);
            if (self.m_material != null)
                self.m_material.mainTexture = null;
        }

        [Restores(IC, "OnDestroy")]
        public static void Icon_OnDestroy(VisualBindAction_Icon self) {
            if (self.m_spriteLoader != null)
                self.m_spriteLoader.ReleaseBound(true);
            if (self.m_material != null)
                UnityEngine.Object.Destroy(self.m_material);
        }

        [Restores(IC, "OnSpriteLoaded")]
        public static void Icon_OnSpriteLoaded(VisualBindAction_Icon self, Sprite a_obj) {
            if (a_obj != null)
                self.m_material.mainTexture = a_obj.texture;
            else
                self.m_material.mainTexture = null;
        }

        [Restores(IC, "Set")]
        public static void Icon_Set(VisualBindAction_Icon self, IconModule.IIconProvider a_provider) {
            var spriteRef = a_provider.GetSpriteRef();
            if (spriteRef == null || !spriteRef.RuntimeKeyIsValid())
                self.m_material.mainTexture = null;
            self.m_spriteLoader.Load(a_provider.GetSpriteRef());
        }

        [Restores(IC, ".ctor")]
        public static void Icon_Ctor(VisualBindAction_Icon self) { }

        // ======================= VisualBindAction_EdgeHighlighting =======================

        [Restores(EH, "OnSetBindsInternal")]
        public static void Edge_OnSetBindsInternal(VisualBindAction_EdgeHighlighting self, bool a_isFreshlyCreated) { }

        [Restores(EH, "OnClearBindsInternal")]
        public static void Edge_OnClearBindsInternal(VisualBindAction_EdgeHighlighting self) => self.SetHighlight(false);

        [Restores(EH, "SetHighlight")]
        public static void Edge_SetHighlight(VisualBindAction_EdgeHighlighting self, bool a_highlightEnabled) {
            if (self.m_isHighlightEnabled == a_highlightEnabled) return;
            self.m_isHighlightEnabled = a_highlightEnabled;
            int layer = a_highlightEnabled ? VisualManager.m_edgeHighlightLayer : VisualManager.m_defaultLayer;
            var renderers = self.m_rendererTargets;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].gameObject.layer = layer;
        }

        [Restores(EH, "BuildDynamic")]
        public static void Edge_BuildDynamic(VisualBindAction_EdgeHighlighting self) =>
            self.m_rendererTargets = self.gameObject.GetComponentsInChildren<Renderer>(false);

        [Restores(EH, ".ctor")]
        public static void Edge_Ctor(VisualBindAction_EdgeHighlighting self) { }

        // ======================= VisualBindAction_VehicleAnimOnMove =======================

        [Restores(VA, "OnSetBindsInternal")]
        public static void Veh_OnSetBindsInternal(VisualBindAction_VehicleAnimOnMove self, bool a_isFreshlyCreated) {
            self.m_animState = self.m_animationRef[self.m_animationRef.clip.name];
            self.m_animState.enabled = true;
            self.m_animState.normalizedTime = 0f;
            self.m_animState.speed = 0f;
            self.m_animState.weight = 1f;
            self.m_vehicleVisual.OnUpdatePositionVehicle -= self.UpdatePositionVehicle;
            self.m_vehicleVisual.OnUpdatePositionVehicle += self.UpdatePositionVehicle;
        }

        [Restores(VA, "OnClearBindsInternal")]
        public static void Veh_OnClearBindsInternal(VisualBindAction_VehicleAnimOnMove self) {
            self.m_vehicleVisual.OnUpdatePositionVehicle -= self.UpdatePositionVehicle;
            self.m_animState.enabled = false;
        }

        // Advances the vehicle's animation by the distance moved; below the settle threshold it eases to the loop end.
        [Restores(VA, "UpdatePositionVehicle")]
        public static void Veh_UpdatePositionVehicle(VisualBindAction_VehicleAnimOnMove self, float a_moveDiff) {
            float dt = TimeManager.Instance.AppTime_LastDelta;
            if (dt <= 0f) return;
            if (self.m_animSettleAtNextZero && self.m_animSettleThreshold > a_moveDiff) {
                if (!Mathf.Approximately(self.m_animTimer, 1f)) {
                    self.m_animTimer = Mathf.MoveTowards(self.m_animTimer, 1f, dt * self.m_animSettleSpeed);
                    var visual = self.m_vehicleVisual;
                    visual.m_transformDirtyFrames = Math.Max(visual.m_transformDirtyFrames, 1); // ActorVisual.SetDirty(1) inlined
                }
                self.m_animState.normalizedTime = self.m_animTimer;
                return;
            }
            self.m_animTimer += a_moveDiff * self.m_animOnMoveSpeed;
            self.m_animTimer = BaseExtensions.Frac(self.m_animTimer);
            self.m_animState.normalizedTime = self.m_animTimer;
        }

        [Restores(VA, ".ctor")]
        public static void Veh_Ctor(VisualBindAction_VehicleAnimOnMove self) {
            self.m_animOnMoveSpeed = 1f;
            self.m_animSettleThreshold = 0.01f;
            self.m_animSettleSpeed = 1f;
        }

        // ======================= VisTrigger_AnimancerAnim =======================

        [Restores(AA, "InitInternal")]
        public static void Anim_InitInternal(VisTrigger_AnimancerAnim self) {
            self.m_animancer.InitializePlayable();
            self.m_animLayer = self.m_animancer.Layers[0];
            if (self.m_animLayer.IsAnyStatePlaying())
                self.m_animLayer.CurrentState.Destroy();
        }

        [Restores(AA, "OnClearBindsInternal")]
        public static void Anim_OnClearBindsInternal(VisTrigger_AnimancerAnim self) => self.TriggerStop();

        [Restores(AA, "OnSetBindsInternal")]
        public static void Anim_OnSetBindsInternal(VisTrigger_AnimancerAnim self, bool a_isFreshlyCreated) { }

        [Restores(AA, "TriggerPlay")]
        public static void Anim_TriggerPlay(VisTrigger_AnimancerAnim self, bool a_isRectify) =>
            self.m_animState = self.m_animLayer.Play(self.m_clipTransition, 0.1f, FadeMode.FromStart);

        [Restores(AA, "TriggerStop")]
        public static void Anim_TriggerStop(VisTrigger_AnimancerAnim self) {
            var state = self.m_animState;
            if (state == null) return;
            if (state.IsPlaying || state.Weight != 0f)
                state.Stop();
        }

        [Restores(AA, ".ctor")]
        public static void Anim_Ctor(VisTrigger_AnimancerAnim self) { }

        // ======================= VisualBindAction_Pest =======================

        [Restores(PE, "Awake")]
        public static void Pest_Awake(VisualBindAction_Pest self) {
            self.boneHideOpArray = new Vector3[self.m_boneHideRefsPerShooCount.Length];
            for (int i = 0; i < self.boneHideOpArray.Length; i++)
                self.boneHideOpArray[i] = VisualBindAction_Pest.s_scaleShow;
        }

        [Restores(PE, "OnSetBindsInternal")]
        public static void Pest_OnSetBindsInternal(VisualBindAction_Pest self, bool a_isFreshlyCreated) {
            self.m_pestBindId = self.AddListener<PestModule.Component>(new EventDelegate(self.EVENT_OnPestUpdated));
            self.m_prevShooCount = PestModule.Component.Components.TryGet(self.m_pestBindId, out PestModule.Component pestC)
                ? pestC.ShooCount : 0;
            self.RefreshPest(true);
        }

        [Restores(PE, "OnClearBindsInternal")]
        public static void Pest_OnClearBindsInternal(VisualBindAction_Pest self) {
            self.RemoveListener<PestModule.Component>(self.m_pestBindId, new EventDelegate(self.EVENT_OnPestUpdated));
            self.m_pestBindId = -1;
        }

        [Restores(PE, "EVENT_OnPestUpdated")]
        public static void Pest_EVENT_OnPestUpdated(VisualBindAction_Pest self, int a_actorId) => self.RefreshPest(false);

        [Restores(PE, "RefreshPest")]
        public static void Pest_RefreshPest(VisualBindAction_Pest self, bool a_isFirstInit) {
            if (!PestModule.Component.Components.TryGet(self.m_pestBindId, out PestModule.Component pestC)) return;
            int shooCount = pestC.ShooCount;
            if (a_isFirstInit)
                self.SyncBoneHide(Math.Min(self.m_prevShooCount, pestC.Source.NumShoosUntilLeaveTown)); // DoFirstInit inlined
            if (shooCount != self.m_prevShooCount) {
                // OnShooCountChanged inlined
                self.SyncBoneHide(Math.Min(shooCount, pestC.Source.NumShoosUntilLeaveTown));
                if (self.m_onShooCountDecreased != null) {
                    var actions = self.m_onShooCountDecreased;
                    for (int i = 0; i < actions.Length; i++)
                        actions[i].Activate(false);
                }
            }
            self.m_prevShooCount = shooCount;
        }

        [Restores(PE, "DoFirstInit")]
        public static void Pest_DoFirstInit(VisualBindAction_Pest self, int a_shooCount, int a_shooMax) =>
            self.SyncBoneHide(Math.Min(a_shooCount, a_shooMax));

        [Restores(PE, "SyncBoneHide")]
        public static void Pest_SyncBoneHide(VisualBindAction_Pest self, int c) {
            for (int i = 0; i < self.m_boneHideRefsPerShooCount.Length; i++)
                self.boneHideOpArray[i] = i < c ? VisualBindAction_Pest.s_scaleHide : VisualBindAction_Pest.s_scaleShow;
        }

        [Restores(PE, "LateUpdate")]
        public static void Pest_LateUpdate(VisualBindAction_Pest self) {
            for (int i = 0; i < self.m_boneHideRefsPerShooCount.Length; i++)
                self.m_boneHideRefsPerShooCount[i].localScale = self.boneHideOpArray[i];
        }

        [Restores(PE, "OnShooCountChanged")]
        public static void Pest_OnShooCountChanged(VisualBindAction_Pest self, int a_shooCount, int a_shooMax) {
            self.SyncBoneHide(Math.Min(a_shooCount, a_shooMax));
            if (self.m_onShooCountDecreased == null) return;
            var actions = self.m_onShooCountDecreased;
            for (int i = 0; i < actions.Length; i++)
                actions[i].Activate(false);
        }

        [Restores(PE, ".ctor")]
        public static void Pest_Ctor(VisualBindAction_Pest self) { }

        [Restores(PE, ".cctor")]
        public static void Pest_Cctor() {
            VisualBindAction_Pest.s_scaleShow = Vector3.one;
            VisualBindAction_Pest.s_scaleHide = Vector3.one * 0.001f;
        }
    }
}
