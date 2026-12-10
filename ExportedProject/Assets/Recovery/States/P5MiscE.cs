using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Core;
using Core.Addressable;
using Core.Categories;
using Core.Common;
using Core.Common.Data;
using Core.Data;
using Core.Level;
using Core.Localization;
using Core.Networking;
using Core.Networking.Platforms;
using Core.Platform;
using Core.Platform.PC;
using Core.RNG;
using Core.TownInfo;
using Core.UI.Inventory.Modes;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // par5 "misc" area, part E: InventoryCategorySO.CanDisplay, property-attribute constructors, IconStudio field initialisers,
    // AddressableManager constructor and a few one-line platform / filter methods.
    public static class P5MiscE {
        // ------------------------------------------------------------------ Core.Categories.InventoryCategorySO

        [Restores("Core.Categories.InventoryCategorySO", "CanDisplay")]
        public static bool InventoryCategorySO_CanDisplay(InventoryCategorySO self, int a_ownerPlayerId, LevelData.Level a_activeLevelData) {
            if (self.m_requiredMPPermission != 0 && !PlayerPermissionSO.HasPermission(a_ownerPlayerId, self.m_requiredMPPermission)) return false;
            // native reads TypeRef.m_type directly (inlined TypeRef.Type)
            if (self.InventoryMode.Type == typeof(InventoryMode_Blockers)) return InventoryMode_Blockers.CanDisplayMode(a_ownerPlayerId, a_activeLevelData);
            if (self.InventoryMode.Type == typeof(InventoryMode_Paint) && GameModeData.ExpectedWorldData.m_isTutorial) return false;
            if (self.InventoryMode.Type == typeof(InventoryMode_Move) && GameModeData.ExpectedWorldData.m_isTutorial) return false;
            return true;
        }

        // ------------------------------------------------------------------ property attributes (field initialisation)

        [Restores("Core.Common.Data.DataSourceRefAttribute", ".ctor")]
        public static void DataSourceRefAttribute_Ctor(DataSourceRefAttribute self, Type a_dataSourceType) {
            DataSourceRefAttribute.__bf_DataSourceType(self) = a_dataSourceType;
        }

        [Restores("Core.Common.Data.DataSourceRefAttribute", ".ctor")]
        public static void DataSourceRefAttribute_Ctor(DataSourceRefAttribute self, Type a_dataSourceType, string a_lockedSource, string a_itemName) {
            DataSourceRefAttribute.__bf_DataSourceType(self) = a_dataSourceType;
            DataSourceRefAttribute.__bf_LockedSource(self) = UID.CreateFromUnityGUID(a_lockedSource);
            DataSourceRefAttribute.__bf_DesiredItemName(self) = a_itemName;
        }

        [Restores("Core.Data.TypeRef_Attribute", ".ctor")]
        public static void TypeRef_Attribute_Ctor(TypeRef_Attribute self, Type a_type) {
            self.Type = a_type;
        }

        [Restores("Core.Data.TypeRef_Attribute", ".ctor")]
        public static void TypeRef_Attribute_Ctor(TypeRef_Attribute self, Type a_type, Type[] a_types) {
            self.Type = a_type;
            self.SpecificTypes = a_types;
        }

        // The placeholder chains to base(null), so the inlined base constructor body is repeated here.
        [Restores("Core.Data.TypeRef_DerivesFrom", ".ctor")]
        public static void TypeRef_DerivesFrom_Ctor(TypeRef_DerivesFrom self, Type a_type) {
            self.Type = a_type;
        }

        [Restores("Core.Common.UIDCollectionRefAttribute", ".ctor")]
        public static void UIDCollectionRefAttribute_Ctor(UIDCollectionRefAttribute self, Type a_collectionType, bool a_allowNull) {
            UIDCollectionRefAttribute.__bf_CollectionType(self) = a_collectionType;
            UIDCollectionRefAttribute.__bf_AllowNull(self) = a_allowNull;
        }

        [Restores("Core.Common.UIDCollectionRefAttribute", ".ctor")]
        public static void UIDCollectionRefAttribute_Ctor(UIDCollectionRefAttribute self, Type a_collectionType, Type a_subType) {
            UIDCollectionRefAttribute.__bf_CollectionType(self) = a_collectionType;
            UIDCollectionRefAttribute.__bf_CollectionSubType(self) = a_subType;
        }

        // ------------------------------------------------------------------ Core.IconStudio

        [Restores("Core.IconStudio", ".cctor")]
        public static void IconStudio_Cctor() {
            IconStudio.m_SV_SkinColor = Shader.PropertyToID("_SkinColor");
            IconStudio.m_SV_ScleraColor = Shader.PropertyToID("_ScleraColor");
            IconStudio.m_SV_PupilColor = Shader.PropertyToID("_PupilColor");
            IconStudio.m_SV_IrisColor = Shader.PropertyToID("_IrisColor");
            IconStudio.m_SV_FaceAnimParams = Shader.PropertyToID("_FaceAnimParams");
        }

        [Restores("Core.IconStudio", ".ctor")]
        public static void IconStudio_Ctor(IconStudio self) {
            self.m_squareScratchSize = 1024;
            self.m_squareTargetSize = 128;
            self.m_presentationMainLightShadowRes = 4096;
            self.m_presentationShadowFitSlop = 2.5f;
            self.m_presentationShadowDepthBias = 1.5f;
            self.m_presentationShadowNormalBias = 2f;
            self.m_presentationShadowNearPlane = 0.5f;
            self.m_useSilhouetteRefineIcons = true;
            self.m_silhouetteEdgeInsetPx = 2;
            self.m_silhouetteAlphaThreshold = 2;
            self.m_silhouetteMinHitPixels = 16;
            self.m_silhouetteMaxIterations = 3;
            self.outputPath = "/Content/Sprites/ObjectIcons/";
            self.outputFilenamePrefix = "ObjIcon_";
            self.outputPresentPath = "/MarketingShots/";
            self.outputPresentFilenamePrefix = "Marketing_";
            self.outputPresentAlphaFilenamePrefix = "Marketing_Alpha_";
        }

        [Restores("Core.IconStudio/GenOverrides", ".ctor")]
        public static void IconStudio_GenOverrides_Ctor(IconStudio.GenOverrides self) {
            self.m_objectEulerRotationOffset = Vector3.zero;
            self.m_animationNormalizedTime = 0.5f;
        }

        static readonly Func<object, object> s_memberwiseClone = (Func<object, object>)Delegate.CreateDelegate(typeof(Func<object, object>),
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic));

        [Restores("Core.IconStudio/GenOverrides", "Clone")]
        public static object IconStudio_GenOverrides_Clone(IconStudio.GenOverrides self) {
            return s_memberwiseClone(self); // approx: native is MemberwiseClone(); a helper cannot call the protected method directly
        }

        [Restores("Core.IconStudioMod_HideParent", "ExecuteIconStudioPreMod")]
        public static void IconStudioMod_HideParent_ExecuteIconStudioPreMod(IconStudioMod_HideParent self, IconStudio a_iconStudioRef, UnityEngine.Object a_source,
            bool a_allowRandomise) {
            if ((bool)self.transform.parent) self.transform.parent.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Core.Addressable.AddressableManager

        [Restores("Core.Addressable.AddressableManager", ".ctor")]
        public static void AddressableManager_Ctor(AddressableManager self) {
            self.m_instances = new Dictionary<AssetReference, List<GameObject>>();
            self.m_assets = new Dictionary<AssetReference, AddressableManager.Ref>();
        }

        // ------------------------------------------------------------------ Core.Platform.PC.SaveDataPC

        [Restores("Core.Platform.PC.SaveDataPC", "DeleteTownProfile")]
        public static void SaveDataPC_DeleteTownProfile(SaveDataPC self, TownProfileInfo a_townInfo, Action a_onFail, Action a_onSuccess) {
            if (ReferenceEquals(a_townInfo, null) || a_townInfo.DirName == null || a_townInfo.DirName.Length <= 0) {
                a_onFail?.Invoke();
                return;
            }
            string path = self.GetFullPath("", a_townInfo);
            // approx: the protected region and the catch type are not visible in the listing; the try is placed around the file
            // operations (the listing ends it right after the directory removal) with a catch-all that reports failure.
            try {
                string[] files = Directory.GetFiles(path);
                for (int i = 0; i < files.Length; i++) File.Delete(files[i]);
                Directory.Delete(path);
            } catch (Exception) {
                a_onFail?.Invoke();
                return;
            }
            a_onSuccess?.Invoke();
        }

        // ------------------------------------------------------------------ one-liners

        [Restores("Core.Platform.PC.GenericPCPlatform", "TryGetUserFromString")]
        public static bool GenericPCPlatform_TryGetUserFromString(GenericPCPlatform self, string a_id, out IUserInfo a_info) {
            a_info = null;
            return false;
        }

        [Restores("Core.RNG.RandoGroupDataSource", "GetInstanceType")]
        public static Type RandoGroupDataSource_GetInstanceType(RandoGroupDataSource self) {
            throw new NotImplementedException();
        }

        [Restores("Core.TownInfo.TownInfoFilters/ISlotOwner_HasEmptySlots", "get_Label")]
        public static LocalizedString HasEmptySlots_get_Label(TownInfoFilters.ISlotOwner_HasEmptySlots self) {
            return new LocalizedString("TownInfo/Filters/HasEmptySlots");
        }
    }
}
