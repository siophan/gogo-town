using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Debugging;
using Position = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredActorAddChildCodex
    {
        [Restores("Core.Actors.Actor", "AddChild")]
        public static void AddChild(int parentId, int childId, bool updateGrid, bool maintainRotation, bool maintainPosition)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(parentId, out var parent))
                throw new Exception(string.Format("Unable to find actor with id {0}", parentId));
            if (!ActorManager.Instance.m_actors.TryGetValue(childId, out var child))
                throw new Exception(string.Format("Unable to find actor with id {0}", childId));
            if (parent == child) return;

            int oldParent = 0;
            if (child.ParentId > 0)
            {
                oldParent = child.ParentId;
                Actor.DetachChild(childId, false, false);
            }
            if (parent.Children.Contains(childId))
                Log.Error(string.Format("{0} already has {1}", parent, childId), null, null);
            parent.Children.Add(childId);
            Actor.__f_m_parentId(child) = parentId;

            if (!maintainPosition)
            {
                var component = Position.Components.Get(parentId);
                var position = Position.__f_m_levelPosition(ref component);
                Position.SetPosition(childId, new Position.LevelPosition(position.WorldPosition, position.Level), updateGrid, false, false);
            }
            if (!maintainRotation)
                RotationModule.Component.SetRotation(childId, RotationModule.Component.Components.Get(parentId).WorldRotation);
            ActorManager.Instance.TriggerOnParentChanged(child, oldParent, parentId);
        }
    }
}
