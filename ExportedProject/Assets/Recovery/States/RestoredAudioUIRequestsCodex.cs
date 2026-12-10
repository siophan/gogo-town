using Core.Audio;
namespace GGT.Recovery.States
{
    public static class RestoredAudioUIRequestsCodex
    {
        [Restores("Core.Audio.AudioManager", "PlaySoundUI")]
        public static AudioManager.AudioEvent_Global UI(AudioManager self,SoundData sound,float pitchOffset)
        {
            var clip=sound.GetClip();
            float volume=sound.GetVolume();
            float pitch=sound.GetPitch()+pitchOffset;
            return self.PlaySoundGlobal(clip,volume,pitch,true,false);
        }
        [Restores("Core.Audio.AudioManager", "EVENT_OnTriggerGlobal")]
        public static void Global(AudioManager self,SoundData sound,bool duplicates,bool looping)
        { self.PlaySoundGlobal(sound,duplicates,looping); }
    }
}
