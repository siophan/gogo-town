using Core.Audio;
using UnityEngine;
using E=Core.Audio.AudioManager.AudioEvent;
using P=Core.Audio.AudioManager.AudioEvent_Positional;
namespace GGT.Recovery.States
{
    public static class RestoredPositionalAudioPlaybackCodex
    {
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "IsActivelyPlaying")]
        public static bool Playing(P self)=>self.__base_IsActivelyPlaying();
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "BindAudioObject")]
        public static void Bind(P self,AudioManager.AudioObject value)
        {
            self.__base_BindAudioObject(value);
            var source=self.m_assignedAudioObject.m_audioSource;
            source.time=P.__f_m_phaseOffset(self);
            source.dopplerLevel=P.__f_m_dopplerLevel(self);
            source.maxDistance=AudioManager.s_defaultMaxDist*P.__f_m_distanceMul(self);
            source.priority=E.__f_m_IsLooping(self)?AudioManager.s_audioPriorityPositionalLooping:AudioManager.s_audioPriorityPositional;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "UpdateAssignedAudioObject")]
        public static void Update(P self)
        {
            var transform=self.m_assignedAudioObject.m_transform;
            var position=E.__f_m_bestListener(self).InverseTransformPoint(P.__f_m_position(self));
            transform.position=position;
            self.m_assignedAudioObject.m_audioSource.pitch=E.__f_m_modPitch(self)*E.__f_m_basePitch(self);
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "TickInternal")]
        public static void Tick(P self,ref float duck,float delta,bool paused,float mixPitch)
        {
            self.__base_TickInternal(ref duck,delta,paused,mixPitch);
            if(!E.__f_m_isVolumeAudible(self))return;
            if(P.__f_m_followTransform(self))P.__f_m_position(self)=P.__f_m_followTransform(self).position;
            E.__f_m_modPitch(self)=mixPitch;
            if(E.__f_m_pauseState(self)!=paused)
            {
                E.__f_m_pauseState(self)=paused;
                if(self.m_assignedAudioObject!=null)
                {
                    if(paused)self.m_assignedAudioObject.m_audioSource.Pause();
                    else self.m_assignedAudioObject.m_audioSource.UnPause();
                }
            }
            E.__f_m_isVolumeAudible(self)=true;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "IsConsumed")]
        public static bool Consumed(P self)
        {
            if(!E.__f_m_IsLooping(self)&&!self.IsActivelyPlaying())return true;
            if(!(E.__f_m_fadeSpeed(self)>0)||E.__f_m_IsFadeDirUp(self))return false;
            return E.__f_m_modVolume(self)*E.__f_m_baseVolume(self)<=.0001f;
        }
    }
}
