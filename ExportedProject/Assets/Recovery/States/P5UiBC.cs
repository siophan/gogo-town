using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.UI.GameMenu;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part C): the newsletter panel of the game menu (UIV_Newsletter) and NewsletterHelper.
    // Translated from the native ISIL.
    public static class P5UiBC {
        // Inlined everywhere in native: LocalizedTextComponent.Set(text, ELocalPlayerId.None) =
        // m_ownerIdentifier = None; m_text.Set(text); RefreshText().
        static void SetLocalizedText(LocalizedTextComponent a_component, LocalizedString a_text) {
            a_component.m_ownerIdentifier = ELocalPlayerId.None;
            a_component.m_text.Set(a_text);
            a_component.RefreshText();
        }

        // ---------------- Core.UI.GameMenu.NewsletterHelper ----------------

        [Restores("Core.UI.GameMenu.NewsletterHelper", ".cctor")]
        public static void NewsletterHelper_Cctor() {
            NewsletterHelper.EmailValidation = new Regex("^([\\w\\.\\-]+)@([\\w\\-]+)((\\.(\\w){2,3})+)$");
        }

        // !string.IsNullOrEmpty(a_emailAddress) && EmailValidation.IsMatch(a_emailAddress) (Regex.IsMatch inlined).
        [Restores("Core.UI.GameMenu.NewsletterHelper", "ValidateEmailAddress")]
        public static bool NewsletterHelper_ValidateEmailAddress(string a_emailAddress) {
            if (string.IsNullOrEmpty(a_emailAddress)) return false;
            return NewsletterHelper.EmailValidation.IsMatch(a_emailAddress);
        }

        // Native builds the compiler-generated <DoSubmit>d__7 iterator; body translated from its MoveNext /
        // <>m__Finally1 (the `using` disposes the request, then the callback gets the result).
        [Restores("Core.UI.GameMenu.NewsletterHelper", "DoSubmit")]
        public static IEnumerator NewsletterHelper_DoSubmit(string a_emailAddress, Action<bool> a_onComplete) { // approx: C# iterator
            if (string.IsNullOrEmpty(NewsletterHelper.ACCOUNT_ID)) Log.Error((object)"Account id is missing", null);
            if (string.IsNullOrEmpty(NewsletterHelper.FORM_ID)) Log.Error((object)"Form id is missing", null);
            if (string.IsNullOrEmpty(NewsletterHelper.ACCOUNT_ID) || string.IsNullOrEmpty(NewsletterHelper.FORM_ID)) {
                if (a_onComplete != null) a_onComplete(false);
                yield break;
            }
            // approx: the request is deliberately NOT sent in this recovered project (user decision 2026-12-10): native does a
            // GET to NewsletterHelper.URL + "?fields[email]=" + a_emailAddress with header Content-Type: application/json,
            // parses the body as NewsletterHelper.Result and reports result.success. Here nothing leaves the machine and the
            // callback gets false one frame later, so the menu shows its "failed" text and the SKU is not marked as subscribed.
            yield return null;
            Debug.Log("[Recovery] Newsletter submit blocked: no request is sent in the recovered project.");
            if (a_onComplete != null) a_onComplete(false);
        }

        // ---------------- Core.UI.GameMenu.UIV_Newsletter ----------------

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "CreateInternal")]
        public static void Newsletter_CreateInternal(UIV_Newsletter self) {
            self.__base_CreateInternal();
            self.m_preContainer.SetActive(true);
            self.m_completeContainer.SetActive(false);
            self.m_loadingContainer.SetActive(false);
        }

        // Native inlines UIVisualBase.OnActivateInternal (desired state = True when saving it).
        [Restores("Core.UI.GameMenu.UIV_Newsletter", "OnActivateInternal")]
        public static void Newsletter_OnActivateInternal(UIV_Newsletter self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            bool success = UIV_Newsletter.m_success;
            self.m_preContainer.SetActive(!success);
            self.m_completeContainer.SetActive(success);
            self.m_loadingContainer.SetActive(false);
        }

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "RegisterEventsInternal")]
        public static void Newsletter_RegisterEventsInternal(UIV_Newsletter self) {
            if (UIV_Newsletter.m_success) return;
            self.m_registered = true;
            self.m_submitButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitButton));
            self.m_inputField.OnEditComplete.AddListener(new Action<bool>(self.EVENT_OnEndEdit));
        }

        // Native inlines CallbackBase.RemoveListener (m_listeners?.Remove(listener)); m_registered is not reset.
        [Restores("Core.UI.GameMenu.UIV_Newsletter", "DeregisterEventsInternal")]
        public static void Newsletter_DeregisterEventsInternal(UIV_Newsletter self) {
            if (!self.m_registered) return;
            Callback<UIV_ButtonWrapper> onSubmitted = self.m_submitButton.OnSubmitted;
            var submitListener = new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitButton);
            List<Action<UIV_ButtonWrapper>> submitListeners = CallbackBase<Action<UIV_ButtonWrapper>>.__f_m_listeners(onSubmitted);
            if (submitListeners != null) submitListeners.Remove(submitListener);
            Callback<bool> onEditComplete = self.m_inputField.OnEditComplete;
            var editListener = new Action<bool>(self.EVENT_OnEndEdit);
            List<Action<bool>> editListeners = CallbackBase<Action<bool>>.__f_m_listeners(onEditComplete);
            if (editListeners != null) editListeners.Remove(editListener);
        }

        // Submit (enter) -> TrySubmit; otherwise the owner's selection moves to the submit button.
        [Restores("Core.UI.GameMenu.UIV_Newsletter", "EVENT_OnEndEdit")]
        public static void Newsletter_EVENT_OnEndEdit(UIV_Newsletter self, bool a_isSubmit) {
            if (a_isSubmit) {
                self.TrySubmit();
                return;
            }
            SelectionManager selectionManager = SelectionManager.Instance;
            ELocalPlayerId playerId = self.OwnerPlayerId;
            Selectable button = self.m_submitButton.Button;
            PlayerSelection selection = selectionManager.Get(playerId);
            selection.SetSelectedObject(button.gameObject, false);
        }

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "EVENT_OnSubmitButton")]
        public static void Newsletter_EVENT_OnSubmitButton(UIV_Newsletter self, UIV_ButtonWrapper a_obj) {
            self.TrySubmit();
        }

        // Clears the error, validates the typed address (NewsletterHelper.ValidateEmailAddress inlined) and either
        // shows the loading container and starts the submit coroutine on the global coroutine manager, or shows the
        // invalid-email warning. Native also inlines NewsletterHelper.DoSubmit (it allocates the iterator directly).
        [Restores("Core.UI.GameMenu.UIV_Newsletter", "TrySubmit")]
        public static void Newsletter_TrySubmit(UIV_Newsletter self) {
            self.m_errorString.Clear();
            string text = self.m_inputField.m_inputField.text;
            if (!string.IsNullOrEmpty(text) && NewsletterHelper.EmailValidation.IsMatch(text)) {
                self.m_preContainer.SetActive(false);
                self.m_completeContainer.SetActive(false);
                self.m_loadingContainer.SetActive(true);
                GlobalCoroutineManager coroutines = GlobalCoroutineManager.Instance;
                var onComplete = new Action<bool>(self.OnComplete);
                IEnumerator routine = NewsletterHelper.DoSubmit(text, onComplete);
                coroutines.StartCoroutine(routine);
                return;
            }
            SetLocalizedText(self.m_errorString, self.m_invalidEmailWarning);
        }

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "OnComplete")]
        public static void Newsletter_OnComplete(UIV_Newsletter self, bool a_obj) {
            if (!a_obj) {
                self.m_preContainer.SetActive(true);
                self.m_completeContainer.SetActive(false);
                self.m_loadingContainer.SetActive(false);
                SetLocalizedText(self.m_errorString, self.m_failedString);
                return;
            }
            UIV_Newsletter.m_success = true;
            self.m_preContainer.SetActive(false);
            self.m_completeContainer.SetActive(true);
            self.m_loadingContainer.SetActive(false);
            Core.SKUData.SKUDataSetup.MarkAsSubscribed();
        }

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "ClearError")]
        public static void Newsletter_ClearError(UIV_Newsletter self) {
            self.m_errorString.Clear();
        }

        [Restores("Core.UI.GameMenu.UIV_Newsletter", "ShowError")]
        public static void Newsletter_ShowError(UIV_Newsletter self, LocalizedString a_text) {
            SetLocalizedText(self.m_errorString, a_text);
        }
    }
}
