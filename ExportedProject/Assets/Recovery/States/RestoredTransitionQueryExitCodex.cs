using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Events;
using Core.Transitions;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionQueryExitCodex
    {
        [Restores("Core.Transitions.TransitionManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(TransitionManager self)
        {
            ActorManager.Instance.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
            ActorManager.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_OnPropMoved);
            TransitionManager.__f_m_links(self).Clear();
        }

        [Restores("Core.Transitions.TransitionManager", "IsLinked")]
        public static bool IsLinked(TransitionManager self, int transitionId)
        {
            var positions = PositionModule.Components;
            if (positions == null || ComponentCollection<PositionModule.Component>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            var position = positions.Get(transitionId);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones))
            {
                ZonedPropActorType.GetZonesAtPosition(PositionModule.Component.__f_m_levelPosition(ref position), false, ref zones, false);
                foreach (int zoneId in zones)
                {
                    foreach (TransitionManager.TransitionLink link in TransitionManager.__f_m_links(self))
                    {
                        if (link.Zones.Contains(zoneId) && link.Zones.Count > 1)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }
    }
}
