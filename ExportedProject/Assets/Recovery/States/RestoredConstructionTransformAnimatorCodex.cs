using System;
using Core.Audio;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionTransformAnimatorCodex
    {
        private const string Type = "TransformAnimator";
        private const string ElementType = "TransformAnimator/AnimElement";

        [Restores(Type, ".ctor")]
        public static void Ctor(TransformAnimator self)
        {
            self.m_onEndAction = new Callback();
        }

        [Restores(Type, "InitAndCache")]
        public static void InitAndCache(TransformAnimator self)
        {
            if (self.m_state != TransformAnimator.State.PRE_INIT)
            {
                return;
            }
            if (!self.m_transformTarget)
            {
                self.m_transformTarget = self.transform;
            }
            self.m_cachedPos = self.m_transformTarget.localPosition;
            self.m_cachedRotation = self.m_transformTarget.localRotation;
            self.m_cachedScale = self.m_transformTarget.localScale;
            self.m_animPos = false;
            self.m_animRot = false;
            self.m_animScale = false;
            foreach (var element in self.m_animElements)
            {
                switch (element.m_animType)
                {
                    case TransformAnimator.AnimElement.AnimType.POSITION:
                        self.m_animPos = true;
                        break;
                    case TransformAnimator.AnimElement.AnimType.ROTATION:
                        self.m_animRot = true;
                        break;
                    case TransformAnimator.AnimElement.AnimType.SCALE:
                        self.m_animScale = true;
                        break;
                }
            }
            self.m_state = TransformAnimator.State.INIT;
        }

        [Restores(Type, "SnapToActive")]
        public static void SnapToActive(TransformAnimator self)
        {
            self.InitAndCache();
            self.m_state = TransformAnimator.State.ACTIVE;
            self.m_preTimer = 0f;
            foreach (var element in self.m_animElements)
            {
                element.Init(1f);
            }
            self.SampleAnimation(0f, true);
        }

        [Restores(Type, "SnapToInactive")]
        public static void SnapToInactive(TransformAnimator self)
        {
            self.InitAndCache();
            self.m_state = TransformAnimator.State.INACTIVE;
            self.m_preTimer = 0f;
            foreach (var element in self.m_animElements)
            {
                element.Init(0f);
            }
            self.SampleAnimation(0f, true);
        }

        [Restores(Type, "AnimateOut")]
        public static void AnimateOut(TransformAnimator self, bool snapToStartTime, float delay, Action onEndAction)
        {
            if (!snapToStartTime && (self.m_state == TransformAnimator.State.TRANSITION_OUT
                || self.m_state == TransformAnimator.State.INACTIVE))
            {
                return;
            }
            if (snapToStartTime)
            {
                self.SnapToActive();
            }
            self.InitAndCache();
            self.m_state = TransformAnimator.State.TRANSITION_OUT;
            self.m_onEndAction.SetListener(onEndAction);
            self.BeginAnim(delay);
        }

        [Restores(Type, "AnimateIn")]
        public static void AnimateIn(TransformAnimator self, bool snapToStartTime, float delay, Action onEndAction)
        {
            if (!snapToStartTime && (self.m_state == TransformAnimator.State.TRANSITION_IN
                || self.m_state == TransformAnimator.State.ACTIVE))
            {
                return;
            }
            if (snapToStartTime)
            {
                self.SnapToInactive();
            }
            self.InitAndCache();
            self.m_state = TransformAnimator.State.TRANSITION_IN;
            self.m_onEndAction.SetListener(onEndAction);
            self.BeginAnim(delay);
        }

        private static void PlayStartSounds(TransformAnimator self)
        {
            if (self.m_soundOnStart)
            {
                AudioManager.Instance.PlaySoundPositional(self.m_transformTarget.position,
                    self.m_soundOnStart, true, false);
            }
            if (self.m_soundBeginTransitionIn && self.m_state == TransformAnimator.State.TRANSITION_IN)
            {
                AudioManager.Instance.PlaySoundPositional(self.m_transformTarget.position,
                    self.m_soundBeginTransitionIn, true, false);
            }
            else if (self.m_soundBeginTransitionOut && self.m_state == TransformAnimator.State.TRANSITION_OUT)
            {
                // The original outgoing branch checks +0x48 but passes the incoming sound at +0x40.
                AudioManager.Instance.PlaySoundPositional(self.m_transformTarget.position,
                    self.m_soundBeginTransitionIn, true, false);
            }
        }

        [Restores(Type, "BeginAnim")]
        public static void BeginAnim(TransformAnimator self, float delay)
        {
            self.m_preTimer = delay;
            self.SampleAnimation(0f, true);
            if (self.m_preTimer <= 0f)
            {
                PlayStartSounds(self);
            }
        }

        [Restores(Type, "LateUpdate")]
        public static void LateUpdate(TransformAnimator self)
        {
            if (self.m_state != TransformAnimator.State.TRANSITION_IN
                && self.m_state != TransformAnimator.State.TRANSITION_OUT)
            {
                return;
            }
            float delta = TimeManager.Instance.AppTime_LastDelta;
            if (self.m_preTimer > 0f)
            {
                self.m_preTimer -= delta;
                if (self.m_preTimer <= 0f)
                {
                    PlayStartSounds(self);
                }
                else
                {
                    delta = 0f;
                }
            }
            self.SampleAnimation(delta, false);
        }

        [Restores(Type, "SampleAnimation")]
        public static void SampleAnimation(TransformAnimator self, float delta, bool settingStateOnly)
        {
            Vector3 position = self.m_cachedPos;
            Quaternion rotation = self.m_cachedRotation;
            Vector3 scale = self.m_cachedScale;
            bool forward = self.m_state == TransformAnimator.State.TRANSITION_IN
                || self.m_state == TransformAnimator.State.ACTIVE;
            bool unfinished = false;
            foreach (var element in self.m_animElements)
            {
                unfinished |= element.Tick(delta, forward, ref position, ref rotation, ref scale);
            }
            if (self.m_animPos)
            {
                self.m_transformTarget.localPosition = position;
            }
            if (self.m_animRot)
            {
                self.m_transformTarget.localRotation = rotation;
            }
            if (self.m_animScale)
            {
                self.m_transformTarget.localScale = scale;
            }
            if (!settingStateOnly && !unfinished)
            {
                self.m_state = forward ? TransformAnimator.State.ACTIVE : TransformAnimator.State.INACTIVE;
                if (self.m_soundOnEnd)
                {
                    AudioManager.Instance.PlaySoundPositional(self.m_transformTarget.position,
                        self.m_soundOnEnd, true, false);
                }
                self.m_onEndAction.Invoke();
                self.m_onEndAction.Clear();
            }
        }

        [Restores(ElementType, "IsFinished")]
        public static bool IsFinished(TransformAnimator.AnimElement self, bool forward)
        {
            return forward ? TransformAnimator.AnimElement.__f_timer(self) > 1f
                : TransformAnimator.AnimElement.__f_timer(self) < 0f;
        }

        [Restores(ElementType, "Tick")]
        public static bool Tick(TransformAnimator.AnimElement self, float delta, bool forward,
            ref Vector3 position, ref Quaternion rotation, ref Vector3 scale)
        {
            TransformAnimator.AnimElement.__f_timer(self) += (forward ? delta : -delta)
                / TransformAnimator.AnimElement.__f_m_animDuration(self);
            float value = TransformAnimator.AnimElement.__f_m_animCurve(self).Evaluate(
                Mathf.Clamp01(TransformAnimator.AnimElement.__f_timer(self)));
            var axis = TransformAnimator.AnimElement.__f_m_axisType(self);
            switch (self.m_animType)
            {
                case TransformAnimator.AnimElement.AnimType.POSITION:
                    if ((uint)axis < 3)
                    {
                        position[(int)axis] += value;
                    }
                    else if (axis == TransformAnimator.AnimElement.AxisType.XZ)
                    {
                        position.x += value;
                        position.z += value;
                    }
                    break;
                case TransformAnimator.AnimElement.AnimType.ROTATION:
                    if ((uint)axis < 3)
                    {
                        Vector3 euler = Vector3.zero;
                        euler[(int)axis] = value;
                        rotation *= Quaternion.Euler(euler);
                    }
                    else if (axis == TransformAnimator.AnimElement.AxisType.XZ)
                    {
                        rotation *= Quaternion.Euler(value, 0f, value);
                    }
                    break;
                case TransformAnimator.AnimElement.AnimType.SCALE:
                    if ((uint)axis < 3)
                    {
                        scale[(int)axis] *= value;
                    }
                    else if (axis == TransformAnimator.AnimElement.AxisType.XZ)
                    {
                        scale.x *= value;
                        scale.z *= value;
                    }
                    break;
            }
            return !self.IsFinished(forward);
        }
    }
}
