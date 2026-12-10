using Core.Input;
using Core.Options.ParamTypes;
using Core.Options.UI.Controls;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsRebindControlCodex
    {
        private const string Target = "Core.Options.UI.Controls.UIV_OptionsControl_Rebind";

        [Restores(Target, "get_OptionParam")]
        public static OptionParam_RebindBase Option(UIV_OptionsControl_Rebind self)
        {
            return self.m_option as OptionParam_RebindBase;
        }

        [Restores(Target, "SetInternal")]
        public static void Set(UIV_OptionsControl_Rebind self)
        {
            var option = self.OptionParam;
            var keyboardGroup = self.m_kbGroup;
            if (option.HasMKBBind)
            {
                option.BindUIInternal(keyboardGroup, (InputManager.EControlType)1);
            }
            else
            {
                keyboardGroup.Clear();
            }
            option = self.OptionParam;
            var controllerGroup = self.m_controllerGroup;
            if (option.HasControllerBind)
            {
                option.BindUIInternal(controllerGroup, (InputManager.EControlType)2);
            }
            else
            {
                controllerGroup.Clear();
            }
            self.m_kbGroup.Activate(false);
            self.m_controllerGroup.Activate(false);
        }

        [Restores(Target, "OnChanged")]
        public static void Changed(UIV_OptionsControl_Rebind self)
        {
            self.Refresh();
        }

        [Restores(Target, "INPUT_OnBind")]
        public static void Bind(UIV_OptionsControl_Rebind self)
        {
            if ((int)self.OwnerPlayer.ActiveControllerType == 0)
            {
                return;
            }
            if ((int)self.OwnerPlayer.ActiveControllerType != 1 && !self.HasFocus)
            {
                return;
            }
            if (RebindOperation.IsInProgress)
            {
                return;
            }
            if (!self.OptionParam.CanBind(self.OwnerPlayer.ActiveControllerType))
            {
                return;
            }
            if (self.OptionParam.StartBind(self.m_option.DisplayText, self.OwnerPlayer.ActiveControllerType))
            {
                RebindOperation.OnBindComplete.AddListener(self.OnBindComplete);
            }
        }

        [Restores(Target, "OnBindComplete")]
        public static void Complete(UIV_OptionsControl_Rebind self)
        {
            var reference = self.OptionParam.Action;
            string overrides = reference.action.SaveBindingOverridesAsJson();
            self.OptionParam.Value = overrides;
            InputManager.Instance.ApplyBinding(overrides, reference);
            var input = InputManager.Instance;
            var owner = self.OwnerPlayerId;
            input.OnGlyphChange?.Invoke(owner);
        }

        [Restores(Target, "Refresh")]
        public static void Refresh(UIV_OptionsControl_Rebind self)
        {
            self.SetInternal();
        }

        [Restores(Target, "DEBUG_Refresh")]
        public static void DebugRefresh(UIV_OptionsControl_Rebind self)
        {
            self.Refresh();
        }
    }
}
