using System.Collections.Generic;
using Core.GLVisuals;
using Core.Managers;
using Core.Managers.Common;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area visB, part A:
    //  - Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximity: the two motion methods left over from round 8
    //    (UpdateDoorPos_Swing from the Ghidra pseudocode, UpdateDoorPos_Scale from objdis).
    //  - Core.GLVisuals.GLVisualElement (objdis of the whole type). Enabled / Parent / Scale / Position are auto-properties
    //    and stay as they are.
    public static class P4VisBA {
        const string DP = "Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximity";
        const string VE = "Core.GLVisuals.GLVisualElement";

        // ======================= VisualBindAction_DoorProximity =======================

        // Swing door: yaw the door (X axis along the leaf) away from m_lookatTarget, limited to +-m_moveRange degrees.
        [Restores(DP, "UpdateDoorPos_Swing")]
        public static void DP_UpdateDoorPos_Swing(VisualBindAction_DoorProximity self, bool a_immediateUpdate) {
            Vector3 end = self.m_parentRef.TransformVector(self.m_cachedEndPosParentSpace);
            Vector3 closedDir = new Vector3(-end.x, 0f, -end.z);
            if (closedDir.sqrMagnitude < 1E-08f) return;
            closedDir = closedDir.normalized;

            Vector3 toTarget = new Vector3(self.m_cachedTestPos.x - self.m_lookatTarget.x, 0f, self.m_cachedTestPos.z - self.m_lookatTarget.z);
            if (toTarget.sqrMagnitude < 1E-08f) toTarget = closedDir;
            toTarget = toTarget.normalized;

            float angle = Mathf.Atan2(toTarget.x * closedDir.z - toTarget.z * closedDir.x, Vector3.Dot(toTarget, closedDir)) * 57.29578f;
            if (self.m_hasIntersectionTarget) angle = Mathf.Clamp(angle, -self.m_moveRange, self.m_moveRange);

            Quaternion closedRot = Quaternion.LookRotation(closedDir, Vector3.up) * VisualBindAction_DoorProximity.s_orientToXForward;
            angle = Mathf.Clamp(angle, -self.m_moveRange, self.m_moveRange);
            Quaternion target = Quaternion.AngleAxis(angle, Vector3.up) * closedRot;

            if (!a_immediateUpdate) {
                Quaternion current = self.transform.rotation;
                TimeManager time = SingletonManager<TimeManager>.Instance;
                float speed = self.m_hasIntersectionTarget ? self.m_pushSpeed : self.m_closeSpeed;
                target = Quaternion.Slerp(current, target, 1f - Mathf.Exp(speed * -time.AppTime_LastDelta));
            }
            self.transform.rotation = target;

            float closed = Quaternion.Dot(self.m_cachedStartRotation, self.transform.localRotation);
            if (self.m_closedAmount > 0.995f && closed <= 0.995f) {
                VisTrigger[] triggers = self.m_visTriggersOnOpen;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            } else if (self.m_closedAmount <= 0.995f && closed > 0.995f) {
                VisTrigger[] triggers = self.m_visTriggersOnClose;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            }
            self.m_closedAmount = closed;
            if (closed >= 0.9999f) self.m_sleep = true;
        }

        // Curtain door: squash the local X scale down to GetScaleRange() while something pushes against the closed direction.
        [Restores(DP, "UpdateDoorPos_Scale")]
        public static void DP_UpdateDoorPos_Scale(VisualBindAction_DoorProximity self, bool a_immediateUpdate) {
            Vector3 toTarget = self.m_cachedTestPos - self.m_lookatTarget;
            Vector3 closedDir = self.m_parentRef.TransformVector(self.m_cachedEndPosParentSpace).normalized;
            float t = -Vector3.Dot(toTarget.normalized, closedDir) > 0.925f ? 1f : 0f;

            Vector3 scale = Vector3.one;
            t = Mathf.Clamp01(t);
            t = Mathf.Clamp(t, self.m_moveRange * 0.01f, 1f); // GetScaleRange inlined
            scale.x *= t;
            Vector3 target = Vector3.Scale(self.m_cachedStartScale, scale);

            Transform tr = self.transform;
            if (a_immediateUpdate) {
                tr.localScale = target;
                return;
            }

            Vector3 current = tr.localScale;
            TimeManager time = SingletonManager<TimeManager>.Instance;
            float speed = self.m_hasIntersectionTarget ? self.m_pushSpeed : self.m_closeSpeed;
            Vector3 next = Vector3.Lerp(current, target, 1f - Mathf.Exp(-time.AppTime_LastDelta * speed));
            self.transform.localScale = next;

            float closed = Mathf.Clamp01(Mathf.InverseLerp(self.m_moveRange * 0.01f, 1f, next.x / self.m_cachedStartScale.x));
            if (self.m_closedAmount > 0.95f && closed <= 0.95f) {
                VisTrigger[] triggers = self.m_visTriggersOnOpen;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            } else if (self.m_closedAmount <= 0.125f && closed > 0.125f) {
                VisTrigger[] triggers = self.m_visTriggersOnClose;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            }
            self.m_closedAmount = closed;
            if (closed >= 0.9999f) self.m_sleep = true;
        }

        // ======================= GLVisualElement =======================

        [Restores(VE, ".ctor")]
        public static void VE_Ctor(GLVisualElement self) {
            GLVisualElement.__f_m_children(self) = new List<GLVisualElement>();
            GLVisualElement.__bf_Enabled(self) = true;
            GLVisualElement.__bf_Scale(self) = 1f;
            GLVisualElement.__bf_Position(self) = Vector2.zero;
        }

        // Scale * Parent?.ScreenScale ?? 1f (a root element reports 1 whatever its own Scale is).
        [Restores(VE, "get_ScreenScale")]
        public static float VE_get_ScreenScale(GLVisualElement self) {
            float scale = self.Scale;
            GLVisualElement parent = GLVisualElement.__bf_Parent(self);
            float? parentScale = parent != null ? parent.ScreenScale : (float?)null;
            float? result = scale * parentScale;
            return result ?? 1f;
        }

        [Restores(VE, "get_ScreenPosition")]
        public static Vector2 VE_get_ScreenPosition(GLVisualElement self) {
            Vector2 position = self.Position;
            float screenScale = self.ScreenScale;
            GLVisualElement parent = GLVisualElement.__bf_Parent(self);
            Vector2 parentPosition = parent != null ? parent.ScreenPosition : Vector2.zero;
            return position * screenScale + parentPosition;
        }

        [Restores(VE, "SetSaveId")]
        public static void VE_SetSaveId(GLVisualElement self, string a_value) {
            GLVisualElement.__f_m_saveId(self) = a_value;
            self.OnSaveIdSet();
        }

        [Restores(VE, "OnSaveIdSet")]
        public static void VE_OnSaveIdSet(GLVisualElement self) { }

        [Restores(VE, "AddChild")]
        public static void VE_AddChild(GLVisualElement self, GLVisualElement a_element) {
            GLVisualElement oldParent = GLVisualElement.__bf_Parent(a_element);
            if (oldParent != null) {
                // oldParent.RemoveChild(a_element) inlined natively
                GLVisualElement.__bf_Parent(a_element) = null;
                GLVisualElement.__f_m_children(oldParent).Remove(a_element);
            }
            GLVisualElement.__f_m_children(self).Add(a_element);
            GLVisualElement.__bf_Parent(a_element) = self;
        }

        [Restores(VE, "RemoveChild")]
        public static void VE_RemoveChild(GLVisualElement self, GLVisualElement a_element) {
            GLVisualElement.__bf_Parent(a_element) = null;
            GLVisualElement.__f_m_children(self).Remove(a_element);
        }

        [Restores(VE, "RemoveAllChildren")]
        public static void VE_RemoveAllChildren(GLVisualElement self) {
            GLVisualElement.__f_m_children(self).Clear();
        }

        [Restores(VE, "Redraw")]
        public static void VE_Redraw(GLVisualElement self) {
            if (self.OnCheckDraw != null && !self.OnCheckDraw()) return;
            if (self.OnRedraw != null) self.OnRedraw(self);
            foreach (GLVisualElement child in GLVisualElement.__f_m_children(self)) child.Redraw();
        }

        [Restores(VE, "GUIRedraw")]
        public static void VE_GUIRedraw(GLVisualElement self, Rect a_guiWindowRect) {
            foreach (GLVisualElement child in GLVisualElement.__f_m_children(self)) child.GUIRedraw(a_guiWindowRect);
        }

        [Restores(VE, "OnInput")]
        public static void VE_OnInput(GLVisualElement self, Event a_event, Vector2 a_offset) {
            if (!GLVisualElement.__bf_Enabled(self)) return;
            foreach (GLVisualElement child in GLVisualElement.__f_m_children(self)) child.OnInput(a_event, a_offset);
        }

        [Restores(VE, "ScreenToLocalPosition")]
        public static Vector2 VE_ScreenToLocalPosition(GLVisualElement self, Vector2 a_screenPosition, Vector2 a_offset) {
            Vector2 screenPosition = self.ScreenPosition;
            return a_screenPosition - a_offset - screenPosition;
        }
    }
}
