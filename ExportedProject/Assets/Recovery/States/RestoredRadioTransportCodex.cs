using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredRadioTransportCodex
    {
        [Restores("Radio", "SetRadioPlaying")]
        public static void SetPlaying(Radio self, bool value)
        {
            if (Radio.__f_m_isRadioPlaying(self) != value)
            {
                Radio.__f_m_isRadioPlaying(self) = value;
                if (value)
                    return;

                self.ClearPendingStationSwitch();
                self.ClearPendingCustomStationSwap();
                Radio.__f_m_pendingFadeIn(self) = false;
                Radio.__f_m_fadeSpeed(self) = -1f;
                Radio.__f_m_fadeStopWhenSilent(self) = false;
                Radio.__f_m_musicSource(self).Stop();
            }

            // Native repeats custom-station cleanup even when already stopped.
            if (!value && Radio.__f_m_activeCustomStation(self))
            {
                Radio.__f_m_activeCustomStation(self) = null;
                self.ForceRadioRebuild(false);
            }
        }

        [Restores("Radio", "PauseRadio")]
        public static void Pause(Radio self)
        {
            Radio.__f_m_isRadioPaused(self) = true;
            if (Radio.__f_m_isRadioPlaying(self))
                Radio.__f_m_musicSource(self).Pause();
        }

        [Restores("Radio", "UnPauseRadio")]
        public static void UnPause(Radio self, bool startIfNotPlaying)
        {
            if (!Radio.__f_m_isRadioPaused(self) && Radio.__f_m_isRadioPlaying(self))
                return;

            Radio.__f_m_isRadioPaused(self) = false;
            if (Radio.__f_m_isRadioPlaying(self))
                Radio.__f_m_musicSource(self).UnPause();
            else if (startIfNotPlaying)
                self.SetRadioPlaying(true);
        }

        [Restores("Radio", "TryPlay")]
        public static void TryPlay(Radio self, MusicData music)
        {
            if (Radio.__f_m_activeRadioData(self).TrySkipTo(music, out var sound))
            {
                Radio.__f_m_musicSource(self).Stop();
                self.PlaySoundData(sound, false);
            }
        }
    }
}
