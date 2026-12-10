using Core.Audio;
using Core.Utils;
using UnityEngine;
using E = Core.Audio.AudioManager.AudioEvent;

namespace GGT.Recovery.States
{
    // Request construction and sound selection only. Audio source allocation/ticking is separate.
    public static class RestoredGlobalAudioRequestsCodex
    {
        [Restores("Core.Audio.SoundData_Mod", ".ctor")]
        public static void ModInit(SoundData_Mod self)
        { self.pitchMinMax=Vector2.one; self.volumeMinMax=Vector2.one; self.distMul=1; }
        [Restores("Core.Audio.SoundData_Mod", "GetPitch")]
        public static float Pitch(SoundData_Mod self) => self.bModFX ? Random.Range(self.pitchMinMax.x,self.pitchMinMax.y) : 1;
        [Restores("Core.Audio.SoundData_Mod", "GetVolume")]
        public static float Volume(SoundData_Mod self) => self.bModFX ? Random.Range(self.volumeMinMax.x,self.volumeMinMax.y) : 1;
        [Restores("Core.Audio.SoundData_Mod", "GetDistMul")]
        public static float Distance(SoundData_Mod self) => self.bModFX ? self.distMul : 1;

        [Restores("Core.Audio.SoundData_Random", "GetClip")]
        public static AudioClip Clip(SoundData_Random self)
        {
            if(!self.bPreventRepeats) return self.clipArray[Random.Range(0,self.clipArray.Length)];
            if(--self.idx<0) self.Shuffle();
            return self.clipArray[self.shuffle[self.idx]];
        }
        [Restores("Core.Audio.SoundData_Random", "Shuffle")]
        public static void Shuffle(SoundData_Random self)
        { self.idx=self.clipArray.Length-1; self.shuffle=Rando.global.RandomIndices(self.clipArray.Length,self.clipArray.Length); }

        [Restores("Core.Audio.AudioManager/AudioEvent", ".ctor")]
        public static void EventInit(E self)
        {
            E.__f_m_fadeSpeed(self)=-1;
            E.__f_m_baseVolume(self)=E.__f_m_modVolume(self)=E.__f_m_basePitch(self)=E.__f_m_modPitch(self)=1;
            self.Init();
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "Init")]
        public static void Init(E self) => E.__f_m_bestListener(self)=null;
        [Restores("Core.Audio.AudioManager/AudioEvent", "SetClip")]
        public static void SetClip(E self,AudioClip clip,float baseVolume)
        { E.__f_m_clip(self)=clip; E.__f_m_baseVolume(self)=baseVolume; }

        [Restores("Core.Audio.AudioManager", "PlaySoundGlobal")]
        public static AudioManager.AudioEvent_Global Play(AudioManager self,SoundData sound,bool preventDuplicates,bool looping)
        {
            var clip=sound.GetClip(); var volume=sound.GetVolume(); var pitch=sound.GetPitch();
            return self.PlaySoundGlobal(clip,volume,pitch,preventDuplicates,looping);
        }
        [Restores("Core.Audio.AudioManager", "PlaySoundGlobal")]
        public static AudioManager.AudioEvent_Global Play(AudioManager self,AudioClip clip,float volume,float pitch,bool preventDuplicates,bool looping)
        {
            if(!clip) return null;
            var result=new AudioManager.AudioEvent_Global();
            E.__f_m_clip(result)=clip;
            E.__f_m_IsLooping(result)=looping;
            E.__f_m_preventDupes(result)=preventDuplicates;
            E.__f_m_baseVolume(result)=volume;
            E.__f_m_basePitch(result)=pitch;
            self.m_activeEvents.Add(result);
            return result;
        }
    }
}
