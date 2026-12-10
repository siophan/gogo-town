using Core.Options;
using Core.Options.ParamTypes;
using Core.Options.UI.Controls;
using Core.UI.Visuals.Buttons;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsButtonCodex
    {
        private const string Target = "Core.Options.UI.Controls.UIV_OptionsControl_Button";

        [Restores(Target, "get_Selectable")]
        public static Selectable Selectable(UIV_OptionsControl_Button self)
        {
            return self.m_wrapper.Button;
        }

        [Restores(Target, "AddControlListeners")]
        public static void AddListeners(UIV_OptionsControl_Button self)
        {
            self.m_wrapper.OnSubmitted.AddListener(self.INPUT_OnSubmitted);
            if (self.m_option is OptionParam_Action action && action.EnableStateFlag != 0)
            {
                GameOptions.AddEventListener(action.EnableStateFlag, self.EVENT_OnEnableStateChange);
            }
            self.RefreshState();
        }

        [Restores(Target, "RemoveControlListeners")]
        public static void RemoveListeners(UIV_OptionsControl_Button self)
        {
            self.m_wrapper.OnSubmitted.RemoveListener(self.INPUT_OnSubmitted);
            if (self.m_option is OptionParam_Action action && action.EnableStateFlag != 0)
            {
                GameOptions.RemoveEventListener(action.EnableStateFlag, self.EVENT_OnEnableStateChange);
            }
        }

        [Restores(Target, "INPUT_OnSubmitted")]
        public static void Submit(UIV_OptionsControl_Button self, UIV_ButtonWrapper button)
        {
            if (self.m_option is OptionParam_Action action)
            {
                action.Trigger();
            }
        }

        [Restores(Target, "EVENT_OnEnableStateChange")]
        public static void EnableStateChanged(UIV_OptionsControl_Button self, EOptionsKeys key)
        {
            self.RefreshState();
        }

        [Restores(Target, "RefreshState")]
        public static void Refresh(UIV_OptionsControl_Button self)
        {
            bool enabled = true;
            if (self.m_option is OptionParam_Action action && action.EnableStateFlag != 0)
            {
                enabled = GameOptions.Options.GetOption(action.EnableStateFlag, 0) == 1;
            }
            self.m_wrapper.Button.interactable = enabled;
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Action", "Trigger")]
        public static void Trigger(OptionParam_Action self)
        {
            if (self.EnableStateFlag != 0 && GameOptions.Options.GetOption(self.EnableStateFlag, 0) != 1)
            {
                return;
            }
            GameOptions.TriggerOptionChanged(self.Key);
        }
    }
}
