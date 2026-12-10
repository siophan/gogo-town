using System.Collections.Generic;
using Core.Actors;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.Managers.Common;
using Core.Transitions.Subways;
using Position = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPostLoadCodex
    {
        [Restores("Core.Level.WorldData", "LoadLevels_Post")]
        public static void LoadLevelsPost(WorldData world)
        {
            var visited = new Dictionary<int, LevelData>();
            WorldData.BuildLevelData(GameModeData.ExpectedPrimaryLevel, ref visited);
            var remaining = new Dictionary<int, LevelData>(visited);
            foreach (var pair in GridManager.Instance.m_grids)
                pair.Value.UpdateTerrainOverride();

            foreach (var pair in GridManager.Instance.m_grids)
            {
                remaining.Remove(pair.Key.LevelIndex);
                if (GridManager.Instance.TryGetLevelData(pair.Key, out var data))
                    ActorManager.Instance.LoadLevel_Post(data, pair.Key, pair.Value);
                else
                    Log.Error(string.Format("Unable to find level with LevelIndex: {0}", pair.Key.LevelIndex), null);
            }

            if (RuntimeDataManager.Instance.TryGetModule<SubwayManager>(out var subways))
                subways.TryConnectSubways();
            world.InitNewLevels();
            foreach (var level in GridManager.Instance.m_grids.Keys)
                if (GridManager.Instance.TryGetLevelData(level, out var data))
                    ActorManager.Instance.CreateLevel_OnLoad(level, data);

            ActorManager.Instance.ClearDeletedStaticActors();
            foreach (var actor in ActorManager.Instance.m_actors.Values)
            {
                if (Position.Components.TryGet(actor.Id, out var position))
                    actor.ActorType.OnLoadedInternal(actor.Id, Position.__f_m_levelPosition(ref position));
                actor.TryAddToGrid(actor);
            }
        }
    }
}
