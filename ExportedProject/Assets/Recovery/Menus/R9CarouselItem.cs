using System;
using Core.Colours;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.UI.Components;
using Core.UI.Selectables;
using Core.UI.Style;
using Core.UI.Visuals;
using Core.UI.Visuals.Carousel;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace GGT.Recovery.Menus {
    // Core.UI.Visuals.Carousel.UIV_CarouselItem (pass 9, area carousel).
    public static class R9CarouselItem {
        const string T = "Core.UI.Visuals.Carousel.UIV_CarouselItem";

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_CarouselItem self) {
            // native: only the UIV_ButtonWrapper base constructor
        }

        [Restores(T, "OnReturnToPoolInternal")]
        public static void OnReturnToPoolInternal(UIV_CarouselItem self) {
            self.__base_OnReturnToPoolInternal();
            UIS_Button.__bf_BlockRightClick(self.Button) = false;
            self.m_hasApplied = false;
        }

        [Restores(T, "Set")]
        public static void Set(UIV_CarouselItem self, UIV_CarouselMenu a_menu, LocalizedString a_text, AssetReferenceSprite a_addressableSprite, int a_index) {
            UIS_Button.__bf_BlockRightClick(self.Button) = true;
            self.SetMore(false);
            self.m_unseen.gameObject.SetActive(false);
            self.m_menu = a_menu;
            self.m_index = a_index;
            AssetReferenceSprite subIcon = a_menu.HasSubIcon(a_index);
            bool isAdd = a_menu.IsAddItem(a_index);
            if (subIcon == null) {
                self.m_subIconImage.StateHide();
            } else {
                self.m_subIconImage.Load(subIcon);
                UIC_AddressableImage sub = self.m_subIconImage;
                Color subColour = a_menu.GetSubIconColour(a_index);
                // inlined UIC_AddressableImage.SetColour
                if (!sub.m_startingColorCached) {
                    Color start = sub.Image.color;
                    sub.m_startingColorCached = true;
                    sub.m_startingColor = start;
                }
                sub.Image.color = subColour;
            }
            if (!isAdd) {
                if (a_addressableSprite != null) {
                    self.m_iconImage.SetSprite(a_addressableSprite);
                } else if (!a_menu.HasItemColourPalette(a_index)) {
                    self.m_iconImage.HideAll();
                } else {
                    ColourPalette palette = a_menu.GetItemColourPalette(a_index);
                    UIV_CommonIcon icon = self.m_iconImage;
                    // inlined Color32 -> Color conversions (each channel / 255f)
                    Color c1 = ColourPalette.__f_m_colour1(ref palette);
                    Color c2 = ColourPalette.__f_m_colour2(ref palette);
                    Color c3 = ColourPalette.__f_m_colour3(ref palette);
                    icon.SetPalette(c1, c2, c3);
                }
            } else if (self.m_zoneAddSprite == null) {
                self.m_iconImage.HideAll();
            } else {
                self.m_iconImage.SetSprite(self.m_zoneAddSprite);
            }
            if (self.m_label != null) {
                // inlined LocalizedTextComponent.Set(a_text, ELocalPlayerId.None)
                LocalizedTextComponent label = self.m_label;
                label.m_ownerIdentifier = ELocalPlayerId.None;
                label.m_text.Set(a_text);
                label.RefreshText();
                self.m_label.Label.color = new Color(1f, 1f, 1f, 1f);
            }
            self.m_dirty = true;
        }

        [Restores(T, "Set")]
        public static void Set(UIV_CarouselItem self, Color a_colour) {
            if (self.m_label != null)
                self.m_label.Label.color = a_colour;
            self.m_dirty = true;
        }

        [Restores(T, "Set")]
        public static void Set(UIV_CarouselItem self, int a_quantity) {
            self.m_tally.Set(a_quantity);
            self.m_dirty = true;
        }

        [Restores(T, "RefreshIfDirty")]
        public static void RefreshIfDirty(UIV_CarouselItem self) {
            if (self.m_dirty) {
                self.m_dirty = false;
                self.Refresh();
            }
        }

        [Restores(T, "SetMore")]
        public static void SetMore(UIV_CarouselItem self, bool a_state) {
            if (self.m_moreBackingReplace != null) {
                self.m_backing.gameObject.SetActive(!a_state);
                self.m_moreBackingReplace.gameObject.SetActive(a_state);
                self.Button.targetGraphic = a_state ? self.m_moreBackingReplace : self.m_backing;
                if (!a_state) {
                    self.SetToggleAndHighlight(self.m_defaultToggle, self.m_defaultHighlight);
                    return;
                }
                self.SetToggleAndHighlight(self.m_stackToggle, self.m_stackHighlight);
            } else {
                self.m_backing.gameObject.SetActive(true);
                if (!a_state)
                    return;
            }
            // inlined UIV_NotifyTally.Tint(m_moreBackingColor)
            UIV_NotifyTally tally = self.m_tally;
            Color tint = self.m_moreBackingColor;
            if (tally.m_tintableImage != null)
                tally.m_tintableImage.color = tint;
            ColorBlock colours = self.Button.colors;
            colours.normalColor = self.m_moreBackingColor;
            self.Button.colors = colours;
        }

        [Restores(T, "Refresh")]
        public static void Refresh(UIV_CarouselItem self) {
            UIV_CarouselItem.EVisualState state = self.m_menu.GetItemState(self.m_index);
            UIStyleProperty<UIStyleProperty_Button.Style>.Ref styleRef;
            switch (state) {
                case UIV_CarouselItem.EVisualState.Valid: styleRef = self.m_defaultButtonStyle; break;
                case UIV_CarouselItem.EVisualState.Invalid: styleRef = self.m_invalidButtonStyle; break;
                case UIV_CarouselItem.EVisualState.Disabled: styleRef = self.m_disabledButtonStyle; break;
                default: throw new ArgumentOutOfRangeException();
            }
            self.m_iconImage.SetGrayscale(state == UIV_CarouselItem.EVisualState.Disabled);
            if (styleRef.TryGetValue(out UIStyleProperty_Button.Style style)) {
                if (!self.m_hasApplied) {
                    UIS_Button button = self.Button;
                    // inlined UIStyleProperty_Button.Style.Colours_Immediate (same block, fadeDuration 0)
                    ColorBlock immediate = style.Colours;
                    immediate.fadeDuration = 0f;
                    button.colors = immediate;
                    self.m_hasApplied = true;
                }
                self.Button.colors = style.Colours;
            }
            self.SetMore(self.m_menu.ShowMore(self.m_index));
            self.RefreshSeenState(self.m_index);
        }

        [Restores(T, "RefreshSeenState")]
        public static void RefreshSeenState(UIV_CarouselItem self, int a_index) {
            GameObject unseen = self.m_unseen.gameObject;
            bool seen = self.m_menu.IsSeen(a_index);
            unseen.SetActive(!seen);
        }
    }
}
