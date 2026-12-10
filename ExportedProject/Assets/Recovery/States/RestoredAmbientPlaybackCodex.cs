using Core.Audio;
using Core.Cameras;
using UnityEngine;
using Data = Core.Audio.AudioManager.AmbienceData;

namespace GGT.Recovery.States
{
    public static class RestoredAmbientPlaybackCodex
    {
        [Restores("Core.Audio.AudioManager", "PlaySoundPositional")]
        public static AudioManager.AudioEvent_Positional CreatePositional(
            AudioManager self, Vector3 position, Transform follow, AudioClip clip,
            float volume, float pitch, float distance, bool preventDuplicates, bool looping)
        {
            if (!clip)
                return null;

            var audioEvent = new AudioManager.AudioEvent_Positional();
            AudioManager.AudioEvent.__f_m_clip(audioEvent) = clip;
            AudioManager.AudioEvent.__f_m_baseVolume(audioEvent) = volume;
            AudioManager.AudioEvent.__f_m_basePitch(audioEvent) = pitch;
            AudioManager.AudioEvent_Positional.__f_m_followTransform(audioEvent) = follow;
            AudioManager.AudioEvent_Positional.__f_m_position(audioEvent) = position;
            AudioManager.AudioEvent.__f_m_IsLooping(audioEvent) = looping;
            AudioManager.AudioEvent_Positional.__f_m_distanceMul(audioEvent) = distance;
            AudioManager.AudioEvent.__f_m_preventDupes(audioEvent) = preventDuplicates;
            self.m_activeEvents.Add(audioEvent);
            return audioEvent;
        }

        [Restores("Core.Audio.AudioManager/AmbienceData", "UpdateBoundSource")]
        public static void Update(Data self, SoundData_Ambience sound, float normalizeFactor)
        {
            if (!self.m_boundAudioSource)
                return;

            self.m_boundAudioSource.clip = sound.GetClip();
            if (!self.m_boundAudioSource.isPlaying)
                self.m_boundAudioSource.Play();
            self.m_boundAudioSource.volume = sound.baseVolume * self.m_currentWeight * normalizeFactor;
            if (self.m_spiceTick <= 0f)
                self.PlayNewSpice(sound);
        }

        [Restores("Core.Audio.AudioManager/AmbienceData", "PlayNewSpice")]
        public static void Spice(Data self, SoundData_Ambience sound)
        {
            if (!sound.randomSpiceClips)
                return;

            var clip = sound.randomSpiceClips.GetClip();
            var position = CameraManager.Instance.PrimaryCamera.ViewingCameraTargetPosition;
            float xDistance = Random.value;
            float xDirection = Random.value > .5f ? 1f : -1f;
            position.x += (xDistance * 6f + 3f) * xDirection;
            float zDistance = Random.value;
            float zDirection = Random.value > .5f ? 1f : -1f;
            position.z += (zDistance * 6f + 3f) * zDirection;

            var manager = AudioManager.Instance;
            float volume = sound.randomSpiceClips.GetVolume();
            float weight = self.m_currentWeight;
            float pitch = sound.randomSpiceClips.GetPitch();
            float distance = sound.randomSpiceClips.GetDistMul();
            manager.PlaySoundPositional(position, null, clip, weight * volume, pitch, distance, false, false);
            float duration = clip.length;
            self.m_spiceTick = duration + Random.Range(-sound.spiceTimeBeforeClipEnds, sound.spiceTimeAfterClipEnds);
        }
    }
}
