using System.Collections.Generic;
using Core.Audio;
using Core.Cameras;
using Core.Player;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioListenerCodex
    {
        [Restores("Core.Audio.AudioListenerPosition", ".ctor")]
        public static void Construct(AudioListenerPosition self)
        {self.m_virtualListeners=new Dictionary<int,Transform>();}
        [Restores("Core.Audio.AudioListenerPosition", "GetVirtualListener")]
        public static Transform Get(AudioListenerPosition self,int id)
        {
            Transform listener;
            if(!self.m_virtualListeners.TryGetValue(id,out listener))
            {
                var go=new GameObject(string.Format("VirtualListener_{0}",id));
                Object.DontDestroyOnLoad(go);
                listener=go.transform;
                self.m_virtualListeners.Add(id,listener);
            }
            return listener;
        }
        [Restores("Core.Audio.AudioListenerPosition", "Init")]
        public static void Init(AudioListenerPosition self)
        {foreach(int id in PlayerManager.Instance.ActiveActorIds)self.GetVirtualListener(id);}
        [Restores("Core.Audio.AudioListenerPosition", "UpdateVirtualListenerTransform")]
        public static Transform Update(AudioListenerPosition self,PlayerCamera camera)
        {
            var listener=self.GetVirtualListener(camera.Source.ActorId);
            var active=camera.Solver.ActiveSolver;
            if(active!=null)
            {
                if((int)active.GetActiveListenerType()==1)self.UpdateFollowCam(listener,camera);
                else self.UpdateRegularCam(listener,camera);
            }
            return listener;
        }
        [Restores("Core.Audio.AudioListenerPosition", "UpdateFollowCam")]
        public static void Follow(AudioListenerPosition self,Transform listener,PlayerCamera camera)
        {
            var position=camera.Solver.Position;
            var target=camera.ViewingCameraTargetPosition;
            listener.position=target+(position-target)*.1f;
            listener.rotation=camera.Camera.transform.rotation;
        }
        [Restores("Core.Audio.AudioListenerPosition", "UpdateRegularCam")]
        public static void Regular(AudioListenerPosition self,Transform listener,PlayerCamera camera)
        {
            listener.position=camera.Solver.Position;
            listener.rotation=camera.Camera.transform.rotation;
        }
    }
}
