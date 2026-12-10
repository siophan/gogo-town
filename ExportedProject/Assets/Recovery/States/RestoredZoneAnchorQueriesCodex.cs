using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Managers.Common;
using Core.Zones;

namespace GGT.Recovery.States
{
    public static class RestoredZoneAnchorQueriesCodex
    {
        [Restores("Core.Zones.ZoneUtils", "TryGetZoneAnchor")]
        public static bool TryGetZoneAnchor(int zoneId, out int anchorId)
        {
            anchorId = -1;
            if (!ActorManager.Instance.m_actors.TryGetValue(zoneId, out Actor actor))
            {
                return false;
            }
            if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType) || !zoneType.PlayerCanModify)
            {
                return false;
            }
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var components = ZoneAnchorModule.Components;
                if (components == null || ComponentCollection<ZoneAnchorModule.Component>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                components.GetActors(actorIds);
                foreach (int id in actorIds)
                {
                    var current = ZoneAnchorModule.Components;
                    if (current == null || ComponentCollection<ZoneAnchorModule.Component>.__f_s_actorIdToComponent() == null)
                    {
                        throw new NullReferenceException();
                    }
                    if (current.Get(id).AnchoredZone == zoneId)
                    {
                        anchorId = id;
                        return true;
                    }
                }
            }
            return false;
        }

        [Restores("Core.Zones.ZoneUtils", "TryFindZoneForAnchor")]
        public static bool TryFindZoneForAnchor(int anchorId, out int zoneId)
        {
            zoneId = -1;
            if (!ActorManager.Instance.m_actors.TryGetValue(anchorId, out Actor actor))
            {
                return false;
            }
            ActorType actorType = Actor.__f_m_actorType(actor);
            if (ReferenceEquals(actorType, null))
            {
                throw new NullReferenceException();
            }
            if (!actorType.HasModule<ZoneAnchorModule>(out var module))
            {
                return false;
            }
            if (Actor.__f_m_zonesDirty(actor))
            {
                actor.RefreshZones(false);
            }
            foreach (int candidate in Actor.__f_m_zones(actor))
            {
                if (!ActorManager.Instance.m_actors.TryGetValue(candidate, out Actor zoneActor))
                {
                    continue;
                }
                if (!(Actor.__f_m_actorType(zoneActor) is ZonedPropActorType zoneType))
                {
                    continue;
                }
                if ((UnityEngine.Object)zoneType != (UnityEngine.Object)module.ZoneType)
                {
                    continue;
                }
                if (!ZoneUtils.TryGetZoneAnchor(candidate, out _))
                {
                    zoneId = candidate;
                    return true;
                }
            }
            return false;
        }
    }
}
