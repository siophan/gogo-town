using System;
using System.Collections.Generic;
using Core.Localization;
using Core.Managers;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Options.UI;
using Core.Options.UI.Controls;
using Core.UI;
using Core.UI.GameMenu;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using UnityEngine;
using UnityEngine.UI;
using EState = Core.UI.UIBehaviour.EState;

namespace GGT.Recovery.States
{
    // Core.Options.UI.UIV_OptionsPanel (the options panel of the game menu), translated from
    // Recovery/isil-annotated/UIV_OptionsPanel.txt (+ its <>c and <>c__DisplayClass20_0 closure types, written as C# lambdas).
    public static class R10OptionsPanel
    {
        private const string Target = "Core.Options.UI.UIV_OptionsPanel";

        [Restores(Target, ".ctor")]
        public static void Ctor(UIV_OptionsPanel self)
        {
            self.m_activeControls = new List<UIV_OptionsControl>();
            self.m_activeLabels = new List<UIV_Label>();
        }

        [Restores(Target, "get_ContentsHeight")]
        public static float get_ContentsHeight(UIV_OptionsPanel self)
        {
            return self.m_optionContainer.rect.height;
        }

        [Restores(Target, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_OptionsPanel self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState)
            {
                self.m_desiredActiveState = EState.True;
            }
            if (self.m_combineAllOptions)
            {
                // Native has the body of ShowAllSections inlined here: same call sequence in both dumps (Clear, get_Options,
                // per group CreatePooledChild<UIV_Label> / UIV_Label.Set / m_activeLabels.Add / AddGroup, then OnAddComplete).
                ShowAllSectionsBody(self);
            }
            CanvasGroup group = self.Group;
            bool waiting = GameOptions.Waiting.GetValue();
            group.interactable = !waiting;
        }

        // UIV_OptionsPanel.OnDeactivateInternal is NOT bound (needs integration decision). Native body:
        //   if (a_saveDesiredState && m_desiredActiveState != EState.None) m_desiredActiveState = EState.False; GameOptions.Save();
        // UIV_GameMenu.CreateInternal calls panel.Deactivate(true) on every registered panel while m_active is still None, so a
        // binding would run GameOptions.Save (today the BootOptions adapter, which writes the Editor profile) during boot.

        [Restores(Target, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_OptionsPanel self)
        {
            GameOptions.Waiting.OnChanged.AddListener(self.EVENT_OnWaitChanged);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_OptionsPanel self)
        {
            GameOptions.Waiting.OnChanged.RemoveListener(self.EVENT_OnWaitChanged); // approx: inlined CallbackBase`1.RemoveListener
        }

        [Restores(Target, "EVENT_OnWaitChanged")]
        public static void EVENT_OnWaitChanged(UIV_OptionsPanel self, bool a_isWaiting)
        {
            self.Group.interactable = !a_isWaiting;
        }

        [Restores(Target, "ConsumeCancel")]
        public static bool ConsumeCancel(UIV_OptionsPanel self)
        {
            if (!self.m_hasActiveSection)
            {
                return false;
            }
            self.GameMenu.ActivatePanel((UIV_GameMenuPanel)null, false, null);
            self.GameMenu.Select(false);
            self.m_hasActiveSection = false;
            return true;
        }

        [Restores(Target, "SetGameMenuButtons")]
        public static void SetGameMenuButtons(UIV_OptionsPanel self, UIV_GameMenu a_gameMenu)
        {
            // Native reads the panel's own GameMenu property (+0x78) for every button, not the argument: rdx is never saved
            // or read on entry (only rcx -> r15), its first use is as a scratch register.
            PlatformOptions options = GameOptions.Options;
            for (int i = 0; i < PlatformOptions.__f_m_paramGroups(options).Length; i++)
            {
                OptionParamGroup group = PlatformOptions.__f_m_paramGroups(options)[i];
                UIV_GameMenu gameMenu = self.GameMenu;
                LocalizedString title = group.Title;
                Action<UIV_ButtonWrapper> onSubmitted = w =>
                {
                    // <>c__DisplayClass20_0.<SetGameMenuButtons>b__0: body of ChangeSection(group)
                    self.Clear();
                    self.AddGroup(group);
                    self.OnAddComplete();
                };
                UIV_LabelButton button = gameMenu.GetButton(gameMenu.m_labelPrefab);
                button.SetLabel(title);
                button.OnSubmitted.AddListener(onSubmitted);
                gameMenu.m_buttonVisuals.Add(button);
                gameMenu.m_buttonData.Add(-1);
            }
            OptionParamGroup first = PlatformOptions.__f_m_paramGroups(options)[0];
            self.Clear();
            self.AddGroup(first);
            self.OnAddComplete();
        }

        [Restores(Target, "Clear")]
        public static void Clear(UIV_OptionsPanel self)
        {
            foreach (UIV_OptionsControl control in self.m_activeControls)
            {
                // body of ReturnControl
                UIV_OptionsControl prefab = self.GetControlPrefabForParam(control.m_option);
                self.m_parent.ReturnPooledChild(prefab, control);
            }
            foreach (UIV_Label label in self.m_activeLabels)
            {
                self.m_parent.ReturnPooledChild(self.m_sectionHeadingPrefab, label);
            }
            self.m_activeLabels.Clear();
            self.m_activeControls.Clear();
        }

        [Restores(Target, "ChangeSection")]
        public static void ChangeSection(UIV_OptionsPanel self, OptionParamGroup a_option)
        {
            self.Clear();
            self.AddGroup(a_option);
            self.OnAddComplete();
        }

        [Restores(Target, "OnAddComplete")]
        public static void OnAddComplete(UIV_OptionsPanel self)
        {
            if (self.m_activeControls.Count == 0)
            {
                return;
            }
            UILayoutHelper.AlignVertically(self.m_optionContainer, 0f, 0f, false, true);
            // inlined UINavigationHelper.VerticalNavigation<UIV_OptionsControl>(list, c => c.Selectable, 1, true).
            // 0x1800D3CB0 is List<T>.ConvertAll<TOutput>: disassembly = null check of the converter, new List(Count), loop
            // { out[i] = converter(in[i]) }, out._size = Count; its argument is a Converter<UIV_OptionsControl, Selectable>
            // built on <>c.<OnAddComplete>b__24_0 (virtual get_Selectable, vtable +1112).
            List<Selectable> selectables = self.m_activeControls.ConvertAll<Selectable>(c => c.Selectable);
            UINavigationHelper.VerticalNavigation<Selectable>(selectables, 1, true);
            UIV_OptionsControl first = self.m_activeControls[0];
            SelectionManager manager = SingletonManager<SelectionManager>.Instance;
            var playerId = first.OwnerPlayerId;
            GameObject target = first.Selectable.gameObject;
            manager.Get(playerId).SetSelectedObject(target, true); // inlined SelectionManager.SetSelectedObject
            self.m_hasActiveSection = true;
        }

        [Restores(Target, "ShowAllSections")]
        public static void ShowAllSections(UIV_OptionsPanel self)
        {
            ShowAllSectionsBody(self);
        }

        private static void ShowAllSectionsBody(UIV_OptionsPanel self)
        {
            self.Clear();
            PlatformOptions options = GameOptions.Options;
            for (int i = 0; i < PlatformOptions.__f_m_paramGroups(options).Length; i++)
            {
                OptionParamGroup group = PlatformOptions.__f_m_paramGroups(options)[i];
                LocalizedString title = group.Title;
                UIV_Label label = self.m_parent.CreatePooledChild(self.m_sectionHeadingPrefab, (Transform)self.m_optionContainer);
                label.Set(title);
                self.m_activeLabels.Add(label);
                self.AddGroup(group);
            }
            self.OnAddComplete();
        }

        [Restores(Target, "AddGroup")]
        public static void AddGroup(UIV_OptionsPanel self, OptionParamGroup a_option)
        {
            self.AddHeading(a_option.Title);
            foreach (OptionParamBase param in OptionParamGroup.__f_m_params(a_option))
            {
                self.AddControl(param);
            }
            foreach (OptionParamGroup.SubSection section in OptionParamGroup.__f_m_subSections(a_option))
            {
                if (!OptionParamBase.ContainsCurrentPlatform(section.VisiblePlatforms)) // approx: inlined ContainsCurrentPlatform
                {
                    continue;
                }
                if (!OptionsCollection.AreFeaturesActive(section.RequiredFeatures)) // approx: inlined AreFeaturesActive
                {
                    continue;
                }
                List<OptionParamBase> sectionOptions = section.Options;
                if (!self.HasVisibleOption(sectionOptions))
                {
                    continue;
                }
                self.AddHeading(section.Title);
                foreach (OptionParamBase param in sectionOptions)
                {
                    self.AddControl(param);
                }
            }
        }

        [Restores(Target, "HasVisibleOption")]
        public static bool HasVisibleOption(UIV_OptionsPanel self, List<OptionParamBase> a_params)
        {
            foreach (OptionParamBase param in a_params)
            {
                if (!param.IsHiddenInternal())
                {
                    return true;
                }
            }
            return false;
        }

        [Restores(Target, "AddHeading")]
        public static void AddHeading(UIV_OptionsPanel self, LocalizedString a_title)
        {
            UIV_Label label = self.m_parent.CreatePooledChild(self.m_sectionHeadingPrefab, (Transform)self.m_optionContainer);
            label.Set(a_title);
            self.m_activeLabels.Add(label);
        }

        [Restores(Target, "AddControl")]
        public static void AddControl(UIV_OptionsPanel self, OptionParamBase a_option)
        {
            if (a_option.IsHiddenInternal())
            {
                return;
            }
            UIV_OptionsControl prefab = self.GetControlPrefabForParam(a_option);
            if (prefab)
            {
                // inlined AddOption<UIV_OptionsControl>(a_option, prefab)
                UIV_OptionsControl control = self.m_parent.CreatePooledChild(prefab, (Transform)self.m_optionContainer);
                control.Set(self, a_option);
                self.m_activeControls.Add(control);
            }
        }

        [Restores(Target, "AddOption")]
        public static void AddOption<T>(UIV_OptionsPanel self, OptionParamBase a_option, T a_prefab) where T : UIV_OptionsControl
        {
            T control = self.m_parent.CreatePooledChild(a_prefab, (Transform)self.m_optionContainer);
            control.Set(self, a_option);
            self.m_activeControls.Add(control);
        }

        [Restores(Target, "GetControlPrefabForParam")]
        public static UIV_OptionsControl GetControlPrefabForParam(UIV_OptionsPanel self, OptionParamBase a_option)
        {
            // Native switch: 0 (Bool) and 2 (Enum) -> +0xA0, 1 (Slider) -> +0xA8, 3 (Rebind) and 4 (Button) -> NotImplementedException,
            // anything else -> ArgumentOutOfRangeException.
            switch (a_option.ControlType)
            {
                case OptionParamBase.EControlType.Bool:
                case OptionParamBase.EControlType.Enum:
                    return self.m_enumControlPrefab;
                case OptionParamBase.EControlType.Slider:
                    return self.m_sliderControlPrefab;
                case OptionParamBase.EControlType.Rebind:
                case OptionParamBase.EControlType.Button:
                    throw new NotImplementedException(string.Format("Haven't implemented {0} yet", a_option.ControlType));
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Target, "ReturnControl")]
        public static void ReturnControl(UIV_OptionsPanel self, UIV_OptionsControl a_control)
        {
            UIV_OptionsControl prefab = self.GetControlPrefabForParam(a_control.m_option);
            self.m_parent.ReturnPooledChild(prefab, a_control);
        }
    }
}
