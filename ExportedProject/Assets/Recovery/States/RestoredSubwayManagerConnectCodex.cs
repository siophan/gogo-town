using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Transitions.Subways;
using TC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredSubwayManagerConnectCodex
    {
        [Restores("Core.Transitions.Subways.SubwayManager", "OnGamePreStart")]
        public static void OnGamePreStart(SubwayManager self, bool isNewGame)
        {
            self.TryConnectSubways();
        }

        [Restores("Core.Transitions.Subways.SubwayManager", "InitSubways")]
        public static void InitSubways()
        {
            if (RuntimeDataManager.Instance.TryGetModule<SubwayManager>(out var manager))
            {
                manager.TryConnectSubways();
            }
        }

        [Restores("Core.Transitions.Subways.SubwayManager", "TryConnectSubways")]
        public static void TryConnectSubways(SubwayManager self)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var components = TransitionModule.Components;
                if (components == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                components.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
                    {
                        continue;
                    }
                    if (!(Actor.__f_m_actorType(actor) is PropActorType type) ||
                        !type.HasModule<SubwayModule>(out var module) ||
                        (UnityEngine.Object)module.LineDef == null)
                    {
                        continue;
                    }
                    self.TryConnectSubway(actorId);
                }
            }
        }

        [Restores("Core.Transitions.Subways.SubwayManager", "TryConnectSubway")]
        public static bool TryConnectSubway(SubwayManager self, int actorId)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
            {
                return false;
            }
            if (!(Actor.__f_m_actorType(actor) is PropActorType type) ||
                !type.HasModule<SubwayModule>(out var module) ||
                (UnityEngine.Object)module.LineDef == null)
            {
                return false;
            }
            var definition = module.LineDef;
            var components = TransitionModule.Components;
            if (components == null || ComponentCollection<TC>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            if (!components.TryGet(actorId, out var transition) || transition.IsLinked)
            {
                return false;
            }
            if (!self.TryConnectSubway(ref transition, definition))
            {
                return false;
            }
            transition.Commit(true);
            return true;
        }

        [Restores("Core.Transitions.Subways.SubwayManager", "TryConnectSubway")]
        public static bool TryConnectSubway(SubwayManager self, ref TC transition, SubwayLineDef definition)
        {
            var grids = GridManager.Instance;
            if (ReferenceEquals(definition, null))
            {
                throw new NullReferenceException();
            }
            if (grids.HasPendingLevel(definition.Level))
            {
                return false;
            }
            if (!GridManager.Instance.TryGetFirstLevelGrid(definition.Level, out _))
            {
                var state = RuntimeManager.Instance.RuntimeState;
                var created = GridManager.Instance.CreateGrid(definition.Level, -1, false, (int)state == 2);
                if ((int)state == 2)
                {
                    ActorManager.Instance.CreateLevel(created.Item1, definition.Level);
                    var createdGrid = GridManager.Instance.m_indexToGrid[created.Item1.LevelIndex];
                    if (createdGrid == null)
                    {
                        throw new Exception(string.Format("Error after trying to create grid {0}", definition.Level));
                    }
                }
                else
                {
                    GridManager.Instance.m_newGrids.Add(created.Item1, created.Item2);
                    return false;
                }
            }
            if (!definition.TryGetNextAvailableExit(transition.ActorId, out int targetId))
            {
                return false;
            }
            transition.LinkToTarget(targetId, true);
            return true;
        }
    }
}
