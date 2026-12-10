using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Core.Assets;
using Core.Common;
using Core.Debugging;
using Core.Localization;
using Core.Localization.Data;
using Core.Localization.Libraries;
using Core.Options;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.Localization {
    // LocalizationManager language loading (init, preload, LoadLanguage overloads, text/font initialisation),
    // translated from the native code (Recovery/isil-annotated/Loc/LocalizationManager.txt and the
    // <>c__DisplayClass42_0.<LoadLanguage>b__0 / <DoPreloadInternal>d__26 disassembly).
    // Replaces Codex's BootServices.Localization preload adapter, which built CurrentCulture from the language
    // code (CultureInfo("zhCN") throws, so a saved Chinese language stopped the boot at the splash screen).
    // Native sets CurrentCulture once from the current thread and never from the language.
    public static class RestoredLocalizationLoading {
        const string T = "Core.Localization.LocalizationManager";

        [Restores(T, "InitInternal")]
        public static void InitInternal(LocalizationManager self) {
            self.__base_InitInternal();
            GameOptions.AddEventListener(EOptionsKeys.language, self.HandleOnLanguageChanged);
            LocalizationManager.CurrentCulture = Thread.CurrentThread.CurrentCulture;
            self.m_library = new RuntimeLibrary();
        }

        [Restores(T, "DoPreloadInternal")]
        public static IEnumerator DoPreloadInternal(LocalizationManager self) {
            self.PopulateActiveLanguages();
            foreach (var source in AssetManager.Instance.GetAssetsOfType<StringLibrarySource>())
                self.m_library.InitialiseKeys(source);
            self.LoadLanguage();
            while (self.m_currentLanguage == null)
                yield return null;
        }

        [Restores(T, "OnGameExitInternal")]
        public static void OnGameExitInternal(LocalizationManager self) => self.m_globalVariables.Clear();

        [Restores(T, "HandleOnLanguageChanged")]
        public static void HandleOnLanguageChanged(LocalizationManager self, EOptionsKeys a_obj) => self.LoadLanguage();

        [Restores(T, "OnLanguageLoaded")]
        public static void OnLanguageLoaded(LocalizationManager self, LocalizedDataItem loadedLanguage) => self.m_currentLanguage = loadedLanguage;

        // Saved language index; out of range or -1 picks the system language (index 0 if it is not active) and saves it.
        [Restores(T, "LoadLanguage")]
        public static void LoadLanguage(LocalizationManager self) {
            int index = GameOptions.Options.GetOption(EOptionsKeys.language, -1);
            if (self.m_activeLanguages == null) self.PopulateActiveLanguages();
            if (index >= self.m_activeLanguages.Count || index == -1) {
                var system = Application.systemLanguage;
                var languages = new List<SystemLanguage>();
                self.GetActiveSystemLanguages(ref languages);
                index = languages.IndexOf(system);
                if (index < 0) index = 0;
                GameOptions.Options.SetOption(EOptionsKeys.language, index);
            }
            Action<LocalizedDataItem> onComplete = self.OnLanguageLoaded;
            if (index < 0) return;
            if (self.m_activeLanguages == null) self.PopulateActiveLanguages();
            if (index < self.m_activeLanguages.Count)
                self.LoadLanguage(self.m_activeLanguages[index], onComplete);
        }

        [Restores(T, "LoadLanguage")]
        public static void LoadLanguage(LocalizationManager self, int a_code, Action<LocalizedDataItem> a_onComplete) {
            if (a_code < 0) return;
            if (self.m_activeLanguages == null) self.PopulateActiveLanguages();
            if (a_code < self.m_activeLanguages.Count)
                self.LoadLanguage(self.m_activeLanguages[a_code], a_onComplete);
        }

        [Restores(T, "LoadLanguage")]
        public static void LoadLanguage(LocalizationManager self, string a_code, Action<LocalizedDataItem> a_onComplete) {
            var definition = self.m_locData.GetLanguage(a_code);
            if (definition != null) self.LoadLanguage(definition, a_onComplete);
            else Log.Error("Unable to find language with code " + a_code, null);
        }

        // Native: skip when the code is already active; clear the current language, hold GameOptions.Waiting, start
        // Addressables LoadAssetAsync on a_def.Data, remember the code and finish in the Completed callback (b__0).
        // approx: the export has no Addressables catalog, so the asset loads synchronously through ExportedAssets and
        // the completion runs immediately; Addressables.Release of the handle has no equivalent.
        [Restores(T, "LoadLanguage")]
        public static void LoadLanguage(LocalizationManager self, LocalizedData.LanguageDef a_def, Action<LocalizedDataItem> a_onComplete) {
            if (a_def.Code == self.m_activeLanguageCode) return;
            self.m_currentLanguage = null;
            if (!self.m_gameOptionWaitRef.IsValid) self.m_gameOptionWaitRef = StateHandler.HandleId.Create();
            GameOptions.Waiting.Set(self.m_gameOptionWaitRef, true);
            var item = ExportedAssets.Load<LocalizedDataItem>(a_def.Data);
            self.m_activeLanguageCode = a_def.Code;
            // <>c__DisplayClass42_0.<LoadLanguage>b__0
            self.InitialiseText(item);
            self.InitialiseFonts(item);
            a_onComplete?.Invoke(item);
            self.OnLanguageChanged?.Invoke();
            if (!self.m_gameOptionWaitRef.IsValid) self.m_gameOptionWaitRef = StateHandler.HandleId.Create();
            GameOptions.Waiting.Set(self.m_gameOptionWaitRef, false);
        }

        [Restores(T, "InitialiseText")]
        public static void InitialiseText(LocalizationManager self, LocalizedDataItem a_item) {
            var library = (IStringLibrary)a_item.StringLibrary;
            RuntimeLibrary.__f_m_text(self.m_library).Clear();
            library.AddToRuntimeLibrary(self.m_library);
        }

        [Restores(T, "LoadRuntimeLibrary")]
        public static void LoadRuntimeLibrary(LocalizationManager self, IStringLibrary a_library) {
            RuntimeLibrary.__f_m_text(self.m_library).Clear();
            a_library.AddToRuntimeLibrary(self.m_library);
        }

        // Native: nothing to do when the language's font is already active; otherwise drop the old font's dynamic
        // data, empty TMP_Settings' global fallback list, clear the default font and TMP materials, then make the
        // language font the only global fallback.
        static TMP_FontAsset runtimeLanguageFont;
        static TMP_FontAsset runtimeLanguageSource;

        [Restores(T, "InitialiseFonts")]
        public static void InitialiseFonts(LocalizationManager self, LocalizedDataItem a_item) {
            var authored = a_item.FontAsset;
            if (self.m_activeFontAsset == authored ||
                (runtimeLanguageFont && self.m_activeFontAsset == runtimeLanguageFont && runtimeLanguageSource == authored))
                return;

            var previous = self.m_activeFontAsset;
            if (previous && previous != runtimeLanguageFont)
                previous.ClearFontAssetData(true);
            self.m_activeFontAsset = null;
            TMP_Settings.fallbackFontAssets.Clear();
            self.m_defaultFontAsset.ClearFontAssetData(true);
            TMP_MaterialManager.ClearMaterials();
            if (runtimeLanguageFont)
                UnityEngine.Object.Destroy(runtimeLanguageFont);
            runtimeLanguageSource = null;
            runtimeLanguageFont = null;

            if (!authored) return;
            var selected = authored;
            if (HasPlaceholderAtlas(authored)) {
                var fresh = TMP_FontAsset.CreateFontAsset(authored.sourceFontFile,
                    Mathf.RoundToInt(authored.faceInfo.pointSize), authored.atlasPadding,
                    authored.atlasRenderMode, authored.atlasWidth, authored.atlasHeight,
                    AtlasPopulationMode.Dynamic, authored.isMultiAtlasTexturesEnabled);
                if (fresh) {
                    fresh.name = authored.name + " (runtime)";
                    fresh.hideFlags = HideFlags.DontSave;
                    fresh.normalStyle = authored.normalStyle;
                    fresh.normalSpacingOffset = authored.normalSpacingOffset;
                    fresh.boldStyle = authored.boldStyle;
                    fresh.boldSpacing = authored.boldSpacing;
                    fresh.italicStyle = authored.italicStyle;
                    fresh.tabSize = authored.tabSize;
                    if (authored.fontWeightTable != null && fresh.fontWeightTable != null)
                        Array.Copy(authored.fontWeightTable, fresh.fontWeightTable,
                            Math.Min(authored.fontWeightTable.Length, fresh.fontWeightTable.Length));
                    if (authored.fallbackFontAssetTable != null)
                        fresh.fallbackFontAssetTable = new List<TMP_FontAsset>(authored.fallbackFontAssetTable);
                    if (authored.material) {
                        var mat = fresh.material;
                        mat.shader = authored.material.shader;
                        mat.CopyPropertiesFromMaterial(authored.material);
                        mat.mainTexture = fresh.atlasTexture;
                    }
                    runtimeLanguageSource = authored;
                    runtimeLanguageFont = selected = fresh;
                }
            }
            self.m_activeFontAsset = selected;
            TMP_Settings.fallbackFontAssets.Add(selected);
        }

        static bool HasPlaceholderAtlas(TMP_FontAsset font) {
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic || !font.sourceFontFile || font.creationSettings.faceIndex != 0)
                return false;
            var pages = font.atlasTextures;
            if (pages == null || pages.Length == 0 || !pages[0] || pages[0].width != 1 || pages[0].height != 1)
                return false;
            // An unused dynamic face also starts at 1x1. Repair only a page referenced by real ink.
            foreach (var glyph in font.glyphTable)
                if (glyph.atlasIndex == 0 && glyph.glyphRect.width > 0 && glyph.glyphRect.height > 0)
                    return true;
            return false;
        }

        [Restores(T, "CompleteLanguageSwitch")]
        public static void CompleteLanguageSwitch(LocalizationManager self, LocalizedDataItem a_item, Action<LocalizedDataItem> a_onComplete) {
            a_onComplete?.Invoke(a_item);
            self.OnLanguageChanged?.Invoke();
        }

        [Restores(T, "GetDefaultLanguage")]
        public static int GetDefaultLanguage(LocalizationManager self) {
            var system = Application.systemLanguage;
            var languages = new List<SystemLanguage>();
            self.GetActiveSystemLanguages(ref languages);
            int index = languages.IndexOf(system);
            return index < 0 ? 0 : index;
        }
    }
}
