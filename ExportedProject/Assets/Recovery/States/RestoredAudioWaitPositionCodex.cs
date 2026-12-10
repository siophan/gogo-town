using Core.Audio;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioWaitPositionCodex
    {
        [Restores("Core.Audio.AudioManager", "PlaySoundPositional")]
        public static AudioManager.AudioEvent_Positional PlayFollowing(AudioManager self,
            Transform follow, SoundData sound, bool preventDuplicates, bool looping)
        {
            Vector3 position = follow.position;
            AudioClip clip = sound.GetClip();
            float volume = sound.GetVolume();
            float pitch = sound.GetPitch();
            float distance = sound.GetDistMul();
            return self.PlaySoundPositional(position, follow, clip, volume, pitch,
                distance, preventDuplicates, looping);
        }
    }
}
