using System;
using System.Collections.Generic;
using System.Linq;
using Core.Debugging;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Core.Options.PlatformOptions / GameOptions / OptionParamGroup / OptionsCollection / OptionParamBase, translated from
    // Recovery/isil-annotated/{PlatformOptions,GameOptions,OptionParamGroup,OptionParamGroup_NestedType__get_AllOptions_d__12,
    // OptionsCollection,OptionParamBase,OptionParam`1_NestedType_Setting}.txt.
    // GameOptions.Log is an empty method natively (its calls are compiled away), so no Log call is translated.
    public static class R10OptionsCore
    {
        private const string PO = "Core.Options.PlatformOptions";

        [Restores(PO, ".cctor")]
        public static void PlatformOptions_cctor()
        {
            PlatformOptions.__f_localeKey() = "locale_v2";
            PlatformOptions.__f_systemLocaleKey() = "systemLocaleKey";
        }

        [Restores(PO, ".ctor")]
        public static void PlatformOptions_ctor(PlatformOptions self)
        {
            PlatformOptions.__f_m_keyToParam(self) = new Dictionary<EOptionsKeys, OptionParamBase>();
            PlatformOptions.__f_m_stringValues(self) = new Dictionary<EOptionsKeys, string>();
            PlatformOptions.__f_m_floatValues(self) = new Dictionary<EOptionsKeys, float>();
            PlatformOptions.__f_m_intValues(self) = new Dictionary<EOptionsKeys, int>();
            PlatformOptions.__f_m_defaultStringValues(self) = new Dictionary<EOptionsKeys, string>();
            PlatformOptions.__f_m_defaultFloatValues(self) = new Dictionary<EOptionsKeys, float>();
            PlatformOptions.__f_m_defaultIntValues(self) = new Dictionary<EOptionsKeys, int>();
            PlatformOptions.__f_m_stringKeys(self) = new List<EOptionsKeys>();
            PlatformOptions.__f_m_changedStringKeys(self) = new List<EOptionsKeys>();
            PlatformOptions.__f_m_floatKeys(self) = new List<EOptionsKeys>();
            PlatformOptions.__f_m_changedFloatKeys(self) = new List<EOptionsKeys>();
            PlatformOptions.__f_m_intKeys(self) = new List<EOptionsKeys>();
            PlatformOptions.__f_m_changedIntKeys(self) = new List<EOptionsKeys>();
        }

        [Restores(PO, "OnReadComplete")]
        public static void OnReadComplete(PlatformOptions self)
        {
            self.InformParamsOfLoad();
            ref Action onLoadComplete = ref PlatformOptions.__f_m_onLoadComplete(self);
            if (onLoadComplete != null)
            {
                onLoadComplete();
            }
            onLoadComplete = null;
        }

        [Restores(PO, "InformParamsOfLoad")]
        public static void InformParamsOfLoad(PlatformOptions self)
        {
            OptionParamGroup[] groups = PlatformOptions.__f_m_paramGroups(self);
            for (int i = 0; i < groups.Length; i++)
            {
                foreach (OptionParamBase param in groups[i].AllOptions)
                {
                    param.OnLoadComplete(self);
                }
            }
        }

        // Field offsets used by native (objdis) against typeinfo: HasStringOption +0x50 m_stringKeys, HasFloatOption +0x60
        // m_floatKeys, HasIntOption and HasBoolOption +0x70 m_intKeys (the two share one native body at 0x180928490; the type has
        // no m_boolKeys field: +0x58 / +0x68 / +0x78 are the m_changed*Keys lists).
        [Restores(PO, "HasStringOption")]
        public static bool HasStringOption(PlatformOptions self, EOptionsKeys key)
        {
            return PlatformOptions.__f_m_stringKeys(self).Contains(key);
        }

        [Restores(PO, "HasFloatOption")]
        public static bool HasFloatOption(PlatformOptions self, EOptionsKeys key)
        {
            return PlatformOptions.__f_m_floatKeys(self).Contains(key);
        }

        [Restores(PO, "HasIntOption")]
        public static bool HasIntOption(PlatformOptions self, EOptionsKeys key)
        {
            return PlatformOptions.__f_m_intKeys(self).Contains(key);
        }

        // Bools are stored as ints: native reads m_intKeys (+0x70) here as well.
        [Restores(PO, "HasBoolOption")]
        public static bool HasBoolOption(PlatformOptions self, EOptionsKeys key)
        {
            return PlatformOptions.__f_m_intKeys(self).Contains(key);
        }

        [Restores(PO, "SetInputOption")]
        public static bool SetInputOption(PlatformOptions self, EOptionsKeys key, int value)
        {
            if (self.GetOption(key, -1) == value)
            {
                return false;
            }
            PlatformOptions.__f_m_intValues(self)[key] = value;
            self.MarkOptionAsChanged(key, value, false);
            return true;
        }

        [Restores(PO, "TryGetParam")]
        public static bool TryGetParam<T>(PlatformOptions self, EOptionsKeys key, out T value) where T : OptionParamBase
        {
            value = null;
            if (PlatformOptions.__f_m_keyToParam(self).TryGetValue(key, out OptionParamBase param))
            {
                T typed = param as T;
                if (typed != null)
                {
                    value = typed;
                    return true;
                }
            }
            return false;
        }

        [Restores(PO, "GetRangeOption")]
        public static float GetRangeOption(PlatformOptions self, EOptionsKeys key, float minValue, float maxValue)
        {
            float max = maxValue;
            if (minValue > maxValue)
            {
                max = minValue + 1f;
            }
            return self.GetOption(key, 0.5f) * (max - minValue) + minValue;
        }

        // ---- GameOptions ----

        [Restores("Core.Options.GameOptions", ".cctor")]
        public static void GameOptions_cctor()
        {
            GameOptions.__f_s_callbacks() = new Dictionary<EOptionsKeys, List<Action<EOptionsKeys>>>();
            GameOptions.OnChanged = new Callback();
            GameOptions.OnAnyValueChanged = new Callback<EOptionsKeys>();
            GameOptions.OnInitialised = new Callback();
            GameOptions.OnSaveComplete = new Callback();
            GameOptions.RefreshAllOptions = new Callback();
        }

        [Restores("Core.Options.GameOptions", "Error")]
        public static void Error(string a_log)
        {
            Log.Error(LogFilters.Options, (object)a_log, (UnityEngine.Object)null);
        }

        // ---- OptionParamGroup ----

        [Restores("Core.Options.OptionParamGroup", "get_AllOptions")]
        public static IEnumerable<OptionParamBase> get_AllOptions(OptionParamGroup self)
        {
            // approx: C# iterator (native state machine <get_AllOptions>d__12)
            if (!OptionsCollection.AreFeaturesActive(self.RequiredFeatures)) // approx: inlined AreFeaturesActive
            {
                yield break;
            }
            foreach (OptionParamBase param in OptionParamGroup.__f_m_params(self))
            {
                yield return param;
            }
            foreach (OptionParamGroup.SubSection section in OptionParamGroup.__f_m_subSections(self))
            {
                if (!OptionsCollection.AreFeaturesActive(section.RequiredFeatures)) // approx: inlined AreFeaturesActive
                {
                    continue;
                }
                foreach (OptionParamBase param in section.Options)
                {
                    yield return param;
                }
            }
        }

        [Restores("Core.Options.OptionParamGroup", "get_HasVisibleOptions")]
        public static bool get_HasVisibleOptions(OptionParamGroup self)
        {
            return self.VisibleOptions.Any();
        }

        // ---- OptionsCollection ----

        [Restores("Core.Options.OptionsCollection", "AreFeaturesActive")]
        public static bool AreFeaturesActive(OptionsCollection.EFeature[] a_requiredFeatures)
        {
            if (a_requiredFeatures == null || a_requiredFeatures.Length == 0)
            {
                return true;
            }
            for (int i = 0; i < a_requiredFeatures.Length; i++)
            {
                // inlined IsFeatureActive: only Twitch (0) is active in this build
                if (a_requiredFeatures[i] != OptionsCollection.EFeature.Twitch)
                {
                    return false;
                }
            }
            return true;
        }

        [Restores("Core.Options.OptionsCollection", "IsFeatureActive")]
        public static bool IsFeatureActive(OptionsCollection.EFeature a_feature)
        {
            return a_feature == OptionsCollection.EFeature.Twitch;
        }

        // ---- params ----

        [Restores("Core.Options.ParamTypes.OptionParamBase", "IsHidden")]
        public static bool IsHidden(OptionParamBase self)
        {
            return self.IsHiddenInternal();
        }

        [Restores("Core.Options.ParamTypes.OptionParam`1/Setting", "get_HiddenInUI")]
        public static bool get_HiddenInUI<T>(OptionParam<T>.Setting self)
        {
            return self.HiddenSetting || self.ReadonlySetting;
        }
    }
}
