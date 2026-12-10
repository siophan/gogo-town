using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Level;
using TC = Core.Actors.Modules.TransitionModule.Component;
using PC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredSubwayTransitionFoundationCodex
    {
        [Restores("Core.Level.LevelData/LevelRef", "get_HasTarget")]
        public static bool HasTarget(ref LevelData.LevelRef self)
        {
            return (UnityEngine.Object)self.LevelData != null && self.StaticTarget.IsValid();
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "get_TargetId")]
        public static int TargetId(ref TC self)
        {
            ref var target = ref TC.__f_m_levelRef(ref self);
            if (!target.HasTarget)
            {
                return TC.__f_m_targetId(ref self);
            }
            return ActorManager.Instance.GetActorWithStaticID(target.StaticTarget);
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "get_IsLinked")]
        public static bool IsLinked(ref TC self)
        {
            var manager = ActorManager.Instance;
            int targetId = self.TargetId;
            return manager.HasActor(targetId, true);
        }

        [Restores("Core.Actors.Modules.TransitionModule/Component", "TryGetLevel")]
        public static bool TryGetLevel(ref TC self, out LevelData.Level level)
        {
            var components = PositionModule.Components;
            int targetId = self.TargetId;
            if (components == null || ComponentCollection<PC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            if (components.TryGet(targetId, out var position))
            {
                level = position.Level;
                return true;
            }
            level = default;
            return false;
        }

        [Restores("Core.Grids.GridManager", "HasPendingLevel")]
        public static bool HasPendingLevel(GridManager self, LevelData level)
        {
            foreach (var pair in self.m_newGrids)
            {
                if (pair.Key.LevelIndex == level.LevelIndex)
                {
                    return true;
                }
            }
            return false;
        }

        [Restores("Core.Grids.GridManager", "AddDeferredRebuildPathNetwork")]
        public static void AddDeferredRebuildPathNetwork(GridManager self, LevelData.Level level)
        {
            var pathGrid = self.m_indexToGrid[level.LevelIndex].PathGrid;
            if (pathGrid != null)
            {
                pathGrid.BuiltPathNodes = false;
            }
        }
    }
}
