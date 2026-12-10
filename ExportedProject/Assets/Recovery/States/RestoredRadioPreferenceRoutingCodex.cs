using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredRadioPreferenceRoutingCodex
    {
        [Restores("Radio", "SetLikedStatus")]
        public static void SetLiked(Radio self, RadioSound sound, bool add)
        {
            Radio.__f_m_data(self).SetLikedStatus(sound, add);
        }

        [Restores("Radio", "SetThumbsDownStatus")]
        public static void SetThumbsDown(Radio self, RadioSound sound, bool add, bool autoSkip)
        {
            bool shouldConsiderSkip = Radio.__f_m_data(self).SetThumbsDownStatus(sound, add);
            if (shouldConsiderSkip && autoSkip && self.CanPlay()
                && Radio.__f_m_activeRadioData(self).IsActive(sound))
            {
                self.SkipToNext(false);
            }
        }
    }
}
