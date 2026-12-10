using System;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationOptionsRoutesCodex
    {
        private const string Target = "Core.Serialization.SerializationManager";

        [Restores(Target, "SaveOptionsAsync")]
        public static void Save(SerializationManager self, string filename, string text, Action<bool> onFailed, Action onSuccess)
        {
            var platform = SerializationManager.__f_m_saveLoad(self);
            if (platform != null)
            {
                platform.SaveOptionsAsync(filename, text, onFailed, onSuccess);
            }
        }

        [Restores(Target, "LoadOptionsAsync")]
        public static void Load(SerializationManager self, string filename, Action<bool> onFailed, Action<string> onSuccess)
        {
            var platform = SerializationManager.__f_m_saveLoad(self);
            if (platform == null)
            {
                onSuccess(string.Empty);
                return;
            }
            platform.LoadOptionsAsync(filename, onFailed, onSuccess);
        }
    }
}
