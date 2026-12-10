using Core.Audio;
using UnityEngine;
using E=Core.Audio.AudioManager.AudioEvent;

namespace GGT.Recovery.States
{
    public static class RestoredAudioEventTickCodex
    {
        // Native SSE unordered comparisons preserve NaN through these operations.
        static float Move(float current,float target,float delta)
        {
            float diff=target-current;
            if(delta<Mathf.Abs(diff)||float.IsNaN(delta)||float.IsNaN(diff))
                return current+((diff<0||float.IsNaN(diff))?-1f:1f)*delta;
            return target;
        }
        static float Clamp(float value)=>value<0?0:value>1?1:value;
        [Restores("Core.Audio.AudioManager/AudioEvent", "TickInternal")]
        public static void Tick(E self,ref float duck,float delta,bool paused,float mixPitch)
        {
            float attenuation=self.GetListenerDuckAttenuation();
            E.__f_m_bestListenerPrevDist(self)=float.PositiveInfinity;
            if(E.__f_m_fadeSpeed(self)>0)
            {
                float volume=Move(E.__f_m_modVolume(self),E.__f_m_IsFadeDirUp(self)?1:0,delta*E.__f_m_fadeSpeed(self));
                E.__f_m_modVolume(self)=volume;
                if(self.m_assignedAudioObject!=null)
                    self.m_assignedAudioObject.m_audioSource.volume=volume*E.__f_m_baseVolume(self);
                if(!E.__f_m_IsFadeDirUp(self))
                {
                    if(volume<=.0001f){E.__f_m_isVolumeAudible(self)=false;return;}
                }
                else if(volume>=.9999f)E.__f_m_fadeSpeed(self)=-1;
            }
            if(E.__f_m_IsAutoDuckingMusic(self))
                duck=(1-Clamp(E.__f_m_modVolume(self)*E.__f_m_baseVolume(self))*attenuation)*duck;
            E.__f_m_isVolumeAudible(self)=true;
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "ApplyAutoduck")]
        public static void Apply(E self,ref float duck,float attenuation)
        {
            if(E.__f_m_IsAutoDuckingMusic(self))
                duck=(1-Clamp(E.__f_m_modVolume(self)*E.__f_m_baseVolume(self))*attenuation)*duck;
        }
    }
}
