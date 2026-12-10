using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Transitions.Subways;
using TC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredSubwayTransitionLinkCodex
    {
        [Restores("Core.Transitions.Subways.SubwayLineDef", "TryGetNextAvailableExit")]
        public static bool TryGetNextAvailableExit(SubwayLineDef self, int idToIgnore, out int id)
        {
            id = -1;
            foreach (var exit in self.Exits)
            {
                int candidate = ActorManager.Instance.GetActorWithStaticID(exit.StaticTarget);
                if (candidate <= 0 || candidate == idToIgnore)
                {
                    continue;
                }
                var components = TransitionModule.Components;
                if (components == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                if (components.TryGet(candidate, out var transition) && !transition.IsLinked)
                {
                    id = candidate;
                    return true;
                }
            }
            return false;
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "LinkToTarget")]
        public static void LinkToTarget(ref TC self, int targetId, bool linkPartner)
        {
            if (TC.__f_m_levelRef(ref self).HasTarget || self.IsLinked)
            {
                throw new Exception(string.Format(
                    "Unable to re-link transition {0} to {1}, already linked to {2} -> {3}",
                    self.ActorId, targetId, TC.__f_m_levelRef(ref self), self.TargetId));
            }
            var components = TransitionModule.Components;
            if (components == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            if (!components.TryGet(targetId, out var partner))
            {
                throw new Exception(string.Format(
                    "Unable to link transition {0} to {1}, target does not have transition module",
                    self.ActorId, targetId));
            }
            if (partner.IsLinked)
            {
                throw new Exception(string.Format(
                    "Unable to link transition {0} to {1}, already linked to {2}",
                    self.ActorId, targetId, partner.TargetId));
            }
            // The original native method always links both ends; linkPartner is unused.
            TC.__f_m_targetId(ref self) = targetId;
            TC.__f_m_targetId(ref partner) = self.ActorId;
            partner.Commit(true);
            self.TryGetLevel(out var level);
            GridManager.Instance.AddDeferredRebuildPathNetwork(level);
            partner.TryGetLevel(out var partnerLevel);
            GridManager.Instance.AddDeferredRebuildPathNetwork(partnerLevel);
        }
    }
}
