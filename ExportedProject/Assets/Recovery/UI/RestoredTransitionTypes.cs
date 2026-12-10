using System;
using Core.UI.Transitions;
using Core.UI.Transitions.Types;
using UnityEngine;
using Dir = Core.UI.Transitions.UITransition.EDirection;

namespace GGT.Recovery.UI {
    // Core.UI.Transitions.Types.*, translated from native code (Recovery/isil-annotated/TransitionType*.txt).
    public static class RestoredTransitionTypes {
        // ================= TransitionType<T> =================
        [Restores("Core.UI.Transitions.Types.TransitionType`1/Def", "GetValue")]
        public static T DefGetValue<T>(ref TransitionType<T>.Def self, UITransition target, TransitionType<T> transition) {
            switch (self.m_mode) {
                case TransitionType<T>.Def.EMode.SetValue: return self.Value;
                case TransitionType<T>.Def.EMode.UseCurrent: return transition.GetValue(target);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.UI.Transitions.Types.TransitionType`1", "SetStartValues")]
        public static void SetStartValues<T>(TransitionType<T> self, UITransition target) {
            if (!self.m_cached) {
                TransitionType<T>.__bf_From(self) = self.m_from.GetValue(target, self);
                TransitionType<T>.__bf_To(self) = self.m_to.GetValue(target, self);
                self.m_cached = true;
            }
            self.SetValue(target, TransitionType<T>.__bf_From(self));
        }

        [Restores("Core.UI.Transitions.Types.TransitionType`1", "SetEndValues")]
        public static void SetEndValues<T>(TransitionType<T> self, UITransition target) {
            self.SetValue(target, TransitionType<T>.__bf_To(self));
            self.m_cached = false;
        }

        [Restores("Core.UI.Transitions.Types.TransitionType`1", "Evaluate")]
        public static void Evaluate<T>(TransitionType<T> self, UITransition target, float time) =>
            self.SetValue(target, self.EvaluateValue(target, TransitionType<T>.__bf_From(self), TransitionType<T>.__bf_To(self), time));

        [Restores("Core.UI.Transitions.Types.TransitionType`1", "SetToIn")]
        public static void SetToIn<T>(TransitionType<T> self, UITransition target) => self.SetValue(target, TransitionType<T>.__bf_To(self));

        [Restores("Core.UI.Transitions.Types.TransitionType`1", "SetToOut")]
        public static void SetToOut<T>(TransitionType<T> self, UITransition target) => self.SetValue(target, TransitionType<T>.__bf_From(self));

        // ================= Alpha =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Alpha", "GetValue")]
        public static float AlphaGet(TransitionType_Alpha self, UITransition target) =>
            target && target.TargetGroup ? target.TargetGroup.alpha : 1f;

        [Restores("Core.UI.Transitions.Types.TransitionType_Alpha", "SetValue")]
        public static void AlphaSet(TransitionType_Alpha self, UITransition target, float value) {
            if (target && target.TargetGroup) target.TargetGroup.alpha = value;
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_Alpha", "EvaluateValue")]
        public static float AlphaEvaluate(TransitionType_Alpha self, UITransition target, float from, float to, float time) => Mathf.Lerp(from, to, time);

        // ================= Group =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Group", "SetStartValues")]
        public static void GroupSetStart(TransitionType_Group self, UITransition target) { foreach (var t in self.m_transitions) t.SetStartValues(target); }

        [Restores("Core.UI.Transitions.Types.TransitionType_Group", "SetEndValues")]
        public static void GroupSetEnd(TransitionType_Group self, UITransition target) { foreach (var t in self.m_transitions) t.SetEndValues(target); }

        [Restores("Core.UI.Transitions.Types.TransitionType_Group", "SetToIn")]
        public static void GroupSetToIn(TransitionType_Group self, UITransition target) { foreach (var t in self.m_transitions) t.SetToIn(target); }

        [Restores("Core.UI.Transitions.Types.TransitionType_Group", "SetToOut")]
        public static void GroupSetToOut(TransitionType_Group self, UITransition target) { foreach (var t in self.m_transitions) t.SetToOut(target); }

        [Restores("Core.UI.Transitions.Types.TransitionType_Group", "Evaluate")]
        public static void GroupEvaluate(TransitionType_Group self, UITransition target, float time) {
            if (self.m_transitions == null) return;
            foreach (var t in self.m_transitions) t?.Evaluate(target, time);
        }

        // ================= Position =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Position", "GetValue")]
        public static Vector3 PositionGet(TransitionType_Position self, UITransition target) => target.TargetTransform.anchoredPosition;

        [Restores("Core.UI.Transitions.Types.TransitionType_Position", "SetValue")]
        public static void PositionSet(TransitionType_Position self, UITransition target, Vector3 value) =>
            target.TargetTransform.anchoredPosition = new Vector2(value.x, value.y);

        [Restores("Core.UI.Transitions.Types.TransitionType_Position", "EvaluateValue")]
        public static Vector3 PositionEvaluate(TransitionType_Position self, UITransition target, Vector3 from, Vector3 to, float time) => Vector3.Lerp(from, to, time);

        // ================= Scale =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Scale", "GetValue")]
        public static Vector3 ScaleGet(TransitionType_Scale self, UITransition target) => target.TargetTransform.localScale;

        [Restores("Core.UI.Transitions.Types.TransitionType_Scale", "SetValue")]
        public static void ScaleSet(TransitionType_Scale self, UITransition target, Vector3 value) {
            if (float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z)) return;
            target.TargetTransform.localScale = value;
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_Scale", "EvaluateValue")]
        public static Vector3 ScaleEvaluate(TransitionType_Scale self, UITransition target, Vector3 from, Vector3 to, float time) => Vector3.Lerp(from, to, time);

        // ================= Rotation (z, degrees) =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Rotation", "EvaluateValue")]
        public static float RotationEvaluate(TransitionType_Rotation self, UITransition target, float from, float to, float time) => Mathf.Lerp(from, to, time);

        [Restores("Core.UI.Transitions.Types.TransitionType_Rotation", "GetValue")]
        public static float RotationGet(TransitionType_Rotation self, UITransition target) => target.TargetTransform.localRotation.eulerAngles.z;

        [Restores("Core.UI.Transitions.Types.TransitionType_Rotation", "SetValue")]
        public static void RotationSet(TransitionType_Rotation self, UITransition target, float value) {
            var rect = target.TargetTransform;
            var rotation = value == 0f || float.IsNaN(value) ? Quaternion.identity : Quaternion.Euler(0f, 0f, value);
            rect.localRotation = rotation;
        }

        // ================= RectTransform =================
        [Restores("Core.UI.Transitions.Types.TransitionType_RectTransform", "GetValue")]
        public static RectTransform RectGet(TransitionType_RectTransform self, UITransition target) => target ? target.TargetTransform : null;

        static void Copy(RectTransform target, RectTransform match) {
            target.anchoredPosition = match.anchoredPosition;
            target.anchorMin = match.anchorMin;
            target.anchorMax = match.anchorMax;
            target.offsetMin = match.offsetMin;
            target.offsetMax = match.offsetMax;
            target.pivot = match.pivot;
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_RectTransform", "SetValue")]
        public static void RectSet(TransitionType_RectTransform self, UITransition target, RectTransform value) {
            if (!target) return;
            if (!target.TargetTransform || !value) return;
            Copy(target.TargetTransform, value);
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_RectTransform", "EvaluateValue")]
        public static RectTransform RectEvaluate(TransitionType_RectTransform self, UITransition target, RectTransform from, RectTransform to, float time) {
            if (!target || !target.TargetTransform || !from || !to) return target ? target.TargetTransform : null;
            var rect = target.TargetTransform;
            rect.anchoredPosition = Vector2.Lerp(from.anchoredPosition, to.anchoredPosition, time);
            rect.anchorMin = Vector2.Lerp(from.anchorMin, to.anchorMin, time);
            rect.anchorMax = Vector2.Lerp(from.anchorMax, to.anchorMax, time);
            rect.offsetMin = Vector2.Lerp(from.offsetMin, to.offsetMin, time);
            rect.offsetMax = Vector2.Lerp(from.offsetMax, to.offsetMax, time);
            rect.pivot = Vector2.Lerp(from.pivot, to.pivot, time);
            return target.TargetTransform;
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_RectTransform", "Match")]
        public static void RectMatch(RectTransform target, RectTransform match) => Copy(target, match);

        // ================= Trigger =================
        [Restores("Core.UI.Transitions.Types.TransitionType_Trigger", "TryFire")]
        public static void TryFire(TransitionType_Trigger self, UITransition target) {
            if (!self.m_transition || !target) return;
            Dir direction;
            if (target.IsTransitioningIn) direction = Dir.In;
            else if (target.IsTransitioningOut) direction = Dir.Out;
            else return;
            if (self.m_lastFired == direction) return;
            self.m_lastFired = direction;
            self.EnsureRegistered(target);   // inlined in native
            UITransition.__bf_State(self.m_transition) = UITransition.EState.None;
            if (direction == Dir.In) self.m_transition.TransitionIn(-1f, -1f, null);
            else self.m_transition.TransitionOut(-1f, -1f);
        }

        [Restores("Core.UI.Transitions.Types.TransitionType_Trigger", "EnsureRegistered")]
        public static void EnsureRegistered(TransitionType_Trigger self, UITransition target) {
            var manager = UITransition.__bf_Manager(target);
            if (manager == null) return;
            if (!UITransition.__bf_Target(self.m_transition)) self.m_transition.SetTarget(self.m_transition);
            manager.Register(self.m_transition);
        }
    }
}
