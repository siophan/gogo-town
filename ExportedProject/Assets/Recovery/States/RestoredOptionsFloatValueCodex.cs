using Core.Options;
using Core.Options.ParamTypes;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsFloatValueCodex
    {
        [Restores("Core.Options.ParamTypes.OptionParam_Float", "set_Value")]
        public static void SetValue(OptionParam_Float self, float value)
        {
            if (self.IsReadOnly())
            {
                return;
            }
            var options = GameOptions.Options;
            float previousValue = options.GetOption(self.Key, value);
            if (Mathf.Epsilon > Mathf.Abs(previousValue - value))
            {
                return;
            }
            PlatformOptions.__f_m_floatValues(options)[self.Key] = value;
            var changed = PlatformOptions.__f_m_changedFloatKeys(options);
            if (!changed.Contains(self.Key))
            {
                changed.Add(self.Key);
                options.OnOptionChanged(false);
            }
            if (!self.RequiresApply)
            {
                self.OnValueChanged(value);
            }
        }
    }
}
