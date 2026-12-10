using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Level;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSavedLevelActorChangesCodex
    {
        [Restores("Core.Actors.ActorManager", "CalculateTouchedActors")]
        public static void CalculateTouched(ActorManager manager)
        {
            foreach (var pair in GridManager.Instance.m_grids)
            {
                if (!GridManager.Instance.TryGetLevelData(pair.Value.Level, out var level)) continue;
                foreach (var source in level.m_actorData)
                {
                    if (manager.m_deletedSourceActors.Contains(source.InstanceUID) ||
                        manager.m_touchedSourceActors.Contains(source.InstanceUID)) continue;
                    int id = manager.GetActorWithStaticID(source.InstanceUID);
                    if (id <= 0) continue;
                    var world = PositionModule.Component.Components.Get(id).GridWorldPosition;
                    var cell = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z));
                    if (cell != source.Position) manager.m_touchedSourceActors.Add(source.InstanceUID);
                }
            }
        }

        [Restores("Core.Actors.ActorManager", "CreateLevel_OnLoad")]
        public static void ApplyLevelData(ActorManager manager, LevelData.Level level, LevelData data)
        {
            foreach (var group in data.m_levelInitData)
            {
                int id = manager.GetActorWithStaticID(group.Target.StaticTarget);
                if (id > 0)
                {
                    foreach (var entry in group.Data) entry.ApplyOnLoad(id);
                }
                else
                {
                    foreach (var entry in group.Data) entry.LoadingMissing();
                }
            }
        }
    }
}
