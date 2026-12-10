using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveZoneAnchorRepairCodex
    {
        [Restores("Core.Serialization.RepairOperations", "HookUpZoneActors")]
        public static void HookUpZoneActors()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var components = ZoneAnchorModule.Components;
                if (components == null || ComponentCollection<ZoneAnchorModule.Component>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                components.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    var current = ZoneAnchorModule.Components;
                    if (current == null || ComponentCollection<ZoneAnchorModule.Component>.__f_s_actorIdToComponent() == null)
                    {
                        throw new NullReferenceException();
                    }
                    if (!current.TryGet(actorId, out ZoneAnchorModule.Component anchor) || anchor.AnchoredZone > 0)
                    {
                        continue;
                    }
                    if (ZoneUtils.TryFindZoneForAnchor(actorId, out int zoneId))
                    {
                        anchor.AnchoredZone = zoneId;
                        anchor.Commit(true);
                    }
                    else
                    {
                        Debug.LogException(new Exception(string.Format("Unable to find zone for anchor:{0}", actorId)));
                    }
                }
            }
        }
    }
}
