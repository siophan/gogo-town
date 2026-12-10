using System;
using System.Collections.Generic;
using Core.GameData;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems.Agenda;
using Core.Story;
using Core.TownSettings;
using Core.Utils;
using TSElement = Core.TownSettings.TownSettingElementCollection.TownSettingElement;

namespace GGT.Recovery.States {
    // Town settings (ISIL TownSettingsSO_NestedType_Instance.txt, TownSettingElementCollection*.txt,
    // TownSettingOperation_NestedType_{GameFlagOverride,Weather}.txt).
    public static class R10GameDataTownSettings {
        const string INST = "Core.TownSettings.TownSettingsSO/Instance";
        const string COLL = "Core.TownSettings.TownSettingElementCollection";
        const string OP = "Core.TownSettings.TownSettingOperation";

        // ---- TownSettingElementCollection (+ TownSettingElement) ----

        [Restores(COLL, "get_IsUnique")]
        public static bool Collection_get_IsUnique(TownSettingElementCollection self) => false;

        [Restores(COLL + "/TownSettingElement", "Set")]
        public static void Element_Set(TSElement self, TownSettingsSO.Instance a_source, bool a_state, bool a_isLoad) {
            TownSettingOperation[] operations = TSElement.__f_m_operations(self);
            for (int i = 0; i < operations.Length; i++) {
                TownSettingOperation operation = operations[i];
                if (operation == null) continue;
                operation.Set(a_source, a_state, a_isLoad);
            }
        }

        // ---- TownSettingOperation.GameFlagOverride / Weather ----

        [Restores(OP + "/GameFlagOverride", "Set")]
        public static void GameFlagOverride_Set(TownSettingOperation.GameFlagOverride self, TownSettingsSO.Instance a_source, bool a_isOn,
            bool a_isLoad) {
            switch (TownSettingOperation.GameFlagOverride.__f_m_direction(self)) {
                case TownSettingOperation.GameFlagOverride.EDirection.SetWhenEnabled:
                    break;
                case TownSettingOperation.GameFlagOverride.EDirection.SetWhenDisabled:
                    a_isOn = !a_isOn;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            UID flag = TownSettingOperation.GameFlagOverride.__f_m_flag(self).ItemId;
            if (!a_isOn)
                a_source.ClearGameFlagOvereride(flag); // approx: inlined Instance.ClearGameFlagOvereride
            else
                a_source.SetGameFlagOverride(flag,
                    TownSettingOperation.GameFlagOverride.__f_m_valueWhenSet(self)); // approx: inlined Instance.SetGameFlagOverride
            self.OnSetInternal(a_source, a_isOn, a_isLoad);
        }

        [Restores(OP + "/GameFlagOverride", "OnSetInternal")]
        public static void GameFlagOverride_OnSetInternal(TownSettingOperation.GameFlagOverride self, TownSettingsSO.Instance a_source,
            bool a_isOverrideActive, bool a_isLoad) { }

        [Restores(OP + "/Weather", "OnSetInternal")]
        public static void Weather_OnSetInternal(TownSettingOperation.Weather self, TownSettingsSO.Instance a_source,
            bool a_isOverrideActive, bool a_isLoad) {
            if (a_isLoad) return;
            AgendaSystem_Host host = IAgendaSystem.Get as AgendaSystem_Host;
            if (host == null) return;
            host.RebuildQueueInternal(TownSettingOperation.Weather.__f_m_weatherAgenda(self));
        }

        // ---- TownSettingsSO.Instance ----

        [Restores(INST, "Serialize")]
        public static void Instance_Serialize(TownSettingsSO.Instance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        // The lambda is native TownSettingsSO.Instance.<>c.<SerializeChild>b__3_0.
        [Restores(INST, "SerializeChild")]
        public static void Instance_SerializeChild(TownSettingsSO.Instance self, Serializer a_serializer) {
            a_serializer.AddDictionary(95, ref TownSettingsSO.Instance.__f_m_elementStates(self), new Dictionary<UID, bool>(),
                new Serializer.ActionRefT<UID, bool>((ref UID a_key, ref bool a_value, Serializer a_dictSerializer) => {
                    a_key.AddSerialize(a_dictSerializer, 95);
                    a_dictSerializer.AddBool(95, ref a_value, false);
                }));
        }

        [Restores(INST, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(TownSettingsSO.Instance self) { }

        [Restores(INST, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(TownSettingsSO.Instance self) {
            TownSettingsSO.Instance.__f_m_gameFlagOverrides(self).Clear();
        }

        [Restores(INST, "PostSerialize")]
        public static void Instance_PostSerialize(TownSettingsSO.Instance self) {
            foreach (TSElement element in self.Source.m_townSettingElementCollection.m_values) {
                bool state = TownSettingsSO.Instance.__f_m_elementStates(self)
                    .GetValueOrDefault(TSElement.__f_m_id(element), TSElement.__f_m_defaultState(element));
                element.Set(self, state, true); // approx: inlined TownSettingElement.Set
            }
        }

        [Restores(INST, "Set")]
        public static void Instance_Set(TownSettingsSO.Instance self, TSElement a_element, bool a_state) {
            Dictionary<UID, bool> states = TownSettingsSO.Instance.__f_m_elementStates(self);
            if (states.GetValueOrDefault(TSElement.__f_m_id(a_element), TSElement.__f_m_defaultState(a_element)) == a_state) return;
            if (a_state != TSElement.__f_m_defaultState(a_element))
                states[TSElement.__f_m_id(a_element)] = a_state;
            else
                states.Remove(TSElement.__f_m_id(a_element));
            a_element.Set(self, a_state, false);
        }

        [Restores(INST, "GetState")]
        public static bool Instance_GetState(TownSettingsSO.Instance self, TSElement a_element) {
            return TownSettingsSO.Instance.__f_m_elementStates(self)
                .GetValueOrDefault(TSElement.__f_m_id(a_element), TSElement.__f_m_defaultState(a_element));
        }

        [Restores(INST, "TryGetGameflagOverride")]
        public static bool Instance_TryGetGameflagOverride(UID a_gameFlag, out bool a_state) {
            a_state = false;
            TownSettingsSO.Instance settings = SingletonManager<GameDataManager>.Instance.m_townSettings;
            if (settings == null) return false;
            return TownSettingsSO.Instance.__f_m_gameFlagOverrides(settings).TryGetValue(a_gameFlag, out a_state);
        }

        [Restores(INST, "SetGameFlagOverride")]
        public static void Instance_SetGameFlagOverride(TownSettingsSO.Instance self, UID a_gameFlag, bool a_state) {
            bool previous = SingletonManager<StoryManager>.Instance.GetFlagValue(a_gameFlag);
            TownSettingsSO.Instance.__f_m_gameFlagOverrides(self)[a_gameFlag] = a_state;
            if (previous != SingletonManager<StoryManager>.Instance.GetFlagValue(a_gameFlag))
                SingletonManager<StoryManager>.Instance.TriggerFlagChanged(a_gameFlag);
        }

        [Restores(INST, "ClearGameFlagOvereride")]
        public static void Instance_ClearGameFlagOvereride(TownSettingsSO.Instance self, UID a_gameFlag) {
            bool previous = SingletonManager<StoryManager>.Instance.GetFlagValue(a_gameFlag);
            TownSettingsSO.Instance.__f_m_gameFlagOverrides(self).Remove(a_gameFlag);
            if (previous != SingletonManager<StoryManager>.Instance.GetFlagValue(a_gameFlag))
                SingletonManager<StoryManager>.Instance.TriggerFlagChanged(a_gameFlag);
        }
    }
}
