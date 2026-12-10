using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using VehicleC = Core.Actors.Modules.VehicleModule.Component;
using MoveC = Core.Actors.Modules.MoveableModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // ActorVisual_Vehicle: bind / return / rectify, driving-state dependencies, per-frame position + late update (wheel turn,
    // wheel spin, tilt), engine audio and one-shot sounds. Translated from the objdis output of
    // Core.Visuals.Types.ActorVisual_Vehicle (ISIL drops the xmm moves). Virtual slots used: 30 SetSampledYPos,
    // 31 AttachIK, 32 DetachIK, 33 UpdatePositionVehicle.
    public static class R8VehVis {
        const string V = "Core.Visuals.Types.ActorVisual_Vehicle";

        // ======================= constructors =======================

        [Restores(V, ".ctor")]
        public static void Ctor(ActorVisual_Vehicle self) {
            self.m_wheelSpinDirAxis = Vector3.back;
            self.m_motorPitchRange = new Vector2(0.7f, 1.4f);
            self.m_tiltInterpSpeed = 15f;
            self.m_prevTrickSalt = -1;
        }

        // Native: s_skidAlignQuat = Internal_FromEulerRad((PI/2, 0, 0)), i.e. Quaternion.Euler(90, 0, 0).
        [Restores(V, ".cctor")]
        public static void Cctor() {
            ActorVisual_Vehicle.s_moothStepSpeed = 15f;
            ActorVisual_Vehicle.s_skidAlignQuat = Quaternion.Euler(90f, 0f, 0f);
        }

        // ======================= bind / return =======================

        // Native does not call base.SetActorBindInternal and ignores a_isFreshlyCreated.
        [Restores(V, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_Vehicle self, bool a_isFreshlyCreated) {
            if (self.m_wheelSpinners != null) {
                self.m_wheelSpinRate = new float[self.m_wheelSpinners.Count];
                for (int i = 0; i < self.m_wheelSpinners.Count; i++)
                    self.m_wheelSpinRate[i] = 360f / (self.m_wheelSpinners[i].m_wheelRadius * 6.2831855f);
            }
            if (!self.m_rotSet) {
                self.m_rotSet = true;
                if (self.m_wheels != null && self.m_wheels.Count > 0) {
                    self.m_leftRotationWheel = new Quaternion[self.m_wheels.Count];
                    self.m_rightRotationWheel = new Quaternion[self.m_wheels.Count];
                    for (int i = 0; i < self.m_wheels.Count; i++) {
                        Quaternion local = self.m_wheels[i].localRotation;
                        self.m_leftRotationWheel[i] = local * Quaternion.Euler(0f, -self.MaxWheelAngle, 0f);
                        self.m_rightRotationWheel[i] = local * Quaternion.Euler(0f, self.MaxWheelAngle, 0f);
                    }
                }
                if (self.m_tiltPivot != null) {
                    Quaternion local = self.m_tiltPivot.localRotation;
                    self.m_leftRotationTilt = local * Quaternion.Euler(0f, 0f, self.MaxTiltAngle);
                    self.m_rightRotationTilt = local * Quaternion.Euler(0f, 0f, -self.MaxTiltAngle);
                }
            }
            ActorManager am = SingletonManager<ActorManager>.Instance;
            am.m_actors.TryGetValue(self.Id, out Actor actor);
            VehicleC vehicleC = VehicleC.Components.Get(Actor.__f_m_id(actor));
            float rot = self.GetTargetRotationAlpha();
            self.m_currentWheelRotation = rot;
            if (self.m_TiltOnlyWhenMoving && (vehicleC.Brake || !vehicleC.Accelerate)) rot = 0.5f;
            self.m_currentTiltRotation = rot;
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<VehicleC>(self.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnVehicleUpdated));
            self.Skid(false);
            self.ClearTrick();
            self.EndBoost();
            self.m_attachedPassengerIds = new HashSet<int>();
            self.m_attachedDriverId = 0;
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(V, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_Vehicle self) {
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<VehicleC>(self.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnVehicleUpdated));
            self.SetDrivePuffActive(false);
            self.Skid(false);
            self.ClearTrick();
            self.EndBoost();
            self.RemoveEngineAudio();
            self.SetRebindSubscription(false);
        }

        [Restores(V, "RectifyVisualInternal")]
        public static void RectifyVisualInternal(ActorVisual_Vehicle self) => self.UpdateDrivingStateDependencies(true);

        [Restores(V, "OnVehicleUpdated")]
        public static void OnVehicleUpdated(ActorVisual_Vehicle self, int a_actorid) => self.UpdateDrivingStateDependencies(false);

        [Restores(V, "RefreshRebindSubscription")]
        public static void RefreshRebindSubscription(ActorVisual_Vehicle self) {
            if (self.m_attachedDriverId > 0) {
                self.SetRebindSubscription(true);
                return;
            }
            self.SetRebindSubscription(self.m_attachedPassengerIds != null && self.m_attachedPassengerIds.Count > 0);
        }

        [Restores(V, "SetRebindSubscription")]
        public static void SetRebindSubscription(ActorVisual_Vehicle self, bool a_subscribed) {
            if (a_subscribed == self.m_isSubscribedToRebuilds) return;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (a_subscribed)
                visuals.OnActorVisibilityChanged.AddListener(new Action<ActorVisual, bool>(self.OnAttachedActorRebound));
            else
                visuals.OnActorVisibilityChanged.RemoveListener(new Action<ActorVisual, bool>(self.OnAttachedActorRebound));
            self.m_isSubscribedToRebuilds = a_subscribed;
        }

        [Restores(V, "SetDrivePuffActive")]
        public static void SetDrivePuffActive(ActorVisual_Vehicle self, bool a_footPuffActive) {
            if (self.m_drivePuffParticles == null) return;
            if (a_footPuffActive) {
                if (!self.m_drivePuffParticles.isPlaying) self.m_drivePuffParticles.Play(true);
            } else if (self.m_drivePuffParticles.isPlaying) {
                self.m_drivePuffParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // ======================= IK =======================

        [Restores(V, "UpdateIK")]
        public static int UpdateIK(ActorVisual_Vehicle self, int a_driverId, ref VehicleC a_vehicleC, ActorVisuals a_actorVisuals,
            InverseKinematicsTarget a_lHand, InverseKinematicsTarget a_rHand, InverseKinematicsTarget a_lFoot, InverseKinematicsTarget a_rFoot) {
            if (a_driverId <= 0) return 0;
            if (!a_actorVisuals.TryGetVisualForActor(a_driverId, out ActorVisual visual)) return 0;
            ActorVisualHuman human = visual as ActorVisualHuman;
            if (human != null) {
                if (a_lHand != null) human.m_ikLimb_LeftArm.SetIKTarget(a_lHand.m_IKTarget);
                if (a_rHand != null) human.m_ikLimb_RightArm.SetIKTarget(a_rHand.m_IKTarget);
                if (a_lFoot != null) human.m_ikLimb_LeftLeg.SetIKTarget(a_lFoot.m_IKTarget);
                if (a_rFoot != null) human.m_ikLimb_RightLeg.SetIKTarget(a_rFoot.m_IKTarget);
            }
            return a_driverId;
        }

        // Native inlines UpdateIK for each new passenger and RefreshRebindSubscription at the end.
        [Restores(V, "UpdatePassengersIK")]
        public static void UpdatePassengersIK(ActorVisual_Vehicle self, int a_vehicleId) {
            if (!VehicleC.Components.TryGet(a_vehicleId, out VehicleC vehicleC)) return;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            using (ThreadSafeDictionaryPool<int, ActorVisual_Vehicle.PassengerIKInfo>.Get(
                       out Dictionary<int, ActorVisual_Vehicle.PassengerIKInfo> passengers)) {
                Dictionary<int, VehicleModule.PassengerInfo> infos = vehicleC.PassengersActorInfo;
                if (infos != null) {
                    foreach (int passengerId in infos.Keys) {
                        if (passengerId <= 0) continue;
                        Tag tag = vehicleC.GetAttachTag(passengerId);
                        if (!(tag != null)) continue;
                        for (int i = 0; i < self.PassengerIK.Length; i++) {
                            ActorVisual_Vehicle.PassengerIKInfo info = self.PassengerIK[i];
                            if (info.AttachTag == tag) passengers.Add(passengerId, info);
                        }
                    }
                }
                foreach (KeyValuePair<int, ActorVisual_Vehicle.PassengerIKInfo> pair in passengers) {
                    int passengerId = pair.Key;
                    ActorVisual_Vehicle.PassengerIKInfo info = pair.Value;
                    if (self.m_attachedPassengerIds.Contains(passengerId)) continue;
                    self.UpdateIK(passengerId, ref vehicleC, visuals, info.IkTarget_LHand, info.IkTarget_RHand,
                        info.IkTarget_LFoot, info.IkTarget_RFoot);
                    self.m_attachedPassengerIds.Add(passengerId);
                }
                using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                    foreach (int passengerId in self.m_attachedPassengerIds) {
                        if (infos != null && !infos.ContainsKey(passengerId)) removed.Add(passengerId);
                    }
                    foreach (int passengerId in removed) {
                        if (passengerId > 0 && visuals.TryGetVisualForActor(passengerId, out ActorVisual visual)) {
                            ActorVisualHuman human = visual as ActorVisualHuman;
                            if (human != null) human.ClearAllIKTargets();
                        }
                        self.m_attachedPassengerIds.Remove(passengerId);
                    }
                    self.RefreshRebindSubscription();
                }
            }
        }

        [Restores(V, "PushIKToActor")]
        public static void PushIKToActor(ActorVisual_Vehicle self, int a_actorId, ref VehicleC a_vehicleC, ActorVisuals a_visualModule) {
            if (a_actorId <= 0) return;
            if (a_actorId == a_vehicleC.DriverActorId) {
                self.UpdateIK(a_actorId, ref a_vehicleC, a_visualModule, self.m_ikTarget_LHand, self.m_ikTarget_RHand,
                    self.m_ikTarget_LFoot, self.m_ikTarget_RFoot);
                return;
            }
            if (self.PassengerIK == null || self.PassengerIK.Length == 0) return;
            Tag tag = a_vehicleC.GetAttachTag(a_actorId);
            if (tag == null) return;
            for (int i = 0; i < self.PassengerIK.Length; i++) {
                ActorVisual_Vehicle.PassengerIKInfo info = self.PassengerIK[i];
                if (info.AttachTag == tag) {
                    self.UpdateIK(a_actorId, ref a_vehicleC, a_visualModule, info.IkTarget_LHand, info.IkTarget_RHand,
                        info.IkTarget_LFoot, info.IkTarget_RFoot);
                    return;
                }
            }
        }

        // A driver / passenger visual was (re)shown: push the IK targets again.
        [Restores(V, "OnAttachedActorRebound")]
        public static void OnAttachedActorRebound(ActorVisual_Vehicle self, ActorVisual a_visual, bool a_isVisible) {
            if (!a_isVisible) return;
            if (a_visual == null) return;
            if (a_visual == self) return;
            int id = a_visual.Id;
            if (id != self.m_attachedDriverId) {
                if (self.m_attachedPassengerIds == null || !self.m_attachedPassengerIds.Contains(id)) return;
            }
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            self.PushIKToActor(id, ref vehicleC, visuals);
        }

        [Restores(V, "GetVehicleVelocity")]
        public static Vector3 GetVehicleVelocity(ActorVisual_Vehicle self) {
            if (MoveC.Components.TryGet(self.Id, out MoveC moveC)) return moveC.Velocity;
            return Vector3.zero;
        }

        [Restores(V, "AttachIK")]
        public static void AttachIK(ActorVisual_Vehicle self, int a_vehicleId) {
            if (VehicleC.Components.TryGet(a_vehicleId, out VehicleC vehicleC)) {
                if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
                self.m_attachedDriverId = vehicleC.DriverActorId;
                self.PushIKToActor(vehicleC.DriverActorId, ref vehicleC, visuals);
            }
            self.RefreshRebindSubscription();
        }

        // Native inlines RefreshRebindSubscription.
        [Restores(V, "DetachIK")]
        public static void DetachIK(ActorVisual_Vehicle self) {
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) {
                if (self.m_attachedDriverId > 0 && visuals.TryGetVisualForActor(self.m_attachedDriverId, out ActorVisual visual)) {
                    ActorVisualHuman human = visual as ActorVisualHuman;
                    if (human != null) human.ClearAllIKTargets();
                }
            }
            self.m_attachedDriverId = 0;
            self.RefreshRebindSubscription();
        }

        // ======================= driving state =======================

        [Restores(V, "UpdateDrivingStateDependencies")]
        public static void UpdateDrivingStateDependencies(ActorVisual_Vehicle self, bool a_rectifyForced) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor)) return;
            if (!VehicleC.Components.TryGet(Actor.__f_m_id(actor), out VehicleC vehicleC)) return;
            self.UpdatePassengersIK(self.Id);
            if (!a_rectifyForced) {
                if (self.m_prevBrake != vehicleC.Brake) {
                    if (vehicleC.Brake) self.RequestBrakeSound();
                    self.m_prevBrake = vehicleC.Brake;
                }
                if (self.m_prevIsEngineStarted != vehicleC.IsEngineStarted) {
                    if (vehicleC.IsEngineStarted) {
                        self.RequestOnStartSound();
                        self.RequestRevSound();
                    }
                    self.m_prevIsEngineStarted = vehicleC.IsEngineStarted;
                }
            } else {
                self.m_prevBrake = vehicleC.Brake;
                self.m_prevIsEngineStarted = vehicleC.IsEngineStarted;
            }
            bool isDriving = vehicleC.IsDriving;
            if (!a_rectifyForced && self.m_prevDriving == isDriving) return;
            if (!isDriving) {
                self.SetDrivePuffActive(false);
                self.DetachIK();
                self.Skid(false);
                self.ClearTrick();
                self.EndBoost();
                if (!a_rectifyForced) self.RequestOnDetachSound();
            } else {
                self.SetDrivePuffActive(true);
                self.AttachIK(self.Id);
                if (!a_rectifyForced) self.RequestOnAttachSound();
            }
            self.m_prevDriving = isDriving;
            if (self.isDrivingMonos == null || self.isDrivingMonos.Count <= 0) return;
            foreach (MonoBehaviour mono in self.isDrivingMonos) {
                if (mono is IVehicleVisualStateChange stateChange) {
                    if (a_rectifyForced) stateChange.OnCodeDrivenRectify(isDriving);
                    else if (isDriving) stateChange.OnCodeDrivenBegin();
                    else stateChange.OnCodeDrivenEnd();
                } else {
                    mono.enabled = isDriving;
                }
            }
        }

        // ======================= per-frame position =======================

        // Native does not call base.UpdatePositionInternal.
        [Restores(V, "UpdatePositionInternal")]
        public static void UpdatePositionInternal(ActorVisual_Vehicle self) {
            if (!MoveC.Components.TryGet(self.Id, out MoveC moveC)) {
                self.SetSampledYPos(true);
                return;
            }
            Vector3 pos = self.transform.position;
            float dx = self.m_prevPos.x - pos.x;
            float dz = self.m_prevPos.z - pos.z;
            float diff = Mathf.Sqrt(dx * dx + dz * dz);
            self.m_prevPos = pos;
            self.m_diff = diff;
            self.UpdatePositionVehicle(diff);
            bool boost = moveC.MoveSpeedMultiplier > 1.01f && moveC.Speed > 0f;
            if (NetworkState.IsOnlineCoopClient) {
                if (VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC) && vehicleC.IsDriving
                    && PlayerManager.Instance.IsLocalPlayer(vehicleC.DriverActorId)) {
                    boost = moveC.MoveSpeedMultiplier > 1.01f && moveC.Velocity.sqrMagnitude > 0.001f;
                } else {
                    boost = moveC.IsBoostMode;
                }
            }
            if (boost) {
                if (!self.m_boost) {
                    self.m_boost = true;
                    self.BeginBoost();
                }
            } else if (self.m_boost) {
                self.EndBoost();
            }
        }

        [Restores(V, "UpdatePositionVehicle")]
        public static void UpdatePositionVehicle(ActorVisual_Vehicle self, float a_moveDiff) {
            PosC posC = PosC.Components.Get(self.Id);
            Vector3 local = self.transform.localPosition;
            local.y = GridManager.Instance.SampleFloorHeight(posC.Level, local);
            self.transform.localPosition = local;
            if (self.m_attachedDriverId <= 0) return;
            if (MoveC.Components.TryGet(self.Id, out MoveC moveC))
                self.Skid(moveC.LostTraction && a_moveDiff > 0.005f && !self.IsVisualTrickActive());
            self.OnUpdatePositionVehicle?.Invoke(a_moveDiff);
        }

        // Steering alpha: 0.5 straight, 0/1 at -/+ MaxWheelAngle between the facing and the move input (x/z plane).
        [Restores(V, "GetTargetRotationAlpha")]
        public static float GetTargetRotationAlpha(ActorVisual_Vehicle self) {
            if (!MoveC.Components.TryGet(self.Id, out MoveC moveC)) return 0.5f;
            if (!RotC.Components.TryGet(self.Id, out RotC rotC)) return 0.5f;
            Vector3 input = MoveC.__f_m_moveInput(ref moveC);
            if (input == Vector3.zero) return 0.5f;
            float maxAngle = self.MaxWheelAngle * Mathf.Deg2Rad;
            Vector3 facing = rotC.Rotation.QuaternionToVector3();
            Vector2 a = new Vector2(facing.x, facing.z).normalized;
            Vector2 b = new Vector2(input.x, input.z).normalized;
            float angle = Mathf.Acos(Mathf.Clamp(b.x * a.x + b.y * a.y, -1f, 1f));
            if (b.y * a.x + -a.y * b.x < 0f) angle = -angle;
            return Mathf.Clamp01(0.5f - angle / maxAngle);
        }

        [Restores(V, "GetTiltRotationAlpha")]
        public static float GetTiltRotationAlpha(ActorVisual_Vehicle self, float a_wheelRotationIn, ref VehicleC a_vehicleCompRef) {
            if (self.m_TiltOnlyWhenMoving && (a_vehicleCompRef.Brake || !a_vehicleCompRef.Accelerate)) return 0.5f;
            return a_wheelRotationIn;
        }

        // Native does not call base.DoLateUpdate; UpdateEngineAudio is inlined.
        [Restores(V, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_Vehicle self) {
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor)) return;
            VehicleC vehicleC = VehicleC.Components.Get(Actor.__f_m_id(actor));
            self.UpdateEngineAudio(Time.deltaTime);
            if (!vehicleC.IsDriving) {
                self.ResolveTilt(0.5f, ref vehicleC);
                return;
            }
            if (FluxModule.Component.Components.Has(vehicleC.DriverActorId)) return;
            float target = self.GetTargetRotationAlpha();
            self.m_currentWheelRotation = Mathf.SmoothStep(self.m_currentWheelRotation, target,
                Time.deltaTime * ActorVisual_Vehicle.s_moothStepSpeed);
            if (self.m_wheels != null && self.m_wheels.Count > 0) {
                for (int i = 0; i < self.m_wheels.Count; i++) {
                    Transform wheel = self.m_wheels[i];
                    wheel.localRotation = Quaternion.Lerp(self.m_leftRotationWheel[i], self.m_rightRotationWheel[i],
                        self.m_currentWheelRotation);
                }
            }
            if (self.m_wheelSpinners != null) {
                self.m_wheelSpinRot += self.m_diff;
                if (self.m_wheelSpinRot < 0f) self.m_wheelSpinRot += 360f;
                if (self.m_wheelSpinRot > 360f) self.m_wheelSpinRot -= 360f;
                for (int i = 0; i < self.m_wheelSpinners.Count; i++) {
                    Transform spinner = self.m_wheelSpinners[i].m_wheelTransform;
                    bool turning = self.m_wheels != null && self.m_wheels.Contains(spinner);
                    float amount = turning ? self.m_wheelSpinRot : self.m_diff;
                    spinner.Rotate(self.m_wheelSpinDirAxis, amount * self.m_wheelSpinRate[i], Space.Self);
                }
            }
            self.ResolveTilt(target, ref vehicleC);
            if (vehicleC.DriverActorId > 0 && vehicleC.IsDriving) {
                self.UpdateActiveTrick();
                self.SkidUpwardsFacingFix();
            }
        }

        // ======================= tilt / skid =======================

        // Native inlines GetTiltRotationAlpha and a smoothstep of Clamp01(deltaTime * m_tiltInterpSpeed).
        [Restores(V, "ResolveTilt")]
        public static void ResolveTilt(ActorVisual_Vehicle self, float a_targetRotAlpha, ref VehicleC a_vehicleComp) {
            if (self.m_tiltPivot == null) return;
            float target = self.GetTiltRotationAlpha(a_targetRotAlpha, ref a_vehicleComp);
            float current = self.m_currentTiltRotation;
            float s = Mathf.Clamp01(Time.deltaTime * self.m_tiltInterpSpeed);
            float k = s * -2f * s * s + s * 3f * s;
            self.m_currentTiltRotation = (1f - k) * current + k * target;
            Transform right = self.m_tiltPivotOptionalRight;
            if (right != null) {
                if (self.m_currentTiltRotation < 0.5f) {
                    self.m_tiltPivot.localRotation = Quaternion.Lerp(self.m_leftRotationTilt, self.m_rightRotationTilt,
                        self.m_currentTiltRotation);
                    self.m_tiltPivotOptionalRight.localRotation = Quaternion.Lerp(self.m_leftRotationTilt, self.m_rightRotationTilt, 0.5f);
                } else {
                    self.m_tiltPivot.localRotation = Quaternion.Lerp(self.m_leftRotationTilt, self.m_rightRotationTilt, 0.5f);
                    self.m_tiltPivotOptionalRight.localRotation = Quaternion.Lerp(self.m_leftRotationTilt, self.m_rightRotationTilt,
                        self.m_currentTiltRotation);
                }
            } else {
                self.m_tiltPivot.localRotation = Quaternion.Lerp(self.m_leftRotationTilt, self.m_rightRotationTilt,
                    self.m_currentTiltRotation);
            }
        }

        // Native inlines FadeDownAndRemove(0.34f), Rando.NextFloat, SetPhaseOffset, SetModVolumeImmediate and FadeUp(0.25f).
        [Restores(V, "Skid")]
        public static void Skid(ActorVisual_Vehicle self, bool a_skidEnabled) {
            if (self.m_skidTrailRenderers != null) {
                foreach (TrailRenderer trail in self.m_skidTrailRenderers) trail.emitting = a_skidEnabled;
            }
            if (!a_skidEnabled) {
                if (self.m_skidLoopSound != null) {
                    self.m_skidLoopSound.FadeDownAndRemove(0.34f);
                    self.m_skidLoopSound = null;
                }
                return;
            }
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (vehicleC.Source.m_soundVehicleSkid == null) return;
            if (self.m_skidLoopSound != null) return;
            SoundData sound = vehicleC.Source.m_soundVehicleSkid;
            AudioClip clip = sound.GetClip();
            self.m_skidLoopSound = AudioManager.Instance.PlaySoundPositional(self.transform.position, self.transform, clip,
                sound.GetVolume(), sound.GetPitch(), sound.GetDistMul(), false, true);
            self.m_skidLoopSound.SetPhaseOffset(Rando.global.NextFloat(0f, clip.length));
            self.m_skidLoopSound.SetModVolumeImmediate(0.001f);
            self.m_skidLoopSound.FadeUp(0.25f);
        }

        [Restores(V, "SkidUpwardsFacingFix")]
        public static void SkidUpwardsFacingFix(ActorVisual_Vehicle self) {
            foreach (TrailRenderer trail in self.m_skidTrailRenderers)
                trail.transform.rotation = self.RotationTransform.rotation * ActorVisual_Vehicle.s_skidAlignQuat;
        }

        // ======================= boost =======================

        [Restores(V, "BeginBoost")]
        public static void BeginBoost(ActorVisual_Vehicle self) {
            GenericPooling.GetParticleObjectFromPool(VehicleSystem.Instance.m_boostInitFX, self.transform.position,
                Quaternion.identity, true, 1);
            AudioManager.Instance.PlaySoundPositional(self.transform.position, VehicleSystem.Instance.m_boostInitSound, true, false);
            if (self.m_boostFX == null)
                self.m_boostFX = new GenericPooling.PoolObject_Particles[self.m_boostFXOriginTransform.Length];
            for (int i = 0; i < self.m_boostFX.Length; i++) {
                if (self.m_boostFX[i] == null)
                    self.m_boostFX[i] = GenericPooling.GetParticleObjectFromPool(VehicleSystem.Instance.m_boostLoopFX,
                        self.m_boostFXOriginTransform[i], false);
            }
            if (self.m_boostLoopSound == null)
                self.m_boostLoopSound = AudioManager.Instance.PlaySoundPositional(self.transform,
                    VehicleSystem.Instance.m_boostLoopSound, false, true);
        }

        // Native inlines AudioEvent.FadeDownAndRemove(0.25f).
        [Restores(V, "EndBoost")]
        public static void EndBoost(ActorVisual_Vehicle self) {
            self.m_boost = false;
            if (self.m_boostFX != null) {
                for (int i = 0; i < self.m_boostFX.Length; i++) {
                    if (self.m_boostFX[i] != null) {
                        self.m_boostFX[i].ReturnToPool(false);
                        self.m_boostFX[i] = null;
                    }
                }
            }
            if (self.m_boostLoopSound != null) {
                self.m_boostLoopSound.FadeDownAndRemove(0.25f);
                self.m_boostLoopSound = null;
            }
        }

        [Restores(V, "IsBoostVisualActive")]
        public static bool IsBoostVisualActive(ActorVisual_Vehicle self) {
            if (self.m_boostFX == null) return false;
            for (int i = 0; i < self.m_boostFX.Length; i++) {
                if (self.m_boostFX[i] != null) return true;
            }
            return false;
        }

        // ======================= tricks =======================

        [Restores(V, "InvokeTrickVisual")]
        public static void InvokeTrickVisual(ActorVisual_Vehicle self, int salt) {
            bool interruptSkid = false;
            bool detachIK = false;
            if (self.IsVisualTrickActive()) return;
            if (self.m_prevTrickSalt == salt) return;
            if (self.m_vehicleTrickRef == null) return;
            if (!self.m_vehicleTrickRef.InvokeTrick(self, out interruptSkid, out detachIK)) return;
            self.m_prevTrickSalt = salt;
            if (interruptSkid) self.Skid(false);
            if (detachIK) self.DetachIK();
        }

        [Restores(V, "IsVisualTrickActive")]
        public static bool IsVisualTrickActive(ActorVisual_Vehicle self) {
            if (self.m_vehicleTrickRef == null) return false;
            return self.m_vehicleTrickRef.IsTrickActive();
        }

        // Native inlines InvokeTrickVisual.
        [Restores(V, "UpdateActiveTrick")]
        public static void UpdateActiveTrick(ActorVisual_Vehicle self) {
            if (self.IsVisualTrickActive() && self.m_vehicleTrickRef.IsEnded()) {
                self.ClearTrick();
                self.AttachIK(self.Id);
                self.UpdatePassengersIK(self.Id);
                return;
            }
            if (self.IsVisualTrickActive()) return;
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (!(vehicleC.TrickCooldownTimer > 0f)) return;
            self.InvokeTrickVisual(vehicleC.TrickSalt);
        }

        [Restores(V, "ClearTrick")]
        public static void ClearTrick(ActorVisual_Vehicle self) {
            if (self.m_vehicleTrickRef != null) self.m_vehicleTrickRef.ClearTrick();
        }

        // ======================= engine audio =======================

        [Restores(V, "UpdateEngineAudio")]
        public static void UpdateEngineAudio(ActorVisual_Vehicle self, float a_timeDelta) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            switch (VehicleModule.__f_m_engineAudioType(vehicleC.Source)) {
                case VehicleModule.EEngineAudioType.MOTOR: self.MotorEngineAudio(a_timeDelta); break;
                case VehicleModule.EEngineAudioType.VELOCITY: self.VelocityAudio(a_timeDelta); break;
            }
        }

        [Restores(V, "MotorEngineAudio")]
        public static void MotorEngineAudio(ActorVisual_Vehicle self, float a_timeDelta) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            PosC posC = PosC.Components.Get(self.Id);
            if (vehicleC.IsEngineStarted) {
                if (self.m_engineLoopSound == null) {
                    SoundData loop = vehicleC.Source.m_soundVehicleIdleLoop;
                    if (loop != null)
                        self.m_engineLoopSound = AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition,
                            vehicleC.Source.m_soundVehicleIdleLoop, false, true);
                    self.m_revSoundTimer = 0f;
                }
            } else if (self.m_engineLoopSound != null) {
                self.m_engineLoopSound.FadeDownAndRemove(0.25f);
                self.m_engineLoopSound = null;
            }
            float rev = self.m_revSoundTimer;
            if (!vehicleC.Accelerate) rev = a_timeDelta * -1.5f + rev;
            else rev = (rev < 0.7f ? 1.8f : 0.08f) * a_timeDelta + rev;
            self.m_revSoundTimer = rev;
            self.m_revSoundTimer = Mathf.Clamp01(rev);
            if (vehicleC.Accelerate && self.m_revSoundTimer >= 0.999f) self.m_revSoundTimer = 0.7f;
            if (self.m_engineLoopSound == null) return;
            self.m_engineLoopSound.SetPitchImmediate(Mathf.Lerp(self.m_motorPitchRange.x, self.m_motorPitchRange.y,
                self.m_revSoundTimer));
            self.m_engineLoopSound.SetPos(posC.UnityWorldPosition);
            self.m_backfireTimer -= a_timeDelta;
            if (self.m_backfireTimer <= 0f) {
                self.RequestBackfireSound();
                self.m_backfireTimer = UnityEngine.Random.value * 0.1f + 0.2f;
            }
        }

        [Restores(V, "VelocityAudio")]
        public static void VelocityAudio(ActorVisual_Vehicle self, float a_timeDelta) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            PosC posC = PosC.Components.Get(self.Id);
            MoveC moveC = MoveC.Components.Get(self.Id);
            float speed = moveC.Velocity.magnitude;
            MoveableModule src = moveC.Source;
            float ratio = Mathf.Clamp01(speed / Mathf.Min(src.MaxVelocity, src.Acceleration / src.DecaySpeed));
            if (self.m_engineLoopSound == null && ratio > 0.001f) {
                SoundData loop = vehicleC.Source.m_soundVehicleIdleLoop;
                if (loop != null)
                    self.m_engineLoopSound = AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition,
                        vehicleC.Source.m_soundVehicleIdleLoop, false, true);
            } else if (ratio <= 0.001f && self.m_engineLoopSound != null) {
                self.m_engineLoopSound.FadeDownAndRemove(0.05f);
                self.m_engineLoopSound = null;
            }
            self.m_revSoundTimer = Mathf.Clamp01(self.m_revSoundTimer + (vehicleC.Accelerate ? 1.85f : -1.5f) * a_timeDelta);
            if (self.m_engineLoopSound == null) return;
            self.m_engineLoopSound.SetModVolumeImmediate(ratio);
            self.m_engineLoopSound.SetPitchImmediate(Mathf.Lerp(self.m_motorPitchRange.x, self.m_motorPitchRange.y,
                self.m_revSoundTimer));
            self.m_engineLoopSound.SetPos(posC.UnityWorldPosition);
            self.m_backfireTimer -= a_timeDelta;
            if (self.m_backfireTimer <= 0f) {
                self.RequestBackfireSound();
                self.m_backfireTimer = UnityEngine.Random.value * 0.1f + 0.2f;
            }
        }

        // Native inlines AudioEvent.FadeDownAndRemove(0.25f) (m_fadeSpeed = 4, m_IsFadeDirUp = false).
        [Restores(V, "RemoveEngineAudio")]
        public static void RemoveEngineAudio(ActorVisual_Vehicle self) {
            if (self.m_engineLoopSound == null) return;
            self.m_engineLoopSound.FadeDownAndRemove(0.25f);
            self.m_engineLoopSound = null;
        }

        // ======================= one-shot sounds =======================

        [Restores(V, "RequestOnAttachSound")]
        public static void RequestOnAttachSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (vehicleC.Source.m_soundEnterVehicle == null) return;
            if (!PosC.Components.TryGet(self.Id, out PosC posC)) return;
            AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, vehicleC.Source.m_soundEnterVehicle, true, false);
        }

        [Restores(V, "RequestOnStartSound")]
        public static void RequestOnStartSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (!PosC.Components.TryGet(self.Id, out PosC posC)) return;
            if (vehicleC.Source.m_soundVehicleStart == null) return;
            AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, vehicleC.Source.m_soundVehicleStart, true, false);
        }

        [Restores(V, "RequestOnDetachSound")]
        public static void RequestOnDetachSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (vehicleC.Source.m_soundExitVehicle != null && PosC.Components.TryGet(self.Id, out PosC posC))
                AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, vehicleC.Source.m_soundExitVehicle, true, false);
            self.RemoveEngineAudio();
        }

        [Restores(V, "RequestRevSound")]
        public static void RequestRevSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (vehicleC.Source.m_soundVehicleRev == null) return;
            if (!(self.m_revSoundTimer < 0.2f)) return;
            if (!PosC.Components.TryGet(self.Id, out PosC posC)) return;
            AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, vehicleC.Source.m_soundVehicleRev, true, false);
        }

        [Restores(V, "RequestBackfireSound")]
        public static void RequestBackfireSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            if (vehicleC.Source.m_soundVehicleBackfire == null) return;
            if (!PosC.Components.TryGet(self.Id, out PosC posC)) return;
            AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, vehicleC.Source.m_soundVehicleBackfire, false, false);
        }

        // Brake squeal scaled by speed / max speed (only above half speed).
        [Restores(V, "RequestBrakeSound")]
        public static void RequestBrakeSound(ActorVisual_Vehicle self) {
            if (!VehicleC.Components.TryGet(self.Id, out VehicleC vehicleC)) return;
            VehicleModule source = vehicleC.Source;
            if (source.m_soundVehicleBrake == null) return;
            MoveC moveC = MoveC.Components.Get(self.Id);
            PosC posC = PosC.Components.Get(self.Id);
            float speed = moveC.Velocity.magnitude;
            MoveableModule src = moveC.Source;
            float ratio = Mathf.Clamp01(speed / Mathf.Min(src.MaxVelocity, src.Acceleration / src.DecaySpeed));
            if (!(ratio > 0.5f)) return;
            SoundData sound = source.m_soundVehicleBrake;
            AudioManager.Instance.PlaySoundPositional(posC.UnityWorldPosition, null, sound.GetClip(),
                ratio * sound.GetVolume() * ratio, sound.GetPitch() * ((1f - ratio) * 1.5f + 1f), sound.GetDistMul(), true, false);
        }
    }
}
