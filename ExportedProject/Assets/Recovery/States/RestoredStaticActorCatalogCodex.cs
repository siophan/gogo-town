using System.Collections.Generic;
using Core.Actors;
using Core.Assets;
using Core.Grids;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredStaticActorCatalogCodex
    {
        [Restores("Core.Actors.ActorManager", "GetActorWithStaticUID")]
        public static bool FindStaticActor(ActorManager manager, UID uid, out Actor actor)
        {
            if (uid.IsValid())
            {
                foreach (var candidate in manager.m_actors.Values)
                {
                    if (candidate.StaticUID == uid)
                    {
                        actor = candidate;
                        return true;
                    }
                }
            }
            actor = null;
            return false;
        }

        [Restores("Core.Actors.ActorManager", "ClearDeletedStaticActors")]
        public static void RemoveDeleted(ActorManager manager)
        {
            using (ThreadSafeHashSetPool<UID>.Get(out HashSet<UID> authored))
            {
                foreach (var grid in GridManager.Instance.m_grids.Values)
                {
                    var data = AssetManager.Instance.GetLevelSOByLevelIndex(grid.Level.LevelIndex, null);
                    if (!data) continue;
                    foreach (var actor in data.m_actorData) authored.Add(actor.InstanceUID);
                    foreach (var zone in data.m_zoneData) authored.Add(zone.InstanceUID);
                }
                using (ThreadSafeListPool<Actor>.Get(out List<Actor> actors))
                {
                    actors.AddRange(ActorManager.Instance.m_actors.Values);
                    foreach (var actor in actors)
                    {
                        if (actor.StaticUID.IsValid() && !authored.Contains(actor.StaticUID))
                            manager.DestroyActor(actor.Id, false);
                    }
                }
            }
        }
    }
}
