using System;
using System.Collections.Generic;
using Core.GameData;
using Core.Managers;
using Core.TownSettings;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_TownSettings.txt. Fields: m_toggleButtonPrefab +232, m_buttonContainer +240, m_buttons +248,
    // m_elementMap +256, m_townSettings +264. TryBack is already restored (RestoredPhoneBackNavigationCodex).
    public static class R9PhoneRootBTownSettings
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownSettings";

        // 0x18001F7F0(dict, key, default): shared GetValueOrDefault<UID, bool>.
        static bool StateOrDefault(Dictionary<UID, bool> a_states, UID a_id, bool a_default) =>
            a_states.TryGetValue(a_id, out bool v) ? v : a_default;

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_TownSettings self)
        {
            self.m_buttons = new List<UIV_ToggleSliderButton>();
            self.m_elementMap = new Dictionary<UIV_ToggleSliderButton, TownSettingElementCollection.TownSettingElement>();
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_TownSettings self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_townSettings = SingletonManager<GameDataManager>.Instance.m_townSettings;
            self.Rebuild();
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_TownSettings self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.ReturnAllChildren(self.m_toggleButtonPrefab, ref self.m_buttons);
            self.m_elementMap.Clear();
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_TownSettings self)
        {
            self.m_buttons[0].Select(true);
        }

        [Restores(T, "Rebuild")]
        public static void Rebuild(UIMenu_PhoneApp_TownSettings self)
        {
            if (self.m_townSettings == null) return;
            // Source.Collection, getter inlined natively
            TownSettingElementCollection collection = self.m_townSettings.Source.m_townSettingElementCollection;
            if (!collection) return;
            foreach (TownSettingElementCollection.TownSettingElement element in self.m_townSettings.Source.m_townSettingElementCollection.m_values)
            {
                UIV_ToggleSliderButton button = self.CreatePooledChild(self.m_toggleButtonPrefab, self.m_buttonContainer);
                button.SetLabel(TownSettingElementCollection.TownSettingElement.__f_m_displayName(element));
                TownSettingsSO.Instance settings = self.m_townSettings;
                // inlined TownSettingsSO.Instance.GetState
                bool state = StateOrDefault(TownSettingsSO.Instance.__f_m_elementStates(settings),
                    TownSettingElementCollection.TownSettingElement.__f_m_id(element),
                    TownSettingElementCollection.TownSettingElement.__f_m_defaultState(element));
                button.SetToggle(state, false);
                button.OnToggleChanged.AddListener(new Action<UIV_ToggleSliderButton>(self.EVENT_OnToggleChanged));
                self.m_buttons.Add(button);
                self.m_elementMap.Add(button, element);
            }
            // inlined UINavigationHelper.VerticalNavigation<T>(List<T>, Converter<T, Selectable>, 1, true);
            // the converter is the cached <>c.<Rebuild>b__9_0 natively
            List<Selectable> selectables = self.m_buttons.ConvertAll(new Converter<UIV_ToggleSliderButton, Selectable>(b => b.Button));
            UINavigationHelper.VerticalNavigation<Selectable>(selectables, 1, true);
        }

        [Restores(T, "EVENT_OnToggleChanged")]
        public static void EVENT_OnToggleChanged(UIMenu_PhoneApp_TownSettings self, UIV_ToggleSliderButton a_obj)
        {
            if (!self.m_elementMap.TryGetValue(a_obj, out TownSettingElementCollection.TownSettingElement element)) return;
            bool isOn = a_obj.IsOn;
            TownSettingsSO.Instance settings = self.m_townSettings;
            // inlined TownSettingsSO.Instance.Set(element, isOn)
            Dictionary<UID, bool> states = TownSettingsSO.Instance.__f_m_elementStates(settings);
            UID id = TownSettingElementCollection.TownSettingElement.__f_m_id(element);
            bool defaultState = TownSettingElementCollection.TownSettingElement.__f_m_defaultState(element);
            if (StateOrDefault(states, id, defaultState) == isOn) return;
            if (isOn != defaultState) states[id] = isOn;
            else states.Remove(id);
            element.Set(settings, isOn, false);
        }
    }
}
