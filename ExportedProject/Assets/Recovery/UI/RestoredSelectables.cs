using System;
using System.Reflection;
using System.Reflection.Emit;
using Core.Audio;
using Core.Common;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using Core.UI;
using Core.UI.Selectables;
using Core.UI.Selectables.Handlers;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.UI {
    // Buttons and other selectables (Core.UI.Selectables, UIVisualButton, UIComponentBase), translated
    // from native code (Recovery/isil-annotated/UIS_*.txt, UISelectableHandler.txt, Transition*Handler.txt,
    // UIVisualButton.txt, UIComponentBase.txt).
    //
    // The native code inlines UnityEngine.UI.Selectable's protected handlers (for example
    // "hasSelection = true; EvaluateAndTransitionToSelectionState();" is Selectable.OnSelect). Those
    // members are protected, so the translations call the base implementation through the generated
    // __base_X thunks instead, which runs the same code.
    public static class RestoredSelectables {
        static UIManager UI => SingletonManager<UIManager>.Instance;

        // ---- Core.Common.OverrideValue<T> --------------------------------------------------------

        [Restores("Core.Common.OverrideValue`1", "GetOrElse")]
        public static T GetOrElse<T>(ref OverrideValue<T> self, T a_default) =>
            self.Override ? OverrideValue<T>.__f_m_value(ref self) : a_default;

        // ---- Core.UI.Selectables.UIS_Selectable --------------------------------------------------

        [Restores("Core.UI.Selectables.UIS_Selectable", ".ctor")]
        public static void SelectableCtor(UIS_Selectable self) {
            self.OnSelected = new Callback<UIS_Selectable, bool>();
            self.OnSubmitted = new Callback<UIS_Selectable>();
        }

        // Native code only clears OnSelected.
        [Restores("Core.UI.Selectables.UIS_Selectable", "RemoveAllCallbacks")]
        public static void SelectableRemoveAllCallbacks(UIS_Selectable self) => self.OnSelected.Clear();

        [Restores("Core.UI.Selectables.UIS_Selectable", "OnSubmit")]
        public static void SelectableOnSubmit(UIS_Selectable self, BaseEventData eventData) => self.OnSubmitted?.Invoke(self);

        [Restores("Core.UI.Selectables.UIS_Selectable", "OnSelect")]
        public static void SelectableOnSelect(UIS_Selectable self, BaseEventData eventData) {
            self.__base_OnSelect(eventData);
            self.OnSelected?.Invoke(self, true);
        }

        [Restores("Core.UI.Selectables.UIS_Selectable", "OnDeselect")]
        public static void SelectableOnDeselect(UIS_Selectable self, BaseEventData eventData) {
            self.__base_OnDeselect(eventData);
            self.OnSelected?.Invoke(self, false);
        }

        // ---- Core.UI.Selectables.UIS_Button ------------------------------------------------------

        [Restores("Core.UI.Selectables.UIS_Button", ".ctor")]
        public static void ButtonCtor(UIS_Button self) {
            self.OnSubmitted = new Callback<UIS_Button>();
            self.OnSelected = new Callback<UIS_Button, bool>();
            self.OnHoverIn = new Callback<UIS_Button>();
            self.OnHoverOut = new Callback<UIS_Button>();
            self.OnHover = new Callback<UIS_Button, bool>();
            self.OnDown = new Callback<UIS_Button, bool>();
        }

        [Restores("Core.UI.Selectables.UIS_Button", "get_Visible")]
        public static bool get_Visible(UIS_Button self) => self.m_visual == null || self.m_visual.m_active == TState.True;

        // Moves the highlight image. The new one starts fully shown only if the old one was.
        [Restores("Core.UI.Selectables.UIS_Button", "SetHighlight")]
        public static void SetHighlight(UIS_Button self, Image a_image) {
            bool wasShown = false;
            if (self.m_highlightTarget != null) {
                var color = self.m_highlightTarget.color;
                wasShown = Mathf.Approximately(color.a, 1f);
                color.a = 0f;
                self.m_highlightTarget.color = color;
                self.m_highlightTarget.gameObject.SetActive(false);
            }
            self.m_highlightTarget = a_image;
            if (self.m_highlightTarget != null) {
                var color = self.m_highlightTarget.color;
                color.a = wasShown ? 1f : 0f;
                self.m_highlightTarget.color = color;
                self.m_highlightTarget.gameObject.SetActive(true);
            }
        }

        [Restores("Core.UI.Selectables.UIS_Button", "RemoveAllCallbacks")]
        public static void ButtonRemoveAllCallbacks(UIS_Button self) {
            UIS_Button.__bf_BlockRightClick(self) = false;
            self.OnSubmitted.Clear();
            self.OnSelected.Clear();
            self.OnHoverIn.Clear();
            self.OnHoverOut.Clear();
            self.OnHover.Clear();
            self.OnDown.Clear();
            self.ResetHighlight();
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnPointerClick")]
        public static void OnPointerClick(UIS_Button self, PointerEventData a_eventData) {
            if (self.BlockRightClick && a_eventData.button == PointerEventData.InputButton.Right) return;
            self.OnSubmit(a_eventData);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnPointerEnter")]
        public static void OnPointerEnter(UIS_Button self, PointerEventData a_eventData) {
            if (!self.Visible || !self.interactable) return;
            self.__base_OnPointerEnter(a_eventData);
            if (self.m_triggerButtonAudio && self.m_visual != null)
                UIS_Button.TriggerHoverAudio(self.m_visual.OwnerPlayer, self.m_hoverAudioOverride);
            self.OnHover?.Invoke(self, true);
            self.OnHoverIn?.Invoke(self);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnPointerExit")]
        public static void OnPointerExit(UIS_Button self, PointerEventData a_eventData) {
            if (!self.Visible) return;
            self.__base_OnPointerExit(a_eventData);
            self.OnHover?.Invoke(self, false);
            self.OnHoverOut?.Invoke(self);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnPointerDown")]
        public static void OnPointerDown(UIS_Button self, PointerEventData eventData) {
            self.__base_OnPointerDown(eventData);
            UIS_Button.__bf_IsDown(self) = true;
            self.OnDown?.Invoke(self, true);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnPointerUp")]
        public static void OnPointerUp(UIS_Button self, PointerEventData eventData) {
            self.__base_OnPointerUp(eventData);
            UIS_Button.__bf_IsDown(self) = false;
            self.OnDown?.Invoke(self, false);
        }

        // Select audio uses the hover override, as in the native code.
        [Restores("Core.UI.Selectables.UIS_Button", "OnSelect")]
        public static void ButtonOnSelect(UIS_Button self, BaseEventData eventData) {
            self.__base_OnSelect(eventData);
            self.m_selTimer = 0f;
            if (self.m_triggerButtonAudio && self.m_visual != null)
                UIS_Button.TriggerSelectAudio(self.gameObject, self.m_visual.OwnerPlayer, self.m_hoverAudioOverride);
            self.OnSelected?.Invoke(self, true);
            self.OnHover?.Invoke(self, true);
            self.OnHoverIn?.Invoke(self);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnDeselect")]
        public static void ButtonOnDeselect(UIS_Button self, BaseEventData eventData) {
            self.__base_OnDeselect(eventData);
            self.OnSelected?.Invoke(self, false);
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnSubmit")]
        public static void ButtonOnSubmit(UIS_Button self, BaseEventData a_eventData) => self.TriggerOnSubmit();

        [Restores("Core.UI.Selectables.UIS_Button", "TriggerOnSubmit")]
        public static void TriggerOnSubmit(UIS_Button self) {
            if (!self.Visible) return;
            if (self.m_triggerButtonAudio) {
                var ui = UI;
                ui.PlaySound(self.m_submitAudioOverride.GetOrElse(ui.m_submitAudio));
            }
            self.OnSubmitted?.Invoke(self);
            self.OnSubmitInternal();
        }

        [Restores("Core.UI.Selectables.UIS_Button", "OnEnable")]
        public static void ButtonOnEnable(UIS_Button self) {
            self.__base_OnEnable();
            self.ResetHighlight();
        }

        // Fades the highlight in while the button is highlighted or selected.
        [Restores("Core.UI.Selectables.UIS_Button", "LateUpdate")]
        public static void LateUpdate(UIS_Button self) {
            float timer = 0f;
            if (self.interactable) {
                int state = SelectableAccess.CurrentSelectionState(self);
                if (state == SelectableAccess.Selected || state == SelectableAccess.Highlighted)
                    timer = Time.unscaledDeltaTime / self.colors.fadeDuration + self.m_selTimer;
            }
            self.m_selTimer = timer;
            float alpha = timer < 0f ? 0f : (timer > 1f ? 1f : timer);
            if (self.m_highlightTarget != null) {
                var color = self.m_highlightTarget.color;
                color.a = alpha;
                self.m_highlightTarget.color = color;
            }
        }

        [Restores("Core.UI.Selectables.UIS_Button", "ResetHighlight")]
        public static void ResetHighlight(UIS_Button self) {
            self.m_selTimer = 0f;
            if (self.m_highlightTarget != null) {
                var color = self.m_highlightTarget.color;
                color.a = 0f;
                self.m_highlightTarget.color = color;
            }
        }

        // Hover audio plays for the mouse only.
        [Restores("Core.UI.Selectables.UIS_Button", "TriggerHoverAudio")]
        public static void TriggerHoverAudio(PlayerWrapper_Local a_wrapper, OverrideValue<SoundData> a_overrideAudio) {
            if (a_wrapper.ActiveControllerType != InputManager.EControlType.MKB) return;
            var ui = UI;
            ui.PlaySound(a_overrideAudio.GetOrElse(ui.m_hoverAudio));
        }

        // Select audio plays for controllers only, and not for the first selection of a menu.
        [Restores("Core.UI.Selectables.UIS_Button", "TriggerSelectAudio")]
        public static void TriggerSelectAudio(GameObject a_source, PlayerWrapper_Local a_wrapper, OverrideValue<SoundData> a_overrideAudio) {
            if (a_wrapper.ActiveControllerType != InputManager.EControlType.Controller) return;
            if (SingletonManager<SelectionManager>.Instance.Get(a_wrapper.LocalId).IsFirstSelection(a_source)) return;
            var ui = UI;
            ui.PlaySound(a_overrideAudio.GetOrElse(ui.m_hoverAudio));
        }

        // ---- Core.UI.UIComponentBase --------------------------------------------------------------

        [Restores("Core.UI.UIComponentBase", ".ctor")]
        public static void ComponentBaseCtor(UIComponentBase self) {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        [Restores("Core.UI.UIComponentBase", "OnEnableInternal")]
        public static void ComponentOnEnableInternal(UIComponentBase self) {
            if (self.m_activateOnEnable) self.Activate(true);
        }

        [Restores("Core.UI.UIComponentBase", "OnDisableInternal")]
        public static void ComponentOnDisableInternal(UIComponentBase self) {
            if (self.m_deactivateOnDisable) self.Deactivate(true);
        }

        // ---- Core.UI.Selectables.UISelectableHandler ---------------------------------------------
        // Drives a visual reaction (OnSelected) from the selection system, and optionally from mouse
        // hover on the bound buttons.

        [Restores("Core.UI.Selectables.UISelectableHandler", ".ctor")]
        public static void HandlerCtor(UISelectableHandler self) => ComponentBaseCtor(self);

        [Restores("Core.UI.Selectables.UISelectableHandler", "OnEnableInternal")]
        public static void HandlerOnEnableInternal(UISelectableHandler self) {
            self.__base_OnEnableInternal();
            var manager = SingletonManager<SelectionManager>.Instance;
            manager.OnSelectionChanged.AddListener(self.OnSelectionChanged);
            var module = SingletonManager<SelectionManager>.Instance.Get(self.OwnerPlayerId).ActiveModule;
            bool selected = self.IsMatch(module != null ? module.CurrentSelectedObject : null);
            UISelectableHandler.__bf_IsSelected(self) = selected;
            self.OnSelected(selected);
            self.Bind();
        }

        [Restores("Core.UI.Selectables.UISelectableHandler", "OnDisableInternal")]
        public static void HandlerOnDisableInternal(UISelectableHandler self) {
            self.__base_OnDisableInternal();
            if (self.IsSelected) {
                UISelectableHandler.__bf_IsSelected(self) = false;
                self.OnSelected(false);
            }
            SingletonManager<SelectionManager>.Instance.OnSelectionChanged.RemoveListener(self.OnSelectionChanged);
            self.ClearBinds();
        }

        // The player id is ignored by the native code.
        [Restores("Core.UI.Selectables.UISelectableHandler", "OnSelectionChanged")]
        public static void HandlerOnSelectionChanged(UISelectableHandler self, ELocalPlayerId a_playerId, GameObject a_prev, GameObject a_new) =>
            SetIfChanged(self, self.IsMatch(a_new));

        [Restores("Core.UI.Selectables.UISelectableHandler", "Bind")]
        public static void HandlerBind(UISelectableHandler self) {
            if (!self.m_reactToMouseHover) return;
            foreach (var selectable in self.m_selectables)
                if (selectable is UIS_Button button) button.OnHover.AddListener(self.EVENT_OnHover);
        }

        [Restores("Core.UI.Selectables.UISelectableHandler", "ClearBinds")]
        public static void HandlerClearBinds(UISelectableHandler self) {
            if (!self.m_reactToMouseHover) return;
            foreach (var selectable in self.m_selectables)
                if (selectable is UIS_Button button) button.OnHover.RemoveListener(self.EVENT_OnHover);
        }

        [Restores("Core.UI.Selectables.UISelectableHandler", "EVENT_OnHover")]
        public static void HandlerOnHover(UISelectableHandler self, UIS_Button a_arg1, bool a_arg2) => SetIfChanged(self, a_arg2);

        [Restores("Core.UI.Selectables.UISelectableHandler", "IsMatch")]
        public static bool HandlerIsMatch(UISelectableHandler self, GameObject a_selectable) {
            foreach (var selectable in self.m_selectables)
                if (selectable.gameObject == a_selectable) return true;
            return false;
        }

        [Restores("Core.UI.Selectables.UISelectableHandler", "SetSelected")]
        public static void HandlerSetSelected(UISelectableHandler self, bool isSelected, bool force) {
            if (!force && self.IsSelected == isSelected) return;
            UISelectableHandler.__bf_IsSelected(self) = isSelected;
            self.OnSelected(isSelected);
        }

        static void SetIfChanged(UISelectableHandler self, bool selected) {
            if (self.IsSelected == selected) return;
            UISelectableHandler.__bf_IsSelected(self) = selected;
            self.OnSelected(selected);
        }

        // ---- Core.UI.Selectables.Handlers ---------------------------------------------------------
        // DOTween.dll in this project is an exported stub, so the tweens below are translated but do
        // nothing until a real DOTween build is in place.

        [Restores("Core.UI.Selectables.Handlers.TransitionAlphaHandler", ".ctor")]
        public static void AlphaHandlerCtor(TransitionAlphaHandler self) {
            ComponentBaseCtor(self);
            self.m_duration = 0.3f;
        }

        [Restores("Core.UI.Selectables.Handlers.TransitionAlphaHandler", "OnSelected")]
        public static void AlphaHandlerOnSelected(TransitionAlphaHandler self, bool a_isSelected) {
            DOTween.Kill(self.m_image);
            self.m_image.DOFade(a_isSelected ? 1f : 0f, self.m_duration);
        }

        [Restores("Core.UI.Selectables.Handlers.TransitionCanvasAlphaHandler", ".ctor")]
        public static void CanvasAlphaHandlerCtor(TransitionCanvasAlphaHandler self) {
            ComponentBaseCtor(self);
            self.m_duration = 0.3f;
        }

        // Fades the group and, if set, slides it in from (or out to) m_horizontalMovement to the left.
        [Restores("Core.UI.Selectables.Handlers.TransitionCanvasAlphaHandler", "OnSelected")]
        public static void CanvasAlphaHandlerOnSelected(TransitionCanvasAlphaHandler self, bool a_isSelected) {
            if (!self.m_movementCached) {
                self.m_localCachedX = self.transform.localPosition.x;
                self.m_movementCached = true;
            }
            DOTween.Kill(self.m_canvas);
            self.m_canvas.DOFade(a_isSelected ? 1f : 0f, self.m_duration);
            if (self.m_horizontalMovement == 0f) return;
            float from, to;
            if (a_isSelected) { to = self.m_localCachedX; from = self.m_localCachedX - self.m_horizontalMovement; }
            else { from = self.m_localCachedX; to = self.m_localCachedX - self.m_horizontalMovement; }
            var t = self.m_canvas.transform;
            var position = t.localPosition;
            position.x = from;
            t.localPosition = position;
            self.m_canvas.transform.DOLocalMoveX(to, self.m_duration);
        }

        [Restores("Core.UI.Selectables.Handlers.TransitionSelectableHandler", ".ctor")]
        public static void SelectableHandlerCtor(TransitionSelectableHandler self) => ComponentBaseCtor(self);

        [Restores("Core.UI.Selectables.Handlers.TransitionSelectableHandler", "OnSelected")]
        public static void SelectableHandlerOnSelected(TransitionSelectableHandler self, bool a_isSelected) {
            if ((object)self.m_transition == null) return;
            if (a_isSelected) self.m_transition.TransitionIn(-1f, -1f, null);
            else self.m_transition.TransitionOut(-1f, -1f);
        }

        // ---- Core.UI.UIVisualButton ---------------------------------------------------------------

        [Restores("Core.UI.UIVisualButton", ".ctor")]
        public static void VisualButtonCtor(UIVisualButton self) {
            self.OnSubmitted = new Callback<UIVisualButton>();
            self.OnHovered = new Callback<UIVisualButton, bool>();
            self.OnSelected = new Callback<UIVisualButton, bool>();
        }

        [Restores("Core.UI.UIVisualButton", "get_Button")]
        public static UIS_Button get_Button(UIVisualButton self) {
            if (self.m_button == null) self.m_button = self.GetComponent<UIS_Button>();
            return self.m_button;
        }

        [Restores("Core.UI.UIVisualButton", "CreateInternal")]
        public static void VisualButtonCreateInternal(UIVisualButton self) {
            self.__base_CreateInternal();
            self.Button.OnSubmitted.AddListener(self.INPUT_OnSubmitted);
            self.Button.OnHover.AddListener(self.INPUT_OnHovered);
            self.Button.OnSelected.AddListener(self.INPUT_OnSelected);
        }

        [Restores("Core.UI.UIVisualButton", "OnReturnToPoolInternal")]
        public static void VisualButtonOnReturnToPoolInternal(UIVisualButton self) {
            self.__base_OnReturnToPoolInternal();
            self.Button.RemoveAllCallbacks();
            self.OnSubmitted.Clear();
            self.OnHovered.Clear();
            self.OnSelected.Clear();
        }

        [Restores("Core.UI.UIVisualButton", "INPUT_OnSubmitted")]
        public static void INPUT_OnSubmitted(UIVisualButton self, UIS_Button a_obj) {
            self.OnSubmitted?.Invoke(self);
            self.INPUT_OnSubmitInternal();
        }

        [Restores("Core.UI.UIVisualButton", "INPUT_OnHovered")]
        public static void INPUT_OnHovered(UIVisualButton self, UIS_Button a_button, bool a_isHovered) {
            self.OnHovered?.Invoke(self, a_isHovered);
            self.OnHoveredInternal(a_isHovered);
        }

        [Restores("Core.UI.UIVisualButton", "INPUT_OnSelected")]
        public static void INPUT_OnSelected(UIVisualButton self, UIS_Button a_button, bool a_isSelected) {
            self.OnSelected?.Invoke(self, a_isSelected);
            self.OnSelectedInternal(a_isSelected);
        }

        [Restores("Core.UI.UIVisualButton", "Select")]
        public static void Select(UIVisualButton self, bool a_setDefault) {
            var manager = SingletonManager<SelectionManager>.Instance;
            var playerId = self.OwnerPlayerId;
            var button = self.Button;
            manager.Get(playerId).SetSelectedObject(button.gameObject, a_setDefault);
        }
    }

    // Selectable.currentSelectionState is protected and its enum type is protected too, so it is read
    // through a small dynamic method that returns the state as an int.
    public static class SelectableAccess {
        public const int Normal = 0, Highlighted = 1, Pressed = 2, Selected = 3, Disabled = 4;

        static readonly Func<Selectable, int> s_state = Build();

        public static int CurrentSelectionState(Selectable selectable) => s_state(selectable);

        static Func<Selectable, int> Build() {
            var getter = typeof(Selectable).GetProperty("currentSelectionState", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(true);
            var method = new DynamicMethod("GetCurrentSelectionState", typeof(int), new[] { typeof(Selectable) }, typeof(Selectable), true);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, getter);
            il.Emit(OpCodes.Ret);
            return (Func<Selectable, int>)method.CreateDelegate(typeof(Func<Selectable, int>));
        }
    }
}
