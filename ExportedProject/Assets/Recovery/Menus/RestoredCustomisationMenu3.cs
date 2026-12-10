using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Assets;
using Core.Commands;
using Core.Common;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GFX.Colours;
using Core.Items;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Mascot;
using Core.NPC;
using Core.UI.Customisation;
using Core.UI.Visuals.TabGroup;
using Core.Utils;
using Core.Visuals;
using UnityEngine;
using UnityEngine.AddressableAssets;
using DSO = Core.UI.Customisation.CustomisationDataSO;
using Swatch = Core.GFX.Colours.ColourSwatchCollectionSO.Swatch;
using SwatchRef = Core.Common.UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref;

namespace GGT.Recovery.Menus {
    // Core.UI.Customisation.CustomisationDataSO and its nested section / contents types (the data the
    // customisation menu's tabs and inventory are built from), translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/Customisation/CustomisationDataSO*.txt).
    //
    // A Section is one tab. A GroupSection holds sub-tabs; a ContentsSection produces a Contents object
    // (the list of options shown in the inventory) which knows how to draw an option, tell whether it is
    // equipped, and apply it either through a command (ApplyUI / ClearUI) or directly (Apply).
    //
    // Not restored on purpose: methods whose native body equals the placeholder (empty constructors,
    // ColourSection/MaterialSection _Contents.IsUnseen -> false and MarkAsSeen -> nothing), and the
    // abstract contents constructors (see "contents constructors" below).
    public static class RestoredCustomisationMenu3 {
        const string T_DSO = "Core.UI.Customisation.CustomisationDataSO";

        // The tab colour every section reports: UIV_Tab.IBaseData.Colour's default implementation.
        static readonly Color White = new Color(1f, 1f, 1f, 1f);

        // ================= CustomisationDataSO =================
        [Restores(T_DSO, "get_Sections")]
        public static DSO.Section[] get_Sections(DSO self) => self.m_sections;

        [Restores(T_DSO, "RollRandom")]
        public static void RollRandom(DSO self, int a_target) {
            var sections = self.m_sections;
            for (int i = 0; i < sections.Length; i++) {
                var section = self.m_sections[i];
                if (section == null) continue;
                if (section is DSO.ContentsSection contentsSection) {
                    var contents = contentsSection.GetContents();
                    contents.Apply(a_target, Rando.transitory.Next(0, contents.Count));
                } else if (section is DSO.GroupSection group) {
                    for (int j = 0; j < group.Count; j++) self.ApplySection(a_target, group.GetSection(j));
                }
                sections = self.m_sections;
            }
        }

        [Restores(T_DSO, "ApplySection")]
        public static void ApplySection(DSO self, int a_target, DSO.Section a_section) {
            if (a_section == null) return;
            if (a_section is DSO.ContentsSection contentsSection) {
                var contents = contentsSection.GetContents();
                contents.Apply(a_target, Rando.transitory.Next(0, contents.Count));
            } else if (a_section is DSO.GroupSection group) {
                for (int j = 0; j < group.Count; j++) self.ApplySection(a_target, group.GetSection(j));
            }
        }

        [Restores(T_DSO, "RollInitial")]
        public static void RollInitial(DSO self, NPCVisualData a_data) {
            var sections = self.m_sections;
            for (int i = 0; i < sections.Length; i++) {
                var section = self.m_sections[i];
                if (section == null) continue;
                if (section is DSO.ContentsSection contentsSection) {
                    var contents = contentsSection.GetStartingContents();
                    if (contents.Count != 0) contents.Apply(a_data, Rando.transitory.Next(0, contents.Count));
                } else if (section is DSO.GroupSection group) {
                    for (int j = 0; j < group.Count; j++) self.ApplySection(a_data, group.GetSection(j));
                }
                sections = self.m_sections;
            }
        }

        [Restores(T_DSO, "ApplySection")]
        public static void ApplySection(DSO self, NPCVisualData a_data, DSO.Section a_section) {
            if (a_section == null) return;
            if (a_section is DSO.ContentsSection contentsSection) {
                var contents = contentsSection.GetStartingContents();
                if (contents.Count != 0) contents.Apply(a_data, Rando.transitory.Next(0, contents.Count));
            } else if (a_section is DSO.GroupSection group) {
                for (int j = 0; j < group.Count; j++) self.ApplySection(a_data, group.GetSection(j));
            }
        }

        // ================= Section =================
        [Restores(T_DSO + "/Section", "get_Sprite")]
        public static Sprite Section_get_Sprite(DSO.Section self) => self.Icon;

        [Restores(T_DSO + "/Section", "SetIcon")]
        public static void Section_SetIcon(DSO.Section self, UIV_Tab a_icon, int a_targetId) {
            if (a_icon.m_icon == null) return;
            a_icon.m_icon.SetSprite(self.Icon, White);
        }

        // ================= ContentsSection =================
        [Restores(T_DSO + "/ContentsSection", "IsUnseen")]
        public static bool ContentsSection_IsUnseen(DSO.ContentsSection self, int a_playerId) {
            var contents = self.GetContents();
            for (int i = 0; i < contents.Count; i++)
                if (contents.IsUnseen(a_playerId, i)) return true;
            return false;
        }

        // ================= GroupSection<T> =================
        [Restores(T_DSO + "/GroupSection`1", "IsUnseen")]
        public static bool GroupSection_IsUnseen<T>(DSO.GroupSection<T> self, int a_playerId) where T : DSO.Section {
            var sections = self.Sections;
            for (int i = 0; i < sections.Length; i++)
                if (sections[i].IsUnseen(a_playerId)) return true;
            return false;
        }

        [Restores(T_DSO + "/GroupSection`1", "get_Count")]
        public static int GroupSection_get_Count<T>(DSO.GroupSection<T> self) where T : DSO.Section => self.Sections.Length;

        [Restores(T_DSO + "/GroupSection`1", "GetSection")]
        public static DSO.Section GroupSection_GetSection<T>(DSO.GroupSection<T> self, int a_index) where T : DSO.Section => self.Sections[a_index];

        // ================= contents constructors =================
        // approx: natively each concrete _Contents constructor only forwards to the TypedSection_Contents /
        // SOTypedSection_Contents constructor, which does the work below. Those two are abstract, and a
        // placeholder constructor chains to its base with default (null) arguments, so the base constructors
        // are left as placeholders and every concrete constructor runs the base constructor's native body
        // with its own arguments through these two functions. Same result for every type that exists.
        static void TypedContentsCtor<T>(DSO.TypedSection<T>.TypedSection_Contents self, DSO.TypedSection<T> a_source, List<T> a_list, Func<T, bool> a_isValidFunc) {
            self.m_list = new List<T>();
            self.m_source = a_source;
            foreach (var item in a_list) {
                if (a_isValidFunc != null && !a_isValidFunc(item)) continue;
                self.m_list.Add(item);
            }
        }

        static void SOTypedContentsCtor<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, DSO.SOTypedSection<T> a_source, Func<T, bool> a_isValidFunc, bool a_isStarting)
            where T : ScriptableObjectWithGUID, ICustomisationItem {
            self.m_list = new List<T>();
            self.m_isStarting = a_isStarting;
            self.m_source = a_source;
            using (ThreadSafeCollectionPool<List<T>, T>.Get(out List<T> all)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref all);
                foreach (var item in all) {
                    if (a_isValidFunc != null && !a_isValidFunc(item)) continue;
                    if (!self.m_source.IsValid(item, self.m_isStarting)) continue;
                    if ((object)item == null) continue;
                    if (!item.ShowInMenu) continue;
                    self.m_list.Add(item);
                }
                // SOTypedSection_Contents.<>c.<.ctor>b__8_0, then List.Reverse: highest sorting index first.
                self.m_list.Sort((x, y) => {
                    int a = x.MenuSortingIndex, b = y.MenuSortingIndex;
                    return a < b ? -1 : a > b ? 1 : 0;
                });
                self.m_list.Reverse();
            }
        }

        // ================= TypedSection<T>.TypedSection_Contents =================
        [Restores(T_DSO + "/TypedSection`1/TypedSection_Contents", "get_Count")]
        public static int TypedContents_get_Count<T>(DSO.TypedSection<T>.TypedSection_Contents self) => self.m_list.Count;

        [Restores(T_DSO + "/TypedSection`1/TypedSection_Contents", "get_SectionSource")]
        public static DSO.Section TypedContents_get_SectionSource<T>(DSO.TypedSection<T>.TypedSection_Contents self) => self.m_source;

        [Restores(T_DSO + "/TypedSection`1/TypedSection_Contents", "GetItem")]
        public static T TypedContents_GetItem<T>(DSO.TypedSection<T>.TypedSection_Contents self, int a_index) => self.m_list[a_index];

        [Restores(T_DSO + "/TypedSection`1/TypedSection_Contents", "PopulateItem")]
        public static void TypedContents_PopulateItem<T>(DSO.TypedSection<T>.TypedSection_Contents self, UIV_CustomisationInventoryItem a_item, int a_index) =>
            self.PopulateItem(a_item, self.m_list[a_index]);

        [Restores(T_DSO + "/TypedSection`1/TypedSection_Contents", "IsEquipped")]
        public static bool TypedContents_IsEquipped<T>(DSO.TypedSection<T>.TypedSection_Contents self, int a_targetID, int a_index) =>
            self.IsEquipped(a_targetID, self.m_list[a_index]);

        // ================= SOTypedSection<T> =================
        // Starting contents only accept the section's StartingValues. Otherwise clothing and mascot
        // elements must be owned (inventory game data); everything else is always valid.
        [Restores(T_DSO + "/SOTypedSection`1", "IsValid")]
        public static bool SOTypedSection_IsValid<T>(DSO.SOTypedSection<T> self, T a_data, bool a_isStarting) where T : ScriptableObjectWithGUID, ICustomisationItem {
            if (a_isStarting) return self.StartingValues.Contains(a_data);
            if (DebugOptions.UnlockEverything) return true;
            object data = a_data;
            if (data == null) return true;
            if (data is ItemTemplateClothing clothing) {
                if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Clothing inventory)) return true;
                return inventory.HasAny(clothing);
            }
            if (data is MascotElementSO element) {
                if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_MascotClothing inventory)) return true;
                return inventory.HasAny(element);
            }
            return true;
        }

        [Restores(T_DSO + "/SOTypedSection`1", "IsUnseen")]
        public static bool SOTypedSection_IsUnseen<T>(DSO.SOTypedSection<T> self, int a_playerId, T a_data) where T : ScriptableObjectWithGUID, ICustomisationItem =>
            !SeenDataModule.Component.IsSeen(a_playerId, a_data);

        [Restores(T_DSO + "/SOTypedSection`1", "MarkAsSeen")]
        public static void SOTypedSection_MarkAsSeen<T>(DSO.SOTypedSection<T> self, int a_playerId, T a_data) where T : ScriptableObjectWithGUID, ICustomisationItem =>
            SeenDataModule.Component.MarkAsSeen(a_playerId, a_data);

        // ================= SOTypedSection<T>.SOTypedSection_Contents =================
        const string T_SOContents = T_DSO + "/SOTypedSection`1/SOTypedSection_Contents";

        [Restores(T_SOContents, "get_Count")]
        public static int SOContents_get_Count<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self) where T : ScriptableObjectWithGUID, ICustomisationItem => self.m_list.Count;

        [Restores(T_SOContents, "get_SectionSource")]
        public static DSO.Section SOContents_get_SectionSource<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self) where T : ScriptableObjectWithGUID, ICustomisationItem => self.m_source;

        [Restores(T_SOContents, "GetItem")]
        public static T SOContents_GetItem<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem => self.m_list[a_index];

        [Restores(T_SOContents, "PopulateItem")]
        public static void SOContents_PopulateItem<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, UIV_CustomisationInventoryItem a_item, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem {
            T value = self.m_list[a_index];
            self.PopulateItem(a_item, value);
            a_item.Title = value.DisplayName;
        }

        [Restores(T_SOContents, "IsEquipped")]
        public static bool SOContents_IsEquipped<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, int a_targetID, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem =>
            self.IsEquipped(a_targetID, self.m_list[a_index]);

        // Native inlines m_source.IsUnseen / m_source.MarkAsSeen here (only the null check on m_source is left of the call).
        [Restores(T_SOContents, "IsUnseen")]
        public static bool SOContents_IsUnseen<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, int a_playerId, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem {
            T value = self.m_list[a_index];
            return self.m_source.IsUnseen(a_playerId, value);
        }

        [Restores(T_SOContents, "MarkAsSeen")]
        public static void SOContents_MarkAsSeen<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, int a_playerId, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem {
            T value = self.m_list[a_index];
            self.m_source.MarkAsSeen(a_playerId, value);
        }

        [Restores(T_SOContents, "ApplyUI")]
        public static void SOContents_ApplyUI<T>(DSO.SOTypedSection<T>.SOTypedSection_Contents self, int a_playerId, int a_targetID, int a_index) where T : ScriptableObjectWithGUID, ICustomisationItem =>
            CMD_Customisation_Apply.Run(a_playerId, a_targetID, self.m_list[a_index]);

        // ================= ColourSection =================
        const string T_Colour = T_DSO + "/ColourSection";

        [Restores(T_Colour, "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color ColourSection_Colour(DSO.ColourSection self) => White;

        [Restores(T_Colour, "get_Info")]
        public static DSO.ColourSection.ColourInfo ColourSection_get_Info(DSO.ColourSection self) => self.m_colourInfo;

        [Restores(T_Colour, "GetContents")]
        public static DSO.ContentsSection.Contents ColourSection_GetContents(DSO.ColourSection self) =>
            new DSO.ColourSection._Contents(self, self.GetRefs(false), null);

        [Restores(T_Colour, "GetStartingContents")]
        public static DSO.ContentsSection.Contents ColourSection_GetStartingContents(DSO.ColourSection self) =>
            new DSO.ColourSection._Contents(self, self.GetRefs(true), null);

        // The tab icon is tinted with the colour the target currently wears.
        [Restores(T_Colour, "SetIcon")]
        public static void ColourSection_SetIcon(DSO.ColourSection self, UIV_Tab a_icon, int a_targetId) {
            if (a_icon.m_icon == null) return;
            if (!self.m_SetAsLargePaletteSprite) {
                var icon = a_icon.m_icon;
                var sprite = self.Icon;
                icon.SetSprite(sprite, self.GetSwatch(a_targetId).UIColour.gamma);
            } else {
                Color colour = self.GetSwatch(a_targetId).UIColour.gamma;
                a_icon.m_icon.SetLargeSpriteWithPalette(self.Icon, self.OptionalPaletteMask, colour, colour, colour);
            }
        }

        [Restores(T_Colour, "GetRefs")]
        public static List<SwatchRef> ColourSection_GetRefs(DSO.ColourSection self, bool a_starting) {
            var refs = new List<SwatchRef>();
            var collections = a_starting ? self.StartingColourSwatches : self.ColourSwatches;
            for (int i = 0; i < collections.Length; i++) {
                var collection = collections[i];
                foreach (var swatch in collection.m_values) refs.Add(collection.GetRef(swatch));
            }
            return refs;
        }

        // Players (actor ids 1-4) keep their colours in their NPC definition's custom clothing; any other
        // target is the mascot, whose colours live in the mascot's runtime outfit.
        static NPCVisualData VisualDataFor(int a_target) {
            if (a_target >= 1 && a_target <= 4) {
                var component = NPCDefinitionModule.Component.Components.Get(a_target);
                return NPCDefinitionModule.Component.__f_m_customClothing(ref component);
            }
            return SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().GetVisualData;
        }

        [Restores(T_Colour, "GetSwatch")]
        public static Swatch ColourSection_GetSwatch(DSO.ColourSection self, int a_target) {
            var data = VisualDataFor(a_target);
            SwatchRef reference;
            Swatch swatch;
            switch (self.m_colourInfo.ColourType) {
                case DSO.ColourSection.EColourType.NPCElement: {
                    var colours = NPCVisualData.__f_m_customColours(data);
                    if (colours == null || !colours.TryGetValue(self.m_colourInfo.ColouredElement, out reference)) return default;
                    reference.TryResolve(out swatch);
                    return swatch;
                }
                case DSO.ColourSection.EColourType.Palette: {
                    int index = self.m_colourInfo.PaletteIndex;
                    if (index >= 3) throw new ArgumentOutOfRangeException(string.Format("Only 3 colours supported, invalid index:{0}", index));
                    var palette = NPCVisualData.__f_m_customPalette(data);
                    if (palette == null || !palette.TryGetValue(index, out reference)) return default;
                    reference.TryResolve(out swatch);
                    return swatch;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(T_Colour, "GetUIColour")]
        public static Color ColourSection_GetUIColour(DSO.ColourSection self, int a_target) => self.GetSwatch(a_target).UIColour.gamma;

        // ================= ColourSection._Contents =================
        const string T_ColourContents = T_Colour + "/_Contents";

        [Restores(T_ColourContents, ".ctor")]
        public static void ColourContents_Ctor(DSO.ColourSection._Contents self, DSO.TypedSection<SwatchRef> a_source, List<SwatchRef> a_list, Func<SwatchRef, bool> a_isValidFunc) =>
            TypedContentsCtor(self, a_source, a_list, a_isValidFunc);

        [Restores(T_ColourContents, "get_Source")]
        public static DSO.ColourSection ColourContents_get_Source(DSO.ColourSection._Contents self) => self.m_source as DSO.ColourSection;

        [Restores(T_ColourContents, "ClearUI")]
        public static void ColourContents_ClearUI(DSO.ColourSection._Contents self, int a_playerId, int a_targetID) =>
            CMD_Customisation_Colour.Run(a_playerId, a_targetID, self.Source);

        [Restores(T_ColourContents, "Apply")]
        public static void ColourContents_Apply(DSO.ColourSection._Contents self, NPCVisualData a_data, int a_index) {
            SwatchRef reference = self.m_list[a_index];
            switch (self.Source.m_colourInfo.ColourType) {
                case DSO.ColourSection.EColourType.NPCElement:
                    a_data.SetCustomColour(self.Source.m_colourInfo.ColouredElement, reference);
                    break;
                case DSO.ColourSection.EColourType.Palette:
                    if (self.Source.m_colourInfo.PaletteIndex >= 3)
                        throw new ArgumentOutOfRangeException(string.Format("Only 3 colours supported, invalid index:{0}", self.Source.m_colourInfo.PaletteIndex));
                    a_data.SetCustomColour(reference, self.Source.m_colourInfo.PaletteIndex);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(T_ColourContents, "ApplyUI")]
        public static void ColourContents_ApplyUI(DSO.ColourSection._Contents self, int a_playerId, int a_targetID, int a_index) =>
            CMD_Customisation_Colour.Run(a_playerId, a_targetID, self.m_list[a_index], self.Source);

        [Restores(T_ColourContents, "Apply")]
        public static void ColourContents_Apply(DSO.ColourSection._Contents self, int a_targetID, int a_index) {
            if (a_targetID >= 1 && a_targetID <= 4) {
                var component = NPCDefinitionModule.Component.Components.Get(a_targetID);
                self.Apply(NPCDefinitionModule.Component.__f_m_customClothing(ref component), a_index);
                component.RebuildOpStack();
                component.Commit(true);
            } else {
                self.Apply(SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().GetVisualData, a_index);
                SingletonManager<MascotManager>.Instance.RebuildMascot();
            }
        }

        [Restores(T_ColourContents, "IsEquipped")]
        public static bool ColourContents_IsEquipped(DSO.ColourSection._Contents self, int a_targetID, SwatchRef a_value) {
            Swatch swatch = self.Source.GetSwatch(a_targetID);
            return Swatch.__f_m_id(ref swatch) == a_value.ItemId;
        }

        [Restores(T_ColourContents, "PopulateItem")]
        public static void ColourContents_PopulateItem(DSO.ColourSection._Contents self, UIV_CustomisationInventoryItem a_item, SwatchRef a_value) {
            Color colour = White;
            if (a_value.TryResolve(out Swatch swatch)) colour = swatch.UIColour.gamma;
            var icon = a_item.m_icon;
            icon.SetSprite(self.Source.m_swatchSprite, colour);
        }

        // ================= ColourGroupSection =================
        [Restores(T_DSO + "/ColourGroupSection", "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color ColourGroupSection_Colour(DSO.ColourGroupSection self) => White;

        // A group of exactly three colour sections shows the three current colours as a palette icon.
        [Restores(T_DSO + "/ColourGroupSection", "SetIcon")]
        public static void ColourGroupSection_SetIcon(DSO.ColourGroupSection self, UIV_Tab a_icon, int a_targetId) {
            if (a_icon.m_icon == null) return;
            if (self.Sections.Length != 3) {
                self.__base_SetIcon(a_icon, a_targetId);
                return;
            }
            Color a = self.Sections[0].GetSwatch(a_targetId).UIColour.gamma;
            Color b = self.Sections[1].GetSwatch(a_targetId).UIColour.gamma;
            Color c = self.Sections[2].GetSwatch(a_targetId).UIColour.gamma;
            if (!self.m_SetAsLargePaletteSprite) a_icon.m_icon.SetSpriteWithPalette(self.Icon, self.OptionalPaletteMask, a, b, c);
            else a_icon.m_icon.SetLargeSpriteWithPalette(self.Icon, self.OptionalPaletteMask, a, b, c);
        }

        // ================= ClothingGroupSection =================
        [Restores(T_DSO + "/ClothingGroupSection", "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color ClothingGroupSection_Colour(DSO.ClothingGroupSection self) => White;

        // ================= ClothingSection =================
        const string T_Clothing = T_DSO + "/ClothingSection";

        [Restores(T_Clothing, "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color ClothingSection_Colour(DSO.ClothingSection self) => White;

        [Restores(T_Clothing, "GetContents")]
        public static DSO.ContentsSection.Contents ClothingSection_GetContents(DSO.ClothingSection self) =>
            new DSO.ClothingSection._Contents(self, null, false);

        [Restores(T_Clothing, "GetStartingContents")]
        public static DSO.ContentsSection.Contents ClothingSection_GetStartingContents(DSO.ClothingSection self) =>
            new DSO.ClothingSection._Contents(self, null, true);

        [Restores(T_Clothing, "IsValid")]
        public static bool ClothingSection_IsValid(DSO.ClothingSection self, ItemTemplateClothing a_data, bool a_isStarting) {
            if (!self.__base_IsValid(a_data, a_isStarting)) return false;
            return a_data.m_bodyItemType == self.BodyItemType;
        }

        // ================= ClothingSection._Contents =================
        const string T_ClothingContents = T_Clothing + "/_Contents";

        [Restores(T_ClothingContents, ".ctor")]
        public static void ClothingContents_Ctor(DSO.ClothingSection._Contents self, DSO.SOTypedSection<ItemTemplateClothing> a_source, Func<ItemTemplateClothing, bool> a_isValidFunc, bool a_isStarting) =>
            SOTypedContentsCtor(self, a_source, a_isValidFunc, a_isStarting);

        [Restores(T_ClothingContents, "get_Source")]
        public static DSO.ClothingSection ClothingContents_get_Source(DSO.ClothingSection._Contents self) => self.m_source as DSO.ClothingSection;

        [Restores(T_ClothingContents, "ClearUI")]
        public static void ClothingContents_ClearUI(DSO.ClothingSection._Contents self, int a_playerId, int a_targetID) =>
            CMD_Customisation_ClearCustomClothing.Run(a_playerId, a_targetID, ((DSO.ClothingSection)self.m_source).BodyItemType);

        [Restores(T_ClothingContents, "Apply")]
        public static void ClothingContents_Apply(DSO.ClothingSection._Contents self, NPCVisualData a_data, int a_index) =>
            a_data.SetClothingTemplate(self.m_list[a_index]);

        [Restores(T_ClothingContents, "Apply")]
        public static void ClothingContents_Apply(DSO.ClothingSection._Contents self, int a_targetID, int a_index) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return;
            var item = self.m_list[a_index];
            NPCDefinitionModule.Component.__f_m_customClothing(ref component).SetClothingTemplate(item);
            component.RebuildOpStack();
            component.Commit(true);
        }

        [Restores(T_ClothingContents, "IsEquipped")]
        public static bool ClothingContents_IsEquipped(DSO.ClothingSection._Contents self, int a_targetID, ItemTemplateClothing a_value) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return false;
            var type = a_value.m_bodyItemType;
            return (object)a_value == NPCDefinitionModule.Component.__f_m_customClothing(ref component).GetCurrentCustomisedItem(type);
        }

        [Restores(T_ClothingContents, "PopulateItem")]
        public static void ClothingContents_PopulateItem(DSO.ClothingSection._Contents self, UIV_CustomisationInventoryItem a_item, ItemTemplateClothing a_value) {
            var icon = a_item.m_icon;
            icon.SetSprite(a_value.GetSprite());
        }

        // ================= HairSection =================
        const string T_Hair = T_DSO + "/HairSection";

        [Restores(T_Hair, "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color HairSection_Colour(DSO.HairSection self) => White;

        [Restores(T_Hair, "GetContents")]
        public static DSO.ContentsSection.Contents HairSection_GetContents(DSO.HairSection self) =>
            new DSO.HairSection._Contents(self, null, false);

        [Restores(T_Hair, "GetStartingContents")]
        public static DSO.ContentsSection.Contents HairSection_GetStartingContents(DSO.HairSection self) =>
            new DSO.HairSection._Contents(self, null, true);

        // ================= HairSection._Contents =================
        const string T_HairContents = T_Hair + "/_Contents";

        [Restores(T_HairContents, ".ctor")]
        public static void HairContents_Ctor(DSO.HairSection._Contents self, DSO.SOTypedSection<ItemTemplateHair> a_source, Func<ItemTemplateHair, bool> a_isValidFunc, bool a_isStarting) =>
            SOTypedContentsCtor(self, a_source, a_isValidFunc, a_isStarting);

        [Restores(T_HairContents, "ClearUI")]
        public static void HairContents_ClearUI(DSO.HairSection._Contents self, int a_playerId, int a_targetID) =>
            CMD_Customisation_ClearCustomClothing.Run(a_playerId, a_targetID, ActorVisualHumanBase.BodyItemType.HAIR);

        [Restores(T_HairContents, "Apply")]
        public static void HairContents_Apply(DSO.HairSection._Contents self, int a_targetID, int a_index) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return;
            var item = self.m_list[a_index];
            NPCDefinitionModule.Component.__f_m_customClothing(ref component).SetClothingTemplate(item);
            component.RebuildOpStack();
            component.Commit(true);
        }

        [Restores(T_HairContents, "Apply")]
        public static void HairContents_Apply(DSO.HairSection._Contents self, NPCVisualData a_data, int a_index) =>
            a_data.SetClothingTemplate(self.m_list[a_index]);

        [Restores(T_HairContents, "IsEquipped")]
        public static bool HairContents_IsEquipped(DSO.HairSection._Contents self, int a_targetID, ItemTemplateHair a_value) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return false;
            var type = a_value.m_bodyItemType;
            return (object)a_value == NPCDefinitionModule.Component.__f_m_customClothing(ref component).GetCurrentCustomisedItem(type);
        }

        [Restores(T_HairContents, "PopulateItem")]
        public static void HairContents_PopulateItem(DSO.HairSection._Contents self, UIV_CustomisationInventoryItem a_item, ItemTemplateHair a_value) {
            var icon = a_item.m_icon;
            icon.SetSprite(a_value.GetSprite());
        }

        // ================= MaterialSection =================
        const string T_Material = T_DSO + "/MaterialSection";

        [Restores(T_Material, "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color MaterialSection_Colour(DSO.MaterialSection self) => White;

        [Restores(T_Material, "GetContents")]
        public static DSO.ContentsSection.Contents MaterialSection_GetContents(DSO.MaterialSection self) =>
            new DSO.MaterialSection._Contents(self, null, false);

        [Restores(T_Material, "GetStartingContents")]
        public static DSO.ContentsSection.Contents MaterialSection_GetStartingContents(DSO.MaterialSection self) =>
            new DSO.MaterialSection._Contents(self, null, true);

        [Restores(T_Material, "IsValid")]
        public static bool MaterialSection_IsValid(DSO.MaterialSection self, ItemTemplateMaterial a_data, bool a_isStarting) {
            if (DebugOptions.UnlockEverything) return true;
            if (!self.__base_IsValid(a_data, a_isStarting)) return false;
            return a_data.BodyItemType == self.BodyItemType;
        }

        // ================= MaterialSection._Contents =================
        const string T_MaterialContents = T_Material + "/_Contents";

        [Restores(T_MaterialContents, ".ctor")]
        public static void MaterialContents_Ctor(DSO.MaterialSection._Contents self, DSO.SOTypedSection<ItemTemplateMaterial> a_source, Func<ItemTemplateMaterial, bool> a_isValidFunc, bool a_isStarting) =>
            SOTypedContentsCtor(self, a_source, a_isValidFunc, a_isStarting);

        [Restores(T_MaterialContents, "get_Source")]
        public static DSO.MaterialSection MaterialContents_get_Source(DSO.MaterialSection._Contents self) => self.m_source as DSO.MaterialSection;

        [Restores(T_MaterialContents, "ClearUI")]
        public static void MaterialContents_ClearUI(DSO.MaterialSection._Contents self, int a_playerId, int a_targetID) =>
            CMD_Customisation_ClearCustomClothing.Run(a_playerId, a_targetID, ((DSO.MaterialSection)self.m_source).BodyItemType);

        [Restores(T_MaterialContents, "Apply")]
        public static void MaterialContents_Apply(DSO.MaterialSection._Contents self, int a_targetID, int a_index) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return;
            var item = self.m_list[a_index];
            NPCDefinitionModule.Component.__f_m_customClothing(ref component).SetMaterialTemplate(item);
            component.Commit(true);
        }

        [Restores(T_MaterialContents, "Apply")]
        public static void MaterialContents_Apply(DSO.MaterialSection._Contents self, NPCVisualData a_data, int a_index) =>
            a_data.SetMaterialTemplate(self.m_list[a_index]);

        [Restores(T_MaterialContents, "IsEquipped")]
        public static bool MaterialContents_IsEquipped(DSO.MaterialSection._Contents self, int a_targetID, ItemTemplateMaterial a_value) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetID, out var component)) return false;
            var type = a_value.BodyItemType;
            return (object)a_value == component.GetCustomMaterial(type);
        }

        [Restores(T_MaterialContents, "PopulateItem")]
        public static void MaterialContents_PopulateItem(DSO.MaterialSection._Contents self, UIV_CustomisationInventoryItem a_item, ItemTemplateMaterial a_value) {
            var icon = a_item.m_icon;
            icon.SetSprite(a_value.GetSprite());
        }

        // ================= MascotElementSection =================
        const string T_Mascot = T_DSO + "/MascotElementSection";

        [Restores(T_Mascot, "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color MascotSection_Colour(DSO.MascotElementSection self) => White;

        [Restores(T_Mascot, "GetContents")]
        public static DSO.ContentsSection.Contents MascotSection_GetContents(DSO.MascotElementSection self) =>
            new DSO.MascotElementSection._Contents(self, new Func<MascotElementSO, bool>(self.IsValid), false);

        [Restores(T_Mascot, "GetStartingContents")]
        public static DSO.ContentsSection.Contents MascotSection_GetStartingContents(DSO.MascotElementSection self) =>
            new DSO.MascotElementSection._Contents(self, new Func<MascotElementSO, bool>(self.IsValid), true);

        [Restores(T_Mascot, "IsValid")]
        public static bool MascotSection_IsValid(DSO.MascotElementSection self, MascotElementSO a_element) {
            if (!a_element.m_allowInCustomisableList) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_MascotClothing inventory)) return true;
            return inventory.HasAny(a_element);
        }

        [Restores(T_Mascot, "IsValid")]
        public static bool MascotSection_IsValid(DSO.MascotElementSection self, MascotElementSO a_data, bool a_isStarting) {
            if (DebugOptions.UnlockEverything) return true;
            if (!self.__base_IsValid(a_data, a_isStarting)) return false;
            return a_data.m_mascotElementType == self.MascotElementType;
        }

        // ================= MascotElementSection._Contents =================
        const string T_MascotContents = T_Mascot + "/_Contents";

        [Restores(T_MascotContents, ".ctor")]
        public static void MascotContents_Ctor(DSO.MascotElementSection._Contents self, DSO.MascotElementSection a_source, Func<MascotElementSO, bool> a_isValidFunc, bool a_isStarting) =>
            SOTypedContentsCtor(self, a_source, a_isValidFunc, a_isStarting);

        [Restores(T_MascotContents, "get_Source")]
        public static DSO.MascotElementSection MascotContents_get_Source(DSO.MascotElementSection._Contents self) => self.m_source as DSO.MascotElementSection;

        [Restores(T_MascotContents, "ClearUI")]
        public static void MascotContents_ClearUI(DSO.MascotElementSection._Contents self, int a_playerId, int a_targetID) =>
            CMD_Customisation_ClearCustomClothing.Run(a_playerId, a_targetID, self.Source.MascotElementType);

        // Both Apply overloads ignore their target: there is one mascot, owned by MascotManager.
        static void MascotContents_ApplyShared(DSO.MascotElementSection._Contents self, int a_index) {
            var element = self.m_list[a_index];
            var manager = SingletonManager<MascotManager>.Instance;
            manager.SetElement(self.Source.MascotElementType, element);
            SingletonManager<MascotManager>.Instance.RebuildMascot();
        }

        [Restores(T_MascotContents, "Apply")]
        public static void MascotContents_Apply(DSO.MascotElementSection._Contents self, int a_targetID, int a_index) => MascotContents_ApplyShared(self, a_index);

        [Restores(T_MascotContents, "Apply")]
        public static void MascotContents_Apply(DSO.MascotElementSection._Contents self, NPCVisualData a_data, int a_index) => MascotContents_ApplyShared(self, a_index);

        [Restores(T_MascotContents, "IsEquipped")]
        public static bool MascotContents_IsEquipped(DSO.MascotElementSection._Contents self, int a_targetID, MascotElementSO a_value) {
            var manager = SingletonManager<MascotManager>.Instance;
            var bound = manager.m_boundElements[(int)self.Source.MascotElementType];
            return bound == a_value;
        }

        // Frame elements (type 4) have no icon sprite: their texture is loaded asynchronously and shown as a raw image.
        [Restores(T_MascotContents, "PopulateItem")]
        public static void MascotContents_PopulateItem(DSO.MascotElementSection._Contents self, UIV_CustomisationInventoryItem a_item, MascotElementSO a_value) {
            if (a_value.m_mascotElementType != MascotElementType.Frame) {
                var icon = a_item.m_icon;
                icon.SetSprite(a_value.GetSprite());
                return;
            }
            // <>c__DisplayClass7_0.<PopulateItem>b__0
            a_value.AsyncGetSpriteTexture(texture => {
                if (a_item == null || a_item.m_icon == null) return;
                a_item.m_icon.SetSprite(texture);
            });
        }

        // ====================================================================================================
        // Leaf dependencies outside CustomisationDataSO that were still placeholders. Without them every
        // contents list is empty (no asset query, ShowInMenu false) and no colour swatch resolves.
        // ====================================================================================================

        // ---- AssetManager ----
        [Restores("Core.Assets.AssetManager", "GetAssetsOfType")]
        public static void AssetManager_GetAssetsOfType<T>(AssetManager self, ref List<T> a_outList) where T : ScriptableObjectWithGUID {
            Type wanted = typeof(T);
            foreach (Type type in self.m_scriptableObjects.Keys) {
                if (type != wanted && !type.IsSubclassOf(wanted)) continue;
                foreach (var asset in self.m_scriptableObjects[type]) {
                    var typed = asset as T;
                    if (typed != null) a_outList.Add(typed);
                }
            }
        }

        [Restores("Core.Assets.AssetManager", "GetAssetWithUID")]
        public static T AssetManager_GetAssetWithUID<T>(UID a_uid) where T : ScriptableObjectWithGUID =>
            SingletonManager<AssetManager>.Instance.GetAssetWithGuid<T>(a_uid);

        // ---- UIDCollection<T> / UIDCollectionBase<T>.Ref (colour swatch references) ----
        [Restores("Core.Common.UIDCollection`1", "get_NumItems")]
        public static int UIDCollection_get_NumItems<T>(UIDCollection<T> self) where T : IUIDCollectionData => self.m_values?.Count ?? 0;

        [Restores("Core.Common.UIDCollection`1", "get_Values")]
        public static List<T> UIDCollection_get_Values<T>(UIDCollection<T> self) where T : IUIDCollectionData => self.m_values;

        [Restores("Core.Common.UIDCollection`1", "GetItemAt")]
        public static IUIDCollectionData UIDCollection_GetItemAt<T>(UIDCollection<T> self, int a_index) where T : IUIDCollectionData => self.m_values[a_index];

        [Restores("Core.Common.UIDCollection`1", "GetRef")]
        public static UIDCollectionBase<T>.Ref UIDCollection_GetRef<T>(UIDCollection<T> self, T a_value) where T : IUIDCollectionData {
            // Native reads the item's id and debug name straight out of the struct; here through
            // IUIDCollectionData (Swatch.DebugName is still a placeholder, so swatch refs carry a null name).
            var reference = default(UIDCollectionBase<T>.Ref);
            reference.CollectionId = self.GUID;
            reference.ItemId = a_value.ID;
            reference.DebugName = a_value.DebugName;
            return reference;
        }

        [Restores("Core.Common.UIDCollectionBase`1/Ref", "TryResolve")]
        public static bool Ref_TryResolve<T>(ref UIDCollectionBase<T>.Ref self, UIDCollectionBase<T> a_collection, out T a_value) where T : IUIDCollectionData {
            if (!self.ItemId.IsValid()) { a_value = default; return false; }
            if (a_collection.GUID != self.CollectionId) throw new Exception("Invalid collection id");
            for (int i = 0; i < a_collection.NumItems; i++) {
                IUIDCollectionData item = a_collection.GetItemAt(i);
                if (item.ID == self.ItemId) { a_value = (T)item; return true; }
            }
            a_value = default;
            return false;
        }

        [Restores("Core.Common.UIDCollectionBase`1/Ref", "TryResolve")]
        public static bool Ref_TryResolve<T>(ref UIDCollectionBase<T>.Ref self, out T a_value) where T : IUIDCollectionData {
            // approx: the type argument of GetAssetWithUID comes from the shared generic context and is not
            // visible in the native code; UIDCollectionBase<T> is what the result is passed on as.
            var collection = AssetManager.GetAssetWithUID<UIDCollectionBase<T>>(self.CollectionId);
            if (collection != null) return self.TryResolve(collection, out a_value);
            throw new Exception(string.Format("Unable to find collection {0}", self.CollectionId));
        }

        [Restores("Core.GFX.Colours.ColourSwatchCollectionSO/Swatch", "get_ID")]
        public static UID Swatch_get_ID(ref Swatch self) => Swatch.__f_m_id(ref self);

        // ---- item templates: what the menu shows for an option ----
        [Restores("Core.Items.ItemTemplate", "GetSprite")]
        public static AssetReferenceSprite ItemTemplate_GetSprite(ItemTemplate self) =>
            self.m_iconModule.Override ? OverrideValue<IconModule>.__f_m_value(ref self.m_iconModule).m_iconSprite : null;

        [Restores("Core.Items.ItemTemplateClothing", "get_DisplayName")]
        public static LocalizedString ItemTemplateClothing_get_DisplayName(ItemTemplateClothing self) => self.m_displayName.GetOrElse(LocalizedString.Empty);

        [Restores("Core.Items.ItemTemplateClothing", "Core.Items.ICustomisationItem.get_ShowInMenu")]
        public static bool ItemTemplateClothing_get_ShowInMenu(ItemTemplateClothing self) => self.m_showInCustomisationMenu;

        [Restores("Core.Items.ItemTemplateClothing", "Core.Items.ICustomisationItem.get_MenuSortingIndex")]
        public static int ItemTemplateClothing_get_MenuSortingIndex(ItemTemplateClothing self) => self.m_customisationSortingIndex;

        [Restores("Core.Items.ItemTemplateMaterial", "get_DisplayName")]
        public static LocalizedString ItemTemplateMaterial_get_DisplayName(ItemTemplateMaterial self) => LocalizedString.Empty;

        [Restores("Core.Items.ItemTemplateMaterial", "Core.Items.ICustomisationItem.get_ShowInMenu")]
        public static bool ItemTemplateMaterial_get_ShowInMenu(ItemTemplateMaterial self) => self.m_showInCustomisationMenu;

        [Restores("Core.Items.ItemTemplateMaterial", "Core.Items.ICustomisationItem.get_MenuSortingIndex")]
        public static int ItemTemplateMaterial_get_MenuSortingIndex(ItemTemplateMaterial self) => self.m_customisationSortingIndex;

        // A mascot element without its own name takes the name of the outfit item it stands for.
        [Restores("Core.Mascot.MascotElementSO", "get_DisplayName")]
        public static LocalizedString MascotElementSO_get_DisplayName(MascotElementSO self) {
            if (self.m_displayName.Override) return OverrideValue<LocalizedString>.__f_m_value(ref self.m_displayName);
            if (self.m_npcOutfit != null) return self.m_npcOutfit.m_displayName.GetOrElse(LocalizedString.Empty);
            return LocalizedString.Empty;
        }

        [Restores("Core.Mascot.MascotElementSO", "get_ShowInMenu")]
        public static bool MascotElementSO_get_ShowInMenu(MascotElementSO self) => true;

        [Restores("Core.Mascot.MascotElementSO", "GetSprite")]
        public static AssetReferenceSprite MascotElementSO_GetSprite(MascotElementSO self) {
            var type = self.m_mascotElementType;
            if ((type == MascotElementType.Head || type == MascotElementType.Torso || type == MascotElementType.Legs) && self.m_npcOutfit != null)
                return self.m_npcOutfit.GetSprite();
            if (self.m_mascotElementType == MascotElementType.Face) return self.m_sprite;
            return self.m_iconModule.Override ? OverrideValue<IconModule>.__f_m_value(ref self.m_iconModule).m_iconSprite : null;
        }
    }
}
