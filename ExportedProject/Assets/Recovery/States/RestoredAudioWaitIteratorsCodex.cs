using Core.Audio;

namespace GGT.Recovery.States
{
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", ".ctor", "SetState")]
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", "System.Collections.IEnumerator.Reset", "ThrowOnReset")]
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", "System.Collections.Generic.IEnumerator<System.Object>.get_Current", "ReturnCurrent")]
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", "System.Collections.IEnumerator.get_Current", "ReturnCurrent")]
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", "WaitForFadeComplete", "CreateCapturedEnumerator")]
    [NativeIteratorBody("Radio/<WaitForFadeComplete>d__43", "MoveNext", "AdvanceCapturedEnumerator")]
    [NativeIteratorBody("Core.Audio.AudioManager/<WaitForMusicFadeComplete>d__101", "WaitForMusicFadeComplete", "CreateCapturedEnumerator")]
    [NativeIteratorBody("Core.Audio.AudioManager/<WaitForMusicFadeComplete>d__101", "MoveNext", "AdvanceCapturedEnumerator")]
    public static class RestoredAudioWaitIteratorsCodex
    {
        public static bool Advance(ref int state, ref object current, Radio owner)
        {
            if (state != 0 && state != 1)
                return false;
            state = -1;
            if (!owner.IsFading)
                return false;
            current = null;
            state = 1;
            return true;
        }

        public static bool Advance(ref int state, ref object current, AudioManager owner)
        {
            int previous = state;
            if (previous != 0 && previous != 1)
                return false;
            state = -1;
            if (previous == 0 && owner.m_radio == null)
                return false;
            if (!owner.m_radio.IsFading)
                return false;
            current = null;
            state = 1;
            return true;
        }
    }
}
