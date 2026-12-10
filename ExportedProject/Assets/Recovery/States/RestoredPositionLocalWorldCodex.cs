using Core.Actors;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPositionLocalWorldCodex
    {
        [Restores("Core.Actors.PositionUtils", "LocalToWorld")]
        public static Vector3 LocalToWorld(Vector3 position, int actorId)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor))
            {
                return position;
            }
            Quaternion rotation = PositionUtils.GetFootprintRotationAsQuaternion(actorId, true);
            Vector3 rotated = Vector3Extensions.RotatePointAroundPivot(position, Vector3.zero, rotation);
            return rotated + PositionUtils.GetPosition(actorId);
        }
    }
}
