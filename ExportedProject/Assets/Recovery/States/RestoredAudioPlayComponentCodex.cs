using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredAudioPlayComponentCodex
    {
        [Restores("Core.Audio.PlaySoundData", "OnEnable")]
        public static void Enable(PlaySoundData self)
        {
            if (self.m_playOn == PlaySoundData.PlayOn.Mono_OnEnable)
                self.Play();
        }

        [Restores("Core.Audio.PlaySoundData", "Play")]
        public static void Play(PlaySoundData self)
        {
            switch (self.playType)
            {
                case PlaySoundData.PlayType.Transform_Positional:
                    AudioManager.Instance.PlaySoundPositional(self.transform.position, self.sound, true, false);
                    break;
                case PlaySoundData.PlayType.Global:
                    AudioManager.Instance.PlaySoundGlobal(self.sound, true, false);
                    break;
            }
        }
    }
}
