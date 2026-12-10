using System;
using Animancer;
using Core.Audio;
using Core.Calendar;
using Core.GameData;
using Core.ImportExport;
using Core.Managers;
using Core.Sim.Systems;
using Core.Visuals.Types;
using UnityEngine;
using DroneC = Core.ImportExport.ImportDroneModule.Component;
using EDroneState = Core.ImportExport.ImportDroneModule.EDroneState;

namespace GGT.Recovery.States {
    // ActorVisual_ImportDrone: the import delivery drone. Follows the ImportDroneModule state (Waiting: flare on the drop
    // spot, Entering: drone flies in carrying the crate, Dropping: crate falls to the drop spot with its scale curve and
    // impact FX, Exiting: drone flies off), lerping the drone between the configured positions by the state's
    // TimeCounter progress, and drives the looping rotor sound pitch / volume from the drone speed.
    // Translated from ActorVisual_ImportDrone.txt (+ objdis for the float math).
    public static class R8VisMiscImportDrone {
        const string VD = "Core.Visuals.Types.ActorVisual_ImportDrone";

        [Restores(VD, ".ctor")]
        public static void Ctor(ActorVisual_ImportDrone self) {
            self.m_droneAudioSloughSpeed = 3f;
        }

        [Restores(VD, "GetCurrentProgress")]
        public static float GetCurrentProgress(ActorVisual_ImportDrone self, ref DroneC a_droneC) {
            return a_droneC.DroneTimeCounter.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
        }

        // Native does not call base.OnActorBindInternal; it inlines BeginDroneAudio and AnimancerLayer.SetMask.
        [Restores(VD, "OnActorBindInternal")]
        public static void OnActorBindInternal(ActorVisual_ImportDrone self) {
            DroneC droneC = DroneC.Components.Get(self.Id);
            self.m_prevTickedState = (EDroneState)0;
            if ((int)droneC.DroneState >= 4) self.m_shownCrateLandFX = true;
            else self.m_shownCrateLandFX = self.m_crateLandFXTiming <= droneC.DroneTimeCounter.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
            self.BeginDroneAudio();
            self.m_crateRoot.transform.localRotation = Quaternion.identity;
            self.m_flareIsActive = false;
            self.m_droneSmoothVel = 0f;
            Vector3 meshPos = self.m_meshContainer.position;
            self.m_cachedDropStartPos = meshPos + self.m_enterPosition - self.m_estimatedDroneCrateAttachLocalPos;
            if (self.m_droneAnimancer != null) {
                self.m_droneAnimancer.Stop();
                self.m_droneIdleLayer = self.m_droneAnimancer.Layers[0];
                self.m_droneAnimancer.Layers[0].SetMask(self.m_droneMaskNoRotors);
            }
            self.TickVisual(true);
        }

        // Native does not call base.ReturnVisualInternal; it inlines EndDroneAudio.
        [Restores(VD, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_ImportDrone self) {
            if (self.m_activeFlareFX != null) {
                self.m_activeFlareFX.ReturnToPool(true);
                self.m_activeFlareFX = null;
            }
            self.EndDroneAudio();
        }

        [Restores(VD, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_ImportDrone self) => self.TickVisual(false);

        [Restores(VD, "TickVisual")]
        public static void TickVisual(ActorVisual_ImportDrone self, bool a_isInit) {
            DroneC droneC = DroneC.Components.Get(self.Id);
            if (self.m_prevTickedState != droneC.DroneState) self.OnStateChanged(a_isInit);
            self.TickDrone();
            self.TickCrate();
        }

        [Restores(VD, "OnStateChanged")]
        public static void OnStateChanged(ActorVisual_ImportDrone self, bool a_isInit) {
            DroneC droneC = DroneC.Components.Get(self.Id);
            switch ((int)droneC.DroneState) {
                case 1: // Waiting
                    self.m_drone.SetActive(false);
                    self.m_crateRoot.SetActive(false);
                    self.m_crateState_Normal.SetActive(true);
                    self.m_crateState_Damaged.SetActive(false);
                    self.SetFlare(true);
                    break;
                case 2: // Entering
                    self.m_drone.SetActive(true);
                    self.m_crateRoot.SetActive(true);
                    self.m_crateRoot.transform.SetParent(self.m_crateAttchTarget, true);
                    self.m_crateRoot.transform.localPosition = Vector3.zero;
                    self.SetFlare(false);
                    self.PlayDroneAnim(self.m_droneCarryingTransition);
                    break;
                case 3: // Dropping
                    self.m_drone.SetActive(true);
                    self.PlayDroneAnim(self.m_droneWaitingTransition);
                    self.SetCrateDamaged(self.GetCurrentProgress(ref droneC) > self.m_crateLandFXTiming);
                    if ((int)self.m_prevTickedState == 2) self.m_cachedDropStartPos = self.m_crateAttchTarget.position;
                    self.SetFlare(false);
                    self.m_crateRoot.SetActive(true);
                    self.m_crateRoot.transform.SetParent(self.m_meshContainer, true);
                    break;
                case 4: // Exiting
                    if (!a_isInit) self.m_crateDisappearFX.Play(true);
                    self.m_drone.SetActive(true);
                    self.PlayDroneAnim(self.m_droneExitingTransition);
                    self.m_crateRoot.SetActive(false);
                    self.SetFlare(false);
                    if (!self.m_shownCrateLandFX && (int)self.m_prevTickedState == 3) self.PlayCrateImpactFX();
                    break;
            }
            self.m_prevTickedState = droneC.DroneState;
        }

        // Native inlines UpdateDroneAudio.
        [Restores(VD, "TickDrone")]
        public static void TickDrone(ActorVisual_ImportDrone self) {
            DroneC droneC = DroneC.Components.Get(self.Id);
            float progress = droneC.DroneTimeCounter.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
            Vector3 previous = self.m_drone.transform.localPosition;
            switch ((int)droneC.DroneState) {
                case 1: self.m_drone.transform.localPosition = self.m_waitPosition; break;
                case 2: self.m_drone.transform.localPosition = Vector3.LerpUnclamped(self.m_waitPosition, self.m_enterPosition, progress); break;
                case 3: self.m_drone.transform.localPosition = Vector3.LerpUnclamped(self.m_enterPosition, self.m_postDropPosition, progress); break;
                case 4: self.m_drone.transform.localPosition = Vector3.LerpUnclamped(self.m_postDropPosition, self.m_exitPosition, progress); break;
            }
            float deltaTime = Time.deltaTime;
            if (0f >= deltaTime) deltaTime = 0.01f;
            Vector3 current = self.m_drone.transform.localPosition;
            float speed = (previous - current).magnitude / deltaTime;
            float blend = 1f - Mathf.Exp(-self.m_droneAudioSloughSpeed * deltaTime);
            if (0f > blend) blend = 0f;
            else if (blend > 1f) blend = 1f;
            self.m_droneSmoothVel = (speed - self.m_droneSmoothVel) * blend + self.m_droneSmoothVel;
            self.UpdateDroneAudio();
        }

        [Restores(VD, "TickCrate")]
        public static void TickCrate(ActorVisual_ImportDrone self) {
            DroneC droneC = DroneC.Components.Get(self.Id);
            float progress = droneC.DroneTimeCounter.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
            if (SingletonManager<GameDataManager>.Instance == null) throw new NullReferenceException(); // approx: native keeps only this null check
            switch ((int)droneC.DroneState) {
                case 1:
                case 2: {
                    Transform crate = self.m_crateRoot.transform;
                    crate.localPosition = Vector3.zero;
                    self.m_crateRoot.transform.localScale = Vector3.one;
                    self.m_crateRoot.transform.localRotation = Quaternion.identity;
                    break;
                }
                case 3: {
                    Transform crate = self.m_crateRoot.transform;
                    Vector3 start = self.m_cachedDropStartPos;
                    Vector3 dest = self.m_meshContainer.position + self.m_crateDestPosition;
                    float drop = self.m_crateDropCurve.Evaluate(progress);
                    crate.position = (dest - start) * drop + start;
                    float scale = self.m_crateScaleCurve.Evaluate(progress);
                    float side = (1f - scale) * 0.66f + 1f;
                    self.m_crateRoot.transform.localScale = new Vector3(side, scale, side);
                    if (self.m_shownCrateLandFX || !(progress > self.m_crateLandFXTiming)) break;
                    self.PlayCrateImpactFX();
                    self.SetCrateDamaged(true);
                    break;
                }
            }
        }

        [Restores(VD, "PlayCrateImpactFX")]
        public static void PlayCrateImpactFX(ActorVisual_ImportDrone self) {
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            audio.PlaySoundPositional(self.m_meshContainer.transform, self.m_crateDropSound, true, false);
            self.m_shownCrateLandFX = true;
            self.m_crateLandFX.Play(true);
        }

        [Restores(VD, "SetCrateDamaged")]
        public static void SetCrateDamaged(ActorVisual_ImportDrone self, bool a_setDamaged) {
            self.m_crateState_Normal.SetActive(!a_setDamaged);
            self.m_crateState_Damaged.SetActive(a_setDamaged);
        }

        // Native inlines the LightMod code hook setter.
        [Restores(VD, "SetFlare")]
        public static void SetFlare(ActorVisual_ImportDrone self, bool a_isSet) {
            if (self.m_flareIsActive == a_isSet) return;
            LightMod light = self.m_lightModFlareTrigger;
            self.m_flareIsActive = a_isSet;
            if (!a_isSet) {
                light.m_codeHookEnabled = false;
                if (self.m_activeFlareFX == null) return;
                self.m_activeFlareFX.ReturnToPool(false);
                self.m_activeFlareFX = null;
                return;
            }
            light.m_codeHookEnabled = true;
            if (self.m_activeFlareFX != null) {
                self.m_activeFlareFX.ReturnToPool(false);
                self.m_activeFlareFX = null;
            }
            self.m_activeFlareFX = GenericPooling.GetParticleObjectFromPool(self.m_flareFXPrefab, self.m_meshContainer.transform, false);
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            audio.PlaySoundPositional(self.m_meshContainer.transform, self.m_flareSound, true, false);
        }

        [Restores(VD, "PlayDroneAnim")]
        public static void PlayDroneAnim(ActorVisual_ImportDrone self, ITransition a_transIn) {
            AnimancerLayer layer = self.m_droneIdleLayer;
            self.m_droneIdleState = layer.Play(a_transIn, a_transIn.FadeDuration, a_transIn.FadeMode);
        }

        // Native inlines AudioEvent.FadeUp(1f).
        [Restores(VD, "BeginDroneAudio")]
        public static void BeginDroneAudio(ActorVisual_ImportDrone self) {
            if (self.m_activeDroneLooping != null) {
                SingletonManager<AudioManager>.Instance.TerminateEvent(self.m_activeDroneLooping);
                self.m_activeDroneLooping = null;
            }
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            self.m_activeDroneLooping = audio.PlaySoundPositional(self.m_drone.transform, self.m_droneLoopSound, false, true);
            self.m_activeDroneLooping.FadeUp(1f);
        }

        // Native inlines AudioEvent.FadeDownAndRemove(1.5f).
        [Restores(VD, "EndDroneAudio")]
        public static void EndDroneAudio(ActorVisual_ImportDrone self) {
            if (self.m_activeDroneLooping == null) return;
            self.m_activeDroneLooping.FadeDownAndRemove(1.5f);
            self.m_activeDroneLooping = null;
        }

        // Native inlines Mathf.Clamp01, AudioEvent.SetPitchImmediate and SetModVolumeImmediate.
        [Restores(VD, "UpdateDroneAudio")]
        public static void UpdateDroneAudio(ActorVisual_ImportDrone self) {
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
