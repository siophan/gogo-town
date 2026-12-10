using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using UnityEngine;
using Position = Core.Actors.Modules.PositionModule.Component;
using Rotation = Core.Actors.Modules.RotationModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    public static class RestoredSaveHeldItemRepairCodex
    {
        [Restores("Core.Actors.Actor", "DetachChild")]
        public static void DetachActor(int childId, bool maintainRotation, bool maintainLocalRotation)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(childId, out Actor child))
            {
                throw new Exception(string.Format("Unable to find actor with id {0}", childId));
            }
            if (Actor.__f_m_parentId(child) <= 0)
            {
                return;
            }
            if (!ActorManager.Instance.m_actors.TryGetValue(Actor.__f_m_parentId(child), out Actor parent))
            {
                throw new Exception(string.Format("Unable to find actor with id {0}", Actor.__f_m_parentId(child)));
            }

            Actor.__f_m_children(parent).Remove(childId);
            Actor.__f_m_parentId(child) = 0;
            RequireStore(Rotation.Components);
            if (maintainRotation)
            {
                if (ComponentCollection<Rotation>.__f_s_actorIdToComponent().TryGetValue(childId, out Rotation rotation))
                {
                    Rotation.SetRotation(childId, rotation.Rotation);
                }
            }
            else
            {
                Rotation.SetRotation(childId, Quaternion.identity);
            }
            if (!maintainLocalRotation)
            {
                RequireStore(Rotation.Components);
                Rotation.SetLocalRotation(childId, Quaternion.identity);
            }

            RequireStore(PositionModule.Components);
            if (ComponentCollection<Position>.__f_s_actorIdToComponent().TryGetValue(childId, out Position position))
            {
                position.DetachChild();
                position.Commit(true);
            }
            ActorManager.Instance.TriggerOnParentChanged(child, Actor.__f_m_id(parent), 0);
        }

        [Restores("Core.Actors.Modules.PositionModule/Component", "DetachChild")]
        public static void DetachPosition(ref Position self)
        {
            ref LevelPosition position = ref Position.__f_m_levelPosition(ref self);
            Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref position) == 0
                ? position.RawWorldPosition
                : position.RotatedWorldPosition;
            LevelPosition.__f_m_position(ref position) = world;
            LevelPosition.__f_m_localOffsets(ref position) = Vector3.zero;
            position.RawWorldPosition = LevelPosition.__f_m_position(ref position) + LevelPosition.__f_m_localOffsets(ref position);
            position.RotatedWorldPosition = position.GetRotatedWorldPosition();
        }

        [Restores("Core.Serialization.RepairOperations", "RepairHeldItems")]
        public static void RepairHeldItems()
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(1, out Actor player))
            {
                return;
            }
            var holds = HoldModule.Components;
            RequireStore(holds);
            if (!holds.TryGetInChildren(1, out HoldModule.Component hold, out int holderId))
            {
                return;
            }
            if (!ActorManager.Instance.m_actors.TryGetValue(holderId, out Actor holder))
            {
                return;
            }

            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> detach))
            {
                foreach (int childId in Actor.__f_m_children(holder))
                {
                    if (ActorManager.Instance.m_actors.TryGetValue(childId, out Actor child)
                        && Actor.__f_m_actorType(child) is ItemActorType
                        && childId != hold.HeldActorId)
                    {
                        detach.Add(childId);
                    }
                }
                foreach (int childId in detach)
                {
                    Actor.DetachChild(childId, false, false);
                }
            }
        }

        private static void RequireStore<T>(ComponentCollection<T> collection) where T : struct, IActorComponent
        {
            if (collection == null || ComponentCollection<T>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
        }
    }
}
