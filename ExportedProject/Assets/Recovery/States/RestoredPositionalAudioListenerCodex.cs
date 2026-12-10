using Core.Audio;
using UnityEngine;
using E=Core.Audio.AudioManager.AudioEvent;
using P=Core.Audio.AudioManager.AudioEvent_Positional;
namespace GGT.Recovery.States
{
    public static class RestoredPositionalAudioListenerCodex
    {
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "Init")]
        public static void Init(P self)
        {E.__f_m_bestListener(self)=null;P.__f_m_dopplerLevel(self)=0;P.__f_m_distanceMul(self)=1;}
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "CheckBestVirtualListener")]
        public static void Check(P self,int id,Vector3 position,Transform listener)
        {
            Vector3 delta=P.__f_m_position(self)-position;
            float distance=(delta.y*delta.y+delta.x*delta.x)+delta.z*delta.z;
            if(E.__f_m_bestListenerPrevDist(self)>distance)
            {E.__f_m_bestListenerPrevDist(self)=distance;E.__f_m_bestListener(self)=listener;}
        }
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "CulledByListener")]
        public static bool Culled(P self)
        {return !E.__f_m_isVolumeAudible(self)||!E.__f_m_bestListener(self)||!self.IsWithinListenerRange();}
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "IsWithinListenerRange")]
        public static bool Within(P self)
        {float radius=P.__f_m_distanceMul(self)*AudioManager.s_defaultMaxDist;return radius*radius>E.__f_m_bestListenerPrevDist(self);}
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional", "GetListenerDuckAttenuation")]
        public static float Duck(P self)
        {
            if(!E.__f_m_bestListener(self))return 0;
            float radius=AudioManager.s_defaultMaxDist*P.__f_m_distanceMul(self);
            if(radius<=0)return 0;
            float ratio=Mathf.Sqrt(E.__f_m_bestListenerPrevDist(self))/radius;
            return 1-(ratio<0?0:ratio>1?1:ratio);
        }
    }
}
