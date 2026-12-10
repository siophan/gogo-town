using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Spawning;
using Core.Tools.Extensions;
using Core.UI.Prompts;
using Core.Visuals;
using Core.Visuals.Types.Components;
using Unity.Profiling;
using UnityEngine;
using BodyModC = Core.NPC.BodyModModule.Component;
using NPCDefC = Core.Actors.Modules.NPCDefinitionModule.Component;

namespace GGT.Recovery.States {
    // Core.NPC: body mods (module component, sim system, NPCBodyMod_*SO), NPCVisualData clearing helpers, facial
    // feature helpers (mascot face, eye colour), outfit rebind; plus ChosenSpawnable serialisation and ISpawnPool default.
    public static class R8SpawningBodyMods {
        const string C = "Core.NPC.BodyModModule/Component";

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref BodyModC self) { }

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref BodyModC self, Serializer a_serializer) {
            a_serializer.AddDictionary(53, ref self.ActiveMods, new Dictionary<NPCBodyModSO, float>(),
                (ref NPCBodyModSO a_key, ref float a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddSO(53, ref a_key, null);
                    a_dictSerializer.AddFloat(53, ref a_value, 0f);
                });
        }

        [Restores(C, "IsActive")]
        public static bool IsActive(ref BodyModC self, NPCBodyModSO a_bodyMod) {
            if (self.ActiveMods == null) return false;
            return self.ActiveMods.ContainsKey(a_bodyMod);
        }

        [Restores(C, "HasActiveBodyMods")]
        public static bool HasActiveBodyMods(ref BodyModC self) {
            if (self.ActiveMods == null) return false;
            return self.ActiveMods.Count > 0;
        }

        [Restores(C, "GetActiveBodyMods")]
        public static void GetActiveBodyMods(ref BodyModC self, ref List<NPCBodyModSO> a_bodyMods) {
            if (self.ActiveMods == null) return;
            a_bodyMods.AddRange(self.ActiveMods.Keys);
        }

        [Restores(C, "Apply")]
        public static void Apply(int a_actorId, NPCBodyModSO a_bodyMod, float a_duration) {
            if (!BodyModC.Components.TryGet(a_actorId, out BodyModC bodyModC)) return;
            if (bodyModC.ActiveMods == null) bodyModC.ActiveMods = new Dictionary<NPCBodyModSO, float>();
            bodyModC.ActiveMods[a_bodyMod] = a_duration;
            bodyModC.Commit(true);
        }

        [Restores(C, "CanApply")]
        public static bool CanApply(int a_actorId, NPCBodyModSO a_bodyMod) => BodyModC.Components.Has(a_actorId);

        // ---- BodyModSystem ----
        [Restores("Core.NPC.BodyModSystem", ".ctor")]
        public static void System_Ctor(BodyModSystem self) {
            // base("Body Mod"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Body Mod";
            self.ProfileMarker = new ProfilerMarker("Body Mod System");
        }

        [Restores("Core.NPC.BodyModSystem", "TickInternal")]
        public static void System_TickInternal(BodyModSystem self) {
            self.Data.ActorCache.Clear();
            BodyModC.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache)
                self.ProcessBodyMod(actorId);
        }

        [Restores("Core.NPC.BodyModSystem", "ProcessBodyMod")]
        public static void System_ProcessBodyMod(BodyModSystem self, int a_id) {
            BodyModC bodyModC = BodyModC.Components.Get(a_id);
            Dictionary<NPCBodyModSO, float> activeMods = bodyModC.ActiveMods;
            if (activeMods == null || activeMods.Count == 0) return;
            using (ThreadSafeListPool<NPCBodyModSO>.Get(out List<NPCBodyModSO> mods)) {
                mods.AddRange(activeMods.Keys);
                float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes;
                if (0f > delta) delta = 0f;
                foreach (NPCBodyModSO mod in mods) {
                    activeMods[mod] = activeMods[mod] - delta;
                    if (!(0f < activeMods[mod])) activeMods.Remove(mod);
                }
                bodyModC.Commit(true);
            }
        }

        // ---- NPCBodyModSO + subclasses ----
        [Restores("Core.NPC.NPCBodyModSO", "EvaluateStat")]
        public static bool EvaluateStat(NPCBodyModSO self, int a_value) => a_value >= self.m_activeThreshold;

        [Restores("Core.NPC.NPCBodyModSO", ".ctor")]
        public static void BodyModSO_Ctor(NPCBodyModSO self) { }

        static Transform AttachTransform(BodyModAttachTarget a_target, ActorVisualNPC a_npc) {
            switch (a_target) {
                case BodyModAttachTarget.HEAD: return a_npc.headBoneT;
                case BodyModAttachTarget.TOOL_R: return a_npc.toolAttachT;
                case BodyModAttachTarget.PELVIS: return a_npc.pelvisBoneT;
                case BodyModAttachTarget.BACKPACK: return a_npc.backpackBoneT;
                default: return a_npc.skeletonRootT;
            }
        }

        const string FX = "Core.NPC.NPCBodyMod_AttachFXSO";

        [Restores(FX, "ApplyBodyMod")]
        public static void FX_Apply(NPCBodyMod_AttachFXSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC) {
            if (self.m_particlePrefab == null) return;
            Transform target = AttachTransform(self.m_attachTarget, a_actorVisualNPC);
            if (target == null) return;
            if (a_bodyModBind.HasManagedObject(self)) return;
            a_bodyModBind.SetManagedObject(self, GenericPooling.GetParticleObjectFromPool(self.m_particlePrefab, target, false));
        }

        [Restores(FX, "RemoveBodyMod")]
        public static void FX_Remove(NPCBodyMod_AttachFXSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC, bool a_immediate)
            => a_bodyModBind.RemoveManagedObject(self, a_immediate);

        [Restores(FX, "Clear")]
        public static void FX_Clear(NPCBodyMod_AttachFXSO self, BodyModBind a_bodyModBind, bool a_isActive, ActorVisualNPC a_actorVisualNPC) {
            if (a_isActive) self.RemoveBodyMod(a_bodyModBind, a_actorVisualNPC, true);
        }

        [Restores(FX, "GetAttachTransform")]
        public static Transform FX_GetAttachTransform(NPCBodyMod_AttachFXSO self, ActorVisualNPC a_actorVisualNPC)
            => AttachTransform(self.m_attachTarget, a_actorVisualNPC);

        [Restores(FX, ".ctor")]
        public static void FX_Ctor(NPCBodyMod_AttachFXSO self) { }

        const string AO = "Core.NPC.NPCBodyMod_AttachObjectSO";

        [Restores(AO, "ApplyBodyMod")]
        public static void AO_Apply(NPCBodyMod_AttachObjectSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC) {
            if (self.m_objectPrefabs == null || self.m_objectPrefabs.Length == 0) return;
            Transform target = AttachTransform(self.m_attachTarget, a_actorVisualNPC);
            if (target == null) return;
            if (a_bodyModBind.HasManagedObject(self)) return;
            GenericPooling.PoolObject poolObject = GenericPooling.GetGameObjectFromPool(self.m_objectPrefabs.Random(), 1);
            poolObject.SetSoftAttach(target);
            a_bodyModBind.SetManagedObject(self, poolObject);
        }

        [Restores(AO, "RemoveBodyMod")]
        public static void AO_Remove(NPCBodyMod_AttachObjectSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC, bool a_immediate)
            => a_bodyModBind.RemoveManagedObject(self, a_immediate);

        [Restores(AO, "Clear")]
        public static void AO_Clear(NPCBodyMod_AttachObjectSO self, BodyModBind a_bodyModBind, bool a_isActive, ActorVisualNPC a_actorVisualNPC) {
            if (a_isActive) self.RemoveBodyMod(a_bodyModBind, a_actorVisualNPC, true);
        }

        [Restores(AO, "GetAttachTransform")]
        public static Transform AO_GetAttachTransform(NPCBodyMod_AttachObjectSO self, ActorVisualNPC a_actorVisualNPC)
            => AttachTransform(self.m_attachTarget, a_actorVisualNPC);

        [Restores(AO, ".ctor")]
        public static void AO_Ctor(NPCBodyMod_AttachObjectSO self) { }

        const string BH = "Core.NPC.NPCBodyMod_BigHeadSO";

        [Restores(BH, "ApplyBodyMod")]
        public static void BH_Apply(NPCBodyMod_BigHeadSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC) {
            Transform head = a_actorVisualNPC.headBoneT;
            if (head == null) return;
            if (!head.TryGetComponent(out BodyModEffect_Scaler scaler))
                scaler = head.gameObject.AddComponent<BodyModEffect_Scaler>();
            // inlined BodyModEffect_Scaler.BeginScaleUp(m_settings)
            scaler.m_settings = self.m_settings;
            scaler.timer = 1f;
            scaler.m_scalerState = BodyModEffect_Scaler.ScalerState.SCALE_UP;
        }

        [Restores(BH, "RemoveBodyMod")]
        public static void BH_Remove(NPCBodyMod_BigHeadSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC, bool a_immediate) {
            Transform head = a_actorVisualNPC.headBoneT;
            if (head == null) return;
            if (!head.TryGetComponent(out BodyModEffect_Scaler scaler)) return;
            if (a_immediate) {
                scaler.Clear();
                return;
            }
            // inlined BodyModEffect_Scaler.BeginScaleDownAndRemove()
            scaler.timer = 1f;
            scaler.m_scalerState = BodyModEffect_Scaler.ScalerState.SCALE_DOWN_AND_REMOVE;
        }

        [Restores(BH, "Clear")]
        public static void BH_Clear(NPCBodyMod_BigHeadSO self, BodyModBind a_bodyModBind, bool a_isActive, ActorVisualNPC a_actorVisualNPC) {
            Transform head = a_actorVisualNPC.headBoneT;
            if (head == null) return;
            if (!head.TryGetComponent(out BodyModEffect_Scaler scaler)) return;
            scaler.Clear();
        }

        [Restores(BH, ".ctor")]
        public static void BH_Ctor(NPCBodyMod_BigHeadSO self) { }

        const string IA = "Core.NPC.NPCBodyMod_InjectAnimSO";

        [Restores(IA, "ApplyBodyMod")]
        public static void IA_Apply(NPCBodyMod_InjectAnimSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC) {
            if (!NPCDefC.Components.TryGet(Core.Visuals.Types.ActorVisual.__bf_Id(a_actorVisualNPC), out NPCDefC npcDefC)) return;
            npcDefC.AddAnimationDefinitionToStack(self.m_animDefToInject);
        }

        [Restores(IA, "RemoveBodyMod")]
        public static void IA_Remove(NPCBodyMod_InjectAnimSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC, bool a_immediate) {
            if (!NPCDefC.Components.TryGet(Core.Visuals.Types.ActorVisual.__bf_Id(a_actorVisualNPC), out NPCDefC npcDefC)) return;
            npcDefC.m_animDefinitionStack.Remove(self.m_animDefToInject);
        }

        [Restores(IA, "Clear")]
        public static void IA_Clear(NPCBodyMod_InjectAnimSO self, BodyModBind a_bodyModBind, bool a_isActive, ActorVisualNPC a_actorVisualNPC) {
            if (a_isActive) self.RemoveBodyMod(a_bodyModBind, a_actorVisualNPC, true);
        }

        [Restores(IA, ".ctor")]
        public static void IA_Ctor(NPCBodyMod_InjectAnimSO self) { }

        const string IV = "Core.NPC.NPCBodyMod_InjectVisSO";

        [Restores(IV, "ApplyBodyMod")]
        public static void IV_Apply(NPCBodyMod_InjectVisSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC) {
            if (!NPCDefC.Components.TryGet(Core.Visuals.Types.ActorVisual.__bf_Id(a_actorVisualNPC), out NPCDefC npcDefC)) return;
            npcDefC.AddVisualDefinitionToStack(self.m_visDefToInject);
        }

        [Restores(IV, "RemoveBodyMod")]
        public static void IV_Remove(NPCBodyMod_InjectVisSO self, BodyModBind a_bodyModBind, ActorVisualNPC a_actorVisualNPC, bool a_immediate) {
            if (!NPCDefC.Components.TryGet(Core.Visuals.Types.ActorVisual.__bf_Id(a_actorVisualNPC), out NPCDefC npcDefC)) return;
            if (npcDefC.m_visualDefinitionStack.Remove(self.m_visDefToInject))
                npcDefC.SortVisualStack();
        }

        [Restores(IV, "Clear")]
        public static void IV_Clear(NPCBodyMod_InjectVisSO self, BodyModBind a_bodyModBind, bool a_isActive, ActorVisualNPC a_actorVisualNPC) {
            if (a_isActive) self.RemoveBodyMod(a_bodyModBind, a_actorVisualNPC, true);
        }

        [Restores(IV, ".ctor")]
        public static void IV_Ctor(NPCBodyMod_InjectVisSO self) { }

        // ---- TimedNPCBodyMod ----
        [Restores("Core.NPC.TimedNPCBodyMod", "GiveSouvenir")]
        public static void Timed_GiveSouvenir(TimedNPCBodyMod self, int a_actor) => BodyModC.Apply(a_actor, self.BodyMod, self.Duration);

        [Restores("Core.NPC.TimedNPCBodyMod", "CanGive")]
        public static bool Timed_CanGive(TimedNPCBodyMod self, int a_actor) => BodyModC.Components.Has(a_actor);

        [Restores("Core.NPC.TimedNPCBodyMod", ".ctor")]
        public static void Timed_Ctor(TimedNPCBodyMod self) { }
    }

    public static class R8SpawningNPCVisuals {
        const string VD = "Core.NPC.NPCVisualData";

        [Restores(VD, "Clear")]
        public static void Clear(NPCVisualData self) {
            self.m_head = Array.Empty<ItemTemplateClothing>();
            self.m_facialFeatures = Array.Empty<ItemTemplateClothing>();
            self.m_torso = Array.Empty<ItemTemplateClothing>();
            self.m_legs = Array.Empty<ItemTemplateClothing>();
            self.m_hat = Array.Empty<ItemTemplateClothing>();
            self.m_faceAccessory = Array.Empty<ItemTemplateClothing>();
            self.m_hair = Array.Empty<ItemTemplateHair>();
            self.m_facialHair = Array.Empty<ItemTemplateClothing>();
            self.m_backpack = Array.Empty<ItemTemplateClothing>();
            self.m_mouthMaterial = Array.Empty<ItemTemplateMaterial>();
            self.m_eyeMaterial = Array.Empty<ItemTemplateMaterial>();
            self.m_skinColors = Array.Empty<Color>();
            self.m_hairColors = Array.Empty<Color>();
            self.m_clothingPalettes = Array.Empty<PaletteCollectionSO>();
            self.m_scleraColors = Array.Empty<Color>();
            self.m_pupilColors = Array.Empty<Color>();
            self.m_irisColors = Array.Empty<Color>();
            self.m_voice = Array.Empty<Core.Audio.SoundData_NPCVoice>();
            self.m_footfall = Array.Empty<Core.Audio.SoundData_FootFallLibrary>();
            NPCVisualData.__f_m_customPalette(self)?.Clear();
            NPCVisualData.__f_m_customColours(self)?.Clear();
            NPCVisualData.__f_m_runtimeCustomPalette(self) = default;
        }

        [Restores(VD, "GetString")]
        public static string GetString(NPCVisualData self, ItemTemplateClothing[] a_clothingArray, ActorVisualHumanBase.BodyItemType a_bodyItemType) {
            if (a_clothingArray == null || a_clothingArray.Length == 0) return string.Empty;
            string result = "\n" + a_bodyItemType.ToString() + " :: ";
            for (int i = 0; i < a_clothingArray.Length; i++) {
                if (a_clothingArray[i] == null) continue;
                result += a_clothingArray[i].name;
                if (i < a_clothingArray.Length - 1) result += " >> ";
            }
            return result;
        }

        [Restores(VD, "GetString")]
        public static string GetString(NPCVisualData self, PaletteCollectionSO[] a_paletteArray) {
            if (a_paletteArray == null || a_paletteArray.Length == 0) return string.Empty;
            string result = "\nPalette Collection :: ";
            for (int i = 0; i < a_paletteArray.Length; i++) {
                result += a_paletteArray[i].name;
                if (i < a_paletteArray.Length - 1) result += " >> ";
            }
            return result;
        }

        [Restores(VD, "ConditionalClear")]
        public static void ConditionalClear(NPCVisualData self, ref ItemTemplateClothing[] a_base, ItemTemplateClothing a_comp) {
            if (a_base == null || a_base.Length == 0) return;
            if (a_base[0] == a_comp) a_base = new ItemTemplateClothing[0];
        }

        [Restores(VD, "ConditionalClear")]
        public static void ConditionalClear(NPCVisualData self, ref ItemTemplateHair[] a_base, ItemTemplateHair a_comp) {
            if (a_base == null || a_base.Length == 0) return;
            if (a_base[0] == a_comp) a_base = new ItemTemplateHair[0];
        }

        [Restores(VD, "RemoveClothingTemplate")]
        public static void RemoveClothingTemplate(NPCVisualData self, ItemTemplateClothing a_clothingTemplate) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return;
            switch (a_clothingTemplate.m_bodyItemType) {
                case ActorVisualHumanBase.BodyItemType.HEAD: self.ConditionalClear(ref self.m_head, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.TORSO: self.ConditionalClear(ref self.m_torso, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.LEGS: self.ConditionalClear(ref self.m_legs, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.HAT: self.ConditionalClear(ref self.m_hat, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.HAIR: self.ConditionalClear(ref self.m_hair, a_clothingTemplate as ItemTemplateHair); break;
                case ActorVisualHumanBase.BodyItemType.FACIAL_ACCESSORY: self.ConditionalClear(ref self.m_faceAccessory, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.FACIAL_FEATURES: self.ConditionalClear(ref self.m_facialFeatures, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.FACIAL_HAIR: self.ConditionalClear(ref self.m_facialHair, a_clothingTemplate); break;
                case ActorVisualHumanBase.BodyItemType.BACKPACK: self.ConditionalClear(ref self.m_backpack, a_clothingTemplate); break;
            }
        }

        [Restores(VD, "SetDefaultValues")]
        public static void SetDefaultValues(NPCVisualData self) { }

        // ---- outfit definitions ----
        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "RebindAll")]
        public static void RebindAll(NPCVisualDefinition_OutfitSO a_outfit) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NPCDefC.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    NPCDefC npcDefC = NPCDefC.Components.Get(actorId);
                    if (!npcDefC.ContainsVisualDefinition(a_outfit)) continue;
                    npcDefC.RebuildOpStack();
                    npcDefC.Commit(true);
                }
            }
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", ".ctor")]
        public static void OutfitBase_Ctor(NPCVisualDefinition_Outfit_BaseSO self) { }

        [Restores("Core.NPC.NPCVisualDefinition_OutfitSO", ".ctor")]
        public static void Outfit_Ctor(NPCVisualDefinition_OutfitSO self) { }

        [Restores("Core.NPC.NPCAnimationDefinitionSO", ".ctor")]
        public static void AnimDef_Ctor(NPCAnimationDefinitionSO self) { }

        [Restores("Core.NPC.NPCEmoteSO", ".ctor")]
        public static void Emote_Ctor(NPCEmoteSO self) { }

        [Restores("Core.NPC.NPCVisualMetaData", ".ctor")]
        public static void MetaData_Ctor(NPCVisualMetaData self) { }

        [Restores("Core.NPC.StandaloneNPCVisual", ".ctor")]
        public static void Standalone_Ctor(StandaloneNPCVisual self) { }

        // ---- facial features ----
        [Restores("Core.NPC.FacialFeatures", "EditModeSampleFacialAnimation")]
        public static void EditModeSampleFacialAnimation(FacialFeatures self) { }

        [Restores("Core.NPC.NPCEyeColSO", "Execute")]
        public static void EyeCol_Execute(NPCEyeColSO self, FacialFeatures a_ff) {
            if (self.m_colType != NPCEyeColSO.EyeColOverrideType.CustomColor) {
                a_ff.ClearEyeColorOverride();
                return;
            }
            Color colour = self.m_customColor;
            if (a_ff.m_materialInstanceEye == null) return;
            if (a_ff.m_activeEmote == null) return;
            a_ff.m_materialInstanceEye.SetColor(FacialFeatures.s_SV_eyeColourOverride, colour);
        }

        [Restores("Core.NPC.NPCEyeColSO", ".ctor")]
        public static void EyeCol_Ctor(NPCEyeColSO self) { }

        [Restores("Core.NPC.NPCAnimationEvents", "OverrideEyeColorEvent")]
        public static void OverrideEyeColorEvent(NPCAnimationEvents self, NPCEyeColSO a_ecObject) => a_ecObject.Execute(self.m_facialFeaturesRef);

        [Restores("Core.NPC.NPCAnimationEvents", ".ctor")]
        public static void AnimEvents_Ctor(NPCAnimationEvents self) { }

        const string FM = "Core.NPC.FacialFeaturesMascot";

        [Restores(FM, ".cctor")]
        public static void Mascot_Cctor() {
            FacialFeaturesMascot.m_SV_MascotFaceTexture = Shader.PropertyToID("_FaceTexture");
        }

        [Restores(FM, ".ctor")]
        public static void Mascot_Ctor(FacialFeaturesMascot self) { }

        [Restores(FM, "OnDestroy")]
        public static void Mascot_OnDestroy(FacialFeaturesMascot self) {
            self.__base_OnDestroy();
            FacialFeatures.DestroyMaterialInstance(ref self.m_materialInstanceMascotFace);
        }

        [Restores(FM, "UpdateMaterialDependencies")]
        public static void Mascot_UpdateMaterialDependencies(FacialFeaturesMascot self, Material a_charSharedMaterial) {
            if (self.m_materialInstanceMascotFace == null) {
                self.m_materialInstanceMascotFace = new Material(self.m_mascotRendererRef.sharedMaterial);
                self.m_mascotRendererRef.material = self.m_materialInstanceMascotFace;
            }
            MascotManager mascots = SingletonManager<MascotManager>.Instance;
            mascots.m_boundElements[3].AsyncGetSpriteTexture(tex => {
                if (tex == null) return;
                if (self.m_materialInstanceMascotFace == null) return;
                self.m_materialInstanceMascotFace.SetTexture(FacialFeaturesMascot.m_SV_MascotFaceTexture, tex);
            });
        }
    }

    public static class R8SpawningMisc {
        [Restores("Core.Spawning.ChosenSpawnable", "Serialize")]
        public static void ChosenSpawnable_Serialize(ref ChosenSpawnable self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Spawning.ChosenSpawnable", "SerializeChild")]
        public static void ChosenSpawnable_SerializeChild(ref ChosenSpawnable self, Serializer a_serializer) {
            self.SourceId.AddSerialize(a_serializer, 14);
            self.SpawnPool_InfoId.AddSerialize(a_serializer, 14);
            Core.Common.ScriptableObjectWithGUID spawnableSO = self.Spawnable as Core.Common.ScriptableObjectWithGUID;
            a_serializer.AddSO(14, ref spawnableSO, null);
            self.Spawnable = spawnableSO as ISpawnable;
            a_serializer.AddEnum(14, ref self.SourceType, (ChosenSpawnable.ESourceType)0);
        }

        [Restores("Core.Spawning.ChosenSpawnable", "SetDefaultValues")]
        public static void ChosenSpawnable_SetDefaultValues(ref ChosenSpawnable self) { }

        // Leaf outside the pass areas (global-namespace MonoBehaviour), called by the BigHead body mod.
        [Restores("BodyModEffect_Scaler", "Clear")]
        public static void Scaler_Clear(BodyModEffect_Scaler self) {
            self.transform.localScale = self.m_cachedScale;
            UnityEngine.Object.Destroy(self, 0f);
        }

        [Restores("Core.Spawning.ISpawnPool", "get_CustomPrompt")]
        public static UIPromptStyle ISpawnPool_get_CustomPrompt(ISpawnPool self) => null;
    }
}
