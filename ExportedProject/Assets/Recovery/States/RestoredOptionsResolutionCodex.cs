using System.Collections.Generic;
using Core.GFX;
using Core.Localization;
using Core.Options;
using Core.Options.ParamTypes;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsResolutionCodex
    {
        [Restores("Core.GFX.GFXManager", "GetResolutionArray")]
        public static Vector2Int[] GetResolutionArray()
        {
            var cached = GFXManager.m_cachedResolutionArray;
            if (cached != null && cached.Length > 0)
                return cached;

            var values = new List<Vector2Int>();
            foreach (var resolution in Screen.resolutions)
            {
                // Native skips only when both dimensions are below their limits.
                if (resolution.width < GFXManager.MIN_RES_WIDTH &&
                    resolution.height < GFXManager.MIN_RES_HEIGHT)
                    continue;
                var value = new Vector2Int(resolution.width, resolution.height);
                if (!values.Contains(value))
                    values.Add(value);
            }
            if (values.Count == 0)
            {
                values.Add(new Vector2Int(1024, 768));
                values.Add(new Vector2Int(1280, 720));
                values.Add(new Vector2Int(1280, 800));
                values.Add(new Vector2Int(1600, 1200));
                values.Add(new Vector2Int(1920, 1080));
                values.Add(new Vector2Int(1920, 1200));
                values.Add(new Vector2Int(2560, 1440));
            }
            GFXManager.m_cachedResolutionArray = values.ToArray();
            return GFXManager.m_cachedResolutionArray;
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Resolution", "get_Labels")]
        public static LocalizedString[] GetLabels(OptionParam_Resolution self)
        {
            var resolutions = GFXManager.GetResolutionArray();
            OptionParam_Resolution.__f_m_resolutionLabels(self) = new LocalizedString[resolutions.Length];
            for (int i = 0; i < resolutions.Length; i++)
            {
                // The native UID constructor intentionally starts with fresh parameters.
                var label = new LocalizedString(LocalizedString.__f_m_uid(ref OptionParam_Resolution.__f_m_displayText(self)));
                label.AddParameter("0", resolutions[i].x.ToString());
                label.AddParameter("1", resolutions[i].y.ToString());
                OptionParam_Resolution.__f_m_resolutionLabels(self)[i] = label;
            }
            return OptionParam_Resolution.__f_m_resolutionLabels(self);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Resolution", "GetDefault")]
        public static int GetDefault(OptionParam_Resolution self)
        {
            var resolutions = GFXManager.GetResolutionArray();
            for (int i = 0; i < resolutions.Length; i++)
            {
                if (resolutions[i].x == Screen.width && resolutions[i].y == Screen.height)
                    return i;
            }
            return Mathf.FloorToInt((float)(resolutions.Length - 1));
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Resolution", "get_Value")]
        public static int GetValue(OptionParam_Resolution self)
        {
            int value;
            if (self.IsReadOnly())
                value = self.GetDefault();
            else
            {
                var options = GameOptions.Options;
                value = options.GetOption(self.Key, self.GetDefault());
            }
            int maximum = GFXManager.GetResolutionArray().Length - 1;
            if (value < 0)
                value = 0;
            else if (value > maximum)
                value = maximum;
            return value;
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Resolution", "set_Value")]
        public static void SetValue(OptionParam_Resolution self, int value)
        {
            int maximum = GFXManager.GetResolutionArray().Length - 1;
            if (value < 0)
                value = 0;
            else if (value > maximum)
                value = maximum;
            self.__base_set_Value(value);
        }
    }
}
