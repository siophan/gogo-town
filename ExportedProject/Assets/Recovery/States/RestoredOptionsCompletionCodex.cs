using Core.Options;
using Core.Options.ParamTypes;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsCompletionCodex
    {
        [Restores("Core.Options.PlatformOptions", "get_HasPendingChanges")]
        public static bool HasPendingChanges(PlatformOptions self)
        {
            return PlatformOptions.__f_m_changedStringKeys(self).Count > 0
                || PlatformOptions.__f_m_changedFloatKeys(self).Count > 0
                || PlatformOptions.__f_m_changedIntKeys(self).Count > 0;
        }

        [Restores("Core.Options.GameOptions", "LoadComplete")]
        public static void LoadComplete()
        {
            GameOptions.Options.OnOptionChanged(true);
            GameOptions.Loaded = true;
            GameOptions.OnInitialised?.Invoke();
        }

        [Restores("Core.Options.GameOptions", "SaveComplete")]
        public static void SaveComplete()
        {
            GameOptions.OnSaveComplete?.Invoke();
        }

        [Restores("Core.Options.GameOptions", "RefreshBinds")]
        public static void RefreshBinds()
        {
            GameOptions.RefreshAllOptions?.Invoke();
        }

        [Restores("Core.Options.GameOptions", "OnValueChanged")]
        public static void OnValueChanged(OptionParamBase option)
        {
            GameOptions.TriggerOptionChanged(option.Key);
        }
    }
}
