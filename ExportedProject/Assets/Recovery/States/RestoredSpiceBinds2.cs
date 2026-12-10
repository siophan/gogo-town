using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules.Types;
using Core.Colours;
using Core.Common;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using Data = Core.Actors.Components.CustomisationComponent.Data;
using Mapping = VisualSpiceBind.SpiceBindMapping;

namespace GGT.Recovery.States {
    // The data VisualSpiceBind reads: CustomisationComponent (per-actor palette / wallpaper per spice mapping, plus the
    // legacy colour seed) and ColourPalette, with the small leaf utilities they call. Translated from native code.
    public static class RestoredSpiceBinds2 {
        // =====================================================================================
        // ColourPalette (three Color32; alpha is ignored by every comparison). EMPTY is all zero: native .cctor is empty.
        // =====================================================================================
        [Restores("Core.Colours.ColourPalette", "get_Colour1")]
        public static Color Palette_Colour1(ref ColourPalette self) => ColourPalette.__f_m_colour1(ref self);
        [Restores("Core.Colours.ColourPalette", "get_Colour2")]
        public static Color Palette_Colour2(ref ColourPalette self) => ColourPalette.__f_m_colour2(ref self);
        [Restores("Core.Colours.ColourPalette", "get_Colour3")]
        public static Color Palette_Colour3(ref ColourPalette self) => ColourPalette.__f_m_colour3(ref self);
        [Restores("Core.Colours.ColourPalette", "get_RawColour1")]
        public static Color32 Palette_RawColour1(ref ColourPalette self) => ColourPalette.__f_m_colour1(ref self);
        [Restores("Core.Colours.ColourPalette", "get_RawColour2")]
        public static Color32 Palette_RawColour2(ref ColourPalette self) => ColourPalette.__f_m_colour2(ref self);
        [Restores("Core.Colours.ColourPalette", "get_RawColour3")]
        public static Color32 Palette_RawColour3(ref ColourPalette self) => ColourPalette.__f_m_colour3(ref self);

        [Restores("Core.Colours.ColourPalette", "get_IsValid")]
        public static bool Palette_IsValid(ref ColourPalette self) => !self.Equals(ColourPalette.EMPTY);

        [Restores("Core.Colours.ColourPalette", "Serialize")]
        public static void Palette_Serialize(ref ColourPalette self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Colours.ColourPalette", "SerializeChild")]
        public static void Palette_SerializeChild(ref ColourPalette self, Serializer a_serializer) {
            a_serializer.AddColor32(43, ref ColourPalette.__f_m_colour1(ref self), default);
            a_serializer.AddColor32(43, ref ColourPalette.__f_m_colour2(ref self), default);
            a_serializer.AddColor32(43, ref ColourPalette.__f_m_colour3(ref self), default);
        }

        [Restores("Core.Colours.ColourPalette", "ToString")]
        public static string Palette_ToString(ref ColourPalette self) =>
            string.Format("1:{0}, 2:{1}, 3:{2}", ColourPalette.__f_m_colour1(ref self), ColourPalette.__f_m_colour2(ref self), ColourPalette.__f_m_colour3(ref self));

        [Restores("Core.Colours.ColourPalette", ".ctor")]
        public static void Palette_Ctor(ref ColourPalette self, Color a_col1, Color a_col2, Color a_col3) {
            ColourPalette.__f_m_colour1(ref self) = a_col1;
            ColourPalette.__f_m_colour2(ref self) = a_col2;
            ColourPalette.__f_m_colour3(ref self) = a_col3;
        }

        [Restores("Core.Colours.ColourPalette", ".ctor")]
        public static void Palette_Ctor(ref ColourPalette self, Color32 a_col1, Color32 a_col2, Color32 a_col3) {
            ColourPalette.__f_m_colour1(ref self) = a_col1;
            ColourPalette.__f_m_colour2(ref self) = a_col2;
            ColourPalette.__f_m_colour3(ref self) = a_col3;
        }

        [Restores("Core.Colours.ColourPalette", ".ctor")]
        public static void Palette_Ctor(ref ColourPalette self, ColourPalette a_palette) => self = a_palette;

        [Restores("Core.Colours.ColourPalette", "Set")]
        public static void Palette_Set(ref ColourPalette self, ColourPalette a_palette) => self = a_palette;

        [Restores("Core.Colours.ColourPalette", "Clear")]
        public static void Palette_Clear(ref ColourPalette self) => self = default;

        // a_index is 1-based; anything else is ignored.
        [Restores("Core.Colours.ColourPalette", "SetIndex")]
        public static void Palette_SetIndex(ref ColourPalette self, int a_index, Color a_colour) {
            switch (a_index) {
                case 1: ColourPalette.__f_m_colour1(ref self) = a_colour; break;
                case 2: ColourPalette.__f_m_colour2(ref self) = a_colour; break;
                case 3: ColourPalette.__f_m_colour3(ref self) = a_colour; break;
            }
        }

        [Restores("Core.Colours.ColourPalette", "FromRandom")]
        public static void Palette_FromRandom(ref ColourPalette self, ColourPalette[] a_palettes, int a_seed, bool a_randomizeMix) {
            if (!a_randomizeMix) {
                self = a_palettes[Rando.SeededNext(a_palettes.Length, a_seed)];
                return;
            }
            ColourPalette.__f_m_colour1(ref self) = ColourPalette.__f_m_colour1(ref a_palettes[Rando.SeededNext(a_palettes.Length, a_seed)]);
            ColourPalette.__f_m_colour2(ref self) = ColourPalette.__f_m_colour2(ref a_palettes[Rando.SeededNext(a_palettes.Length, a_seed + 134)]);
            ColourPalette.__f_m_colour3(ref self) = ColourPalette.__f_m_colour3(ref a_palettes[Rando.SeededNext(a_palettes.Length, a_seed + 267)]);
        }

        static bool SameRgb(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

        [Restores("Core.Colours.ColourPalette", "Equals")]
        public static bool Palette_Equals(ref ColourPalette self, ColourPalette a_colour) =>
            SameRgb(ColourPalette.__f_m_colour1(ref self), ColourPalette.__f_m_colour1(ref a_colour))
            && SameRgb(ColourPalette.__f_m_colour2(ref self), ColourPalette.__f_m_colour2(ref a_colour))
            && SameRgb(ColourPalette.__f_m_colour3(ref self), ColourPalette.__f_m_colour3(ref a_colour));

        [Restores("Core.Colours.ColourPalette", "Equals")]
        public static bool Palette_Equals(ref ColourPalette self, object a_obj) => a_obj is ColourPalette other && self.Equals(other);

        [Restores("Core.Colours.ColourPalette", "GetHashCode")]
        public static int Palette_GetHashCode(ref ColourPalette self) =>
            HashCode.Combine(ColourPalette.__f_m_colour1(ref self), ColourPalette.__f_m_colour2(ref self), ColourPalette.__f_m_colour3(ref self));

        [Restores("Core.Colours.ColourPalette", "Equals")]
        public static bool Palette_Equals(Color32 a_colour1, Color32 a_colour2) => SameRgb(a_colour1, a_colour2);

        [Restores("Core.Colours.ColourPalette", "op_Equality")]
        public static bool Palette_OpEquality(ColourPalette a_palette, ColourPalette a_comparison) => a_palette.Equals(a_comparison);

        [Restores("Core.Colours.ColourPalette", "op_Inequality")]
        public static bool Palette_OpInequality(ColourPalette a_palette, ColourPalette a_comparison) => !a_palette.Equals(a_comparison);

        [Restores("Core.Colours.ColourPalette", "CycleColours")]
        public static ColourPalette Palette_CycleColours(ref ColourPalette self) {
            ColourPalette cycled = default;
            ColourPalette.__f_m_colour1(ref cycled) = ColourPalette.__f_m_colour2(ref self);
            ColourPalette.__f_m_colour2(ref cycled) = ColourPalette.__f_m_colour3(ref self);
            ColourPalette.__f_m_colour3(ref cycled) = ColourPalette.__f_m_colour1(ref self);
            return cycled;
        }

        // =====================================================================================
        // CustomisationComponent.Data
        // =====================================================================================
        [Restores("Core.Actors.Components.CustomisationComponent/Data", "Serialize")]
        public static void Data_Serialize(ref Data self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Components.CustomisationComponent/Data", "SerializeChild")]
        public static void Data_SerializeChild(ref Data self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(43, ref self.Palette);
            a_serializer.AddSO(43, ref self.Wallpaper, null);
        }

        // =====================================================================================
        // CustomisationComponent (the collection plumbing is in RestoredModulesCore.cs)
        // =====================================================================================
        [Restores("Core.Actors.Components.CustomisationComponent", "SerializeChild")]
        public static void Component_SerializeChild(ref CustomisationComponent self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref CustomisationComponent.__f_m_legacyColour(ref self), 0);
            a_serializer.RemoveInt(14, 43);
            CustomisationComponent.SerializeCustomisationData(a_serializer, ref CustomisationComponent.__f_m_customisationData(ref self));
        }

        // approx: native caches this delegate in the compiler-generated CustomisationComponent.<>c.<>9__45_0 field.
        static readonly Serializer.ActionRefT<Mapping, Data> s_serializeEntry = SerializeEntry;

        static void SerializeEntry(ref Mapping a_key, ref Data a_value, Serializer a_serializer) {
            a_serializer.AddEnum(43, ref a_key, Mapping.NONE);
            a_serializer.AddChildSerialize(43, ref a_value);
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "SerializeCustomisationData")]
        public static void Component_SerializeCustomisationData(Serializer a_serializer, ref Dictionary<Mapping, Data> a_customisationData) =>
            a_serializer.AddDictionary(43, ref a_customisationData, new Dictionary<Mapping, Data>(), s_serializeEntry);

        // The colour seed of an actor: the explicitly assigned legacy colour, else its own id.
        [Restores("Core.Actors.Components.CustomisationComponent", "get_ColourId")]
        public static int Component_ColourId(ref CustomisationComponent self) {
            int legacy = CustomisationComponent.__f_m_legacyColour(ref self);
            return legacy > 0 ? legacy : self.ActorId;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "CopyDataTo")]
        public static void Component_CopyDataTo(ref CustomisationComponent self, int a_to) {
            if (!CustomisationComponent.Components.TryGet(a_to, out var target)) return;
            var data = CustomisationComponent.__f_m_customisationData(ref self);
            if (data != null) {
                target.SetData(data);
            } else {
                CustomisationComponent.__f_m_customisationData(ref target) = null;
                CustomisationComponent.__f_m_legacyColour(ref target) = self.ColourId;
            }
            target.Commit(true);
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "CopyDataTo")]
        public static void Component_CopyDataTo(ref CustomisationComponent self, ref Dictionary<Mapping, Data> a_data, ref int a_legacyColour) {
            a_data.Clear();
            a_legacyColour = self.ColourId;
            foreach (Mapping mapping in Enum.GetValues(typeof(Mapping))) {
                if (!CustomisationHelper.TryGetColourFromVisual(self.ActorId, mapping, false, out ColourPalette palette)) continue;
                a_data.TryAdd(mapping, default);
                Data entry = a_data[mapping];
                entry.Palette = palette;
                a_data[mapping] = entry;
            }
            var own = CustomisationComponent.__f_m_customisationData(ref self);
            if (own == null) return;
            foreach (var pair in own) a_data[pair.Key] = pair.Value;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "SetData")]
        public static void Component_SetData(ref CustomisationComponent self, Dictionary<Mapping, Data> a_data) {
            ref var data = ref CustomisationComponent.__f_m_customisationData(ref self);
            if (data == null) data = new Dictionary<Mapping, Data>();
            data.Clear();
            foreach (var pair in a_data) data.Add(pair.Key, pair.Value);
        }

        // Explicit per-mapping value first, then the module's default.
        [Restores("Core.Actors.Components.CustomisationComponent", "TryGetPalette")]
        public static bool Component_TryGetPalette(ref CustomisationComponent self, out ColourPalette a_palette, Mapping a_mapping) {
            var data = CustomisationComponent.__f_m_customisationData(ref self);
            if (data != null && data.TryGetValue(a_mapping, out Data entry) && entry.Palette.IsValid) {
                a_palette = entry.Palette;
                return true;
            }
            var source = self.Source;
            if (!ReferenceEquals(source, null) && source.DefaultPalette.Override) {
                a_palette = OverrideValue<ColourPalette>.__f_m_value(ref source.DefaultPalette);
                return true;
            }
            a_palette = default;
            return false;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "TryGetWallpaper")]
        public static bool Component_TryGetWallpaper(ref CustomisationComponent self, out WallpaperSO a_wallpaper, Mapping a_mapping) {
            a_wallpaper = null;
            var data = CustomisationComponent.__f_m_customisationData(ref self);
            if (data != null && data.TryGetValue(a_mapping, out Data entry) && entry.Wallpaper != null) {
                a_wallpaper = entry.Wallpaper;
                return true;
            }
            if (!ReferenceEquals(self.Source, null)) a_wallpaper = self.Source.DefaultWallpaper;
            return a_wallpaper != null;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "CanSetWallpaper")]
        public static bool Component_CanSetWallpaper(ref CustomisationComponent self) =>
            !ReferenceEquals(self.Source, null) && self.Source.DefaultWallpaper != null;

        // True when the actor's customisation lives on its root actor: its module says so, or it has no component.
        [Restores("Core.Actors.Components.CustomisationComponent", "UseRootActor")]
        public static bool Component_UseRootActor(int a_actorId) {
            if (a_actorId <= 0) return false;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out var actor)
                && Actor.__f_m_actorType(actor).HasModule<CustomisationModule>(out var module)
                && module.UseRootActorsValues) return true;
            return !CustomisationComponent.Components.Has(a_actorId);
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "TryGetComponent")]
        public static bool Component_TryGetComponent(int a_actorId, out CustomisationComponent a_component) {
            if (CustomisationComponent.UseRootActor(a_actorId)) a_actorId = Actor.GetRootActor(a_actorId);
            return CustomisationComponent.Components.TryGet(a_actorId, out a_component);
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "TryGetOrCreate")]
        public static bool Component_TryGetOrCreate(int a_ownerId, out CustomisationComponent a_component) {
            a_component = default;
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_ownerId, true)) return false;
            if (!CustomisationComponent.Components.TryGet(a_ownerId, out a_component)) {
                CustomisationComponent.Components.Add(a_ownerId, default, false, false);
                a_component = CustomisationComponent.Components.Get(a_ownerId);
            }
            return true;
        }

        static void EntryFor(ref CustomisationComponent a_component, Mapping a_mapping, out Data a_entry) {
            ref var data = ref CustomisationComponent.__f_m_customisationData(ref a_component);
            if (data == null) data = new Dictionary<Mapping, Data>();
            if (!data.TryGetValue(a_mapping, out a_entry)) a_entry = default;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "SetWallpaper")]
        public static void Component_SetWallpaper(int a_target, WallpaperSO a_wallpaper, Mapping a_mapping) {
            if (!CustomisationComponent.TryGetOrCreate(a_target, out var component)) return;
            if (!component.CanSetWallpaper()) return;
            EntryFor(ref component, a_mapping, out Data entry);
            entry.Wallpaper = a_wallpaper;
            CustomisationComponent.__f_m_customisationData(ref component)[a_mapping] = entry;
            component.Commit(true);
        }

        // Returns whether the palette actually changed.
        [Restores("Core.Actors.Components.CustomisationComponent", "SetColourPalette")]
        public static bool Component_SetColourPalette(int a_target, ColourPalette a_palette, Mapping a_mapping) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_target, true)) return false;
            if (!CustomisationComponent.TryGetOrCreate(a_target, out var component)) return false;
            EntryFor(ref component, a_mapping, out Data entry);
            ColourPalette previous = entry.Palette;
            entry.Palette = a_palette;
            CustomisationComponent.__f_m_customisationData(ref component)[a_mapping] = entry;
            component.Commit(true);
            return previous != entry.Palette;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "GetColourPalette")]
        public static ColourPalette Component_GetColourPalette(int a_owner, Mapping a_mapping) {
            if (CustomisationComponent.TryGetComponent(a_owner, out var component)
                && component.TryGetPalette(out ColourPalette palette, a_mapping)) return palette;
            return default;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "GetWallpaper")]
        public static WallpaperSO Component_GetWallpaper(int a_owner, Mapping a_mapping) {
            if (CustomisationComponent.TryGetComponent(a_owner, out var component)
                && component.TryGetWallpaper(out WallpaperSO wallpaper, a_mapping)) return wallpaper;
            return null;
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "GetColour")]
        public static int Component_GetColour(int a_ownerId) =>
            CustomisationComponent.Components.TryGet(a_ownerId, out var component) ? component.ColourId : a_ownerId;

        [Restores("Core.Actors.Components.CustomisationComponent", "MatchColour")]
        public static void Component_MatchColour(int a_sourceId, int a_destinationId) {
            if (!CustomisationComponent.TryGetOrCreate(a_destinationId, out var destination)) return;
            if (!CustomisationComponent.Components.TryGet(a_sourceId, out var source)) {
                CustomisationComponent.__f_m_legacyColour(ref destination) = a_sourceId;
            } else {
                var sourceData = CustomisationComponent.__f_m_customisationData(ref source);
                CustomisationComponent.__f_m_customisationData(ref destination) = sourceData == null ? null : sourceData.Clone(null);
                CustomisationComponent.__f_m_legacyColour(ref destination) = source.ColourId;
            }
            destination.Commit(true);
        }

        [Restores("Core.Actors.Components.CustomisationComponent", "SetRandomColourIndex")]
        public static void Component_SetRandomColourIndex(int a_ownerId, int a_colourIndex) {
            if (!CustomisationComponent.TryGetOrCreate(a_ownerId, out var component)) return;
            CustomisationComponent.__f_m_legacyColour(ref component) = a_colourIndex;
            component.Commit(true);
        }

        // Which wall mapping a child bounds module (by module id) is customised through.
        [Restores("Core.Actors.Components.CustomisationComponent", "GetSpiceBindForId")]
        public static Mapping Component_GetSpiceBindForId(ref CustomisationComponent self, string a_id) {
            if (ReferenceEquals(self.Source, null)) return Mapping.NONE;
            foreach (var bounds in CustomisationModule.__f_m_boundsCustomisation(self.Source))
                if (bounds.Bounds.ModuleId == a_id) return bounds.Mapping;
            return Mapping.NONE;
        }

        // =====================================================================================
        // leaf dependencies outside the bind / customisation types (not restored anywhere else)
        // =====================================================================================
        [Restores("Core.Actors.Modules.Types.ChildRef", "get_ModuleId")]
        public static string ChildRef_ModuleId(ChildRef self) {
            string id = ChildRef.__f_m_moduleId(self);
            return id == "NONE" ? string.Empty : id;
        }

        [Restores("Core.Actors.ActorManager", "HasActor")]
        public static bool ActorManager_HasActor(ActorManager self, int a_id, bool a_checkDestroyed) {
            if (a_id <= 0) return false;
            if (!ActorComponent.Components.TryGet(a_id, out var actor)) return false;
            return !a_checkDestroyed || !actor.IsDestroyed;
        }

        [Restores("Core.Tools.Extensions.DictionaryExtensions", "CreateAndAdd")]
        public static void Dictionary_CreateAndAdd<TKey, TValue>(Dictionary<TKey, List<TValue>> a_dictionary, TKey a_key, TValue a_value) {
            if (a_dictionary.TryGetValue(a_key, out var list)) {
                list.Add(a_value);
                return;
            }
            list = new List<TValue>();
            list.Add(a_value);
            a_dictionary[a_key] = list;
        }

        [Restores("Core.Tools.Extensions.DictionaryExtensions", "Clone")]
        public static Dictionary<TKey, TValue> Dictionary_Clone<TKey, TValue>(Dictionary<TKey, TValue> a_dictionary, Dictionary<TKey, TValue> a_dictionaryOut) {
            if (a_dictionaryOut == null) a_dictionaryOut = new Dictionary<TKey, TValue>();
            foreach (var pair in a_dictionary) a_dictionaryOut[pair.Key] = pair.Value;
            return a_dictionaryOut;
        }
    }
}
