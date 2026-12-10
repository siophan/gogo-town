using Core.Audio;
using Unity.Profiling;
using UnityEngine;
using E=Core.Audio.AudioManager.AudioEvent;

namespace GGT.Recovery.States
{
    public static class RestoredGlobalAudioSourceCodex
    {
        [Restores("Core.Audio.AudioManager", ".cctor")]
        public static void Defaults()
        {
            AudioManager.s_defaultSpatialBlend=1;
            AudioManager.s_defaultMaxDist=16;
            AudioManager.s_duplicateSoundThreshold=.04f;
            AudioManager.s_audioPriorityPositional=128;
            AudioManager.s_audioPriorityPositionalLooping=130;
            AudioManager.s_audioPriorityGlobal=140;
            AudioManager.s_musicVolumeOffset=.333f;
            AudioManager.s_audioPoolNum=128;
            AudioManager.s_ambientUpdate=new ProfilerMarker("AudioUpdateTick Ambience Update");
            AudioManager.s_ambientSkipStride=33;
            AudioManager.s_rcpAmbientSkipStride=1f/AudioManager.s_ambientSkipStride;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "BindAudioObject")]
        public static void Bind(E self,AudioManager.AudioObject value)
        {
            self.m_assignedAudioObject=value;
            var source=self.m_assignedAudioObject.m_audioSource;
            source.clip=E.__f_m_clip(self);
            source.time=0;
            source.volume=E.__f_m_modVolume(self)*E.__f_m_baseVolume(self);
            source.pitch=E.__f_m_modPitch(self)*E.__f_m_basePitch(self);
            source.spatialBlend=AudioManager.s_defaultSpatialBlend;
            source.dopplerLevel=0;
            source.maxDistance=AudioManager.s_defaultMaxDist;
            source.loop=E.__f_m_IsLooping(self);
            source.enabled=true;
            source.Play();
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Global", "BindAudioObject")]
        public static void BindGlobal(AudioManager.AudioEvent_Global self,AudioManager.AudioObject value)
        {
            self.__base_BindAudioObject(value);
            var source=self.m_assignedAudioObject.m_audioSource;
            source.spatialBlend=0;
            source.priority=AudioManager.s_audioPriorityGlobal;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "IsActivelyPlaying")]
        public static bool Playing(E self)
        {
            if(self.m_assignedAudioObject==null||!self.m_assignedAudioObject.m_audioSource.isActiveAndEnabled)return false;
            return self.m_assignedAudioObject.m_audioSource.isPlaying||E.__f_m_pauseState(self);
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Global", "IsConsumed")]
        public static bool Consumed(AudioManager.AudioEvent_Global self)
        {
            if(!E.__f_m_IsLooping(self)&&!self.IsActivelyPlaying())return true;
            if(!(E.__f_m_fadeSpeed(self)>0)||E.__f_m_IsFadeDirUp(self))return false;
            return E.__f_m_modVolume(self)*E.__f_m_baseVolume(self)<=.0001f;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "SetModVolumeImmediate")]
        public static void Volume(E self,float value)
        {
            E.__f_m_modVolume(self)=value;
            if(self.m_assignedAudioObject!=null)self.m_assignedAudioObject.m_audioSource.volume=value*E.__f_m_baseVolume(self);
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "SetPitchImmediate")]
        public static void Pitch(E self,float value)
        {
            E.__f_m_basePitch(self)=value;
            if(self.m_assignedAudioObject!=null)self.m_assignedAudioObject.m_audioSource.pitch=value*E.__f_m_modPitch(self);
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "FadeDownAndRemove")]
        public static void FadeDown(E self,float time)
        { E.__f_m_fadeSpeed(self)=1f/time; E.__f_m_IsFadeDirUp(self)=false; }
        [Restores("Core.Audio.AudioManager/AudioEvent", "FadeUp")]
        public static void FadeUp(E self,float time)
        { E.__f_m_fadeSpeed(self)=1f/time; E.__f_m_IsFadeDirUp(self)=true; }
        [Restores("Core.Audio.AudioManager/AudioEvent", "IsFadeDownPendingRemove")]
        public static bool Pending(E self)=>E.__f_m_fadeSpeed(self)>0&&!E.__f_m_IsFadeDirUp(self);
        [Restores("Core.Audio.AudioManager/AudioEvent", "IsVolumeSilent")]
        public static bool Silent(E self)=>E.__f_m_modVolume(self)*E.__f_m_baseVolume(self)<=.0001f;
    }
}
