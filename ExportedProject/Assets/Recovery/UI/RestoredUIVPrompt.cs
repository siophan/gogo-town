using Core.Actors.Actions;
using Core.Input.Modules;
using Core.Localization;
using Core.UI.Alignment;
using Core.UI.Visuals.Prompts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.UI {
    // UIV_Prompt (action prompt: glyph/key + label) setup and refresh, translated from native code
    // (Recovery/isil-annotated/Prompts/UIV_Prompt.txt), including layout, input listening and hold prompts.
    public static class RestoredUIVPrompt {
        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "CreateInternal")]
        public static void CreateInternal(UIV_Prompt self) {
            self.__base_CreateInternal();
            self.Horizontal = self.m_startingHorizontal;
            self.Vertical = self.m_startingVertical;
            self.OnAlignmentChanged(self.Horizontal, self.Vertical);
            if (self.m_startingReference) self.m_action = self.m_startingReference;
            if (!self.m_startingLabelOverride.IsEmpty) self.m_text = self.m_startingLabelOverride;
            self.SetFill(0f);
            self.ToggleHoldPrompts(false);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "OnActivateInternal")]
        public static void OnActivateInternal(UIV_Prompt self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = (Core.UI.UIBehaviour.EState)2;
            self.RefreshPrompt(true);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "SetVisibility")]
        public static void SetVisibility(UIV_Prompt self, bool a_isActive) {
            var group = self.Group;
            if (!group) return;
            group.alpha = a_isActive ? 1f : 0f;
            group.interactable = a_isActive;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "SetText")]
        public static void SetText(UIV_Prompt self, LocalizedString a_text, bool a_force) {
            if (self.m_text.Equals(a_text) && !a_force) return;
            self.m_text = a_text;
            self.RefreshPrompt(true);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "Set")]
        public static bool Set(UIV_Prompt self, InputActionReference a_action, LocalizedString a_text)
            => self.SetInternal(null, a_action, a_text, default);

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "SetInternal")]
        public static bool SetInternal(UIV_Prompt self, PotentialAction a_potentialAction, InputActionReference a_action, LocalizedString a_text, ActionArchetype.Def a_archetype) {
            var state = a_potentialAction != null ? a_potentialAction.ExecutionState : (PotentialAction.EExecutionState)1;
            if (self.m_archetype.Equals(a_archetype) && self.m_action == a_action && self.m_text.Equals(a_text)) {
                self.m_executionState = state;
                return false;
            }
            self.IsValid = true;
            self.ClearEvents();
            self.ClearBindHold();
            self.m_executionState = state;
            self.m_archetype = a_archetype;
            self.m_action = a_action;
            self.m_text = a_text;
            if (a_potentialAction != null && PotentialAction.__f_m_mapping(a_potentialAction) != null && (int)PotentialAction.__f_m_mapping(a_potentialAction).Type == 2)
                self.BindHold();
            self.TryAddEvents();
            self.RefreshPrompt(true);
            return true;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "RefreshPrompt")]
        public static void RefreshPrompt(UIV_Prompt self, bool a_realign) {
            if (!InputGlyphModule.Instance) return;
            var label = self.m_label;
            label.m_ownerIdentifier = self.OwnerPlayerId;
            label.m_text.Set(self.m_text);
            label.RefreshText();
            InputGlyphModule.SetGlyph(self.OwnerPlayer, self.m_action, ref self.m_sprite, ref self.m_keyboard, ref self.m_keyboardPrompt,
                out bool hasSprite, out bool hasKeyboard);
            self.m_sprite.gameObject.SetActive(hasSprite);
            self.m_keyboard.gameObject.SetActive(hasKeyboard);
            self.IsValid = hasSprite || hasKeyboard;
            if (a_realign) self.OnAlignmentChangedInternal(self.Horizontal, self.Vertical);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "get_LabelTransform")]
        public static RectTransform get_LabelTransform(UIV_Prompt self) {
            if (!self.m_labelTransform) self.m_labelTransform = self.m_label.transform as RectTransform;
            return self.m_labelTransform;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "SetAlignMode")]
        public static void SetAlignMode(UIV_Prompt self, UIV_Prompt.EAlignmentMode a_mode, bool a_triggerRefresh) {
            if (self.m_alignmentMode == a_mode) return;
            self.m_alignmentMode = a_mode;
            if (a_triggerRefresh) self.DoAlignment();
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "OnAlignmentChangedInternal")]
        public static void OnAlignmentChangedInternal(UIV_Prompt self, IAlignable.EHorizontal a_horizontal, IAlignable.EVertical a_vertical) {
            if (self.m_keyboardPromptSize.TryUpdate(self.m_keyboardPrompt)) {
                float width = Mathf.Max(self.m_minKBPromptWidth, self.m_keyboardPromptSize.Size.x);
                self.m_keyboardPrompt.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                self.m_keyboard.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_keyboardPromptPadding * 2f + width);
            }
            self.DoAlignment();
        }

        // Lays out [icon][key box] and the label beside them, then resizes the prompt to fit.
        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "DoAlignment")]
        public static void DoAlignment(UIV_Prompt self) {
            float iconWidth = 0f;
            if (self.m_keyboard.gameObject.activeSelf) iconWidth = self.m_keyboard.rect.width;
            if (self.m_sprite.gameObject.activeSelf) iconWidth += self.m_sprite.rectTransform.rect.width;
            float labelOffset = iconWidth + self.m_spacing;
            var horizontal = self.Horizontal;
            if (horizontal != IAlignable.EHorizontal.NotSet) {
                var align = horizontal == IAlignable.EHorizontal.Centre ? IAlignable.EHorizontal.Left : horizontal;
                IAlignable.AlignHorizontal(self.m_sprite.rectTransform, align);
                IAlignable.AlignHorizontal(self.m_keyboard, align);
                IAlignable.AlignHorizontal(self.LabelTransform, align);
                self.m_label.Label.horizontalAlignment = align == IAlignable.EHorizontal.Left ? TMPro.HorizontalAlignmentOptions.Left
                    : align == IAlignable.EHorizontal.Centre ? TMPro.HorizontalAlignmentOptions.Center : TMPro.HorizontalAlignmentOptions.Right;
                if (self.m_labelPromptSize.TryUpdate(self.m_label.Label))
                    self.m_labelTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_labelPromptSize.Size.x);
                bool both = self.m_sprite.gameObject.activeSelf && self.m_keyboard.gameObject.activeSelf;
                self.m_keyboard.anchoredPosition = new Vector2(both ? self.m_sprite.rectTransform.rect.width : 0f, 0f);
                if (align == IAlignable.EHorizontal.Left) self.m_labelTransform.anchoredPosition = new Vector2(labelOffset, 0f);
                else if (align == IAlignable.EHorizontal.Right) self.m_labelTransform.anchoredPosition = new Vector2(-labelOffset, 0f);
            }
            var padding = self.m_paddingContainer;
            float total = Mathf.Abs(padding.offsetMin.x) + labelOffset + Mathf.Abs(padding.offsetMax.x);
            var labelTransform = self.LabelTransform;
            if (labelTransform.gameObject.activeSelf) total += labelTransform.rect.width;
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, total);
            if (self.m_alignmentMode != UIV_Prompt.EAlignmentMode.IconAligned) {
                self.Offset = 0f;
                self.m_offsetContainer.anchoredPosition = Vector2.zero;
                return;
            }
            float offset = horizontal == IAlignable.EHorizontal.Left ? -iconWidth - padding.offsetMin.x : iconWidth - padding.offsetMax.x;
            self.m_offsetContainer.anchoredPosition = new Vector2(offset, 0f);
            self.Offset = offset;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "SetFill")]
        public static void SetFill(UIV_Prompt self, float a_fill) {
            if (!self.m_fillImage) return;
            if (a_fill <= 0f) {
                self.m_fillImage.gameObject.SetActive(false);
                return;
            }
            self.m_fillImage.gameObject.SetActive(true);
            var parent = (RectTransform)self.m_fillImage.parent;
            self.m_fillImage.offsetMax = new Vector2(parent.rect.width * a_fill, 0f);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "ToggleHoldPrompts")]
        public static void ToggleHoldPrompts(UIV_Prompt self, bool a_visible) {
            if (self.m_holdPrompts == null) return;
            foreach (var prompt in self.m_holdPrompts) prompt.gameObject.SetActive(a_visible);
        }

        // ---- Input listening: submit the prompt when its action is performed ----

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "get_IsExecutable")]
        public static bool get_IsExecutable(UIV_Prompt self)
            => self.m_executionState == (PotentialAction.EExecutionState)1 || self.m_executionState == (PotentialAction.EExecutionState)2;

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_Prompt self) {
            self.AddGlyphListener(true);
            self.TryAddEvents();
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_Prompt self) {
            self.AddGlyphListener(false);
            self.ClearEvents();
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "AddGlyphListener")]
        public static void AddGlyphListener(UIV_Prompt self, bool a_subscribe) {
            var input = Core.Input.InputManager.Instance;
            if (self.SubscribeToGlyphChanges) {
                if (a_subscribe) input.OnGlyphChange.AddListener(self.EVENT_OnGlyphChange);
                else if (input.OnGlyphChange != null) input.OnGlyphChange.RemoveListener(self.EVENT_OnGlyphChange);
                self.m_glyphChangeSubscribed = a_subscribe;
            } else if (self.m_glyphChangeSubscribed && input.OnGlyphChange != null) {
                input.OnGlyphChange.RemoveListener(self.EVENT_OnGlyphChange);
            }
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "EVENT_OnGlyphChange")]
        public static void EVENT_OnGlyphChange(UIV_Prompt self, Core.Input.Wrapper.ELocalPlayerId a_playerId) {
            if (self.OwnerPlayerId == a_playerId) self.RefreshPrompt(true);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "ClearEvents")]
        public static void ClearEvents(UIV_Prompt self) {
            if (!self.m_subscribeToEvents || !self.m_listenedAction || !self.m_eventSubscribed) return;
            var actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(self.m_listenedAction.action, self.INPUT_OnEventPerformed,
                Core.Input.Wrapper.PlayerInputActions.EEventType.PERFORMED, self.m_didEnableEvent);
            self.m_eventSubscribed = false;
            self.m_listenedAction = null;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "TryAddEvents")]
        public static void TryAddEvents(UIV_Prompt self) {
            if (!self.m_subscribeToEvents) return;
            bool same = self.m_action == self.m_listenedAction;
            if (self.m_eventSubscribed && same) return;
            if (!same && self.m_listenedAction) self.ClearEvents();
            if (!self.m_action) return;
            var actions = self.OwnerPlayer.m_actions;
            self.m_didEnableEvent = actions.AddEventListener(self.m_action.action, self.INPUT_OnEventPerformed,
                Core.Input.Wrapper.PlayerInputActions.EEventType.PERFORMED, true);
            self.m_listenedAction = self.m_action;
            self.m_eventSubscribed = true;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "INPUT_OnEventPerformed")]
        public static bool INPUT_OnEventPerformed(UIV_Prompt self, InputAction.CallbackContext a_context) {
            if (a_context.phase != InputActionPhase.Performed) return false;
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True) return false;
            if (!self.m_parent || self.m_parent.m_focus != (Core.UI.UIBehaviour.EState)2) return false;
            self.OnSubmitted?.Invoke(self);
            return true;
        }

        // ---- Hold prompts: fill bar driven by a HoldInteraction on the bound action ----

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "BindHold")]
        public static void BindHold(UIV_Prompt self) {
            self.ToggleHoldPrompts(true);
            if (self.m_holdBind == self.m_action) return;
            self.m_holdBind = self.m_action;
            self.m_holdPlayer = self.OwnerPlayer;
            self.m_holdPlayer.m_actions.AddEventListener(self.m_holdBind.action, self.INPUT_OnHold,
                Core.Input.Wrapper.PlayerInputActions.EEventType.ANY, false);
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "ClearBindHold")]
        public static void ClearBindHold(UIV_Prompt self) {
            if (!self.m_holdBind || !self.m_holdPlayer) return;
            self.ToggleHoldPrompts(false);
            self.m_holdPlayer.m_actions.RemoveEventListener(self.m_holdBind.action, self.INPUT_OnHold,
                Core.Input.Wrapper.PlayerInputActions.EEventType.ANY, false);
            self.m_holdPlayer = null;
            self.m_holdBind = null;
            self.m_isHolding = false;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "INPUT_OnHold")]
        public static bool INPUT_OnHold(UIV_Prompt self, InputAction.CallbackContext a_context) {
            if (!(a_context.interaction is UnityEngine.InputSystem.Interactions.HoldInteraction hold)) return false;
            if (!self.m_isHolding) {
                if (a_context.phase != InputActionPhase.Started) return false;
                self.m_isHolding = true;
                self.m_holdTime = (float)(a_context.time - a_context.startTime);
                self.m_holdDuration = hold.duration > 0f ? hold.duration : InputSystem.settings.defaultHoldTime;
                self.SetFill(0f);
                return false;
            }
            if (a_context.phase == InputActionPhase.Performed || a_context.phase == InputActionPhase.Canceled) {
                self.m_isHolding = false;
                self.SetFill(0f);
            }
            return false;
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "UpdateHold")]
        public static void UpdateHold(UIV_Prompt self, float a_deltaTime) {
            self.m_holdTime += a_deltaTime;
            self.SetFill(Mathf.Clamp01(self.m_holdTime / self.m_holdDuration));
        }

        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt", "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIV_Prompt self, float a_deltaTime) {
            if (self.m_isHolding) self.UpdateHold(a_deltaTime);
        }
    }
}

namespace GGT.Recovery.UI {
    // Text measuring / RectTransform alignment helpers used by prompt layout (Recovery/isil-annotated/Align).
    public static class RestoredAlignment {
        [Restores("Core.UI.TextSize", "TryUpdate")]
        public static bool TryUpdate(ref Core.UI.TextSize self, TMPro.TextMeshProUGUI a_label) {
            var text = a_label.text;
            if (text == self.m_lastValue) return false;
            self.Size = a_label.GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity);
            self.m_lastValue = a_label.text;
            return true;
        }

        [Restores("Core.UI.Alignment.IAlignable", "AlignHorizontal")]
        public static void AlignHorizontal(RectTransform a_transform, IAlignable.EHorizontal a_alignment) {
            if (!a_transform || a_alignment == IAlignable.EHorizontal.NotSet) return;
            float x;
            switch (a_alignment) {
                case IAlignable.EHorizontal.Left: x = 0f; break;
                case IAlignable.EHorizontal.Centre: x = 0.5f; break;
                case IAlignable.EHorizontal.Right: x = 1f; break;
                default: throw new System.ArgumentOutOfRangeException("a_alignment", a_alignment, null);
            }
            a_transform.pivot = new Vector2(x, a_transform.pivot.y);
            a_transform.anchorMin = new Vector2(x, a_transform.anchorMin.y);
            a_transform.anchorMax = new Vector2(x, a_transform.anchorMax.y);
        }
    }
}
