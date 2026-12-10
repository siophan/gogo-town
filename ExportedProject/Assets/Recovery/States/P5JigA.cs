using System;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States {
    // Rig plumbing and the small transform animations: JigRigBase / JigRigManager (tick order of the per-visual bone rigs),
    // the two second-order-dynamics solvers (SODSolver scalar, SODSolverV3 vector), JigRig_LockRotation,
    // JigRig_SODFollower, Anim_LockRelativeRotation, Anim_TargetTransform, BodyModEffect_Scaler, RetainRotationOrientation,
    // SimpleSnakeyBoneFollow, SMB_RandomId, SpringCollider and the field-initialising constructors of the Anim_* family.
    // Translated from the native disassembly (objdis); every float constant was read from the binary.
    public static class P5JigA {
        static TimeManager Time => SingletonManager<TimeManager>.Instance;

        // ---------------- JigRigBase ----------------
        const string B = "JigRigBase";

        [Restores(B, ".ctor")]
        public static void Base_Ctor(JigRigBase self) => self.m_resetsOnEnable = true;

        [Restores(B, "ResetRig")]
        public static void Base_ResetRig(JigRigBase self) {
            if (self.m_resetsOnEnable) self.m_resetDeferred = true;
        }

        [Restores(B, "Init")]
        public static void Base_Init(JigRigBase self) {
            if (self.m_isPostInit) return;
            self.m_isPostInit = true;
            self.InitInternal();
            self.m_resetDeferred = false;
        }

        [Restores(B, "TickRig")]
        public static void Base_TickRig(JigRigBase self, float deltaTime) {
            if (!self.m_resetDeferred) {
                self.TickRigInternal(deltaTime);
                return;
            }
            bool postInit = self.m_isPostInit;
            self.m_resetDeferred = false;
            if (postInit) self.ResetRigInternal();
        }

        // ---------------- JigRigManager ----------------
        const string M = "JigRigManager";

        [Restores(M, ".ctor")]
        public static void Mgr_Ctor(JigRigManager self) => self.m_updateCycle = JigRigManager.UpdateCycle.LATE_UPDATE;

        // native inlines JigRigBase.Init for every rig
        [Restores(M, "Start")]
        public static void Mgr_Start(JigRigManager self) {
            JigRigBase[] rigs = self.rigs;
            for (int i = 0; i < rigs.Length; i++) {
                JigRigBase rig = rigs[i];
                if (!rig.m_isPostInit) {
                    rig.m_isPostInit = true;
                    rig.InitInternal();
                    rig.m_resetDeferred = false;
                }
            }
        }

        // native inlines JigRigBase.ResetRig for every rig
        [Restores(M, "OnEnable")]
        public static void Mgr_OnEnable(JigRigManager self) {
            JigRigBase[] rigs = self.rigs;
            for (int i = 0; i < rigs.Length; i++) {
                JigRigBase rig = rigs[i];
                if (rig.m_resetsOnEnable) rig.m_resetDeferred = true;
            }
        }

        [Restores(M, "Update")]
        public static void Mgr_Update(JigRigManager self) {
            if (self.m_updateCycle != JigRigManager.UpdateCycle.UPDATE) return;
            self.DoUpdate(Time.AppTime_LastDelta);
        }

        [Restores(M, "LateUpdate")]
        public static void Mgr_LateUpdate(JigRigManager self) {
            if (self.m_updateCycle != JigRigManager.UpdateCycle.LATE_UPDATE) return;
            self.DoUpdate(Time.AppTime_LastDelta);
        }

        [Restores(M, "DoUpdate")]
        public static void Mgr_DoUpdate(JigRigManager self, float a_deltaTime) {
            JigRigBase[] rigs = self.rigs;
            for (int i = 0; i < rigs.Length; i++) {
                JigRigBase rig = rigs[i];
                if (rig != null && rig.isActiveAndEnabled && rig.enabled) rig.TickRig(a_deltaTime);
            }
        }

        // ---------------- SODSolver (scalar) ----------------
        const string S1 = "SODSolver";

        [Restores(S1, ".ctor")]
        public static void Sod_Ctor(SODSolver self, float f, float z, float r, float x0) {
            float w = f * 6.2831855f;
            SODSolver.__f__w(self) = w;
            SODSolver.__f__z(self) = z;
            float d = Mathf.Sqrt(Mathf.Abs(z * z - 1f));
            SODSolver.__f_yd(self) = 0f;
            SODSolver.__f__d(self) = d * w;
            SODSolver.__f_k1(self) = z / (f * 3.1415927f);
            SODSolver.__f_k3(self) = z * r / w;
            SODSolver.__f_k2(self) = 1f / (w * w);
            SODSolver.__f_xp(self) = x0;
            SODSolver.__f_y(self) = x0;
        }

        [Restores(S1, "Evaluate")]
        public static float Sod_Evaluate(SODSolver self, float T, float x, float xd) {
            float w = SODSolver.__f__w(self);
            float z = SODSolver.__f__z(self);
            float k2Stable;
            if (z > T * w) {
                float k1 = SODSolver.__f_k1(self);
                k2Stable = Mathf.Max(SODSolver.__f_k2(self), T * k1 * 0.5f + T * T * 0.5f, T * k1);
            }
            else {
                float t1 = Mathf.Exp(-z * w * T);
                float d = SODSolver.__f__d(self);
                float c = 1f >= SODSolver.__f__z(self) ? Mathf.Cos(d * T) : MathF.Cosh(d * T);
                k2Stable = T / (t1 * t1 + 1f - (t1 + t1) * c) * T;
            }
            float yd = SODSolver.__f_yd(self);
            float y = T * yd + SODSolver.__f_y(self);
            float k1yd = SODSolver.__f_k1(self) * yd;
            SODSolver.__f_y(self) = y;
            SODSolver.__f_yd(self) = (xd * SODSolver.__f_k3(self) + x - y - k1yd) * T / k2Stable + yd;
            return y;
        }

        // ---------------- SODSolverV3 ----------------
        const string S3 = "SODSolverV3";

        [Restores(S3, ".ctor")]
        public static void Sod3_Ctor(SODSolverV3 self, SODParams a_params, Vector3 a_startState) {
            self.SetConstants(a_params.m_tailLength, a_params.m_settle, a_params.m_overshoot);
            SODSolverV3.__f_statePrev(self) = a_startState;
            SODSolverV3.__f_stateEval(self) = a_startState;
            SODSolverV3.__f_stateVel(self) = Vector3.zero;
        }

        [Restores(S3, ".ctor")]
        public static void Sod3_Ctor(SODSolverV3 self, float a_tailLength, float a_settle, float a_overshoot, Vector3 a_startState) {
            self.SetConstants(a_tailLength, a_settle, a_overshoot);
            SODSolverV3.__f_statePrev(self) = a_startState;
            SODSolverV3.__f_stateEval(self) = a_startState;
            SODSolverV3.__f_stateVel(self) = Vector3.zero;
        }

        [Restores(S3, "SetConstants")]
        public static void Sod3_SetConstants(SODSolverV3 self, SODParams a_params) =>
            self.SetConstants(a_params.m_tailLength, a_params.m_settle, a_params.m_overshoot);

        [Restores(S3, "Reset")]
        public static void Sod3_Reset(SODSolverV3 self, Vector3 a_startState, bool a_clearVelocity) {
            SODSolverV3.__f_statePrev(self) = a_startState;
            SODSolverV3.__f_stateEval(self) = a_startState;
            if (a_clearVelocity) SODSolverV3.__f_stateVel(self) = Vector3.zero;
        }

        [Restores(S3, "SetVelocity")]
        public static void Sod3_SetVelocity(SODSolverV3 self, Vector3 a_velocity) => SODSolverV3.__f_stateVel(self) = a_velocity;

        [Restores(S3, "AddVelocity")]
        public static void Sod3_AddVelocity(SODSolverV3 self, Vector3 a_velocity) {
            Vector3 vel = SODSolverV3.__f_stateVel(self);
            SODSolverV3.__f_stateVel(self) = new Vector3(a_velocity.x + vel.x, a_velocity.y + vel.y, a_velocity.z + vel.z);
        }

        [Restores(S3, "SetStatePosition")]
        public static void Sod3_SetStatePosition(SODSolverV3 self, Vector3 a_position) => SODSolverV3.__f_stateEval(self) = a_position;

        // ---------------- TransformAnim and the Anim_* constructors ----------------
        [Restores("TransformAnim", ".ctor")]
        public static void TransformAnim_Ctor(TransformAnim self) => self.m_isAnimEnabled = true;

        [Restores("TransformAnim", "InitInternal")]
        public static void TransformAnim_InitInternal(TransformAnim self) { }

        [Restores("Anim_InteractJiggle", ".ctor")]
        public static void InteractJiggle_Ctor(Anim_InteractJiggle self) {
            self.m_transSpeed = 1f;
            self.m_noiseSpeed = 1f;
            self.m_isAnimEnabled = true;
        }

        [Restores("Anim_Position", ".ctor")]
        public static void Position_Ctor(Anim_Position self) {
            self.m_postTransformVector = true;
            self.m_isAnimEnabled = true;
        }

        [Restores("Anim_Position/MoveGroup", ".ctor")]
        public static void MoveGroup_Ctor(Anim_Position.MoveGroup self) {
            self.moveWeight = Vector3.one;
            self.curveSpeed = 1f;
        }

        [Restores("Anim_Rotate", ".ctor")]
        public static void Rotate_Ctor(Anim_Rotate self) => self.m_isAnimEnabled = true;

        [Restores("Anim_Rotate/RotateGroup", ".ctor")]
        public static void RotateGroup_Ctor(Anim_Rotate.RotateGroup self) {
            self.curveSpeed = 1f;
            self.noiseSpeed = 1f;
        }

        [Restores("Anim_Scale", ".ctor")]
        public static void Scale_Ctor(Anim_Scale self) => self.m_isAnimEnabled = true;

        [Restores("Anim_Scale/ScaleGroup", ".ctor")]
        public static void ScaleGroup_Ctor(Anim_Scale.ScaleGroup self) {
            self.scaleWeight = Vector3.one;
            self.curveSpeed = 1f;
        }

        // ---------------- Anim_LockRelativeRotation ----------------
        const string LR = "Anim_LockRelativeRotation";

        [Restores(LR, ".ctor")]
        public static void LockRel_Ctor(Anim_LockRelativeRotation self) => self.m_isAnimEnabled = true;

        [Restores(LR, "OnSetBindsInternal")]
        public static void LockRel_OnSetBindsInternal(Anim_LockRelativeRotation self, bool a_isFreshlyCreated) { }

        [Restores(LR, "OnClearBindsInternal")]
        public static void LockRel_OnClearBindsInternal(Anim_LockRelativeRotation self) { }

        // LookRotation(globalExact, globalApprox) * Inverse(LookRotation(localExact, localApprox))
        [Restores(LR, "GeneralizedLookRotation")]
        public static Quaternion LockRel_GeneralizedLookRotation(Anim_LockRelativeRotation self, Vector3 localExactAxis, Vector3 globalExactAxis, Vector3 localApproximateAxis, Vector3 globalApproximateAxis) {
            Quaternion local = Quaternion.Inverse(Quaternion.LookRotation(localExactAxis, localApproximateAxis));
            Quaternion global = Quaternion.LookRotation(globalExactAxis, globalApproximateAxis);
            return global * local;
        }

        [Restores(LR, "LateUpdate")]
        public static void LockRel_LateUpdate(Anim_LockRelativeRotation self) {
            if (!self.m_isAnimEnabled) return;
            Transform trs = self.transform;
            Vector3 parentRight = self.transform.parent.right;
            trs.rotation = self.GeneralizedLookRotation(Vector3.up, Vector3.up, Vector3.right, parentRight);
        }

        // ---------------- JigRig_LockRotation ----------------
        const string JL = "JigRig_LockRotation";

        [Restores(JL, ".ctor")]
        public static void LockRot_Ctor(JigRig_LockRotation self) => self.m_resetsOnEnable = true;

        [Restores(JL, "InitInternal")]
        public static void LockRot_InitInternal(JigRig_LockRotation self) => self.Apply();

        [Restores(JL, "TickRigInternal")]
        public static void LockRot_TickRigInternal(JigRig_LockRotation self, float deltaTime) => self.Apply();

        [Restores(JL, "ResetRigInternal")]
        public static void LockRot_ResetRigInternal(JigRig_LockRotation self) => self.Apply();

        [Restores(JL, "Apply")]
        public static void LockRot_Apply(JigRig_LockRotation self) {
            Transform trs = self.transform;
            Vector3 parentRight = self.transform.parent.right;
            trs.rotation = self.GeneralizedLookRotation(Vector3.up, Vector3.up, Vector3.right, parentRight);
        }

        [Restores(JL, "GeneralizedLookRotation")]
        public static Quaternion LockRot_GeneralizedLookRotation(JigRig_LockRotation self, Vector3 localExactAxis, Vector3 globalExactAxis, Vector3 localApproximateAxis, Vector3 globalApproximateAxis) {
            Quaternion local = Quaternion.Inverse(Quaternion.LookRotation(localExactAxis, localApproximateAxis));
            Quaternion global = Quaternion.LookRotation(globalExactAxis, globalApproximateAxis);
            return global * local;
        }

        // ---------------- Anim_TargetTransform ----------------
        const string TT = "Anim_TargetTransform";

        [Restores(TT, ".ctor")]
        public static void Target_Ctor(Anim_TargetTransform self) {
            self.m_localPos = Vector3.zero;
            self.m_localRot = Vector3.zero;
            self.m_localScale = Vector3.one;
            self.m_animTime = 1f;
            self.m_isAnimEnabled = true;
        }

        [Restores(TT, "Start")]
        public static void Target_Start(Anim_TargetTransform self) {
            if (self.m_managedType == TransformAnim.ManagedType.MonoBehaviour) self.InitMe();
        }

        [Restores(TT, "InitMe")]
        public static void Target_InitMe(Anim_TargetTransform self) {
            self.m_basePos = self.transform.localPosition;
            self.m_baseRot = self.transform.localRotation;
            self.m_baseScale = self.transform.localScale;
            self.m_evalLocalRot = self.m_baseRot * Quaternion.Euler(self.m_localRot);
        }

        [Restores(TT, "OnSetBindsInternal")]
        public static void Target_OnSetBindsInternal(Anim_TargetTransform self, bool a_isFreshlyCreated) { }

        [Restores(TT, "OnClearBindsInternal")]
        public static void Target_OnClearBindsInternal(Anim_TargetTransform self) { }

        [Restores(TT, "InitInternal")]
        public static void Target_InitInternal(Anim_TargetTransform self) => self.InitMe();

        [Restores(TT, "Update")]
        public static void Target_Update(Anim_TargetTransform self) {
            float delta = self.m_useUnscaledTime ? Time.AppTime_LastUnscaledDelta : Time.AppTime_LastDelta;
            float step = delta / self.m_animTime;
            float interp = self.m_isAnimEnabled ? self.m_interp + step : self.m_interp - step;
            self.m_interp = interp;
            self.m_interp = Mathf.Clamp01(interp);

            Transform trs = self.transform;
            float t = self.m_interp;
            Vector3 lp = self.m_localPos;
            Vector3 bp = self.m_basePos;
            trs.localPosition = new Vector3(t * lp.x + bp.x, t * lp.y + bp.y, t * lp.z + bp.z);

            trs = self.transform;
            trs.localRotation = Quaternion.Lerp(self.m_baseRot, self.m_evalLocalRot, self.m_interp);

            Vector3 ls = self.m_localScale;
            Vector3 one = Vector3.one;
            float c = Mathf.Clamp01(self.m_interp);
            Vector3 bs = self.m_baseScale;
            trs = self.transform;
            trs.localScale = new Vector3(
                ((ls.x - one.x) * c + one.x) * bs.x,
                ((ls.y - one.y) * c + one.y) * bs.y,
                ((ls.z - one.z) * c + one.z) * bs.z);
        }

        // ---------------- BodyModEffect_Scaler ----------------
        const string SC = "BodyModEffect_Scaler";

        [Restores(SC, "Awake")]
        public static void Scaler_Awake(BodyModEffect_Scaler self) => self.m_cachedScale = self.transform.localScale;

        [Restores(SC, "BeginScaleUp")]
        public static void Scaler_BeginScaleUp(BodyModEffect_Scaler self, BodyModEffect_Scaler.ScalerSettings a_settingsIn) {
            self.m_settings = a_settingsIn;
            self.timer = 1f;
            self.m_scalerState = BodyModEffect_Scaler.ScalerState.SCALE_UP;
        }

        [Restores(SC, "BeginScaleDownAndRemove")]
        public static void Scaler_BeginScaleDownAndRemove(BodyModEffect_Scaler self) {
            self.timer = 1f;
            self.m_scalerState = BodyModEffect_Scaler.ScalerState.SCALE_DOWN_AND_REMOVE;
        }

        [Restores(SC, "LateUpdate")]
        public static void Scaler_LateUpdate(BodyModEffect_Scaler self) {
            switch (self.m_scalerState) {
                case BodyModEffect_Scaler.ScalerState.INIT:
                    return;
                case BodyModEffect_Scaler.ScalerState.SCALE_UP: {
                    float timer = self.timer;
                    self.timer = timer - Time.AppTime_LastDelta / self.m_settings.m_transitionUpTime;
                    self.EvalState(self.m_settings.m_transitionUpCurve);
                    if (0f >= self.timer) self.m_scalerState = BodyModEffect_Scaler.ScalerState.HOLD;
                    return;
                }
                case BodyModEffect_Scaler.ScalerState.HOLD: {
                    Transform trs = self.transform;
                    float amount = self.m_settings.m_scaleAmount;
                    Vector3 cached = self.m_cachedScale;
                    trs.localScale = new Vector3(amount * cached.x, amount * cached.y, amount * cached.z);
                    return;
                }
                case BodyModEffect_Scaler.ScalerState.SCALE_DOWN_AND_REMOVE: {
                    float timer = self.timer;
                    self.timer = timer - Time.AppTime_LastDelta / self.m_settings.m_transitionDownTime;
                    self.EvalState(self.m_settings.m_transitionDownCurve);
                    if (0f >= self.timer) self.Clear();
                    return;
                }
            }
        }

        [Restores(SC, "EvalState")]
        public static void Scaler_EvalState(BodyModEffect_Scaler self, AnimationCurve a_curve) {
            float t = Mathf.Clamp01(self.timer);
            float eval = a_curve.Evaluate(1f - t);
            Transform trs = self.transform;
            float amount = self.m_settings.m_scaleAmount;
            eval = Mathf.Clamp01(eval);
            Vector3 cached = self.m_cachedScale;
            float scale = (amount - 1f) * eval + 1f;
            trs.localScale = new Vector3(scale * cached.x, scale * cached.y, scale * cached.z);
        }

        // ---------------- RetainRotationOrientation ----------------
        const string RR = "RetainRotationOrientation";

        [Restores(RR, "Start")]
        public static void Retain_Start(RetainRotationOrientation self) => self.baseRotation = Quaternion.Euler(self.m_eulerRotation);

        [Restores(RR, "LateUpdate")]
        public static void Retain_LateUpdate(RetainRotationOrientation self) => self.transform.rotation = self.baseRotation;

        // ---------------- SimpleSnakeyBoneFollow ----------------
        const string SN = "SimpleSnakeyBoneFollow";

        [Restores(SN, ".ctor")]
        public static void Snakey_Ctor(SimpleSnakeyBoneFollow self) => self.interpRate = 1f;

        [Restores(SN, "OnSetBindsInternal")]
        public static void Snakey_OnSetBindsInternal(SimpleSnakeyBoneFollow self, bool a_isFreshlyCreated) => self.m_previous = self.target.rotation;

        [Restores(SN, "OnClearBindsInternal")]
        public static void Snakey_OnClearBindsInternal(SimpleSnakeyBoneFollow self) { }

        [Restores(SN, "LateUpdate")]
        public static void Snakey_LateUpdate(SimpleSnakeyBoneFollow self) {
            Quaternion previous = self.m_previous;
            Quaternion targetRot = self.target.rotation;
            float rate = self.interpRate;
            float t = 1f - Mathf.Exp(-rate * Time.AppTime_LastDelta);
            self.m_previous = Quaternion.Slerp(previous, targetRot, t);
            self.transform.rotation = self.m_previous;
        }

        // ---------------- SMB_RandomId ----------------
        const string RI = "SMB_RandomId";

        [Restores(RI, ".ctor")]
        public static void RandomId_Ctor(SMB_RandomId self) {
            self.paramName = "IncidentalAnimId";
            self.ids = new int[] { 0, 1, 2, 3 };
        }

        [Restores(RI, "OnStateEnter")]
        public static void RandomId_OnStateEnter(SMB_RandomId self, Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
            int value;
            if (self.ids.Length == 0) {
                value = 0;
            }
            else {
                int index = UnityEngine.Random.Range(0, self.ids.Length);
                if (self.bAvoidIndexRepeats && index == self.lastSetIndex) index = (index + 1) % self.ids.Length;
                self.lastSetIndex = index;
                value = self.ids[index];
            }
            animator.SetInteger(self.paramName, value);
        }

        // ---------------- SpringCollider ----------------
        [Restores("SpringCollider", ".ctor")]
        public static void Collider_Ctor(SpringCollider self) => self.radius = 0.5f;

        [Restores("SpringCollider", "GetColliderPos")]
        public static Vector3 Collider_GetColliderPos(SpringCollider self) => self.transform.position;

        // ---------------- JigRig_SODFollower ----------------
        const string SF = "JigRig_SODFollower";

        [Restores(SF, ".ctor")]
        public static void Follower_Ctor(JigRig_SODFollower self) => self.m_resetsOnEnable = true;

        // native inlines the SODSolverV3(SODParams, Vector3) constructor
        [Restores(SF, "InitInternal")]
        public static void Follower_InitInternal(JigRig_SODFollower self) {
            if (!self.m_worldSpace) {
                Transform anchor = self.m_anchorTransform;
                Vector3 pos = self.transform.position;
                self.m_anchorRelativePos = anchor.InverseTransformPoint(pos);
            }
            else {
                Vector3 pos = self.transform.position;
                Vector3 anchorPos = self.m_anchorTransform.position;
                self.m_anchorRelativePos = new Vector3(pos.x - anchorPos.x, pos.y - anchorPos.y, pos.z - anchorPos.z);
            }
            SODParams sodParams = self.m_SODParams;
            Vector3 start = self.transform.position;
            SODSolverV3 solver = new SODSolverV3(sodParams, start);
            self.m_sodSolver = solver;
        }

        // native inlines SODSolverV3.AddVelocity and SetStatePosition
        [Restores(SF, "TickRigInternal")]
        public static void Follower_TickRigInternal(JigRig_SODFollower self, float deltaTime) {
            Vector3 target = self.RelativeToWorldPos();
            SODSolverV3 solver = self.m_sodSolver;
            float gravity = self.m_gravity * deltaTime;
            Vector3 down = Vector3.down;
            Vector3 vel = SODSolverV3.__f_stateVel(solver);
            SODSolverV3.__f_stateVel(solver) = new Vector3(vel.x + down.x * gravity, vel.y + down.y * gravity, vel.z + down.z * gravity);

            Vector3 pos = self.m_sodSolver.Evaluate(deltaTime, target);
            if (self.m_keepMaxDistance) {
                Vector3 anchorPos = self.m_anchorTransform.position;
                float dx = pos.x - anchorPos.x;
                float dy = pos.y - anchorPos.y;
                float dz = pos.z - anchorPos.z;
                float sqr = dy * dy + dx * dx + dz * dz;
                float max = self.m_maxDistance;
                if (sqr > max * max) {
                    float dist = Mathf.Sqrt(sqr);
                    pos = new Vector3(
                        (pos.x - anchorPos.x) / dist + anchorPos.x,
                        (pos.y - anchorPos.y) / dist + anchorPos.y,
                        (pos.z - anchorPos.z) / dist + anchorPos.z);
                    SODSolverV3.__f_stateEval(self.m_sodSolver) = pos;
                }
            }
            self.transform.position = pos;
        }

        [Restores(SF, "RelativeToWorldPos")]
        public static Vector3 Follower_RelativeToWorldPos(JigRig_SODFollower self) {
            Transform anchor = self.m_anchorTransform;
            if (self.m_worldSpace) {
                Vector3 anchorPos = anchor.position;
                Vector3 rel = self.m_anchorRelativePos;
                return new Vector3(anchorPos.x + rel.x, anchorPos.y + rel.y, anchorPos.z + rel.z);
            }
            return anchor.TransformPoint(self.m_anchorRelativePos);
        }

        // native inlines SODSolverV3.Reset(pos, true)
        [Restores(SF, "ResetRigInternal")]
        public static void Follower_ResetRigInternal(JigRig_SODFollower self) {
            if (!self.m_isPostInit) return;
            SODSolverV3 solver = self.m_sodSolver;
            Vector3 pos = self.RelativeToWorldPos();
            SODSolverV3.__f_statePrev(solver) = pos;
            SODSolverV3.__f_stateEval(solver) = pos;
            SODSolverV3.__f_stateVel(solver) = Vector3.zero;
        }
    }
}
