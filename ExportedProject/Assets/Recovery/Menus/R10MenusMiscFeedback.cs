// Round 10 (menusmisc): local (non-network) parts of UIMenu_Feedback and FeedbackData restored from native code.
// The request-building and upload methods (GetData, UploadLatestSave, DoSaveUpload, UploadLatestSaveCoroutine, UploadFile,
// ReadResponse, DoUpload) and the menu methods that drive them are deliberately left as placeholders: see the pass report.
using System.Collections.Generic;
using Core.Managers;
using Core.Networking;
using Core.UI;
using Core.UI.Menus.Feedback;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscFeedback
    {
        const string T = "Core.UI.Menus.Feedback.UIMenu_Feedback";
        const string TData = "Core.UI.Menus.Feedback.FeedbackData";

        // ------------------------------------------------------------------ FeedbackData

        [Restores(TData, ".ctor")]
        public static void Data_Ctor(FeedbackData self)
        {
            self.m_url = FeedbackData.FALLBACK_URL;
        }

        [Restores(TData, "get_URL")]
        public static string Data_get_URL(FeedbackData self)
        {
            return string.IsNullOrEmpty(self.m_url) ? FeedbackData.FALLBACK_URL : self.m_url;
        }

        [Restores(TData, "TryGetLobbyId")]
        public static string Data_TryGetLobbyId(FeedbackData self)
        {
            if (NetworkState.IsOnlineCoop)
                return UnityEngine.CrashReportHandler.CrashReportHandler.GetUserMetadata("network_lobby_id");
            return "";
        }

        // ------------------------------------------------------------------ UIMenu_Feedback

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_Feedback self)
        {
            self.m_captureWidth = 200f;
            self.m_categoryCache = new List<UIV_LabelButton>();
            self.m_categoryVisuals = new List<UIV_LabelButton>();
            self.m_moodCache = new List<UIV_ImageButton>();
            self.m_moodVisuals = new List<UIV_ImageButton>();
        }

        [Restores(T, "TryGetPreviousDiscordUsername")]
        public static void TryGetPreviousDiscordUsername(UIMenu_Feedback self)
        {
            // native calls TMP_InputField.SetText(value, true), the body of the text setter
            self.m_discordUsername.m_inputField.text = PlayerPrefs.GetString("GGT.Feedback.DiscordName", ""); // approx: native calls private TMP_InputField.SetText(value, true) = body of the text setter
        }

        [Restores(T, "SaveDiscordUsername")]
        public static void SaveDiscordUsername(UIMenu_Feedback self)
        {
            PlayerPrefs.SetString("GGT.Feedback.DiscordName", self.m_discordUsername.m_inputField.text);
        }

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIMenu_Feedback self)
        {
            self.__base_CreateInternal();
            self.m_categoryButtonPrefab.gameObject.SetActive(false);
            self.m_moodButtonPrefab.gameObject.SetActive(false);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_Feedback self)
        {
            self.__base_RegisterEventsInternal();
            self.m_closeButton.OnSubmitted.AddListener(self.INPUT_OnClosePressed);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_Feedback self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_closeButton.OnSubmitted.RemoveListener(self.INPUT_OnClosePressed); // native inlines RemoveListener
        }

        [Restores(T, "AddMoodButton")]
        public static void AddMoodButton(UIMenu_Feedback self, FeedbackData.FeedbackMood a_item)
        {
            UIV_ImageButton button = self.CreatePooledChild(self.m_moodButtonPrefab, self.m_moodCache, self.m_moodContainer);
            button.m_image.sprite = a_item.Image;
            self.m_moodVisuals.Add(button);
            button.OnSubmitted.AddListener(self.INPUT_OnSubmitMood);
        }

        [Restores(T, "AddCategoryButton")]
        public static void AddCategoryButton(UIMenu_Feedback self, FeedbackData.FeedbackCategory a_item)
        {
            UIV_LabelButton button = self.CreatePooledChild(self.m_categoryButtonPrefab, self.m_categoryCache, self.m_categoryContainer);
            button.SetLabel(a_item.Title);
            self.m_categoryVisuals.Add(button);
            button.m_toggled = false;
            button.RefreshToggleState();
            button.OnSubmitted.AddListener(self.INPUT_OnSubmitCategory);
        }

        [Restores(T, "INPUT_OnSubmitCategory")]
        public static void INPUT_OnSubmitCategory(UIMenu_Feedback self, UIV_ButtonWrapper a_obj)
        {
            int index = self.m_categoryVisuals.IndexOf((UIV_LabelButton)a_obj);
            for (int i = 0; i < self.m_categoryVisuals.Count; i++)
            {
                UIV_LabelButton button = self.m_categoryVisuals[i];
                button.m_toggled = i == index;
                button.RefreshToggleState();
            }
            self.m_selectedCategory = index;
        }

        [Restores(T, "INPUT_OnClosePressed")]
        public static void INPUT_OnClosePressed(UIMenu_Feedback self, UIV_ButtonWrapper a_obj)
        {
            SingletonManager<UIManager>.Instance.Close(self); // approx: inlined UIManager.Close
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_Feedback self)
        {
            SelectionManager manager = SingletonManager<SelectionManager>.Instance;
            manager.Get(self.OwnerPlayerId).SetSelectedObject(self.m_textInput.gameObject, true);
        }
    }
}
