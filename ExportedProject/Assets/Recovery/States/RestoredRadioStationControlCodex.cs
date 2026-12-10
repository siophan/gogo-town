using Core.Audio;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredRadioStationControlCodex
    {
        [Restores("Radio", "ChangeStationNext")]
        public static void Next(Radio self)
        {
            Change(self, 1);
        }

        [Restores("Radio", "ChangeStationPrev")]
        public static void Previous(Radio self)
        {
            Change(self, -1);
        }

        private static void Change(Radio self, int direction)
        {
            if (self.CurrentStation < 0 || self.CurrentStation >= Radio.__f_m_radioStationsData(self).Length)
                self.CurrentStation = 0;
            int current = self.CurrentStation;
            int count = Radio.__f_m_radioStationsData(self).Length;
            int next = current + direction;
            if (next < 0)
                next = next % count + count;
            var data = Radio.__f_m_data(self);
            Radio.SerializedData.__f_m_isDirty(data) = true;
            Radio.SerializedData.__f_m_currentStation(data) = next % count;
            self.ForceRadioRebuild(true);
        }

        [Restores("Radio", "ShuffleStation")]
        public static void Shuffle(Radio self)
        {
            Radio.__f_m_musicSource(self).Stop();
            self.ShuffleStation(self.GetCurrentStation(), true, Radio.__f_m_activeRadioData(self));
            Radio.__f_m_activeRadioData(self).ResetIndex();
            AudioManager.Instance.OnQueueChanged?.Invoke();
            self.SkipToNext(false);
        }

        [Restores("Radio", "SetStation")]
        public static void Set(Radio self, int stationIndex, MusicData startingTrack)
        {
            if (!Radio.__f_m_musicSource(self) || stationIndex < 0)
                return;
            if (stationIndex >= Radio.__f_m_radioStationsData(self).Length)
                return;

            self.ClearPendingStationSwitch();
            self.CurrentStation = stationIndex;
            Radio.__f_m_isRadioPlaying(self) = true;
            Radio.__f_m_isRadioPaused(self) = false;
            Radio.__f_m_musicSource(self).Stop();
            self.BuildNewRadioQueue();

            if (startingTrack && Radio.__f_m_activeRadioData(self).TrySkipTo(startingTrack, out var selected))
            {
                self.PlaySoundData(selected, false);
                return;
            }
            if (Radio.__f_m_activeRadioData(self).TrySkip(self, 1, out var next, out var index))
            {
                self.PlaySoundData(next, false);
                return;
            }

            Radio.__f_m_stationIsEmpty(self) = true;
            Radio.__f_m_pendingFadeIn(self) = false;
            self.ResetFadeForPlayback();
            self.UpdateInternalVolume();
        }
    }
}
