// Round 10 (menusmisc): UIMenu_DataCollection, FeedbackManager, CMD_RequestSaveUpload restored from native code.
// Only the game's own calls are translated: no endpoint, field or request is added or changed here.
using Core.Commands;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Serialization;
using Core.UI;
using Core.UI.Menus.DataCollection;
using Core.UI.Menus.Feedback;
using Core.UI.Menus.FrontEnd;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscDataCollection
    {
        const string T = "Core.UI.Menus.DataCollection.UIMenu_DataCollection";
        const string TMgr = "Core.UI.Menus.Feedback.FeedbackManager";
        const string TCmd = "Core.UI.Menus.Feedback.CMD_RequestSaveUpload";

        // ------------------------------------------------------------------ UIMenu_DataCollection

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_DataCollection self)
        {
            self.m_delayTime = 2f;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_DataCollection self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_inputGroup.interactable = false;
            self.m_acceptButton.enabled = false;
            self.m_rejectButton.enabled = false;
            self.m_time = self.m_delayTime;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_DataCollection self)
        {
            self.__base_RegisterEventsInternal();
            self.m_acceptButton.OnSubmitted.AddListener(self.EVENT_OnAccept);
            self.m_rejectButton.OnSubmitted.AddListener(self.EVENT_OnReject);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_DataCollection self)
        {
            self.__base_DeregisterEventsInternal();
            // native inlines CallbackBase.RemoveListener
            self.m_acceptButton.OnSubmitted.RemoveListener(self.EVENT_OnAccept);
            self.m_rejectButton.OnSubmitted.RemoveListener(self.EVENT_OnReject);
        }

        // Shared tail of EVENT_OnReject / EVENT_OnAccept (identical native statements).
        static void CloseAndOpenFrontEnd(UIMenu_DataCollection self)
        {
            GameOptions.Save();
            SingletonManager<UIManager>.Instance.Close(self); // approx: inlined UIManager.Close -> UIStack.Close
            IUIStack.OpenPrimary<UIMenu_FrontEndBase>(null);
            IUIStack.OpenPrimary<UIMenu_FrontEnd>(null);
        }

        [Restores(T, "EVENT_OnReject")]
        public static void EVENT_OnReject(UIMenu_DataCollection self, UIV_ButtonWrapper a_arg1)
        {
            GameOptions.Options.SetOption(EOptionsKeys.analytics_prompted, 1);
            GameOptions.Options.SetOption(EOptionsKeys.analytics, 0);
            CloseAndOpenFrontEnd(self);
        }

        [Restores(T, "EVENT_OnAccept")]
        public static void EVENT_OnAccept(UIMenu_DataCollection self, UIV_ButtonWrapper a_arg1)
        {
            GameOptions.Options.SetOption(EOptionsKeys.analytics_prompted, 1);
            GameOptions.Options.SetOption(EOptionsKeys.analytics, 1);
            CloseAndOpenFrontEnd(self);
        }

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIMenu_DataCollection self, float a_deltaTime)
        {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (self.m_time > 0f)
            {
                self.m_time -= a_deltaTime;
                if (self.m_time <= 0f)
                {
                    self.m_inputGroup.interactable = true;
                    self.m_acceptButton.enabled = true;
                    self.m_rejectButton.enabled = true;
                    self.m_rejectButton.Select(true);
                }
            }
        }

        // ------------------------------------------------------------------ FeedbackManager

        [Restores(TMgr, "InitInternal")]
        public static void Mgr_InitInternal(FeedbackManager self)
        {
            SingletonManager<FeedbackManager>.Instance = self; // approx: native inlines the base body (set_Instance(this), ISIL 018-036); same as RestoredTimeManager.cs:19
            if (self.m_enableFeedback)
            {
                self.m_toggleFeedbackAction.Enable();
                self.m_toggleFeedbackAction.performed += self.INPUT_OnToggleFeedback;
            }
        }

        [Restores(TMgr, "INPUT_OnToggleFeedback")]
        public static void Mgr_INPUT_OnToggleFeedback(FeedbackManager self, InputAction.CallbackContext a_callbackContext)
        {
            if (!SingletonManager<GameManager>.Instance.SKU.EnableFeedback)
                return;
            if (!SingletonManager<GameManager>.Instance.IsPreloadComplete)
                return;
            if (!IUIStack.IsPrimaryActive<UIMenu_Feedback>(false))
                IUIStack.OpenPrimary<UIMenu_Feedback>(null);
            else
                IUIStack.ClosePrimary<UIMenu_Feedback>();
        }

        // ------------------------------------------------------------------ CMD_RequestSaveUpload

        [Restores(TCmd, "Run")]
        public static void Cmd_Run(int a_playerId, string a_id)
        {
            using (CommandPool<CMD_RequestSaveUpload>.Get(a_playerId, out CMD_RequestSaveUpload command))
            {
                command.m_id = a_id;
                command.Execute();
            }
        }

        [Restores(TCmd, "SerializeInternal")]
        public static void Cmd_SerializeInternal(CMD_RequestSaveUpload self, ref SerializerNetworkWrite a_writer)
        {
            a_writer.BinaryWriter.Write(self.m_id);
        }

        [Restores(TCmd, "DeserializeMessageInternal")]
        public static void Cmd_DeserializeMessageInternal(CMD_RequestSaveUpload self, ref SerializerNetworkRead a_reader)
        {
            self.m_id = a_reader.BinaryReader.ReadString();
        }

        [Restores(TCmd, "ValidateInternal")]
        public static bool Cmd_ValidateInternal(CMD_RequestSaveUpload self)
        {
            return !string.IsNullOrEmpty(self.m_id);
        }

        [Restores(TCmd, "ExecuteInternal")]
        public static void Cmd_ExecuteInternal(CMD_RequestSaveUpload self)
        {
            FeedbackData.DoSaveUpload(self.m_id);
        }
    }
}
