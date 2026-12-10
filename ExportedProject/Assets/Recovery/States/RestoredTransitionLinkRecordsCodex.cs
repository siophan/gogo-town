using System.Collections.Generic;
using Core.Actors;
using Core.Transitions;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionLinkRecordsCodex
    {
        [Restores("Core.Transitions.TransitionManager/TransitionLink", ".ctor")]
        public static void LinkConstructor(TransitionManager.TransitionLink self)
        {
            self.Transitions = new HashSet<int>();
            self.Zones = new HashSet<int>();
        }

        [Restores("Core.Transitions.TransitionManager", "GetOrCreateLink")]
        public static TransitionManager.TransitionLink GetOrCreateLink(TransitionManager self, ActorType actorType, int sourceId)
        {
            foreach (TransitionManager.TransitionLink link in TransitionManager.__f_m_links(self))
            {
                if ((UnityEngine.Object)link.ZoneType == (UnityEngine.Object)actorType && link.Zones.Contains(sourceId))
                {
                    return link;
                }
            }
            var created = new TransitionManager.TransitionLink();
            created.ZoneType = actorType;
            created.Zones.Add(sourceId);
            TransitionManager.__f_m_links(self).Add(created);
            return created;
        }

        [Restores("Core.Transitions.TransitionManager", "IsTransition")]
        public static bool IsTransition(TransitionManager self, int actorId)
        {
            foreach (TransitionManager.TransitionLink link in TransitionManager.__f_m_links(self))
            {
                if (link.Transitions.Contains(actorId))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
