using System.Linq;
using Core.Actors.InputActions;
using Core.Input;
using Core.Localization;
using Core.Options;
using Core.Options.ParamTypes;
using Core.UI.Visuals.Prompts;
using Steamworks;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsRebindParametersCodex
    {
        private const string Base = "Core.Options.ParamTypes.OptionParam_RebindBase";
        private const string Action = "Core.Options.ParamTypes.OptionParam_Rebind";
        private const string Binding = "Core.Options.ParamTypes.OptionParam_RebindControl";

        [Restores(Base, "set_Value")]
        public static void Value(OptionParam_RebindBase self, string value)
        {
            if (self.IsReadOnly())
            {
                return;
            }
            if (GameOptions.Options.SetOption(self.Key, value) && !self.RequiresApply)
            {
                self.OnValueChanged(value);
            }
        }

        [Restores("Core.Options.ParamTypes.OptionParam`1/PlatformSettings", "IsMatch")]
        public static bool Matches<T>(OptionParam<T>.PlatformSettings self)
        {
            if (!self.PlatformSpecific)
            {
                return true;
            }
            if (SteamManager.Initialized && SteamUtils.IsSteamRunningOnSteamDeck()
                && self.Platforms.Contains(OptionParamBase.EPlatform.SteamDeck))
            {
                return true;
            }
            // The PC native build evaluates the console membership and discards it.
            self.Platforms.Contains(OptionParamBase.EPlatform.AnyConsole);
            return self.Platforms.Contains(OptionParamBase.EPlatform.PC);
        }

        [Restores(Base, "IsHiddenInternal")]
        public static bool Hidden(OptionParam_RebindBase self)
        {
            OptionParam<string>.Setting setting;
            if (self.PlatformOverrides != null && self.PlatformOverrides.Length != 0)
            {
                for (int index = 0; index < self.PlatformOverrides.Length; index++)
                {
                    if (self.PlatformOverrides[index].IsMatch())
                    {
                        setting = self.PlatformOverrides[index].ParamSetting;
                        return setting.HiddenSetting || setting.ReadonlySetting;
                    }
                }
            }
            setting = self.DefaultSetting;
            return setting.HiddenSetting || setting.ReadonlySetting;
        }

        [Restores(Base, "BindUI")]
        public static void BindUI(OptionParam_RebindBase self, UIV_GlyphGroup group, InputManager.EControlType type)
        {
            if (((int)type == 2 && !self.HasControllerBind) || ((int)type == 1 && !self.HasMKBBind))
            {
                group.Clear();
                return;
            }
            self.BindUIInternal(group, type);
        }

        [Restores(Base, "CanBind")]
        public static bool CanBind(OptionParam_RebindBase self, InputManager.EControlType type)
        {
            if ((int)type == 1)
            {
                return self.HasMKBBind;
            }
            return (int)type == 2 && self.HasControllerBind;
        }

        [Restores(Base, "StartBind")]
        public static bool Start(OptionParam_RebindBase self, LocalizedString text, InputManager.EControlType type)
        {
            return RebindOperation.StartBind(self.Action.action, text, type, -1);
        }

        [Restores(Action, ".ctor")]
        public static void Construct(OptionParam_Rebind self, InputActionReference reference)
        {
            OptionParam_Rebind.__f_m_action(self) = reference;
            self.StringKey = "bind_" + reference.name.Replace("/", "_");
            self.DisplayText = new LocalizedString("Options/Controls/Binding/" + self.StringKey);
        }

        [Restores(Action, "BindUIInternal")]
        public static void ActionUI(OptionParam_Rebind self, UIV_GlyphGroup group, InputManager.EControlType type)
        {
            var reference = self.Action;
            group.Set(type, ReferenceEquals(reference, null) ? null : reference.action);
        }

        [Restores(Binding, ".ctor")]
        public static void ConstructBinding(OptionParam_RebindControl self, InputActionBindingReference binding, string suffix)
        {
            OptionParam_RebindControl.__f_m_bind(self) = binding;
            self.StringKey = "bind_" + binding.GetStringKey(suffix);
            self.DisplayText = new LocalizedString("Options/Controls/Binding/" + self.StringKey);
        }

        [Restores(Binding, "BindUIInternal")]
        public static void BindingUI(OptionParam_RebindControl self, UIV_GlyphGroup group, InputManager.EControlType type)
        {
            var reference = self.Action;
            var action = ReferenceEquals(reference, null) ? null : reference.action;
            var binding = OptionParam_RebindControl.__f_m_bind(self);
            int index = binding.Index;
            group.Set(type, action, index);
        }

        [Restores(Binding, "StartBind")]
        public static bool StartBinding(OptionParam_RebindControl self, LocalizedString text, InputManager.EControlType type)
        {
            var binding = OptionParam_RebindControl.__f_m_bind(self);
            int index = binding.Index;
            if (index == -1)
            {
                return false;
            }
            return RebindOperation.StartBind(self.Action.action, text, type, index);
        }
    }
}
