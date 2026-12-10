using Core.Audio;

namespace GGT.Recovery.States
{
    [NativeIteratorBody("Core.Audio.AudioManager/<DoPreloadInternal>d__0", "DoPreloadInternal", "CreateCapturedEnumerator")]
    [NativeIteratorBody("Core.Audio.AudioManager/<DoPreloadInternal>d__0", "MoveNext", "AdvanceCapturedEnumerator")]
    public static class RestoredAudioPreloadIteratorsCodex
    {
        public static bool Advance(ref int state, ref object current, AudioManager owner)
        {
            int previous = state;
            if (previous != 0 && previous != 1)
                return false;

            state = -1;
            if (previous == 0)
                owner.m_radio.Load();

            if (owner.m_radio.Loaded)
                return false;

            current = null;
            state = 1;
            return true;
        }
    }
}
