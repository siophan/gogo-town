using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredRadioTransitionRequestCodex
    {
        [Restores("Radio", "FadeInCustomStation")]
        public static void FadeInCustom(Radio self, RadioStationBase station, float fadeInTime)
        {
            if (!Radio.__f_m_musicSource(self))
                return;

            self.ClearPendingStationSwitch();
            self.ClearPendingCustomStationSwap();
            self.SetCustomStation(station);
            self.FadeIn(fadeInTime);
        }

        [Restores("Radio", "CrossfadeToCustomStation")]
        public static void CrossfadeCustom(Radio self, RadioStationBase station, float fadeOutTime, float fadeInTime)
        {
            if (!Radio.__f_m_musicSource(self))
                return;

            if (Radio.__f_m_isRadioPlaying(self)
                && Radio.__f_m_musicSource(self).isPlaying
                && !(0.0001f >= Radio.__f_m_currentFadeVolume(self)))
            {
                self.ClearPendingStationSwitch();
                Radio.__f_m_hasPendingCustomStationSwap(self) = true;
                Radio.__f_m_pendingCustomStationValue(self) = station;
                Radio.__f_m_pendingFadeInTime(self) = fadeInTime;
                Radio.__f_m_fadeTargetVolume(self) = 0f;
                Radio.__f_m_fadeSpeed(self) = fadeOutTime > 0f ? 1f / fadeOutTime : float.PositiveInfinity;
                Radio.__f_m_fadeStopWhenSilent(self) = false;
                return;
            }

            self.FadeInCustomStation(station, fadeInTime);
        }

        [Restores("Radio", "CrossfadeToStation")]
        public static void CrossfadeStation(Radio self, int stationIndex, MusicData startingTrack,
            float fadeOutTime, float fadeInTime)
        {
            if (!Radio.__f_m_musicSource(self) || stationIndex < 0)
                return;
            if (stationIndex >= Radio.__f_m_radioStationsData(self).Length)
                return;

            if (Radio.__f_m_isRadioPlaying(self)
                && Radio.__f_m_musicSource(self).isPlaying
                && !(0.0001f >= Radio.__f_m_currentFadeVolume(self)))
            {
                Radio.__f_m_hasPendingStationSwitch(self) = true;
                Radio.__f_m_pendingStationSwitchIndex(self) = stationIndex;
                Radio.__f_m_pendingStationSwitchStartingTrack(self) = startingTrack;
                Radio.__f_m_fadeTargetVolume(self) = 0f;
                Radio.__f_m_pendingFadeInTime(self) = fadeInTime;
                Radio.__f_m_fadeSpeed(self) = fadeOutTime > 0f ? 1f / fadeOutTime : float.PositiveInfinity;
                Radio.__f_m_fadeStopWhenSilent(self) = false;
                return;
            }

            self.ClearPendingStationSwitch();
            Radio.__f_m_pendingFadeInTime(self) = fadeInTime;
            Radio.__f_m_pendingFadeIn(self) = true;
            self.SetStation(stationIndex, startingTrack);
        }

        [Restores("Core.Audio.AudioManager", "CrossfadeMusicToStation")]
        public static void CrossfadeMusic(AudioManager self, int stationIndex, MusicData startingTrack,
            float fadeOutTime, float fadeInTime)
        {
            if (self.m_radio != null)
                self.m_radio.CrossfadeToStation(stationIndex, startingTrack, fadeOutTime, fadeInTime);
        }
    }
}
