using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Level;
using Core.Managers.Common;
using UnityEngine;
using Position = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    public static class RestoredLoadedActorFinalizationCodex
    {
        [Restores("Core.Actors.Modules.PositionModule/Component", "SetInitialPosition")]
        public static void SetInitialPosition(int id, LevelPosition incoming, bool updateGrid, bool sampleY, bool force)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(id, out var actor) || !Position.Components.TryGet(id, out var value))
                return;
            var origin = incoming.Position;
            if (sampleY)
                origin.y = Position.SampleY(id, incoming.Level, incoming.WorldPosition);
            ref var stored = ref Position.__f_m_levelPosition(ref value);
            stored.Set(origin, incoming.LocalOffsets, incoming.Level);
            Position.Components.Commit(value, true);
            if (updateGrid && FootprintModule.Component.Components.TryGet(id, out var footprint))
                GridManager.Instance.MoveActor(actor.ActorType, incoming.Level, incoming.Level, id, ref value, ref footprint, force);
            foreach (var child in actor.Children)
                Position.SetInitialPosition(child, stored, updateGrid, false, force);
        }

        [Restores("Core.Actors.ActorManager", "CreateChildActorWithPosition")]
        public static Actor CreateChild(ActorManager manager, ActorType type, Vector3 origin, Vector3 offsets, LevelData.Level level,
            int parent, Action<Actor> initialize, string name, int id, bool sampleY, bool deferEvent, bool ghost)
        {
            if (string.IsNullOrEmpty(name)) name = type.m_threadSafeName;
            if (id == -1) id = manager.GetNextFreeId();
            var position = new LevelPosition(origin, offsets, level);
            int heading = FootprintModule.IsActorFootprintRotatable(-1, type)
                ? FootprintModule.Component.Components.Get(parent).LocalRotation : 0;
            type.BeforeCreateInternal(position, false, heading);
            var child = new Actor(name, id);
            manager.AddActor(child);
            manager.RegisterActorType(type, child);
            child.Init(type, parent, initialize);
            Position.SetInitialPosition(child.Id, position, false, sampleY, false);
            if (parent > 0)
                RotationModule.Component.SetRotation(child.Id, RotationModule.Component.Components.Get(parent).WorldRotation);
            if (heading != 0 && FootprintModule.IsActorFootprintRotatable(child.Id, type))
                ActorUtils.SetRotationForChild(child.Id, heading);
            child.OnCreated(!ghost, true);
            child.ActorType.InitChildren(child, false, false, 0);
            if (!ghost && !deferEvent) manager.OnActorCreated?.Invoke(child);
            return child;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "FinalizeActor")]
        public static void FinalizeActor(RuntimeManager runtime, Actor actor)
        {
            foreach (var module in actor.ActorType.m_modules)
            {
                if (!module.CreateActor)
                    module.OnPostLoadInternal(actor);
                else if (ActorManager.Instance.FindChildWithName(actor.Id, module.Id, false, out var child))
                    module.OnPostLoadInternal(child);
                else
                {
                    var component = Position.Components.Get(actor.Id);
                    var position = Position.__f_m_levelPosition(ref component);
                    ActorManager.Instance.CreateChildActorWithPosition(module.ModuleActorType, position.WorldPosition,
                        module.LocalOffset, position.Level, actor.Id, module.Init, module.Id, -1, false, false, false);
                }
            }
        }

        [Restores("Core.Managers.Common.RuntimeManager", "FinaliseActorModules")]
        public static void FinalizeAll(RuntimeManager runtime)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> ids))
            {
                ids.AddRange(ActorManager.Instance.m_actors.Keys);
                foreach (var id in ids)
                    runtime.FinalizeActor(ActorManager.Instance.m_actors[id]);
                FluxModule.Component.Components.ClearComponents();
            }
        }
    }
}
