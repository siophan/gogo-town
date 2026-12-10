using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States {
    // PositionUtils rotation / world-to-local helpers (ISIL PositionUtils.txt; Ghidra for the inlined quaternion maths).
    public static class RestoredBuildUtilsC {
        const string PU = "Core.Actors.PositionUtils";

        // Local rotation, turned by the parent's footprint rotation when the actor has a parent.
        [Restores(PU, "GetRotation")]
        public static Quaternion PU_GetRotation(int a_actorId) {
            RotationModule.Component rotationC = RotationModule.Component.Components.Get(a_actorId);
            Quaternion rotation = rotationC.LocalRotation;
            if (Actor.ActorHasParent(a_actorId)) {
                int parentId = Actor.GetParentActor(a_actorId);
                Quaternion parentRotation = Quaternion.Euler(0f, PositionUtils.GetFootprintRotation(parentId), 0f);
                rotation = parentRotation * rotation;
            }
            return rotation;
        }

        // Root actors use their world rotation; children chain the parent's calculated rotation with their local one.
        [Restores(PU, "CalculateRotation")]
        public static Quaternion PU_CalculateRotation(int a_actorId) {
            RotationModule.Component rotationC = RotationModule.Component.Components.Get(a_actorId);
            int parentId = Actor.GetParentActor(a_actorId);
            if (parentId == a_actorId) return rotationC.WorldRotation;
            Quaternion parentRotation = PositionUtils.CalculateRotation(parentId);
            return parentRotation * rotationC.LocalRotation;
        }

        [Restores(PU, "WorldToLocal")]
        public static Vector3 PU_WorldToLocal(Vector3 a_position, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return a_position;
            Vector3 actorPosition = PositionUtils.GetPosition(a_actorId);
            Quaternion rotation = PositionUtils.GetFootprintRotationAsQuaternion(a_actorId, true);
            Quaternion inverse = Quaternion.Inverse(rotation);
            return Vector3Extensions.RotatePointAroundPivot(a_position - actorPosition, Vector3.zero, inverse);
        }
    }
}
