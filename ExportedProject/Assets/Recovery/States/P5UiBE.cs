using System;
using Core.Common;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Player;
using Core.UI.Menus.Feedback;
using Core.UI.Visuals.Buttons;
using Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part E): the feedback form menu (open / close / rebuild / screenshot preview).
    // Translated from the native code (Ghidra pseudocode + ISIL).
    public static class P5UiBE {
        // ---------------- Core.UI.Menus.Feedback.UIMenu_Feedback ----------------

        // Takes the screenshot shown in the form (falls back to m_screenshotFailedImage), rebuilds the form, then
        // pauses input of every local player, pauses time and forces the mouse cursor on.
        [Restores("Core.UI.Menus.Feedback.UIMenu_Feedback", "OnActivateInternal")]
        public static void Feedback_OnActivateInternal(UIMenu_Feedback self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_capture = ScreenCapture.CaptureScreenshotAsTexture();
            if (self.m_capture == null) self.m_capture = self.m_screenshotFailedImage;
            self.Rebuild();
            foreach (ELocalPlayerId playerId in PlayerManager.Instance.LocalPlayerIds) {
                StateHandler<bool> inputPause = PlayerManager.Instance.GetLocalWrapper(playerId).m_inputModule.m_inputPauseOverrides;
                // StateHandler<bool>.Set(ref HandleId, bool), inlined by the native compiler.
                if (self.m_inputHandle.Value < 1) self.m_inputHandle = StateHandler.HandleId.Create();
                inputPause.Set(self.m_inputHandle, true);
            }
            StateHandler<bool> timePause = TimeManager.Instance.m_timePauseOverrides;
            if (self.m_timePauseHandle.Value < 1) self.m_timePauseHandle = StateHandler.HandleId.Create();
            timePause.Set(self.m_timePauseHandle, true);
            StateHandler<bool> showCursor = InputManager.Instance.MouseModule.ForceShowCursor;
            if (self.m_showMouseHandle.Value < 1) self.m_showMouseHandle = StateHandler.HandleId.Create();
            showCursor.Set(self.m_showMouseHandle, true);
        }

        [Restores("Core.UI.Menus.Feedback.UIMenu_Feedback", "OnDeactivateInternal")]
        public static void Feedback_OnDeactivateInternal(UIMenu_Feedback self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            foreach (ELocalPlayerId playerId in PlayerManager.Instance.LocalPlayerIds) {
                // approx: inlined StateHandler<bool>.Clear(HandleId) (find the handle entry, reset it, refresh the cached value)
                PlayerManager.Instance.GetLocalWrapper(playerId).m_inputModule.m_inputPauseOverrides.Clear(self.m_inputHandle);
            }
            TimeManager.Instance.m_timePauseOverrides.Clear(self.m_timePauseHandle);
            InputManager.Instance.MouseModule.ForceShowCursor.Clear(self.m_showMouseHandle);
        }

        // Resets both text inputs (the Discord name comes back from PlayerPrefs), returns the old buttons to their
        // pools and creates one label button per category and one image button per mood; category 0 starts toggled.
        [Restores("Core.UI.Menus.Feedback.UIMenu_Feedback", "Rebuild")]
        public static void Feedback_Rebuild(UIMenu_Feedback self) {
            self.Group.interactable = true;
            self.m_textInput.m_inputField.text = "";
            // TryGetPreviousDiscordUsername(), inlined by the native compiler.
            self.m_discordUsername.m_inputField.text = PlayerPrefs.GetString("GGT.Feedback.DiscordName", "");
            foreach (UIV_LabelButton visual in self.m_categoryVisuals) {
                self.ReturnPooledChild<UIV_LabelButton>(visual, self.m_categoryCache);
            }
            foreach (UIV_ImageButton visual in self.m_moodVisuals) {
                self.ReturnPooledChild<UIV_ImageButton>(visual, self.m_moodCache);
            }
            self.m_categoryVisuals.Clear();
            self.m_moodVisuals.Clear();
            self.m_sendingVisual.Deactivate(true);
            self.m_sentVisual.Deactivate(true);
            FeedbackData.FeedbackCategory[] categories = self.m_feedbackData.Categories;
            for (int i = 0; i < categories.Length; i++) {
                FeedbackData.FeedbackCategory category = categories[i];
                // AddCategoryButton(category), inlined by the native compiler.
                UIV_LabelButton button = self.CreatePooledChild<UIV_LabelButton>(self.m_categoryButtonPrefab, self.m_categoryCache, self.m_categoryContainer);
                button.SetLabel(category.Title);
                self.m_categoryVisuals.Add(button);
                button.m_toggled = false;
                button.RefreshToggleState();
                button.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnSubmitCategory));
            }
            FeedbackData.FeedbackMood[] moods = self.m_feedbackData.Moods;
            for (int i = 0; i < moods.Length; i++) {
                FeedbackData.FeedbackMood mood = moods[i];
                // AddMoodButton(mood), inlined by the native compiler.
                UIV_ImageButton button = self.CreatePooledChild<UIV_ImageButton>(self.m_moodButtonPrefab, self.m_moodCache, self.m_moodContainer);
                button.m_image.sprite = mood.Image;
                self.m_moodVisuals.Add(button);
                button.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnSubmitMood));
            }
            UIV_LabelButton first = self.m_categoryVisuals[0];
            first.m_toggled = true;
            first.RefreshToggleState();
            self.m_selectedCategory = 0;
            self.ResizeCaptureImage();
            self.SetNavigation();
        }

        // Shows the screenshot at m_captureWidth, keeping its aspect ratio; hides the preview when there is none.
        [Restores("Core.UI.Menus.Feedback.UIMenu_Feedback", "ResizeCaptureImage")]
        public static void Feedback_ResizeCaptureImage(UIMenu_Feedback self) {
            self.m_captureImage.texture = self.m_capture;
            if (self.m_capture == null) {
                self.m_captureContainer.gameObject.SetActive(false);
                return;
            }
            self.m_captureContainer.gameObject.SetActive(true);
            float scale = self.m_captureWidth / (float)self.m_captureImage.texture.width;
            self.m_captureImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_captureWidth);
            self.m_captureContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_captureWidth);
            float height = (float)self.m_captureImage.texture.height * scale;
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors (Vertical) on both transforms
            self.m_captureImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            self.m_captureContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        // Categories form a vertical list and moods a horizontal row; close button, text input, Discord name,
        // first / last category and the mood row are then chained explicitly (up / down).
        [Restores("Core.UI.Menus.Feedback.UIMenu_Feedback", "SetNavigation")]
        public static void Feedback_SetNavigation(UIMenu_Feedback self) {
            // UINavigationHelper.VerticalNavigation(list, converter, 1, true) / HorizontalNavigation(list, converter),
            // inlined by the native compiler down to the Selectable overloads.
            UINavigationHelper.VerticalNavigation<Selectable>(self.m_categoryVisuals.ConvertAll<Selectable>(b => b.Button), 1, true);
            UINavigationHelper.HorizontalNavigation<Selectable>(self.m_moodVisuals.ConvertAll<Selectable>(b => b.Button));
            Navigation closeNavigation = default(Navigation);
            closeNavigation.mode = Navigation.Mode.Explicit;
            closeNavigation.selectOnDown = self.m_textInput;
            Navigation textNavigation = default(Navigation);
            textNavigation.mode = Navigation.Mode.Explicit;
            textNavigation.selectOnUp = self.m_closeButton.Button;
            textNavigation.selectOnDown = self.m_discordUsername;
            Navigation discordNavigation = default(Navigation);
            discordNavigation.mode = Navigation.Mode.Explicit;
            discordNavigation.selectOnUp = self.m_textInput;
            discordNavigation.selectOnDown = self.m_categoryVisuals[0].Button;
            self.m_closeButton.Button.navigation = closeNavigation;
            self.m_textInput.navigation = textNavigation;
            self.m_discordUsername.navigation = discordNavigation;
            Navigation firstCategory = self.m_categoryVisuals[0].Button.navigation;
            firstCategory.selectOnUp = self.m_discordUsername;
            self.m_categoryVisuals[0].Button.navigation = firstCategory;
            Navigation lastCategory = self.m_categoryVisuals[self.m_categoryVisuals.Count - 1].Button.navigation;
            lastCategory.selectOnDown = self.m_moodVisuals[0].Button;
            self.m_categoryVisuals[self.m_categoryVisuals.Count - 1].Button.navigation = lastCategory;
            foreach (UIV_ImageButton mood in self.m_moodVisuals) {
                Navigation moodNavigation = mood.Button.navigation;
                moodNavigation.selectOnUp = self.m_categoryVisuals[self.m_categoryVisuals.Count - 1].Button;
                mood.Button.navigation = moodNavigation;
            }
        }
    }
}
