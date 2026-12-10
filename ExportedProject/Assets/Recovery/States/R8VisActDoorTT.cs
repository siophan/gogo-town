using Core.Actors.Components;
using Core.Debugging;
using Core.Managers.Common;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximityTransformTargets (+TransformTarget): a door whose
    // parts blend between open / closed transforms while an OpenDoorModule actor is near and the door actor is active.
    // Translated from isil-annotated/VisualBindAction_DoorProximityTransformTargets*.txt and objdis of the type.
    public static class R8VisActDoorTT {
        const string TT = "Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximityTransformTargets";

        [Restores(TT, "OnSetBindsInternal")]
        public static void TT_OnSetBindsInternal(VisualBindAction_DoorProximityTransformTargets self, bool a_isFreshlyCreated) {
            self.m_celSearchRadius = Mathf.CeilToInt(self.m_searchProximity);
            self.m_isPostInit = true;
            self.m_searchProximitySq = self.m_searchProximity * self.m_searchProximity;
            R8VisActProx.AddLate(self);
        }

        [Restores(TT, "OnClearBindsInternal")]
        public static void TT_OnClearBindsInternal(VisualBindAction_DoorProximityTransformTargets self) {
            TT_ResetDoor(self); // inlined natively
            R8VisActProx.RemoveLate(self);
        }

        [Restores(TT, "ResetDoor")]
        public static void TT_ResetDoor(VisualBindAction_DoorProximityTransformTargets self) {
            if (!self.m_isPostInit) {
                Log.Error((object)string.Format("{0} ResetDoor - No bind - should never get here!", self.m_actorId), null);
                return;
            }
            self.m_sleep = false;
            self.m_isPostInit = false;
            self.m_closedAmount = 1f;
            self.SetVisualAlpha();
        }

        [Restores(TT, "CanOpen")]
        public static bool TT_CanOpen(VisualBindAction_DoorProximityTransformTargets self) =>
            ActorComponent.Components.TryGet(self.m_actorId, out ActorComponent actorC) && actorC.IsActive;

        [Restores(TT, "OnLateUpdate")]
        public static void TT_OnLateUpdate(VisualBindAction_DoorProximityTransformTargets self) {
            if (!self.m_isPostInit) return;
            self.m_hasProximityCandidate = self.FindIntersections();
            if (!self.m_sleep) self.UpdateDoorPos(false);
        }

        [Restores(TT, "FindIntersections")]
        public static bool TT_FindIntersections(VisualBindAction_DoorProximityTransformTargets self) {
            bool hit = R8VisActProx.FindNearbyDoorUser(self, self.m_actorId, self.m_celSearchRadius, self.m_searchProximitySq,
                VisualBindAction_DoorProximityTransformTargets.s_foundActors);
            if (hit) self.m_sleep = false;
            return hit;
        }

        // m_closedAmount 1 = closed, 0 = open.
        [Restores(TT, "SetVisualAlpha")]
        public static void TT_SetVisualAlpha(VisualBindAction_DoorProximityTransformTargets self) {
            var targets = self.m_transformTargets;
            for (int i = 0; i < targets.Length; i++) {
                var t = targets[i];
                t.m_objToMove.position = Vector3.Lerp(t.m_openTransform.position, t.m_closedTransform.position, self.m_closedAmount);
                t.m_objToMove.localScale = Vector3.Lerp(t.m_openTransform.localScale, t.m_closedTransform.localScale, self.m_closedAmount);
                t.m_objToMove.rotation = Quaternion.Lerp(t.m_openTransform.rotation, t.m_closedTransform.rotation, self.m_closedAmount);
            }
        }

        [Restores(TT, "UpdateDoorPos")]
        public static void TT_UpdateDoorPos(VisualBindAction_DoorProximityTransformTargets self, bool a_immediateUpdate) {
            if (!a_immediateUpdate) {
                bool open = self.m_hasProximityCandidate && self.CanOpen(); // CanOpen inlined natively
                float target = open ? 0f : 1f;
                float prev = self.m_closedAmount;
                float speed = open ? self.m_openSpeed : self.m_closeSpeed;
                float closed = Mathf.MoveTowards(prev, target, speed * TimeManager.Instance.AppTime_LastDelta);
                if (prev > 0.95f && closed <= 0.95f) {
                    var triggers = self.m_visTriggersOnOpen;
                    for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
                } else if (prev <= 0.125f && closed > 0.125f) {
                    var triggers = self.m_visTriggersOnClose;
                    for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
                }
                self.m_closedAmount = closed;
                if (closed >= 0.9999f) self.m_sleep = true;
            }
            self.SetVisualAlpha();
        }

        [Restores(TT, ".ctor")]
        public static void TT_Ctor(VisualBindAction_DoorProximityTransformTargets self) {
            self.m_openSpeed = 4f;
            self.m_closeSpeed = 4f;
            self.m_searchProximity = 0.333f;
        }

        [Restores(TT, ".cctor")]
        public static void TT_Cctor() => VisualBindAction_DoorProximityTransformTargets.s_foundActors = new Core.Actors.Actor[4];

        [Restores(TT + "/TransformTarget", ".ctor")]
        public static void Target_Ctor(VisualBindAction_DoorProximityTransformTargets.TransformTarget self) { }
    }
}
