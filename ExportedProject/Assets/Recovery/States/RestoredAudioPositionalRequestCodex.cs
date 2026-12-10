using Core.Audio;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioPositionalRequestCodex
    {
        [Restores("Core.Audio.AudioManager", "PlaySoundPositional")]
        public static AudioManager.AudioEvent_Positional Play(AudioManager self,
            Vector3 position, SoundData sound, bool preventDuplicates, bool looping)
        {
            AudioClip clip = sound.GetClip();
            float volume = sound.GetVolume();
            float pitch = sound.GetPitch();
            float distance = sound.GetDistMul();
            return self.PlaySoundPositional(position, null, clip, volume, pitch,
                distance, preventDuplicates, looping);
        }
    }
}
