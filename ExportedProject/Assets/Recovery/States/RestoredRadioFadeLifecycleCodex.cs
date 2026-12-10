using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredRadioFadeLifecycleCodex
    {
        private const float FadeEpsilon = .0001f;

        [Restores("Radio", "FadeOutAndStop")]
        public static void FadeOut(Radio self, float fadeTime)
        {
            if (!Radio.__f_m_musicSource(self))
                return;

            self.ClearPendingStationSwitch();
            self.ClearPendingCustomStationSwap();
            Radio.__f_m_pendingFadeIn(self) = false;
            Radio.__f_m_fadeTargetVolume(self) = 0f;
            if (fadeTime <= 0f)
            {
                Radio.__f_m_currentFadeVolume(self) = 0f;
                Radio.__f_m_fadeSpeed(self) = -1f;
                Radio.__f_m_fadeStopWhenSilent(self) = false;
                self.UpdateInternalVolume();
                self.SetRadioPlaying(false);
                return;
            }

            Radio.__f_m_fadeStopWhenSilent(self) = true;
            Radio.__f_m_fadeSpeed(self) = 1f / fadeTime;
        }

        [Restores("Radio", "FadeIn")]
        public static void FadeIn(Radio self, float fadeTime)
        {
            if (!Radio.__f_m_musicSource(self))
                return;

            if (Radio.__f_m_isRadioPaused(self))
            {
                Radio.__f_m_isRadioPaused(self) = false;
                if (Radio.__f_m_isRadioPlaying(self))
                    Radio.__f_m_musicSource(self).UnPause();
            }
            if (!Radio.__f_m_musicSource(self).isPlaying)
            {
                Radio.__f_m_pendingFadeInTime(self) = fadeTime;
                Radio.__f_m_pendingFadeIn(self) = true;
                Radio.__f_m_stationIsEmpty(self) = false;
                self.SetRadioPlaying(true);
                return;
            }

            Radio.__f_m_fadeTargetVolume(self) = 1f;
            Radio.__f_m_fadeSpeed(self) = fadeTime > 0f ? 1f / fadeTime : float.PositiveInfinity;
            Radio.__f_m_fadeStopWhenSilent(self) = false;
        }

        [Restores("Radio", "TickFade")]
        public static void Tick(Radio self, float deltaTime)
        {
            if (Radio.__f_m_fadeSpeed(self) <= 0f)
                return;

            float target = Radio.__f_m_fadeTargetVolume(self);
            float current = Radio.__f_m_currentFadeVolume(self);
            float step = deltaTime * Radio.__f_m_fadeSpeed(self);
            float difference = target - current;
            if (!(step >= Mathf.Abs(difference)))
                current += (difference >= 0f ? 1f : -1f) * step;
            else
                current = target;
            Radio.__f_m_currentFadeVolume(self) = current;
            self.UpdateInternalVolume();

            if (Mathf.Abs(Radio.__f_m_currentFadeVolume(self) - Radio.__f_m_fadeTargetVolume(self)) <= FadeEpsilon)
            {
                Radio.__f_m_currentFadeVolume(self) = Radio.__f_m_fadeTargetVolume(self);
                Radio.__f_m_fadeSpeed(self) = -1f;
                self.OnFadeComplete();
            }
        }

        [Restores("Radio", "OnFadeComplete")]
        public static void Complete(Radio self)
        {
            if (Radio.__f_m_currentFadeVolume(self) > FadeEpsilon)
                return;
            if (Radio.__f_m_hasPendingStationSwitch(self))
            {
                self.ExecutePendingStationSwitch();
                return;
            }
            if (Radio.__f_m_hasPendingCustomStationSwap(self))
            {
                self.ExecutePendingCustomStationSwap();
                return;
            }
            if (Radio.__f_m_fadeStopWhenSilent(self))
            {
                Radio.__f_m_fadeStopWhenSilent(self) = false;
                self.SetRadioPlaying(false);
            }
        }

        [Restores("Radio", "ExecutePendingStationSwitch")]
        public static void SwitchStation(Radio self)
        {
            Radio.__f_m_activeCustomStation(self) = null;
            int station = Radio.__f_m_pendingStationSwitchIndex(self);
            var track = Radio.__f_m_pendingStationSwitchStartingTrack(self);
            self.ClearPendingStationSwitch();
            Radio.__f_m_pendingFadeIn(self) = true;
            self.SetStation(station, track);
        }

        [Restores("Radio", "ExecutePendingCustomStationSwap")]
        public static void SwitchCustom(Radio self)
        {
            var station = Radio.__f_m_pendingCustomStationValue(self);
            float fadeTime = Radio.__f_m_pendingFadeInTime(self);
            self.ClearPendingCustomStationSwap();
            Radio.__f_m_pendingFadeInTime(self) = fadeTime;
            Radio.__f_m_pendingFadeIn(self) = true;
            Radio.__f_m_activeCustomStation(self) = station;
            self.ForceRadioRebuild(false);
            self.SetRadioPlaying(true);
        }
    }
}
