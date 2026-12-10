using System;
using System.Collections.Generic;
using Core.Data;
using Core.Localization;
using Core.Options.ParamTypes;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsLabelsCodex
    {
        [Restores("Core.Options.ParamTypes.OptionParam_Enum", "get_Labels")]
        public static LocalizedString[] GetEnumLabels(OptionParam_Enum self)
        {
            var labels = OptionParam_Enum.__f_m_labels(self);
            if (labels == null || labels.Length == 0)
                self.CacheLabels();
            return OptionParam_Enum.__f_m_labels(self);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Enum", "CacheLabels")]
        public static void CacheEnumLabels(OptionParam_Enum self)
        {
            // Native reads the already deserialized TypeRef type field directly.
            var type = TypeRef.__f_m_type(OptionParam_Enum.__f_m_enum(self));
            var names = Enum.GetNames(type);
            OptionParam_Enum.__f_m_labels(self) = new LocalizedString[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string key = string.Concat(OptionParam_Enum.__f_m_localizedKeyPath(self), "/", names[i]);
                OptionParam_Enum.__f_m_labels(self)[i] = new LocalizedString(key);
            }
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Language", "get_Labels")]
        public static LocalizedString[] GetLanguageLabels(OptionParam_Language self)
        {
            if (!LocalizationManager.Instance)
                return null;
            var names = new List<LocalizedString>();
            LocalizationManager.Instance.GetActiveLanguageNames(ref names);
            OptionParam_Language.__f_labels(self) = names.ToArray();
            return OptionParam_Language.__f_labels(self);
        }
    }
}
