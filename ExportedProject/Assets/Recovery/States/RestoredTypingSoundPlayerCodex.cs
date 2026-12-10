using Core.UI.Notifiables;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredTypingSoundPlayerCodex
    {
        [Restores("Core.UI.Notifiables.TypingSoundPlayer", ".ctor")]
        public static void Construct(TypingSoundPlayer self)
        {
            self.minTypingDelay = .03f;
            self.maxTypingRandomizedDelay = .05f;
        }

        [Restores("Core.UI.Notifiables.TypingSoundPlayer", "Start")]
        public static void Start(TypingSoundPlayer self)
        {
            self._typingSoundDelay = self.minTypingDelay;
        }

        [Restores("Core.UI.Notifiables.TypingSoundPlayer", "OnCaretMove")]
        public static void CaretMove(TypingSoundPlayer self)
        {
            float now = Time.unscaledTime;
            if (self._typingSoundDelay + self._lastTypingTime > now)
                return;

            self.audioSource.PlayOneShot(self.soundToPlay, 1f);
            self._lastTypingTime = Time.unscaledTime;
            self._typingSoundDelay = self.minTypingDelay + Random.Range(0f, self.maxTypingRandomizedDelay);
        }
    }
}
