using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredRadioUpdateControlCodex
    {
        [Restores("Radio", "Tick")]
        public static void Tick(Radio self, float deltaTime)
        {
            self.TickFade(deltaTime);
            if (!self.CanPlay())
                return;
            if (Radio.__f_m_musicSource(self).isPlaying)
                return;

            if (Radio.__f_m_activeRadioData(self).TrySkip(self, 1, out var sound, out var index))
            {
                self.PlaySoundData(sound, true);
                return;
            }
            Radio.__f_m_stationIsEmpty(self) = true;
            Radio.__f_m_pendingFadeIn(self) = false;
        }

        [Restores("Core.Audio.AudioManager", "UpdateRadio")]
        public static void Update(AudioManager self, float deltaTime)
        {
            self.m_radio.Tick(deltaTime);
        }

        [Restores("Core.Audio.AudioManager", "FadeOutMusic")]
        public static void FadeOut(AudioManager self, float fadeTime)
        {
            if (self.m_radio != null)
                self.m_radio.FadeOutAndStop(fadeTime);
        }

        [Restores("Core.Audio.AudioManager", "FadeInMusic")]
        public static void FadeIn(AudioManager self, float fadeTime)
        {
            if (self.m_radio != null)
                self.m_radio.FadeIn(fadeTime);
        }

        [Restores("Core.Audio.AudioManager", "SetMusicStation")]
        public static void Station(AudioManager self, int stationIndex, MusicData startingTrack)
        {
            if (self.m_radio != null)
                self.m_radio.SetStation(stationIndex, startingTrack);
        }

        [Restores("Core.Audio.AudioManager", "get_IsMusicFading")]
        public static bool IsFading(AudioManager self)
        {
            return self.m_radio != null && self.m_radio.IsFading;
        }
    }
}
