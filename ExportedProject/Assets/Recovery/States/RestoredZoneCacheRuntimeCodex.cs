using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Events;
using Core.Grids;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredZoneCacheRuntimeCodex
    {
        [Restores("Core.Zones.ZoneCacheManager", "OnGameStart")]
        public static void OnGameStart(ZoneCacheManager self, bool isNewGame)
        {
            GlobalEvents.OnZoneCellModified.AddListener(self.EVENT_OnZoneModified);
        }

        [Restores("Core.Zones.ZoneCacheManager", "OnGameExitInternal")]
        public static void OnGameExit(ZoneCacheManager self)
        {
            ZoneCacheManager.__f_m_zoneBoundsCache(self).Clear();
            ZoneCacheManager.__f_m_dirtyZones(self).Clear();
            GlobalEvents.OnZoneCellModified.RemoveListener(self.EVENT_OnZoneModified);
        }

        [Restores("Core.Zones.ZoneCacheManager", "EVENT_OnZoneModified")]
        public static void OnZoneModified(ZoneCacheManager self, int zoneId, GridManager.Grid grid, int cellIndex, bool isAdd)
        {
            ZoneCacheManager.__f_m_dirtyZones(self).Add(zoneId);
        }

        [Restores("Core.Zones.ZoneCacheManager", "GetBounds")]
        public static RectInt GetBounds(ZoneCacheManager self, int zoneId)
        {
            if (ZoneCacheManager.__f_m_zoneBoundsCache(self).TryGetValue(zoneId, out RectInt bounds)
                && !ZoneCacheManager.__f_m_dirtyZones(self).Contains(zoneId))
            {
                return bounds;
            }
            bounds = self.RegenerateZone(zoneId);
            ZoneCacheManager.__f_m_zoneBoundsCache(self)[zoneId] = bounds;
            ZoneCacheManager.__f_m_dirtyZones(self).Remove(zoneId);
            return bounds;
        }

        [Restores("Core.Zones.ZoneCacheManager", "RegenerateZone")]
        public static RectInt RegenerateZone(ZoneCacheManager self, int zoneId)
        {
            var components = FootprintModule.Components;
            if (components == null || ComponentCollection<FootprintModule.Component>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            FootprintModule.Component footprint = components.Get(zoneId);
            return FootprintModule.GetBounds(footprint.Footprint, false);
        }
    }
}
