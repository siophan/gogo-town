using Core.Audio;
using UnityEngine;
using E=Core.Audio.AudioManager.AudioEvent;
using AO=Core.Audio.AudioManager.AudioObject;

namespace GGT.Recovery.States
{
    public static class RestoredAudioPoolCodex
    {
        [Restores("Core.Audio.AudioManager/AudioObject", ".ctor")]
        public static void Init(AO self,AudioSource source)
        { self.m_audioSource=source; self.m_transform=self.m_audioSource.transform; self.Reset(); }
        [Restores("Core.Audio.AudioManager/AudioObject", "Reset")]
        public static void Reset(AO self)
        { self.m_audioSource.Stop(); self.m_audioSource.resource=null; self.m_audioSource.enabled=false; }
        [Restores("Core.Audio.AudioManager/AudioObject", "Stop")]
        public static void Stop(AO self)=>self.m_audioSource.Stop();

        [Restores("Core.Audio.AudioManager", "GetAudioObject")]
        public static bool Take(AudioManager self,E evt,out AO result)
        {
            if(evt.IsPreventingDuplicates())
            {
                for(int i=0;i<self.m_activeAO.Count;i++)
                {
                    if(!self.m_activeAO[i].m_audioSource.isActiveAndEnabled)continue;
                    if(!self.m_activeAO[i].m_audioSource.isPlaying)continue;
                    if(self.m_activeAO[i].m_audioSource.loop)continue;
                    if(self.m_activeAO[i].m_audioSource.clip!=evt.GetClip())continue;
                    if(AudioManager.s_duplicateSoundThreshold>self.m_activeAO[i].m_audioSource.time)
                    { result=null;return false; }
                }
            }
            if(self.m_pooledAO.Count<=0)
            {
                Core.Debugging.Log.Error((object)"Audio pool - unable to get a sound emitter; consider increasing pool size.");
                result=null;return false;
            }
            var value=self.m_pooledAO[0];
            self.m_pooledAO.RemoveAt(0);
            self.m_activeAO.Add(value);
            value.Reset();
            result=value;return true;
        }
        [Restores("Core.Audio.AudioManager", "ReturnToPool")]
        public static void Return(AudioManager self,AO value)
        { value.Reset();self.m_activeAO.Remove(value);self.m_pooledAO.Add(value); }
        [Restores("Core.Audio.AudioManager", "ValidateForAudioObject")]
        public static void Validate(AudioManager self,E evt)
        {
            if(!evt.CulledByListener())
            {
                if(evt.m_assignedAudioObject==null)
                {
                    AO value;
                    if(!self.GetAudioObject(evt,out value))return;
                    evt.BindAudioObject(value);
                }
                evt.UpdateAssignedAudioObject();
            }
            else if(evt.m_assignedAudioObject!=null)
            { self.ReturnToPool(evt.m_assignedAudioObject);evt.m_assignedAudioObject=null; }
        }
        [Restores("Core.Audio.AudioManager", "TerminateEvent")]
        public static void Terminate(AudioManager self,E evt)
        {
            if(evt.m_assignedAudioObject!=null)
            {self.ReturnToPool(evt.m_assignedAudioObject);evt.m_assignedAudioObject=null;}
            self.m_activeEvents.Remove(evt);
        }
        [Restores("Core.Audio.AudioManager/AudioEvent", "Remove")]
        public static void Remove(E self,bool forceSoundObjectReset)=>AudioManager.Instance.TerminateEvent(self);
    }
}
