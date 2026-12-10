using Core.Audio;
using Core.Options;

namespace GGT.Recovery.States
{
    public static class RestoredAudioManagerLifecycleCodex
    {
        [Restores("Core.Audio.AudioManager", "OnGameStart")]
        public static void OnGameStart(AudioManager self, bool isNewGame)
        {
            self.__base_OnGameStart(isNewGame);
            if (self.m_radio != null)
                self.m_radio.ForceRadioRebuild(false);
        }

        [Restores("Core.Audio.AudioManager", "RebuildRadio")]
        public static void RebuildRadio(AudioManager self, EOptionsKeys changedOption)
        {
            if (self.m_radio != null)
                self.m_radio.ForceRadioRebuild(false);
        }

        [Restores("Core.Audio.AudioManager", "ReleaseAllSources")]
        public static void ReleaseAllSources(AudioManager self)
        {
            for (int i = self.m_activeAO.Count - 1; i >= 0; i--)
                self.ReturnToPool(self.m_activeAO[i]);

            foreach (var ambience in self.ambienceStack.Values)
            {
                if (ambience.HasSource())
                    ambience.DetachBoundSource();
            }
            self.ambienceStack.Clear();
            self.ambienceKeyList.Clear();
            self.m_activeEvents.Clear();
        }
    }
}
