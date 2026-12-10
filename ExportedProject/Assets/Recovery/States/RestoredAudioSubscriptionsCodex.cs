using Core.Audio;
using Core.Cameras;
using Core.Managers;
using Core.Options;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioSubscriptionsCodex
    {
        [Restores("Core.Audio.AudioManager", "PostInitInternal")]
        public static void PostInit(AudioManager self)
        {
            GameOptions.AddEventListener(EOptionsKeys.master_volume, self.OnVolumeChange);
            GameOptions.AddEventListener(EOptionsKeys.music_volume, self.OnVolumeChange);
            GameOptions.AddEventListener(EOptionsKeys.sfx_volume, self.OnVolumeChange);
            GameOptions.AddEventListener(EOptionsKeys.streamer_mode, self.RebuildRadio);
            self.TriggerActor.AddListener(self.EVENT_OnTriggerActor);
            self.TriggerPositional.AddListener(self.EVENT_OnTriggerPositional);
            self.TriggerGlobal.AddListener(self.EVENT_OnTriggerGlobal);
            self.SetVolumes();
        }

        [Restores("Core.Audio.AudioManager", "DisposeInternal")]
        public static void Dispose(AudioManager self)
        {
            SingletonManager<AudioManager>.Instance = null;
            GameOptions.RemoveEventListener(EOptionsKeys.master_volume, self.OnVolumeChange);
            GameOptions.RemoveEventListener(EOptionsKeys.music_volume, self.OnVolumeChange);
            GameOptions.RemoveEventListener(EOptionsKeys.sfx_volume, self.OnVolumeChange);
            GameOptions.RemoveEventListener(EOptionsKeys.streamer_mode, self.RebuildRadio);
            self.TriggerActor.RemoveListener(self.EVENT_OnTriggerActor);
            self.TriggerPositional.RemoveListener(self.EVENT_OnTriggerPositional);
            self.TriggerGlobal.RemoveListener(self.EVENT_OnTriggerGlobal);
            CameraManager.Instance.OnActiveCameraMove.RemoveListener(self.PostCameraUpdate);
        }

        [Restores("Core.Audio.AudioManager", "EVENT_OnTriggerPositional")]
        public static void Positional(AudioManager self, Vector3 position, SoundData sound,
            bool preventDuplicates, bool looping)
        {
            self.PlaySoundPositional(position, sound, preventDuplicates, looping);
        }
    }
}
