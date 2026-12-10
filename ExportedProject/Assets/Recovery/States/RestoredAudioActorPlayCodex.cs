using Core.Actors.Modules;
using Core.Audio;
using Core.Cameras;
using Core.Managers;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioActorPlayCodex
    {
        [Restores("Core.Audio.AudioManager", "EVENT_OnTriggerActor")]
        public static void OnTriggerActor(AudioManager self, int actorId, Vector3 offset, SoundData sound)
        {
            self.PlaySoundActor(actorId, offset, sound);
        }

        [Restores("Core.Audio.AudioManager", "PlaySoundActor")]
        public static void PlayActor(AudioManager self, int actorId, Vector3 offset, SoundData sound)
        {
            if (actorId <= 0)
                return;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out var visuals))
                return;
            if (visuals.TryGetVisualForActor(actorId, out var visual))
            {
                var position = visual.transform.TransformPoint(offset);
                AudioManager.Instance.PlaySoundPositional(position, sound, true, false);
                return;
            }
            var actorPosition = PositionModule.Component.Components.Get(actorId);
            if (CameraManager.Instance.PositionVisible(PositionModule.Component.__f_m_levelPosition(ref actorPosition)))
                AudioManager.Instance.PlaySoundPositional(actorPosition.UnityWorldPosition, sound, true, false);
        }
    }
}
