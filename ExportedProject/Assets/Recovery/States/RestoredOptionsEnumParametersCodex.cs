using Core.Options;
using Core.Options.ParamTypes;
using Core.Types;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsEnumParametersCodex
    {
        [Restores("Core.Options.ParamTypes.OptionParam`1", "OnValueChanged")]
        public static void OnValueChanged<T>(OptionParam<T> self, T value)
        {
            GameOptions.TriggerOptionChanged(self.Key);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Bool", "set_Value")]
        public static void SetBool(OptionParam_Bool self, bool value)
        {
            if (self.IsReadOnly())
                return;
            if (GameOptions.Options.SetOption(self.Key, value) && !self.RequiresApply)
                self.OnValueChanged(value);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Int", "set_Value")]
        public static void SetInt(OptionParam_Int self, int value)
        {
            if (self.IsReadOnly())
                return;
            if (GameOptions.Options.SetOption(self.Key, value) && !self.RequiresApply)
                self.OnValueChanged(value);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_IntLabels", "set_Value")]
        public static void SetEnum(OptionParam_IntLabels self, int value)
        {
            if (self.IsReadOnly())
                return;
            int maximum = self.Labels.Length - 1;
            if (value < 0)
                value = 0;
            else if (value > maximum)
                value = maximum;
            if (GameOptions.Options.SetOption(self.Key, value) && !self.RequiresApply)
                self.OnValueChanged(value);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_IntLabels", "get_Range")]
        public static IntRange GetRange(OptionParam_IntLabels self)
        {
            int maximum = self.Labels.Length - 1;
            // Native inlines IntRange construction and swaps reversed endpoints.
            return maximum < 0
                ? new IntRange { Min = maximum, Max = 0 }
                : new IntRange { Min = 0, Max = maximum };
        }
    }
}
