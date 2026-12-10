using System;
using Core.Actors.Modules;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // JigRig_MidPointRope: a bone chain hung between its first and last bone. A SODSolverV3 follows the sagging
    // midpoint (centroid pulled down by m_gravitySag as the ends come together) and every middle bone is placed on
    // the quadratic bezier start -> midpoint -> end at its rest-pose distance fraction.
    // JigRig_WobbleBody: vehicle / prop body wobble. The local-space velocity change of a reference transform (or of the
    // actor's MoveableModule) drives a SpringVector3 whose value becomes a local euler offset on the cached rest
    // rotation; optional random bumps while moving and an engine-idle vertical shake.
    // Translated from the native disassembly (objdis).
    public static class P5JigB {
        const string R = "JigRig_MidPointRope";

        [Restores(R, ".ctor")]
        public static void Rope_Ctor(JigRig_MidPointRope self) {
            self.m_gravitySag = 1.25f;
            self.m_resetsOnEnable = true;
        }

        // native inlines the SODSolverV3(SODParams, Vector3) constructor and Vector3.Distance
        [Restores(R, "InitInternal")]
        public static void Rope_InitInternal(JigRig_MidPointRope self) {
            self.m_startBone = self.m_boneChain[0];
            self.m_endBone = self.m_boneChain[self.m_boneChain.Length - 1];
            SODParams sodParams = self.m_SODParams;
            Vector3 centroid = self.GetCentroidPos();
            self.m_midPointSolver = new SODSolverV3(sodParams, centroid);

            Vector3 endPos = self.m_endBone.position;
            Vector3 startPos = self.m_startBone.position;
            self.m_chainLength = new Vector3(endPos.x - startPos.x, endPos.y - startPos.y, endPos.z - startPos.z).magnitude;
            self.m_perMidBoneInterpWeight = new float[self.m_boneChain.Length - 2];
            for (int i = 1; i < self.m_boneChain.Length - 1; i++) {
                Vector3 start = self.m_startBone.position;
                Vector3 bone = self.m_boneChain[i].position;
                self.m_perMidBoneInterpWeight[i - 1] = Vector3.Distance(start, bone) / self.m_chainLength;
            }
            float maxDist = self.m_chainLength * 0.5f * 1.5f;
            self.m_maxMidpointDist = maxDist;
            self.m_maxMidpointDistSq = maxDist * maxDist;
        }

        // native inlines SODSolverV3.SetStatePosition and the quadratic bezier of Core.Utils.BaseExtensions
        [Restores(R, "TickRigInternal")]
        public static void Rope_TickRigInternal(JigRig_MidPointRope self, float deltaTime) {
            SODSolverV3 solver = self.m_midPointSolver;
            Vector3 estimate = self.GetEstimatedMidPoint();
            Vector3 mid = solver.Evaluate(deltaTime, estimate);
            Vector3 centroid = self.GetCentroidPos();
            float dx = mid.x - centroid.x;
            float dy = mid.y - centroid.y;
            float dz = mid.z - centroid.z;
            float sqr = dy * dy + dx * dx + dz * dz;
            if (sqr > self.m_maxMidpointDistSq) {
                float scale = self.m_maxMidpointDist / Mathf.Sqrt(sqr);
                mid = new Vector3(dx * scale + centroid.x, dy * scale + centroid.y, dz * scale + centroid.z);
                SODSolverV3.__f_stateEval(self.m_midPointSolver) = mid;
            }
            for (int i = 1; i < self.m_boneChain.Length - 1; i++) {
                Transform bone = self.m_boneChain[i];
                Vector3 a = self.m_startBone.position;
                Vector3 b = self.m_endBone.position;
                float t = self.m_perMidBoneInterpWeight[i - 1];
                float u = 1f - t;
                float uu = u * u;
                float ut = (u + u) * t;
                float tt = t * t;
                bone.position = new Vector3(
                    mid.x * ut + a.x * uu + b.x * tt,
                    mid.y * ut + a.y * uu + b.y * tt,
                    mid.z * ut + a.z * uu + b.z * tt);
            }
        }

        // native inlines SODSolverV3.Reset(pos, true)
        [Restores(R, "ResetRigInternal")]
        public static void Rope_ResetRigInternal(JigRig_MidPointRope self) {
            if (!self.m_isPostInit) return;
            SODSolverV3 solver = self.m_midPointSolver;
            Vector3 centroid = self.GetCentroidPos();
            SODSolverV3.__f_statePrev(solver) = centroid;
            SODSolverV3.__f_stateEval(solver) = centroid;
            SODSolverV3.__f_stateVel(solver) = Vector3.zero;
        }

        [Restores(R, "GetCentroidPos")]
        public static Vector3 Rope_GetCentroidPos(JigRig_MidPointRope self) {
            Vector3 a = self.m_startBone.position;
            Vector3 b = self.m_endBone.position;
            return new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, (a.z + b.z) * 0.5f);
        }

        [Restores(R, "GetEstimatedMidPoint")]
        public static Vector3 Rope_GetEstimatedMidPoint(JigRig_MidPointRope self) {
            Vector3 a = self.m_startBone.position;
            Vector3 b = self.m_endBone.position;
            float cx = (a.x + b.x) * 0.5f;
            float cy = (a.y + b.y) * 0.5f;
            float cz = (a.z + b.z) * 0.5f;
            float sag = self.m_gravitySag;
            Vector3 down = Vector3.down;
            float sx = sag * down.x;
            float sy = sag * down.y;
            float sz = sag * down.z;
            float dist = new Vector3(a.x - b.x, a.y - b.y, a.z - b.z).magnitude;
            float slack = Mathf.Clamp01(1f - dist / self.m_chainLength);
            return new Vector3(sx * slack + cx, sy * slack + cy, sz * slack + cz);
        }

        // ---------------- JigRig_WobbleBody ----------------
        const string W = "JigRig_WobbleBody";

        [Restores(W, ".ctor")]
        public static void Wobble_Ctor(JigRig_WobbleBody self) {
            self.m_angularMomentum = new Vector3(-15f, 20f, 4f);
            self.pitchDamping = 0.5f;
            self.pitchFrequency = 12f;
            self.pitchRangeConstraint = new Vector2(-22.5f, 22.5f);
            self.yawDamping = 1f;
            self.yawFrequency = 8f;
            self.yawRangeConstraint = new Vector2(-22.5f, 22.5f);
            self.rollDamping = 0.1f;
            self.rollFrequency = 16f;
            self.rollRangeConstraint = new Vector2(-22.5f, 22.5f);
            self.movementNoise = 0.04f;
            self.movementNoiseFreq = 0.1f;
            self.idleAmount = 0.5f;
            self.idleFreq = 7f;
            self.m_resetsOnEnable = true;
        }

        // native inlines the SpringVector3(Vector3, Vector3, Vector3) constructor
        [Restores(W, "InitInternal")]
        public static void Wobble_InitInternal(JigRig_WobbleBody self) {
            if (self.wobbler != null) return;
            Vector3 damping = new Vector3(self.rollDamping, self.yawDamping, self.pitchDamping);
            Vector3 frequency = new Vector3(self.rollFrequency, self.yawFrequency, self.pitchFrequency);
            self.wobbler = new SpringHelper.SpringVector3(Vector3.zero, damping, frequency);
            self.cachedRot = self.transform.localRotation;
            self.cachedPos = self.transform.localPosition;
        }

        // native inlines SpringVector3.UpdateSettings(Vector3, Vector3)
        [Restores(W, "UpdateParams")]
        public static void Wobble_UpdateParams(JigRig_WobbleBody self) {
            if (self.wobbler == null) return;
            SpringHelper.SpringVector3 wobbler = self.wobbler;
            SpringHelper.SpringVector3.__f_damping(wobbler) = new Vector3(self.rollDamping, self.yawDamping, self.pitchDamping);
            SpringHelper.SpringVector3.__f_frequency(wobbler) = new Vector3(self.rollFrequency, self.yawFrequency, self.pitchFrequency);
        }

        // native inlines SpringVector3.SetCurrentVal(Vector3.zero, true)
        [Restores(W, "ResetRigInternal")]
        public static void Wobble_ResetRigInternal(JigRig_WobbleBody self) {
            if (self.wobbler != null) {
                SpringHelper.SpringVector3 wobbler = self.wobbler;
                SpringHelper.SpringVector3.__f_currentVal(wobbler) = Vector3.zero;
                SpringHelper.SpringVector3.__f_velocity(wobbler) = Vector3.zero;
            }
            if (self.m_velocityType == JigRig_WobbleBody.VelocityType.Transform_Reference) {
                if (self.m_transformRef != null) self.prevPosition = self.m_transformRef.position;
            }
            self.prevTarget = Vector3.zero;
            self.currentRand = Vector3.zero;
            self.targetRand = Vector3.zero;
        }

        [Restores(W, "TickRigInternal")]
        public static void Wobble_TickRigInternal(JigRig_WobbleBody self, float deltaTime) => self.UpdateWobble(deltaTime);

        // The last statement really copies x over y (pitch and yaw are both driven by the local x velocity).
        [Restores(W, "GetSpringTarget")]
        public static Vector3 Wobble_GetSpringTarget(JigRig_WobbleBody self) {
            Vector3 result = Vector3.zero;
            if (self.m_velocityType == JigRig_WobbleBody.VelocityType.Transform_Reference) {
                Vector3 pos = self.m_transformRef.position;
                Vector3 prev = self.prevPosition;
                result = new Vector3(pos.x - prev.x, pos.y - prev.y, pos.z - prev.z);
                result = self.m_transformRef.InverseTransformVector(result);
                self.prevPosition = pos;
            }
            else if (self.m_velocityType == JigRig_WobbleBody.VelocityType.Actor_MoveableModule) {
                MoveableModule.Component.Components.TryGet(self.m_actorVisualRef.Id, out MoveableModule.Component moveC);
                result = moveC.Velocity;
                result = self.m_actorVisualRef.transform.InverseTransformVector(result);
            }
            result.y = result.x;
            return result;
        }

        // native inlines Vector3.Lerp, Mathf.Clamp, Mathf.Repeat, SpringVector3.SimulateSpring and a BaseExtensions remap
        [Restores(W, "UpdateWobble")]
        public static void Wobble_UpdateWobble(JigRig_WobbleBody self, float tDelta) {
            Vector3 target = self.GetSpringTarget();
            if (self.m_applyRandomBumpyTravellingNoise) {
                if (self.movementNoiseFreq > UnityEngine.Random.value) {
                    Vector3 sphere = UnityEngine.Random.insideUnitSphere;
                    float noise = self.movementNoise;
                    self.targetRand = new Vector3(noise * sphere.x, noise * sphere.y, noise * sphere.z);
                }
                Vector3 targetRand = self.targetRand;
                Vector3 currentRand = self.currentRand;
                float t = Mathf.Clamp01(1f - Mathf.Exp(-tDelta + -tDelta));
                currentRand = new Vector3(
                    (targetRand.x - currentRand.x) * t + currentRand.x,
                    (targetRand.y - currentRand.y) * t + currentRand.y,
                    (targetRand.z - currentRand.z) * t + currentRand.z);
                self.currentRand = currentRand;
                float amount = Mathf.Clamp01(target.x * target.x + target.y * target.y + target.z * target.z);
                target = new Vector3(amount * currentRand.x + target.x, amount * currentRand.y + target.y, amount * currentRand.z + target.z);
            }

            Vector3 prevTarget = self.prevTarget;
            Vector3 momentum = self.m_angularMomentum;
            self.prevTarget = new Vector3(
                (target.x - prevTarget.x) * momentum.x,
                (target.y - prevTarget.y) * momentum.y,
                (target.z - prevTarget.z) * momentum.z);
            self.prevTarget.x = Mathf.Clamp(self.prevTarget.x, self.pitchRangeConstraint.x, self.pitchRangeConstraint.y);
            self.prevTarget.y = Mathf.Clamp(self.prevTarget.y, self.yawRangeConstraint.x, self.yawRangeConstraint.y);
            self.prevTarget.z = Mathf.Clamp(self.prevTarget.z, self.rollRangeConstraint.x, self.rollRangeConstraint.y);

            SpringHelper.SpringVector3 wobbler = self.wobbler;
            Vector3 springTarget = self.prevTarget;
            ref Vector3 current = ref SpringHelper.SpringVector3.__f_currentVal(wobbler);
            ref Vector3 velocity = ref SpringHelper.SpringVector3.__f_velocity(wobbler);
            SpringHelper.EvalAnalyticSpring(ref current.x, ref velocity.x, springTarget.x,
                SpringHelper.SpringVector3.__f_damping(wobbler).x, SpringHelper.SpringVector3.__f_frequency(wobbler).x, tDelta);
            SpringHelper.EvalAnalyticSpring(ref current.y, ref velocity.y, springTarget.y,
                SpringHelper.SpringVector3.__f_damping(wobbler).y, SpringHelper.SpringVector3.__f_frequency(wobbler).y, tDelta);
            SpringHelper.EvalAnalyticSpring(ref current.z, ref velocity.z, springTarget.z,
                SpringHelper.SpringVector3.__f_damping(wobbler).z, SpringHelper.SpringVector3.__f_frequency(wobbler).z, tDelta);

            Vector3 wobble = SpringHelper.SpringVector3.__f_currentVal(self.wobbler);
            self.opWobble.x = wobble.z;
            self.opWobble.y = wobble.y;
            self.opWobble.z = wobble.x;

            if (self.m_applyEngineIdling) {
                Vector3 offset = Vector3.zero;
                float y;
                bool idling = true;
                if (self.m_useVehicleModuleEngineState) {
                    if (!VehicleModule.Component.Components.TryGet(self.m_actorVisualRef.Id, out VehicleModule.Component vehicleC) || !vehicleC.IsEngineStarted)
                        idling = false;
                }
                if (idling) {
                    const float TwoPi = 6.2831855f;
                    self.idlePhases.x = Mathf.Repeat(tDelta * self.idleFreq + self.idlePhases.x, TwoPi);
                    self.idlePhases.y = Mathf.Repeat(tDelta * 0.31831f * self.idleFreq + self.idlePhases.y, TwoPi);
                    self.idlePhases.z = Mathf.Repeat(tDelta * 2.67182f * self.idleFreq + self.idlePhases.z, TwoPi);
                    float s0 = Mathf.Sin(self.idlePhases.x);
                    float s1 = Mathf.Sin(self.idlePhases.y);
                    float bob = (s1 * 0.25f + 0.75f) * (s0 * s0 * self.idleAmount);
                    float s2 = Mathf.Sin(self.idlePhases.z);
                    y = bob * (s2 * 0.25f + 0.75f) + offset.y;
                }
                else {
                    y = offset.y;
                }
                Transform trs = self.transform;
                Vector3 cachedPos = self.cachedPos;
                trs.localPosition = new Vector3(offset.x + cachedPos.x, y + cachedPos.y, offset.z + cachedPos.z);
            }

            Quaternion wobbleRot = Quaternion.Euler(self.opWobble);
            self.transform.localRotation = self.cachedRot * wobbleRot;
            self.prevTarget = target;
        }
    }
}
