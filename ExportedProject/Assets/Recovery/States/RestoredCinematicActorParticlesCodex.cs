using Core.Actors;
using Core.Cinematics;
using Core.GFX.Cinematics;
using Core.Visuals;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Effect = Core.Cinematics.Events.CE_PlayFX;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicActorParticlesCodex
    {
        private const string Source = "Core.Cinematics.Events.CE_PlayFX";
        private const string SceneEvent = "Core.GFX.Cinematics.CinematicEvent_PlayActorPFX";

        [Restores(SceneEvent, ".ctor")]
        public static void InitializeScene(CinematicEvent_PlayActorPFX step) => step.m_maxPlayTime = -1f;

        [Restores(Source, ".ctor")]
        public static void Initialize(Effect self) => Effect.__f_m_maxPlayTime(self) = -1f;

        [Restores(Source, ".ctor")]
        public static void Initialize(Effect self, AssetReference asset, float maxPlayTime, ActorType target)
        {
            Effect.__f_m_particleAsset(self) = asset;
            Effect.__f_m_maxPlayTime(self) = maxPlayTime;
            Effect.__f_m_target(self) = target;
        }

        [Restores(SceneEvent, "GetEventInternal")]
        public static ICinematicEvent Create(CinematicEvent_PlayActorPFX step, CinematicController controller)
        {
            return new Effect(step.m_particleAsset, step.m_maxPlayTime, step.m_target).GetEvent(controller);
        }

        [Restores(Source + "/Instance", "TickInternal")]
        public static bool Tick(Effect.Instance instance, float deltaTime)
        {
            Effect.Instance.__f_m_endTimer(instance) -= deltaTime;
            return !instance.WaitUntilEventEnded || Effect.Instance.__f_m_endTimer(instance) <= 0f;
        }

        [Restores(Source + "/Instance", "InternalTriggerEvent")]
        public static bool Trigger(Effect.Instance instance)
        {
            var source = instance.Source;
            var asset = Effect.__f_m_particleAsset(source);
            if (asset != null)
            {
                var actor = ActorManager.Instance.GetFirstActorOfType(Effect.__f_m_target(source));
                Effect.Instance.__f_m_targetActor(instance) = actor;
                if (actor != null)
                {
                    PFXHelper.TriggerAtActorPosition(asset, actor.Id, Vector3.zero, null);
                    float cap = Effect.__f_m_maxPlayTime(source);
                    ref float remaining = ref Effect.Instance.__f_m_endTimer(instance);
                    if (cap > 0f && remaining > cap) remaining = cap;
                }
            }
            return !instance.WaitUntilEventEnded && !instance.IsDelayWaiting;
        }
    }
}
