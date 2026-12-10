using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Colours;
using Core.Common;
using Core.ContentLibrary;
using Core.Debugging;
using Core.GameData;
using Core.GFX.Colours;
using Core.Items;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals;
using UnityEngine;
using BodyItemType = Core.Visuals.ActorVisualHumanBase.BodyItemType;
using EBodyMaterialType = Core.Visuals.ActorVisualHumanBase.EBodyMaterialType;
using NPCComponent = Core.Actors.Modules.NPCDefinitionModule.Component;
using SwatchRef = Core.Common.UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref;

namespace GGT.Recovery.States {
    // Data side of the human visuals: the NPC definition component (which outfit definitions an actor wears and the seed
    // they are rolled with), the outfit data (NPCVisualData) lookups, the NPC visual content library, palette
    // collections and the generic GameObject pool. Translated from native code. The MonoBehaviour side
    // (ActorVisualHumanBase and friends) is in RestoredCharacterVisuals2.cs.
    public static class RestoredCharacterVisuals {
        // =====================================================================================
        // NPCDefinitionModule
        // =====================================================================================
        [Restores("Core.Actors.Modules.NPCDefinitionModule", "Init")]
        public static void NPCDefinitionModule_Init(NPCDefinitionModule self, int a_actorId) {
            var component = NPCComponent.Components.Get(a_actorId);
            component.Init(a_actorId, self.m_npcDefLibrary, self.GetNPCDef(false), false);
            NPCComponent.Components.Commit(component, true);
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule", "GetNPCDef")]
        public static NPCDefSO NPCDefinitionModule_GetNPCDef(NPCDefinitionModule self, bool a_ignoreWorldDataOverrides) {
            var result = self.NPCDef;
            ref var overrides = ref NPCDefinitionModule.__f_WorldDataOverrides(self);
            if (a_ignoreWorldDataOverrides || overrides == null) return result;
            var world = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            if (world == null || overrides == null) return result;
            for (int i = 0; i < overrides.Length; i++)
                if (overrides[i].WorldData == world) result = overrides[i].NPCDef;
            return result;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule", "RebuildOpStack")]
        public static void NPCDefinitionModule_RebuildOpStack(ref List<NPCVisualData> a_visualOpStack, List<NPCVisualDefinition_Outfit_BaseSO> a_visualDefStack) {
            a_visualOpStack.Clear();
            for (int i = 0; i < a_visualDefStack.Count; i++) a_visualOpStack.Add(a_visualDefStack[i].GetVisualData);
        }

        // The custom clothing layer goes in between the last definition sorted below CLOTHING_CHOICE and the first one
        // at or above it (or at the very end when there is no such boundary).
        [Restores("Core.Actors.Modules.NPCDefinitionModule", "RebuildOpStack")]
        public static void NPCDefinitionModule_RebuildOpStack(ref List<NPCVisualData> a_visualOpStack, List<NPCVisualDefinition_Outfit_BaseSO> a_visualDefStack, NPCVisualData a_customClothing) {
            a_visualOpStack.Clear();
            bool inserted = false;
            for (int i = 0; i < a_visualDefStack.Count; i++) {
                a_visualOpStack.Add(a_visualDefStack[i].GetVisualData);
                if (inserted) continue;
                if (i != a_visualDefStack.Count - 1) {
                    if ((int)a_visualDefStack[i].SortingID >= (int)NPCDefSorting.CLOTHING_CHOICE) continue;
                    if ((int)a_visualDefStack[i + 1].SortingID < (int)NPCDefSorting.CLOTHING_CHOICE) continue;
                }
                a_visualOpStack.Add(a_customClothing);
                inserted = true;
            }
        }

        // =====================================================================================
        // NPCDefinitionModule.Component
        // =====================================================================================
        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "get_CustomClothing")]
        public static NPCVisualData Component_CustomClothing(ref NPCComponent self) => NPCComponent.__f_m_customClothing(ref self);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "get_IsBackpackForcedVisible")]
        public static bool Component_IsBackpackForcedVisible(ref NPCComponent self) => NPCComponent.__f_m_backpackForcedVisible(ref self);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ForceBackpackVisible")]
        public static void Component_ForceBackpackVisible(ref NPCComponent self, bool a_set) => NPCComponent.__f_m_backpackForcedVisible(ref self) = a_set;

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "GetNPCSeed")]
        public static int Component_GetNPCSeed(ref NPCComponent self) => NPCComponent.__f_m_visualSeed(ref self);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref NPCComponent self) { }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "get_HasPendingDefinitions")]
        public static bool Component_HasPendingDefinitions(ref NPCComponent self) {
            var pending = NPCComponent.__f_m_visualDefinitionStackPending(ref self);
            if (pending != null && pending.Count > 0) return true;
            var pendingRemove = NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self);
            return pendingRemove != null && pendingRemove.Count > 0;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "Init")]
        public static void Component_Init(ref NPCComponent self, int a_actorIDRef, NPCDefLibrarySO a_library, NPCDefSO a_npcDef, bool a_ignoreStory) {
            self.SetNPCDef(a_library, a_npcDef, a_actorIDRef, false);
            var def = self.m_npcDef;
            if (def == null) return;
            def.InitName(a_actorIDRef);
            if (a_ignoreStory) return;
            def.InitDialogue(a_actorIDRef);
            def.InitStory(a_actorIDRef);
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ResetNPCDef")]
        public static void Component_ResetNPCDef(ref NPCComponent self, bool a_ignoreWorldDataOverrides) {
            var library = self.Source.m_npcDefLibrary;
            var def = self.Source.GetNPCDef(a_ignoreWorldDataOverrides);
            self.SetNPCDef(library, def, Rando.global.Next(), true);
            NPCComponent.Components.Commit(self, true);
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SetNPCDef")]
        public static void Component_SetNPCDef(ref NPCComponent self, NPCDefLibrarySO a_library, NPCDefSO a_npcDef, int a_seed, bool a_ignoreStory) {
            if (a_npcDef != null) self.m_npcDef = a_npcDef;
            else if (a_library != null) self.m_npcDef = a_library.GetSeededDef(Rando.SeededNext(a_seed + 87));

            var def = self.m_npcDef;
            if (def == null) return;
            NPCComponent.__f_m_visualSeed(ref self) = def.m_randomiseVisualSeed ? Rando.global.Next() : Rando.SeededNext(a_seed + 139);
            self.m_visualDefinitionStack = def.m_visualDefinitionStack == null
                ? new List<NPCVisualDefinition_Outfit_BaseSO>()
                : new List<NPCVisualDefinition_Outfit_BaseSO>(def.m_visualDefinitionStack);
            self.m_animDefinitionStack = def.m_animDefinitionStack == null
                ? new List<NPCAnimationDefinitionSO>()
                : new List<NPCAnimationDefinitionSO>(def.m_animDefinitionStack);
            NPCComponent.__f_m_visualDefinitionStackPending(ref self) = new List<NPCVisualDefinition_Outfit_BaseSO>();
            NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self) = new List<NPCVisualDefinition_Outfit_BaseSO>();
            self.m_visualOpStack = new List<NPCVisualData>();
            var custom = new NPCVisualData();
            NPCVisualData.__f_m_isCustomClothing(custom) = true;
            NPCComponent.__f_m_customClothing(ref self) = custom;
            if (self.m_npcDef.m_generateCustomOutfit) {
                var data = SingletonManager<Core.Assets.AssetManager>.Instance
                    .GetAssetWithName<Core.UI.Customisation.CustomisationDataSO>("CustomisationDataSO_Player", false);
                if (data != null) data.RollInitial(NPCComponent.__f_m_customClothing(ref self));
            }
            self.SortAnimStack();
            self.SortVisualStack();
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ForceRegeneration")]
        public static void Component_ForceRegeneration(ref NPCComponent self) {
            self.m_visualOpStack = new List<NPCVisualData>();
            self.SortVisualStack();
            self.SortAnimStack();
        }

        static int CompareVisualDefs(NPCVisualDefinition_Outfit_BaseSO x, NPCVisualDefinition_Outfit_BaseSO y) {
            if (x.SortingID == y.SortingID) return 0;
            return (int)x.SortingID > (int)y.SortingID ? 1 : -1;
        }

        static int CompareAnimDefs(NPCAnimationDefinitionSO x, NPCAnimationDefinitionSO y) {
            if (x.sortingID == y.sortingID) return 0;
            return (int)x.sortingID > (int)y.sortingID ? 1 : -1;
        }

        // approx: native caches both comparison delegates in the compiler-generated <>c class; here they are static
        // fields of this helper class.
        static readonly Comparison<NPCVisualDefinition_Outfit_BaseSO> s_compareVisualDefs = CompareVisualDefs;
        static readonly Comparison<NPCAnimationDefinitionSO> s_compareAnimDefs = CompareAnimDefs;

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SortVisualStack")]
        public static void Component_SortVisualStack(ref NPCComponent self) {
            self.m_visualDefinitionStack.Sort(s_compareVisualDefs);
            self.RebuildOpStack();
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SortAnimStack")]
        public static void Component_SortAnimStack(ref NPCComponent self) => self.m_animDefinitionStack.Sort(s_compareAnimDefs);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "RebuildOpStack")]
        public static void Component_RebuildOpStack(ref NPCComponent self) =>
            NPCDefinitionModule_RebuildOpStack(ref self.m_visualOpStack, self.m_visualDefinitionStack, NPCComponent.__f_m_customClothing(ref self));

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "AddVisualDefinitionToStack")]
        public static bool Component_AddVisualDefinitionToStack(ref NPCComponent self, NPCVisualDefinition_Outfit_BaseSO a_visDefIn) {
            if (self.m_visualDefinitionStack.Contains(a_visDefIn)) return false;
            self.m_visualDefinitionStack.Add(a_visDefIn);
            self.SortVisualStack();
            return true;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "RemoveVisualDefinitionFromStack")]
        public static bool Component_RemoveVisualDefinitionFromStack(ref NPCComponent self, NPCVisualDefinition_Outfit_BaseSO a_visDefIn) {
            if (!self.m_visualDefinitionStack.Remove(a_visDefIn)) return false;
            self.SortVisualStack();
            return true;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "AddAnimationDefinitionToStack")]
        public static bool Component_AddAnimationDefinitionToStack(ref NPCComponent self, NPCAnimationDefinitionSO a_animDefIn) {
            if (self.m_animDefinitionStack.Contains(a_animDefIn)) return false;
            self.m_animDefinitionStack.Add(a_animDefIn);
            self.SortAnimStack();
            return true;
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "RemoveAnimationDefinitionFromStack")]
        public static bool Component_RemoveAnimationDefinitionFromStack(ref NPCComponent self, NPCAnimationDefinitionSO a_animDefIn) =>
            self.m_animDefinitionStack.Remove(a_animDefIn);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SetCustomMaterial")]
        public static void Component_SetCustomMaterial(ref NPCComponent self, ItemTemplateMaterial a_item) =>
            NPCComponent.__f_m_customClothing(ref self).SetMaterialTemplate(a_item);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SetCustomClothing")]
        public static void Component_SetCustomClothing(ref NPCComponent self, ItemTemplateClothing a_clothingTemplate) {
            NPCComponent.__f_m_customClothing(ref self).SetClothingTemplate(a_clothingTemplate);
            self.RebuildOpStack();
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "GetCustomClothing")]
        public static ICustomisationItem Component_GetCustomClothing(ref NPCComponent self, BodyItemType a_bodyItemType) =>
            NPCComponent.__f_m_customClothing(ref self).GetCurrentCustomisedItem(a_bodyItemType);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ClearCustomClothing")]
        public static void Component_ClearCustomClothing(ref NPCComponent self, BodyItemType a_bodyItemType) {
            NPCComponent.__f_m_customClothing(ref self).ClearClothingTemplate(a_bodyItemType);
            self.RebuildOpStack();
        }

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "GetCustomMaterial")]
        public static ICustomisationItem Component_GetCustomMaterial(ref NPCComponent self, EBodyMaterialType a_bodyMaterialType) =>
            NPCComponent.__f_m_customClothing(ref self).GetCurrentCustomisedItem(a_bodyMaterialType);

        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "ClearMaterialTemplate")]
        public static void Component_ClearMaterialTemplate(ref NPCComponent self, EBodyMaterialType a_bodyItemType) =>
            NPCComponent.__f_m_customClothing(ref self).ClearMaterialTemplate(a_bodyItemType);

        // =====================================================================================
        // NPCDefSO (plain accessors; CreateActor / AddToTown / InitName / InitDialogue / InitStory are not restored)
        // =====================================================================================
        [Restores("Core.NPC.NPCDefSO", "get_RandomiseVisualSeed")]
        public static bool NPCDef_RandomiseVisualSeed(NPCDefSO self) => self.m_randomiseVisualSeed;
        [Restores("Core.NPC.NPCDefSO", "get_GenerateCustomOutfit")]
        public static bool NPCDef_GenerateCustomOutfit(NPCDefSO self) => self.m_generateCustomOutfit;
        [Restores("Core.NPC.NPCDefSO", "get_NPCVoiceOverride")]
        public static SoundData_NPCVoice NPCDef_NPCVoiceOverride(NPCDefSO self) => self.m_npcVoiceOverride;
        [Restores("Core.NPC.NPCDefSO", "get_NPCFootFallOverride")]
        public static SoundData_FootFallLibrary NPCDef_NPCFootFallOverride(NPCDefSO self) => self.m_npcFootFallOverride;
        [Restores("Core.NPC.NPCDefSO", "get_IsPriorityStageParticipant")]
        public static bool NPCDef_IsPriorityStageParticipant(NPCDefSO self) => self.m_isPriorityStageParticipant;
        [Restores("Core.NPC.NPCDefSO", "GetVisualStack")]
        public static NPCVisualDefinition_Outfit_BaseSO[] NPCDef_GetVisualStack(NPCDefSO self) => self.m_visualDefinitionStack;
        [Restores("Core.NPC.NPCDefSO", "GetAnimationStack")]
        public static NPCAnimationDefinitionSO[] NPCDef_GetAnimationStack(NPCDefSO self) => self.m_animDefinitionStack;
        [Restores("Core.NPC.NPCDefSO", "get_NeverLeaveTown")]
        public static bool NPCDef_NeverLeaveTown(NPCDefSO self) => self.m_neverLeaveTown;
        [Restores("Core.NPC.NPCDefSO", "get_NPCType")]
        public static NPCDefSO.ENPCType NPCDef_NPCType(NPCDefSO self) => self.m_npcType;

        [Restores("Core.NPC.NPCDefSO", "Init")]
        public static void NPCDef_Init(NPCDefSO self, int a_actorId, bool a_ignoreStory) {
            self.InitName(a_actorId);
            if (a_ignoreStory) return;
            self.InitDialogue(a_actorId);
            self.InitStory(a_actorId);
        }

        // =====================================================================================
        // ScriptableObjectPerSession / NPCDefLibrarySO
        // =====================================================================================
        [Restores("Core.Common.ScriptableObjectPerSession", "ValidateSession")]
        public static void PerSession_ValidateSession(ScriptableObjectPerSession self) {
            int session = SingletonManager<GameManager>.Instance.m_sessionInstanceID;
            if (session == self.m_localID) return;
            self.m_localID = session;
            self.OnNewSession();
        }

        [Restores("Core.NPC.NPCDefLibrarySO", ".ctor")]
        public static void NPCDefLibrary_Ctor(NPCDefLibrarySO self) => self.m_localID = int.MinValue;

        [Restores("Core.NPC.NPCDefLibrarySO", "get_Groups")]
        public static NPCDefLibrarySO.NPCDefGroup[] NPCDefLibrary_Groups(NPCDefLibrarySO self) => self.m_npcGroups;

        [Restores("Core.NPC.NPCDefLibrarySO", "OnNewSession")]
        public static void NPCDefLibrary_OnNewSession(NPCDefLibrarySO self) => self.BuildShuffleBag();

        [Restores("Core.NPC.NPCDefLibrarySO", "BuildShuffleBag")]
        public static void NPCDefLibrary_BuildShuffleBag(NPCDefLibrarySO self) {
            self.s_shuffleBag = new Rando.ShuffleBag<NPCDefSO>();
            var groups = self.m_npcGroups;
            for (int g = 0; g < groups.Length; g++) {
                var group = groups[g];
                var defs = group.m_npcDefs;
                for (int i = 0; i < defs.Length; i++) self.s_shuffleBag.AddEntry(defs[i], group.m_chance);
            }
        }

        [Restores("Core.NPC.NPCDefLibrarySO", "GetSeededDef")]
        public static NPCDefSO NPCDefLibrary_GetSeededDef(NPCDefLibrarySO self, int a_seedIn) {
            self.ValidateSession();
            return self.s_shuffleBag.GetRandom(Rando.SeededNextFloat(a_seedIn));
        }

        // =====================================================================================
        // ContentLibraries
        // =====================================================================================
        [Restores("Core.ContentLibrary.ContentLibraries", "GetLibraryNPCVisuals")]
        public static ContentLibrarySO_NPCVisuals ContentLibraries_GetLibraryNPCVisuals(ContentLibraries self, int a_seed) {
            var libraries = self.m_libraryNPCVisuals;
            if (libraries != null) return libraries[Rando.SeededNext(0, libraries.Length, a_seed)];
            return self.m_libraryNPCVisuals[0];
        }

        [Restores("Core.ContentLibrary.ContentLibraries", "get_LibraryFluxResources")]
        public static ContentLibrarySO_FluxResources ContentLibraries_LibraryFluxResources(ContentLibraries self) => self.m_libraryFluxResources;

        // =====================================================================================
        // NPCVisualDefinition_OutfitSO / NPCVisualDefinition_Outfit_BaseSO
        // =====================================================================================
        [Restores("Core.NPC.NPCVisualDefinition_OutfitSO", "get_SortingID")]
        public static NPCDefSorting Outfit_SortingID(NPCVisualDefinition_OutfitSO self) => self.sortingID;

        [Restores("Core.NPC.NPCVisualDefinition_OutfitSO", "get_GetVisualData")]
        public static NPCVisualData Outfit_GetVisualData(NPCVisualDefinition_OutfitSO self) => self.m_NPCvisualData;

        [Restores("Core.NPC.NPCVisualMetaData", "get_HasExtraBones")]
        public static bool MetaData_HasExtraBones(NPCVisualMetaData self) => self.m_hasExtraBones;

        // Every lookup walks the outfit layers from the top of the stack down and stops at the first layer that has
        // the asset; the library's default definition is the last resort.
        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisItemTemplate")]
        public static ItemTemplate OutfitBase_GetVisItemTemplate(BodyItemType a_bodyItemType, int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            ItemTemplate result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAssetType(a_bodyItemType, a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAssetType(a_bodyItemType, a_seed, out result) ? result : null;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_SkinColor")]
        public static Color OutfitBase_GetVisAsset_SkinColor(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            Color result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_SkinColor(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_SkinColor(a_seed, out result) ? result : Color.cyan;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_HairColor")]
        public static Color OutfitBase_GetVisAsset_HairColor(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            Color result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_HairColor(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_HairColor(a_seed, out result) ? result : Color.cyan;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_ScleraColor")]
        public static Color OutfitBase_GetVisAsset_ScleraColor(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            Color result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_ScleraColor(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_ScleraColor(a_seed, out result) ? result : Color.cyan;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_PupilColor")]
        public static Color OutfitBase_GetVisAsset_PupilColor(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            Color result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_PupilColor(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_PupilColor(a_seed, out result) ? result : Color.cyan;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_IrisColor")]
        public static Color OutfitBase_GetVisAsset_IrisColor(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            Color result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_IrisColor(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_IrisColor(a_seed, out result) ? result : Color.cyan;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_ClothingPalette")]
        public static ColourPalette OutfitBase_GetVisAsset_ClothingPalette(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            PaletteCollectionSO collection;
            if (a_primaryVisDefMembers != null) {
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--) {
                    var member = a_primaryVisDefMembers[i];
                    if (member.HasColourOverrides(out var custom)) return custom;
                    if (member.GetVisAsset_ClothingPalette(a_seed, out collection)) return collection.GetPalette(a_seed + 26);
                }
            }
            if (a_fallbackVisDef.GetVisAsset_ClothingPalette(a_seed, out collection)) return collection.GetPalette(a_seed + 26);
            return default;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_MouthMaterial")]
        public static ItemTemplateMaterial OutfitBase_GetVisAsset_MouthMaterial(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            ItemTemplateMaterial result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_MouthMaterial(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_MouthMaterial(a_seed, out result) ? result : null;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_EyeMaterial")]
        public static ItemTemplateMaterial OutfitBase_GetVisAsset_EyeMaterial(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            ItemTemplateMaterial result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_EyeMaterial(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_EyeMaterial(a_seed, out result) ? result : null;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_Voice")]
        public static SoundData_NPCVoice OutfitBase_GetVisAsset_Voice(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            SoundData_NPCVoice result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_Voice(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_Voice(a_seed, out result) ? result : null;
        }

        [Restores("Core.NPC.NPCVisualDefinition_Outfit_BaseSO", "GetVisAsset_FootFall")]
        public static SoundData_FootFallLibrary OutfitBase_GetVisAsset_FootFall(int a_seed, NPCVisualData a_fallbackVisDef, NPCVisualData[] a_primaryVisDefMembers) {
            SoundData_FootFallLibrary result;
            if (a_primaryVisDefMembers != null)
                for (int i = a_primaryVisDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryVisDefMembers[i].GetVisAsset_FootFall(a_seed, out result)) return result;
            return a_fallbackVisDef.GetVisAsset_FootFall(a_seed, out result) ? result : null;
        }

        // =====================================================================================
        // NPCVisualData
        // =====================================================================================
        [Restores("Core.NPC.NPCVisualData", ".ctor")]
        public static void VisualData_Ctor(NPCVisualData self, bool a_canOverride) => NPCVisualData.__f_m_isCustomClothing(self) = a_canOverride;

        [Restores("Core.NPC.NPCVisualData", "SetCustomClothing")]
        public static void VisualData_SetCustomClothing(NPCVisualData self, bool a_isCustomClothing) => NPCVisualData.__f_m_isCustomClothing(self) = a_isCustomClothing;

        [Restores("Core.NPC.NPCVisualData", "PickRandomAsset")]
        public static bool VisualData_PickRandomAsset<T>(NPCVisualData self, T[] a_ArrayRef, int a_randomSeed, out T a_result) {
            if (a_ArrayRef == null || a_ArrayRef.Length == 0) {
                a_result = default;
                return false;
            }
            a_result = a_ArrayRef[Rando.SeededNext(a_ArrayRef.Length, a_randomSeed)];
            return true;
        }

        // The per-slot seed offsets keep the slots independent of each other for one persistent seed.
        [Restores("Core.NPC.NPCVisualData", "GetVisAssetType")]
        public static bool VisualData_GetVisAssetType(NPCVisualData self, BodyItemType a_bodyItemType, int a_seed, out ItemTemplate a_result) {
            bool found;
            switch (a_bodyItemType) {
                case BodyItemType.HEAD: { found = self.PickRandomAsset(self.m_head, a_seed + 26, out var item); a_result = item; return found; }
                case BodyItemType.TORSO: { found = self.PickRandomAsset(self.m_torso, a_seed + 92, out var item); a_result = item; return found; }
                case BodyItemType.LEGS: { found = self.PickRandomAsset(self.m_legs, a_seed + 63, out var item); a_result = item; return found; }
                case BodyItemType.HAT: { found = self.PickRandomAsset(self.m_hat, a_seed + 18, out var item); a_result = item; return found; }
                case BodyItemType.HAIR: { found = self.PickRandomAsset(self.m_hair, a_seed + 7, out var item); a_result = item; return found; }
                case BodyItemType.FACIAL_ACCESSORY: { found = self.PickRandomAsset(self.m_faceAccessory, a_seed + 13, out var item); a_result = item; return found; }
                case BodyItemType.FACIAL_FEATURES: { found = self.PickRandomAsset(self.m_facialFeatures, a_seed, out var item); a_result = item; return found; }
                case BodyItemType.FACIAL_HAIR: { found = self.PickRandomAsset(self.m_facialHair, a_seed + 51, out var item); a_result = item; return found; }
                case BodyItemType.BACKPACK: { found = self.PickRandomAsset(self.m_backpack, a_seed + 127, out var item); a_result = item; return found; }
                default: a_result = null; return false;
            }
        }

        [Restores("Core.NPC.NPCVisualData", "TryGetCustomColour")]
        public static bool VisualData_TryGetCustomColour(NPCVisualData self, NPCVisualData.EColouredElement a_element, out Color a_colour, out Color a_UIColour) {
            a_colour = Color.white;
            a_UIColour = Color.white;
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return false;
            var colours = NPCVisualData.__f_m_customColours(self);
            if (colours == null || !colours.TryGetValue(a_element, out var reference)) return false;
            if (!reference.TryResolve(out var swatch)) return false;
            a_colour = swatch.Colour;
            a_UIColour = swatch.UIColour;
            return true;
        }

        [Restores("Core.NPC.NPCVisualData", "GetCustomColour")]
        public static ColourSwatchCollectionSO.Swatch VisualData_GetCustomColour(NPCVisualData self, int a_index) {
            var palette = NPCVisualData.__f_m_customPalette(self);
            if (palette != null && palette.TryGetValue(a_index, out var reference)) {
                reference.TryResolve(out var swatch);
                return swatch;
            }
            return default;
        }

        [Restores("Core.NPC.NPCVisualData", "GetCustomColour")]
        public static ColourSwatchCollectionSO.Swatch VisualData_GetCustomColour(NPCVisualData self, NPCVisualData.EColouredElement a_colouredElement) {
            var colours = NPCVisualData.__f_m_customColours(self);
            if (colours != null && colours.TryGetValue(a_colouredElement, out var reference)) {
                reference.TryResolve(out var swatch);
                return swatch;
            }
            return default;
        }

        [Restores("Core.NPC.NPCVisualData", "SetCustomColour")]
        public static void VisualData_SetCustomColour(NPCVisualData self, NPCVisualData.EColouredElement a_element, SwatchRef a_swatch) {
            ref var colours = ref NPCVisualData.__f_m_customColours(self);
            colours ??= new Dictionary<NPCVisualData.EColouredElement, SwatchRef>();
            colours[a_element] = a_swatch;
        }

        [Restores("Core.NPC.NPCVisualData", "ClearCustomColour")]
        public static void VisualData_ClearCustomColour(NPCVisualData self, NPCVisualData.EColouredElement a_element) {
            var colours = NPCVisualData.__f_m_customColours(self);
            if (colours != null) colours.Remove(a_element);
        }

        [Restores("Core.NPC.NPCVisualData", "SetCustomColour")]
        public static void VisualData_SetCustomColour(NPCVisualData self, SwatchRef a_swatch, int a_index) {
            ref var palette = ref NPCVisualData.__f_m_customPalette(self);
            palette ??= new Dictionary<int, SwatchRef>();
            palette[a_index] = a_swatch;
            self.RegenerateCustomPalette();
        }

        [Restores("Core.NPC.NPCVisualData", "ClearCustomColour")]
        public static void VisualData_ClearCustomColour(NPCVisualData self, int a_index) {
            var palette = NPCVisualData.__f_m_customPalette(self);
            if (palette == null) return;
            palette.Remove(a_index);
            self.RegenerateCustomPalette();
        }

        [Restores("Core.NPC.NPCVisualData", "ClonePalette")]
        public static void VisualData_ClonePalette(NPCVisualData self, ref Dictionary<int, SwatchRef> a_swatch) {
            a_swatch.Clear();
            var palette = NPCVisualData.__f_m_customPalette(self);
            if (palette == null) return;
            foreach (var pair in palette) a_swatch.Add(pair.Key, pair.Value);
        }

        [Restores("Core.NPC.NPCVisualData", "RegenerateCustomPalette")]
        public static void VisualData_RegenerateCustomPalette(NPCVisualData self) {
            var palette = NPCVisualData.__f_m_customPalette(self);
            ref var runtime = ref NPCVisualData.__f_m_runtimeCustomPalette(self);
            if (palette == null || palette.Count == 0) {
                runtime = default;
                return;
            }
            if (palette.TryGetValue(0, out var reference) && reference.TryResolve(out var swatch))
                ColourPalette.__f_m_colour1(ref runtime) = swatch.Colour;
            if (palette.TryGetValue(1, out reference) && reference.TryResolve(out swatch))
                ColourPalette.__f_m_colour2(ref runtime) = swatch.Colour;
            if (palette.TryGetValue(2, out reference) && reference.TryResolve(out swatch))
                ColourPalette.__f_m_colour3(ref runtime) = swatch.Colour;
        }

        [Restores("Core.NPC.NPCVisualData", "HasColourOverrides")]
        public static bool VisualData_HasColourOverrides(NPCVisualData self, out ColourPalette a_palette) {
            a_palette = NPCVisualData.__f_m_runtimeCustomPalette(self);
            return NPCVisualData.__f_m_isCustomClothing(self) && a_palette.IsValid;
        }

        [Restores("Core.NPC.NPCVisualData", "SetMaterialTemplate")]
        public static void VisualData_SetMaterialTemplate(NPCVisualData self, ItemTemplateMaterial a_materialTemplate) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return;
            switch (a_materialTemplate.BodyItemType) {
                case EBodyMaterialType.Eyes: self.m_eyeMaterial = new[] { a_materialTemplate }; break;
                case EBodyMaterialType.Mouth: self.m_mouthMaterial = new[] { a_materialTemplate }; break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.NPC.NPCVisualData", "ClearMaterialTemplate")]
        public static void VisualData_ClearMaterialTemplate(NPCVisualData self, EBodyMaterialType a_type) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return;
            switch (a_type) {
                case EBodyMaterialType.Eyes: self.m_eyeMaterial = Array.Empty<ItemTemplateMaterial>(); break;
                case EBodyMaterialType.Mouth: self.m_mouthMaterial = Array.Empty<ItemTemplateMaterial>(); break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.NPC.NPCVisualData", "GetCurrentCustomisedItem")]
        public static ICustomisationItem VisualData_GetCurrentCustomisedItem(NPCVisualData self, EBodyMaterialType a_materialType) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return null;
            ItemTemplateMaterial[] materials;
            switch (a_materialType) {
                case EBodyMaterialType.Eyes: materials = self.m_eyeMaterial; break;
                case EBodyMaterialType.Mouth: materials = self.m_mouthMaterial; break;
                default: throw new ArgumentOutOfRangeException("a_materialType", a_materialType, null);
            }
            return materials != null && materials.Length > 0 ? materials[0] : null;
        }

        [Restores("Core.NPC.NPCVisualData", "GetCurrentCustomisedItem")]
        public static ICustomisationItem VisualData_GetCurrentCustomisedItem(NPCVisualData self, BodyItemType a_bodyItemType) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return null;
            ItemTemplateClothing[] items;
            switch (a_bodyItemType) {
                case BodyItemType.HEAD: items = self.m_head; break;
                case BodyItemType.TORSO: items = self.m_torso; break;
                case BodyItemType.LEGS: items = self.m_legs; break;
                case BodyItemType.HAT: items = self.m_hat; break;
                case BodyItemType.HAIR: return self.m_hair != null && self.m_hair.Length > 0 ? self.m_hair[0] : null;
                case BodyItemType.FACIAL_ACCESSORY: items = self.m_faceAccessory; break;
                case BodyItemType.FACIAL_FEATURES: items = self.m_facialFeatures; break;
                case BodyItemType.FACIAL_HAIR: items = self.m_facialHair; break;
                case BodyItemType.BACKPACK: items = self.m_backpack; break;
                case BodyItemType.MOUTH:
                case BodyItemType.EYE:
                case BodyItemType.COUNT: return null;
                default: throw new ArgumentOutOfRangeException("a_bodyItemType", a_bodyItemType, null);
            }
            return items != null && items.Length > 0 ? items[0] : null;
        }

        [Restores("Core.NPC.NPCVisualData", "ClearClothingTemplate")]
        public static void VisualData_ClearClothingTemplate(NPCVisualData self, BodyItemType a_type) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return;
            switch (a_type) {
                case BodyItemType.HEAD: self.m_head = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.TORSO: self.m_torso = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.LEGS: self.m_legs = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.HAT: self.m_hat = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.HAIR: self.m_hair = Array.Empty<ItemTemplateHair>(); break;
                case BodyItemType.FACIAL_ACCESSORY: self.m_faceAccessory = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.FACIAL_FEATURES: self.m_facialFeatures = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.FACIAL_HAIR: self.m_facialHair = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.BACKPACK: self.m_backpack = Array.Empty<ItemTemplateClothing>(); break;
                case BodyItemType.MOUTH:
                case BodyItemType.EYE:
                case BodyItemType.COUNT: break;
                default: throw new ArgumentOutOfRangeException("a_type", a_type, null);
            }
        }

        [Restores("Core.NPC.NPCVisualData", "SetClothingTemplate")]
        public static void VisualData_SetClothingTemplate(NPCVisualData self, ItemTemplateClothing a_clothingTemplate) {
            if (!NPCVisualData.__f_m_isCustomClothing(self)) return;
            switch (a_clothingTemplate.m_bodyItemType) {
                case BodyItemType.HEAD: self.m_head = new[] { a_clothingTemplate }; break;
                case BodyItemType.TORSO: self.m_torso = new[] { a_clothingTemplate }; break;
                case BodyItemType.LEGS: self.m_legs = new[] { a_clothingTemplate }; break;
                case BodyItemType.HAT: self.m_hat = new[] { a_clothingTemplate }; break;
                case BodyItemType.HAIR: self.m_hair = new[] { a_clothingTemplate as ItemTemplateHair }; break;
                case BodyItemType.FACIAL_ACCESSORY: self.m_faceAccessory = new[] { a_clothingTemplate }; break;
                case BodyItemType.FACIAL_FEATURES: self.m_facialFeatures = new[] { a_clothingTemplate }; break;
                case BodyItemType.FACIAL_HAIR: self.m_facialHair = new[] { a_clothingTemplate }; break;
                case BodyItemType.BACKPACK: self.m_backpack = new[] { a_clothingTemplate }; break;
            }
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_SkinColor")]
        public static bool VisualData_GetVisAsset_SkinColor(NPCVisualData self, int a_seed, out Color a_result) {
            if (self.TryGetCustomColour(NPCVisualData.EColouredElement.Skin, out a_result, out _)) return true;
            return self.PickRandomAsset(self.m_skinColors, a_seed + 106, out a_result);
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_HairColor")]
        public static bool VisualData_GetVisAsset_HairColor(NPCVisualData self, int a_seed, out Color a_result) {
            if (self.TryGetCustomColour(NPCVisualData.EColouredElement.Hair, out a_result, out _)) return true;
            return self.PickRandomAsset(self.m_hairColors, a_seed + 113, out a_result);
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_ClothingPalette")]
        public static bool VisualData_GetVisAsset_ClothingPalette(NPCVisualData self, int a_seed, out PaletteCollectionSO a_result) =>
            self.PickRandomAsset(self.m_clothingPalettes, a_seed + 120, out a_result);

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_ScleraColor")]
        public static bool VisualData_GetVisAsset_ScleraColor(NPCVisualData self, int a_seed, out Color a_result) {
            if (self.TryGetCustomColour(NPCVisualData.EColouredElement.Eyes_Sclera, out a_result, out _)) return true;
            return self.PickRandomAsset(self.m_scleraColors, a_seed + 134, out a_result);
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_PupilColor")]
        public static bool VisualData_GetVisAsset_PupilColor(NPCVisualData self, int a_seed, out Color a_result) {
            if (self.TryGetCustomColour(NPCVisualData.EColouredElement.Eyes_Pupil, out a_result, out _)) return true;
            return self.PickRandomAsset(self.m_pupilColors, a_seed + 139, out a_result);
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_IrisColor")]
        public static bool VisualData_GetVisAsset_IrisColor(NPCVisualData self, int a_seed, out Color a_result) {
            if (self.TryGetCustomColour(NPCVisualData.EColouredElement.Eyes_Iris, out a_result, out _)) return true;
            return self.PickRandomAsset(self.m_irisColors, a_seed + 146, out a_result);
        }

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_MouthMaterial")]
        public static bool VisualData_GetVisAsset_MouthMaterial(NPCVisualData self, int a_seed, out ItemTemplateMaterial a_result) =>
            self.PickRandomAsset(self.m_mouthMaterial, a_seed + 151, out a_result);

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_EyeMaterial")]
        public static bool VisualData_GetVisAsset_EyeMaterial(NPCVisualData self, int a_seed, out ItemTemplateMaterial a_result) =>
            self.PickRandomAsset(self.m_eyeMaterial, a_seed + 163, out a_result);

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_Voice")]
        public static bool VisualData_GetVisAsset_Voice(NPCVisualData self, int a_seed, out SoundData_NPCVoice a_result) =>
            self.PickRandomAsset(self.m_voice, a_seed + 172, out a_result);

        [Restores("Core.NPC.NPCVisualData", "GetVisAsset_FootFall")]
        public static bool VisualData_GetVisAsset_FootFall(NPCVisualData self, int a_seed, out SoundData_FootFallLibrary a_result) =>
            self.PickRandomAsset(self.m_footfall, a_seed + 172, out a_result);

        // =====================================================================================
        // PaletteCollectionSO
        // =====================================================================================
        [Restores("PaletteCollectionSO", ".cctor")]
        public static void Palette_Cctor() {
            PaletteCollectionSO.s_triColor1 = Shader.PropertyToID("_TriColor1");
            PaletteCollectionSO.s_triColor2 = Shader.PropertyToID("_TriColor2");
            PaletteCollectionSO.s_triColor3 = Shader.PropertyToID("_TriColor3");
            PaletteCollectionSO.m_transitoryPalette = default;
        }

        [Restores("PaletteCollectionSO", "get_Palettes")]
        public static ColourPalette[] Palette_Palettes(PaletteCollectionSO self) => self.m_colourPalettes;

        [Restores("PaletteCollectionSO", "GetPalette")]
        public static ColourPalette Palette_GetPalette(PaletteCollectionSO self, int a_seed) {
            var palettes = self.m_colourPalettes;
            if (!self.m_randomiseMix) return palettes[Rando.SeededNext(palettes.Length, a_seed)];
            PaletteCollectionSO.m_transitoryPalette.FromRandom(palettes, a_seed, true);
            return PaletteCollectionSO.m_transitoryPalette;
        }

        [Restores("PaletteCollectionSO", "SetMaterialTriColor")]
        public static bool Palette_SetMaterialTriColor(ref Material a_material, ColourPalette a_palette) {
            if (a_material == null || !a_palette.IsValid) return false;
            a_material.SetColor(PaletteCollectionSO.s_triColor1, a_palette.Colour1);
            a_material.SetColor(PaletteCollectionSO.s_triColor2, a_palette.Colour2);
            a_material.SetColor(PaletteCollectionSO.s_triColor3, a_palette.Colour3);
            return true;
        }

        [Restores("PaletteCollectionSO", "SetMaterialTriColor")]
        public static void Palette_SetMaterialTriColor(Material[] a_mArray, ColourPalette a_palette) {
            if (a_mArray == null || !a_palette.IsValid) return;
            for (int i = 0; i < a_mArray.Length; i++) {
                var material = a_mArray[i];
                if (material == null) {
                    Log.Error("PaletteCollectionSO.SetMaterialTriColor: encountered destroyed/null Material in array — skipping. Caller is holding a stale reference.", null);
                    continue;
                }
                material.SetColor(PaletteCollectionSO.s_triColor1, a_palette.Colour1);
                material.SetColor(PaletteCollectionSO.s_triColor2, a_palette.Colour2);
                material.SetColor(PaletteCollectionSO.s_triColor3, a_palette.Colour3);
            }
        }

        // =====================================================================================
        // GenericPooling (GameObject pool keyed by source prefab)
        // =====================================================================================
        static ref Dictionary<GameObject, HashSet<GenericPooling.PoolObject>> Pool => ref GenericPooling.__f_pool();

        [Restores("Core.Sim.Systems.GenericPooling", ".cctor")]
        public static void Pooling_Cctor() {
            GenericPooling.__f_pool() = new Dictionary<GameObject, HashSet<GenericPooling.PoolObject>>();
            GenericPooling.__f_particleBurnDownList() = new List<GenericPooling.PoolObject_Particles>();
            GenericPooling.__f_softAttachTracking() = new List<GenericPooling.PoolObject>();
        }

        [Restores("Core.Sim.Systems.GenericPooling", "ReturnToPool")]
        public static void Pooling_ReturnToPool(GenericPooling.PoolObject poolObject) => Pool[poolObject.keyID].Add(poolObject);

        [Restores("Core.Sim.Systems.GenericPooling", "IsInPool")]
        public static bool Pooling_IsInPool(GenericPooling.PoolObject poolObject) => Pool[poolObject.keyID].Contains(poolObject);

        [Restores("Core.Sim.Systems.GenericPooling", "Pop")]
        public static GenericPooling.PoolObject Pooling_Pop(HashSet<GenericPooling.PoolObject> a_poolObjects) {
            GenericPooling.PoolObject first = null;
            foreach (var poolObject in a_poolObjects) { first = poolObject; break; }
            a_poolObjects.Remove(first);
            return first;
        }

        [Restores("Core.Sim.Systems.GenericPooling", "AddGameObjectToPool")]
        public static void Pooling_AddGameObjectToPool(GameObject prefab, int num) {
            if (!Pool.TryGetValue(prefab, out var set)) {
                set = new HashSet<GenericPooling.PoolObject>();
                Pool[prefab] = set;
            }
            for (int i = 0; i < num; i++) {
                var poolObject = new GenericPooling.PoolObject_GameObject(prefab);
                GenericPooling.__f_totalMemberCount()++;
                set.Add(poolObject);
            }
        }

        [Restores("Core.Sim.Systems.GenericPooling", "GetGameObjectFromPool")]
        public static GenericPooling.PoolObject Pooling_GetGameObjectFromPool(GameObject prefab, int a_expandPoolIfEmpty) {
            if (Pool.TryGetValue(prefab, out var set) && set.Count > 0) {
                var poolObject = GenericPooling.Pop(set);
                if (poolObject.GO != null) {
                    poolObject.ActivatePoolObject();
                    return poolObject;
                }
                return GenericPooling.GetGameObjectFromPool(prefab, a_expandPoolIfEmpty);
            }
            GenericPooling.AddGameObjectToPool(prefab, a_expandPoolIfEmpty);
            return GenericPooling.GetGameObjectFromPool(prefab, 1);
        }

        // approx: native PoolObject_GameObject(prefab) only chains to PoolObject(prefab, true). The base constructor is not
        // restored on its own: placeholder constructors of the other pool object kinds chain to it with default
        // arguments, so the base work is done here with the real arguments.
        [Restores("Core.Sim.Systems.GenericPooling/PoolObject_GameObject", ".ctor")]
        public static void PoolObjectGameObject_Ctor(GenericPooling.PoolObject_GameObject self, GameObject prefab) {
            self.keyID = prefab;
            self.GO = UnityEngine.Object.Instantiate(prefab);
            self.GO.SetActive(false);
        }

        [Restores("Core.Sim.Systems.GenericPooling/PoolObject", "ActivatePoolObject")]
        public static void PoolObject_ActivatePoolObject(GenericPooling.PoolObject self) => self.GO.SetActive(true);

        [Restores("Core.Sim.Systems.GenericPooling/PoolObject", "ReturnToPool")]
        public static void PoolObject_ReturnToPool(GenericPooling.PoolObject self, bool bImmediate) {
            self.GO.SetActive(false);
            self.softAttachTarget = null;
            GenericPooling.__f_softAttachTracking().Remove(self);
            GenericPooling.ReturnToPool(self);
        }
    }
}
