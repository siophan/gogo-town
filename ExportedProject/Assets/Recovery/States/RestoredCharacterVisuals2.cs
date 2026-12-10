using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Colours;
using Core.ContentLibrary;
using Core.Debugging;
using Core.Items;
using Core.Managers;
using Core.NPC;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using BodyItemInfo = Core.Visuals.ActorVisualHumanBase.BodyItemInfo;
using BodyItemType = Core.Visuals.ActorVisualHumanBase.BodyItemType;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using MaterialMode = Core.Items.ItemTemplateClothing.MaterialMode;
using NPCComponent = Core.Actors.Modules.NPCDefinitionModule.Component;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States {
    // MonoBehaviour side of the human visuals: ActorVisualAnimated lifetime, ActorVisualHumanBase (body item loading,
    // skinned mesh binding onto the shared rig, material / colour application) and ActorVisualHuman's update.
    // Translated from native code. The animation logic itself is in RestoredCharacterAnim*.cs.
    public static class RestoredCharacterVisuals2 {
        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // =====================================================================================
        // ActorVisualAnimated
        // =====================================================================================
        [Restores("Core.Visuals.Types.ActorVisualAnimated", ".ctor")]
        public static void Animated_Ctor(ActorVisualAnimated self) {
            self.m_animStates = new Dictionary<ActorEventSO.InstanceData, ActorVisualAnimated.AnimStateInfo>();
            self.m_animsToStop = new List<ActorEventSO.InstanceData>();
            self.m_chanceAnimShuffleBagScratch = new Rando.ShuffleBag<ActorEventSO.RandomChanceAnimInfo>();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "get_AnimancerRef")]
        public static Animancer.AnimancerComponent Animated_AnimancerRef(ActorVisualAnimated self) => self.m_animancer;

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "InitInternal")]
        public static void Animated_InitInternal(ActorVisualAnimated self) {
            self.InitAnims(false);
            if (self is FacialFeatures.IFacialAnimTrigger trigger) trigger.BindFacialEvents();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "OnDestroy")]
        public static void Animated_OnDestroy(ActorVisualAnimated self) {
            if (self is FacialFeatures.IFacialAnimTrigger trigger) trigger.ClearFacialEvents();
            if (self.FromPoolType == (ActorVisual.PoolType)1) self.ClearVisuals();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "ReturnVisualInternal")]
        public static void Animated_ReturnVisualInternal(ActorVisualAnimated self) {
            if (self is FacialFeatures.IFacialAnimTrigger trigger) trigger.ClearActorId();
            if (self.FromPoolType != (ActorVisual.PoolType)1) self.ClearVisuals();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "ClearVisuals")]
        public static void Animated_ClearVisuals(ActorVisualAnimated self) {
            if (self is FacialFeatures.IFacialAnimTrigger trigger) trigger.ClearFacialEvents();
            if (self.m_animancer != null && self.m_animancer.Layers != null) {
                for (int i = self.m_animancer.Layers.Count - 1; i >= 0; i--) self.m_animancer.Layers[i]?.DestroyStates();
            }
            self.ClearProps();
            self.m_animStates.Clear();
            self.m_animsToStop.Clear();
            self.m_locoLayer = null;
            self.m_idleLayer = null;
            self.m_chanceAnimShuffleBagScratch.Clear();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "SetActorBindInternal")]
        public static void Animated_SetActorBindInternal(ActorVisualAnimated self, bool a_isFreshlyCreated) {
            if (self is FacialFeatures.IFacialAnimTrigger trigger) trigger.SetActorId(self.Id);
            if (!a_isFreshlyCreated) self.InitAnims(true);
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "OnUnoccluded")]
        public static void Animated_OnUnoccluded(ActorVisualAnimated self) => self.InitAnims(true);

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "GetPropInfo")]
        public static ActorVisualAnimated.PropInfo Animated_GetPropInfo(ActorVisualAnimated self, string name) {
            var props = self.Props;
            for (int i = 0; i < props.Length; i++)
                if (props[i].Name == name) return props[i];
            return null;
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "ClearProps")]
        public static void Animated_ClearProps(ActorVisualAnimated self) {
            if (self.Props == null) return;
            for (int i = 0; i < self.Props.Length; i++) {
                var instance = self.Props[i].Instance;
                if (instance != null) self.Props[i].Instance.SetActive(false);
            }
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "DoUpdate")]
        public static void Animated_DoUpdate(ActorVisualAnimated self) {
            self.PreUpdateInternal();
            self.SyncTransformWithMode(self.m_transformUpdateMode);
            self.PostUpdateInternal();
            int id = self.Id;
            if (AnimationModule.Component.Components.TryGet(id, out var animation)) {
                PositionModule.Component.Components.TryGet(id, out var position);
                RotationModule.Component.Components.TryGet(id, out var rotation);
                MoveableModule.Component.Components.TryGet(id, out var move);
                self.ConsumeAnimationTick(ref animation, ref position, ref rotation, ref move);
                self.UpdateAnimState(ref animation);
            }
            self.DirtyChildVisuals();
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "DirtyChildVisuals")]
        public static void Animated_DirtyChildVisuals(ActorVisualAnimated self) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out var actor)) return;
            var children = Actor.__f_m_children(actor);
            for (int i = 0; i < children.Count; i++) {
                if (!ActorVisuals.TryGetVisual(children[i], out var visual)) continue;
                if (visual.m_transformDirtyFrames < 1) visual.m_transformDirtyFrames = 1;
            }
        }

        // =====================================================================================
        // ActorVisualHumanBase: construction, properties, bind / update / teardown
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHumanBase", ".cctor")]
        public static void HumanBase_Cctor() {
            ActorVisualHumanBase.m_SV_SkinColor = Shader.PropertyToID("_SkinColor");
            ActorVisualHumanBase.m_SV_HairColor = Shader.PropertyToID("_HairColor");
            ActorVisualHumanBase.m_SV_ClothingPrimaryColor = Shader.PropertyToID("_ClothingPrimaryColor");
            ActorVisualHumanBase.m_SV_ClothingSecondaryColor = Shader.PropertyToID("_ClothingSecondaryColor");
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", ".ctor")]
        public static void HumanBase_Ctor(ActorVisualHumanBase self) {
            self.m_allowFacialFeatures = true;
            self.m_existingTransforms = new Dictionary<string, Transform>(128);
            self.m_bodyItems = new BodyItemInfo[(int)BodyItemType.COUNT];
            self.m_pendingBodyItems = new BodyItemInfo[(int)BodyItemType.COUNT];
        }

        [Restores("Core.Visuals.ActorVisualHumanBase/BodyItemInfo", ".ctor")]
        public static void BodyItemInfo_Ctor(BodyItemInfo self) {
            self.Visuals = new List<GameObject>();
            self.BoneNames = new List<string>();
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "get_UseSampledYPos")]
        public static bool HumanBase_UseSampledYPos(ActorVisualHumanBase self) {
            if (self.Id <= 0) return false;
            return Actor.__f_m_parentId(SingletonManager<ActorManager>.Instance.m_actors[self.Id]) <= 0;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "get_ToolAttach")]
        public static Transform HumanBase_ToolAttach(ActorVisualHumanBase self) => self.toolAttachT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_ItemAttach")]
        public static Transform HumanBase_ItemAttach(ActorVisualHumanBase self) => self.itemAttachT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_HeadBone")]
        public static Transform HumanBase_HeadBone(ActorVisualHumanBase self) => self.headBoneT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_BackpackBone")]
        public static Transform HumanBase_BackpackBone(ActorVisualHumanBase self) => self.backpackBoneT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_SkeletonRootBone")]
        public static Transform HumanBase_SkeletonRootBone(ActorVisualHumanBase self) => self.skeletonRootT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_PelvisBone")]
        public static Transform HumanBase_PelvisBone(ActorVisualHumanBase self) => self.pelvisBoneT;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_BodyMaterialRef")]
        public static Material HumanBase_BodyMaterialRef(ActorVisualHumanBase self) => self.m_bodyMaterialInstance;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_HeadMaterialRef")]
        public static Material HumanBase_HeadMaterialRef(ActorVisualHumanBase self) => self.m_headMaterialInstance;
        [Restores("Core.Visuals.ActorVisualHumanBase", "get_FootFallLibrary")]
        public static SoundData_FootFallLibrary HumanBase_FootFallLibrary(ActorVisualHumanBase self) => self.m_NPCFootFall;

        [Restores("Core.Visuals.ActorVisualHumanBase", "SetActorBindInternal")]
        public static void HumanBase_SetActorBindInternal(ActorVisualHumanBase self, bool a_isFreshlyCreated) {
            self.__base_SetActorBindInternal(a_isFreshlyCreated);
            if (self.m_boundActorId > 0) return;
            self.m_boundActorId = self.Id;
            self.m_dirty = true;
            Events.AddEventListener<NPCComponent>(self.Id, new EventDelegate(self.OnNPCDefUpdated));
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "OnNPCDefUpdated")]
        public static void HumanBase_OnNPCDefUpdated(ActorVisualHumanBase self, int a_actorid) {
            if (self != null) self.m_dirty = true;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "DoUpdate")]
        public static void HumanBase_DoUpdate(ActorVisualHumanBase self) {
            if (self.m_dirty) {
                self.m_dirty = false;
                if (NPCComponent.Components.TryGet(self.Id, out var component))
                    self.RegenerateHumanVisual(component.GetNPCSeed(), component.m_npcDef, component.m_animDefinitionStack, component.m_visualOpStack.ToArray());
            }
            self.__base_DoUpdate();
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "OnDestroy")]
        public static void HumanBase_OnDestroy(ActorVisualHumanBase self) {
            self.__base_OnDestroy();
            if (self.m_boundActorId > 0) {
                Events.RemoveEventListener<NPCComponent>(self.m_boundActorId, new EventDelegate(self.OnNPCDefUpdated));
                self.m_boundActorId = 0;
            }
            self.ClearVisualObjects();
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "ClearVisualObjects")]
        public static void HumanBase_ClearVisualObjects(ActorVisualHumanBase self) {
            for (int i = 0; i < self.m_pendingBodyItems.Length; i++) self.RemovePendingBodyItem(self.m_pendingBodyItems[i]);
            for (int i = 0; i < self.m_bodyItems.Length; i++) self.RemoveBodyItem(self.m_bodyItems[i]);
            self.m_existingTransforms.Clear();
            ActorVisualHumanBase.DestroyMaterialInstance(ref self.m_bodyMaterialInstance);
            ActorVisualHumanBase.DestroyMaterialInstance(ref self.m_headMaterialInstance);
            self.m_sharedMouthMaterial = null;
            self.m_sharedEyeMaterial = null;
            self.m_facialFeatures = null;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "DestroyMaterialInstance")]
        public static void HumanBase_DestroyMaterialInstance(ref Material a_material) => DestroyMaterial(ref a_material);

        internal static void DestroyMaterial(ref Material a_material) {
            if (a_material == null) return;
            if (Application.isPlaying) Object.Destroy(a_material);
            else Object.DestroyImmediate(a_material);
            a_material = null;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "SetMaterialInstance")]
        public static void HumanBase_SetMaterialInstance(ActorVisualHumanBase self, Material a_bodyMaterial, Material a_headMaterial) {
            self.m_bodyMaterialInstance = a_bodyMaterial;
            self.m_headMaterialInstance = a_headMaterial;
        }

        // =====================================================================================
        // ActorVisualHumanBase: body item bookkeeping (one active and one pending item per BodyItemType)
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHumanBase", "ActivatePendingBodyItem")]
        public static bool HumanBase_ActivatePendingBodyItem(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo) {
            int type = (int)a_bodyItemInfo.BodyItemType;
            var pending = self.m_pendingBodyItems[type];
            if (pending == null || pending.AssetRef != a_bodyItemInfo.AssetRef) return false;
            var active = self.m_bodyItems[type];
            if (active != null && active.AssetRef == a_bodyItemInfo.AssetRef) return false;
            self.RemoveBodyItem(active);
            self.m_bodyItems[(int)pending.BodyItemType] = pending;
            self.RemovePendingBodyItem(pending);
            return true;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "AddBodyItem")]
        public static void HumanBase_AddBodyItem(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo) {
            if (a_bodyItemInfo == null) return;
            self.m_bodyItems[(int)a_bodyItemInfo.BodyItemType] = a_bodyItemInfo;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "AddPendingBodyItem")]
        public static void HumanBase_AddPendingBodyItem(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo) {
            if (a_bodyItemInfo == null) return;
            self.m_pendingBodyItems[(int)a_bodyItemInfo.BodyItemType] = a_bodyItemInfo;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RemovePendingBodyItem")]
        public static void HumanBase_RemovePendingBodyItem(ActorVisualHumanBase self, BodyItemType a_bodyItemType) =>
            self.RemovePendingBodyItem(self.m_pendingBodyItems[(int)a_bodyItemType]);

        [Restores("Core.Visuals.ActorVisualHumanBase", "RemoveBodyItem")]
        public static void HumanBase_RemoveBodyItem(ActorVisualHumanBase self, BodyItemType a_bodyItemType) =>
            self.RemoveBodyItem(self.m_bodyItems[(int)a_bodyItemType]);

        [Restores("Core.Visuals.ActorVisualHumanBase", "RemovePendingBodyItem")]
        public static void HumanBase_RemovePendingBodyItem(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo) {
            if (a_bodyItemInfo == null) return;
            int type = (int)a_bodyItemInfo.BodyItemType;
            if (self.m_bodyItems[type] != a_bodyItemInfo && a_bodyItemInfo.Handle.IsValid()) Addressables.Release(a_bodyItemInfo.Handle);
            self.m_pendingBodyItems[type] = null;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RemoveBodyItem")]
        public static void HumanBase_RemoveBodyItem(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo) {
            if (a_bodyItemInfo == null) return;
            var boneNames = a_bodyItemInfo.BoneNames;
            for (int i = 0; i < boneNames.Count; i++) self.m_existingTransforms.Remove(boneNames[i]);
            if (a_bodyItemInfo.BodyItemType == BodyItemType.FACIAL_FEATURES) self.RemoveFacialFeaturesBodyItem();
            if (a_bodyItemInfo.PooledVisual != null) {
                a_bodyItemInfo.PooledVisual.ReturnToPool(true);
                a_bodyItemInfo.PooledVisual.GO.transform.SetParent(null, false);
                a_bodyItemInfo.PooledVisual = null;
            }
            var visuals = a_bodyItemInfo.Visuals;
            if (visuals != null) {
                for (int i = visuals.Count - 1; i >= 0; i--) {
                    if (visuals[i] == null) continue;
                    visuals[i].transform.SetParent(null, false);
                    visuals[i].SafeDestroy();
                }
            }
            if (Application.isPlaying && a_bodyItemInfo.Handle.IsValid()) Addressables.Release(a_bodyItemInfo.Handle);
            self.m_bodyItems[(int)a_bodyItemInfo.BodyItemType] = null;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RemoveFacialFeaturesBodyItem")]
        public static void HumanBase_RemoveFacialFeaturesBodyItem(ActorVisualHumanBase self) {
            if (self.m_facialFeatures != null) self.m_facialFeatures.Release();
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "HasPendingBodyItem")]
        public static bool HumanBase_HasPendingBodyItem(ActorVisualHumanBase self, BodyItemType a_bodyItemType, AssetReference a_gameObjectRef) {
            var pending = self.m_pendingBodyItems[(int)a_bodyItemType];
            return pending != null && pending.AssetRef == a_gameObjectRef;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "HasAnyPendingBodyItem")]
        public static bool HumanBase_HasAnyPendingBodyItem(ActorVisualHumanBase self) {
            for (int i = 0; i < (int)BodyItemType.COUNT; i++)
                if (self.m_pendingBodyItems[i] != null) return true;
            return false;
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "HasActiveBodyItem")]
        public static bool HumanBase_HasActiveBodyItem(ActorVisualHumanBase self, BodyItemType a_bodyItemType, AssetReference a_gameObjectRef) {
            var active = self.m_bodyItems[(int)a_bodyItemType];
            return active != null && active.AssetRef == a_gameObjectRef;
        }

        // =====================================================================================
        // ActorVisualHumanBase: rig transform registry
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHumanBase", "RecursivelyRecordTransforms")]
        public static void HumanBase_RecursivelyRecordTransforms(ActorVisualHumanBase self, BodyItemInfo bodyItemInfo) =>
            self.RecursivelyRecordTransforms(self.skeletonRootT, bodyItemInfo);

        [Restores("Core.Visuals.ActorVisualHumanBase", "RecursivelyRecordTransforms")]
        public static void HumanBase_RecursivelyRecordTransforms(ActorVisualHumanBase self, Transform newBoneT, BodyItemInfo bodyItemInfo) {
            if (self.m_existingTransforms.ContainsKey(newBoneT.name)) return;
            if (bodyItemInfo != null) bodyItemInfo.BoneNames.Add(newBoneT.name);
            self.m_existingTransforms.Add(newBoneT.name, newBoneT);
            foreach (Transform child in newBoneT) self.RecursivelyRecordTransforms(child, bodyItemInfo);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "FindTransformInArray")]
        public static Transform HumanBase_FindTransformInArray(ActorVisualHumanBase self, string a_thisName) {
            if (self.m_existingTransforms.TryGetValue(a_thisName, out var transform)) return transform;
            Log.Error("Could not find bone " + a_thisName, null);
            return null;
        }

        // Clones the bones a clothing mesh brings along that the shared rig does not have yet (skirts, tails, ...).
        [Restores("Core.Visuals.ActorVisualHumanBase", "RecursivelyAddNewBones")]
        public static void HumanBase_RecursivelyAddNewBones(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo, Transform opT) {
            if (self.m_existingTransforms.TryGetValue(opT.name, out var existing) && existing == null)
                self.m_existingTransforms.Remove(opT.name);
            if (existing == null) return;
            foreach (Transform child in opT) {
                if (self.m_existingTransforms.TryGetValue(child.name, out var existingChild)) {
                    if (existingChild != null) {
                        self.RecursivelyAddNewBones(a_bodyItemInfo, child);
                        continue;
                    }
                    self.m_existingTransforms.Remove(child.name);
                }
                var bone = Object.Instantiate(child, existing).transform;
                bone.name = child.name;
                bone.localPosition = child.localPosition;
                bone.localRotation = child.localRotation;
                bone.localScale = child.localScale;
                a_bodyItemInfo.Visuals.Add(bone.gameObject);
                self.RecursivelyRecordTransforms(bone, a_bodyItemInfo);
            }
        }

        // =====================================================================================
        // ActorVisualHumanBase: regenerate
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHumanBase", "RegenerateHumanVisual")]
        public static void HumanBase_RegenerateHumanVisual(ActorVisualHumanBase self) {
            if (NPCComponent.Components.TryGet(self.Id, out var component))
                self.RegenerateHumanVisual(component.GetNPCSeed(), component.m_npcDef, component.m_animDefinitionStack, component.m_visualOpStack.ToArray());
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RegenerateHumanVisual")]
        public static void HumanBase_RegenerateHumanVisual(ActorVisualHumanBase self, int a_persistentSeed, NPCDefSO a_npcDef, List<NPCAnimationDefinitionSO> a_animationStack, NPCVisualData[] a_visDefArray) {
            if (self.m_existingTransforms.Count == 0) self.RecursivelyRecordTransforms(self.skeletonRootT, null);
            var library = SingletonManager<ContentLibraries>.Instance.GetLibraryNPCVisuals(a_persistentSeed);
            var fallback = library.m_defaultNPCVisDef.GetVisualData;
            if (self.m_bodyMaterialInstance == null) self.m_bodyMaterialInstance = new Material(library.m_defaultBodyMaterial);
            if (self.m_headMaterialInstance == null) self.m_headMaterialInstance = new Material(library.m_defaultHeadMaterial);

            var head = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.HEAD, a_persistentSeed, fallback, a_visDefArray);
            var torso = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.TORSO, a_persistentSeed, fallback, a_visDefArray);
            var legs = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.LEGS, a_persistentSeed, fallback, a_visDefArray);
            var hat = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.HAT, a_persistentSeed, fallback, a_visDefArray);
            var hair = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.HAIR, a_persistentSeed, fallback, a_visDefArray);
            var faceAccessory = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.FACIAL_ACCESSORY, a_persistentSeed, fallback, a_visDefArray);
            var facialHair = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.FACIAL_HAIR, a_persistentSeed, fallback, a_visDefArray);
            var backpack = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.BACKPACK, a_persistentSeed, fallback, a_visDefArray);

            self.SkinnedElement(BodyItemType.HEAD, head, self.m_headMaterialInstance);
            self.SkinnedElement(BodyItemType.TORSO, torso, self.m_bodyMaterialInstance);
            self.SkinnedElement(BodyItemType.LEGS, legs, self.m_bodyMaterialInstance);
            self.RigidElement(BodyItemType.HAT, hat, self.headBoneT);
            bool flattenHair = hat != null && hat is ItemTemplateHat hatTemplate && hatTemplate.m_hatFlattensHair;
            self.HairElement(BodyItemType.HAIR, hair, flattenHair, self.headBoneT);
            self.RigidElement(BodyItemType.FACIAL_HAIR, facialHair, self.headBoneT);
            self.RigidElement(BodyItemType.FACIAL_ACCESSORY, faceAccessory, self.headBoneT);
            self.RigidElement(BodyItemType.BACKPACK, backpack, self.backpackBoneT);

            var skin = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_SkinColor(a_persistentSeed, fallback, a_visDefArray);
            self.RegenFacialFeatures(a_persistentSeed, fallback, a_visDefArray, skin);
            self.SetSkinColor(skin);
            self.SetHairColor(NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_HairColor(a_persistentSeed, fallback, a_visDefArray));
            self.SetClothingColors(NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_ClothingPalette(a_persistentSeed, fallback, a_visDefArray));

            self.RegenAnimations(a_persistentSeed, a_animationStack);
            if (self.m_facialFeatures != null) self.m_facialFeatures.UpdateMaterialDependencies(self.m_headMaterialInstance);
            self.RegenAudio(a_persistentSeed, a_npcDef, fallback, a_visDefArray);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RegenAudio")]
        public static void HumanBase_RegenAudio(ActorVisualHumanBase self, int a_persistentSeed, NPCDefSO a_npcDef, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_visDefArray) {
            self.m_NPCVoice = a_npcDef.m_npcVoiceOverride != null
                ? a_npcDef.m_npcVoiceOverride
                : NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_Voice(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            self.m_NPCFootFall = a_npcDef.m_npcFootFallOverride != null
                ? a_npcDef.m_npcFootFallOverride
                : NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_FootFall(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RegenFacialFeatures")]
        public static void HumanBase_RegenFacialFeatures(ActorVisualHumanBase self, int a_persistentSeed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_visDefArray, Color a_skinCol) {
            if (!self.m_allowFacialFeatures) return;
            var mesh = NPCVisualDefinition_Outfit_BaseSO.GetVisItemTemplate(BodyItemType.FACIAL_FEATURES, a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            var mouth = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_MouthMaterial(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            var eye = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_EyeMaterial(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            var sclera = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_ScleraColor(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            var pupil = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_PupilColor(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            var iris = NPCVisualDefinition_Outfit_BaseSO.GetVisAsset_IrisColor(a_persistentSeed, a_fallbackVisDef, a_visDefArray);
            self.FaceElement(mesh, mouth, eye, sclera, pupil, iris, a_skinCol, self.headBoneT);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RegenAnimations")]
        public static void HumanBase_RegenAnimations(ActorVisualHumanBase self, int a_persistentSeed, List<NPCAnimationDefinitionSO> a_animationStack) { }

        // =====================================================================================
        // ActorVisualHumanBase: body elements
        // =====================================================================================
        // approx (all element loaders below): native starts Addressables.LoadAssetAsync<T>(assetRef), stores the handle
        // in BodyItemInfo.Handle and continues in a Completed callback. The export has no Addressables catalog, so the
        // asset is loaded synchronously through ExportedAssets, Handle stays default (invalid, so never released) and the
        // callback body runs inline right after AddPendingBodyItem.
        // approx: a failed Addressables load reaches the native Completed callback with a null Result; the failure is
        // logged by Addressables and never propagates into RegenerateHumanVisual. ExportedAssets throws when a key or
        // file is missing from the export, so exactly that case is turned back into "error logged, null result" here
        // (nothing else is caught). Without this a single missing clothing asset would throw out of DoUpdate.
        static T LoadExported<T>(AssetReference a_assetRef) where T : Object {
            try {
                return ExportedAssets.Load<T>(a_assetRef);
            } catch (KeyNotFoundException e) {
                Debug.LogError("[Recovery] human visual asset not in export catalog: " + e.Message);
            } catch (System.IO.FileNotFoundException e) {
                Debug.LogError("[Recovery] human visual asset missing from export: " + e.Message);
            }
            return null;
        }

        static BodyItemInfo BeginPending(ActorVisualHumanBase self, BodyItemType a_type, AssetReference a_assetRef) {
            var info = new BodyItemInfo { AssetRef = a_assetRef, BodyItemType = a_type };
            self.AddPendingBodyItem(info);
            return info;
        }

        static void RemoveBoth(ActorVisualHumanBase self, BodyItemType a_type) {
            self.RemovePendingBodyItem(self.m_pendingBodyItems[(int)a_type]);
            self.RemoveBodyItem(self.m_bodyItems[(int)a_type]);
        }

        // Shared front half of the Rigid / Hair / Skinned loaders: true when a new load has to be started.
        static bool NeedsLoad(ActorVisualHumanBase self, BodyItemType a_type, AssetReference a_assetRef) {
            if (self.HasPendingBodyItem(a_type, a_assetRef)) return false;
            self.RemovePendingBodyItem(self.m_pendingBodyItems[(int)a_type]);
            return !self.HasActiveBodyItem(a_type, a_assetRef);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "RigidElement")]
        public static void HumanBase_RigidElement(ActorVisualHumanBase self, BodyItemType a_bodyItemType, ItemTemplate a_itemRef, Transform a_targetBone) {
            if (a_itemRef != null && a_itemRef is ItemTemplateClothing clothingItem) {
                var assetRef = clothingItem.m_clothingWornPrefab;
                if (assetRef != null && assetRef.RuntimeKeyIsValid()) {
                    if (!NeedsLoad(self, a_bodyItemType, assetRef)) return;
                    var info = BeginPending(self, a_bodyItemType, assetRef);
                    var prefab = LoadExported<GameObject>(assetRef);
                    if (prefab != null)
                        self.AddRigidElement(info, prefab, a_targetBone, self.m_bodyMaterialInstance, clothingItem.m_materialMode, clothingItem.m_preserveMaterialID);
                    return;
                }
            }
            RemoveBoth(self, a_bodyItemType);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "HairElement")]
        public static void HumanBase_HairElement(ActorVisualHumanBase self, BodyItemType a_bodyItemType, ItemTemplate a_itemRef, bool a_isFlattenedHair, Transform a_targetBone) {
            if (a_itemRef != null && a_itemRef is ItemTemplateHair hairItem) {
                AssetReference assetRef = a_isFlattenedHair ? hairItem.m_flattenedHairPrefab : hairItem.m_clothingWornPrefab;
                if (assetRef != null && assetRef.RuntimeKeyIsValid()) {
                    if (!NeedsLoad(self, a_bodyItemType, assetRef)) return;
                    var info = BeginPending(self, a_bodyItemType, assetRef);
                    var prefab = LoadExported<GameObject>(assetRef);
                    if (prefab != null)
                        self.AddRigidElement(info, prefab, a_targetBone, self.m_bodyMaterialInstance, MaterialMode.OVERRIDE_ALL, -1);
                    return;
                }
            }
            RemoveBoth(self, a_bodyItemType);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "SkinnedElement")]
        public static void HumanBase_SkinnedElement(ActorVisualHumanBase self, BodyItemType a_bodyItemType, ItemTemplate a_itemRef, Material a_defaultMaterial) {
            if (a_itemRef != null && a_itemRef is ItemTemplateClothing clothingItem) {
                var assetRef = clothingItem.m_clothingWornPrefab;
                if (assetRef != null && assetRef.RuntimeKeyIsValid()) {
                    if (!NeedsLoad(self, a_bodyItemType, assetRef)) return;
                    var info = BeginPending(self, a_bodyItemType, assetRef);
                    var prefab = LoadExported<GameObject>(assetRef);
                    // approx: with a null Result the native callback throws a NullReferenceException that stays inside
                    // the Addressables completion (the item simply stays pending); here the bind is skipped instead.
                    if (prefab == null) return;
                    bool hasExtraBones = prefab.TryGetComponent<NPCVisualMetaData>(out var meta) && meta.m_hasExtraBones;
                    self.BindSkinnedElement(info, prefab, self.skeletonRootT, hasExtraBones, a_defaultMaterial, clothingItem.m_materialMode, clothingItem.m_preserveMaterialID);
                    return;
                }
            }
            RemoveBoth(self, a_bodyItemType);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "AsyncBindSkinnedElement")]
        public static void HumanBase_AsyncBindSkinnedElement(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo, AsyncOperationHandle<GameObject> a_handle, Material a_materialInstance, MaterialMode a_materialMode, int a_preserveMatID) {
            var prefab = a_handle.Result;
            bool hasExtraBones = prefab.TryGetComponent<NPCVisualMetaData>(out var meta) && meta.m_hasExtraBones;
            self.BindSkinnedElement(a_bodyItemInfo, prefab, self.skeletonRootT, hasExtraBones, a_materialInstance, a_materialMode, a_preserveMatID);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "GetPooledGO")]
        public static GameObject HumanBase_GetPooledGO(ActorVisualHumanBase self, GameObject a_keyGO, Transform a_rootTransform, BodyItemInfo a_bodyItemInfo) {
            var poolObject = GenericPooling.GetGameObjectFromPool(a_keyGO, 1);
            var go = poolObject.GO;
            go.transform.SetParent(a_rootTransform, false);
            a_bodyItemInfo.PooledVisual = poolObject;
            return go;
        }

        static void ApplyMaterialMode(Renderer a_renderer, Material a_materialInstance, MaterialMode a_materialMode, int a_preserveMatID) {
            switch (a_materialMode) {
                case MaterialMode.OVERRIDE_ALL:
                    a_renderer.sharedMaterial = a_materialInstance;
                    break;
                case MaterialMode.PRESERVE_SPECIFIC_ID: {
                    var materials = a_renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (i != a_preserveMatID) materials[i] = a_materialInstance;
                    a_renderer.sharedMaterials = materials;
                    break;
                }
            }
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "AddRigidElement")]
        public static void HumanBase_AddRigidElement(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo, GameObject a_prefab, Transform a_targetBone, Material a_materialInstance, MaterialMode a_materialMode, int a_preserveMatID) {
            if (!self.ActivatePendingBodyItem(a_bodyItemInfo)) return;
            var go = self.GetPooledGO(a_prefab, a_targetBone, a_bodyItemInfo);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            if (!go.TryGetComponent<MeshRenderer>(out var renderer)) return;
            ApplyMaterialMode(renderer, a_materialInstance, a_materialMode, a_preserveMatID);
        }

        // The clothing prefab's SkinnedMeshRenderer is cloned under the rig root and its bones are re-pointed, by name,
        // at the bones of this visual's own skeleton, so every piece animates with the one shared rig.
        [Restores("Core.Visuals.ActorVisualHumanBase", "BindSkinnedElement")]
        public static void HumanBase_BindSkinnedElement(ActorVisualHumanBase self, BodyItemInfo a_bodyItemInfo, GameObject prefabIn, Transform rootTransform, bool bContainsExtraBones, Material a_materialInstance, MaterialMode a_materialMode, int a_preserveMatID) {
            if (!self.ActivatePendingBodyItem(a_bodyItemInfo)) return;
            var source = prefabIn.GetComponentInChildren<SkinnedMeshRenderer>(false);
            var go = self.GetPooledGO(source.gameObject, rootTransform, a_bodyItemInfo);
            var renderer = go.GetComponent<SkinnedMeshRenderer>();
            var sourceBones = source.bones;
            if (bContainsExtraBones) self.RecursivelyAddNewBones(a_bodyItemInfo, source.rootBone);
            var bones = new Transform[sourceBones.Length];
            for (int i = 0; i < sourceBones.Length; i++) bones[i] = self.FindTransformInArray(sourceBones[i].name);
            renderer.rootBone = self.FindTransformInArray(source.rootBone.name);
            renderer.bones = bones;
            ApplyMaterialMode(renderer, a_materialInstance, a_materialMode, a_preserveMatID);
            renderer.localBounds = source.localBounds;
            renderer.updateWhenOffscreen = true;
            renderer.updateWhenOffscreen = false;
            self.m_bodyAnimatorRef.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            self.m_bodyAnimatorRef.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        // Face = three body items: the face prefab (FACIAL_FEATURES, rigid on the head bone) plus the shared mouth and
        // eye materials, which FacialFeatures instantiates per character.
        [Restores("Core.Visuals.ActorVisualHumanBase", "FaceElement")]
        public static void HumanBase_FaceElement(ActorVisualHumanBase self, ItemTemplate a_meshItemRef, ItemTemplateMaterial a_mouthMaterialRef, ItemTemplateMaterial a_eyeMaterialRef, Color a_scleraColor, Color a_pupilColor, Color a_irisColor, Color a_skinColor, Transform a_targetBone) {
            AssetReference meshRef = null;
            if (a_meshItemRef != null && a_meshItemRef is ItemTemplateClothing clothingItem) meshRef = clothingItem.m_clothingWornPrefab;
            if (meshRef == null || !meshRef.RuntimeKeyIsValid()) {
                RemoveBoth(self, BodyItemType.FACIAL_FEATURES);
                RemoveBoth(self, BodyItemType.MOUTH);
                RemoveBoth(self, BodyItemType.EYE);
                return;
            }

            var pending = self.m_pendingBodyItems[(int)BodyItemType.FACIAL_FEATURES];
            if (pending == null || pending.AssetRef != meshRef) {
                self.RemovePendingBodyItem(pending);
                var active = self.m_bodyItems[(int)BodyItemType.FACIAL_FEATURES];
                if (active != null && active.AssetRef == meshRef) {
                    if (self.m_facialFeatures != null) {
                        self.m_facialFeatures.SetIrisColor(a_irisColor);
                        self.m_facialFeatures.SetScleraColor(a_scleraColor);
                        self.m_facialFeatures.SetPupilColor(a_pupilColor);
                        self.m_facialFeatures.SetMouthColorMod(a_skinColor);
                    }
                } else {
                    var info = BeginPending(self, BodyItemType.FACIAL_FEATURES, meshRef);
                    var prefab = LoadExported<GameObject>(meshRef);
                    // approx: same as SkinnedElement, a null Result makes the native callback throw inside the
                    // Addressables completion after ActivatePendingBodyItem; here the callback body is skipped.
                    if (prefab != null && self.ActivatePendingBodyItem(info)) {
                        var go = self.GetPooledGO(prefab, a_targetBone, info);
                        go.transform.localPosition = Vector3.zero;
                        go.transform.localRotation = Quaternion.identity;
                        self.m_facialFeatures = go.GetComponent<FacialFeatures>();
                        if (self.m_facialFeatures != null) {
                            self.m_facialFeatures.Init(false, true);
                            self.m_facialFeatures.SetScleraColor(a_scleraColor);
                            self.m_facialFeatures.SetPupilColor(a_pupilColor);
                            self.m_facialFeatures.SetIrisColor(a_irisColor);
                            self.m_facialFeatures.SetMouthColorMod(a_skinColor);
                            self.AutoBindFacialMaterials();
                        }
                    }
                }
            }

            // Native compares the mouth / eye slots against the face mesh reference (not the material reference), so
            // these two are reloaded on every regeneration; kept as is.
            pending = self.m_pendingBodyItems[(int)BodyItemType.MOUTH];
            if (pending == null || pending.AssetRef != meshRef) {
                self.RemovePendingBodyItem(pending);
                var active = self.m_bodyItems[(int)BodyItemType.MOUTH];
                if ((active == null || active.AssetRef != meshRef) && a_mouthMaterialRef != null) {
                    var materialRef = a_mouthMaterialRef.MaterialPrefab;
                    var info = BeginPending(self, BodyItemType.MOUTH, materialRef);
                    var material = LoadExported<Material>(materialRef);
                    if (self.ActivatePendingBodyItem(info)) {
                        self.m_sharedMouthMaterial = material;
                        self.AutoBindFacialMaterials();
                    }
                }
            }

            pending = self.m_pendingBodyItems[(int)BodyItemType.EYE];
            if (pending == null || pending.AssetRef != meshRef) {
                self.RemovePendingBodyItem(pending);
                var active = self.m_bodyItems[(int)BodyItemType.EYE];
                if ((active == null || active.AssetRef != meshRef) && a_eyeMaterialRef != null) {
                    var materialRef = a_eyeMaterialRef.MaterialPrefab;
                    var info = BeginPending(self, BodyItemType.EYE, materialRef);
                    var material = LoadExported<Material>(materialRef);
                    if (self.ActivatePendingBodyItem(info)) {
                        self.m_sharedEyeMaterial = material;
                        self.AutoBindFacialMaterials();
                    }
                }
            }
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "AutoBindFacialMaterials")]
        public static void HumanBase_AutoBindFacialMaterials(ActorVisualHumanBase self) {
            if (self.m_facialFeatures == null) return;
            if (self.m_sharedMouthMaterial != null) self.m_facialFeatures.SetMouthMaterial(self.m_sharedMouthMaterial, true);
            if (self.m_sharedEyeMaterial != null) self.m_facialFeatures.SetEyeMaterial(self.m_sharedEyeMaterial, true);
            self.m_facialFeatures.UpdateMaterialDependencies(self.m_headMaterialInstance);
        }

        // =====================================================================================
        // ActorVisualHumanBase: colours
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHumanBase", "SetSkinColor")]
        public static void HumanBase_SetSkinColor(ActorVisualHumanBase self, Color a_Color) {
            self.m_bodyMaterialInstance.SetColor(ActorVisualHumanBase.m_SV_SkinColor, a_Color);
            self.m_headMaterialInstance.SetColor(ActorVisualHumanBase.m_SV_SkinColor, a_Color);
        }

        [Restores("Core.Visuals.ActorVisualHumanBase", "SetHairColor")]
        public static void HumanBase_SetHairColor(ActorVisualHumanBase self, Color a_Color) =>
            self.m_bodyMaterialInstance.SetColor(ActorVisualHumanBase.m_SV_HairColor, a_Color);

        [Restores("Core.Visuals.ActorVisualHumanBase", "SetClothingColors")]
        public static void HumanBase_SetClothingColors(ActorVisualHumanBase self, ColourPalette a_palette) {
            if (!PaletteCollectionSO.SetMaterialTriColor(ref self.m_bodyMaterialInstance, a_palette))
                Log.Error("Error: material or palette is null!", null);
            if (self.m_headMaterialInstance != null && !PaletteCollectionSO.SetMaterialTriColor(ref self.m_headMaterialInstance, a_palette))
                Log.Error("Error: material or palette is null!", null);
        }

        // =====================================================================================
        // ActorVisualHuman
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHuman", ".cctor")]
        public static void Human_Cctor() {
            ActorVisualHuman.k_humanCenter = new Vector3(0f, 0.5f, 0f);
            ActorVisualHuman.k_humanExtents = new Vector3(0.5f, 0.5f, 0.5f);
            ActorVisualHuman.s_turnRadiansToVelocity = 14.32394f;
        }

        [Restores("Core.Visuals.ActorVisualHuman", ".ctor")]
        public static void Human_Ctor(ActorVisualHuman self) {
            self.m_VelocitySmoothing = 8f;
            self.m_heldItemWeightSmoothing = 8f;
            self.m_idleWeight = 0.1f;
            self.m_idleIDX = -1;
        }

        [Restores("Core.Visuals.ActorVisualHuman", "GetSmoothedVelocity")]
        public static Vector3 Human_GetSmoothedVelocity(ActorVisualHuman self) => self.m_smoothVelocity;

        [Restores("Core.Visuals.ActorVisualHuman", "ReturnVisualInternal")]
        public static void Human_ReturnVisualInternal(ActorVisualHuman self) => self.__base_ReturnVisualInternal();

        [Restores("Core.Visuals.ActorVisualHuman", "DoUpdate")]
        public static void Human_DoUpdate(ActorVisualHuman self) {
            self.__base_DoUpdate();
            if (self.m_updateIdleRandom) {
                self.m_updateIdleRandom = false;
                if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
                else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, self.m_idleSpiceClips.Length);
                self.m_idleState.Time = 0f;
                self.m_idleState.Clip = self.m_idleIDX < 0 ? self.m_idleBaseClip : self.m_idleSpiceClips[self.m_idleIDX];
            }
            self.UpdateBackpackVisibility();
        }
    }
}
