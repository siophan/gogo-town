using System.Collections;
using Core.Actors.Modules;
using Core.Grids;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions: the VisualBindAction bases and the simple "trigger" actions
    // (VisTrigger, TriggerPFX, TriggerMaterialChange, TriggerDestructionElements, SampleHeight, MaterialTransition,
    // TransformTransition, TransformTransition_State). Translated from isil-annotated/VisualBindAction*.txt and objdis of the
    // float parts (SampleHeight.OnActivateInternal, the IETransition iterators, TransformTransition.SetVisualToAlpha,
    // TransformTransition_State.Snap / Update).
    public static class R8VisAct {
        // approx: the export has no Addressables catalog, so Addressables.LoadAssetAsync<T> fails with InvalidKeyException.
        // In the Editor the asset is resolved through ExportedAssets and handed back as an already completed handle
        // (a missing asset yields a completed handle with a null Result).
        internal static AsyncOperationHandle<T> LoadExported<T>(AssetReference a_ref) where T : Object {
#if UNITY_EDITOR
            T asset = null;
            try { asset = GGT.Recovery.ExportedAssets.Load<T>(a_ref); } catch (System.Exception) { }
            return Addressables.ResourceManager.CreateCompletedOperation(asset, null);
#else
            return Addressables.LoadAssetAsync<T>(a_ref);
#endif
        }

        const string NS = "Core.Visuals.Types.Components.Actions.";
        const string VBA = NS + "VisualBindAction";
        const string VBA1 = NS + "VisualBindAction`1";
        const string TOG = NS + "VisualBindActionToggle";
        const string TRG = NS + "VisualBindActionTrigger";
        const string SH = NS + "VisualBindAction_ShowHide";
        const string VT = NS + "VisualBindAction_VisTrigger";
        const string SHT = NS + "VisualBindAction_SampleHeight";
        const string PFX = NS + "VisualBindAction_TriggerPFX";
        const string MC = NS + "VisualBindAction_TriggerMaterialChange";
        const string DE = NS + "VisualBindAction_TriggerDestructionElements";
        const string MT = NS + "VisualBindAction_MaterialTransition";
        const string TT = NS + "VisualBindAction_TransformTransition";
        const string TTS = NS + "VisualBindAction_TransformTransition_State";

        // ======================= VisualBindAction / VisualBindAction`1 / Toggle / Trigger =======================
        // Native: empty virtuals; Activate / Deactivate / OnActivateInternal / OnDeactivateInternal of VisualBindAction are abstract.

        [Restores(VBA, "InitInternal")]
        public static void VBA_InitInternal(VisualBindAction self) { }

        [Restores(VBA, "OnClear")]
        public static void VBA_OnClear(VisualBindAction self) { }

        [Restores(VBA, ".ctor")]
        public static void VBA_Ctor(VisualBindAction self) { }

        [Restores(VBA1, "Activate")]
        public static void VBA1_Activate<T>(VisualBindAction<T> self, bool a_force) { }

        [Restores(VBA1, "OnActivateInternal")]
        public static void VBA1_OnActivateInternal<T>(VisualBindAction<T> self, bool a_force) { }

        [Restores(VBA1, "Deactivate")]
        public static void VBA1_Deactivate<T>(VisualBindAction<T> self, bool a_force) { }

        [Restores(VBA1, "OnDeactivateInternal")]
        public static void VBA1_OnDeactivateInternal<T>(VisualBindAction<T> self, bool a_force) { }

        [Restores(VBA1, ".ctor")]
        public static void VBA1_Ctor<T>(VisualBindAction<T> self) { }

        [Restores(TOG, ".ctor")]
        public static void Toggle_Ctor(VisualBindActionToggle self) { }

        [Restores(TRG, "Activate")]
        public static void Trigger_Activate(VisualBindActionTrigger self, bool a_force) => self.OnActivateInternal(a_force);

        [Restores(TRG, "Deactivate")]
        public static void Trigger_Deactivate(VisualBindActionTrigger self, bool a_force) => self.OnDeactivateInternal(a_force);

        [Restores(TRG, ".ctor")]
        public static void Trigger_Ctor(VisualBindActionTrigger self) { }

        [Restores(SH, ".ctor")]
        public static void ShowHide_Ctor(VisualBindAction_ShowHide self) { }

        // ======================= VisualBindAction_VisTrigger =======================

        [Restores(VT, "OnActivateInternal")]
        public static void VisTrigger_OnActivateInternal(VisualBindAction_VisTrigger self, bool a_force) {
            var triggers = self.VisTriggers;
            for (int i = 0; i < triggers.Length; i++)
                triggers[i].TriggerPlay(false);
        }

        [Restores(VT, "OnDeactivateInternal")]
        public static void VisTrigger_OnDeactivateInternal(VisualBindAction_VisTrigger self, bool a_force) {
            var triggers = self.VisTriggers;
            for (int i = 0; i < triggers.Length; i++)
                triggers[i].TriggerStop();
        }

        [Restores(VT, ".ctor")]
        public static void VisTrigger_Ctor(VisualBindAction_VisTrigger self) { }

        // ======================= VisualBindAction_SampleHeight =======================

        // Snaps this transform's world Y to the floor height of the owning actor's level grid.
        [Restores(SHT, "OnActivateInternal")]
        public static void SampleHeight_OnActivateInternal(VisualBindAction_SampleHeight self, bool a_force) {
            var visual = self.GetComponentInParent<ActorVisual>();
            if (visual == null) return;
            if (!PosC.Components.TryGet(visual.Id, out PosC posC)) return;
            Vector3 pos = self.transform.position;
            var level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC));
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null) return;
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, pos);
            gridPos.y = GridManager.Instance.SampleFloorHeight(level, gridPos);
            Vector3 world = GridHelper.GridToUnityWorldSpace(grid, gridPos);
            pos.y = world.y;
            self.transform.position = pos;
        }

        [Restores(SHT, "OnDeactivateInternal")]
        public static void SampleHeight_OnDeactivateInternal(VisualBindAction_SampleHeight self, bool a_force) { }

        [Restores(SHT, ".ctor")]
        public static void SampleHeight_Ctor(VisualBindAction_SampleHeight self) { }

        // ======================= VisualBindAction_TriggerPFX =======================

        [Restores(PFX, "InitInternal")]
        public static void PFX_InitInternal(VisualBindAction_TriggerPFX self) {
            if (self.m_preLoadParticleFX)
                self.ayncOp = LoadExported<GameObject>(self.m_particleAsset);
        }

        [Restores(PFX, "OnDestroy")]
        public static void PFX_OnDestroy(VisualBindAction_TriggerPFX self) {
            if (!self.ayncOp.IsValid()) return;
            if (!self.ayncOp.IsDone)
                self.ayncOp.Completed += obj => Addressables.Release(obj); // <>c.<OnDestroy>b__5_0
            else
                Addressables.Release(self.ayncOp);
        }

        [Restores(PFX, "OnActivateInternal")]
        public static void PFX_OnActivateInternal(VisualBindAction_TriggerPFX self, bool a_force) {
            if (!self.ayncOp.IsValid())
                self.ayncOp = LoadExported<GameObject>(self.m_particleAsset);
            if (!self.ayncOp.IsDone)
                self.ayncOp.Completed += obj => self.SpawnPFX(obj.Result); // <OnActivateInternal>b__6_0
            else
                self.SpawnPFX(self.ayncOp.Result);
        }

        [Restores(PFX, "<OnActivateInternal>b__6_0")]
        public static void PFX_OnLoaded(VisualBindAction_TriggerPFX self, AsyncOperationHandle<GameObject> obj) => self.SpawnPFX(obj.Result);

        [Restores(PFX, "OnDeactivateInternal")]
        public static void PFX_OnDeactivateInternal(VisualBindAction_TriggerPFX self, bool a_force) { }

        [Restores(PFX, "SpawnPFX")]
        public static void PFX_SpawnPFX(VisualBindAction_TriggerPFX self, GameObject a_prefabRef) {
            Vector3 pos = self.GetSpawnPos();
            Quaternion rot = self.GetSpawnRot();
            GenericPooling.GetParticleObjectFromPool(a_prefabRef, pos, rot, true, 1);
        }

        [Restores(PFX, "GetSpawnPos")]
        public static Vector3 PFX_GetSpawnPos(VisualBindAction_TriggerPFX self) =>
            self.m_optionalSpawnTarget != null ? self.m_optionalSpawnTarget.position : self.transform.position;

        [Restores(PFX, "GetSpawnRot")]
        public static Quaternion PFX_GetSpawnRot(VisualBindAction_TriggerPFX self) =>
            self.m_optionalSpawnTarget != null ? self.m_optionalSpawnTarget.rotation : self.transform.rotation;

        [Restores(PFX, ".ctor")]
        public static void PFX_Ctor(VisualBindAction_TriggerPFX self) { }

        // ======================= VisualBindAction_TriggerMaterialChange =======================

        [Restores(MC, "InitInternal")]
        public static void MC_InitInternal(VisualBindAction_TriggerMaterialChange self) {
            if (self.m_preloadAsset)
                self.ayncOp = LoadExported<Material>(self.m_materialAsset);
        }

        [Restores(MC, "OnDestroy")]
        public static void MC_OnDestroy(VisualBindAction_TriggerMaterialChange self) {
            if (!self.ayncOp.IsValid()) return;
            if (!self.ayncOp.IsDone)
                self.ayncOp.Completed += obj => Addressables.Release(obj); // <>c.<OnDestroy>b__6_0
            else
                Addressables.Release(self.ayncOp);
        }

        [Restores(MC, "OnActivateInternal")]
        public static void MC_OnActivateInternal(VisualBindAction_TriggerMaterialChange self, bool a_force) {
            if (!self.ayncOp.IsValid())
                self.ayncOp = LoadExported<Material>(self.m_materialAsset);
            if (!self.ayncOp.IsDone)
                self.ayncOp.Completed += obj => self.SetMaterial(obj.Result); // <OnActivateInternal>b__7_0
            else
                self.SetMaterial(self.ayncOp.Result);
        }

        [Restores(MC, "<OnActivateInternal>b__7_0")]
        public static void MC_OnLoaded(VisualBindAction_TriggerMaterialChange self, AsyncOperationHandle<Material> obj) => self.SetMaterial(obj.Result);

        [Restores(MC, "OnDeactivateInternal")]
        public static void MC_OnDeactivateInternal(VisualBindAction_TriggerMaterialChange self, bool a_force) { }

        [Restores(MC, "SetMaterial")]
        public static void MC_SetMaterial(VisualBindAction_TriggerMaterialChange self, Material a_matRef) {
            Material[] mats = self.m_destinationRenderer.sharedMaterials;
            mats[self.m_destinationMatIndex] = a_matRef;
            self.m_destinationRenderer.sharedMaterials = mats;
        }

        [Restores(MC, ".ctor")]
        public static void MC_Ctor(VisualBindAction_TriggerMaterialChange self) { }

        // ======================= VisualBindAction_TriggerDestructionElements =======================

        [Restores(DE, "InitInternal")]
        public static void DE_InitInternal(VisualBindAction_TriggerDestructionElements self) { }

        [Restores(DE, "OnDestroy")]
        public static void DE_OnDestroy(VisualBindAction_TriggerDestructionElements self) { }

        [Restores(DE, "OnActivateInternal")]
        public static void DE_OnActivateInternal(VisualBindAction_TriggerDestructionElements self, bool a_force) {
            var poolObject = GenericPooling.GetGameObjectFromPool(self.m_destructionElementsPrefab, 1);
            poolObject.GO.transform.position = self.m_spawnTransformRef.position;
            poolObject.GO.transform.rotation = self.m_spawnTransformRef.rotation;
            poolObject.GO.GetComponent<VisDestructionElements>().BeginDestruction(poolObject);
        }

        [Restores(DE, "OnDeactivateInternal")]
        public static void DE_OnDeactivateInternal(VisualBindAction_TriggerDestructionElements self, bool a_force) { }

        [Restores(DE, ".ctor")]
        public static void DE_Ctor(VisualBindAction_TriggerDestructionElements self) { }

        // ======================= VisualBindAction_MaterialTransition =======================

        [Restores(MT, "InitInternal")]
        public static void MT_InitInternal(VisualBindAction_MaterialTransition self) => self.EnsureInstanceMaterial();

        [Restores(MT, "EnsureInstanceMaterial")]
        public static void MT_EnsureInstanceMaterial(VisualBindAction_MaterialTransition self) {
            if (self.m_rendererTarget == null) return;
            if (self.m_instanceMaterial != null) return;
            self.m_instanceMaterial = self.m_rendererTarget.material;
        }

        [Restores(MT, "OnActivateInternal")]
        public static void MT_OnActivateInternal(VisualBindAction_MaterialTransition self, bool a_force) {
            self.ClearRoutine();
            if (self.gameObject.activeInHierarchy)
                self.m_transitionRoutine = self.StartCoroutine(self.IETransition(self.m_alphaTarget_Active));
            else
                self.SetAlpha(self.m_alphaTarget_Active);
        }

        [Restores(MT, "OnDeactivateInternal")]
        public static void MT_OnDeactivateInternal(VisualBindAction_MaterialTransition self, bool a_force) {
            self.ClearRoutine();
            if (self.gameObject.activeInHierarchy)
                self.m_transitionRoutine = self.StartCoroutine(self.IETransition(self.m_alphaTarget_Inactive));
            else
                self.SetAlpha(self.m_alphaTarget_Inactive);
        }

        [Restores(MT, "ClearRoutine")]
        public static void MT_ClearRoutine(VisualBindAction_MaterialTransition self) {
            if (self.m_transitionRoutine == null) return;
            self.StopCoroutine(self.m_transitionRoutine);
            self.m_transitionRoutine = null;
        }

        [Restores(MT, "OnClear")]
        public static void MT_OnClear(VisualBindAction_MaterialTransition self) {
            self.ClearRoutine();
            if (self.m_instanceMaterial != null)
                self.SetAlpha(self.m_alphaTarget_Inactive);
        }

        [Restores(MT, "SetAlpha")]
        public static void MT_SetAlpha(VisualBindAction_MaterialTransition self, float a_alpha) {
            if (self.m_instanceMaterial != null)
                self.m_instanceMaterial.SetFloat(VisualBindAction_MaterialTransition.s_alphaId, a_alpha);
        }

        // approx: C# iterator (native <IETransition>d__14 state machine, same steps)
        [Restores(MT, "IETransition")]
        public static IEnumerator MT_IETransition(VisualBindAction_MaterialTransition self, float a_targetAlpha) {
            if (self.m_rendererTarget == null) yield break;
            self.EnsureInstanceMaterial();
            float startAlpha = self.m_instanceMaterial.GetFloat(VisualBindAction_MaterialTransition.s_alphaId);
            float timer = 0f;
            while (self.m_rendererTarget != null && self.m_instanceMaterial != null) {
                timer += TimeManager.Instance.AppTime_LastDelta / self.m_lifeSpan;
                self.SetAlpha(Mathf.Lerp(startAlpha, a_targetAlpha, Mathf.Clamp01(timer)));
                if (timer >= 1f) yield break;
                yield return null;
            }
        }

        [Restores(MT, ".ctor")]
        public static void MT_Ctor(VisualBindAction_MaterialTransition self) => self.m_lifeSpan = 0.25f;

        [Restores(MT, ".cctor")]
        public static void MT_Cctor() => VisualBindAction_MaterialTransition.s_alphaId = Shader.PropertyToID("_PostAlphaMul");

        // ======================= VisualBindAction_TransformTransition =======================

        [Restores(TT, "InitInternal")]
        public static void TT_InitInternal(VisualBindAction_TransformTransition self) {
            Vector3 pos = self.m_transformTarget.localPosition;
            self.startPosCache = pos;
            self.beginSeqPosCache = pos;
            Quaternion rot = self.m_transformTarget.localRotation;
            self.startRotCache = rot;
            self.beginSeqRotCache = rot;
            Vector3 scale = self.m_transformTarget.localScale;
            self.startScaleCache = scale;
            self.beginSeqScaleCache = scale;
        }

        [Restores(TT, "OnActivateInternal")]
        public static void TT_OnActivateInternal(VisualBindAction_TransformTransition self, bool a_force) {
            self.StopSeq();
            if (!a_force)
                self.m_routine = self.StartCoroutine(self.IETransition()); // StartSeq inlined
            else
                self.SetVisualToAlpha(1f);
        }

        [Restores(TT, "OnDeactivateInternal")]
        public static void TT_OnDeactivateInternal(VisualBindAction_TransformTransition self, bool a_force) => self.StopSeq();

        [Restores(TT, "OnClear")]
        public static void TT_OnClear(VisualBindAction_TransformTransition self) {
            self.m_transformTarget.localPosition = self.startPosCache;
            self.m_transformTarget.localRotation = self.startRotCache;
            self.m_transformTarget.localScale = self.startScaleCache;
        }

        [Restores(TT, "StopSeq")]
        public static void TT_StopSeq(VisualBindAction_TransformTransition self) {
            if (self.m_routine == null) return;
            self.StopCoroutine(self.m_routine);
            self.m_routine = null;
        }

        [Restores(TT, "StartSeq")]
        public static void TT_StartSeq(VisualBindAction_TransformTransition self) =>
            self.m_routine = self.StartCoroutine(self.IETransition());

        // approx: C# iterator (native <IETransition>d__16 state machine, same steps)
        [Restores(TT, "IETransition")]
        public static IEnumerator TT_IETransition(VisualBindAction_TransformTransition self) {
            float timer = 0f;
            self.beginSeqPosCache = self.m_transformTarget.localPosition;
            self.beginSeqRotCache = self.m_transformTarget.localRotation;
            self.beginSeqScaleCache = self.m_transformTarget.localScale;
            while (self.m_transformTarget != null) {
                timer += TimeManager.Instance.AppTime_LastDelta / self.m_lifeSpan;
                self.SetVisualToAlpha(Mathf.Clamp01(timer));
                if (timer >= 1f) yield break;
                yield return null;
            }
        }

        // Moves the target from its cached start towards m_destTarget (expressed in the target's parent space).
        [Restores(TT, "SetVisualToAlpha")]
        public static void TT_SetVisualToAlpha(VisualBindAction_TransformTransition self, float a_alpha) {
            Transform target = self.m_transformTarget;
            Vector3 localDest = target.parent.InverseTransformPoint(self.m_destTarget.position);
            target.localPosition = Vector3.Lerp(self.beginSeqPosCache, localDest, a_alpha);
            Quaternion localDestRot = Quaternion.Inverse(self.m_transformTarget.parent.rotation) * self.m_destTarget.rotation;
            target.localRotation = Quaternion.Slerp(self.beginSeqRotCache, localDestRot, a_alpha);
            Transform scaleTarget = self.m_transformTarget;
            scaleTarget.localScale = Vector3.Lerp(self.beginSeqScaleCache, self.m_destTarget.localScale, a_alpha);
        }

        [Restores(TT, ".ctor")]
        public static void TT_Ctor(VisualBindAction_TransformTransition self) => self.m_lifeSpan = 0.5f;

        // ======================= VisualBindAction_TransformTransition_State =======================

        [Restores(TTS, "OnActivateInternal")]
        public static void TTS_OnActivateInternal(VisualBindAction_TransformTransition_State self, bool a_force) {
            if (!a_force) {
                self.m_isAnimating = true; // StartSeq(true) inlined
                self.m_isActive = true;
            } else {
                self.Snap(true);
            }
        }

        [Restores(TTS, "OnDeactivateInternal")]
        public static void TTS_OnDeactivateInternal(VisualBindAction_TransformTransition_State self, bool a_force) {
            if (!a_force) {
                self.m_isAnimating = true; // StartSeq(false) inlined
                self.m_isActive = false;
            } else {
                self.Snap(false);
            }
        }

        [Restores(TTS, "OnClear")]
        public static void TTS_OnClear(VisualBindAction_TransformTransition_State self) => self.m_isAnimating = false;

        [Restores(TTS, "StartSeq")]
        public static void TTS_StartSeq(VisualBindAction_TransformTransition_State self, bool a_isActive) {
            self.m_isAnimating = true;
            self.m_isActive = a_isActive;
        }

        [Restores(TTS, "Snap")]
        public static void TTS_Snap(VisualBindAction_TransformTransition_State self, bool a_isActive) {
            var (_, to) = self.GetTransforms(a_isActive);
            self.m_progress = a_isActive ? 1f : 0f;
            Transform target = self.m_transformTarget;
            target.position = to.position;
            self.m_transformTarget.rotation = to.rotation;
            self.m_transformTarget.localScale = to.localScale;
        }

        // (from, to)
        [Restores(TTS, "GetTransforms")]
        public static (Transform, Transform) TTS_GetTransforms(VisualBindAction_TransformTransition_State self, bool a_isActive) =>
            a_isActive ? (self.m_inactiveTarget, self.m_activeTarget) : (self.m_activeTarget, self.m_inactiveTarget);

        [Restores(TTS, "Update")]
        public static void TTS_Update(VisualBindAction_TransformTransition_State self) {
            if (!self.m_isAnimating) return;
            if (self.m_transformTarget == null || self.m_activeTarget == null || self.m_inactiveTarget == null) return;
            float step = TimeManager.Instance.AppTime_LastDelta / self.m_lifeSpan;
            self.m_progress = self.m_isActive ? self.m_progress + step : self.m_progress - step;
            float t = Mathf.Clamp01(self.m_progress);
            Transform target = self.m_transformTarget;
            target.position = Vector3.Lerp(self.m_inactiveTarget.position, self.m_activeTarget.position, t);
            target = self.m_transformTarget;
            target.rotation = Quaternion.Slerp(self.m_inactiveTarget.rotation, self.m_activeTarget.rotation, t);
            if (self.m_useScaleCurves) {
                Vector3 from = self.m_inactiveTarget.localScale;
                Vector3 to = self.m_activeTarget.localScale;
                float x = Mathf.Lerp(from.x, to.x, self.m_scaleX.Evaluate(t));
                float y = Mathf.Lerp(from.y, to.y, self.m_scaleY.Evaluate(t));
                float z = Mathf.Lerp(from.z, to.z, self.m_scaleZ.Evaluate(t));
                self.m_transformTarget.localScale = new Vector3(x, y, z);
            } else {
                target = self.m_transformTarget;
                target.localScale = Vector3.Lerp(self.m_inactiveTarget.localScale, self.m_activeTarget.localScale, t);
            }
            if (self.m_progress <= 0f || self.m_progress >= 1f) {
                self.m_isAnimating = false;
                self.Snap(self.m_isActive);
            }
        }

        [Restores(TTS, ".ctor")]
        public static void TTS_Ctor(VisualBindAction_TransformTransition_State self) => self.m_lifeSpan = 0.5f;
    }
}
