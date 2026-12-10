using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Grids;
using Core.Tools.Extensions;
using UnityEngine;
using PC = Core.Actors.Modules.PositionModule.Component;
using LP = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    public static class RestoredActorModuleBoundsCodex
    {
        private const string TypeName = "Core.Actors.Modules.ActorBoundsModule";

        [Restores(TypeName, ".ctor")]
        public static void Construct(ActorBoundsModule self)
        {
            self.Name = "Actor Bounds";
        }

        private static Bounds Transform(ActorBoundsModule module, ref PC position, Quaternion rotation)
        {
            Vector3 center = Vector3Extensions.RotatePointAroundPivot(
                module.Bounds.center, new Vector3(0.5f, 0f, 0.5f), rotation);
            center += position.GridWorldPosition;
            center = GridManager.Instance.GridToUnityWorldSpace(
                LP.__f_m_level(ref PC.__f_m_levelPosition(ref position)), center);
            return BoundsExtensions.RotateBounds(new Bounds(center, module.Bounds.size), rotation);
        }

        [Restores(TypeName, "GetBoundsWithName")]
        public static bool GetBoundsWithName(int actorId, string name, out Bounds bounds)
        {
            bounds = default;
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
            {
                return false;
            }
            using (ThreadSafeListPool<ActorBoundsModule>.Get(out List<ActorBoundsModule> modules))
            {
                if (!actor.ActorType.TryGetModules(ref modules))
                {
                    return false;
                }
                var position = PositionModule.Components.Get(actorId);
                Quaternion rotation = Quaternion.Euler(0f, PositionUtils.GetFootprintRotation(actorId), 0f);
                foreach (var module in modules)
                {
                    if (module.Name == name)
                    {
                        bounds = Transform(module, ref position, rotation);
                    }
                }
                return true;
            }
        }

        [Restores(TypeName, "TryGetUnityWorldBounds")]
        public static bool TryGetUnityWorldBounds(int actorId, ref List<ActorBoundsModule.RuntimeBounds> output)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
            {
                return false;
            }
            using (ThreadSafeListPool<ActorBoundsModule>.Get(out List<ActorBoundsModule> modules))
            {
                if (!actor.ActorType.TryGetModules(ref modules))
                {
                    return false;
                }
                var position = PositionModule.Components.Get(actorId);
                Quaternion rotation = Quaternion.Euler(0f, PositionUtils.GetFootprintRotation(actorId), 0f);
                foreach (var module in modules)
                {
                    var entry = new ActorBoundsModule.RuntimeBounds();
                    entry.Name = module.Name;
                    entry.Bounds = Transform(module, ref position, rotation);
                    output.Add(entry);
                }
                return true;
            }
        }

        [Restores(TypeName, "TryGetFirstBounds")]
        public static bool TryGetFirstBounds(int actorId, out Bounds bounds)
        {
            bounds = default;
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
            {
                return false;
            }
            if (DockModule.Components.TryGet(actorId, out var dock))
            {
                bounds = dock.GetRaycastBoundsInUnitySpace();
                return true;
            }
            if (actor.ActorType.HasModule(out DockableModule dockable))
            {
                bounds = DockHelper.GetRaycastBoundsInUnitySpace(actorId);
                return true;
            }
            using (ThreadSafeListPool<ActorBoundsModule>.Get(out List<ActorBoundsModule> modules))
            {
                if (!actor.ActorType.TryGetModules(ref modules))
                {
                    return false;
                }
                var position = PositionModule.Components.Get(actorId);
                Quaternion rotation = PositionUtils.GetFootprintRotationAsQuaternion(actorId, false);
                foreach (var module in modules)
                {
                    bounds = Transform(module, ref position, rotation);
                    return true;
                }
                return false;
            }
        }
    }
}
