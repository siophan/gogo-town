using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Pooling;
using Core.Transitions;
using UnityEngine;
using PC = Core.Actors.Modules.PositionModule.Component;
using TC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionLinkRebuildCodex
    {
        [Restores("Core.Transitions.TransitionManager", "RebuildLinkList")]
        public static void RebuildLinkList(TransitionManager self)
        {
            TransitionManager.__f_m_links(self).Clear();
            using (ThreadSafeListPool<int>.Get(out List<int> transitionIds))
            {
                var transitions = TC.Components;
                if (transitions == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                transitions.GetActors(transitionIds);
                for (int i = transitionIds.Count - 1; i >= 0; i--)
                {
                    self.CalculateZoneTransitions(transitionIds[i]);
                }
                self.PrintLinks();
            }
        }

        [Restores("Core.Transitions.TransitionManager", "CalculateZoneTransitions")]
        public static void CalculateZoneTransitions(TransitionManager self, int sourceTransitionId)
        {
            var transitions = TC.Components;
            if (transitions == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            var transition = transitions.Get(sourceTransitionId);
            if (!transition.IsLinked || !DisabledActors.IsActionsModuleActive(sourceTransitionId, true))
            {
                return;
            }
            if ((UnityEngine.Object)transition.Source.LinkableZones == null)
            {
                return;
            }
            var positions = PositionModule.Components;
            if (positions == null || ComponentCollection<PC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            var position = positions.Get(sourceTransitionId);
            var sourcePosition = PC.__f_m_levelPosition(ref position);
            if (transition.TryGetCustomEnterPosition(out var enterPosition))
            {
                sourcePosition.Set(enterPosition.WorldPosition);
            }
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> sourceZones))
            {
                ZonedPropActorType.GetZonesAtPosition(sourcePosition, false, ref sourceZones, false);
                if (sourceZones.Count == 0)
                {
                    return;
                }
                if (!transition.TryGetTargetPositionAndHeading(out var targetPosition, out _))
                {
                    return;
                }
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> targetZones))
                {
                    ZonedPropActorType.GetZonesAtPosition(targetPosition, false, ref targetZones, false);
                    foreach (int sourceZoneId in sourceZones)
                    {
                        ActorManager.Instance.m_actors.TryGetValue(sourceZoneId, out var sourceZone);
                        foreach (int targetZoneId in targetZones)
                        {
                            ActorManager.Instance.m_actors.TryGetValue(targetZoneId, out var targetZone);
                            var targetType = Actor.__f_m_actorType(targetZone);
                            var sourceType = Actor.__f_m_actorType(sourceZone);
                            if ((UnityEngine.Object)targetType != (UnityEngine.Object)sourceType)
                            {
                                continue;
                            }
                            var link = self.GetOrCreateLink(Actor.__f_m_actorType(sourceZone), Actor.__f_m_id(sourceZone));
                            link.Zones.Add(Actor.__f_m_id(targetZone));
                            link.Transitions.Add(sourceTransitionId);
                            link.Transitions.Add(transition.TargetId);
                        }
                    }
                }
            }
        }

        [Restores("Core.Transitions.TransitionManager", "PrintLinks")]
        public static void PrintLinks(TransitionManager self)
        {
            using (StringBuilderPool.Get(out StringBuilder builder))
            {
                foreach (TransitionManager.TransitionLink link in TransitionManager.__f_m_links(self))
                {
                    builder.Append(string.Format("{0} -> {1}, ", link.ZoneType, string.Join(", ", link.Zones)));
                }
            }
        }
    }
}
