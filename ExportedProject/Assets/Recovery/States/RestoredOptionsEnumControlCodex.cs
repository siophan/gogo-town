using System;
using Core.Common;
using Core.Input.Wrapper;
using Core.Options.ParamTypes;
using Core.Options.UI.Controls;
using Core.UI;
using Core.UI.Visuals.Buttons;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsEnumControlCodex
    {
        const string T = "Core.Options.UI.Controls.UIV_OptionsControl_Enum";

        [Restores(T, "RegisterOptionEventListeners")]
        public static void Register(UIV_OptionsControl_Enum self)
        {
            self.__base_RegisterOptionEventListeners();
            self.m_leftButton.OnSubmitted.AddListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.AddListener(self.EVENT_OnRight);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void Deregister(UIV_OptionsControl_Enum self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_leftButton.OnSubmitted.RemoveListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.RemoveListener(self.EVENT_OnRight);
        }

        [Restores(T, "AddControlListeners")]
        public static void AddControlListeners(UIV_OptionsControl_Enum self)
        {
            self.m_leftAction.Enable();
            self.m_rightAction.Enable();
            self.m_leftAction.performed += self.INPUT_OnLeft;
            self.m_rightAction.performed += self.INPUT_OnRight;
        }

        [Restores(T, "RemoveControlListeners")]
        public static void RemoveControlListeners(UIV_OptionsControl_Enum self)
        {
            self.m_leftAction.Disable();
            self.m_rightAction.Disable();
            self.m_leftAction.performed -= self.INPUT_OnLeft;
            self.m_rightAction.performed -= self.INPUT_OnRight;
        }

        [Restores(T, "INPUT_OnLeft")]
        public static void InputLeft(UIV_OptionsControl_Enum self, InputAction.CallbackContext context)
        {
            if (!self.HasFocus || !self.OwnerPlayer.OwnsControl(context.control))
                return;
            if (self.m_leftSound)
                UIManager.Instance.PlaySound(self.m_leftSound);
            self.ChangeValue(-1);
        }

        [Restores(T, "INPUT_OnRight")]
        public static void InputRight(UIV_OptionsControl_Enum self, InputAction.CallbackContext context)
        {
            if (!self.HasFocus || !self.OwnerPlayer.OwnsControl(context.control))
                return;
            if (self.m_rightSound)
                UIManager.Instance.PlaySound(self.m_rightSound);
            self.ChangeValue(1);
        }

        [Restores(T, "EVENT_OnLeft")]
        public static void EventLeft(UIV_OptionsControl_Enum self, UIV_ButtonWrapper button)
        {
            self.ChangeValue(-1);
        }

        [Restores(T, "EVENT_OnRight")]
        public static void EventRight(UIV_OptionsControl_Enum self, UIV_ButtonWrapper button)
        {
            self.ChangeValue(1);
        }

        [Restores(T, "ChangeValue")]
        public static void ChangeValue(UIV_OptionsControl_Enum self, int amount)
        {
            if (self.m_option is OptionParam_Bool boolean)
                boolean.Value = amount > 0;
            else if (self.m_option is OptionParam_IntLabels labels)
                labels.Value = unchecked(labels.Value + amount);
            else
                throw new Exception(string.Format("Invalid Type for Enum Control: {0}", self.m_option.GetType()));
            self.Refresh();
        }

        [Restores(T, "SetInternal")]
        public static void SetInternal(UIV_OptionsControl_Enum self)
        {
            if (!(self.m_option is OptionParam_Bool) && !(self.m_option is OptionParam_IntLabels))
                throw new Exception(string.Format("Invalid Type for Enum Control: {0}", self.m_option.GetType()));
            self.Refresh();
        }

        [Restores(T, "Refresh")]
        public static void Refresh(UIV_OptionsControl_Enum self)
        {
            if (self.m_option is OptionParam_Bool boolean)
            {
                bool value = boolean.Value;
                self.m_text.Set(value ? self.m_positiveString : self.m_negativeString, ELocalPlayerId.None);
                self.m_leftButton.gameObject.SetActive(value);
                self.m_rightButton.gameObject.SetActive(!value);
            }
            else if (self.m_option is OptionParam_IntLabels labels)
            {
                int value = labels.Value;
                int maximum = labels.Range.Max;
                if (value < 0)
                    value = 0;
                else if (value > maximum)
                    value = maximum;
                self.m_text.Set(labels.Labels[value], ELocalPlayerId.None);
                self.m_leftButton.gameObject.SetActive(value > 0);
                self.m_rightButton.gameObject.SetActive(value < labels.Range.Max);
            }
        }
    }
}
