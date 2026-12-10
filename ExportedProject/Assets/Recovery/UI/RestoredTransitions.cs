using System;
using System.Collections.Generic;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Transitions;
using Core.UI.Transitions.Types;
using UnityEngine;
using MC = Core.UI.UIMenuController;
using TS = Core.UI.Transitions.UITransition.EState;
using Dir = Core.UI.Transitions.UITransition.EDirection;
using Object = UnityEngine.Object;

namespace GGT.Recovery.UI {
    // Core.UI.Transitions.TransitionManager / UITransition / UITransition_Visual / UITransition_Triggered,
    // translated from native code (Recovery/isil-annotated/TransitionManager.txt, UITransition*.txt).
    public static class RestoredTransitions {
        // ================= TransitionManager =================
        [Restores("Core.UI.Transitions.TransitionManager", "Begin")]
        public static void Begin(TransitionManager self, UITransition transition, bool isIn) {
            self.m_activeTransitions.Add(transition);
            UITransition.__bf_Manager(transition) = self;
            transition.OnComplete.AddListener(self.OnTransitionComplete);
            if (isIn) transition.TransitionIn(-1f, -1f, null);
            else transition.TransitionOut(-1f, -1f);
        }

        [Restores("Core.UI.Transitions.TransitionManager", "Clear")]
        public static void Clear(TransitionManager self, MC controller) {
            TransitionManager.Clear(controller, ref self.m_newTransitions, "new");
            TransitionManager.Clear(controller, ref self.m_completedTransitions, "completed");
            TransitionManager.Clear(controller, ref self.m_activeTransitions, "active");
        }

        // Native rents the scratch list from ThreadSafeListPool<UITransition>; a local list is equivalent.
        [Restores("Core.UI.Transitions.TransitionManager", "Clear")]
        public static void Clear(MC controller, ref HashSet<UITransition> list, string setName) {
            try {
                var root = controller.transform;
                var remove = new List<UITransition>();
                foreach (var transition in list) {
                    try {
                        var target = UITransition.__bf_Target(transition);
                        if (target == controller || target.transform.IsChildOf(root)) remove.Add(transition);
                    } catch (Exception e) {
                        Debug.LogError(string.Concat("TransitionManager.Clear(", setName, "): Missing Target ", Describe(controller),
                            " - transition: ", Describe(transition), " target: ",
                            Describe(transition is null ? null : UITransition.__bf_Target(transition))));
                        Debug.LogException(new Exception("Missing Target in TransitionManager.Clear", e));
                        remove.Add(transition);
                    }
                }
                foreach (var transition in remove) {
                    transition.OnComplete.Clear();
                    list.Remove(transition);
                }
            } catch (Exception e) {
                Debug.LogError(string.Concat("TransitionManager.Clear(", setName, "): MenuController is dead - ", Describe(controller)));
                Debug.LogException(new Exception("Destroyed Menu Controller in TransitionManager.Clear", e));
            }
        }

        [Restores("Core.UI.Transitions.TransitionManager", "Describe")]
        public static string Describe(Object obj) {
            if (obj is null) return "<null>";
            if (!obj) return string.Format("<destroyed {0} id:{1}>", obj.GetType().Name, obj.GetEntityId());   // native: GetInstanceID (removed in this Editor version)
            if (obj is Component component) return string.Concat(obj.GetType().Name, " '", component.gameObject.GetFullName(), "'");
            return string.Concat(obj.GetType().Name, " '", obj.name, "'");
        }

        [Restores("Core.UI.Transitions.TransitionManager", "Dispose")]
        public static void Dispose(TransitionManager self) {
            foreach (var transition in self.m_activeTransitions) transition.OnComplete.Clear();
            self.m_newTransitions.Clear();
            self.m_completedTransitions.Clear();
            self.m_activeTransitions.Clear();
        }

        [Restores("Core.UI.Transitions.TransitionManager", "OnTransitionComplete")]
        public static void OnTransitionComplete(TransitionManager self, UITransition transition, Dir direction) {
            transition.OnComplete.RemoveListener(self.OnTransitionComplete);
            self.m_completedTransitions.Add(transition);
        }

        [Restores("Core.UI.Transitions.TransitionManager", "Register")]
        public static void Register(TransitionManager self, UITransition transition) {
            UITransition.__bf_Manager(transition) = self;
            if (self.m_ticking) self.m_newTransitions.Add(transition);
            else self.m_activeTransitions.Add(transition);
            self.m_completedTransitions.Remove(transition);
        }

        [Restores("Core.UI.Transitions.TransitionManager", "Deregister")]
        public static void Deregister(TransitionManager self, UITransition transition) {
            self.m_newTransitions.Remove(transition);
            self.m_completedTransitions.Add(transition);
        }

        [Restores("Core.UI.Transitions.TransitionManager", "TickTransitions")]
        public static void TickTransitions(TransitionManager self, float deltaTime) {
            self.m_ticking = true;
            if (self.m_newTransitions.Count > 0) {
                foreach (var transition in self.m_newTransitions) self.m_activeTransitions.Add(transition);   // ListExtensions.AddAll
                self.m_newTransitions.Clear();
            }
            foreach (var transition in self.m_completedTransitions) self.m_activeTransitions.Remove(transition);
            self.m_completedTransitions.Clear();
            foreach (var transition in self.m_activeTransitions) {
                var state = UITransition.__bf_State(transition);
                if (state == TS.Transitioning_In || state == TS.Delay_In || state == TS.Transitioning_Out || state == TS.Delay_Out)
                    transition.DoUpdate(deltaTime);
            }
            self.m_ticking = false;
        }

        [Restores("Core.UI.Transitions.TransitionManager", "IsTransitioning")]
        public static bool IsTransitioning(TransitionManager self, UIVisualBase visual) {
            foreach (var transition in self.m_activeTransitions)
                if (UITransition.__bf_Target(transition) == visual) return true;
            return false;
        }

        // ================= UITransition =================
        static TS State(UITransition t) => UITransition.__bf_State(t);
        static bool IsOut(UITransition t) => State(t) == TS.Transitioning_Out || State(t) == TS.Delay_Out;
        static bool IsIn(UITransition t) => State(t) == TS.Transitioning_In || State(t) == TS.Delay_In;
        static void FireBegin(UITransition t) { t.m_onBeginAction?.Invoke(); t.m_onBeginAction = null; }

        [Restores("Core.UI.Transitions.UITransition", "get_IsReversed")]
        public static bool get_IsReversed(UITransition self) => IsOut(self) && self.ReverseInForOut;

        [Restores("Core.UI.Transitions.UITransition", "get_IsTransitioning")]
        public static bool get_IsTransitioning(UITransition self) => IsIn(self) || IsOut(self);

        [Restores("Core.UI.Transitions.UITransition", "get_IsTransitioningIn")]
        public static bool get_IsTransitioningIn(UITransition self) => IsIn(self);

        [Restores("Core.UI.Transitions.UITransition", "get_IsTransitioningOut")]
        public static bool get_IsTransitioningOut(UITransition self) => IsOut(self);

        [Restores("Core.UI.Transitions.UITransition", "get_IsTransitionActive")]
        public static bool get_IsTransitionActive(UITransition self) => IsIn(self) || State(self) == TS.In_Complete;

        [Restores("Core.UI.Transitions.UITransition", "get_TargetTransform")]
        public static RectTransform get_TargetTransform(UITransition self) => self.transform as RectTransform;

        [Restores("Core.UI.Transitions.UITransition", "get_TargetGroup")]
        public static CanvasGroup get_TargetGroup(UITransition self) => self.GetComponent<CanvasGroup>();

        [Restores("Core.UI.Transitions.UITransition", "SetTarget")]
        public static void SetTarget(UITransition self, Component visual) => UITransition.__bf_Target(self) = visual;

        [Restores("Core.UI.Transitions.UITransition", "SetManager")]
        public static void SetManager(UITransition self, TransitionManager manager) => UITransition.__bf_Manager(self) = manager;

        [Restores("Core.UI.Transitions.UITransition", "DoUpdate")]
        public static void DoUpdate(UITransition self, float deltaTime) {
            if (!(IsIn(self) || IsOut(self))) return;
            var state = State(self);
            if (state == TS.Delay_In || state == TS.Delay_Out) {
                self.m_currentDelay += deltaTime;
                if (self.m_delayDuration > self.m_currentDelay) return;
                if (state == TS.Delay_Out) UITransition.__bf_State(self) = TS.Transitioning_Out;
                else { UITransition.__bf_State(self) = TS.Transitioning_In; FireBegin(self); }
            }
            state = State(self);
            if (state != TS.Transitioning_In && state != TS.Transitioning_Out) return;
            self.m_currentTime += deltaTime;
            float time = self.m_currentTime, duration = self.m_timeDuration;
            self.DoTransitionTickInternal(time, duration);
            if (time < duration) return;
            self.OnTransitionComplete();   // inlined in native
        }

        [Restores("Core.UI.Transitions.UITransition", "SetState")]
        public static void SetState(UITransition self, TS state) {
            if (state == TS.In_Complete) {
                self.CurrentTransition?.SetToIn(self);
                UITransition.__bf_State(self) = state;
                self.OnComplete.Invoke(self, Dir.In);
                return;
            }
            if (state == TS.Out_Complete) {
                self.CurrentTransition?.SetToOut(self);
                UITransition.__bf_State(self) = state;
                self.OnComplete.Invoke(self, Dir.Out);
                return;
            }
            UITransition.__bf_State(self) = state;
            if (state == TS.Transitioning_In) FireBegin(self);
        }

        // a_timings = (delay, time)
        [Restores("Core.UI.Transitions.UITransition", "SetTime")]
        public static bool SetTime(UITransition self, ValueTuple<float, float> timings) {
            self.m_currentTime = 0f; self.m_currentDelay = 0f;
            self.m_timeDuration = timings.Item2;
            self.m_delayDuration = timings.Item1;
            return timings.Item2 == 0f && timings.Item1 == 0f;
        }

        [Restores("Core.UI.Transitions.UITransition", "BeginTransition")]
        public static void BeginTransition(UITransition self) {
            if (self.IsReversed) self.CurrentTransition?.SetEndValues(self);
            else self.CurrentTransition?.SetStartValues(self);
        }

        [Restores("Core.UI.Transitions.UITransition", "OnDelayComplete")]
        public static void OnDelayComplete(UITransition self) {
            if (State(self) == TS.Delay_Out) UITransition.__bf_State(self) = TS.Transitioning_Out;
            else if (State(self) == TS.Delay_In) { UITransition.__bf_State(self) = TS.Transitioning_In; FireBegin(self); }
        }

        [Restores("Core.UI.Transitions.UITransition", "OnTransitionComplete")]
        public static void OnTransitionComplete(UITransition self) {
            if (self.IsReversed) self.CurrentTransition?.SetStartValues(self);
            else self.CurrentTransition?.SetEndValues(self);
            if (State(self) == TS.Transitioning_In) self.TransitionInComplete();
            else if (State(self) == TS.Transitioning_Out) self.TransitionOutComplete();
        }

        [Restores("Core.UI.Transitions.UITransition", "TransitionIn")]
        public static void TransitionIn(UITransition self, float delay, float time, Action onBeginAction) {
            self.m_onBeginAction = onBeginAction;
            if (self.SetTime(self.GetDuration(Dir.In, delay, time))) {
                UITransition.__bf_State(self) = TS.Transitioning_In;
                self.BeginTransition();
                self.TransitionInComplete();
                return;
            }
            var state = State(self);
            if (state == TS.In_Complete || state == TS.Transitioning_In || state == TS.Delay_In) return;
            UITransition.__bf_State(self) = TS.Delay_In;
            self.BeginTransition();
        }

        [Restores("Core.UI.Transitions.UITransition", "TransitionInComplete")]
        public static void TransitionInComplete(UITransition self) {
            self.CurrentTransition?.SetToIn(self);
            UITransition.__bf_State(self) = TS.In_Complete;
            self.OnComplete.Invoke(self, Dir.In);
        }

        [Restores("Core.UI.Transitions.UITransition", "TransitionOut")]
        public static void TransitionOut(UITransition self, float delay, float time) {
            if (self.SetTime(self.GetDuration(Dir.Out, delay, time))) {
                UITransition.__bf_State(self) = TS.Transitioning_Out;
                self.BeginTransition();
                self.TransitionOutComplete();
                return;
            }
            var state = State(self);
            if (state == TS.Out_Complete || state == TS.Transitioning_Out || state == TS.Delay_Out) return;
            UITransition.__bf_State(self) = TS.Delay_Out;
            self.BeginTransition();
        }

        [Restores("Core.UI.Transitions.UITransition", "TransitionOutComplete")]
        public static void TransitionOutComplete(UITransition self) {
            self.CurrentTransition?.SetToOut(self);
            UITransition.__bf_State(self) = TS.Out_Complete;
            self.OnComplete.Invoke(self, Dir.Out);
        }

        // Returns (delay, time), each scaled by the direction's multiplier.
        [Restores("Core.UI.Transitions.UITransition", "GetDuration")]
        public static ValueTuple<float, float> GetDuration(UITransition self, Dir direction, float overrideDelay, float overrideTime) {
            var timing = direction == Dir.In ? self.m_inTime : self.m_outTime;
            float multiplier = direction == Dir.In ? UITransition.__bf_InMultiplier(self) : UITransition.__bf_OutMultiplier(self);
            float delay = self.GetTiming(overrideDelay, timing.Delay, 0f);
            float time = self.GetTiming(overrideTime, timing.Time, 0.3f);
            return new ValueTuple<float, float>(multiplier * delay, multiplier * time);
        }

        [Restores("Core.UI.Transitions.UITransition", "GetTiming")]
        public static float GetTiming(UITransition self, float overrideValue, float defined, float fallback) {
            if (overrideValue == 0f) return 0f;
            if (overrideValue > 0f) return overrideValue;
            return defined >= 0f ? defined : fallback;
        }

        // ================= UITransition_Visual =================
        [Restores("Core.UI.Transitions.UITransition_Visual", "get_CurrentTransition")]
        public static TransitionType VisualCurrent(UITransition_Visual self) {
            if (IsIn(self)) return self.m_transitionIn;
            if (IsOut(self)) return self.m_transitionOut ?? self.m_transitionIn;
            return null;
        }

        [Restores("Core.UI.Transitions.UITransition_Visual", "get_ReverseInForOut")]
        public static bool VisualReverse(UITransition_Visual self) => self.m_transitionOut == null;

        static float CircOut(float t) => Mathf.Sqrt(1f - (t - 1f) * (t - 1f));

        [Restores("Core.UI.Transitions.UITransition_Visual", "DoTransitionTickInternal")]
        public static void VisualTick(UITransition_Visual self, float time, float duration) {
            float t = time / duration;
            if (IsOut(self) && self.ReverseInForOut) t = 1f - t;
            if (IsIn(self) && self.m_transitionInUseCurve) t = self.m_transitionInCurve.Evaluate(t);
            else if (IsOut(self) && self.m_transitionOutUseCurve) t = self.m_transitionOutCurve.Evaluate(t);
            else t = CircOut(t);
            self.CurrentTransition?.Evaluate(self, t);
        }

        [Restores("Core.UI.Transitions.UITransition_Visual", "GetTransition")]
        public static TransitionType VisualGetTransition(UITransition_Visual self, Dir direction) =>
            direction == Dir.In ? self.m_transitionIn : self.m_transitionOut;

        [Restores("Core.UI.Transitions.UITransition_Visual", "EDITOR_Evaluate")]
        public static void VisualEditorEvaluate(UITransition_Visual self, Dir direction, float time) =>
            (direction == Dir.In ? self.m_transitionIn : self.m_transitionOut)?.Evaluate(self, time);

        [Restores("Core.UI.Transitions.UITransition_Visual", "EDITOR_Cache")]
        public static void VisualEditorCache(UITransition_Visual self, Dir direction) =>
            (direction == Dir.In ? self.m_transitionIn : self.m_transitionOut)?.SetStartValues(self);

        // ================= UITransition_Triggered =================
        [Restores("Core.UI.Transitions.UITransition_Triggered", "get_CurrentTransition")]
        public static TransitionType TriggeredCurrent(UITransition_Triggered self) => IsIn(self) || IsOut(self) ? self.m_transition : null;

        [Restores("Core.UI.Transitions.UITransition_Triggered", "get_ReverseInForOut")]
        public static bool TriggeredReverse(UITransition_Triggered self) => true;

        [Restores("Core.UI.Transitions.UITransition_Triggered", "DoTransitionTickInternal")]
        public static void TriggeredTick(UITransition_Triggered self, float time, float duration) {
            float t = time / duration;
            if (IsOut(self) && self.ReverseInForOut) t = 1f - t;
            t = Mathf.Clamp01(t);
            var transition = self.CurrentTransition;
            if (transition != null) transition.Evaluate(self, CircOut(t));
        }

        [Restores("Core.UI.Transitions.UITransition_Triggered", "EDITOR_Evaluate")]
        public static void TriggeredEditorEvaluate(UITransition_Triggered self, Dir direction, float time) => self.m_transition?.Evaluate(self, time);

        [Restores("Core.UI.Transitions.UITransition_Triggered", "EDITOR_Cache")]
        public static void TriggeredEditorCache(UITransition_Triggered self, Dir direction) => self.m_transition?.SetStartValues(self);
    }
}
