using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Events;
using Core.Transitions;
using TC = Core.Actors.Modules.TransitionModule.Component;
using LP = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionLifecycleCodex
    {
        [Restores("Core.Transitions.TransitionManager", "OnGamePreStart")]
        public static void OnGamePreStart(TransitionManager self, bool isNewGame)
        {
            ActorManager.Instance.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
            ActorManager.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropMoved.AddListener(self.EVENT_OnPropMoved);
            self.RebuildLinkList();
        }

        [Restores("Core.Transitions.TransitionManager", "EVENT_OnActorDestroyed")]
        public static void OnActorDestroyed(TransitionManager self, int actorId)
        {
            if (self.IsTransition(actorId))
            {
                self.RebuildLinkList();
            }
        }

        [Restores("Core.Transitions.TransitionManager", "EVENT_OnActorCreated")]
        public static void OnActorCreated(TransitionManager self, Actor actor)
        {
            var module = Actor.__f_m_actorType(actor).GetModule<TransitionModule>();
            if (module != null && (UnityEngine.Object)module.LinkableZones != null)
            {
                self.RebuildLinkList();
            }
        }

        [Restores("Core.Transitions.TransitionManager", "EVENT_OnPropMoved")]
        public static void OnPropMoved(TransitionManager self, int actorId, LP position)
        {
            var components = TC.Components;
            if (components == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            if (components.Has(actorId))
            {
                self.RebuildLinkList();
            }
        }
    }
}
