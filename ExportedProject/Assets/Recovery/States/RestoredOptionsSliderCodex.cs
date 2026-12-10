using System;
using Core.Localization;
using Core.Options.ParamTypes;
using Core.Options.UI.Controls;
using Core.Types;
using Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsSliderCodex
    {
        private const string Target = "Core.Options.UI.Controls.UIV_OptionsControl_Slider";

        [Restores(Target, ".ctor")]
        public static void Construct(UIV_OptionsControl_Slider self)
        {
            self.m_upperPitchRange = .25f;
            self.m_repeatRate = new FloatRange { Min = .05f, Max = .2f };
            self.m_repeatCount = 5;
        }

        [Restores(Target, "RegisterOptionEventListeners")]
        public static void Register(UIV_OptionsControl_Slider self)
        {
            RestoredOptionsControlCodex.RegisterOptionListeners(self);
            self.m_slider.onValueChanged.AddListener(self.OnValueChanged);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_OptionsControl_Slider self)
        {
            RestoredOptionsControlCodex.Deregister(self);
            self.m_slider.onValueChanged.RemoveListener(self.OnValueChanged);
        }

        [Restores(Target, "AddControlListeners")]
        public static void AddListeners(UIV_OptionsControl_Slider self)
        {
            _ = self.OwnerPlayer ?? throw new NullReferenceException();
            self.m_leftAction.Enable();
            self.m_rightAction.Enable();
            self.m_leftAction.started += self.INPUT_OnLeft;
            self.m_leftAction.canceled += self.INPUT_OnLeft;
            self.m_rightAction.started += self.INPUT_OnRight;
            self.m_rightAction.canceled += self.INPUT_OnRight;
        }

        [Restores(Target, "RemoveControlListeners")]
        public static void RemoveListeners(UIV_OptionsControl_Slider self)
        {
            self.m_leftHeld = false;
            self.m_rightHeld = false;
            self.m_leftAction.Disable();
            self.m_rightAction.Disable();
            self.m_leftAction.started -= self.INPUT_OnLeft;
            self.m_leftAction.canceled -= self.INPUT_OnLeft;
            self.m_rightAction.started -= self.INPUT_OnRight;
            self.m_rightAction.canceled -= self.INPUT_OnRight;
        }

        [Restores(Target, "INPUT_OnLeft")]
        public static void Left(UIV_OptionsControl_Slider self, InputAction.CallbackContext context)
        {
            if (self.m_rightHeld || !self.HasFocus)
            {
                return;
            }
            if (!self.OwnerPlayer.OwnsControl(context.control))
            {
                return;
            }
            if (context.started)
            {
                self.m_leftHeld = true;
                self.ChangeValue(-1);
                self.m_heldTime = 0f;
                self.m_holdCount = 0;
            }
            else if (context.canceled)
            {
                self.m_leftHeld = false;
            }
        }

        [Restores(Target, "INPUT_OnRight")]
        public static void Right(UIV_OptionsControl_Slider self, InputAction.CallbackContext context)
        {
            if (self.m_leftHeld || !self.HasFocus)
            {
                return;
            }
            if (!self.OwnerPlayer.OwnsControl(context.control))
            {
                return;
            }
            if (context.started)
            {
                self.m_rightHeld = true;
                self.ChangeValue(1);
                self.m_heldTime = 0f;
                self.m_holdCount = 0;
            }
            else if (context.canceled)
            {
                self.m_rightHeld = false;
            }
        }

        [Restores(Target, "ChangeValue")]
        public static void Change(UIV_OptionsControl_Slider self, int direction)
        {
            var slider = self.m_slider;
            float step = slider.wholeNumbers ? direction : direction * .05f;
            slider.value += step;
        }

        [Restores(Target, "OnValueChanged")]
        public static void ValueChanged(UIV_OptionsControl_Slider self, float value)
        {
            if (self.m_option == null)
            {
                return;
            }
            string text = "";
            if (self.m_option is OptionParam_Float floatOption)
            {
                float difference = floatOption.Value - value;
                floatOption.Value = value;
                if (floatOption.Range.Max - floatOption.Range.Min <= 1f)
                {
                    value = Mathf.Round(value * 100f);
                }
                text = LocalizationUtils.FormatNumber(value);
                self.TriggerAudio(difference, self.m_slider.normalizedValue);
            }
            else if (self.m_option is OptionParam_Int intOption)
            {
                int rounded = Mathf.RoundToInt(value);
                float difference = unchecked(intOption.Value - rounded);
                intOption.Value = rounded;
                text = LocalizationUtils.FormatNumber(rounded);
                self.TriggerAudio(difference, self.m_slider.normalizedValue);
            }
            self.m_label.text = text;
        }

        [Restores(Target, "TriggerAudio")]
        public static void Audio(UIV_OptionsControl_Slider self, float difference, float linearValue)
        {
            if (difference > 0f)
            {
                if (self.m_leftSound)
                {
                    UIManager.Instance.PlaySound(self.m_leftSound, linearValue * self.m_upperPitchRange);
                }
            }
            else if (difference < 0f && self.m_rightSound)
            {
                UIManager.Instance.PlaySound(self.m_rightSound, linearValue * self.m_upperPitchRange);
            }
        }

        [Restores(Target, "SetInternal")]
        public static void Set(UIV_OptionsControl_Slider self)
        {
            if (self.m_option is OptionParam_Float floatOption)
            {
                self.SetInternal(floatOption);
                self.OnValueChanged(floatOption.Value);
            }
            else if (self.m_option is OptionParam_Int intOption)
            {
                self.SetInternal(intOption);
                self.OnValueChanged(intOption.Value);
            }
            else
            {
                throw new Exception(string.Format("Invalid Type for SliderControl: {0}", self.m_option.GetType()));
            }
        }

        [Restores(Target, "SetInternal")]
        public static void SetInt(UIV_OptionsControl_Slider self, OptionParam_Int option)
        {
            self.m_slider.minValue = option.Range.Min;
            self.m_slider.maxValue = option.Range.Max;
            self.m_slider.value = option.Value;
            self.m_slider.wholeNumbers = true;
        }

        [Restores(Target, "SetInternal")]
        public static void SetFloat(UIV_OptionsControl_Slider self, OptionParam_Float option)
        {
            self.m_slider.minValue = option.Range.Min;
            self.m_slider.maxValue = option.Range.Max;
            self.m_slider.value = option.Value;
            self.m_slider.wholeNumbers = false;
        }

        [Restores(Target, "DoLateUpdateInternal")]
        public static void LateUpdate(UIV_OptionsControl_Slider self, float deltaTime)
        {
            if (!self.HasFocus && (self.m_leftHeld || self.m_rightHeld))
            {
                self.m_leftHeld = false;
                self.m_rightHeld = false;
            }
            if (self.m_leftHeld)
            {
                self.m_heldTime += deltaTime;
                if (self.m_heldTime >= self.GetRepeatRate())
                {
                    self.ChangeValue(-1);
                    self.m_holdCount++;
                    self.m_heldTime = 0f;
                }
            }
            if (self.m_rightHeld)
            {
                self.m_heldTime += deltaTime;
                if (self.m_heldTime >= self.GetRepeatRate())
                {
                    self.ChangeValue(1);
                    self.m_holdCount++;
                    self.m_heldTime = 0f;
                }
            }
        }

        [Restores(Target, "GetRepeatRate")]
        public static float RepeatRate(UIV_OptionsControl_Slider self)
        {
            int count = Mathf.Clamp(self.m_holdCount, 0, self.m_repeatCount);
            return self.m_repeatRate.Evaluate(1f - (float)count / self.m_repeatCount);
        }
    }
}
