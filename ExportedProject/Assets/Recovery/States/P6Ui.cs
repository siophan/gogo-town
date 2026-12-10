// par6 area "ui": the rest of Core.UI.* placeholders with native code (feedback upload chain, network health group events,
// field-initialising constructors, small handlers). Restored from native IL2CPP code (Ghidra pseudocode + ISIL).
// User decision 2026-12-10: this recovered project never sends data to the developer's servers, so every HTTP request
// below is replaced by "nothing is sent" (see the approx comments), everything around it is translated as native.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Platform;
using Core.Player;
using Core.Saving;
using Core.Serialization;
using Core.UI;
using Core.UI.Menus.Feedback;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class P6Ui
    {
        const string TData = "Core.UI.Menus.Feedback.FeedbackData";
        const string TMenu = "Core.UI.Menus.Feedback.UIMenu_Feedback";
        const string TUser = "Core.UserFeedback.UserFeedback";
        const string THealth = "Core.UI.Multiplayer.UIV_NetworkHealthGroup";

        // ================================================================== FeedbackData

        // Builds the JSON body of a feedback report (local only; the caller decides what to do with it).
        [Restores(TData, "GetData")]
        public static string Data_GetData(FeedbackData self, string a_id, int a_category, int a_mood, string a_text, string a_meta)
        {
            (int, int) counts = PlayerManager.GetPlayerCounts();
            FeedbackData.Data data = default;
            data.id = a_id;
            data.category = a_category;
            data.description = a_text;
            data.mood = a_mood;
            data.build_id = Application.version;
            data.identifier = SystemInfo.deviceUniqueIdentifier ?? "";
            data.meta = a_meta;
            data.feedback_version = 2;
            data.session_id = SingletonManager<GameManager>.Instance.m_sessionId.ToString("D");
            data.session_time = Mathf.RoundToInt(SingletonManager<TimeManager>.Instance.AppTime_SinceStart);
            data.network_state = (int)NetworkState.CurrentState;
            data.local_player_count = counts.Item1;
            data.total_player_count = counts.Item2;
            // native inlines TryGetLobbyId here
            data.network_lobby_id = NetworkState.IsOnlineCoop
                ? UnityEngine.CrashReportHandler.CrashReportHandler.GetUserMetadata("network_lobby_id")
                : "";
            FeedbackData.QueryStringParams query = default;
            query.queryStringParameters = data;
            return JsonUtility.ToJson(query);
        }

        [Restores(TData, "UploadLatestSave")]
        public static void Data_UploadLatestSave(FeedbackData self, string a_id)
        {
            if (!NetworkState.IsOnlineCoopClient)
            {
                FeedbackData.DoSaveUpload(a_id);
                return;
            }
            PlayerWrapper_Local wrapper = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;
            CMD_RequestSaveUpload.Run(wrapper != null ? wrapper.ActorId : 0, a_id);
        }

        [Restores(TData, "DoSaveUpload")]
        public static void Data_DoSaveUpload(string a_id)
        {
            string destFile = a_id + SingletonManager<LoadSaveManager>.Instance.Extension;
            GameManager gameManager = SingletonManager<GameManager>.Instance;
            gameManager.StartCoroutine(FeedbackData.UploadLatestSaveCoroutine(destFile)); // approx: inlined UploadLatestSaveCoroutine (iterator created in place)
        }

        // Reads the latest save file through the platform save/load layer (local disk) and hands its bytes to UploadFile.
        [Restores(TData, "UploadLatestSaveCoroutine")]
        public static IEnumerator Data_UploadLatestSaveCoroutine(string a_destFile) // approx: C# iterator
        {
            yield return null;
            if (SerializationManager.__f_m_saveLoad(Singleton<SerializationManager>.Instance) == null) yield break;
            if (!SingletonManager<LoadSaveManager>.Instance.TryGetLatestSlotRef(out LoadSaveManager.SlotRef slot)) yield break;
            if (slot.Index == -1) yield break;
            IPlatformSaveLoad saveLoad = SerializationManager.__f_m_saveLoad(Singleton<SerializationManager>.Instance);
            string fileName = SingletonManager<LoadSaveManager>.Instance.GetFileName(slot.Index, slot.IsAutoSave);
            TownProfileInfo profile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
            saveLoad.LoadAsyncRaw(fileName, profile, () => { }, bytes => FeedbackData.UploadFile(a_destFile, bytes));
        }

        [Restores(TData, "UploadFile")]
        public static void Data_UploadFile(string a_filename, byte[] a_bytes)
        {
            // approx: request deliberately not sent (user decision 2026-12-10); native (async void) sets
            // ServicePointManager.Expect100Continue = false, creates an HttpWebRequest PUT to
            // "https://user-feedback-screenshots.s3.amazonaws.com/" + a_filename with headers x-amz-date (UtcNow, en-US,
            // "ddd, dd MMM yyyy HH:mm:ss" + " GMT"), Content-Length and User-Agent "gogotown/" + Application.version, writes
            // a_bytes to the request stream and calls BeginGetResponse(result => ReadResponse(http.EndGetResponse(result))).
            // It reports nothing to its caller, so there is no failure path to take: nothing happens here.
        }

        [Restores(TData, "ReadResponse")]
        public static async void Data_ReadResponse(WebResponse a_webResponse)
        {
            Stream stream = a_webResponse.GetResponseStream();
            if (stream == null) return;
            StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 1024, false);
            await reader.ReadToEndAsync();
            _ = ((HttpWebResponse)a_webResponse).StatusDescription;
        }

        [Restores(TData, "DoUpload")]
        public static IEnumerator Data_DoUpload(FeedbackData self, int a_category, int a_mood, string a_text, string a_meta, byte[] a_screenshot) // approx: C# iterator
        {
            string id = Guid.NewGuid().ToString("D");
            string json = self.GetData(id, a_category, a_mood, a_text, a_meta);
            // approx: request deliberately not sent (user decision 2026-12-10); native does
            // using (UnityWebRequest www = UnityWebRequest.Put(URL, json)) { www.SetRequestHeader("Content-Type",
            // "application/json"); yield return www.SendWebRequest(); /* reads www.result, ignores it */ }.
            // Native has no failure branch: it always continues below, so this does too.
            _ = json;
            yield return null;
            if (a_screenshot != null) FeedbackData.UploadFile(id + ".jpg", a_screenshot);
            // native inlines UploadLatestSave(id)
            if (!NetworkState.IsOnlineCoopClient)
            {
                FeedbackData.DoSaveUpload(id);
            }
            else
            {
                PlayerWrapper_Local wrapper = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;
                CMD_RequestSaveUpload.Run(wrapper != null ? wrapper.ActorId : 0, id);
            }
        }

        // ================================================================== UIMenu_Feedback

        [Restores(TMenu, "INPUT_OnSubmitMood")]
        public static void Menu_INPUT_OnSubmitMood(UIMenu_Feedback self, UIV_ButtonWrapper a_obj)
        {
            // native inlines SaveDiscordUsername
            PlayerPrefs.SetString("GGT.Feedback.DiscordName", self.m_discordUsername.m_inputField.text);
            self.m_selectedMood = self.m_moodVisuals.IndexOf((UIV_ImageButton)a_obj);
            byte[] screenshot = self.m_capture != null ? ImageConversion.EncodeToJPG(self.m_capture, 25) : null;
            string meta = SystemAudit.GetSystemAuditString();
            string discordName = self.m_discordUsername.m_inputField.text;
            if (!string.IsNullOrEmpty(discordName))
                meta = "Discord = " + self.m_discordUsername.m_inputField.text + "\n" + meta;
            GlobalCoroutineManager coroutines = SingletonManager<GlobalCoroutineManager>.Instance;
            IEnumerator upload = self.m_feedbackData.DoUpload(self.m_selectedCategory, self.m_selectedMood,
                self.m_textInput.m_inputField.text, meta, screenshot); // approx: inlined DoUpload (iterator created in place)
            coroutines.StartCoroutine(upload);
            self.m_sentVisual.Activate(true);
            SingletonManager<UIManager>.Instance.Close(self); // approx: inlined UIManager.Close
        }

        // ================================================================== Core.UserFeedback.UserFeedback

        [Restores(TUser, "SendReport")]
        public static void User_SendReport(Core.UserFeedback.UserFeedback self)
        {
            Core.UserFeedback.UserFeedback.Data data = default;
            data.category = self.Category;
            data.description = self.Description;
            data.mood = self.Mood;
            data.build_id = Application.version;
            data.identifier = SystemInfo.deviceUniqueIdentifier + " " + SystemInfo.deviceName;
            data.meta = "1";
            Core.UserFeedback.UserFeedback.QueryStringParams query = default;
            query.queryStringParameters = data;
            self.StartCoroutine(self.Upload(query)); // approx: inlined Upload (iterator created in place)
        }

        [Restores(TUser, "Upload")]
        public static IEnumerator User_Upload(Core.UserFeedback.UserFeedback self, Core.UserFeedback.UserFeedback.QueryStringParams data) // approx: C# iterator
        {
            string json = JsonUtility.ToJson(data);
            // approx: request deliberately not sent (user decision 2026-12-10); native does
            // using (UnityWebRequest www = UnityWebRequest.Put(UserFeedback.url, json)) { www.SetRequestHeader("Content-Type",
            // "application/json"); yield return www.SendWebRequest(); /* reads www.result, ignores it */ } and nothing else.
            _ = json;
            yield return null;
        }

        // ================================================================== UIV_NetworkHealthGroup

        [Restores(THealth, "RegisterEventsInternal")]
        public static void Health_RegisterEventsInternal(Core.UI.Multiplayer.UIV_NetworkHealthGroup self)
        {
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.AddListener(self.EVENT_OnPlayerJoined);
            SingletonManager<PlayerManager>.Instance.OnPlayerLeft.AddListener(self.EVENT_OnPlayerLeft);
            NetworkState.OnNetworkStateChanged.AddListener(self.EVENT_OnNetworkStateChanged);
            SingletonManager<ServerManager>.Instance.OnConnectionClosed.AddListener(self.EVENT_OnConnectionRemoved);
            SingletonManager<RuntimeManager>.Instance.OnRuntimeStateReady.AddListener(self.EVENT_OnRuntimeStateReady);
        }

        // Native inlines CallbackBase.RemoveListener (m_listeners?.Remove(listener)) for each callback.
        [Restores(THealth, "DeregisterEventsInternal")]
        public static void Health_DeregisterEventsInternal(Core.UI.Multiplayer.UIV_NetworkHealthGroup self)
        {
            Callback<int> joined = SingletonManager<PlayerManager>.Instance.OnPlayerJoined;
            var joinedListener = new Action<int>(self.EVENT_OnPlayerJoined);
            List<Action<int>> joinedList = CallbackBase<Action<int>>.__f_m_listeners(joined);
            if (joinedList != null) joinedList.Remove(joinedListener);

            Callback<int> left = SingletonManager<PlayerManager>.Instance.OnPlayerLeft;
            var leftListener = new Action<int>(self.EVENT_OnPlayerLeft);
            List<Action<int>> leftList = CallbackBase<Action<int>>.__f_m_listeners(left);
            if (leftList != null) leftList.Remove(leftListener);

            Callback<NetworkState.ENetworkState, NetworkState.ENetworkState> state = NetworkState.OnNetworkStateChanged;
            var stateListener = new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(self.EVENT_OnNetworkStateChanged);
            List<Action<NetworkState.ENetworkState, NetworkState.ENetworkState>> stateList =
                CallbackBase<Action<NetworkState.ENetworkState, NetworkState.ENetworkState>>.__f_m_listeners(state);
            if (stateList != null) stateList.Remove(stateListener);

            Callback closed = SingletonManager<ServerManager>.Instance.OnConnectionClosed;
            var closedListener = new Action(self.EVENT_OnConnectionRemoved);
            List<Action> closedList = CallbackBase<Action>.__f_m_listeners(closed);
            if (closedList != null) closedList.Remove(closedListener);

            Callback ready = SingletonManager<RuntimeManager>.Instance.OnRuntimeStateReady;
            var readyListener = new Action(self.EVENT_OnRuntimeStateReady);
            List<Action> readyList = CallbackBase<Action>.__f_m_listeners(ready);
            if (readyList != null) readyList.Remove(readyListener);
        }

        // ================================================================== constructors
        // Each of these natively is the inlined UIComponentBase..ctor: word [this+72] = 0x0101, i.e.
        // m_activateOnEnable = m_deactivateOnDisable = true. Nothing else.

        static void ComponentBaseFields(Core.UI.UIComponentBase self)
        {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        [Restores("Core.UI.Style.Components.UIStyle_Button", ".ctor")]
        public static void StyleButton_Ctor(Core.UI.Style.Components.UIStyle_Button self) => ComponentBaseFields(self);

        [Restores("Core.UI.Style.Components.UIStyle_ButtonColour", ".ctor")]
        public static void StyleButtonColour_Ctor(Core.UI.Style.Components.UIStyle_ButtonColour self) => ComponentBaseFields(self);

        [Restores("Core.UI.Style.Components.UIStyle_Label", ".ctor")]
        public static void StyleLabel_Ctor(Core.UI.Style.Components.UIStyle_Label self) => ComponentBaseFields(self);

        [Restores("Core.UI.Style.Components.UIStyleComponent", ".ctor")]
        public static void StyleComponent_Ctor(Core.UI.Style.Components.UIStyleComponent self) => ComponentBaseFields(self);

        [Restores("Core.UI.Style.Components.UIStyleComponent`1", ".ctor")]
        public static void StyleComponentT_Ctor<T>(Core.UI.Style.Components.UIStyleComponent<T> self) where T : MonoBehaviour => ComponentBaseFields(self);

        [Restores("Core.UI.Style.UIStylePrefabManager", ".ctor")]
        public static void StylePrefabManager_Ctor(Core.UI.Style.UIStylePrefabManager self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_AddressableImage", ".ctor")]
        public static void AddressableImage_Ctor(Core.UI.Components.UIC_AddressableImage self) => ComponentBaseFields(self);

        [Restores("Core.UI.Alignment.UIC_Alignable", ".ctor")]
        public static void Alignable_Ctor(Core.UI.Alignment.UIC_Alignable self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_AnchorToTransform", ".ctor")]
        public static void AnchorToTransform_Ctor(Core.UI.Components.UIC_AnchorToTransform self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_FitText", ".ctor")]
        public static void FitText_Ctor(Core.UI.Components.UIC_FitText self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_FitToText", ".ctor")]
        public static void FitToText_Ctor(Core.UI.Components.UIC_FitToText self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_ImageAlphaAnimation", ".ctor")]
        public static void ImageAlphaAnimation_Ctor(Core.UI.Components.UIC_ImageAlphaAnimation self) => ComponentBaseFields(self);

        [Restores("Core.UI.Components.UIC_InputModeSwitch", ".ctor")]
        public static void InputModeSwitch_Ctor(Core.UI.Components.UIC_InputModeSwitch self) => ComponentBaseFields(self);

        [Restores("Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX", ".ctor")]
        public static void NotificationStyleFX_Ctor(Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX self) => ComponentBaseFields(self);

        [Restores("Core.UI.Visuals.UIC_PlayerColour", ".ctor")]
        public static void PlayerColour_Ctor(Core.UI.Visuals.UIC_PlayerColour self) => ComponentBaseFields(self);

        // ================================================================== wishlist / store links (Steam overlay)

        const string STORE_URL = "https://store.steampowered.com/app/2195120/GoGo_Town/";

        // (wishlist / OpenURL handlers call the Steam overlay; Steam is disabled in this project, so they stay unbound)

        // (wishlist / OpenURL handlers call the Steam overlay; Steam is disabled in this project, so they stay unbound)

        // (wishlist / OpenURL handlers call the Steam overlay; Steam is disabled in this project, so they stay unbound)

        // (wishlist / OpenURL handlers call the Steam overlay; Steam is disabled in this project, so they stay unbound)

        // ================================================================== small methods

        [Restores("Core.UI.Menus.ItemTagIcons.UIV_ItemTagIcons", "CreateInternal")]
        public static void ItemTagIcons_CreateInternal(Core.UI.Menus.ItemTagIcons.UIV_ItemTagIcons self)
        {
            self.__base_CreateInternal();
        }

        [Restores("Core.UI.Multiplayer.Modes.UIV_JoinGameMode", "TryCancel")]
        public static bool JoinGameMode_TryCancel(Core.UI.Multiplayer.Modes.UIV_JoinGameMode self) => false;

        [Restores("Core.UI.DataTable.IDataTableSchema", "ShouldUpdateOverTime")]
        public static bool DataTableSchema_ShouldUpdateOverTime(Core.UI.DataTable.IDataTableSchema self, int a_column, out float a_value)
        {
            a_value = 0f;
            return false;
        }

        // ================================================================== debug methods

        [Restores("Core.UI.Menus.Prompt.UIMenu_Prompt", "DEBUG_Test")]
        public static void Prompt_DEBUG_Test()
        {
            Core.UI.Menus.Prompt.UIMenu_Prompt.CreateAlert(new Core.Localization.LocalizedString("Context/Prompts/HookFish"),
                Core.UI.Menus.Prompt.UIMenu_Prompt.OnPromptClosed);
        }

        [Restores("Core.UI.Menus.Prompt.UIMenu_Prompt", "DEBUG_Test_2")]
        public static void Prompt_DEBUG_Test_2()
        {
            Core.UI.Menus.Prompt.UIMenu_Prompt.CreateOkCancelPrompt(new Core.Localization.LocalizedString("Context/Prompts/HookFish"),
                Core.UI.Menus.Prompt.UIMenu_Prompt.OnPromptClosed);
        }
    }
}
