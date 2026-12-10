using System;
using Core.Actors;
using Core.Actors.Events;
using Core.Cinematics;
using Core.Cinematics.Events;
using Core.Networking.Messages;
using Core.Player;
using EventComponent = Core.Actors.Modules.ActorEventModule.Component;
using EventInstance = Core.Cinematics.Events.CE_ActorEvent.Instance;
using InstanceBase = Core.Cinematics.CinematicEventBase<Core.Cinematics.Events.CE_ActorEvent, Core.Cinematics.Events.CE_ActorEvent.Instance>._Instance;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicActorEventCodex
    {
        [Restores("Core.Cinematics.Events.CE_ActorEvent", ".ctor")]
        public static void Initialize(CE_ActorEvent source, CE_ActorEvent.EState state, ActorEventProxy actorEvent, ActorType actorType)
        {
            CE_ActorEvent.__f_m_state(source) = state;
            CE_ActorEvent.__f_m_actorEvent(source) = actorEvent;
            CE_ActorEvent.__f_m_target(source) = actorType;
        }

        [Restores("Core.Cinematics.CinematicEvent_ActorEvent", "GetEventInternal")]
        public static ICinematicEvent Create(CinematicEvent_ActorEvent step, CinematicController controller)
            => new CE_ActorEvent(step.m_state, step.m_actorEvent, step.m_target).GetEvent(controller);

        [Restores("Core.Cinematics.Events.CE_ActorEvent/Instance", "TryResolveActor")]
        public static bool Resolve(EventInstance instance, out int actorId)
        {
            actorId = -1;
            var source = instance.Source;
            switch (CE_ActorEvent.__f_m_targetType(source))
            {
                case CE_ActorEvent.ETarget.FirstActorOfType:
                    var actor = ActorManager.Instance.GetFirstActorOfType(CE_ActorEvent.__f_m_target(source));
                    if (actor == null) return false;
                    actorId = actor.Id;
                    return true;
                case CE_ActorEvent.ETarget.ActivePlayer:
                    actorId = PlayerManager.Instance.LocalPrimaryPlayer.Id;
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Cinematics.Events.CE_ActorEvent/Instance", "InternalTriggerEvent")]
        public static bool Trigger(EventInstance instance)
        {
            ref int actorId = ref EventInstance.__f_m_targetActor(instance);
            if (!instance.TryResolveActor(out actorId)) return true;
            if (EventComponent.Components.TryGet(actorId, out var component))
            {
                var source = instance.Source;
                var state = CE_ActorEvent.__f_m_state(source);
                var proxy = CE_ActorEvent.__f_m_actorEvent(source);
                bool echo = CE_ActorEvent.__f_m_targetType(source) == CE_ActorEvent.ETarget.ActivePlayer &&
                            CE_ActorEvent.__f_m_echoEventToAllPlayers(source);
                switch (state)
                {
                    case CE_ActorEvent.EState.Begin:
                    case CE_ActorEvent.EState.Begin_Push:
                        bool push = state == CE_ActorEvent.EState.Begin_Push;
                        if (echo) CMD_AnimRequest.RequestBind(actorId, component.GetAction(proxy), push);
                        else component.BindNewAction(actorId, proxy, push);
                        break;
                    case CE_ActorEvent.EState.End:
                        if (echo) CMD_AnimRequest.RequestEnd(actorId, component.GetAction(proxy));
                        else component.EndAction(actorId, proxy);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            EventComponent.Components.Commit(component, true);
            return false;
        }

        [Restores("Core.Cinematics.Events.CE_ActorEvent/Instance", "TickInternal")]
        public static bool Tick(EventInstance instance, float deltaTime)
        {
            if (InstanceBase.__f_m_triggerDelay(instance) > 0f) return false;
            int actorId = EventInstance.__f_m_targetActor(instance);
            if (!InstanceBase.__f_m_waitUntilEnded(instance) || actorId <= 0 ||
                !EventComponent.Components.TryGet(actorId, out var component)) return true;
            return component.Events.Count == 0 && component.QueuedEvents.Count == 0;
        }
    }
}
