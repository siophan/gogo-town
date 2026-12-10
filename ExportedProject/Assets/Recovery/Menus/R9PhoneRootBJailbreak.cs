using System;
using System.Collections.Generic;
using Core.Audio;
using Core.GameData;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Jailbreak;
using Core.UI.Visuals.Buttons;
using DG.Tweening;
using Jailbreak;
using Jailbreak.Editor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using EMode = Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak.EMode;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Jailbreak.txt (objdis 0x1806c2730 OnModeSet, Notify, OnSequenceComplete).
    // Fields: m_inputPrefab +232, m_onScreenKeyboardContainer +240, m_keyboard +248, m_inputContainer +256, m_inputGroup +264,
    // m_funkyImage +272, m_successSound +280, m_bannedControls +288, m_mode +296, m_activeInput +304, m_activeControls +312,
    // m_currentCodes +320, m_controlType +328, m_bannedControlList +336, m_sequence +344.
    // get_CanProcessInput / TryBack / Clear are already restored.
    public static class R9PhoneRootBJailbreak
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak";

        static EMode ModeFor(InputManager.EControlType a_type) =>
            a_type != InputManager.EControlType.MKB ? EMode.Entry_Controller : EMode.Entry_MKB;

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Jailbreak self)
        {
            self.m_activeInput = new List<UIV_JailbreakInput>();
            self.m_activeControls = new List<string>();
            self.m_currentCodes = new List<JailbreakElementCode.Instance>();
        }

        [Restores(T, "SetModeBasedOnController")]
        public static void SetModeBasedOnController(UIMenu_PhoneApp_Jailbreak self)
        {
            self.m_mode = ModeFor(self.m_controlType);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Jailbreak self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_controlType = self.OwnerPlayer.ActiveControllerType;
            self.m_mode = ModeFor(self.m_controlType); // inlined SetModeBasedOnController
            self.Clear();
            self.m_currentCodes.Clear();
            SingletonManager<GameDataManager>.Instance.m_jailbreak.GetElements(ref self.m_currentCodes);
            self.CacheBannedControls();
            self.OnModeSet();
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Jailbreak self) => self.OnModeSet();

        [Restores(T, "OnModeSet")]
        public static void OnModeSet(UIMenu_PhoneApp_Jailbreak self)
        {
            self.m_onScreenKeyboardContainer.gameObject.SetActive(self.m_mode == EMode.Entry_Controller);
            if (self.m_mode == EMode.Entry_Controller)
                self.m_keyboard[0].Select(true);
            if (self.m_mode != EMode.Entry_Controller)
            {
                self.m_inputContainer.offsetMax = Vector2.zero;
                return;
            }
            Vector2 offsetMax = self.m_inputContainer.offsetMax;
            Rect keyboardRect = self.m_onScreenKeyboardContainer.rect;
            self.m_inputContainer.offsetMax = new Vector2(offsetMax.x, keyboardRect.height);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Jailbreak self)
        {
            self.__base_RegisterEventsInternal();
            InputSystem.onEvent += new Action<InputEventPtr, InputDevice>(self.EVENT_OnInputEvent);
            SingletonManager<InputManager>.Instance.OnControllerChange.AddListener(
                new Action<ELocalPlayerId, InputManager.EControlType>(self.EVENT_OnControllerChanged));
            UIV_LabelButton[] keyboard = self.m_keyboard;
            for (int i = 0; i < keyboard.Length; i++)
                keyboard[i].OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnKeyboardButtonSubmit));
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Jailbreak self)
        {
            self.__base_DeregisterEventsInternal();
            InputSystem.onEvent -= new Action<InputEventPtr, InputDevice>(self.EVENT_OnInputEvent);
            SingletonManager<InputManager>.Instance.OnControllerChange.RemoveListener(
                new Action<ELocalPlayerId, InputManager.EControlType>(self.EVENT_OnControllerChanged));
            UIV_LabelButton[] keyboard = self.m_keyboard;
            for (int i = 0; i < keyboard.Length; i++)
                keyboard[i].OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnKeyboardButtonSubmit));
        }

        [Restores(T, "EVENT_OnKeyboardButtonSubmit")]
        public static void EVENT_OnKeyboardButtonSubmit(UIMenu_PhoneApp_Jailbreak self, UIV_ButtonWrapper a_obj)
        {
            if (self.m_mode != EMode.Entry_Controller) return;
            if (!(a_obj is UIV_LabelButton labelButton)) return;
            string text = labelButton.m_label.text;
            UIV_JailbreakInput input = self.CreatePooledChild(self.m_inputPrefab, self.m_inputContainer);
            input.Set(text);
            self.m_activeInput.Add(input);
            if (self.CheckInput(out JailbreakElementCollection.JailbreakElement element))
                self.Notify(element);
        }

        [Restores(T, "CacheBannedControls")]
        public static void CacheBannedControls(UIMenu_PhoneApp_Jailbreak self)
        {
            if (self.m_bannedControlList != null) return;
            self.m_bannedControlList = new List<InputControl>();
            string[] banned = self.m_bannedControls;
            for (int i = 0; i < banned.Length; i++)
                self.m_bannedControlList.Add(InputSystem.FindControl(banned[i]));
        }

        [Restores(T, "EVENT_OnControllerChanged")]
        public static void EVENT_OnControllerChanged(UIMenu_PhoneApp_Jailbreak self, ELocalPlayerId a_playerId, InputManager.EControlType a_controlType)
        {
            if (a_controlType == self.m_controlType) return;
            self.m_controlType = a_controlType;
            if (self.m_mode == EMode.Notification) return;
            self.m_mode = ModeFor(a_controlType);
            self.Clear();
            self.OnModeSet();
        }

        [Restores(T, "EVENT_OnInputEvent")]
        public static void EVENT_OnInputEvent(UIMenu_PhoneApp_Jailbreak self, InputEventPtr a_ptr, InputDevice a_device)
        {
            if (self.m_mode != EMode.Entry_MKB) return;
            if (!a_ptr.IsA<StateEvent>() && !a_ptr.IsA<DeltaStateEvent>()) return;
            // flags value 2 = Enumerate.IgnoreControlsInCurrentState in this project's Unity.InputSystem.dll
            foreach (InputControl control in a_ptr.EnumerateControls(InputControlExtensions.Enumerate.IgnoreControlsInCurrentState, null, 0f))
            {
                string layout = control.layout;
                if (layout != "Button" && layout != "Key") continue;
                if (!self.OwnerPlayer.OwnsControl(control)) continue;
                if (self.IsBanned(control)) continue;
                if (control.magnitude < 1f) continue;
                self.TryPress(control);
            }
        }

        [Restores(T, "IsBanned")]
        public static bool IsBanned(UIMenu_PhoneApp_Jailbreak self, InputControl a_control)
        {
            foreach (InputControl banned in self.m_bannedControlList)
            {
                if (ReferenceEquals(a_control, banned)) return true;
            }
            return false;
        }

        [Restores(T, "TryPress")]
        public static void TryPress(UIMenu_PhoneApp_Jailbreak self, InputControl a_control)
        {
            if (!(a_control is KeyControl)) return;
            if (self.m_activeInput.Count >= 10)
            {
                self.Clear();
                return;
            }
            UIV_JailbreakInput input = self.CreatePooledChild(self.m_inputPrefab, self.m_inputContainer);
            input.Set(a_control);
            self.m_activeInput.Add(input);
            if (self.CheckInput(out JailbreakElementCollection.JailbreakElement element))
                self.Notify(element);
        }

        [Restores(T, "Notify")]
        public static void Notify(UIMenu_PhoneApp_Jailbreak self, JailbreakElementCollection.JailbreakElement a_element)
        {
            self.m_onScreenKeyboardContainer.gameObject.SetActive(false);
            self.m_mode = EMode.Notification;
            if (self.m_sequence != null && self.m_sequence.active)
                self.m_sequence.Kill(false);
            self.m_sequence = DOTween.Sequence();
            self.m_sequence.Insert(0f, self.m_funkyImage.DOColor(new Color(0f, 1f, 0f, 1f), 0.5f));
            self.m_sequence.Insert(0f, self.m_inputContainer.DOScale(Vector3.one * 0.5f, 2.5f));
            self.m_sequence.Insert(0f, self.m_inputGroup.DOFade(0f, 2f));
            self.m_sequence.Insert(2f, self.m_funkyImage.DOColor(new Color(1f, 1f, 1f, 1f), 0.5f));
            self.m_sequence.OnComplete(new TweenCallback(self.OnSequenceComplete));
            if (self.m_successSound)
                SingletonManager<AudioManager>.Instance.PlaySoundUI(self.m_successSound, 0f);
            // 0x180012EC0 = TweenExtensions.Play<Sequence> (null / active / isSequenced checks, then TweenManager.Play)
            self.m_sequence.Play();
        }

        [Restores(T, "OnSequenceComplete")]
        public static void OnSequenceComplete(UIMenu_PhoneApp_Jailbreak self)
        {
            self.m_mode = ModeFor(self.m_controlType); // inlined SetModeBasedOnController
            self.m_inputGroup.alpha = 1f;
            self.m_inputContainer.localScale = Vector3.one;
            self.Clear();
            self.OnModeSet();
        }

        [Restores(T, "CheckInput")]
        public static bool CheckInput(UIMenu_PhoneApp_Jailbreak self, out JailbreakElementCollection.JailbreakElement a_element)
        {
            self.m_activeControls.Clear();
            foreach (UIV_JailbreakInput input in self.m_activeInput)
                self.m_activeControls.Add(input.m_text.text); // inlined UIV_JailbreakInput.GetValue
            JailbreakSO.Instance jailbreak = SingletonManager<GameDataManager>.Instance.m_jailbreak;
            foreach (JailbreakElementCode.Instance code in self.m_currentCodes)
            {
                if (!code.MatchesExactlyKeyboard(self.m_activeControls)) continue;
                if (!jailbreak.CanTrigger(code.Ref, code.Element)) continue;
                jailbreak.Trigger(code.Ref, code.Element);
                a_element = code.Element;
                return true;
            }
            a_element = null;
            return false;
        }
    }
}
