using System.Collections.Generic;
using Core.Managers.Common;
using Core.Transitions;
using Core.Transitions.Subways;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredRuntimeZoneModulesCodex
    {
        [Restores("Core.Managers.Common.RuntimeDataManager", "AddModulesInternal")]
        public static void AddModulesInternal(RuntimeDataManager self)
        {
            self.AddModule(new TransitionManager());
            self.AddModule(new SubwayManager());
            self.AddModule(new ZoneCacheManager());
        }

        [Restores("Core.Zones.ZoneCacheManager", ".ctor")]
        public static void ZoneCacheConstructor(ZoneCacheManager self)
        {
            ZoneCacheManager.__f_m_zoneBoundsCache(self) = new Dictionary<int, RectInt>();
            ZoneCacheManager.__f_m_dirtyZones(self) = new HashSet<int>();
        }
    }
}
