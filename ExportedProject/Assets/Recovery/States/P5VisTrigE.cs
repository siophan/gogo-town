using System;
using Animancer;
using Core.Actors.Modules;
using Core.Audio;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;
using MoveC = Core.Actors.Modules.MoveableModule.Component;

namespace GGT.Recovery.States {
    // par5 (vistrig): destruction debris, vehicle tricks / sub mover, groffle ride and fish shadow visuals.
    // Translated from native code.
    public static class P5VisTrigE {
        // ================= VisDestructionElements =================
        const string VDE = "VisDestructionElements";

        [Restores(VDE, ".cctor")]
        public static void VDE_Cctor() {
            VisDestructionElements.s_lifeRange = new Vector2(0.25f, 0.5f);
            VisDestructionElements.s_distToTime = 0.2f;
            VisDestructionElements.s_arcHeightByDistRange = new Vector2(2f, 6.5f);
            VisDestructionElements.s_decayMoveDown = 0.3f;
        }

        [Restores(VDE, "BeginDestruction")]
        public static void VDE_BeginDestruction(VisDestructionElements self, GenericPooling.PoolObject a_selfPoolObject) {
            self.m_selfPoolObject = a_selfPoolObject;
            if (!self.m_postCache) {
                for (int i = 0; i < self.m_elements.Length; i++) {
                    VisDestructionElements.DestructionElement e = self.m_elements[i];
                    e.m_cachePos = e.m_visualObj.localPosition;
                    e.m_cacheRot = e.m_visualObj.localRotation;
                    e.m_cacheScale = e.m_visualObj.localScale;
                }
                self.m_postCache = true;
            }
            self.m_globalTimer = 0f;
            for (int i = 0; i < self.m_elements.Length; i++) {
                VisDestructionElements.DestructionElement e = self.m_elements[i];
                e.m_visualObj.localPosition = e.m_cachePos;
                e.m_visualObj.localRotation = e.m_cacheRot;
                e.m_visualObj.localScale = e.m_cacheScale;
                e.m_startPos = e.m_visualObj.position;
                e.m_startRot = e.m_visualObj.rotation;
                float dist = Vector3.Distance(e.m_startPos, e.m_targetDest.position);
                Vector3 mid = (e.m_startPos + e.m_targetDest.position) * 0.5f;
                e.m_midPos = mid + Vector3.up * (UnityEngine.Random.Range(VisDestructionElements.s_arcHeightByDistRange.x,
                                                                         VisDestructionElements.s_arcHeightByDistRange.y) * dist);
                e.m_interpSpeed = dist * VisDestructionElements.s_distToTime;
                e.m_interpSpeed = 1f / (UnityEngine.Random.Range(VisDestructionElements.s_lifeRange.x,
                                                                 VisDestructionElements.s_lifeRange.y) + e.m_interpSpeed);
                e.m_alpha = 0f;
            }
        }

        [Restores(VDE, "EndDestruction")]
        public static void VDE_EndDestruction(VisDestructionElements self) {
            self.m_selfPoolObject.ReturnToPool(true);
            self.m_selfPoolObject = null;
        }

        // Phase 1: every piece arcs (quadratic bezier) to its destination. Phase 2: all pieces shrink and sink,
        // then the object returns itself to its pool.
        [Restores(VDE, "Update")]
        public static void VDE_Update(VisDestructionElements self) {
            bool allArrived = true;
            VisDestructionElements.DestructionElement[] elements = self.m_elements;
            for (int i = 0; i < elements.Length; i++) {
                VisDestructionElements.DestructionElement e = elements[i];
                if (!(1f > e.m_alpha)) continue;
                e.m_alpha += SingletonManager<TimeManager>.Instance.AppTime_LastDelta * e.m_interpSpeed;
                float t = Mathf.Clamp01(e.m_alpha);
                Vector3 start = e.m_startPos;
                Vector3 mid = e.m_midPos;
                Transform visual = e.m_visualObj;
                Vector3 dest = e.m_targetDest.position;
                // Inlined BaseExtensions.QuadraticLerp(start, mid, dest, t).
                float inv = 1f - t;
                float w0 = inv * inv;
                float w1 = (inv + inv) * t;
                float w2 = t * t;
                visual.position = new Vector3(
                    mid.x * w1 + start.x * w0 + dest.x * w2,
                    mid.y * w1 + start.y * w0 + dest.y * w2,
                    mid.z * w1 + start.z * w0 + dest.z * w2);
                e.m_visualObj.rotation = Quaternion.Slerp(e.m_startRot, e.m_targetDest.rotation, t);
                allArrived = false;
            }
            if (!allArrived) return;
            self.m_globalTimer += SingletonManager<TimeManager>.Instance.AppTime_LastDelta / self.m_decayTime;
            if (self.m_globalTimer >= 1f) {
                // Inlined EndDestruction.
                self.m_selfPoolObject.ReturnToPool(true);
                self.m_selfPoolObject = null;
                return;
            }
            elements = self.m_elements;
            for (int i = 0; i < elements.Length; i++) {
                VisDestructionElements.DestructionElement e = elements[i];
                float cubed = self.m_globalTimer * self.m_globalTimer * self.m_globalTimer;
                e.m_visualObj.localScale = Vector3.Lerp(e.m_cacheScale, Vector3.one * 0.0001f, self.m_globalTimer);
                e.m_visualObj.position = Vector3.Lerp(e.m_targetDest.position,
                    e.m_targetDest.position - Vector3.up * VisDestructionElements.s_decayMoveDown, cubed);
            }
        }

        // ================= VehicleTrick_Animated =================
        const string VTA = "VehicleTrick_Animated";

        [Restores(VTA, "InvokeTrick")]
        public static bool VTA_InvokeTrick(VehicleTrick_Animated self, ActorVisual_Vehicle a_vehicleRef, out bool a_interruptSkid, out bool a_detachIK) {
            if (self.m_trickObjectAnimation == null || self.m_trickInfo == null || self.m_trickInfo.Length == 0) {
                a_interruptSkid = false;
                a_detachIK = false;
                return false;
            }
            // Inlined ArrayExtensions.Random(m_trickInfo).
            VehicleTrick_Animated.TrickInfo[] infos = self.m_trickInfo;
            VehicleTrick_Animated.TrickInfo picked = default;
            if (infos != null && infos.Length != 0) picked = infos[Rando.global.Next(infos.Length)];
            self.m_activeTrickInfo = picked;
            VehicleTrick_Animated.TrickInfo info = self.m_activeTrickInfo.Value;
            self.m_trickAnimState = self.m_trickObjectAnimation.PlayQueued(info.m_animClip.name, QueueMode.PlayNow, PlayMode.StopAll);
            if (info.m_audio != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, info.m_audio, true, false);
            a_interruptSkid = info.m_interruptSkid;
            a_detachIK = info.m_detachIK;
            return true;
        }

        [Restores(VTA, "IsTrickActive")]
        public static bool VTA_IsTrickActive(VehicleTrick_Animated self) => self.m_activeTrickInfo.HasValue;

        // Rewinds the trick animation to its first frame, then forgets the trick.
        [Restores(VTA, "ClearTrick")]
        public static void VTA_ClearTrick(VehicleTrick_Animated self) {
            if (self.m_trickAnimState != null) {
                self.m_trickAnimState.weight = 1f;
                self.m_trickAnimState.enabled = true;
                self.m_trickAnimState.normalizedTime = 0f;
                self.m_trickObjectAnimation.Sample();
                self.m_trickAnimState.enabled = false;
            }
            if (self.IsTrickActive())
                self.m_activeTrickInfo.Value.m_animClip.SampleAnimation(self.m_trickObjectAnimation.gameObject, 0f);
            self.m_trickAnimState = null;
            self.m_activeTrickInfo = null;
        }

        [Restores(VTA, "IsEnded")]
        public static bool VTA_IsEnded(VehicleTrick_Animated self) => !self.m_trickObjectAnimation.isPlaying;

        // ================= VehicleTrick_AnimancerInterface =================
        const string VTAI = "VehicleTrick_AnimancerInterface";

        [Restores(VTAI, "InvokeTrick")]
        public static bool VTAI_InvokeTrick(VehicleTrick_AnimancerInterface self, ActorVisual_Vehicle a_vehicleRef, out bool a_interruptSkid, out bool a_detachIK) {
            if (self.m_animancer == null || self.m_animancerTrickInfo == null || self.m_animancerTrickInfo.Length == 0) {
                a_interruptSkid = false;
                a_detachIK = false;
                return false;
            }
            if (self.m_trickLayer == null) self.m_trickLayer = self.m_animancer.Layers[3];
            if (self.m_trickLayer.IsAnyStatePlaying()) {
                a_interruptSkid = false;
                a_detachIK = false;
                return false;
            }
            if (self.m_pickingMode == VehicleTrick_AnimancerInterface.PickingMode.Random) {
                self.m_activeTrickInfo = self.m_animancerTrickInfo.Random();
            } else if (self.m_pickingMode == VehicleTrick_AnimancerInterface.PickingMode.EscalatingVelocityThreshold) {
                // The fastest trick whose velocity threshold the vehicle has reached (the first one as fallback).
                self.m_activeTrickInfo = self.m_animancerTrickInfo[0];
                MoveC move = default;
                Vector3 velocity = MoveC.Components.TryGet(a_vehicleRef.Id, out move) ? move.Velocity : Vector3.zero;
                float sqrSpeed = velocity.sqrMagnitude;
                VehicleTrick_AnimancerInterface.TrickAnimancerInfo[] infos = self.m_animancerTrickInfo;
                for (int i = 0; i < infos.Length; i++) {
                    VehicleTrick_AnimancerInterface.TrickAnimancerInfo candidate = infos[i];
                    if (candidate.m_velocityThreshold * candidate.m_velocityThreshold > sqrSpeed) break;
                    self.m_activeTrickInfo = candidate;
                }
            }
            VehicleTrick_AnimancerInterface.TrickAnimancerInfo info = self.m_activeTrickInfo;
            self.m_trickAnimState = self.m_trickLayer.Play(self.m_trickAnimTransition[info.animTransitionIndex]);
            self.m_trickAnimState.Events.OnEnd = new Action(self.OnActionEnd);
            if (info.m_audio != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, info.m_audio, true, false);
            a_interruptSkid = info.m_interruptSkid;
            a_detachIK = info.m_detachIK;
            return true;
        }

        [Restores(VTAI, "OnActionEnd")]
        public static void VTAI_OnActionEnd(VehicleTrick_AnimancerInterface self) {
            self.m_trickLayer.StartFade(0f, 0.15f);
        }

        [Restores(VTAI, "IsTrickActive")]
        public static bool VTAI_IsTrickActive(VehicleTrick_AnimancerInterface self) => self.m_activeTrickInfo != null;

        [Restores(VTAI, "ClearTrick")]
        public static void VTAI_ClearTrick(VehicleTrick_AnimancerInterface self) {
            if (self.m_trickLayer != null) self.m_trickLayer.Stop();
            if (self.m_trickAnimState != null) self.m_trickAnimState.Stop();
            self.m_trickAnimState = null;
            self.m_activeTrickInfo = null;
            self.m_trickLayer = null;
        }

        [Restores(VTAI, "IsEnded")]
        public static bool VTAI_IsEnded(VehicleTrick_AnimancerInterface self) {
            if (self.m_trickAnimState == null) return true;
            if (self.m_trickAnimState.IsPlaying) return false;
            return !self.m_trickLayer.IsAnyStatePlaying();
        }

        // ================= VehicleSubMove =================
        const string VSM = "VehicleSubMove";

        [Restores(VSM, "OnCodeDrivenBegin")]
        public static void VSM_OnCodeDrivenBegin(VehicleSubMove self) {
            self.m_driving = true;
        }

        [Restores(VSM, "OnCodeDrivenEnd")]
        public static void VSM_OnCodeDrivenEnd(VehicleSubMove self) {
            self.m_driving = false;
        }

        // Eases towards the destination transform while driving, back to the origin transform otherwise.
        [Restores(VSM, "LateUpdate")]
        public static void VSM_LateUpdate(VehicleSubMove self) {
            if (self.m_driving) {
                float t = 1f - Mathf.Exp(-Time.deltaTime * self.m_speedIn);
                self.transform.position = Vector3.Lerp(self.transform.position, self.m_destTransform.position, t);
                self.transform.rotation = Quaternion.Lerp(self.transform.rotation, self.m_destTransform.rotation, t);
            } else {
                float t = 1f - Mathf.Exp(-Time.deltaTime * self.m_speedOut);
                self.transform.position = Vector3.Lerp(self.transform.position, self.m_originTransform.position, t);
                self.transform.rotation = Quaternion.Lerp(self.transform.rotation, self.m_originTransform.rotation, t);
            }
        }

        // ================= GroffleRide =================
        const string GR = "GroffleRide";

        [Restores(GR, ".ctor")]
        public static void GR_Ctor(GroffleRide self) {
            self.speed = 1f;
        }

        [Restores(GR, "OnEnable")]
        public static void GR_OnEnable(GroffleRide self) {
            self.m_timer = 0f;
        }

        [Restores(GR, "OnDisable")]
        public static void GR_OnDisable(GroffleRide self) {
            self.m_timer = 0f;
            self.Evaluate(0f);
        }

        [Restores(GR, "Update")]
        public static void GR_Update(GroffleRide self) => self.Evaluate(Time.deltaTime);

        // Every element swings between its top and bottom markers on a sine wave.
        [Restores(GR, "Evaluate")]
        public static void GR_Evaluate(GroffleRide self, float a_timeDelta) {
            self.m_timer += a_timeDelta;
            float t = Mathf.Sin(self.m_timer * self.speed) * 0.5f + 0.5f;
            for (int i = 0; i < self.m_moveElements.Length; i++) {
                GroffleRide.MoveElement[] elements = self.m_moveElements;
                elements[i].m_target.position = Vector3.Lerp(elements[i].m_top.position, elements[i].m_bottom.position, t);
                elements[i].m_target.rotation = Quaternion.Slerp(elements[i].m_top.rotation, elements[i].m_bottom.rotation, t);
            }
        }

        // ================= FishShadowVisual =================
        const string FSV = "FishShadowVisual";

        [Restores(FSV, ".ctor")]
        public static void FSV_Ctor(FishShadowVisual self) {
            self.m_wanderRadius = 0.75f;
            self.m_rotateSpeed = 16f;
            self.m_moveSpeed = 0.65f;
            self.m_decaySpeed = 0.35f;
        }

        [Restores(FSV, "Awake")]
        public static void FSV_Awake(FishShadowVisual self) {
            self.m_timer = -1f;
            self.m_cachedOrigin = self.transform.localPosition;
        }

        [Restores(FSV, "RerollDest")]
        public static void FSV_RerollDest(FishShadowVisual self) {
            self.m_timer = UnityEngine.Random.Range(1f, 3f);
            self.m_targetPos = self.m_cachedOrigin;
            self.m_targetPos.x += UnityEngine.Random.Range(-self.m_wanderRadius, self.m_wanderRadius);
            self.m_targetPos.z += UnityEngine.Random.Range(-self.m_wanderRadius, self.m_wanderRadius);
        }

        // Wanders around the cached origin: turns towards the current target, accelerates more the better it
        // faces it, and picks a new target on a timer or when close enough.
        [Restores(FSV, "Update")]
        public static void FSV_Update(FishShadowVisual self) {
            float delta = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            if (float.Epsilon >= delta) return;
            self.m_timer -= delta;
            if (0f > self.m_timer) self.RerollDest();
            Vector3 toTarget = self.m_targetPos - self.transform.localPosition;
            Vector3 direction = toTarget.normalized;
            self.transform.localRotation = Quaternion.Lerp(self.transform.localRotation,
                Quaternion.LookRotation(toTarget, Vector3.up), delta * self.m_rotateSpeed);
            self.m_velocity -= self.m_velocity * Mathf.Min(1f, delta * self.m_decaySpeed);
            float moveSpeed = self.m_moveSpeed;
            float facing = Vector3.Dot(direction, self.transform.forward) * 0.4f + 0.6f; // inlined BaseExtensions remap of [-1, 1] to [0.2, 1]
            float accel = facing * facing * moveSpeed;
            self.m_velocity += direction * accel;
            self.transform.localPosition += self.m_velocity * delta;
            if (accel * accel > toTarget.sqrMagnitude) self.RerollDest();
        }
    }
}
