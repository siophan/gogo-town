using System;
using System.Collections.Generic;
using Core;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules.Types;
using Core.Colours;
using Core.Common;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Actors.Modules;
using Core.Utils;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using Data = Core.Actors.Components.CustomisationComponent.Data;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using Mapping = VisualSpiceBind.SpiceBindMapping;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States {
    // VisualSpiceBind (per-actor seeded "spice" on a visual: optional decorations, random rotations, material float /
    // colour params and tri-colour palettes on pooled material instances), translated from native code.
    // The data it reads (CustomisationComponent, ColourPalette) lives in RestoredSpiceBinds2.cs. The smaller bind
    // components used on town props (FluxBind, ForageBind) follow at the end.
    public static class RestoredSpiceBinds {
        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // =====================================================================================
        // construction / simple accessors
        // =====================================================================================
        [Restores("VisualSpiceBind", ".ctor")]
        public static void Ctor(VisualSpiceBind self) {
            self.seedOffset = -1;
            self.m_customisationBind = -1;
        }

        [Restores("VisualSpiceBind", ".cctor")]
        public static void Cctor() {
            VisualSpiceBind.s_materialCache = new Dictionary<Material, List<Material>>();
            VisualSpiceBind.s_maxMaterialCacheCount = 250;
        }

        [Restores("VisualSpiceBind", "get_SpiceMaterialParams")]
        public static VisualSpiceBind.MaterialParams[] get_SpiceMaterialParams(VisualSpiceBind self) => self.m_spiceMaterialParams;

        [Restores("VisualSpiceBind", "get_DoGhostSetup")]
        public static bool get_DoGhostSetup(VisualSpiceBind self) => true;

        // Swaps two transforms' world poses (each takes the other's cached pose).
        [Restores("VisualSpiceBind", "ShuffleTransform")]
        public static void ShuffleTransform(VisualSpiceBind self, Transform a_ATransform, Vector3 a_APos, Quaternion a_ARot,
                Transform a_BTransform, Vector3 a_BPos, Quaternion a_BRot) {
            a_ATransform.SetPositionAndRotation(a_BPos, a_BRot);
            a_BTransform.SetPositionAndRotation(a_APos, a_ARot);
        }

        // =====================================================================================
        // bind lifecycle
        // =====================================================================================
        [Restores("VisualSpiceBind", "OnGhostSetupInternal")]
        public static void OnGhostSetupInternal(VisualSpiceBind self) {
            self.TryBindCustomisation();
            self.EvaluateMaterialParams(self.MaterialSeed);
        }

        [Restores("VisualSpiceBind", "OnSetBindsInternal")]
        public static void OnSetBindsInternal(VisualSpiceBind self, bool a_isFreshlyCreated) {
            self.TryBindCustomisation();
            self.ShowDecorationElements(self.SpiceSeed);
            self.RandomiseRotations(self.SpiceSeed);
            self.EvaluateMaterialParams(self.MaterialSeed);
        }

        [Restores("VisualSpiceBind", "OnClearBindsInternal")]
        public static void OnClearBindsInternal(VisualSpiceBind self) {
            self.ReturnCachedMaterials();
            self.ResetRotations();
            self.ResetDecorations();
            self.RemoveCustomisationListener();
            self.m_customisationBind = -1;
            self.m_bespokeData.Override = false;
        }

        [Restores("VisualSpiceBind", "GhostSetupOffInternal")]
        public static void GhostSetupOffInternal(VisualSpiceBind self) => self.m_bespokeData.Override = false;

        static bool HasPaletteCollection(VisualSpiceBind self) {
            var all = self.m_spiceMaterialParams;
            if (all == null) return false;
            for (int i = 0; i < all.Length; i++) {
                var triCol = all[i].m_triColParam;
                if (triCol != null && triCol.m_paletteCollection != null) return true;
            }
            return false;
        }

        [Restores("VisualSpiceBind", "SupportsCustomisation")]
        public static bool SupportsCustomisation(VisualSpiceBind self) => HasPaletteCollection(self);

        [Restores("VisualSpiceBind", "NeedsCustomisationEvents")]
        public static bool NeedsCustomisationEvents(VisualSpiceBind self) =>
            HasPaletteCollection(self) || self.m_spiceBindMapping != Mapping.NONE;

        // Finds the actor whose CustomisationComponent drives this bind (the root actor when the module says so, or when
        // the bound actor has no component), listens to it when the bind has something customisable, and derives seeds.
        [Restores("VisualSpiceBind", "TryBindCustomisation")]
        public static void TryBindCustomisation(VisualSpiceBind self) {
            self.RemoveCustomisationListener();
            if (!CustomisationComponent.TryGetComponent(self.m_actorId, out var component)) {
                self.m_customisationBind = self.m_actorId;
            } else {
                self.m_customisationBind = component.ActorId;
                if (self.NeedsCustomisationEvents()) {
                    Events.AddEventListener<CustomisationComponent>(self.m_customisationBind, new EventDelegate(self.EVENT_OnCustomisationChanged));
                    self.m_customisationListenerAdded = true;
                }
            }
            self.RefreshData();
        }

        [Restores("VisualSpiceBind", "RemoveCustomisationListener")]
        public static void RemoveCustomisationListener(VisualSpiceBind self) {
            if (!self.m_customisationListenerAdded) return;
            Events.RemoveEventListener<CustomisationComponent>(self.m_customisationBind, new EventDelegate(self.EVENT_OnCustomisationChanged));
            self.m_customisationListenerAdded = false;
        }

        [Restores("VisualSpiceBind", "RefreshData")]
        public static void RefreshData(VisualSpiceBind self) {
            self.MaterialSeed = CustomisationComponent.GetColour(self.m_customisationBind) + self.seedOffset;
            self.SpiceSeed = CustomisationComponent.GetColour(self.m_customisationBind) + self.seedOffset;
        }

        [Restores("VisualSpiceBind", "EVENT_OnCustomisationChanged")]
        public static void EVENT_OnCustomisationChanged(VisualSpiceBind self, int a_actorId) {
            self.RefreshData();
            self.ForceRefresh();
        }

        [Restores("VisualSpiceBind", "ForceRefresh")]
        public static void ForceRefresh(VisualSpiceBind self) {
            self.ResetRotations();
            self.ResetDecorations();
            if (!self.m_isGhostCreate) {
                self.ShowDecorationElements(self.SpiceSeed);
                self.RandomiseRotations(self.SpiceSeed);
            }
            self.EvaluateMaterialParams(self.MaterialSeed);
        }

        // =====================================================================================
        // decorations / rotations
        // =====================================================================================
        [Restores("VisualSpiceBind", "ShowDecorationElements")]
        public static void ShowDecorationElements(VisualSpiceBind self, int a_baseSeed) {
            var all = self.m_spiceDecorations;
            for (int i = 0; i < all.Length; i++) {
                var decoration = all[i];
                float roll = Rando.SeededNextFloat(a_baseSeed + 97);
                if (decoration.m_showChance < roll) continue;
                int count = Rando.SeededNext(decoration.m_showNumMinMax.x, decoration.m_showNumMinMax.y, a_baseSeed + 168);
                int[] picks = Rando.SeededRandomUniqueIndices(a_baseSeed + 215, count, decoration.m_decorations.Length);
                switch (decoration.m_distributionType) {
                    case VisualSpiceBind.OptionalDecoration.DistributionType.DONT_MOVE:
                        for (int j = 0; j < picks.Length; j++) decoration.m_decorations[picks[j]].SetActive(true);
                        break;
                    case VisualSpiceBind.OptionalDecoration.DistributionType.SHUFFLE_TRANSFORMS: {
                        int[] swaps = Rando.SeededRandomUniqueIndices(a_baseSeed + 267, count, decoration.m_decorations.Length);
                        for (int j = 0; j < picks.Length; j++) {
                            var go = decoration.m_decorations[picks[j]];
                            go.SetActive(true);
                            var a = go.transform;
                            var b = decoration.m_decorations[swaps[j]].transform;
                            SwapPose(self, a, b);
                        }
                        break;
                    }
                    case VisualSpiceBind.OptionalDecoration.DistributionType.USE_OVERRIDE_TRANSFORMS_LIST: {
                        int[] swaps = Rando.SeededRandomUniqueIndices(a_baseSeed + 267, count, decoration.m_overrideTransforms.Length);
                        for (int j = 0; j < picks.Length; j++) {
                            var go = decoration.m_decorations[picks[j]];
                            go.SetActive(true);
                            if (j >= swaps.Length) continue;
                            var a = go.transform;
                            var b = decoration.m_overrideTransforms[swaps[j]];
                            SwapPose(self, a, b);
                        }
                        break;
                    }
                }
            }
        }

        static void SwapPose(VisualSpiceBind self, Transform a, Transform b) {
            Vector3 aPos = a.position;
            Quaternion aRot = a.rotation;
            Vector3 bPos = b.position;
            Quaternion bRot = b.rotation;
            self.ShuffleTransform(a, aPos, aRot, b, bPos, bRot);
        }

        [Restores("VisualSpiceBind", "RandomiseRotations")]
        public static void RandomiseRotations(VisualSpiceBind self, int a_baseSeed) {
            var all = self.m_spiceRotations;
            for (int i = 0; i < all.Length; i++) all[i].m_cachedResetRotation = all[i].m_targetTransform.localRotation;
            for (int i = 0; i < all.Length; i++) {
                var rotation = all[i];
                Vector3 min = rotation.m_randomRotationMin, max = rotation.m_randomRotationMax;
                float x = Rando.SeededNextFloat(min.x, max.x, a_baseSeed + 312 + i);
                float y = Rando.SeededNextFloat(min.y, max.y, a_baseSeed + 435 + i);
                float z = Rando.SeededNextFloat(min.z, max.z, a_baseSeed + 642 + i);
                var target = rotation.m_targetTransform;
                target.localRotation = target.localRotation * Quaternion.Euler(x, y, z);
            }
        }

        [Restores("VisualSpiceBind", "ResetDecorations")]
        public static void ResetDecorations(VisualSpiceBind self) {
            var all = self.m_spiceDecorations;
            for (int i = 0; i < all.Length; i++) {
                var decorations = all[i].m_decorations;
                for (int j = 0; j < decorations.Length; j++) decorations[j].SetActive(false);
            }
        }

        [Restores("VisualSpiceBind", "ResetRotations")]
        public static void ResetRotations(VisualSpiceBind self) {
            var all = self.m_spiceRotations;
            for (int i = 0; i < all.Length; i++) all[i].m_targetTransform.localRotation = all[i].m_cachedResetRotation;
        }

        // =====================================================================================
        // pooled material instances (shared per archetype material across all spice binds)
        // =====================================================================================
        [Restores("VisualSpiceBind", "PreloadMaterials")]
        public static void PreloadMaterials(Dictionary<Material, int> a_levelMaterialCounts) {
            var cache = VisualSpiceBind.s_materialCache;
            foreach (var list in cache.Values)
                foreach (var material in list)
                    if (material != null) Object.Destroy(material);
            cache.Clear();
            foreach (var pair in a_levelMaterialCounts) {
                int count = Math.Min(VisualSpiceBind.s_maxMaterialCacheCount, pair.Value);
                if (count <= 0) continue;
                var list = new List<Material>(count);
                for (int i = 0; i < count; i++) list.Add(new Material(pair.Key));
                cache[pair.Key] = list;
            }
        }

        [Restores("VisualSpiceBind", "ReturnCachedMaterials")]
        public static void ReturnCachedMaterials(VisualSpiceBind self) {
            if (self.m_materialInstances == null) return;
            for (int i = 0; i < self.m_materialInstances.Length; i++) {
                if (self.m_materialInstances[i] == null) continue;
                VisualSpiceBind.s_materialCache.CreateAndAdd(self.m_materialInstancesArchetypes[i], self.m_materialInstances[i]);
            }
            self.m_materialInstances = null;
        }

        [Restores("VisualSpiceBind", "GetCachedMaterial")]
        public static Material GetCachedMaterial(VisualSpiceBind self, Material a_materialArchetype) {
            var cache = VisualSpiceBind.s_materialCache;
            bool found = cache.TryGetValue(a_materialArchetype, out var list);
            if (!found || list == null || list.Count == 0) {
                if (list == null) {
                    list = new List<Material>();
                    cache[a_materialArchetype] = list;
                }
                list.Add(new Material(a_materialArchetype));
            }
            var material = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            return material;
        }

        // Makes sure every material target has a pooled instance; returns true when the instances were (re)built, in which
        // case the caller assigns them to the renderers.
        [Restores("VisualSpiceBind", "EnsureMaterials")]
        public static bool EnsureMaterials(VisualSpiceBind self) {
            if (self.m_spiceMaterialParams.Length == 0) return false;

            var wallpaper = CustomisationComponent.GetWallpaper(self.m_customisationBind, self.m_spiceBindMapping);
            Material wallpaperMaterial = wallpaper != null ? wallpaper.m_material : null;
            bool wallpaperChanged = wallpaperMaterial != self.m_lastWallpaperMaterial;

            if (self.m_materialInstances != null && self.m_materialInstances.Length != 0) {
                if (!wallpaperChanged) {
                    bool destroyed = false;
                    for (int i = 0; i < self.m_materialInstances.Length; i++) {
                        if (self.m_materialInstances[i] != null) continue;
                        Core.Debugging.Log.Error(string.Format(
                            "VisualSpiceBind.EnsureMaterials: cached material instance [{0}] was destroyed externally @ {1} — forcing rebuild. Investigate pooled-material lifetime in IconStudio/consumers.",
                            i, self.gameObject.name), null);
                        destroyed = true;
                        break;
                    }
                    if (!destroyed) return false;
                } else {
                    self.m_lastWallpaperMaterial = wallpaperMaterial;
                }
            } else if (wallpaperChanged) {
                self.m_lastWallpaperMaterial = wallpaperMaterial;
            }

            var all = self.m_spiceMaterialParams;
            int total = 0;
            for (int i = 0; i < all.Length; i++) total += all[i].m_materialTargets.Length;
            self.ReturnCachedMaterials();
            self.m_materialInstances = new Material[total];
            if (self.m_materialInstancesArchetypes == null) self.m_materialInstancesArchetypes = new Material[total];

            int index = 0;
            for (int i = 0; i < all.Length; i++) {
                var targets = all[i].m_materialTargets;
                for (int j = 0; j < targets.Length; j++) {
                    var target = targets[j];
                    Material archetype;
                    if (self.m_lastWallpaperMaterial != null) {
                        archetype = self.m_lastWallpaperMaterial;
                    } else {
                        archetype = self.m_materialInstancesArchetypes[index];
                        if (archetype == null) archetype = target.m_targetRenderer.sharedMaterials[target.m_materialIndex];
                    }
                    var instance = self.GetCachedMaterial(archetype);
                    self.m_materialInstancesArchetypes[index] = archetype;
                    self.m_materialInstances[index] = instance;
                    index++;
                }
            }
            return true;
        }

        // =====================================================================================
        // material params
        // =====================================================================================
        [Restores("VisualSpiceBind", "ForceEvaluateMaterialParams")]
        public static void ForceEvaluateMaterialParams(VisualSpiceBind self) => self.EvaluateMaterialParams(self.MaterialSeed);

        [Restores("VisualSpiceBind", "ExecuteMarketingDummy")]
        public static void ExecuteMarketingDummy(VisualSpiceBind self) => self.EvaluateMaterialParams(self.seedOffset);

        // The float / colour part shared by EvaluateMaterialParams and ForcePalette: collects this param block's pooled
        // instances and applies the seeded float and colour params to them.
        static Material[] ApplySeededParams(VisualSpiceBind self, VisualSpiceBind.MaterialParams a_params, int a_baseSeed, int a_index, ref int a_instanceIndex) {
            var materials = new Material[a_params.m_materialTargets.Length];
            for (int j = 0; j < a_params.m_materialTargets.Length; j++) materials[j] = self.m_materialInstances[a_instanceIndex++];

            var floats = a_params.m_floatParams;
            for (int f = 0; f < floats.Length; f++) {
                var param = floats[f];
                float value = Rando.SeededNextFloat(param.m_floatRange.x, param.m_floatRange.y, a_baseSeed + a_index * 62 + 97 + f);
                for (int m = 0; m < materials.Length; m++) materials[m].SetFloat(Shader.PropertyToID(param.m_paramName), value);
            }

            var colours = a_params.m_colorParams;
            for (int c = 0; c < colours.Length; c++) {
                var param = colours[c];
                float t = Rando.SeededNextFloat(a_baseSeed + a_index * 37 + 61 + c);
                Color colour = Color.LerpUnclamped(param.m_colorA, param.m_colorB, t);
                self.SetMatsColor(materials, ref param.m_paramName, ref colour);
            }
            return materials;
        }

        static void AssignToRenderers(VisualSpiceBind.MaterialParams a_params, Material[] a_materials) {
            var targets = a_params.m_materialTargets;
            for (int j = 0; j < targets.Length; j++) {
                var target = targets[j];
                var shared = target.m_targetRenderer.sharedMaterials;
                shared[target.m_materialIndex] = a_materials[j];
                target.m_targetRenderer.sharedMaterials = shared;
            }
        }

        [Restores("VisualSpiceBind", "EvaluateMaterialParams")]
        public static void EvaluateMaterialParams(VisualSpiceBind self, int a_baseSeed) {
            bool rebuilt = self.EnsureMaterials();
            int instanceIndex = 0;
            for (int i = 0; i < self.m_spiceMaterialParams.Length; i++) {
                var materialParams = self.m_spiceMaterialParams[i];
                var materials = ApplySeededParams(self, materialParams, a_baseSeed, i, ref instanceIndex);
                self.EvaluatePalette(materialParams, a_baseSeed, i, materials);
                if (rebuilt) AssignToRenderers(materialParams, materials);
            }
        }

        [Restores("VisualSpiceBind", "ForcePalette")]
        public static void ForcePalette(VisualSpiceBind self, Mapping a_targetMapping, ColourPalette a_activePalette) {
            if (self.m_spiceBindMapping != a_targetMapping) return;
            bool rebuilt = self.EnsureMaterials();
            int baseSeed = self.MaterialSeed;
            int instanceIndex = 0;
            for (int i = 0; i < self.m_spiceMaterialParams.Length; i++) {
                var materialParams = self.m_spiceMaterialParams[i];
                var materials = ApplySeededParams(self, materialParams, baseSeed, i, ref instanceIndex);
                PaletteCollectionSO.SetMaterialTriColor(materials, a_activePalette);
                if (rebuilt) AssignToRenderers(materialParams, materials);
            }
            self.m_OnPaletteChange?.Invoke(a_activePalette);
        }

        // Palette priority: bespoke override (icon studio / previews), the bound actor's customisation, then a seeded pick
        // from the param block's palette collection.
        [Restores("VisualSpiceBind", "EvaluatePalette")]
        public static void EvaluatePalette(VisualSpiceBind self, VisualSpiceBind.MaterialParams a_mp, int a_baseSeed, int a_index, Material[] a_materialRefs) {
            ColourPalette palette = self.m_bespokeData.Override
                ? OverrideValue<Data>.__f_m_value(ref self.m_bespokeData).Palette
                : CustomisationComponent.GetColourPalette(self.m_customisationBind, self.m_spiceBindMapping);
            if (palette.Equals(ColourPalette.EMPTY)) {
                var collection = a_mp.m_triColParam.m_paletteCollection;
                if (collection != null) palette = collection.GetPalette(a_baseSeed + (a_index * 9 + 17) * 2);
            }
            if (palette.Equals(ColourPalette.EMPTY)) return;
            PaletteCollectionSO.SetMaterialTriColor(a_materialRefs, palette);
            self.m_OnPaletteChange?.Invoke(palette);
        }

        [Restores("VisualSpiceBind", "SetMatsFloat")]
        public static void SetMatsFloat(VisualSpiceBind self, Material[] a_mArray, ref string a_param, ref float value) {
            for (int i = 0; i < a_mArray.Length; i++) a_mArray[i].SetFloat(Shader.PropertyToID(a_param), value);
        }

        [Restores("VisualSpiceBind", "SetMatsColor")]
        public static void SetMatsColor(VisualSpiceBind self, Material[] a_mArray, ref string a_param, ref Color value) {
            for (int i = 0; i < a_mArray.Length; i++) a_mArray[i].SetColor(Shader.PropertyToID(a_param), value);
        }

        // =====================================================================================
        // bespoke data (visuals that are not bound to a live actor: icons, previews, construction ghosts)
        // =====================================================================================
        static void SetBespoke(VisualSpiceBind self, ColourPalette a_palette, WallpaperSO a_wallpaper) {
            OverrideValue<Data> bespoke = default;
            OverrideValue<Data>.__f_m_value(ref bespoke) = new Data { Palette = a_palette, Wallpaper = a_wallpaper };
            bespoke.Override = true;
            self.m_bespokeData = bespoke;
        }

        [Restores("VisualSpiceBind", "ForceSetFromDefaults")]
        public static void ForceSetFromDefaults(VisualSpiceBind self, CustomisationModule a_module, bool a_allowRandomise) {
            SetBespoke(self, a_module.DefaultPalette.GetOrElse(ColourPalette.EMPTY), a_module.DefaultWallpaper);
            int seed = self.seedOffset;
            if (a_allowRandomise) seed += Rando.globalEditor.NextInt();
            self.EvaluateMaterialParams(seed);
        }

        [Restores("VisualSpiceBind", "ForceSet")]
        public static void ForceSet(VisualSpiceBind self, ref CustomisationComponent a_component) {
            bool hasPalette = a_component.TryGetPalette(out ColourPalette palette, self.m_spiceBindMapping);
            bool hasWallpaper = a_component.TryGetWallpaper(out WallpaperSO wallpaper, self.m_spiceBindMapping);
            ColourPalette fallback = !ReferenceEquals(a_component.Source, null)
                ? a_component.Source.DefaultPalette.GetOrElse(ColourPalette.EMPTY)
                : CustomisationComponent.GetColourPalette(a_component.ActorId, self.m_spiceBindMapping);
            if (!hasPalette || palette.Equals(ColourPalette.EMPTY)) palette = fallback;
            SetBespoke(self, palette, hasWallpaper ? wallpaper : null);

            self.m_actorId = a_component.ActorId;
            self.MaterialSeed = CustomisationComponent.GetColour(a_component.ActorId) + self.seedOffset;
            self.SpiceSeed = CustomisationComponent.GetColour(a_component.ActorId) + self.seedOffset;
            self.EvaluateMaterialParams(self.MaterialSeed);
        }

        [Restores("VisualSpiceBind", "ForceSet")]
        public static void ForceSet(VisualSpiceBind self, CustomisationModule a_module, Dictionary<Mapping, Data> a_data) {
            ColourPalette palette;
            if (a_data.TryGetValue(self.m_spiceBindMapping, out Data data) && data.Palette.IsValid) palette = data.Palette;
            else palette = a_module.DefaultPalette.GetOrElse(ColourPalette.EMPTY);
            SetBespoke(self, palette, data.Wallpaper);
            self.EvaluateMaterialParams(self.seedOffset);
        }

        [Restores("VisualSpiceBind", "ExecuteIconStudioPreMod")]
        public static void ExecuteIconStudioPreMod(VisualSpiceBind self, IconStudio a_iconStudioRef, Object a_source, bool a_allowRandomise) {
            self.m_bespokeData = default;
            if (a_source is ActorType type && type.HasModule<CustomisationModule>(out var module))
                SetBespoke(self, module.DefaultPalette.GetOrElse(ColourPalette.EMPTY), null);
            int seed = self.seedOffset;
            if (a_allowRandomise) seed += Rando.globalEditor.NextInt();
            self.EvaluateMaterialParams(seed);
        }

        // =====================================================================================
        // FluxBind (marks the transform the flux squash/stretch effect scales)
        // =====================================================================================
        [Restores("Core.Visuals.Types.Components.FluxBind", "get_TargetTransform")]
        public static Transform Flux_TargetTransform(FluxBind self) => self.m_fluxTransformRef;

        [Restores("Core.Visuals.Types.Components.FluxBind", "OnSetBindsInternal")]
        public static void Flux_OnSetBindsInternal(FluxBind self, bool a_isFreshlyCreated) {
            if (self.m_fluxTransformRef == null)
                Core.Debugging.Log.Error("ERROR: m_fluxTransformRef is null on " + self.gameObject.name, self.transform);
        }

        [Restores("Core.Visuals.Types.Components.FluxBind", "OnClearBindsInternal")]
        public static void Flux_OnClearBindsInternal(FluxBind self) => self.m_fluxTransformRef.localScale = Vector3.one;

        // =====================================================================================
        // ForageBind (shows / hides objects from the bound actor's forage state)
        // =====================================================================================
        [Restores("Core.Visuals.Types.Components.ForageBind", ".ctor")]
        public static void Forage_Ctor(ForageBind self) {
            self.m_showHiddenOnFalse = true;
            self.m_eventId = -1;
        }

        [Restores("Core.Visuals.Types.Components.ForageBind", "OnSetBindsInternal")]
        public static void Forage_OnSetBindsInternal(ForageBind self, bool a_isFreshlyCreated) {
            self.m_IsActive = true;
            self.SetVisibility(true);
            self.m_eventId = self.AddListener<ForageModule.Component>(new EventDelegate(self.EVENT_OnForageUpdated));
            self.OnForageUpdated(self.m_actorId, true);
        }

        [Restores("Core.Visuals.Types.Components.ForageBind", "OnClearBindsInternal")]
        public static void Forage_OnClearBindsInternal(ForageBind self) {
            self.RemoveListener<ForageModule.Component>(self.m_eventId, new EventDelegate(self.EVENT_OnForageUpdated));
            self.m_eventId = -1;
        }

        [Restores("Core.Visuals.Types.Components.ForageBind", "GetOperatorState")]
        public static bool Forage_GetOperatorState(ForageBind self, float a_progress) {
            switch (self.m_progressOperator) {
                case ForageBind.ProgressOperator.LessThan: return self.m_progressThreshold > a_progress;
                case ForageBind.ProgressOperator.GreaterOrEqual: return a_progress >= self.m_progressThreshold;
                default: return false;
            }
        }

        [Restores("Core.Visuals.Types.Components.ForageBind", "EVENT_OnForageUpdated")]
        public static void Forage_EVENT_OnForageUpdated(ForageBind self, int a_actorId) => self.OnForageUpdated(a_actorId, false);

        [Restores("Core.Visuals.Types.Components.ForageBind", "OnForageUpdated")]
        public static void Forage_OnForageUpdated(ForageBind self, int a_actorId, bool a_force) {
            if (!ForageModule.Component.Components.TryGet(a_actorId, out var forage)) return;
            bool state;
            switch (self.m_state) {
                case ForageBind.State.CanForage:
                    state = forage.Count < forage.Total || forage.Total == 0;
                    break;
                case ForageBind.State.CanNotForage:
                    state = forage.Count >= forage.Total && forage.Total != 0;
                    break;
                case ForageBind.State.CurrentForageProgress:
                    state = self.GetOperatorState(forage.CurrentForageTime / forage.CollectTime);
                    break;
                case ForageBind.State.TotalForageProgress:
                    state = self.GetOperatorState((forage.CollectTime * forage.Count + forage.CurrentForageTime) / (forage.CollectTime * forage.Total));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (state == self.m_IsActive && !a_force) return;
            self.m_IsActive = state;
            self.SetVisibility(state);
            self.InformActions(state, a_force);
        }

        [Restores("Core.Visuals.Types.Components.ForageBind", "SetVisibility")]
        public static void Forage_SetVisibility(ForageBind self, bool a_visible) {
            if (self.m_show != null) self.m_show.SetActive(a_visible);
            if (self.m_hide != null) self.m_hide.SetActive(self.m_showHiddenOnFalse && !a_visible);
        }

        // =====================================================================================
        // small visual components next to the binds
        // =====================================================================================
        // Where world-space UI attaches on a visual: an explicit target on the visual itself, else the first marker in
        // its children, else the visual's own transform.
        [Restores("Core.Visuals.Types.Components.ActorVisualUIAttachPosition", "GetAttachPosition")]
        public static Transform UIAttach_GetAttachPosition(ActorVisual a_visual) {
            if (a_visual.gameObject.TryGetComponent<ActorVisualUIAttachPosition>(out var own)
                && own.m_mode == ActorVisualUIAttachPosition.EMode.Targeted) return own.m_target;
            var marker = a_visual.GetComponentInChildren<ActorVisualUIAttachPosition>();
            return marker != null ? marker.transform : a_visual.transform;
        }

        [Restores("Core.Visuals.Components.Rotate", "Update")]
        public static void Rotate_Update(Core.Visuals.Components.Rotate self) {
            var target = self.transform;
            Vector3 eulers = self.m_axis * self.m_speed * SingletonManager<Core.Managers.Common.TimeManager>.Instance.AppTime_LastDelta;
            target.Rotate(eulers, Space.Self);
        }
    }
}
