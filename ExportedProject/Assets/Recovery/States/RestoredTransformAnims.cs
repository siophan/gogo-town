using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States {
    // Ambient transform animations (windmills, bobbing signs, pulsing props): TransformAnim base plus
    // Anim_Rotate / Anim_Position / Anim_Scale, translated from Recovery/isil-annotated/Anim_*.txt.
    // Time comes from TimeManager (AppTime_* properties); `x - floorf(x)` is the inlined BaseExtensions frac,
    // the `%` is native fmodf.
    public static class RestoredTransformAnims {
        static TimeManager Time => SingletonManager<TimeManager>.Instance;
        static float Now(TransformAnim self) => self.m_useUnscaledTime ? Time.AppTime_UnscaledSinceStart : Time.AppTime_SinceStart;
        static float Delta(TransformAnim self) => self.m_useUnscaledTime ? Time.AppTime_LastUnscaledDelta : Time.AppTime_LastDelta;
        static float Frac(float x) => x - Mathf.Floor(x);
        static float Sync(TransformAnim self, float syncTime) => syncTime > 0f ? Now(self) % syncTime : 0f;

        // ---------------- TransformAnim ----------------
        [Restores("TransformAnim", "TriggerPlay")]
        public static void TransformAnim_TriggerPlay(TransformAnim self, bool a_isRectify) => self.m_isAnimEnabled = true;

        [Restores("TransformAnim", "TriggerStop")]
        public static void TransformAnim_TriggerStop(TransformAnim self) => self.m_isAnimEnabled = false;

        // ---------------- Anim_Rotate ----------------
        const string R = "Anim_Rotate";

        [Restores(R, "Start")]
        public static void Rotate_Start(Anim_Rotate self) {
            if (self.m_managedType != TransformAnim.ManagedType.MonoBehaviour) return;
            self.InitMe();
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(R, "InitMe")]
        public static void Rotate_InitMe(Anim_Rotate self) => self.baseRotation = self.transform.localRotation;

        [Restores(R, "InitInternal")]
        public static void Rotate_InitInternal(Anim_Rotate self) => self.InitMe();

        [Restores(R, "OnSetBindsInternal")]
        public static void Rotate_OnSetBindsInternal(Anim_Rotate self, bool a_isFreshlyCreated) {
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(R, "OnClearBindsInternal")]
        public static void Rotate_OnClearBindsInternal(Anim_Rotate self) { }

        [Restores(R, "SetStartTime")]
        public static void Rotate_SetStartTime(Anim_Rotate self, Anim_Rotate.RotateGroup op) {
            op.timer = Sync(self, self.m_syncTime);
            if (self.m_randomisePhase) op.phaseOffset = Random.value;
        }

        // A running burst only restarts once every group has passed m_burstResetThreshold (timer / curveSpeed).
        [Restores(R, "TriggerPlay")]
        public static void Rotate_TriggerPlay(Anim_Rotate self, bool a_isRectify) {
            if (self.m_isAnimEnabled) {
                if (!self.m_isBurstPlay) return;
                if (self.m_burstResetThreshold > 0f) {
                    float least = float.PositiveInfinity;
                    foreach (var op in self.operations) {
                        float progress = op.timer / op.curveSpeed;
                        if (progress <= least) least = progress;
                    }
                    if (self.m_burstResetThreshold > least) return;
                }
            }
            self.m_isAnimEnabled = true;
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(R, "Update")]
        public static void Rotate_Update(Anim_Rotate self) {
            if (!self.m_isAnimEnabled) return;
            Quaternion rotation = self.baseRotation;
            float delta = Delta(self);
            bool applied = false;
            foreach (var op in self.operations) {
                float t = op.timer + delta * op.curveSpeed;
                op.timer = t;
                if (self.m_isBurstPlay && t > 1f) continue;
                Vector3 euler;
                switch (op.animType) {
                    case Anim_Rotate.RotateGroup.AnimType.CURVE:
                        euler = op.rotation * op.rotationCurve.Evaluate(Frac(t + op.phaseOffset));
                        break;
                    case Anim_Rotate.RotateGroup.AnimType.SINE:
                        euler = op.rotation * Mathf.Sin(Frac(t + op.phaseOffset) * Mathf.PI * 2f);
                        break;
                    case Anim_Rotate.RotateGroup.AnimType.LINEAR:
                        euler = op.rotation * (t + op.phaseOffset);
                        break;
                    default: { // BURST_NOISE: Perlin noise faded in and out over the burst
                        float progress = t / op.curveSpeed;
                        float noise = Mathf.PerlinNoise(Time.AppTime_Last * op.noiseSpeed, op.phaseOffset);
                        float edge = Mathf.Clamp01((progress * 2f - 1f) * (progress * 2f - 1f));
                        float fade = (1f - edge) * (1f - edge);
                        euler = op.rotation * noise * fade;
                        break;
                    }
                }
                rotation *= Quaternion.Euler(euler);
                applied = true;
            }
            self.transform.localRotation = rotation;
            if (self.m_isBurstPlay && !applied) self.TriggerStop();
        }

        // ---------------- Anim_Position ----------------
        const string P = "Anim_Position";

        [Restores(P, "Start")]
        public static void Position_Start(Anim_Position self) {
            if (self.m_managedType != TransformAnim.ManagedType.MonoBehaviour) return;
            self.InitMe();
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(P, "InitMe")]
        public static void Position_InitMe(Anim_Position self) => self.basePos = self.transform.localPosition;

        [Restores(P, "InitInternal")]
        public static void Position_InitInternal(Anim_Position self) => self.InitMe();

        [Restores(P, "OnSetBindsInternal")]
        public static void Position_OnSetBindsInternal(Anim_Position self, bool a_isFreshlyCreated) {
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(P, "OnClearBindsInternal")]
        public static void Position_OnClearBindsInternal(Anim_Position self) { }

        [Restores(P, "SetStartTime")]
        public static void Position_SetStartTime(Anim_Position self, Anim_Position.MoveGroup op) {
            op.timer = Sync(self, self.m_syncTime);
            if (self.m_randomisePhase) op.phaseOffset = Random.value;
        }

        [Restores(P, "TriggerPlay")]
        public static void Position_TriggerPlay(Anim_Position self, bool a_isRectify) {
            self.m_isAnimEnabled = true;
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(P, "Update")]
        public static void Position_Update(Anim_Position self) {
            if (!self.m_isAnimEnabled) return;
            Vector3 offset = Vector3.zero;
            float delta = Delta(self);
            bool applied = false;
            foreach (var op in self.operations) {
                float t = op.timer + delta * op.curveSpeed;
                op.timer = t;
                if (self.m_isBurstPlay && t > 1f) continue;
                float weight;
                switch (op.animType) {
                    case Anim_Position.MoveGroup.AnimType.CURVE: weight = op.moveCurve.Evaluate(Frac(t + op.phaseOffset)); break;
                    case Anim_Position.MoveGroup.AnimType.SINE: weight = Mathf.Sin(Frac(t + op.phaseOffset) * Mathf.PI * 2f); break;
                    default: weight = t + op.phaseOffset; break; // LINEAR
                }
                offset += op.moveWeight * weight;
                applied = true;
            }
            var transform = self.transform;
            transform.localPosition = self.m_postTransformVector ? self.basePos + self.transform.TransformVector(offset) : self.basePos + offset;
            if (self.m_isBurstPlay && !applied) self.TriggerStop();
        }

        // ---------------- Anim_InteractJiggle ----------------
        // Interaction wobble: m_alpha ramps 0 -> 1 at m_transSpeed (clamped to 0.5 on the frame it first gets there),
        // the three axes swing on detuned sines of m_noiseTimer, faded in and out by (1 - (2a - 1)^2)^2.
        const string J = "Anim_InteractJiggle";

        [Restores(J, "Start")]
        public static void Jiggle_Start(Anim_InteractJiggle self) {
            if (self.m_managedType == TransformAnim.ManagedType.MonoBehaviour) self.InitMe();
        }

        [Restores(J, "InitMe")]
        public static void Jiggle_InitMe(Anim_InteractJiggle self) {
            self.m_baseRotation = self.transform.localRotation;
            self.m_alpha = 0f;
            self.m_noiseTimer = 0f;
        }

        [Restores(J, "ResetMe")]
        public static void Jiggle_ResetMe(Anim_InteractJiggle self) { self.m_alpha = 0f; self.m_noiseTimer = 0f; }

        [Restores(J, "OnSetBindsInternal")]
        public static void Jiggle_OnSetBindsInternal(Anim_InteractJiggle self, bool a_isFreshlyCreated) { }

        [Restores(J, "OnClearBindsInternal")]
        public static void Jiggle_OnClearBindsInternal(Anim_InteractJiggle self) { self.m_alpha = 0f; self.m_noiseTimer = 0f; }

        [Restores(J, "InitInternal")]
        public static void Jiggle_InitInternal(Anim_InteractJiggle self) => self.InitMe();

        [Restores(J, "SetTransitionSpeed")]
        public static void Jiggle_SetTransitionSpeed(Anim_InteractJiggle self, float a_speed) => self.m_transSpeed = a_speed;

        [Restores(J, "SetNoiseSpeed")]
        public static void Jiggle_SetNoiseSpeed(Anim_InteractJiggle self, float a_speed) => self.m_noiseSpeed = a_speed;

        [Restores(J, "TriggerPlay")]
        public static void Jiggle_TriggerPlay(Anim_InteractJiggle self, bool a_isRectify) {
            self.m_isAnimEnabled = true;
            if (self.m_alpha > 0.5f) self.m_alpha = 0.5f;
        }

        [Restores(J, "TriggerStop")]
        public static void Jiggle_TriggerStop(Anim_InteractJiggle self) {
            self.m_isAnimEnabled = false;
            self.ApplyOp(0f);
        }

        [Restores(J, "Update")]
        public static void Jiggle_Update(Anim_InteractJiggle self) {
            if (!self.m_isAnimEnabled) return;
            float delta = Delta(self);
            float previous = self.m_alpha;
            float alpha = previous + delta * self.m_transSpeed;
            if (previous < 0.5f) alpha = alpha < 0f ? 0f : (alpha > 0.5f ? 0.5f : alpha);
            self.m_noiseTimer += delta * self.m_noiseSpeed;
            self.m_alpha = alpha;
            if (alpha < 1f && !self.ApplyOp(alpha)) self.TriggerStop();
        }

        [Restores(J, "ApplyOp")]
        public static bool Jiggle_ApplyOp(Anim_InteractJiggle self, float baseWeight) {
            float noise = self.m_noiseTimer;
            var angles = self.m_rotationAngles;
            var euler = new Vector3(Mathf.Sin(noise) * angles.x,
                                    Mathf.Sin(noise * 0.9762f + 0.333f) * angles.y,
                                    Mathf.Sin(noise * 0.8913f + 0.666f) * angles.z);
            float edge = Mathf.Clamp01((baseWeight * 2f - 1f) * (baseWeight * 2f - 1f));
            float fade = (1f - edge) * (1f - edge);
            self.transform.localRotation = self.m_baseRotation * Quaternion.Euler(euler * fade);
            return true;
        }

        // ---------------- Anim_Scale ----------------
        const string S = "Anim_Scale";

        [Restores(S, "Start")]
        public static void Scale_Start(Anim_Scale self) {
            if (self.m_managedType != TransformAnim.ManagedType.MonoBehaviour) return;
            self.InitMe();
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(S, "InitMe")]
        public static void Scale_InitMe(Anim_Scale self) => self.baseScale = self.transform.localScale;

        [Restores(S, "InitInternal")]
        public static void Scale_InitInternal(Anim_Scale self) => self.InitMe();

        // Unlike rotate/position, a randomised phase is added to the timer itself.
        [Restores(S, "SetStartTime")]
        public static void Scale_SetStartTime(Anim_Scale self, Anim_Scale.ScaleGroup op) {
            float random = self.m_randomisePhase ? Random.value : 0f;
            op.timer = Sync(self, self.m_syncTime) + random;
        }

        [Restores(S, "OnSetBindsInternal")]
        public static void Scale_OnSetBindsInternal(Anim_Scale self, bool a_isFreshlyCreated) {
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(S, "OnClearBindsInternal")]
        public static void Scale_OnClearBindsInternal(Anim_Scale self) { }

        [Restores(S, "TriggerPlay")]
        public static void Scale_TriggerPlay(Anim_Scale self, bool a_isRectify) {
            self.m_isAnimEnabled = true;
            foreach (var op in self.operations) self.SetStartTime(op);
        }

        [Restores(S, "Update")]
        public static void Scale_Update(Anim_Scale self) {
            if (!self.m_isAnimEnabled) return;
            Vector3 scale = self.baseScale;
            float delta = Delta(self);
            bool applied = false;
            foreach (var op in self.operations) {
                float t = op.timer + delta * op.curveSpeed;
                op.timer = t;
                if (self.m_isBurstPlay && t > 1f) continue;
                float weight;
                switch (op.animType) {
                    case Anim_Scale.ScaleGroup.AnimType.CURVE: weight = op.scaleCurve.Evaluate(Frac(t + op.phaseOffset)); break;
                    case Anim_Scale.ScaleGroup.AnimType.SINE: weight = Mathf.Sin(Frac(t + op.phaseOffset) * Mathf.PI * 2f); break;
                    default: weight = t + op.phaseOffset; break; // LINEAR
                }
                scale.x *= Mathf.Lerp(1f, weight, op.scaleWeight.x);
                scale.y *= Mathf.Lerp(1f, weight, op.scaleWeight.y);
                scale.z *= Mathf.Lerp(1f, weight, op.scaleWeight.z);
                applied = true;
            }
            self.transform.localScale = scale;
            if (self.m_isBurstPlay && !applied) self.TriggerStop();
        }
    }
}
