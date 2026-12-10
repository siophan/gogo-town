using System;
using System.Collections.Generic;
using System.IO;
using Core.Cinematics;
using Core.Cinematics.Events;
using Core.Data;
using Core.Phone;
using Core.SaveSize;
using Core.Transitions.Subways;
using Core.ContentLibrary;
using Core.Nesting;
using Core.Actors;
using Core.Unlockables;
using Core.Guide;
using Core.GameEvents;
using Core.Story;
using Core.Serialization;
using Core.Common;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par6, area "math" (part A): Core.Utils.BaseExtensions float helpers and other small real methods.
    // Translated from the native disassembly (objdis) / Ghidra pseudocode.
    public static class P6MathA {
        // ---------------- Core.Utils.BaseExtensions ----------------

        // position, localScale.x and the injected setters read from objdis; only newScale.x is used for the ratio.
        [Restores("Core.Utils.BaseExtensions", "ScaleAround")]
        public static void BaseExtensions_ScaleAround(Transform x, Vector3 pivot, Vector3 newScale) {
            Vector3 a = x.position;
            Vector3 c = a - pivot;
            float rs = newScale.x / x.localScale.x;
            Vector3 fp = pivot + c * rs;
            x.localScale = newScale;
            x.position = fp;
        }

        // Constant 0x184807D6C = 0.0009765625 (1/1024); the inlined rounding is Mathf.Round (Math.Round on a double).
        [Restores("Core.Utils.BaseExtensions", "ToFormatSize")]
        public static string BaseExtensions_ToFormatSize(float a_bytes) {
            int i = 0;
            while (Mathf.Round(a_bytes * 0.0009765625f) >= 1f) {
                a_bytes *= 0.0009765625f;
                i++;
            }
            return string.Format("{0:n1}{1}", a_bytes, BaseExtensions.__f_suffixes()[i]);
        }

        // Ghidra + ISIL: Bounds.SetMinMax and Vector3.Max/Min are inlined natively.
        [Restores("Core.Utils.BaseExtensions", "GatherAccurateVisualBoundsMeshRendererOnly")]
        public static bool BaseExtensions_GatherAccurateVisualBoundsMeshRendererOnly(GameObject a_rootGO, bool a_includeInactive, out Bounds a_bounds) {
            MeshFilter meshFilter = null;
            Bounds bounds = default;
            bool found = false;
            MeshRenderer[] renderers = a_rootGO.GetComponentsInChildren<MeshRenderer>(a_includeInactive);
            a_bounds = default;
            for (int i = 0; i < renderers.Length; i++) {
                if (!renderers[i].TryGetComponent<MeshFilter>(out meshFilter)) continue;
                Vector3[] verts = meshFilter.sharedMesh.vertices;
                Vector3 first = meshFilter.transform.TransformPoint(verts[0]);
                Vector3 min = first;
                Vector3 max = first;
                for (int j = 1; j < verts.Length; j++) {
                    Vector3 p = meshFilter.transform.TransformPoint(verts[j]);
                    max = Vector3.Max(max, p);
                    min = Vector3.Min(min, p);
                }
                bounds.SetMinMax(min, max);
                if (found) {
                    a_bounds.Encapsulate(bounds);
                } else {
                    a_bounds = bounds;
                    found = true;
                }
            }
            SkinnedMeshRenderer[] skinned = a_rootGO.GetComponentsInChildren<SkinnedMeshRenderer>(a_includeInactive);
            if (skinned.Length != 0) {
                Mesh mesh = new Mesh();
                for (int i = 0; i < skinned.Length; i++) {
                    skinned[i].BakeMesh(mesh);
                    Vector3[] verts = mesh.vertices;
                    Vector3 first = skinned[i].transform.TransformPoint(verts[0]);
                    Vector3 min = first;
                    Vector3 max = first;
                    for (int j = 1; j < verts.Length; j++) {
                        Vector3 p = skinned[i].transform.TransformPoint(verts[j]);
                        max = Vector3.Max(max, p);
                        min = Vector3.Min(min, p);
                    }
                    bounds.SetMinMax(min, max);
                    if (found) {
                        a_bounds.Encapsulate(bounds);
                    } else {
                        a_bounds = bounds;
                        found = true;
                    }
                }
            }
            if (!found) a_bounds = default;
            return found;
        }
        // ---------------- Core.Localization.LocalizationVariables ----------------

        // Native switch on the name is a string hash switch (FNV-1a) + string equality; GetTownName and
        // GetDiscoveredName are inlined natively and written out here.
        [Restores("Core.Localization.LocalizationVariables", "ProcessFormula")]
        public static string LocalizationVariables_ProcessFormula(LocalizationVariables self, string a_formula, ELocalPlayerId a_playerId) {
            int open = a_formula.IndexOf('(');
            int close = a_formula.IndexOf(')');
            string name = a_formula.Substring(1, a_formula.Length - 1);
            UID uid = UID.Invalid;
            ScriptableObjectWithGUID obj = null;
            if (open != -1 && close != -1) {
                name = a_formula.Substring(1, open - 1);
                string parameters = a_formula.Substring(open + 1, close - open - 1);
                if (!self.TryGetUID(parameters, out uid, out obj)) return string.Empty;
            }
            switch (name) {
                case "TownName":
                    if (SingletonManager<RuntimeManager>.Instance)
                        return SingletonManager<RuntimeManager>.Instance.TownName;
                    return "Go-Go Town";
                case "Fitouts":
                    return self.GetFitouts(obj, a_playerId);
                case "Emote":
                    return self.GetCurrentEmote(a_playerId);
                case "ArchetypeDesireList":
                    return self.GetArchetypeDesireList(obj);
                case "PlacedProps":
                    return self.GetPlacedQuantity(uid);
                case "InventoryQuantity":
                    return self.GetInventoryQuantity(uid);
                case "ArchetypeTraitList":
                    return self.GetArchetypeTraitList(obj);
                case "DisplayName":
                    return self.GetDisplayName(uid, a_playerId, false);
                case "ResidentCount":
                    return LocalizationUtils.FormatNumber(NPCUtils.GetCurrentTownieCount());
                case "DisplayKeyName":
                    return self.GetDisplayName(uid, a_playerId, true);
                case "DiscoveredName":
                    if (!obj) return "";
                    if (obj is IDiscoverable discoverable && !IDiscoverable.IsDiscovered(discoverable)) return "???";
                    return self.GetDisplayName(obj.GUID, a_playerId, false);
            }
            return string.Empty;
        }
        // ---------------- Core.Utils.FileUtils ----------------

        [Restores("Core.Utils.FileUtils", "WriteFile")]
        public static void FileUtils_WriteFile(string a_filename, string a_contents) {
            DateTime now = DateTime.Now;
            File.WriteAllText(Path.Combine(new string[] { a_filename }) + string.Format("_{0}.txt", now.ToFileTimeUtc()), a_contents);
        }

        // ---------------- Natively empty / constant methods ----------------

        // Native: the base CinematicEventBase`2+_Instance.OnEventComplete call is inlined and empty.
        [Restores("Core.Cinematics.Events.CE_PlayFX/Instance", "OnEventComplete")]
        public static void CE_PlayFX_Instance_OnEventComplete(CE_PlayFX.Instance self) { }

        [Restores("Core.Cinematics.CinematicEventBase`2/_Instance", "OnEventComplete")]
        public static void CinematicEventBase_Instance_OnEventComplete<TSource, TInstance>(CinematicEventBase<TSource, TInstance>._Instance self)
            where TSource : CinematicEventBase<TSource, TInstance>, ICinematicEventSource
            where TInstance : CinematicEventBase<TSource, TInstance>._Instance, new() { }

        [Restores("Core.Data.GlobalVars", "CheckIfDirty")]
        public static bool GlobalVars_CheckIfDirty(GlobalVars self) { return false; }

        [Restores("Core.Data.GlobalVars", "OnGameExit")]
        public static void GlobalVars_OnGameExit(GlobalVars self) { }

        [Restores("Core.Data.GlobalVars", "OnCreate")]
        public static void GlobalVars_OnCreate(GlobalVars self) { }

        // Native body is a bare return (no base call).
        [Restores("Core.Data.GlobalVars", "OnBeforeSerializeInternal")]
        public static void GlobalVars_OnBeforeSerializeInternal(GlobalVars self, bool a_isNewOrDupe) { }

        [Restores("Core.Cinematics.ICinematicSource", "ReadNetworkData")]
        public static ICinematicData ICinematicSource_ReadNetworkData(ICinematicSource self, SerializerNetworkRead a_reader) { return null; }

        [Restores("Core.Cinematics.ICinematicSource", "WriteNetworkData")]
        public static void ICinematicSource_WriteNetworkData(ICinematicSource self, ICinematicData a_data, SerializerNetworkWrite a_writer) { }

        [Restores("Core.Phone.PhoneAppDef", "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool PhoneAppDef_get_ShowInCollections(PhoneAppDef self) { return false; }

        [Restores("Core.Phone.PhoneAppDef", "Core.GameData.Data.IDiscoverable.OnDiscovered")]
        public static void PhoneAppDef_OnDiscovered(PhoneAppDef self, int a_discoveredBy) { }

        [Restores("Core.Cinematics.CinematicSequenceSO/Instance", "OnDisposeInternal")]
        public static void CinematicSequenceSO_Instance_OnDisposeInternal(CinematicSequenceSO.Instance self) { }

        [Restores("Core.Cinematics.CinematicSequenceSO/Instance", "OnCreatedInternal")]
        public static void CinematicSequenceSO_Instance_OnCreatedInternal(CinematicSequenceSO.Instance self) { }

        [Restores("Core.SaveSize.SaveSizeTracker/Handle", "Dispose")]
        public static void SaveSizeTracker_Handle_Dispose(SaveSizeTracker.Handle self) { }

        [Restores("Core.SaveSize.SaveSizeTracker/Handle", "Close")]
        public static void SaveSizeTracker_Handle_Close(SaveSizeTracker.Handle self) { }

        [Restores("Core.Transitions.Subways.SubwayManager", "OnSubwayConnected")]
        public static void SubwayManager_OnSubwayConnected(int a_actorId) { }

        [Restores("Core.Transitions.Subways.SubwayManager", "OnGameExitInternal")]
        public static void SubwayManager_OnGameExitInternal(SubwayManager self) { }

        [Restores("Core.Cinematics.CinematicEvent", "OnEventComplete")]
        public static void CinematicEvent_OnEventComplete(CinematicEvent self) { }

        [Restores("Core.ContentLibrary.ContentLibraries", "OnGameExitInternal")]
        public static void ContentLibraries_OnGameExitInternal(ContentLibraries self) { }

        [Restores("Core.Cinematics.ICinematicEvent", "OnEventComplete")]
        public static void ICinematicEvent_OnEventComplete(ICinematicEvent self) { }

        [Restores("Core.Nesting.INestedElementGroup", "GetActiveInstanceIds")]
        public static void INestedElementGroup_GetActiveInstanceIds(INestedElementGroup self, ref List<UID> a_out) { }

        [Restores("Core.Cinematics.LevelChangeSequence/Info", "Log")]
        public static void LevelChangeSequence_Info_Log(ref LevelChangeSequence.Info self, string a_text) { }

        // Native body is a bare return (no base call).
        [Restores("Core.Transitions.Subways.SubwayModule", "InitInternal")]
        public static void SubwayModule_InitInternal(SubwayModule self, Actor a_actor) { }

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "SetDefaultValues")]
        public static void UnlockTreeSO_Data_SetDefaultValues(UnlockTreeSO.Data self) { }

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "SetDefaultValues")]
        public static void UnlockTreeSO_Instance_SetDefaultValues(UnlockTreeSO.Instance self) { }

        [Restores("Core.Guide.GuideCollection/Instance", "SetDefaultValues")]
        public static void GuideCollection_Instance_SetDefaultValues(GuideCollection.Instance self) { }

        [Restores("Core.GameEvents.GameEventManager", "Log")]
        public static void GameEventManager_Log(GameEventManager self, string a_eventName, IGameEvent a_event) { }

        [Restores("Core.Story.StoryElementBase", "GUI_DrawStateInternal")]
        public static void StoryElementBase_GUI_DrawStateInternal(StoryElementBase self, Rect a_rect, StoryExecutor a_executor, StoryExecutor.EState a_eState) { }

        [Restores("Core.Story.StoryElementBase", "GUI_DrawOptions")]
        public static void StoryElementBase_GUI_DrawOptions(StoryElementBase self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent, ref bool a_isDirty) { }

        [Restores("Core.Utils.UID", ".cctor")]
        public static void UID_Cctor() { }
        [Restores("Core.Localization.LocalizedString", ".cctor")]
        public static void LocalizedString_Cctor() { }

        [Restores("Core.Colours.ColourPalette", ".cctor")]
        public static void ColourPalette_Cctor() { }

        [Restores("Core.Tools.Extensions.BinaryWriterExtensions", ".cctor")]
        public static void BinaryWriterExtensions_Cctor() { }
    }
}
