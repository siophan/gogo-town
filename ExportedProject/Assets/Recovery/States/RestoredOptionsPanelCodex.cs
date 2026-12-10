using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Options.UI;
using Core.Options.UI.Controls;
using Core.UI;
using Core.UI.Visuals;
using Core.UISelection;
using EState = Core.UI.UIBehaviour.EState;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsPanelCodex
    {
        private const string Target = "Core.Options.UI.UIV_Options";

        [Restores(Target, ".ctor")]
        public static void Construct(UIV_Options self)
        {
            self.m_activeControls = new List<UIV_OptionsControl>();
            self.m_activeLabels = new List<UIV_Label>();
        }

        [Restores(Target, "CreateInternal")]
        public static void Create(UIV_Options self)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.CreateInternal(self);
            self.m_selection = new UISelectionGroup(self.OwnerPlayerId, self.m_optionsContainer, false);
        }

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIV_Options self, bool saveDesiredState)
        {
            if (saveDesiredState)
            {
                self.m_desiredActiveState = EState.True;
            }
            self.m_selection.RegisterEvents(true);
            self.m_activeGroup = null;
        }

        [Restores(Target, "OnDeactivateInternal")]
        public static void Deactivate(UIV_Options self, bool saveDesiredState)
        {
            if (saveDesiredState && self.m_desiredActiveState != EState.None)
            {
                self.m_desiredActiveState = EState.False;
            }
            self.m_selection.DeregisterEvents();
        }

        [Restores(Target, "OnFocus")]
        public static void Focus(UIV_Options self)
        {
            self.m_selection.ResumeSelection();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIV_Options self)
        {
            GameOptions.RefreshAllOptions.AddListener(self.EVENT_OnRefresh);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_Options self)
        {
            GameOptions.RefreshAllOptions.RemoveListener(self.EVENT_OnRefresh);
        }

        [Restores(Target, "EVENT_OnRefresh")]
        public static void OnRefresh(UIV_Options self)
        {
            self.RefreshAllOptions();
        }

        [Restores(Target, "SetGroup")]
        public static void SetGroup(UIV_Options self, OptionParamGroup group)
        {
            if (ReferenceEquals(group, self.m_activeGroup))
            {
                return;
            }
            self.Clear();
            self.m_sectionHeadingLabel.Set(group.Title, ELocalPlayerId.None);
            if (self.HasVisibleOption(group.Params))
            {
                self.AddHeading(group.Title);
                foreach (var option in group.Params)
                {
                    self.AddControl(option);
                }
            }
            foreach (var section in group.SubSections)
            {
                if (!OptionParamBase.ContainsCurrentPlatform(section.VisiblePlatforms))
                {
                    continue;
                }
                if (!HasRequiredFeatures(section.RequiredFeatures))
                {
                    continue;
                }
                if (!self.HasVisibleOption(section.Options))
                {
                    continue;
                }
                self.AddHeading(section.Title);
                foreach (var option in section.Options)
                {
                    self.AddControl(option);
                }
            }
            self.OnAddComplete();
        }

        private static bool HasRequiredFeatures(OptionsCollection.EFeature[] features)
        {
            if (features != null)
            {
                foreach (var feature in features)
                {
                    if (feature != OptionsCollection.EFeature.Twitch)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        [Restores(Target, "OnAddComplete")]
        public static void Complete(UIV_Options self)
        {
            if (self.m_activeControls.Count == 0)
            {
                return;
            }
            UILayoutHelper.AlignVertically(self.m_optionsContainer, 0f, 0f, false, true);
            var selectables = self.m_activeControls.ConvertAll(control => control.Selectable);
            UINavigationHelper.VerticalNavigation(selectables, 1, true);
            self.m_selection.PrevSelectedObject = null;
            self.m_selection.ResumeSelection();
        }

        [Restores(Target, "HasVisibleOption")]
        public static bool HasVisible(UIV_Options self, List<OptionParamBase> options)
        {
            foreach (var option in options)
            {
                if (!option.IsHiddenInternal())
                {
                    return true;
                }
            }
            return false;
        }

        [Restores(Target, "AddHeading")]
        public static void AddHeading(UIV_Options self, LocalizedString title)
        {
            var label = self.m_parent.CreatePooledChild(self.m_subheadingPrefab, self.m_optionsContainer);
            label.Set(title);
            self.m_activeLabels.Add(label);
        }

        [Restores(Target, "Clear")]
        public static void Clear(UIV_Options self)
        {
            foreach (var control in self.m_activeControls)
            {
                self.ReturnControl(control);
            }
            self.m_parent.ReturnAllChildren(self.m_subheadingPrefab, ref self.m_activeLabels);
            self.m_activeControls.Clear();
        }

        [Restores(Target, "AddControl")]
        public static void AddControl(UIV_Options self, OptionParamBase option)
        {
            if (option.IsHiddenInternal())
            {
                return;
            }
            var prefab = self.GetControlPrefabForParam(option);
            if (prefab)
            {
                self.AddOption(option, prefab);
            }
        }

        [Restores(Target, "AddOption")]
        public static void AddOption<T>(UIV_Options self, OptionParamBase option, T prefab) where T : UIV_OptionsControl
        {
            var control = self.m_parent.CreatePooledChild(prefab, self.m_optionsContainer);
            control.Set(self, option);
            self.m_activeControls.Add(control);
        }

        [Restores(Target, "GetControlPrefabForParam")]
        public static UIV_OptionsControl GetPrefab(UIV_Options self, OptionParamBase option)
        {
            switch (option.ControlType)
            {
                case OptionParamBase.EControlType.Bool:
                case OptionParamBase.EControlType.Enum:
                    return self.m_enumControlPrefab;
                case OptionParamBase.EControlType.Slider:
                    return self.m_sliderControlPrefab;
                case OptionParamBase.EControlType.Rebind:
                    return self.m_rebindControlPrefab;
                case OptionParamBase.EControlType.Button:
                    return self.m_buttonControlPrefab;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Target, "ReturnControl")]
        public static void ReturnControl(UIV_Options self, UIV_OptionsControl control)
        {
            var prefab = self.GetControlPrefabForParam(control.m_option);
            self.m_parent.ReturnPooledChild(prefab, control);
        }

        [Restores(Target, "RefreshAllOptions")]
        public static void RefreshAll(UIV_Options self)
        {
            foreach (var control in self.m_activeControls)
            {
                control.Refresh();
            }
        }
    }
}
