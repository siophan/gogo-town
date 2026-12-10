using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Audio;
using Core.Managers;
using Core.Twitch;
using Core.Twitch.Commands;
using Core.UI;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.States
{
    /// <summary>par7 twitchB: Twitch front end (UIMenu_Twitch, agent name labels, agent chat bubbles, sign-in panel).</summary>
    public static class P7TwitchBA
    {
        // Inlined TwitchSDKManager.get_IsAuthenticated (still a placeholder of the back end).
        static bool IsAuthenticatedInline(TwitchSDKManager m)
        {
            // approx: inlined TwitchSDKManager.IsAuthenticated
            if (!m.m_enabled || m.m_auth == null) return false;
            var cur = m.m_auth.Current;
            if (cur == null) return false;
            string token = cur.RefreshToken;
            return token != null && token.Length != 0;
        }

        // The events of TwitchSDKManager and their backing fields share one name in the publicized DLL (CS0229); native
        // inlines the add/remove accessors (Delegate.Combine/Remove + CompareExchange on the field), so the field is
        // updated directly by reflection.
        static void Ev(TwitchSDKManager a_mgr, string a_field, Delegate a_handler, bool a_add)
        {
            // approx: event backing field written by reflection (CS0229), native inlines the event accessor
            var f = typeof(TwitchSDKManager).GetField(a_field, System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            Delegate cur = (Delegate)f.GetValue(a_mgr);
            f.SetValue(a_mgr, a_add ? Delegate.Combine(cur, a_handler) : Delegate.Remove(cur, a_handler));
        }

        // ---------------------------------------------------------------- UIMenu_Twitch

        [Restores("Core.Twitch.UIMenu_Twitch", ".ctor")]
        public static void UIMenu_Twitch_ctor(UIMenu_Twitch self)
        {
            self.m_noStateColour = new Color(0.57f, 0.57f, 0.57f, 1f);
            self.m_connectedColour = new Color(0.36f, 0.66f, 0.33f, 1f);
            self.m_warningColour = new Color(0.66f, 0.56f, 0.14f, 1f);
            self.m_errorColour = new Color(0.66f, 0.15f, 0.17f, 1f);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "OnActivateInternal")]
        public static void UIMenu_Twitch_OnActivateInternal(UIMenu_Twitch self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshState();
            TwitchSDKManager mgr = SingletonManager<TwitchSDKManager>.Instance;
            using (ThreadSafeListPool<string>.Get(out List<string> commands))
            {
                mgr.m_twitchCommands.GetAllCommands(ref commands); // approx: inlined TwitchCommandsSO.GetAllCommands
                self.m_subContainers.text = string.Join(", ", commands);
            }
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "RegisterEventsInternal")]
        public static void UIMenu_Twitch_RegisterEventsInternal(UIMenu_Twitch self)
        {
            self.__base_RegisterEventsInternal();
            TwitchSDKManager mgr = SingletonManager<TwitchSDKManager>.Instance;
            Ev(mgr, "DeviceCodeReady", (Delegate)new Action<DeviceCodeInfo>(self.EVENT_OnDeviceCodeReady), true);
            Ev(mgr, "Authenticated", (Delegate)new Action(self.EVENT_RefreshState), true);
            Ev(mgr, "AuthFailed", (Delegate)new Action<string>(self.EVENT_AuthFailed), true);
            Ev(mgr, "NeedsReauthentication", (Delegate)new Action(self.EVENT_NeedsReauthentication), true);
            Ev(mgr, "ChatConnectionChanged", (Delegate)new Action<bool>(self.EVENT_ChatConnectionChanged), true);
            Ev(mgr, "SignedOut", (Delegate)new Action(self.EVENT_RefreshState), true);
            self.m_code_ConnectButton.OnSubmitted.AddListener(self.EVENT_OnCodeSubmit);
            self.m_connected_DisconnectButton.OnSubmitted.AddListener(self.EVENT_OnDisconnect);
            self.m_unconnected_ConnectButton.OnSubmitted.AddListener(self.EVENT_OnUnconnectedSubmit);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "DeregisterEventsInternal")]
        public static void UIMenu_Twitch_DeregisterEventsInternal(UIMenu_Twitch self)
        {
            self.__base_DeregisterEventsInternal();
            TwitchSDKManager mgr = SingletonManager<TwitchSDKManager>.Instance;
            Ev(mgr, "DeviceCodeReady", (Delegate)new Action<DeviceCodeInfo>(self.EVENT_OnDeviceCodeReady), false);
            Ev(mgr, "Authenticated", (Delegate)new Action(self.EVENT_RefreshState), false);
            Ev(mgr, "AuthFailed", (Delegate)new Action<string>(self.EVENT_AuthFailed), false);
            Ev(mgr, "NeedsReauthentication", (Delegate)new Action(self.EVENT_NeedsReauthentication), false);
            Ev(mgr, "ChatConnectionChanged", (Delegate)new Action<bool>(self.EVENT_ChatConnectionChanged), false);
            Ev(mgr, "SignedOut", (Delegate)new Action(self.EVENT_RefreshState), false);
            self.m_code_ConnectButton.OnSubmitted.RemoveListener(self.EVENT_OnCodeSubmit); // approx: inlined CallbackBase.RemoveListener
            self.m_connected_DisconnectButton.OnSubmitted.RemoveListener(self.EVENT_OnDisconnect);
            self.m_unconnected_ConnectButton.OnSubmitted.RemoveListener(self.EVENT_OnUnconnectedSubmit);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_OnDisconnect")]
        public static void UIMenu_Twitch_EVENT_OnDisconnect(UIMenu_Twitch self, UIV_ButtonWrapper a_obj)
        {
            self.ShowContainer(self.m_containerConnecting);
            SingletonManager<TwitchSDKManager>.Instance.SignOut();
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_ChatConnectionChanged")]
        public static void UIMenu_Twitch_EVENT_ChatConnectionChanged(UIMenu_Twitch self, bool a_obj)
        {
            self.m_chatConnected = a_obj;
            if (self.m_containerConnected.activeSelf)
                self.RefreshConnectionState();
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_NeedsReauthentication")]
        public static void UIMenu_Twitch_EVENT_NeedsReauthentication(UIMenu_Twitch self) => self.RefreshState();

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_AuthFailed")]
        public static void UIMenu_Twitch_EVENT_AuthFailed(UIMenu_Twitch self, string a_obj) => self.RefreshState();

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_RefreshState")]
        public static void UIMenu_Twitch_EVENT_RefreshState(UIMenu_Twitch self) => self.RefreshState();

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_OnDeviceCodeReady")]
        public static void UIMenu_Twitch_EVENT_OnDeviceCodeReady(UIMenu_Twitch self, DeviceCodeInfo a_obj) => self.ShowDeviceCode(a_obj);

        [Restores("Core.Twitch.UIMenu_Twitch", "DoLateUpdateInternal")]
        public static void UIMenu_Twitch_DoLateUpdateInternal(UIMenu_Twitch self, float a_deltaTime)
        {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (self.m_isWaitingForCode)
                self.ProcessPendingCode(a_deltaTime);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "ShowContainer")]
        public static void UIMenu_Twitch_ShowContainer(UIMenu_Twitch self, GameObject a_gameObject)
        {
            self.m_containerConnected.SetActive(self.m_containerConnected == a_gameObject);
            self.m_containerCode.SetActive(self.m_containerCode == a_gameObject);
            self.m_containerConnecting.SetActive(self.m_containerConnecting == a_gameObject);
            self.m_containerUnconnected.SetActive(self.m_containerUnconnected == a_gameObject);
            if (self.m_containerConnected == a_gameObject)
                self.m_connected_DisconnectButton.Select(true);
            else if (self.m_containerCode == a_gameObject)
                self.m_code_ConnectButton.Select(true);
            else if (self.m_containerUnconnected == a_gameObject)
                self.m_unconnected_ConnectButton.Select(true);
            else
                SingletonManager<SelectionManager>.Instance.ClearSelection(self.OwnerPlayerId);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "RefreshState")]
        public static void UIMenu_Twitch_RefreshState(UIMenu_Twitch self)
        {
            TwitchSDKManager mgr = SingletonManager<TwitchSDKManager>.Instance;
            if (IsAuthenticatedInline(mgr))
            {
                // approx: inlined TwitchSDKManager.IsChatConnected
                self.m_chatConnected = mgr.m_eventSub != null && EventSubClient.__f_m_connectionUp(mgr.m_eventSub);
                self.m_colourStatusImage.color = self.m_connectedColour;
                self.m_titleLabel.Set(self.m_title_Linked); // approx: inlined LocalizedTextComponent.Set
                self.ShowContainer(self.m_containerConnected);
                // approx: inlined TwitchSDKManager.BroadcasterLogin
                string login = mgr.m_auth == null || mgr.m_auth.Current == null ? null : mgr.m_auth.Current.Login;
                self.m_connected_UserLabel.text = login;
                self.RefreshConnectionState();
                return;
            }
            self.ShowContainer(self.m_containerUnconnected);
            self.m_colourStatusImage.color = self.m_noStateColour;
            self.m_titleLabel.Set(self.m_title_TwitchAccount);
            self.m_unconnected_ConnectButton.SetLabel(self.m_prompt_Connect);
            self.m_unconnectedLabel.Set(self.m_text_Connect);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "RefreshConnectionState")]
        public static void UIMenu_Twitch_RefreshConnectionState(UIMenu_Twitch self)
        {
            if (self.m_chatConnected)
            {
                self.m_connected_StatusLabel.Set(self.m_connectedString); // approx: inlined LocalizedTextComponent.Set
                self.m_connected_Image.sprite = self.m_connectedSprite;
                return;
            }
            self.m_connected_StatusLabel.Set(self.m_reconnectingString);
            self.m_connected_Image.sprite = self.m_connectingSprite;
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "ShowDeviceCode")]
        public static void UIMenu_Twitch_ShowDeviceCode(UIMenu_Twitch self, DeviceCodeInfo a_obj)
        {
            self.m_colourStatusImage.color = self.m_warningColour;
            self.m_titleLabel.Set(self.m_title_EnterCode); // approx: inlined LocalizedTextComponent.Set
            self.m_timeRemaining = a_obj.ExpiresInSeconds;
            self.m_pendingDeviceCode = a_obj;
            self.m_lastTime = a_obj.ExpiresInSeconds;
            self.m_isWaitingForCode = true;
            self.ShowContainer(self.m_containerCode);
            self.m_codeLabel.text = a_obj.UserCode;
            self.m_waitingForCodeString.SetParameter("time", UIMenu_Twitch.FormatCountdown(a_obj.ExpiresInSeconds));
            self.m_waitingForCodeLabel.text = self.m_waitingForCodeString.GetTranslation();
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            self.m_code_fgBar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "ProcessPendingCode")]
        public static void UIMenu_Twitch_ProcessPendingCode(UIMenu_Twitch self, float a_deltaTime)
        {
            self.m_timeRemaining -= a_deltaTime;
            int seconds = Mathf.CeilToInt(self.m_timeRemaining);
            if (self.m_lastTime == seconds) return;
            self.m_lastTime = seconds;
            self.m_waitingForCodeString.SetParameter("time", UIMenu_Twitch.FormatCountdown(seconds));
            self.m_waitingForCodeLabel.text = self.m_waitingForCodeString.GetTranslation();
            float fraction = (float)self.m_lastTime / (float)self.m_pendingDeviceCode.ExpiresInSeconds;
            RectTransform fg = self.m_code_fgBar.rectTransform;
            RectTransform bg = self.m_code_bgBar.rectTransform;
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            fg.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, bg.rect.width * fraction);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_OnCodeSubmit")]
        public static void UIMenu_Twitch_EVENT_OnCodeSubmit(UIMenu_Twitch self, UIV_ButtonWrapper a_obj)
        {
            SingletonManager<TwitchSDKManager>.Instance.TryOpenDeviceCodeURL(self.m_pendingDeviceCode);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "FormatCountdown")]
        public static string UIMenu_Twitch_FormatCountdown(int a_seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(Math.Max(a_seconds, 0));
            return string.Format("{0}:{1:D2}", (int)span.TotalMinutes, span.Seconds);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "RefreshUnconnectedState")]
        public static void UIMenu_Twitch_RefreshUnconnectedState(UIMenu_Twitch self)
        {
            self.m_colourStatusImage.color = self.m_noStateColour;
            self.m_titleLabel.Set(self.m_title_TwitchAccount); // approx: inlined LocalizedTextComponent.Set
            self.m_unconnected_ConnectButton.SetLabel(self.m_prompt_Connect);
            self.m_unconnectedLabel.Set(self.m_text_Connect);
        }

        [Restores("Core.Twitch.UIMenu_Twitch", "EVENT_OnUnconnectedSubmit")]
        public static void UIMenu_Twitch_EVENT_OnUnconnectedSubmit(UIMenu_Twitch self, UIV_ButtonWrapper a_obj)
        {
            self.ShowContainer(self.m_containerConnecting);
            SingletonManager<TwitchSDKManager>.Instance.BeginAuthentication();
        }

        // ---------------------------------------------------------------- UIV_TwitchAgentChat

        [Restores("Core.Twitch.UIV_TwitchAgentChat", ".ctor")]
        public static void UIV_TwitchAgentChat_ctor(UIV_TwitchAgentChat self)
        {
            self.m_maxBubbleWidth = 200f;
            self.m_timeToResize = 0.3f;
            self.m_useTypeWriterEffect = true;
            self.m_queue = new Queue<string>();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "OnActivateInternal")]
        public static void UIV_TwitchAgentChat_OnActivateInternal(UIV_TwitchAgentChat self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState)
                self.m_desiredActiveState = UIBehaviour.EState.True;
            self.m_visibility.alpha = 0f;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "OnDeactivateAction")]
        public static void UIV_TwitchAgentChat_OnDeactivateAction(UIV_TwitchAgentChat self)
        {
            self.__base_OnDeactivateAction();
            self.m_currentMessage = string.Empty;
            self.m_queue.Clear();
            self.m_visibility.alpha = 0f;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "AddBinds")]
        public static void UIV_TwitchAgentChat_AddBinds(UIV_TwitchAgentChat self)
        {
            self.UserId = string.Empty;
            if (SingletonManager<TwitchSDKManager>.Instance != null
                && SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache != null)
            {
                TwitchActorNameCache cache = SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache;
                // approx: inlined TwitchActorNameCache.TryGetUserIdForActorId
                if (TwitchActorNameCache.__f_m_actorIdToUserId(cache).TryGetValue(self.BindTarget, out string userId))
                    self.UserId = userId;
            }
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "RemoveBinds")]
        public static void UIV_TwitchAgentChat_RemoveBinds(UIV_TwitchAgentChat self)
        {
            self.UserId = string.Empty;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "RegisterEventsInternal")]
        public static void UIV_TwitchAgentChat_RegisterEventsInternal(UIV_TwitchAgentChat self)
        {
            if (SingletonManager<TwitchSDKManager>.Instance != null
                && SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache != null)
            {
                SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache.OnChatMessage.AddListener(self.EVENT_OnChatMessage);
            }
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "DeregisterEventsInternal")]
        public static void UIV_TwitchAgentChat_DeregisterEventsInternal(UIV_TwitchAgentChat self)
        {
            if (SingletonManager<TwitchSDKManager>.Instance != null
                && SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache != null)
            {
                // approx: inlined CallbackBase.RemoveListener
                SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache.OnChatMessage.RemoveListener(self.EVENT_OnChatMessage);
            }
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "DoLateUpdateInternal")]
        public static void UIV_TwitchAgentChat_DoLateUpdateInternal(UIV_TwitchAgentChat self, float a_deltaTime)
        {
            if (self.m_currentMessage == null || self.m_currentMessage.Length <= 0) return;
            if (!self.DoResize(a_deltaTime)) return;
            self.m_currentDisplayTime -= a_deltaTime;
            if (0f < self.m_currentDisplayTime) return;
            self.m_currentMessage = string.Empty;
            self.TryProcessQueue();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "AssignUser")]
        public static void UIV_TwitchAgentChat_AssignUser(UIV_TwitchAgentChat self, string a_id)
        {
            self.UserId = a_id;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "EVENT_OnChatMessage")]
        public static void UIV_TwitchAgentChat_EVENT_OnChatMessage(UIV_TwitchAgentChat self, string a_userId, string a_msg)
        {
            if (a_userId != self.UserId) return;
            self.m_queue.Enqueue(a_msg);
            self.TryProcessQueue();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "EnqueueMessage")]
        public static void UIV_TwitchAgentChat_EnqueueMessage(UIV_TwitchAgentChat self, string a_msg)
        {
            self.m_queue.Enqueue(a_msg);
            self.TryProcessQueue();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "TryProcessQueue")]
        public static void UIV_TwitchAgentChat_TryProcessQueue(UIV_TwitchAgentChat self)
        {
            if (self.m_currentMessage != null && self.m_currentMessage.Length > 0) return;
            if (self.m_queue.Count != 0)
            {
                self.m_currentMessage = self.m_queue.Dequeue();
                self.m_currentDisplayTime = self.m_messageDisplayTime;
                self.SetText(self.m_currentMessage);
                self.m_visibility.DOFade(1f, 0.3f);
                return;
            }
            self.m_visibility.DOFade(0f, 0.3f);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "DoResize")]
        public static bool UIV_TwitchAgentChat_DoResize(UIV_TwitchAgentChat self, float a_deltaTime)
        {
            self.m_resizeTime = a_deltaTime + self.m_resizeTime;
            if (self.m_timeToResize > self.m_resizeTime)
            {
                float t = self.m_resizeTime / self.m_timeToResize;
                float tw = 0f > t ? 0f : (t > 1f ? 1f : t);
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    (self.m_preferredValues.x - self.m_oldSize.x) * tw + self.m_oldSize.x);
                float th = 0f > t ? 0f : (t > 1f ? 1f : t);
                // approx: inlined RectTransform.SetSizeWithCurrentAnchors
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    (self.m_preferredValues.y - self.m_oldSize.y) * th + self.m_oldSize.y);
            }
            else if (!self.m_sizeSet)
            {
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_preferredValues.x);
                // approx: inlined RectTransform.SetSizeWithCurrentAnchors
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, self.m_preferredValues.y);
                self.m_text.gameObject.SetActive(true);
                self.m_sizeSet = true;
            }
            return self.m_sizeSet;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentChat", "SetText")]
        public static void UIV_TwitchAgentChat_SetText(UIV_TwitchAgentChat self, string a_text)
        {
            bool same = self.m_text.text == a_text;
            self.m_text.text = a_text;
            if (!same)
            {
                self.m_text.gameObject.SetActive(false);
                self.m_oldSize = self.m_preferredValues;
                // approx: inlined TMP_Text.GetPreferredValues(float, float)
                Vector2 pref = self.m_text.GetPreferredValues(self.m_maxBubbleWidth, 2147483648f);
                float w = self.m_textPadding + self.m_textPadding + pref.x;
                float h = self.m_textPadding + self.m_textPadding + pref.y;
                self.m_preferredValues.y = h;
                self.m_preferredValues.x = w;
                if (40f > w)
                {
                    w = 40f;
                }
                else
                {
                    float max = self.m_textPadding + self.m_textPadding + self.m_maxBubbleWidth;
                    if (w > max) w = max;
                }
                self.m_preferredValues.x = w;
                self.m_resizeTime = 0f;
                self.m_sizeSet = false;
            }
            if (self.m_appearSound != null)
                SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_appearSound, false, false);
        }

        // ---------------------------------------------------------------- UIV_TwitchAgentName

        [Restores("Core.Twitch.UIV_TwitchAgentName", "Set")]
        public static void UIV_TwitchAgentName_Set(UIV_TwitchAgentName self, int a_actorId, string a_name)
        {
            self.ActorId = a_actorId;
            self.m_label.text = a_name;
            self.m_chat.Bind(a_actorId);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentName", "OnActivateInternal")]
        public static void UIV_TwitchAgentName_OnActivateInternal(UIV_TwitchAgentName self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState)
                self.m_desiredActiveState = UIBehaviour.EState.True;
            self.m_label.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            self.m_label.rectTransform.DOJumpAnchorPos(Vector2.zero, 0.2f, 1, 0.3f, false);
        }

        // ---------------------------------------------------------------- UIV_TwitchAgentNames

        [Restores("Core.Twitch.UIV_TwitchAgentNames", ".ctor")]
        public static void UIV_TwitchAgentNames_ctor(UIV_TwitchAgentNames self)
        {
            self.m_searchSize = 4;
            self.m_ignoredActors = new HashSet<int>();
            self.m_activeLabels = new List<UIV_TwitchAgentName>();
            self.m_actorToLabel = new Dictionary<int, UIV_TwitchAgentName>();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", ".cctor")]
        public static void UIV_TwitchAgentNames_cctor()
        {
            UIV_TwitchAgentNames.s_actorCache = new List<int>();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "get_DesiredActiveState")]
        public static bool UIV_TwitchAgentNames_get_DesiredActiveState(UIV_TwitchAgentNames self)
        {
            return IsAuthenticatedInline(SingletonManager<TwitchSDKManager>.Instance);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "OnActivateInternal")]
        public static void UIV_TwitchAgentNames_OnActivateInternal(UIV_TwitchAgentNames self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState)
                self.m_desiredActiveState = UIBehaviour.EState.True;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "OnDeactivateInternal")]
        public static void UIV_TwitchAgentNames_OnDeactivateInternal(UIV_TwitchAgentNames self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.ReturnAllLabels();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "RegisterEventsInternal")]
        public static void UIV_TwitchAgentNames_RegisterEventsInternal(UIV_TwitchAgentNames self)
        {
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroying);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "DeregisterEventsInternal")]
        public static void UIV_TwitchAgentNames_DeregisterEventsInternal(UIV_TwitchAgentNames self)
        {
            // approx: inlined CallbackBase.RemoveListener
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroying);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "DoLateUpdateInternal")]
        public static void UIV_TwitchAgentNames_DoLateUpdateInternal(UIV_TwitchAgentNames self, float a_deltaTime)
        {
            if (IsAuthenticatedInline(SingletonManager<TwitchSDKManager>.Instance))
            {
                PositionModule.Component playerPos = PositionModule.Component.Components.Get(self.OwnerActorId);
                self.TryAddNewLabels(ref playerPos);
                self.ProcessLabels(ref playerPos);
                return;
            }
            self.ReturnAllLabels();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "TryAddNewLabels")]
        public static void UIV_TwitchAgentNames_TryAddNewLabels(UIV_TwitchAgentNames self, ref PositionModule.Component a_playerPosC)
        {
            UIV_TwitchAgentNames.s_actorCache.Clear();
            SingletonManager<ActorManager>.Instance.GetAgentsSpatial(PositionModule.Component.__f_m_levelPosition(ref a_playerPosC),
                self.m_searchSize, ref UIV_TwitchAgentNames.s_actorCache, false);
            foreach (int actorId in UIV_TwitchAgentNames.s_actorCache)
            {
                if (self.m_ignoredActors.Contains(actorId)) continue;
                if (self.m_actorToLabel.ContainsKey(actorId)) continue;
                if (!self.TryAssignLabel(actorId))
                    self.m_ignoredActors.Add(actorId);
            }
            for (int i = self.m_activeLabels.Count - 1; i >= 0; i--)
            {
                if (!UIV_TwitchAgentNames.s_actorCache.Contains(self.m_activeLabels[i].ActorId))
                    self.ReturnLabel(self.m_activeLabels[i].ActorId);
            }
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "ProcessLabels")]
        public static void UIV_TwitchAgentNames_ProcessLabels(UIV_TwitchAgentNames self, ref PositionModule.Component a_playerPosC)
        {
            if (self.m_activeLabels.Count == 0) return;
            foreach (UIV_TwitchAgentName label in self.m_activeLabels)
                self.UpdatePosition(label, ref a_playerPosC);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "EVENT_OnActorDestroying")]
        public static void UIV_TwitchAgentNames_EVENT_OnActorDestroying(UIV_TwitchAgentNames self, int a_actorId)
        {
            if (SingletonManager<ActorManager>.Instance.m_agents.Contains(a_actorId))
                self.ReturnLabel(a_actorId);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "TryAssignLabel")]
        public static bool UIV_TwitchAgentNames_TryAssignLabel(UIV_TwitchAgentNames self, int a_actorId)
        {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out VisualModule.Component visC)) return false;
            if (visC.State != VisualModule.Component.EState.Visible) return false;
            if (!NPCArchetypeSO.TryGetArchetype(a_actorId, out NPCArchetypeSO _)) return false;
            if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent actorC)) return false;
            string name = actorC.CustomUserString;
            if (name == null || name.Length == 0) return false;
            UIV_TwitchAgentName label = self.m_parent.CreatePooledChild(self.m_namePrefab, (Transform)self.m_nameContainer);
            self.m_activeLabels.Add(label);
            self.m_actorToLabel.Add(a_actorId, label);
            // approx: inlined UIV_TwitchAgentName.Set
            label.ActorId = a_actorId;
            label.m_label.text = name;
            label.m_chat.Bind(a_actorId);
            return true;
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "ReturnLabel")]
        public static void UIV_TwitchAgentNames_ReturnLabel(UIV_TwitchAgentNames self, int a_actorId)
        {
            if (self.m_actorToLabel.Remove(a_actorId, out UIV_TwitchAgentName label))
            {
                self.m_parent.ReturnPooledChild(self.m_namePrefab, label);
                self.m_activeLabels.Remove(label);
            }
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "ReturnAllLabels")]
        public static void UIV_TwitchAgentNames_ReturnAllLabels(UIV_TwitchAgentNames self)
        {
            self.m_parent.ReturnAllChildren(self.m_namePrefab, ref self.m_activeLabels);
            self.m_activeLabels.Clear();
            self.m_actorToLabel.Clear();
            self.m_ignoredActors.Clear();
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "UpdatePosition")]
        public static void UIV_TwitchAgentNames_UpdatePosition(UIV_TwitchAgentNames self, UIV_TwitchAgentName a_label, ref PositionModule.Component a_playerPosition)
        {
            // approx: inlined TryGetVisualPosition
            int actorId = a_label.ActorId;
            if (PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component posC)
                && PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)).LevelIndex
                   == PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref a_playerPosition)).LevelIndex)
            {
                Vector3 world = posC.UnityWorldPosition;
                world = new Vector3(world.x + 0f, world.y + 1f, world.z + 0f);
                if (self.TryGetVisualToScreenPoint(world, out Vector2 screen))
                {
                    a_label.transform.position = new Vector3(screen.x, screen.y, 0f);
                    a_label.Activate(true);
                    return;
                }
            }
            a_label.Deactivate(true);
        }

        [Restores("Core.Twitch.UIV_TwitchAgentNames", "TryGetVisualPosition")]
        public static bool UIV_TwitchAgentNames_TryGetVisualPosition(UIV_TwitchAgentNames self, int a_actorId, ref PositionModule.Component a_playerPosition, out Vector3 a_position)
        {
            a_position = default;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component posC)) return false;
            if (PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)).LevelIndex
                != PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref a_playerPosition)).LevelIndex) return false;
            a_position = posC.UnityWorldPosition;
            a_position.x += 0f;
            a_position.z += 0f;
            a_position.y += 1f;
            return true;
        }

        // ---------------------------------------------------------------- UIV_TwitchSignIn

        [Restores("Core.Twitch.UIV_TwitchSignIn", "RegisterEventsInternal")]
        public static void UIV_TwitchSignIn_RegisterEventsInternal(UIV_TwitchSignIn self)
        {
            // natively empty (no base call)
        }

        [Restores("Core.Twitch.UIV_TwitchSignIn", "Build")]
        public static void UIV_TwitchSignIn_Build(UIV_TwitchSignIn self, RectTransform a_optionsContainer)
        {
            self.transform.SetAsLastSibling();
            self.Activate(false);
        }

        [Restores("Core.Twitch.UIV_TwitchSignIn", "RebuildNavigation")]
        public static void UIV_TwitchSignIn_RebuildNavigation(UIV_TwitchSignIn self, List<Core.Options.UI.Controls.UIV_OptionsControl> a_activeControls)
        {
            // natively empty
        }
    }
}
