using System.Collections.Generic;
using Core.Transitions;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionLinkedZoneQueryCodex
    {
        [Restores("Core.Transitions.TransitionManager", ".ctor")]
        public static void Constructor(TransitionManager self)
        {
            TransitionManager.__f_m_links(self) = new List<TransitionManager.TransitionLink>();
        }

        [Restores("Core.Transitions.TransitionManager", "AddLinkedZones")]
        public static void AddLinkedZones(TransitionManager self, int zoneId, ref HashSet<int> zones)
        {
            foreach (TransitionManager.TransitionLink link in TransitionManager.__f_m_links(self))
            {
                if (!link.Zones.Contains(zoneId))
                {
                    continue;
                }
                foreach (int linkedZone in link.Zones)
                {
                    zones.Add(linkedZone);
                }
            }
        }
    }
}
