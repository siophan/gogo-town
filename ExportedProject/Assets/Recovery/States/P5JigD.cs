using System;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // JigRig_SpringBoneAdvanced: torque-quaternion spring bone. Every sub-step (max 0.04 s, at most 8 per tick) the
    // bone keeps part of its last world rotation (inertia), swings its centre of mass towards where it was, applies
    // the accumulated torque, clamps to the angle limit / hinge plane, then feeds spring, gravity, wind, noise and
    // soft-limit torques back into m_Torque and damps it. Translated from the native disassembly (objdis).
    public static class P5JigD {
        const string K = "JigRig_SpringBoneAdvanced";

        [Restores(K, ".ctor")]
        public static void Adv_Ctor(JigRig_SpringBoneAdvanced self) {
            self.m_Torque = Quaternion.identity;
            self.UseCenterOfMass = true;
            self.CenterOfMass = new Vector3(1f, 0f, 0f);
            self.CenterOfMassInertia = 1f;
            self.WindDirection = new Vector3(1f, 0f, 0f);
            self.WindStrength = 1f;
            self.NoiseStrength = 1f;
            self.NoiseScale = 1f;
            self.NoiseSpeed = 1f;
            self.RotationInertia = 1f;
            self.Gravity = 0.25f;
            self.SpringStrength = 0.4f;
            self.Dampening = 0.4f;
            self.AngleLimit = 180f;
            self.SoftLimitInfluence = 0.5f;
            self.SoftLimitStrength = 0.5f;
            self.ShowViewportGizmos = true;
            self.GizmoScale = 0.1f;
            self.m_resetsOnEnable = true;
        }

        [Restores(K, "Start")]
        public static void Adv_Start(JigRig_SpringBoneAdvanced self) { }

        [Restores(K, "InitInternal")]
        public static void Adv_InitInternal(JigRig_SpringBoneAdvanced self) {
            self.m_parentCache = self.transform.parent;
            self.m_RestLocalRotation = self.transform.localRotation;
            self.m_LastWorldRotation = self.transform.rotation;
            self.m_LastCenterOfMassWorld = self.transform.localToWorldMatrix.MultiplyPoint3x4(self.CenterOfMass);
            self.m_gravityEnabled = !Mathf.Approximately(self.Gravity, 0f);
            self.m_dampeningCached = self.Dampening * 10f;
            if (self.AddNoise && self.RandomisNoisePerInstance) self.m_NoisePhase = UnityEngine.Random.value * 32f;
        }

        [Restores(K, "ResetRigInternal")]
        public static void Adv_ResetRigInternal(JigRig_SpringBoneAdvanced self) {
            self.m_parentCache = self.transform.parent;
            if (self.m_isPostInit) {
                self.transform.localRotation = self.m_RestLocalRotation;
                self.m_LastWorldRotation = self.transform.rotation;
                self.m_LastCenterOfMassWorld = self.transform.localToWorldMatrix.MultiplyPoint3x4(self.CenterOfMass);
                self.m_Torque = Quaternion.identity;
            }
        }

        [Restores(K, "TickRigInternal")]
        public static void Adv_TickRigInternal(JigRig_SpringBoneAdvanced self, float deltaTime) {
            float remaining = deltaTime;
            int steps = 8;
            while (remaining > 0f) {
                steps--;
                if (steps <= 0) {
                    self.TickStep(remaining);
                    break;
                }
                float step = remaining > 0.04f ? 0.04f : remaining;
                self.TickStep(step);
                remaining -= step;
            }
        }

        // native inlines the quaternion products, Quaternion * Vector3, Quaternion.Angle, Vector3.Cross,
        // Matrix4x4.MultiplyPoint3x4, BaseExtensions.Scale (most call sites) and GetNoiseVector
        [Restores(K, "TickStep")]
        public static void Adv_TickStep(JigRig_SpringBoneAdvanced self, float deltaTime) {
            Quaternion animated = self.transform.rotation;
            Vector3 pos = self.transform.position;

            Quaternion rot;
            if (0f >= self.RotationInertia) rot = animated;
            else if (self.RotationInertia >= 1f) rot = self.m_LastWorldRotation;
            else rot = Quaternion.SlerpUnclamped(animated, self.m_LastWorldRotation, self.RotationInertia);

            Vector3 comDir = rot * self.CenterOfMass;
            if (self.UseCenterOfMass && self.CenterOfMassInertia > 0f) {
                Vector3 last = self.m_LastCenterOfMassWorld;
                Vector3 toLast = new Vector3(last.x - pos.x, last.y - pos.y, last.z - pos.z);
                Quaternion swing = Quaternion.FromToRotation(comDir, toLast);
                rot = Quaternion.SlerpUnclamped(Quaternion.identity, swing, self.CenterOfMassInertia) * rot;
            }

            Quaternion newRot = rot * Quaternion.SlerpUnclamped(Quaternion.identity, self.m_Torque, deltaTime / 0.001f);

            Quaternion parentRot = self.m_parentCache != null ? self.m_parentCache.rotation : Quaternion.identity;
            Quaternion target = parentRot * self.m_RestLocalRotation;
            if (self.BlendToOriginalRotation) target = animated;

            float angle = 0f;
            if (self.UseAngleLimit) {
                angle = Quaternion.Angle(target, newRot);
                if (angle > self.AngleLimit) newRot = Quaternion.Slerp(target, newRot, self.AngleLimit / angle);
            }

            if (self.Hinge) {
                Vector3 normal = self.GetHingeNormalWorld();
                Vector3 side = Vector3.Cross(comDir, normal);
                Vector3 inPlane = Vector3.Cross(normal, side);
                newRot = Quaternion.FromToRotation(comDir, inPlane) * newRot;
            }

            self.transform.rotation = newRot;
            Matrix4x4 localToWorld = self.transform.localToWorldMatrix;

            if (self.SpringStrength > 0f) {
                Quaternion toTarget = BaseExtensions.FromToRotation(newRot, target);
                float amount = self.SpringStrength * 0.001f * 250f * deltaTime;
                Quaternion scaled = Quaternion.SlerpUnclamped(Quaternion.identity, toTarget, amount);
                self.m_Torque = BaseExtensions.Append(self.m_Torque, scaled);
            }

            if (self.UseCenterOfMass) {
                if (self.m_gravityEnabled) {
                    Quaternion pull = self.GetClosestRotationFromTo(ref newRot, Vector3.down);
                    Quaternion torque = self.m_Torque;
                    float amount = self.Gravity * 0.001f * 50f * deltaTime;
                    Quaternion scaled = Quaternion.SlerpUnclamped(Quaternion.identity, pull, amount);
                    self.m_Torque = BaseExtensions.Append(torque, scaled);
                }
                if (self.AddWind) {
                    Quaternion pull = self.GetClosestRotationFromTo(ref newRot, self.WindDirection);
                    Quaternion torque = self.m_Torque;
                    float amount = self.WindStrength * 0.001f * 50f * deltaTime;
                    Quaternion scaled = Quaternion.SlerpUnclamped(Quaternion.identity, pull, amount);
                    self.m_Torque = BaseExtensions.Append(torque, scaled);
                }
                if (self.AddNoise) {
                    float phase = Mathf.Repeat(deltaTime * self.NoiseSpeed + self.m_NoisePhase, 4096f);
                    self.m_NoisePhase = phase;
                    Vector3 comWorld = localToWorld.MultiplyPoint3x4(self.CenterOfMass);
                    Vector3 noise = self.GetNoiseVector(comWorld, self.NoiseScale * 10f, phase);
                    Quaternion pull = self.GetClosestRotationFromTo(ref newRot, noise);
                    Quaternion torque = self.m_Torque;
                    float amount = self.NoiseStrength * 0.001f * 50f * deltaTime;
                    Quaternion scaled = Quaternion.SlerpUnclamped(Quaternion.identity, pull, amount);
                    self.m_Torque = BaseExtensions.Append(torque, scaled);
                }
            }

            if (self.UseSoftLimit && self.UseAngleLimit && self.AngleLimit > 0f && self.SoftLimitStrength > 0f) {
                float softStart = (1f - self.SoftLimitInfluence) * self.AngleLimit;
                if (angle > softStart) {
                    float over = (angle - softStart) / (self.AngleLimit - softStart);
                    if (!(1f > over)) over = 1f;
                    Quaternion toTarget = BaseExtensions.FromToRotation(newRot, target);
                    Quaternion torque = self.m_Torque;
                    Quaternion scaled = BaseExtensions.Scale(toTarget, over * 0.001f * self.SoftLimitStrength * 250f * deltaTime);
                    self.m_Torque = BaseExtensions.Append(torque, scaled);
                }
            }

            float keep = Mathf.Clamp01(1f - deltaTime * self.m_dampeningCached);
            self.m_Torque = Quaternion.SlerpUnclamped(Quaternion.identity, self.m_Torque, keep);
            self.m_LastCenterOfMassWorld = localToWorld.MultiplyPoint3x4(self.CenterOfMass);
            self.m_LastWorldRotation = newRot;
        }

        [Restores(K, "GetHingeNormalWorld")]
        public static Vector3 Adv_GetHingeNormalWorld(JigRig_SpringBoneAdvanced self) {
            Vector3 dir = self.CenterOfMass.normalized;
            Vector3 hinge;
            if (Mathf.Abs(dir.y) == 1f) {
                Quaternion twist = Quaternion.AngleAxis(self.HingeAngle, self.CenterOfMass);
                hinge = twist * Vector3.Cross(self.CenterOfMass, Vector3.right);
            } else {
                Quaternion twist = Quaternion.AngleAxis(self.HingeAngle, self.CenterOfMass);
                hinge = twist * Vector3.Cross(self.CenterOfMass, Vector3.up);
            }
            return self.GetRestRotationWorld() * hinge;
        }

        [Restores(K, "GetRestRotationWorld")]
        public static Quaternion Adv_GetRestRotationWorld(JigRig_SpringBoneAdvanced self) {
            if (!self.m_isPostInit) return self.transform.rotation;
            if (self.m_parentCache != null) return self.m_parentCache.rotation * self.m_RestLocalRotation;
            return self.m_RestLocalRotation;
        }

        [Restores(K, "GetNoiseVector")]
        public static Vector3 Adv_GetNoiseVector(JigRig_SpringBoneAdvanced self, Vector3 pos, float scale, float phase) {
            pos.z = pos.z / scale + phase;
            pos.x = pos.x / scale + phase;
            pos.y = pos.y / scale + phase;
            float x = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(pos.x) - 0.5f;
            float y = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(pos.y) - 0.5f;
            float z = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(pos.z) - 0.5f;
            return new Vector3(x, y, z);
        }

        // float -> uint the way the native build does it (negative values go through int)
        static uint ToUInt(float v) => v < 0f ? unchecked((uint)(int)v) : unchecked((uint)(long)v);

        static float Hash(float n) {
            uint x = ToUInt(n * 125349f);
            unchecked {
                x += 0x68E31DA4u;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
            }
            return (float)(x & 0x7FFFFFu) * 1.1920930376163597E-07f;
        }

        [Restores(K, "Hash1Fast")]
        public static float Adv_Hash1Fast(float n) => Hash(n);

        [Restores(K, "FadeFast")]
        public static float Adv_FadeFast(float t) => (3f - (t + t)) * (t * t);

        // native inlines Mathf.Repeat, Hash1Fast and FadeFast
        [Restores(K, "SmoothNoise1D_Fast")]
        public static float Adv_SmoothNoise1D_Fast(float t) {
            float cell = Mathf.Floor(t);
            float i0 = Mathf.Repeat(cell, 4096f);
            float i1 = Mathf.Repeat(i0 + 1f, 4096f);
            float h0 = Hash(i0);
            float h1 = Hash(i1);
            float f = t - cell;
            float fade = (3f - (f + f)) * (f * f);
            return fade * (h1 - h0) + h0;
        }

        [Restores(K, "Noise3DCustom")]
        public static Vector3 Adv_Noise3DCustom(JigRig_SpringBoneAdvanced self, Vector3 p) {
            Vector3 result = default(Vector3);
            result.x = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(p.x) - 0.5f;
            result.y = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(p.y) - 0.5f;
            result.z = JigRig_SpringBoneAdvanced.SmoothNoise1D_Fast(p.z) - 0.5f;
            return result;
        }

        [Restores(K, "GetClosestRotationFromTo")]
        public static Quaternion Adv_GetClosestRotationFromTo(JigRig_SpringBoneAdvanced self, ref Quaternion a_worldRot, Vector3 to) {
            Vector3 from = a_worldRot * self.CenterOfMass;
            Quaternion swing = Quaternion.FromToRotation(from, to);
            return Quaternion.Inverse(a_worldRot) * swing * a_worldRot;
        }
    }
}
