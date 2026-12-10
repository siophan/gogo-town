using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Colours;
using Core.GameData;
using Core.Localization;
using Core.Managers;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals.Prompts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // InventoryMode_Paint leftovers of pass 7 (ISIL InventoryMode_Paint*.txt + objdis).
    // Fields: +0x48 m_wallpaperRaycast, +0x50 m_paintRaycast, +0x58 m_paletteItems, +0x60 m_mode, +0x64 m_activeIndex,
    // +0x70 m_validationMode, +0x78 m_paintPromptsNoTarget, +0x80 m_paintPrompts, +0x88 m_wallpaperPrompts.
    // PaletteItem: +0x38 m_value (ColourPalette), +0x48 m_mode.
    public static class R8InvRestPaint {
        const string P = "Core.UI.Inventory.Modes.InventoryMode_Paint";
        const string PIT = "Core.UI.Inventory.Modes.InventoryMode_Paint/Item`1";
        const string PM = "Core.UI.Inventory.Modes.InventoryMode_Paint/MaterialItem";
        const string PP = "Core.UI.Inventory.Modes.InventoryMode_Paint/PaletteItem";
        const string PS = "Core.UI.Inventory.Modes.InventoryMode_Paint/SectionItem";

        // ---------------- item constructors (native: base .ctor only) ----------------

        [Restores(PIT, ".ctor")]
        public static void ItemT_Ctor<T>(InventoryMode_Paint.Item<T> self) {
            // native: base .ctor only
        }

        [Restores(PM, ".ctor")]
        public static void MaterialItem_Ctor(InventoryMode_Paint.MaterialItem self) {
            // native: base .ctor only
        }

        [Restores(PP, ".ctor")]
        public static void PaletteItem_Ctor(InventoryMode_Paint.PaletteItem self) {
            // native: base .ctor only
        }

        [Restores(PS, ".ctor")]
        public static void SectionItem_Ctor(InventoryMode_Paint.SectionItem self) {
            // native: base .ctor only
        }

        // ---------------- InventoryMode_Paint ----------------

        [Restores(P, "get_TargetName")]
        public static LocalizedString get_TargetName(InventoryMode_Paint self) {
            if (self.m_validationMode == null || self.m_validationMode.m_actorId <= 0) return LocalizedString.Empty;
            int actorId = self.m_validationMode.m_actorId;
            if (self.m_mode != InventoryMode_Paint.EMode.Material) return ActorUtils.GetActorName(actorId, false);
            WallpaperSO wallpaper = CustomisationComponent.GetWallpaper(actorId, self.m_validationMode.m_mapping);
            if (wallpaper != null) return wallpaper.m_displayName;
            return LocalizedString.Empty;
        }

        static string ColourTag(Color32 a_colour, string a_symbol) {
            return "<color=#" + ColorUtility.ToHtmlStringRGB((Color)a_colour) + a_symbol;
        }

        [Restores(P, "RefreshPrompt")]
        public static void RefreshPrompt(InventoryMode_Paint self, UIV_PromptGroup a_group) {
            ActorRaycastTargets raycast;
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section:
                    a_group.Clear();
                    return;
                case InventoryMode_Paint.EMode.Palette: {
                    if (self.m_paintPrompts == null) {
                        self.m_paintPrompts = new UIV_Prompt.Data[4];
                        self.m_paintPrompts[0] = self.Inventory.m_colourDropDef;
                        self.m_paintPrompts[1] = self.Inventory.m_colourPickerPrompt;
                        self.m_paintPrompts[2] = self.Inventory.m_toggleHighlightPrompt;
                        self.m_paintPrompts[3] = self.Inventory.m_cycleColourDef;
                    }
                    if (self.m_validationMode.m_actorId <= 0) {
                        if (self.m_paintPromptsNoTarget == null) {
                            self.m_paintPromptsNoTarget = new UIV_Prompt.Data[3];
                            self.m_paintPromptsNoTarget[0] = self.Inventory.m_colourPickerNoTargetPrompt;
                            self.m_paintPromptsNoTarget[1] = self.Inventory.m_toggleHighlightPrompt;
                            self.m_paintPromptsNoTarget[2] = self.Inventory.m_cycleColourDef;
                        }
                        a_group.Set(self.m_paintPromptsNoTarget);
                        return;
                    }
                    if (!CustomisationHelper.TryGetColourFromVisual(self.m_validationMode.m_actorId, self.m_validationMode.m_mapping, false, out ColourPalette palette)) {
                        self.m_paintPrompts[0].Label.SetParameter("c1", string.Empty);
                        self.m_paintPrompts[0].Label.SetParameter("c2", string.Empty);
                        self.m_paintPrompts[0].Label.SetParameter("c3", string.Empty);
                    } else {
                        string c1 = ColourTag(ColourPalette.__f_m_colour1(ref palette), ">❶</color>");
                        string c2 = ColourTag(ColourPalette.__f_m_colour2(ref palette), ">❷</color>");
                        string c3 = ColourTag(ColourPalette.__f_m_colour3(ref palette), ">❸</color>");
                        self.m_paintPrompts[0].Label.SetParameter("c1", c1);
                        self.m_paintPrompts[0].Label.SetParameter("c2", c2);
                        self.m_paintPrompts[0].Label.SetParameter("c3", c3);
                    }
                    self.m_paintPrompts[1].Label.SetParameter("target", self.TargetName);
                    a_group.Set(self.m_paintPrompts);
                    raycast = self.m_paintRaycast;
                    break;
                }
                case InventoryMode_Paint.EMode.Material:
                    if (self.m_wallpaperPrompts == null) {
                        self.m_wallpaperPrompts = new UIV_Prompt.Data[1];
                        self.m_wallpaperPrompts[0] = self.Inventory.m_wallpaperDropDef;
                    }
                    if (self.m_validationMode.m_actorId <= 0) {
                        a_group.Clear();
                        return;
                    }
                    self.m_wallpaperPrompts[0].Label.SetParameter("WALLPAPER", self.TargetName);
                    a_group.Set(self.m_wallpaperPrompts);
                    raycast = self.m_wallpaperRaycast;
                    break;
                default:
                    return;
            }
            if (!raycast.CanCycleTargets) return;
            UIV_Prompt.Data cycle = self.Inventory.m_cycleTargetDef;
            if (a_group.HasPrompt(cycle)) return;
            a_group.AddPrompt(cycle);
            a_group.Reposition(a_group.m_activePrompts);
        }

        [Restores(P, "INPUT_CycleColours")]
        public static bool INPUT_CycleColours(InventoryMode_Paint self, InputAction.CallbackContext a_context) {
            if (self.m_mode != InventoryMode_Paint.EMode.Palette) return false;
            bool fullRefresh = false;
            if (self.m_mode != InventoryMode_Paint.EMode.Section && self.TryPickColour(out fullRefresh)) {
                if (fullRefresh) {
                    self.Return(self.m_paletteItems, InventoryMode_Paint.s_paletteItemCache);
                    self.BuildPalettes();
                    self.m_activeIndex = 0;
                }
                self.Inventory.RefreshCarousel();
            }
            if (!(self.GetItem(self.m_activeIndex) is InventoryMode_Paint.PaletteItem item)) return false;
            ColourPalette current = item.m_value;
            ColourPalette cycled = current.CycleColours(); // inlined in native
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ColourPaletteHistory history)) {
                int index = history.PaletteHistory.IndexOf(current);
                if (index != -1) history.PaletteHistory[index] = cycled;
            }
            // Inlined Item<ColourPalette>.Set(this, cycled).
            item.m_mode = self;
            item.m_value = cycled;
            UIV_Inventory inventory = self.Inventory;
            inventory.m_carousel.RefreshItems();
            inventory.m_jumpToZonePrompt.Deactivate(true);
            inventory.m_showZonePropsPrompt.Deactivate(true);
            self.TryApplyPalette();
            return true;
        }

        [Restores(P, "INPUT_OnColourPickerPrompt")]
        public static bool INPUT_OnColourPickerPrompt(InventoryMode_Paint self, InputAction.CallbackContext a_context) {
            if (self.m_mode != InventoryMode_Paint.EMode.Palette) return false;
            if (self.Inventory.m_colourPicker.IsActive()) return false;
            if (self.m_validationMode.m_actorId > 0
                && !Core.Actors.DisabledActors.CanSelectInBuildMode(self.m_validationMode.m_actorId, -1, true)) return false;
            // Inlined UIV_Inventory.PauseInventory().
            UIV_Inventory inventory = self.Inventory;
            if (!inventory.Paused) {
                UIV_Inventory.__bf_Paused(inventory) = true;
                inventory.m_carousel.Deactivate(true);
                inventory.m_carouselContainer.SetActive(false);
                inventory.m_promptGroup.gameObject.SetActive(false);
                inventory.m_bottomRightPrompts.gameObject.SetActive(false);
                (inventory.m_parent as UIMenu_PlaceStructure).m_cameraSolver.PauseInput(true);
            }
            int target = self.m_validationMode.m_actorId;
            var mapping = self.m_validationMode.m_mapping;
            if (!CustomisationHelper.TryGetColourFromVisual(target, mapping, false, out ColourPalette palette)) {
                if (!(self.GetItem(self.m_activeIndex) is InventoryMode_Paint.PaletteItem item)) return false;
                palette = item.m_value;
                target = -1;
            }
            // Inlined UIV_ColourPickerGroup.Set(palette, target, mapping).
            var picker = self.Inventory.m_colourPicker;
            picker.m_activePalette = palette;
            picker.m_targetActor = target;
            picker.m_targetMapping = mapping;
            picker.ActivateThisAndChildren();
            picker.OnSetInternal();
            if (target > 0) picker.m_saveAndApplyPrompt.Activate(true);
            else picker.m_saveAndApplyPrompt.Deactivate(true);
            self.m_validationMode.m_isActiveSelection = true;
            self.m_validationMode.SetBounds();
            return true;
        }
    }
}
