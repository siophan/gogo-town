using Core.Actors;
using Core.Cinematics;
using Core.Debugging;
using Core.Sim.Systems;
using UnityEngine;
using Movement = Core.Actors.Modules.MoveableModule.Component;
using Schedule = Core.Actors.Modules.ScheduleModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicAnimationAndIdleCodex
    {
        [Restores("Core.Cinematics.CinematicEvent_PlayAnimation", ".ctor")]
        public static void Initialize(CinematicEvent_PlayAnimation step) => step.m_crossFadeAmount = 0.2f;

        [Restores("Core.Cinematics.CinematicEvent_PlayAnimation", "InternalTriggerEvent")]
        public static bool Start(CinematicEvent_PlayAnimation step)
        {
            if (step.m_clipToPlay)
            {
                step.m_animatorRef.CrossFade(step.m_clipToPlay.name, step.m_crossFadeAmount);
                step.endTimer = step.m_clipToPlay.length;
            }
            else
                Log.Error("Error: no defined animation clip on " + step.gameObject.name, null, null);
            return !step.m_waitUntilEnded && !step.m_isDelayWaiting;
        }

        [Restores("Core.Cinematics.CinematicEvent_PlayAnimation", "Tick")]
        public static bool Tick(CinematicEvent_PlayAnimation step, float deltaTime)
        {
            step.endTimer -= deltaTime;
            if (step.m_isDelayWaiting) return false;
            if (!step.m_waitUntilEnded || step.endTimer <= 0f) return true;
            return !step.m_animatorRef.isPlaying;
        }

        [Restores("Core.Cinematics.CinematicEvent_ForceIdle", "InternalTriggerEvent")]
        public static bool SetIdle(CinematicEvent_ForceIdle step)
        {
            var actor = ActorManager.Instance.GetFirstActorOfType(step.Target);
            if (actor == null) return true;
            if (!Schedule.Components.TryGet(actor.Id, out var schedule)) return false;
            schedule.Disabled = step.SetIdle;
            if (step.SetIdle)
            {
                if (schedule.ActiveLogicId > 0 && LogicSystem.CanCancelLogic(schedule.ActiveLogicId))
                {
                    LogicSystem.Terminate(schedule.ActiveLogicId, true);
                    schedule.ActiveLogicId = -1;
                }
                var movement = Movement.Components.Get(actor.Id);
                movement.ClearMovement();
                Movement.Components.Commit(movement, true);
            }
            Schedule.Components.Commit(schedule, true);
            return true;
        }
    }
}
