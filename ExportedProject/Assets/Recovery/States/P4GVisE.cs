using System;
using Animancer;
using Core;
using Core.Audio;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using FSM = ExportDroneSequence.ExportSeqFSM;

namespace GGT.Recovery.States {
    // ExportDroneSequence: the export bay drone. STASIS -> DELAY (m_delayLaunchTime) -> FLY_AWAY (m_flyAwayTime, the
    // drone follows the fly-away curves while the bay doors move), repeating the fly-away while requests are pending.
    // ReturnVisual, InternalDeactivate, DisableTicking, SetDroneVisible, EndDroneAudio and SetBayDoorMove are already
    // restored elsewhere. Translated from the native disassembly (objdis).
    public static class P4GVisE {
        const string T = "ExportDroneSequence";

        [Restores(T, ".ctor")]
        public static void Ctor(ExportDroneSequence self) {
            self.m_delayLaunchTime = 2f;
            self.m_flyAwayTime = 8f;
            self.m_droneAudioSloughSpeed = 3f;
        }

        // Native inlines SetState(DELAY, true).
        [Restores(T, "RequestBeginSequence")]
        public static void RequestBeginSequence(ExportDroneSequence self) {
            self.m_requests++;
            if (self.m_currentState == FSM.STASIS || self.m_currentState == FSM.DELAY) self.SetState(FSM.DELAY, true);
        }

        [Restores(T, "EnableTicking")]
        public static void EnableTicking(ExportDroneSequence self) {
            if (self.IsTicking) return;
            UpdateManager updates = UpdateManager.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
            self.IsTicking = true;
        }

        // Native inlines AnimancerComponent.Layers[0], AnimancerLayer.SetMask, SetDroneVisible(true) and BeginDroneAudio.
        [Restores(T, "InternalActivate")]
        public static void InternalActivate(ExportDroneSequence self) {
            if (self.m_droneAnimancer != null) {
                self.m_droneAnimancer.Stop();
                self.m_droneIdleLayer = self.m_droneAnimancer.Layers[0];
                self.m_droneAnimancer.Layers[0].SetMask(self.m_droneMaskNoRotors);
            }
            if (self.m_cachedBayDoorLocalPos == null) {
                self.m_cachedBayDoorLocalPos = new Vector3[self.m_bayDoors.Length];
                for (int i = 0; i < self.m_bayDoors.Length; i++) self.m_cachedBayDoorLocalPos[i] = self.m_bayDoors[i].localPosition;
            }
            self.SetDroneVisible(true);
            self.BeginDroneAudio();
            self.SetBayDoorMove(0f);
            self.m_requests = 0;
            ITransition flyAway = self.m_droneFlyAwayTransition;
            self.m_droneIdleState = self.m_droneIdleLayer.Play(flyAway, flyAway.FadeDuration, flyAway.FadeMode);
        }

        [Restores(T, "SetState")]
        public static void SetState(ExportDroneSequence self, FSM a_stateIn, bool a_isForced) {
            if (!(a_stateIn != self.m_currentState || a_isForced)) return;
            switch (a_stateIn) {
                case FSM.STASIS:
                    self.InternalDeactivate();
                    self.m_timer = 0f;
                    break;
                case FSM.DELAY:
                    self.InternalDeactivate();
                    self.m_timer = self.m_delayLaunchTime;
                    self.EnableTicking();
                    break;
                case FSM.FLY_AWAY:
                    self.m_timer = self.m_flyAwayTime;
                    self.InternalActivate();
                    self.EnableTicking();
                    break;
            }
            self.m_currentState = a_stateIn;
        }

        [Restores(T, "OnLateUpdate")]
        public static void OnLateUpdate(ExportDroneSequence self) {
            self.TickState(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
        }

        // Native inlines SetState and UpdateDroneAudio.
        [Restores(T, "TickState")]
        public static void TickState(ExportDroneSequence self, float a_timeDelta) {
            self.m_timer -= a_timeDelta;
            switch (self.m_currentState) {
                case FSM.STASIS:
                    Log.Error((object)"Error: ticking while in stasis. This should never happen!", null);
                    break;
                case FSM.DELAY:
                    if (0f >= self.m_timer) self.SetState(FSM.FLY_AWAY, false);
                    break;
                case FSM.FLY_AWAY: {
                    if (0f >= self.m_timer) {
                        if (self.m_requests > 0) self.SetState(FSM.FLY_AWAY, true);
                        else self.SetState(FSM.STASIS, false);
                        break;
                    }
                    float t = 1f - self.m_timer / self.m_flyAwayTime;
                    Vector3 localPos = self.m_droneTransform.localPosition;
                    float horizontal = self.m_flyAwayHorizontalMove.Evaluate(t);
                    float vertical = self.m_flyAwayVerticalMove.Evaluate(t);
                    float scale = self.m_flyAwayDroneScaling.Evaluate(t);
                    Vector3 prevPos = self.m_droneTransform.position;
                    self.m_droneTransform.localPosition = new Vector3(horizontal, vertical, localPos.z);
                    self.m_droneTransform.localScale = Vector3.one * scale;
                    self.SetBayDoorMove(t);
                    if (0f >= a_timeDelta) a_timeDelta = 0.01f;
                    float speed = (prevPos - self.m_droneTransform.position).magnitude / a_timeDelta;
                    self.m_droneSmoothVel = Mathf.Lerp(self.m_droneSmoothVel, speed, 1f - Mathf.Exp(-self.m_droneAudioSloughSpeed * a_timeDelta));
                    self.UpdateDroneAudio();
                    break;
                }
            }
        }

        // Native inlines AudioEvent.FadeUp(1f).
        [Restores(T, "BeginDroneAudio")]
        public static void BeginDroneAudio(ExportDroneSequence self) {
            if (self.m_activeDroneLooping != null) {
                SingletonManager<AudioManager>.Instance.TerminateEvent(self.m_activeDroneLooping);
                self.m_activeDroneLooping = null;
            }
            self.m_activeDroneLooping = SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_droneTransform, self.m_droneLoopSound, false, true);
            self.m_activeDroneLooping.FadeUp(1f);
        }

        // Native inlines Mathf.Clamp01, AudioEvent.SetPitchImmediate and SetModVolumeImmediate.
        [Restores(T, "UpdateDroneAudio")]
        public static void UpdateDroneAudio(ExportDroneSequence self) {
            float pitch = self.m_droneSmoothVel * 0.3f;
            if (0f > pitch) pitch = 0f;
            else if (pitch > 1f) pitch = 1f;
            self.m_activeDroneLooping.SetPitchImmediate(pitch * 0.9f + 0.8f);
            float volume = self.m_droneSmoothVel * 0.25f;
            if (0f > volume) volume = 0f;
            else if (volume > 1f) volume = 1f;
            self.m_activeDroneLooping.SetModVolumeImmediate(volume * 0.45f + 0.25f);
        }
    }
}
