using System;
using UnityEngine;

namespace GGT.Recovery.States {
    // JigRig_InverseKinematicsLimb: two-bone IK (law of cosines). Bone 1 looks at the end target with the roll target
    // as up hint, is rotated back around the bend axis by the shoulder angle, bone 2 looks at the end target, bone 3
    // optionally copies the end target's rotation; the result is blended with the animated pose by
    // m_currentBlendWeight, which eases towards IKTarget.m_blendWeightTarget (or 0 without a target).
    // Translated from the native disassembly (objdis).
    public static class P5JigC {
        const string K = "JigRig_InverseKinematicsLimb";

        [Restores(K, ".ctor")]
        public static void Limb_Ctor(JigRig_InverseKinematicsLimb self) {
            self.m_interpSpeed = 3f;
            self.m_resetsOnEnable = true;
        }

        [Restores(K, "InitInternal")]
        public static void Limb_InitInternal(JigRig_InverseKinematicsLimb self) => self.PrimeConstants();

        [Restores(K, "ResetRigInternal")]
        public static void Limb_ResetRigInternal(JigRig_InverseKinematicsLimb self) { }

        // native inlines Vector3.Distance
        [Restores(K, "PrimeConstants")]
        public static void Limb_PrimeConstants(JigRig_InverseKinematicsLimb self) {
            Vector3 p1 = self.m_boneChain1.position;
            Vector3 p2 = self.m_boneChain2.position;
            self.upperArm_Length = Vector3.Distance(p1, p2);
            p1 = self.m_boneChain2.position;
            p2 = self.m_boneChain3.position;
            float forearm = Vector3.Distance(p1, p2);
            self.forearm_Length = forearm;
            self.arm_Length = forearm + self.upperArm_Length;
        }

        // native inlines Mathf.Lerp, Vector3.Cross, Vector3.Distance and Mathf.Min
        [Restores(K, "TickRigInternal")]
        public static void Limb_TickRigInternal(JigRig_InverseKinematicsLimb self, float deltaTime) {
            float blend = self.m_currentBlendWeight;
            if (self.m_targetIKData == null) {
                if (!(blend > 0.001f)) return;
                float fade = Mathf.Clamp01(1f - Mathf.Exp(-deltaTime * self.m_interpSpeed));
                self.m_currentBlendWeight = (0f - blend) * fade + blend;

                Transform bone = self.m_boneChain1;
                Quaternion local = bone.localRotation;
                Quaternion rot = Quaternion.Lerp(local, self.rotResult1, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult1 = rot;

                bone = self.m_boneChain2;
                local = bone.localRotation;
                rot = Quaternion.Lerp(local, self.rotResult2, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult2 = rot;

                bone = self.m_boneChain3;
                local = bone.localRotation;
                rot = Quaternion.Lerp(local, self.rotResult3, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult3 = rot;
                return;
            }

            float weightTarget = self.m_targetIKData.m_blendWeightTarget;
            float t = Mathf.Clamp01(1f - Mathf.Exp(-deltaTime * self.m_interpSpeed));
            blend = (weightTarget - blend) * t + blend;
            self.m_currentBlendWeight = blend;
            if (0.001f >= blend) return;

            self.rotResult1 = self.m_boneChain1.localRotation;
            self.rotResult2 = self.m_boneChain2.localRotation;
            self.rotResult3 = self.m_boneChain3.localRotation;

            Transform bone1 = self.m_boneChain1;
            Transform endTarget = self.m_targetIKData.m_endTarget;
            Vector3 rollPos = self.m_targetIKData.m_rollTarget.position;
            Vector3 bonePos = self.m_boneChain1.position;
            bone1.LookAt(endTarget, new Vector3(rollPos.x - bonePos.x, rollPos.y - bonePos.y, rollPos.z - bonePos.z));
            self.m_boneChain1.Rotate(self.m_axisAlign1, Space.Self);

            rollPos = self.m_targetIKData.m_rollTarget.position;
            bonePos = self.m_boneChain1.position;
            float ax = rollPos.x - bonePos.x;
            float ay = rollPos.y - bonePos.y;
            float az = rollPos.z - bonePos.z;
            Vector3 elbowPos = self.m_boneChain2.position;
            bonePos = self.m_boneChain1.position;
            float bx = elbowPos.x - bonePos.x;
            float by = elbowPos.y - bonePos.y;
            float bz = elbowPos.z - bonePos.z;
            Vector3 bendAxis = new Vector3(ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx);

            bonePos = self.m_boneChain1.position;
            Vector3 endPos = self.m_targetIKData.m_endTarget.position;
            float distance = Mathf.Min(Vector3.Distance(bonePos, endPos), self.arm_Length * 0.999f);
            float forearm = self.forearm_Length;
            float upper = self.upperArm_Length;
            self.targetDistance = distance;
            float adjacent = (upper * upper - forearm * forearm + distance * distance) / (distance + distance);
            self.adjacent = adjacent;
            float angle = Mathf.Acos(adjacent / self.upperArm_Length) * 57.29578f;
            bone1 = self.m_boneChain1;
            self.angle = angle;
            bonePos = bone1.position;
            bone1.RotateAround(bonePos, bendAxis, -self.angle);

            self.m_boneChain2.LookAt(self.m_targetIKData.m_endTarget, bendAxis);
            self.m_boneChain2.Rotate(self.m_axisAlign2, Space.Self);
            if (self.m_targetIKData.m_lastBoneMatchRotation) {
                Transform end = self.m_targetIKData.m_endTarget;
                Transform bone3 = self.m_boneChain3;
                bone3.rotation = end.rotation;
                self.m_boneChain3.Rotate(self.m_axisAlign3, Space.Self);
            }

            if (0.999f > self.m_currentBlendWeight) {
                Transform bone = self.m_boneChain1;
                Quaternion animated = self.rotResult1;
                Quaternion solved = bone.localRotation;
                Quaternion rot = Quaternion.Lerp(animated, solved, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult1 = rot;

                bone = self.m_boneChain2;
                animated = self.rotResult2;
                solved = bone.localRotation;
                rot = Quaternion.Lerp(animated, solved, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult2 = rot;

                bone = self.m_boneChain3;
                animated = self.rotResult3;
                solved = bone.localRotation;
                rot = Quaternion.Lerp(animated, solved, self.m_currentBlendWeight);
                bone.localRotation = rot;
                self.rotResult3 = rot;
            }
        }

        // =====================================================================================
        // JigRig_SpringBone: verlet spring bone (stiffness + drag + constant force + deferred world force), sphere
        // colliders, optional conical constraint. Translated from the native disassembly (objdis).
        const string S = "JigRig_SpringBone";

        [Restores(S, ".ctor")]
        public static void Spring_Ctor(JigRig_SpringBone self) {
            self.boneAxis = new Vector3(0f, 1f, 0f);
            self.springForce = new Vector3(0f, -0.05f, 0f);
            self.conicalDir = new Vector3(0f, 1f, 0f);
            self.radius = 0.125f;
            self.mass = 1f;
            self.stiffnessForce = 0.2f;
            self.dragForce = 0.1f;
            self.relativeMotion = 0.25f;
            self.conicalMaxAngle = 45f;
            self.m_resetsOnEnable = true;
        }

        [Restores(S, "SetColliders")]
        public static void Spring_SetColliders(JigRig_SpringBone self, SpringCollider[] newColliders) => self.colliders = newColliders;

        [Restores(S, "InitInternal")]
        public static void Spring_InitInternal(JigRig_SpringBone self) {
            self.trs = self.transform;
            self.localRotation = self.transform.localRotation;
            self.activeRotation = self.transform.rotation;
            self.springLength = self.GetSpringLength();
            Vector3 tip = self.GetChildPos();
            self.currTipPos = tip;
            self.prevTipPos = tip;
            if (!self.bCustomAxis) {
                Transform trs = self.trs;
                Vector3 dir = (tip - trs.position).normalized;
                self.forwardAxis = trs.InverseTransformDirection(dir).normalized;
            } else {
                self.forwardAxis = self.boneAxis.normalized;
            }
            self.conicalDir.Normalize();
        }

        [Restores(S, "ResetRigInternal")]
        public static void Spring_ResetRigInternal(JigRig_SpringBone self) {
            if (self.trs != null) {
                self.trs.localRotation = self.localRotation;
                Vector3 tip = self.GetChildPos();
                self.currTipPos = tip;
                self.prevTipPos = tip;
                self.deferredForce = Vector3.zero;
                self.prevBasePos = self.trs.position;
                self.previousDeltaTime = 0f;
            }
        }

        [Restores(S, "GetSpringLength")]
        public static float Spring_GetSpringLength(JigRig_SpringBone self) {
            if (self.child != null) {
                Vector3 basePos = self.trs.position;
                Vector3 childPos = self.child.position;
                return Vector3.Distance(basePos, childPos);
            }
            return 0.5f;
        }

        [Restores(S, "GetChildPos")]
        public static Vector3 Spring_GetChildPos(JigRig_SpringBone self) {
            if (self.child != null) return self.child.position;
            Vector3 basePos = self.trs.position;
            Vector3 right = self.trs.right;
            float len = self.springLength;
            return new Vector3(basePos.x - len * right.x, basePos.y - len * right.y, basePos.z - len * right.z);
        }

        [Restores(S, "GetColliderPos")]
        public static Vector3 Spring_GetColliderPos(JigRig_SpringBone self) {
            Vector3 tip = self.currTipPos;
            Vector3 basePos = self.trs.position;
            return new Vector3((tip.x + basePos.x) * 0.5f, (tip.y + basePos.y) * 0.5f, (tip.z + basePos.z) * 0.5f);
        }

        [Restores(S, "AddWSDeferredForce")]
        public static void Spring_AddWSDeferredForce(JigRig_SpringBone self, Vector3 worldSpaceForce) {
            Vector3 d = self.deferredForce;
            self.deferredForce = new Vector3(worldSpaceForce.x + d.x, worldSpaceForce.y + d.y, worldSpaceForce.z + d.z);
        }

        // native inlines Quaternion * Vector3, Vector3.normalized, Vector3.Distance, GetColliderPos and the
        // quaternion product
        [Restores(S, "TickRigInternal")]
        public static void Spring_TickRigInternal(JigRig_SpringBone self, float deltaTime) {
            Vector3 basePos = self.trs.position;
            Vector3 prevBase = self.prevBasePos;
            float baseDx = basePos.x - prevBase.x;
            float baseDy = basePos.y - prevBase.y;
            float baseDz = basePos.z - prevBase.z;
            self.prevBasePos = basePos;
            float sqrDt = deltaTime * deltaTime;
            float dtRatio;
            if (self.previousDeltaTime > 0f) dtRatio = deltaTime / self.previousDeltaTime;
            else dtRatio = 0f;
            self.previousDeltaTime = deltaTime;
            if (!self.bMixAnimation) self.trs.localRotation = self.localRotation;
            self.activeRotation = self.trs.rotation;

            Vector3 force = Vector3.zero;
            if (sqrDt > 0f) {
                float stiffness = self.stiffnessForce;
                Vector3 axis = self.forwardAxis;
                Vector3 stiff = self.activeRotation * new Vector3(stiffness * axis.x, stiffness * axis.y, stiffness * axis.z);
                Vector3 curr = self.currTipPos;
                Vector3 prev = self.prevTipPos;
                float drag = self.dragForce;
                Vector3 spring = self.springForce;
                Vector3 deferred = self.deferredForce;
                force.x = stiff.x / sqrDt + (prev.x - curr.x) * drag / sqrDt + spring.x / sqrDt + deferred.x / sqrDt;
                force.y = stiff.y / sqrDt + (prev.y - curr.y) * drag / sqrDt + spring.y / sqrDt + deferred.y / sqrDt;
                force.z = stiff.z / sqrDt + (prev.z - curr.z) * drag / sqrDt + spring.z / sqrDt + deferred.z / sqrDt;
            }
            float mass = self.mass;
            self.deferredForce = Vector3.zero;

            float relative = self.relativeMotion;
            Vector3 tip = self.currTipPos;
            // becomes prevTipPos after the collision pass
            float carryX = relative * baseDx + tip.x;
            float carryY = baseDy * relative + tip.y;
            float carryZ = baseDz * relative + tip.z;
            Vector3 prevTip = self.prevTipPos;
            float nx = force.x / mass * sqrDt + (tip.x - prevTip.x) * dtRatio + tip.x;
            float ny = force.y / mass * sqrDt + (tip.y - prevTip.y) * dtRatio + tip.y;
            float nz = force.z / mass * sqrDt + (tip.z - prevTip.z) * dtRatio + tip.z;
            self.currTipPos = new Vector3(nx, ny, nz);
            Vector3 dir = new Vector3(nx - basePos.x, ny - basePos.y, nz - basePos.z).normalized;
            float len = self.springLength;
            Vector3 solvedTip = new Vector3(dir.x * len + basePos.x, dir.y * len + basePos.y, dir.z * len + basePos.z);
            bool constrained = false;
            self.currTipPos = solvedTip;

            if (!self.bDisableColliders && self.colliders != null) {
                for (int i = 0; i < self.colliders.Length; i++) {
                    Vector3 cur = self.currTipPos;
                    Vector3 trsPos = self.trs.position;
                    Vector3 mine = new Vector3((cur.x + trsPos.x) * 0.5f, (cur.y + trsPos.y) * 0.5f, (cur.z + trsPos.z) * 0.5f);
                    Vector3 other = self.colliders[i].GetColliderPos();
                    float dist = Vector3.Distance(mine, other);
                    if (self.colliders[i].radius + self.radius >= dist) {
                        constrained = true;
                        other = self.colliders[i].GetColliderPos();
                        Vector3 normal = new Vector3(mine.x - other.x, mine.y - other.y, mine.z - other.z).normalized;
                        other = self.colliders[i].GetColliderPos();
                        float r = self.colliders[i].radius + self.radius;
                        Vector3 pushed = new Vector3(r * normal.x + other.x, r * normal.y + other.y, r * normal.z + other.z);
                        self.currTipPos = pushed;
                        Vector3 d = Vector3.Normalize(new Vector3(pushed.x - basePos.x, pushed.y - basePos.y, pushed.z - basePos.z));
                        float l = self.springLength;
                        self.currTipPos = new Vector3(d.x * l + basePos.x, d.y * l + basePos.y, d.z * l + basePos.z);
                    }
                }
            }

            self.prevTipPos = new Vector3(carryX, carryY, carryZ);
            Vector3 after = self.currTipPos;
            Vector3 aimDir = new Vector3(after.x - basePos.x, after.y - basePos.y, after.z - basePos.z).normalized;
            if (self.bConicalConstraint) {
                Vector3 cone = (self.activeRotation * self.conicalDir).normalized;
                if (Vector3.Angle(cone, aimDir) > self.conicalMaxAngle) {
                    constrained = true;
                    Vector3 axis = new Vector3(cone.y * aimDir.z - cone.z * aimDir.y, cone.z * aimDir.x - cone.x * aimDir.z, cone.x * aimDir.y - cone.y * aimDir.x);
                    aimDir = Quaternion.AngleAxis(self.conicalMaxAngle, axis) * cone;
                }
            }

            Vector3 aimVector = self.activeRotation * self.forwardAxis;
            Quaternion aimRotation = Quaternion.FromToRotation(aimVector, aimDir);
            self.trs.rotation = aimRotation * self.activeRotation;
            Vector3 finalTip = self.GetChildPos();
            self.currTipPos = finalTip;
            if (constrained) {
                Vector3 d = self.deferredForce;
                self.deferredForce = new Vector3(finalTip.x - solvedTip.x + d.x, finalTip.y - solvedTip.y + d.y, finalTip.z - solvedTip.z + d.z);
            }
        }

        // SpringCollider editor gizmo: yellow wire sphere plus a half-transparent solid one
        [Restores("SpringCollider", "OnDrawGizmosSelected")]
        public static void SpringCollider_OnDrawGizmosSelected(SpringCollider self) {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(self.transform.position, self.radius);
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            Gizmos.DrawSphere(self.transform.position, self.radius);
        }
    }
}
