using System;
using System.Collections.Generic;
using Core.Colours;
using Core.Commands;
using Core.Managers;
using Core.UI;
using Core.UI.ColourPicker;
using Core.UI.ColourPicker.Visuals;
using Core.UI.Visuals.Prompts;
using Core.UI.Visuals.TabGroup;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States {
    // Pass par5, area "uiA": the colour picker (Core.UI.ColourPicker.*). Translated from the native disassembly
    // (annotated ISIL + objdump listings; Ghidra pseudocode for UIV_PickerElement).
    public static class P5UiAA {
        const string CP = "Core.UI.ColourPicker.Visuals.";

        // ---------------- UIV_PickerElement ----------------

        // m_cursorSpeed = 1; OnCursorMoved = new Callback(); then UIVisualBase..ctor.
        [Restores(CP + "UIV_PickerElement", ".ctor")]
        public static void PickerElement_Ctor(UIV_PickerElement self) {
            self.m_cursorSpeed = 1f;
            self.OnCursorMoved = new Callback();
        }

        [Restores(CP + "UIV_PickerElement", "get_XValue")]
        public static float PickerElement_get_XValue(UIV_PickerElement self) {
            Vector2 pos = self.m_cursor.anchoredPosition;
            return pos.x / self.RectTransform.rect.width;
        }

        [Restores(CP + "UIV_PickerElement", "get_YValue")]
        public static float PickerElement_get_YValue(UIV_PickerElement self) {
            Vector2 pos = self.m_cursor.anchoredPosition;
            return pos.y / self.RectTransform.rect.height;
        }

        // Enables the move action of the owning player when it is not enabled yet (inlined InputAction.enabled) and
        // remembers that it has to be disabled again.
        [Restores(CP + "UIV_PickerElement", "RegisterEventsInternal")]
        public static void PickerElement_RegisterEventsInternal(UIV_PickerElement self) {
            InputAction action = self.OwnerPlayer.GetAction(self.m_moveAction);
            if (!action.enabled) {
                action.Enable();
                self.m_disableActionOnDeactivate = true;
            }
        }

        [Restores(CP + "UIV_PickerElement", "DeregisterEventsInternal")]
        public static void PickerElement_DeregisterEventsInternal(UIV_PickerElement self) {
            if (self.m_disableActionOnDeactivate)
                self.OwnerPlayer.GetAction(self.m_moveAction).Disable();
            self.m_disableActionOnDeactivate = false;
        }

        // Clamp01(value) * rect.width goes to the cursor's anchored x; y is kept.
        [Restores(CP + "UIV_PickerElement", "SetValue")]
        public static void PickerElement_SetValue(UIV_PickerElement self, float a_value) {
            float value = Mathf.Clamp01(a_value);
            Vector2 pos = self.m_cursor.anchoredPosition;
            pos.x = self.RectTransform.rect.width * value;
            self.m_cursor.anchoredPosition = pos;
        }

        // Native reads the anchored position first (result unused), then the rect twice.
        [Restores(CP + "UIV_PickerElement", "SetValue")]
        public static void PickerElement_SetValue2(UIV_PickerElement self, float a_xValue, float a_yValue) {
            float xValue = Mathf.Clamp01(a_xValue);
            float yValue = Mathf.Clamp01(a_yValue);
            Vector2 pos = self.m_cursor.anchoredPosition;
            pos.x = self.RectTransform.rect.width * xValue;
            pos.y = self.RectTransform.rect.height * yValue;
            self.m_cursor.anchoredPosition = pos;
        }

        // Gamepad / keyboard movement of the cursor. Runs only while fully active (m_active == True).
        [Restores(CP + "UIV_PickerElement", "DoLateUpdateInternal")]
        public static void PickerElement_DoLateUpdateInternal(UIV_PickerElement self, float a_deltaTime) {
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True) return;
            Vector2 input = self.OwnerPlayer.GetAction(self.m_moveAction).ReadValue<Vector2>();
            float step = a_deltaTime * self.m_cursorSpeed;
            float dx = step * input.x;
            float dy = step * input.y;
            if (!self.m_allowHorizontalMovement) dx = 0f;
            if (!self.m_allowVerticalMovement) dy = 0f;
            if (Mathf.Epsilon >= Mathf.Abs(dx) && Mathf.Epsilon >= Mathf.Abs(dy)) return;
            if (self.m_allowHorizontalMovement) {
                if (self.m_allowVerticalMovement) {
                    float x = self.XValue;
                    float y = self.YValue;
                    self.SetValue(dx + x, y + dy);
                } else {
                    self.SetValue(self.XValue + dx);
                }
            }
            self.OnCursorMoved?.Invoke();
        }

        // Pointer position -> local point of this rect (camera null); each axis is clamped to the rect when movement
        // on it is allowed, else the cursor keeps its local coordinate. z is written as 0.
        [Restores(CP + "UIV_PickerElement", "SetCursorPosition")]
        public static void PickerElement_SetCursorPosition(UIV_PickerElement self, Vector2 a_eventDataPosition) {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(self.RectTransform, a_eventDataPosition, null, out Vector2 local);
            float x;
            if (!self.m_allowHorizontalMovement) {
                x = self.m_cursor.localPosition.x;
            } else {
                Rect a = self.RectTransform.rect;
                Rect b = self.RectTransform.rect;
                x = Mathf.Clamp(local.x, a.x, b.x + b.width);
            }
            float y;
            if (!self.m_allowVerticalMovement) {
                y = self.m_cursor.localPosition.y;
            } else {
                Rect a = self.RectTransform.rect;
                Rect b = self.RectTransform.rect;
                y = Mathf.Clamp(local.y, a.y, b.y + b.height);
            }
            self.m_cursor.localPosition = new Vector3(x, y, 0f);
            self.OnCursorMoved?.Invoke();
        }

        // OnDrag / OnBeginDrag / OnPointerDown share one native body: SetCursorPosition(eventData.position).
        [Restores(CP + "UIV_PickerElement", "OnDrag")]
        public static void PickerElement_OnDrag(UIV_PickerElement self, PointerEventData eventData) {
            self.SetCursorPosition(eventData.position);
        }

        [Restores(CP + "UIV_PickerElement", "OnBeginDrag")]
        public static void PickerElement_OnBeginDrag(UIV_PickerElement self, PointerEventData eventData) {
            self.SetCursorPosition(eventData.position);
        }

        // Native body is a bare return.
        [Restores(CP + "UIV_PickerElement", "OnEndDrag")]
        public static void PickerElement_OnEndDrag(UIV_PickerElement self, PointerEventData eventData) { }

        [Restores(CP + "UIV_PickerElement", "OnPointerDown")]
        public static void PickerElement_OnPointerDown(UIV_PickerElement self, PointerEventData eventData) {
            self.SetCursorPosition(eventData.position);
        }

        // ---------------- UIV_ColourPicker ----------------

        // OnChanged = new Callback(); then UIVisualBase..ctor.
        [Restores(CP + "UIV_ColourPicker", ".ctor")]
        public static void ColourPicker_Ctor(UIV_ColourPicker self) {
            self.OnChanged = new Callback();
        }

        [Restores(CP + "UIV_ColourPicker", "get_Colour")]
        public static Color ColourPicker_get_Colour(UIV_ColourPicker self) {
            return Color.HSVToRGB(self.m_h, self.m_s, self.m_v, true);
        }

        // Listens to both cursors and, the first time, gives the SV square its own material instance.
        [Restores(CP + "UIV_ColourPicker", "RegisterEventsInternal")]
        public static void ColourPicker_RegisterEventsInternal(UIV_ColourPicker self) {
            self.m_hueCursor.OnCursorMoved.AddListener(self.EVENT_OnRefresh);
            self.m_svCursor.OnCursorMoved.AddListener(self.EVENT_OnRefresh);
            if (self.m_matInst == null) {
                self.m_matInst = new Material(self.m_2DselectionImage.material);
                self.m_2DselectionImage.material = self.m_matInst;
            }
        }

        [Restores(CP + "UIV_ColourPicker", "DeregisterEventsInternal")]
        public static void ColourPicker_DeregisterEventsInternal(UIV_ColourPicker self) {
            self.m_hueCursor.OnCursorMoved.RemoveListener(self.EVENT_OnRefresh); // approx: inlined CallbackBase.RemoveListener
            self.m_svCursor.OnCursorMoved.RemoveListener(self.EVENT_OnRefresh); // approx: inlined CallbackBase.RemoveListener
        }

        // Inlined base (UIVisualBase.DisposeInternal = DeregisterTransition), then the material instance is destroyed.
        [Restores(CP + "UIV_ColourPicker", "DisposeInternal")]
        public static void ColourPicker_DisposeInternal(UIV_ColourPicker self) {
            self.DeregisterTransition();
            if (self.m_matInst != null) {
                UnityEngine.Object.Destroy(self.m_matInst);
                self.m_matInst = null;
            }
        }

        [Restores(CP + "UIV_ColourPicker", "EVENT_OnRefresh")]
        public static void ColourPicker_EVENT_OnRefresh(UIV_ColourPicker self) {
            self.m_h = self.m_hueCursor.XValue;
            self.m_s = self.m_svCursor.XValue;
            self.m_v = self.m_svCursor.YValue;
            self.RefreshColour();
            self.OnChanged.Invoke();
        }

        // Color.RGBToHSV is inlined natively (RGBToHSVHelper on the largest channel).
        [Restores(CP + "UIV_ColourPicker", "Set")]
        public static void ColourPicker_Set(UIV_ColourPicker self, Color a_color) {
            Color.RGBToHSV(a_color, out float h, out float s, out float v);
            self.m_h = h;
            self.m_hueCursor.SetValue(h);
            self.m_s = s;
            self.m_v = v;
            self.m_svCursor.SetValue(s, v);
            self.RefreshColour();
        }

        [Restores(CP + "UIV_ColourPicker", "SetHue")]
        public static void ColourPicker_SetHue(UIV_ColourPicker self, float a_value) {
            self.m_h = a_value;
            self.m_hueCursor.SetValue(a_value);
        }

        [Restores(CP + "UIV_ColourPicker", "SetSV")]
        public static void ColourPicker_SetSV(UIV_ColourPicker self, float a_satValue, float a_vibValue) {
            self.m_s = a_satValue;
            self.m_v = a_vibValue;
            self.m_svCursor.SetValue(a_satValue, a_vibValue);
        }

        // Preview image gets the current colour; the SV square's material gets the hue.
        [Restores(CP + "UIV_ColourPicker", "RefreshColour")]
        public static void ColourPicker_RefreshColour(UIV_ColourPicker self) {
            self.m_tintableImage.color = Color.HSVToRGB(self.m_h, self.m_s, self.m_v, true);
            self.m_matInst.SetFloat(Shader.PropertyToID("_ColPickParam"), self.m_h);
        }

        // ---------------- UIV_ColourPickerGroup.TabData ----------------

        [Restores(CP + "UIV_ColourPickerGroup/TabData", ".ctor")]
        public static void TabData_Ctor(UIV_ColourPickerGroup.TabData self, AssetReferenceSprite a_sprite, Color a_colour) {
            self.Sprite = a_sprite;
            self.Colour = a_colour;
        }

        // ---------------- UIV_ColourPickerGroup ----------------

        // m_cachedSpiceBinds = new List; OnPaletteAdded = new Callback<int, ColourPalette>; OnCancel = new Callback.
        [Restores(CP + "UIV_ColourPickerGroup", ".ctor")]
        public static void Group_Ctor(UIV_ColourPickerGroup self) {
            self.m_cachedSpiceBinds = new List<VisualSpiceBind>();
            self.OnPaletteAdded = new Callback<int, ColourPalette>();
            self.OnCancel = new Callback();
        }

        [Restores(CP + "UIV_ColourPickerGroup", "OnDeactivateInternal")]
        public static void Group_OnDeactivateInternal(UIV_ColourPickerGroup self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // approx: inlined UIVisualBase.OnDeactivateInternal
            self.m_cachedVisual = null;
            self.m_cachedSpiceBinds.Clear();
        }

        [Restores(CP + "UIV_ColourPickerGroup", "RegisterEventsInternal")]
        public static void Group_RegisterEventsInternal(UIV_ColourPickerGroup self) {
            self.m_colourTabs.OnTabSelected.AddListener(self.EVENT_OnTabSelected);
            self.m_colourPicker.OnChanged.AddListener(self.EVENT_OnColourChanged);
            self.m_savePrompt.OnSubmitted.AddListener(self.EVENT_OnSave);
            self.m_saveAndApplyPrompt.OnSubmitted.AddListener(self.EVENT_OnSaveAndApply);
            self.m_cancelPrompt.OnSubmitted.AddListener(self.EVENT_OnCancel);
        }

        [Restores(CP + "UIV_ColourPickerGroup", "DeregisterEventsInternal")]
        public static void Group_DeregisterEventsInternal(UIV_ColourPickerGroup self) {
            // approx: inlined CallbackBase.RemoveListener (all five lines)
            self.m_colourTabs.OnTabSelected.RemoveListener(self.EVENT_OnTabSelected);
            self.m_colourPicker.OnChanged.RemoveListener(self.EVENT_OnColourChanged);
            self.m_savePrompt.OnSubmitted.RemoveListener(self.EVENT_OnSave);
            self.m_saveAndApplyPrompt.OnSubmitted.RemoveListener(self.EVENT_OnSaveAndApply);
            self.m_cancelPrompt.OnSubmitted.RemoveListener(self.EVENT_OnCancel);
        }

        // "Save and apply" is only offered when a target actor is given.
        [Restores(CP + "UIV_ColourPickerGroup", "Set")]
        public static void Group_Set(UIV_ColourPickerGroup self, ColourPalette a_palette, int a_targetActor) {
            self.m_activePalette = a_palette;
            self.m_targetActor = a_targetActor;
            self.ActivateThisAndChildren();
            self.OnSetInternal();
            if (a_targetActor > 0) self.m_saveAndApplyPrompt.Activate(true);
            else self.m_saveAndApplyPrompt.Deactivate(true);
        }

        [Restores(CP + "UIV_ColourPickerGroup", "Set")]
        public static void Group_Set3(UIV_ColourPickerGroup self, ColourPalette a_palette, int a_target, VisualSpiceBind.SpiceBindMapping a_mapping) {
            self.m_activePalette = a_palette;
            self.m_targetMapping = a_mapping;
            self.m_targetActor = a_target;
            self.ActivateThisAndChildren();
            self.OnSetInternal();
            if (a_target > 0) self.m_saveAndApplyPrompt.Activate(true);
            else self.m_saveAndApplyPrompt.Deactivate(true);
        }

        // One tab per palette colour (all with m_tabImage), first tab selected, picker set to colour 1.
        [Restores(CP + "UIV_ColourPickerGroup", "OnSetInternal")]
        public static void Group_OnSetInternal(UIV_ColourPickerGroup self) {
            self.m_colourTabs.ClearTabs(false); // approx: inlined UIV_TabGroup.ClearTabs (ReturnAllChildren + RefreshPrompts)
            self.m_colourTabs.AddTab(new UIV_ColourPickerGroup.TabData(self.m_tabImage, (Color)ColourPalette.__f_m_colour1(ref self.m_activePalette)));
            self.m_colourTabs.AddTab(new UIV_ColourPickerGroup.TabData(self.m_tabImage, (Color)ColourPalette.__f_m_colour2(ref self.m_activePalette)));
            self.m_colourTabs.AddTab(new UIV_ColourPickerGroup.TabData(self.m_tabImage, (Color)ColourPalette.__f_m_colour3(ref self.m_activePalette)));
            self.m_colourTabs.SetTab(0);
            self.m_colourPicker.Set((Color)ColourPalette.__f_m_colour1(ref self.m_activePalette));
        }

        // Interface call IBaseData.get_Colour on the tab data.
        [Restores(CP + "UIV_ColourPickerGroup", "EVENT_OnTabSelected")]
        public static void Group_EVENT_OnTabSelected(UIV_ColourPickerGroup self, int a_arg1, UIV_Tab.IBaseData a_arg2) {
            UIV_ColourPicker picker = self.m_colourPicker;
            picker.Set(a_arg2.Colour);
        }

        // Writes the picker colour (inlined UIV_ColourPicker.get_Colour) into the current tab's data.
        [Restores(CP + "UIV_ColourPickerGroup", "EVENT_OnColourChanged")]
        public static void Group_EVENT_OnColourChanged(UIV_ColourPickerGroup self) {
            UIV_TabGroup tabs = self.m_colourTabs;
            if (tabs.m_currentIndex < 0 || tabs.m_currentIndex >= tabs.m_tabs.Count) return;
            UIV_ColourPickerGroup.TabData data = tabs.GetCurrentTabData<UIV_ColourPickerGroup.TabData>();
            UIV_ColourPicker picker = self.m_colourPicker;
            data.Colour = Color.HSVToRGB(picker.m_h, picker.m_s, picker.m_v, true);
            self.m_colourTabs.RefreshTabs();
            if (self.m_targetActor > 0) self.RefreshActor();
        }

        [Restores(CP + "UIV_ColourPickerGroup", "EVENT_OnCancel")]
        public static void Group_EVENT_OnCancel(UIV_ColourPickerGroup self, UIV_Prompt a_obj) {
            self.TryRevert();
            self.OnCancel.Invoke();
        }

        [Restores(CP + "UIV_ColourPickerGroup", "CancelPicker")]
        public static void Group_CancelPicker(UIV_ColourPickerGroup self) {
            self.TryRevert();
        }

        [Restores(CP + "UIV_ColourPickerGroup", "EVENT_OnSave")]
        public static void Group_EVENT_OnSave(UIV_ColourPickerGroup self, UIV_Prompt a_obj) {
            self.TryRevert();
            self.OnPaletteAdded.Invoke(self.OwnerActorId, self.GetPalette());
        }

        // Applies the palette to the target through the build command (no revert), then reports it as added.
        [Restores(CP + "UIV_ColourPickerGroup", "EVENT_OnSaveAndApply")]
        public static void Group_EVENT_OnSaveAndApply(UIV_ColourPickerGroup self, UIV_Prompt a_obj) {
            ColourPalette palette = self.GetPalette();
            CMD_Build_Colour.Run(self.OwnerActorId, self.m_targetActor, palette, self.m_targetMapping);
            self.OnPaletteAdded.Invoke(self.OwnerActorId, palette);
        }

        // The three tab colours as a palette (castclass on each tab data; the ColourPalette(Color x3) ctor is inlined).
        [Restores(CP + "UIV_ColourPickerGroup", "GetPalette")]
        public static ColourPalette Group_GetPalette(UIV_ColourPickerGroup self) {
            Color c1 = ((UIV_ColourPickerGroup.TabData)self.m_colourTabs.GetDataWithIndex(0)).Colour;
            Color c2 = ((UIV_ColourPickerGroup.TabData)self.m_colourTabs.GetDataWithIndex(1)).Colour;
            Color c3 = ((UIV_ColourPickerGroup.TabData)self.m_colourTabs.GetDataWithIndex(2)).Colour;
            return new ColourPalette(c1, c2, c3); // approx: inlined ColourPalette..ctor(Color, Color, Color)
        }

        // Puts every cached spice bind of the previewed actor back to its own seeds.
        [Restores(CP + "UIV_ColourPickerGroup", "TryRevert")]
        public static void Group_TryRevert(UIV_ColourPickerGroup self) {
            if (self.m_cachedVisual == null) return;
            foreach (VisualSpiceBind bind in self.m_cachedSpiceBinds) {
                bind.ResetRotations();
                bind.ResetDecorations();
                if (!bind.m_isGhostCreate) {
                    bind.ShowDecorationElements(bind.SpiceSeed);
                    bind.RandomiseRotations(bind.SpiceSeed);
                }
                bind.EvaluateMaterialParams(bind.MaterialSeed);
            }
        }

        // Live preview: forces the edited palette on every spice bind of the target's visual.
        [Restores(CP + "UIV_ColourPickerGroup", "RefreshActor")]
        public static void Group_RefreshActor(UIV_ColourPickerGroup self) {
            self.TryCacheVisual(); // approx: inlined TryCacheVisual (same statements)
            foreach (VisualSpiceBind bind in self.m_cachedSpiceBinds) {
                VisualSpiceBind.SpiceBindMapping mapping = self.m_targetMapping;
                bind.ForcePalette(mapping, self.GetPalette());
            }
        }

        [Restores(CP + "UIV_ColourPickerGroup", "TryCacheVisual")]
        public static void Group_TryCacheVisual(UIV_ColourPickerGroup self) {
            if (self.m_cachedVisual != null && self.m_cachedVisual.Id == self.m_targetActor) return;
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)
                && visuals.TryGetVisualForActor(self.m_targetActor, out self.m_cachedVisual))
                self.m_cachedVisual.GetComponentsInChildren<VisualSpiceBind>(true, self.m_cachedSpiceBinds);
        }

        // ---------------- UIMenu_ColourPicker ----------------

        [Restores("Core.UI.ColourPicker.UIMenu_ColourPicker", "Set")]
        public static void Menu_Set(UIMenu_ColourPicker self, ColourPalette a_palette) {
            self.m_group.Set(a_palette, -1); // approx: inlined UIV_ColourPickerGroup.Set(palette, -1)
        }
    }
}
