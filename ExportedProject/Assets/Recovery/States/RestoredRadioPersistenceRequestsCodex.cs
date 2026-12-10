using System.Reflection;
using Core.Audio;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredRadioPersistenceRequestsCodex
    {
        [Restores("Radio", "Load")]
        public static void Load(Radio self)
        {
            SerializationManager.Instance.LoadGenericAsync(Radio.FileName, null,
                self.CALLBACK_OnFailed, self.CALLBACK_OnLoadSuccess);
        }

        [Restores("Radio", "CALLBACK_OnFailed")]
        public static void LoadFailed(Radio self)
        {
            Radio.__bf_Loaded(self) = true;
        }

        [Restores("Radio", "Save")]
        public static void Save(Radio self)
        {
            if (!Radio.__f_m_data(self).IsDirty)
                return;

            var writer = new SerializerWrite(0);
            // Read the actual original static field. Mono may fold readonly metadata
            // constants from exported assemblies, unlike the native field load.
            int version = (int)(SerializationVersion.MasterVersion)typeof(SerializationVersion)
                .GetField(nameof(SerializationVersion.LatestMasterVersion), BindingFlags.Public | BindingFlags.Static)
                .GetValue(null);
            writer.WriteVersion(version);
            writer.AddChildSerialize(48, ref Radio.__f_m_data(self));
            SerializationManager.Instance.SaveGenericAsync(Radio.FileName, null, writer,
                self.EVENT_OnSaveFailed, self.EVENT_OnSaveSuccess);
            Radio.__f_m_data(self).ClearDirtyState();
        }

        [Restores("Core.Audio.AudioManager", "OnGameExitInternal")]
        public static void GameExit(AudioManager self)
        {
            self.m_radio.Save();
            self.ReleaseAllSources();
        }
    }
}
