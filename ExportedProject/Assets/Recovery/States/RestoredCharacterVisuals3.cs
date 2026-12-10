using Core.Actors.Modules;
using Core.Items;
using Core.NPC;
using Core.Visuals;
using UnityEngine;
using UnityEngine.AddressableAssets;
using BodyItemType = Core.Visuals.ActorVisualHumanBase.BodyItemType;
using MaterialMode = Core.Items.ItemTemplateClothing.MaterialMode;
using NPCComponent = Core.Actors.Modules.NPCDefinitionModule.Component;

namespace GGT.Recovery.States {
    // Face component of the human visuals (FacialFeatures: per-character eye / mouth material instances and colour
    // binds) and the clothing / material item templates. Translated from native code; the facial
    // animation logic is in RestoredCharacterAnim2.cs.
    public static class RestoredCharacterVisuals3 {
        // =====================================================================================
        // FacialFeatures (face prefab component: eye / mouth material instances and colour binds)
        // =====================================================================================
        [Restores("Core.NPC.FacialFeatures", ".cctor")]
        public static void Facial_Cctor() {
            FacialFeatures.teethStartOffset = -0.045f;
            FacialFeatures.teethDistMul = 8f;
            FacialFeatures.m_SV_FaceAnimParams = Shader.PropertyToID("_FaceAnimParams");
            FacialFeatures.m_SV_ScleraColor = Shader.PropertyToID("_ScleraColor");
            FacialFeatures.m_SV_PupilColor = Shader.PropertyToID("_PupilColor");
            FacialFeatures.m_SV_IrisColor = Shader.PropertyToID("_IrisColor");
            FacialFeatures.m_SV_MouthColMod = Shader.PropertyToID("_MouthColorMod");
            FacialFeatures.s_colClear = default;
            FacialFeatures.s_SV_eyeColourOverride = Shader.PropertyToID("_EyeColourOverride");
        }

        [Restores("Core.NPC.FacialFeatures", ".ctor")]
        public static void Facial_Ctor(FacialFeatures self) {
            self.m_supportsEyes = true;
            self.m_supportsMouth = true;
        }

        [Restores("Core.NPC.FacialFeatures", "Init")]
        public static void Facial_Init(FacialFeatures self, bool a_propogateDefaultMaterials, bool a_beginNeutralAnimation) {
            self.Release();
            if (self.m_supportsMouth) {
                self.m_cachedBT_TeethUpper = self.m_BoneTracking_TeethUpper.localPosition.y;
                self.m_cachedBT_TeethLower = self.m_BoneTracking_TeethLower.localPosition.y;
                if (a_propogateDefaultMaterials) self.SetMouthMaterial(self.m_mouthRendererRef.sharedMaterial, false);
                self.m_mouthAnimancer.SetCreateGraphWhileDisabledWhitelisted();   // inlined field write in native
                if (a_beginNeutralAnimation) self.m_mouthAnimancer.Play(self.m_emoteNeutralMouth);
            }
            if (self.m_supportsEyes) {
                if (a_propogateDefaultMaterials) self.SetEyeMaterial(self.m_eyeRendererRef.sharedMaterial, false);
                self.m_eyeAnimancer.SetCreateGraphWhileDisabledWhitelisted();
                if (a_beginNeutralAnimation) self.m_eyeAnimancer.Play(self.m_emoteNeutralEye);
            }
        }

        [Restores("Core.NPC.FacialFeatures", "Release")]
        public static void Facial_Release(FacialFeatures self) {
            if (self.m_supportsMouth && self.m_mouthAnimancer.IsPlayableInitialized) self.m_mouthAnimancer.Playable.DestroyGraph();
            if (self.m_supportsEyes && self.m_eyeAnimancer.IsPlayableInitialized) self.m_eyeAnimancer.Playable.DestroyGraph();
        }

        [Restores("Core.NPC.FacialFeatures", "OnDestroy")]
        public static void Facial_OnDestroy(FacialFeatures self) {
            FacialFeatures.DestroyMaterialInstance(ref self.m_materialInstanceMouth);
            FacialFeatures.DestroyMaterialInstance(ref self.m_materialInstanceEye);
        }

        [Restores("Core.NPC.FacialFeatures", "DestroyMaterialInstance")]
        public static void Facial_DestroyMaterialInstance(ref Material a_material) => RestoredCharacterVisuals2.DestroyMaterial(ref a_material);

        [Restores("Core.NPC.FacialFeatures", "SetScleraColor")]
        public static void Facial_SetScleraColor(FacialFeatures self, Color a_eyeColor) {
            self.m_scleraEyeColor = a_eyeColor;
            self.UpdateMatColBinds();
        }

        [Restores("Core.NPC.FacialFeatures", "SetPupilColor")]
        public static void Facial_SetPupilColor(FacialFeatures self, Color a_eyeColor) {
            self.m_pupilEyeColor = a_eyeColor;
            self.UpdateMatColBinds();
        }

        [Restores("Core.NPC.FacialFeatures", "SetIrisColor")]
        public static void Facial_SetIrisColor(FacialFeatures self, Color a_eyeColor) {
            self.m_irisEyeColor = a_eyeColor;
            self.UpdateMatColBinds();
        }

        [Restores("Core.NPC.FacialFeatures", "SetMouthColorMod")]
        public static void Facial_SetMouthColorMod(FacialFeatures self, Color a_mouthColorMod) {
            self.m_mouthModColor = a_mouthColorMod;
            self.UpdateMatColBinds();
        }

        [Restores("Core.NPC.FacialFeatures", "UpdateMatColBinds")]
        public static void Facial_UpdateMatColBinds(FacialFeatures self) {
            if (self.m_supportsEyes && self.m_materialInstanceEye != null) {
                self.m_materialInstanceEye.SetColor(FacialFeatures.m_SV_ScleraColor, self.m_scleraEyeColor);
                self.m_materialInstanceEye.SetColor(FacialFeatures.m_SV_PupilColor, self.m_pupilEyeColor);
                self.m_materialInstanceEye.SetColor(FacialFeatures.m_SV_IrisColor, self.m_irisEyeColor);
            }
            if (self.m_supportsMouth && self.m_materialInstanceMouth != null)
                self.m_materialInstanceMouth.SetColor(FacialFeatures.m_SV_MouthColMod, self.m_mouthModColor);
        }

        [Restores("Core.NPC.FacialFeatures", "get_EyeOverrideClearCol")]
        public static Color Facial_EyeOverrideClearCol() => FacialFeatures.s_colClear;

        [Restores("Core.NPC.FacialFeatures", "SetMouthMaterial")]
        public static void Facial_SetMouthMaterial(FacialFeatures self, Material a_sharedMatRef, bool a_updateColorBind) {
            if (!self.m_supportsMouth) return;
            FacialFeatures.DestroyMaterialInstance(ref self.m_materialInstanceMouth);
            self.m_materialInstanceMouth = new Material(a_sharedMatRef);
            self.m_mouthRendererRef.sharedMaterial = self.m_materialInstanceMouth;
            if (a_updateColorBind) self.UpdateMatColBinds();
        }

        [Restores("Core.NPC.FacialFeatures", "SetEyeMaterial")]
        public static void Facial_SetEyeMaterial(FacialFeatures self, Material a_sharedMatRef, bool a_updateColorBind) {
            if (!self.m_supportsEyes) return;
            FacialFeatures.DestroyMaterialInstance(ref self.m_materialInstanceEye);
            self.m_materialInstanceEye = new Material(a_sharedMatRef);
            self.m_eyeRendererRef.sharedMaterial = self.m_materialInstanceEye;
            if (a_updateColorBind) self.UpdateMatColBinds();
        }

        // Teeth offsets for the mouth shader, driven by how far the two tracking bones moved from their rest pose.
        [Restores("Core.NPC.FacialFeatures", "TickMaterials")]
        public static void Facial_TickMaterials(FacialFeatures self) {
            if (!self.m_supportsMouth || self.m_materialInstanceMouth == null) return;
            var zero = Vector4.zero;
            float upper = -(self.m_cachedBT_TeethUpper - self.m_BoneTracking_TeethUpper.localPosition.y) * FacialFeatures.teethDistMul + FacialFeatures.teethStartOffset;
            float lower = (self.m_cachedBT_TeethLower - self.m_BoneTracking_TeethLower.localPosition.y) * FacialFeatures.teethDistMul + FacialFeatures.teethStartOffset;
            self.m_materialInstanceMouth.SetVector(FacialFeatures.m_SV_FaceAnimParams, new Vector4(upper, lower, zero.z, zero.w));
        }

        [Restores("Core.NPC.FacialFeatures", "UpdateMaterialDependencies")]
        public static void Facial_UpdateMaterialDependencies(FacialFeatures self, Material a_charSharedMaterial) { }

        // =====================================================================================
        // Clothing / material item templates
        // =====================================================================================
        [Restores("Core.Items.ItemTemplateClothing", "get_ClothingWornPrefab")]
        public static AssetReferenceGameObject Clothing_ClothingWornPrefab(ItemTemplateClothing self) => self.m_clothingWornPrefab;
        [Restores("Core.Items.ItemTemplateClothing", "get_BodyItemType")]
        public static BodyItemType Clothing_BodyItemType(ItemTemplateClothing self) => self.m_bodyItemType;
        [Restores("Core.Items.ItemTemplateClothing", "get_ClothingMaterialMode")]
        public static MaterialMode Clothing_ClothingMaterialMode(ItemTemplateClothing self) => self.m_materialMode;
        [Restores("Core.Items.ItemTemplateClothing", "get_PreserveMaterialID")]
        public static int Clothing_PreserveMaterialID(ItemTemplateClothing self) => self.m_preserveMaterialID;
        [Restores("Core.Items.ItemTemplateHat", "get_ShouldFlattenHair")]
        public static bool Hat_ShouldFlattenHair(ItemTemplateHat self) => self.m_hatFlattensHair;
        [Restores("Core.Items.ItemTemplateHair", "get_FlattenedHairPrefab")]
        public static AssetReferenceGameObject Hair_FlattenedHairPrefab(ItemTemplateHair self) => self.m_flattenedHairPrefab;

        [Restores("Core.Items.ItemTemplateClothing", "Core.Items.ICustomisationItem.Apply")]
        public static void Clothing_Apply(ItemTemplateClothing self, int a_target) {
            if (!NPCComponent.Components.TryGet(a_target, out var component)) return;
            component.CustomClothing.SetClothingTemplate(self);
            component.RebuildOpStack();
            component.Commit(true);
        }

        [Restores("Core.Items.ItemTemplateMaterial", "Core.Items.ICustomisationItem.Apply")]
        public static void Material_Apply(ItemTemplateMaterial self, int a_target) {
            if (!NPCComponent.Components.TryGet(a_target, out var component)) return;
            component.CustomClothing.SetMaterialTemplate(self);
            component.Commit(true);
        }
    }
}
