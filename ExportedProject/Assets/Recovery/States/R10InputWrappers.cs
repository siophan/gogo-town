using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Core.Actors;
using Core.Actors.Types;
using Core.Debugging;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Chat;
using Core.Networking.Platforms;
using Core.Platform;
using Core.Player;
using Core.States;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.Menus.Chat;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.Phone;
using Core.UI.PlayerModules;
using Core.UISelection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/{PlayerChatModule,PlayerWrapperIdentityModule,PlayerWrapperBase,PlayerWrapper_Local,
    // PlayerWrapper_Remote,PlayerWrapperGlyphModule,PlayerInputActions}.txt + objdis of PlayerChatModule / PlayerWrapperIdentityModule.
    public static class R10InputWrappers
    {
        const string NS = "Core.Input.Wrapper.";

        // ---------------------------------------------------------------- PlayerChatModule

        [Restores(NS + "PlayerChatModule", "OnCleanInternal")]
        public static void Chat_OnCleanInternal(PlayerChatModule self)
        {
            PlayerInputActions actions = self.LocalSource.m_actions;
            if (self.m_chatAction != null)
            {
                self.m_chatAction.Disable();
                actions.RemoveEventListener(self.m_chatAction, new PlayerInputActions.InputDelegate(self.INPUT_TriggerChat),
                    PlayerInputActions.EEventType.PERFORMED, true);
                self.m_chatAction = null;
            }
            if (self.m_emoteAction != null)
            {
                self.m_emoteAction.Disable();
                actions.RemoveEventListener(self.m_emoteAction, new PlayerInputActions.InputDelegate(self.INPUT_TriggerEmote),
                    PlayerInputActions.EEventType.PERFORMED, true);
                self.m_emoteAction = null;
            }
            if (self.m_closeAction != null)
            {
                self.m_closeAction.Disable();
                self.m_closeAction = null;
            }
        }

        [Restores(NS + "PlayerChatModule", "OnGameReady")]
        public static void Chat_OnGameReady(PlayerChatModule self)
        {
            PlayerInputActions actions = self.LocalSource.m_actions;

            self.m_chatAction = self.LocalSource.PlayerInput.actions.FindAction("Chat/Open_Chat", false); // approx: inlined PlayerInput.actions
            if (self.m_chatAction == null)
            {
                Log.Error((object)"Unable to find Action Chat/Open_Chat", null);
            }
            else
            {
                actions.AddEventListener(self.m_chatAction, new PlayerInputActions.InputDelegate(self.INPUT_TriggerChat),
                    PlayerInputActions.EEventType.PERFORMED, false);
                self.m_chatAction.Enable();
            }

            self.m_emoteAction = self.LocalSource.PlayerInput.actions.FindAction("Chat/Open_Emote", false); // approx: inlined PlayerInput.actions
            if (self.m_emoteAction == null)
            {
                Log.Error((object)"Unable to find Action Chat/Open_Emote", null);
            }
            else
            {
                actions.AddEventListener(self.m_emoteAction, new PlayerInputActions.InputDelegate(self.INPUT_TriggerEmote),
                    PlayerInputActions.EEventType.PERFORMED, false);
                self.m_emoteAction.Enable();
            }

            self.m_closeAction = self.LocalSource.PlayerInput.actions.FindAction("Chat/Close", false); // approx: inlined PlayerInput.actions
            if (self.m_closeAction == null)
            {
                Log.Error((object)"Unable to find Action Chat/Close", null);
            }
            else
            {
                self.m_closeAction.Enable();
            }
        }

        [Restores(NS + "PlayerChatModule", "IgnoreInput")]
        public static bool Chat_IgnoreInput(PlayerChatModule self)
        {
            if (Time.realtimeSinceStartup - self.m_lastMessageSendTime < 0.5f)
                return true;
            if (self.Source.ActorId <= 0)
                return false;

            PlayerSelection selection = SelectionManager.Instance.Get(self.LocalSource.LocalId);
            var module = selection.ActiveModule;
            GameObject selected = module != null ? module.CurrentSelectedObject : null;
            if (selected)
            {
                UIS_TextInput textInput = selected.GetComponent<UIS_TextInput>();
                if (textInput)
                {
                    if (textInput.m_inputField.isFocused) // approx: inlined TMP_InputField.isFocused (m_AllowInput)
                        return true;
                    if (textInput.m_activated)
                        return true;
                }
            }

            if (IUIStack.IsActive(typeof(UIMenu_ManageV2), self.Source.ActorId, false))
                return true;
            if (!IUIStack.IsActive(typeof(UIMenu_Chat), self.Source.ActorId, false))
                return false;

            UIMenu_Chat chat = UIManager.Instance.m_playerStacks[self.LocalSource.LocalId].GetTopInstance<UIMenu_Chat>();
            if (!chat)
                return false;
            UIV_Chat chatVisual = chat.m_chat;
            var field = chatVisual.m_inputField;
            if (field.isFocused) // approx: inlined TMP_InputField.isFocused (m_AllowInput)
            {
                string text = field.text; // approx: native reads TMP_InputField.m_Text directly (inlined getter)
                if (text != null && text.Length > 0)
                    return true;
            }
            if (chatVisual.m_softwareKeyboardActive)
                return true;
            return false;
        }

        [Restores(NS + "PlayerChatModule", "IgnoreInput")]
        public static bool Chat_IgnoreInput(PlayerChatModule self, InputAction.CallbackContext a_context)
        {
            if (self.IgnoreInput())
                return true;
            PlayerInputActions actions = self.LocalSource.m_actions;
            return actions.GetActiveBindCountForControl(a_context.control) > 1;
        }

        [Restores(NS + "PlayerChatModule", "INPUT_TriggerEmote")]
        public static bool Chat_INPUT_TriggerEmote(PlayerChatModule self, InputAction.CallbackContext a_context)
        {
            if (self.IgnoreInput()) // approx: native inlines IgnoreInput(a_context) (IgnoreInput() + bind count > 1)
                return false;
            PlayerInputActions actions = self.LocalSource.m_actions;
            if (actions.GetActiveBindCountForControl(a_context.control) > 1) // approx: inlined CallbackContext.control
                return false;
            if (!self.CanOpen())
                return false;
            if (IUIStack.IsActive(typeof(UIMenu_Phone), self.Source.ActorId, false))
                return false;
            if (IUIStack.IsActive(typeof(UIMenu_Customisation), self.Source.ActorId, false))
                return false;
            Type chatType = typeof(UIMenu_Chat);
            if (IUIStack.IsActive(chatType, self.Source.ActorId, false))
                return false;
            self.OpenRequest = PlayerChatModule.EOpenRequest.Emote;
            IUIStack.Open(chatType, self.Source.ActorId, false);
            return true;
        }

        [Restores(NS + "PlayerChatModule", "INPUT_TriggerChat")]
        public static bool Chat_INPUT_TriggerChat(PlayerChatModule self, InputAction.CallbackContext a_context)
        {
            if (self.IgnoreInput()) // approx: native inlines IgnoreInput(a_context) (IgnoreInput() + bind count > 1)
                return false;
            PlayerInputActions actions = self.LocalSource.m_actions;
            if (actions.GetActiveBindCountForControl(a_context.control) > 1) // approx: inlined CallbackContext.control
                return false;
            if (!self.CanOpen())
                return false;
            if (!ChatHistory.CanChat())
                return false;
            Type chatType = typeof(UIMenu_Chat);
            if (IUIStack.IsActive(chatType, self.Source.ActorId, false))
                return false;
            self.OpenRequest = PlayerChatModule.EOpenRequest.Chat;
            IUIStack.Open(chatType, self.Source.ActorId, false);
            return true;
        }

        [Restores(NS + "PlayerChatModule", "CanOpen")]
        public static bool Chat_CanOpen(PlayerChatModule self)
        {
            return GameManager.Instance.StateMachine.CurrentState is GameState_Run;
        }

        [Restores(NS + "PlayerChatModule", "TryClose")]
        public static bool Chat_TryClose(PlayerChatModule self)
        {
            if (self.IgnoreInput())
                return false;
            IUIStack.Close(typeof(UIMenu_Chat), self.Source.ActorId, false);
            return true;
        }

        [Restores(NS + "PlayerChatModule", "InformMessageSent")]
        public static void Chat_InformMessageSent(PlayerChatModule self)
        {
            self.m_lastMessageSendTime = Time.realtimeSinceStartup;
        }

        // ---------------------------------------------------------------- PlayerWrapperIdentityModule

        [Restores(NS + "PlayerWrapperIdentityModule", "OnGameReady")]
        public static void Identity_OnGameReady(PlayerWrapperIdentityModule self)
        {
            ActorManager.Instance.m_components.Events.AddEventListener<PlayerActorType.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerComponentChanged));
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "OnCleanInternal")]
        public static void Identity_OnCleanInternal(PlayerWrapperIdentityModule self)
        {
            self.Avatar = null;
            ActorManager.Instance.m_components.Events.RemoveEventListener<PlayerActorType.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerComponentChanged));
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "EVENT_OnPlayerComponentChanged")]
        public static void Identity_EVENT_OnPlayerComponentChanged(PlayerWrapperIdentityModule self, int a_actorId)
        {
            if (a_actorId != self.Source.ActorId)
                return;
            self.TryBuildUser();
            var callback = PlayerManager.Instance.OnPlayerInfoUpdated;
            if (callback != null)
                callback.Invoke(a_actorId);
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "OnPlayerIdSet")]
        public static void Identity_OnPlayerIdSet(PlayerWrapperIdentityModule self)
        {
            self.TryBuildUser();
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "TrySetFromComponent")]
        public static void Identity_TrySetFromComponent(PlayerWrapperIdentityModule self, ref PlayerActorType.Component a_component)
        {
            if (!string.IsNullOrEmpty(a_component.SerializationFilename)) // approx: inlined String.IsNullOrEmpty (null test + Length > 0)
                self.m_serializationFilename = a_component.SerializationFilename;
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "TryBuildUser")]
        public static void Identity_TryBuildUser(PlayerWrapperIdentityModule self)
        {
            PlayerActorType.Component component;
            if (!PlayerActorType.Component.Components.TryGet(self.Source.ActorId, out component))
                return;
            if (component.UniqueOffset > 0)
            {
                self.Avatar = null;
                return;
            }
            IPlatform platform = PlatformController.__f_m_platform(PlatformController.Instance); // native reads m_platform directly
            IUserInfo userInfo;
            if (platform.TryGetUserFromString(component.UniqueId, out userInfo))
                self.Avatar = userInfo.Avatar;
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "OnDisposed")]
        public static void Identity_OnDisposed(PlayerWrapperIdentityModule self, bool a_isQuitting)
        {
            // native: the getter result is unused (the rest of the branch is compiled out)
            if (!a_isQuitting && self.Source.ActorId != 1)
            {
                bool unused = NetworkState.IsOnlineCoop;
            }
        }

        [Restores(NS + "PlayerWrapperIdentityModule", "OnIdentityResolved")]
        public static void Identity_OnIdentityResolved(PlayerWrapperIdentityModule self)
        {
            // native: the getter result is unused (the rest of the branch is compiled out)
            if (self.Source.ActorId != 1)
            {
                bool unused = NetworkState.IsOnlineCoop;
            }
        }

        // ---------------------------------------------------------------- PlayerWrapperBase / _Local / _Remote

        [Restores(NS + "PlayerWrapperBase", "GetDebugString")]
        public static string Base_GetDebugString(PlayerWrapperBase self)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(string.Format("Player {0}", self.ActorId)); // approx: inlined String.Format(string, object) (new ParamsArray + String.FormatHelper, mscorlib private)
            sb.Append(Environment.NewLine);
            self.GetDebugStringInternal(ref sb);
            return sb.ToString();
        }

        [Restores(NS + "PlayerWrapper_Local", "GetDebugStringInternal")]
        public static void Local_GetDebugStringInternal(PlayerWrapper_Local self, ref StringBuilder a_sb)
        {
            StringBuilder sb = a_sb;
            sb.Append("- Devices:");
            sb.Append(Environment.NewLine);
            foreach (InputDevice device in self.PlayerInput.devices)
            {
                StringBuilder target = a_sb;
                // approx: inlined String.Format(string, object, object, object) (ParamsArray + String.FormatHelper), InputControl.name (m_Name) and InputDevice.deviceId (m_DeviceId)
                string line = string.Format("\n  - '{0}' (id:{1}, type:{2})", device.name, device.deviceId,
                    device.GetType().GetFriendlyName());
                target.Append(line);
                target.Append(Environment.NewLine);
            }
        }

        [Restores(NS + "PlayerWrapper_Remote", "AddModules")]
        public static void Remote_AddModules(PlayerWrapper_Remote self)
        {
            UIStackPlayerModule_Remote module = new UIStackPlayerModule_Remote();
            module.m_requestedMenus = new List<Type>(); // approx: native inlines UIStackPlayerModule_Remote..ctor (field initialiser), written out
            self.m_uiStack = module;
            self.m_modules.Add(self.m_uiStack);
        }

        // ---------------------------------------------------------------- PlayerWrapperGlyphModule

        [Restores(NS + "PlayerWrapperGlyphModule", ".cctor")]
        public static void Glyph_cctor()
        {
            PlayerWrapperGlyphModule.GlyphCache = new Dictionary<InputGlyphDef, Dictionary<string, Sprite>>();
        }

        // ---------------------------------------------------------------- PlayerInputActions

        [Restores(NS + "PlayerInputActions", "GetActiveBindCountForControl")]
        public static int Actions_GetActiveBindCountForControl(PlayerInputActions self, InputControl a_contextControl)
        {
            int count = 0;
            foreach (InputActionMap map in self.InputActions.asset.actionMaps)
            {
                foreach (InputAction action in map)
                {
                    List<PlayerInputActions.CallbackDetails> callbacks;
                    if (!self.m_callbacks.TryGetValue(action.id, out callbacks)) // approx: inlined InputAction.id (GenerateId + new Guid)
                        continue;
                    if (callbacks.Count == 0)
                        continue;
                    if (!Enumerable.Contains<InputControl>(action.controls, a_contextControl))
                        continue;
                    count += callbacks.Count;
                }
            }
            return count;
        }
    }
}
