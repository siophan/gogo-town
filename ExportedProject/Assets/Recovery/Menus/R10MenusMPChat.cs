using System;
using Core.Common;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Networking.Chat;
using Core.UI.Menus.Chat;
using Core.UI.PlayerModules;
using Core.UISelection;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.Chat.* (pass 10, area menusmp): UIMenu_Chat (chat / emote wheel menu) and UIV_Chat (chat input field).
    // ISIL: UIMenu_Chat.txt, UIV_Chat.txt. InternalCalls: 0x183DE0758 = Time.frameCount, 0x183DE07B0 = Time.realtimeSinceStartup,
    // 0x183DE0070 = TouchScreenKeyboard.active. 0x180023C80 = StateHandler<bool>.Set(HandleId, bool),
    // 0x180016CB0 = StateHandler<bool>.Clear(HandleId), 0x180016F70 = Steamworks.Callback<T>.Dispose.
    public static class R10MenusMPChat {
        const string MC = "Core.UI.Menus.Chat.UIMenu_Chat";
        const string VC = "Core.UI.Menus.Chat.UIV_Chat";

        // ---------------- UIMenu_Chat ----------------
        // 0xD0 m_chat, 0xD8 m_emoteWheel, 0xE0 m_chatToggleAction, 0xE8 m_emoteToggleAction, 0xF0 m_uiCancelAction,
        // 0xF8 m_inputHandle, 0xFC m_wasPressed, 0xFD m_wasCancelEnabled.

        // get_CanPause: native returns false, same as the placeholder (not restored).

        // UIV_Chat.IsEditing body
        static bool ChatIsEditing(UIV_Chat a_chat) {
            TMP_InputField field = a_chat.m_inputField;
            if (field.isFocused && !string.IsNullOrEmpty(field.text)) return true;
            return a_chat.m_softwareKeyboardActive;
        }

        [Restores(MC, "get_IsEditing")]
        public static bool Menu_get_IsEditing(UIMenu_Chat self) => self.m_chat.IsEditing; // approx: inlined UIV_Chat.IsEditing

        [Restores(MC, "OnActivateInternal")]
        public static void Menu_OnActivateInternal(UIMenu_Chat self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            StateHandler<bool> pause = self.OwnerPlayer.m_inputModule.m_inputPauseOverrides;
            pause.Set(ref self.m_inputHandle, true); // approx: inlined StateHandler.Set(ref HandleId, T)
            self.m_chatToggleAction = self.OwnerPlayer.PlayerInput.actions.FindAction("Chat/Open_Chat", false);
            if (self.m_chatToggleAction != null) self.m_wasPressed = self.m_chatToggleAction.IsPressed();
            self.m_uiCancelAction = self.OwnerPlayer.PlayerInput.actions.FindAction("Chat/Close", false);
            self.m_emoteToggleAction = self.OwnerPlayer.PlayerInput.actions.FindAction("Chat/Open_Emote", false);
            if (self.m_emoteToggleAction != null) {
                bool was = self.m_wasPressed;
                self.m_wasPressed = self.m_emoteToggleAction.IsPressed() | was;
            }
        }

        [Restores(MC, "OnDeactivateInternal")]
        public static void Menu_OnDeactivateInternal(UIMenu_Chat self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.OwnerPlayer.m_inputModule.m_inputPauseOverrides.Clear(self.m_inputHandle);
        }

        [Restores(MC, "OnFocusSetInternal")]
        public static void Menu_OnFocusSetInternal(UIMenu_Chat self) {
            if (self.OwnerPlayer.m_chatModule.OpenRequest != PlayerChatModule.EOpenRequest.Chat) {
                self.m_emoteWheel.Activate(false);
                self.m_emoteWheel.SetFocus(); // approx: inlined UIV_EmoteWheel.SetFocus
                return;
            }
            self.m_chat.Activate(false);
            self.m_chat.SetFocus();
        }

        [Restores(MC, "DoUpdateInternal")]
        public static void Menu_DoUpdateInternal(UIMenu_Chat self, float a_deltaTime) {
            self.__base_DoUpdateInternal(a_deltaTime);
            if (!self.CanReceiveInputs()) return; // approx: inlined CanReceiveInputs
            if (self.ProcessClosePress(self.m_uiCancelAction)) return; // approx: inlined ProcessClosePress
            if (self.ProcessEmoteClose()) return; // approx: inlined ProcessEmoteClose
            self.ProcessChatPress(); // approx: inlined ProcessChatPress
        }

        [Restores(MC, "CanReceiveInputs")]
        public static bool Menu_CanReceiveInputs(UIMenu_Chat self) {
            if (!self.m_wasPressed) return true;
            bool pressed = false;
            if (self.m_chatToggleAction != null) pressed = self.m_chatToggleAction.IsPressed();
            if (self.m_emoteToggleAction != null) pressed |= self.m_emoteToggleAction.IsPressed();
            if (self.m_wasPressed & pressed) return false;
            if (!self.m_wasPressed) return true;
            if (pressed) return true;
            self.m_wasPressed = pressed;
            return false;
        }

        [Restores(MC, "IsPressed")]
        public static bool Menu_IsPressed(InputAction a_action) {
            return a_action != null && a_action.IsPressed() && a_action.phase == InputActionPhase.Performed;
        }

        [Restores(MC, "ProcessClosePress")]
        public static bool Menu_ProcessClosePress(UIMenu_Chat self, InputAction a_action) {
            if (!UIMenu_Chat.IsPressed(a_action)) return false; // approx: inlined IsPressed
            IUIStack.Close(typeof(UIMenu_Chat), self.OwnerActorId, false);
            return true;
        }

        [Restores(MC, "ProcessEmoteClose")]
        public static bool Menu_ProcessEmoteClose(UIMenu_Chat self) {
            if (!UIMenu_Chat.IsPressed(self.m_emoteToggleAction)) return false; // approx: inlined IsPressed
            return self.OwnerPlayer.m_chatModule.TryClose();
        }

        [Restores(MC, "ProcessChatPress")]
        public static void Menu_ProcessChatPress(UIMenu_Chat self) {
            if (!UIMenu_Chat.IsPressed(self.m_chatToggleAction)) return; // approx: inlined IsPressed
            self.OwnerPlayer.m_chatModule.TryClose();
        }

        // ---------------- UIV_Chat ----------------
        // 0x78 m_history, 0x80 m_inputField, 0x88 m_isInputLocked, 0x89 m_disabledSwitch, 0x8C m_lastSubmitFrame,
        // 0x90 m_softwareKeyboardActive, 0x94 m_keyboardDismissedFrame, 0x98 m_textCallback.

        [Restores(VC, ".ctor")]
        public static void Chat_Ctor(UIV_Chat self) {
            self.m_keyboardDismissedFrame = -1;
        }

        [Restores(VC, "get_IsEditing")]
        public static bool Chat_get_IsEditing(UIV_Chat self) => ChatIsEditing(self);

        [Restores(VC, "OnDeactivateInternal")]
        public static void Chat_OnDeactivateInternal(UIV_Chat self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.TryHideSoftKeyboard(); // approx: inlined TryHideSoftKeyboard
            self.UnlockControlsSwitch(); // approx: inlined UnlockControlsSwitch
            ChatHistory.InformChatStopped(self.OwnerActorId); // approx: inlined ChatHistory.InformChatStopped
        }

        [Restores(VC, "RegisterEventsInternal")]
        public static void Chat_RegisterEventsInternal(UIV_Chat self) {
            self.m_inputField.onSelect.AddListener(new UnityAction<string>(self.EVENT_OnSelect));
            self.m_inputField.onDeselect.AddListener(new UnityAction<string>(self.EVENT_OnDeselect));
            self.m_inputField.onSubmit.AddListener(new UnityAction<string>(self.EVENT_OnSubmit));
            self.m_inputField.onValueChanged.AddListener(new UnityAction<string>(self.EVENT_OnValueChanged));
        }

        [Restores(VC, "DeregisterEventsInternal")]
        public static void Chat_DeregisterEventsInternal(UIV_Chat self) {
            self.m_inputField.onSelect.RemoveListener(new UnityAction<string>(self.EVENT_OnSelect));
            self.m_inputField.onDeselect.RemoveListener(new UnityAction<string>(self.EVENT_OnDeselect));
            self.m_inputField.onSubmit.RemoveListener(new UnityAction<string>(self.EVENT_OnSubmit));
            self.m_inputField.onValueChanged.RemoveListener(new UnityAction<string>(self.EVENT_OnValueChanged));
        }

        [Restores(VC, "EVENT_OnDeselect")]
        public static void Chat_EVENT_OnDeselect(UIV_Chat self, string a_arg0) {
            if (Time.frameCount != self.m_lastSubmitFrame) return;
            if (Time.frameCount == self.m_keyboardDismissedFrame) return;
            self.SetFocus();
        }

        [Restores(VC, "EVENT_OnValueChanged")]
        public static void Chat_EVENT_OnValueChanged(UIV_Chat self, string a_obj) {
            ChatHistory.InformChatTyping(self.OwnerActorId); // approx: inlined ChatHistory.InformChatTyping
        }

        [Restores(VC, "SetFocus")]
        public static void Chat_SetFocus(UIV_Chat self) {
            self.LockControlsSwitch(); // approx: inlined LockControlsSwitch
            SelectionManager manager = SelectionManager.Instance;
            ELocalPlayerId playerId = self.OwnerPlayerId;
            GameObject target = self.m_inputField.gameObject;
            manager.Get(playerId).SetSelectedObject(target, true);
            self.m_inputField.ActivateInputField();
            self.TryShowSoftKeyboard(); // approx: inlined TryShowSoftKeyboard
        }

        [Restores(VC, "EVENT_OnSubmit")]
        public static void Chat_EVENT_OnSubmit(UIV_Chat self, string a_text) {
            if (!RuntimeDataManager.Instance.TryGetData(out ChatHistory history)) return;
            TouchScreenKeyboard keyboard = self.m_inputField.touchScreenKeyboard;
            bool keyboardActive = keyboard != null && keyboard.active;
            if (!string.IsNullOrWhiteSpace(a_text)) {
                ChatHistory.__f_m_listener(history).Send(self.OwnerActorId, a_text);
                self.OwnerPlayer.m_chatModule.m_lastMessageSendTime = Time.realtimeSinceStartup;
            }
            self.m_inputField.SetTextWithoutNotify(""); // approx: native calls the private TMP_InputField.SetText("", false); SetTextWithoutNotify(x) is exactly SetText(x, sendCallback: false) in the project's Unity.TextMeshPro.dll
            if (!keyboardActive) {
                self.SetFocus();
                return;
            }
            self.m_lastSubmitFrame = Time.frameCount;
        }

        [Restores(VC, "LockControlsSwitch")]
        public static void Chat_LockControlsSwitch(UIV_Chat self) {
            if (self.m_isInputLocked) return;
            self.m_disabledSwitch = !self.OwnerPlayer.PlayerInput.neverAutoSwitchControlSchemes;
            if (self.m_disabledSwitch) self.OwnerPlayer.PlayerInput.neverAutoSwitchControlSchemes = true;
            self.m_isInputLocked = true;
        }

        [Restores(VC, "UnlockControlsSwitch")]
        public static void Chat_UnlockControlsSwitch(UIV_Chat self) {
            if (!self.m_isInputLocked) return;
            if (self.m_disabledSwitch) {
                self.OwnerPlayer.PlayerInput.neverAutoSwitchControlSchemes = false;
                self.m_disabledSwitch = false;
            }
            self.m_isInputLocked = false;
        }

        [Restores(VC, "TryShowSoftKeyboard")]
        public static void Chat_TryShowSoftKeyboard(UIV_Chat self) {
            if (self.m_softwareKeyboardActive) return;
            if (!SteamManager.Initialized) return;
            self.m_textCallback = Steamworks.Callback<FloatingGamepadTextInputDismissed_t>.Create(
                new Steamworks.Callback<FloatingGamepadTextInputDismissed_t>.DispatchDelegate(self.OnGamepadTextInputDismissed));
            SteamUtils.ShowFloatingGamepadTextInput(
                EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeMultipleLines, 0, 0, 640, 480);
            self.m_softwareKeyboardActive = true;
        }

        [Restores(VC, "TryHideSoftKeyboard")]
        public static void Chat_TryHideSoftKeyboard(UIV_Chat self) {
            if (!self.m_softwareKeyboardActive) return;
            if (!SteamManager.Initialized) return;
            if (self.m_textCallback != null) {
                self.m_textCallback.Dispose();
                self.m_textCallback = null;
            }
            SteamUtils.DismissFloatingGamepadTextInput();
            self.m_softwareKeyboardActive = false;
        }

        [Restores(VC, "OnGamepadTextInputDismissed")]
        public static void Chat_OnGamepadTextInputDismissed(UIV_Chat self, FloatingGamepadTextInputDismissed_t pCallback) {
            self.m_inputField.OnDeselect(null);
            if (!SteamManager.Initialized) return;
            if (self.m_textCallback == null) return;
            self.m_textCallback.Dispose();
            self.m_textCallback = null;
            self.m_softwareKeyboardActive = false;
        }
    }
}
