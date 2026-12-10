using System;
using System.Collections.Generic;
using Animancer;
using Core.Actors.Modules;
using Core.Audio;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MoveC = Core.Actors.Modules.MoveableModule.Component;

namespace GGT.Recovery.States {
    // par5 (vistrig): particle birth/death event components and the animation-curve audio event components.
    // Translated from native code.
    public static class P5VisTrigC {
        // ================= ParticleEventVisTrigger =================
        const string PEV = "ParticleEventVisTrigger";

        [Restores(PEV, ".ctor")]
        public static void PEV_Ctor(ParticleEventVisTrigger self) {
            self.m_customData = new List<Vector4>();
        }

        [Restores(PEV, "OnSetBindsInternal")]
        public static void PEV_OnSetBindsInternal(ParticleEventVisTrigger self, bool a_isFreshlyCreated) {
            self.m_activatedState = false;
            int count = self.m_targetParticleSystem.particleCount;
            self.m_pCount = count;
            self.m_uniqueID = count;
            // Inlined UpdateManager.Add(this, LATE_UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
        }

        [Restores(PEV, "OnClearBindsInternal")]
        public static void PEV_OnClearBindsInternal(ParticleEventVisTrigger self) {
            self.m_pCount = 0;
            self.m_uniqueID = 0;
            self.m_activatedState = false;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
        }

        [Restores(PEV, "OnLateUpdate")]
        public static void PEV_OnLateUpdate(ParticleEventVisTrigger self) {
            self.UpdateParticleIDs(out bool newBirths, out bool newDeaths);
            PEV_Events(self, newBirths, newDeaths); // UpdateParticleEvents, inlined natively
        }

        // Tags every new particle (custom data 2, x == 0) with a running id and reports births / deaths.
        [Restores(PEV, "UpdateParticleIDs")]
        public static void PEV_UpdateParticleIDs(ParticleEventVisTrigger self, out bool a_newBirths, out bool a_newDeaths) {
            int births = 0;
            self.m_targetParticleSystem.GetCustomParticleData(self.m_customData, ParticleSystemCustomData.Custom2);
            for (int i = 0; i < self.m_customData.Count; i++) {
                if (self.m_customData[i].x == 0f) {
                    self.m_customData[i] = new Vector4((float)self.m_uniqueID, 0f, 0f, 0f);
                    self.m_uniqueID++;
                    births++;
                }
            }
            int prevCount = self.m_pCount;
            int count = self.m_targetParticleSystem.particleCount;
            a_newBirths = births > 0;
            a_newDeaths = prevCount + births - count > 0;
            if (a_newBirths)
                self.m_targetParticleSystem.SetCustomParticleData(self.m_customData, ParticleSystemCustomData.Custom2);
        }

        [Restores(PEV, "UpdateParticleEvents")]
        public static void PEV_UpdateParticleEvents(ParticleEventVisTrigger self, bool a_newBirths, bool a_newDeaths) =>
            PEV_Events(self, a_newBirths, a_newDeaths);

        static void PEV_Events(ParticleEventVisTrigger self, bool a_newBirths, bool a_newDeaths) {
            int count = self.m_targetParticleSystem.particleCount;
            bool fire = false;
            switch (self.m_onParticleEvent) {
                case ParticleEventVisTrigger.ParticleEvent.Birth_First:
                    fire = (!self.m_activatedState && self.m_pCount == 0) & a_newBirths;
                    break;
                case ParticleEventVisTrigger.ParticleEvent.Death_First:
                    fire = !self.m_activatedState & a_newDeaths;
                    break;
                case ParticleEventVisTrigger.ParticleEvent.Birth_Per_Particle:
                    fire = a_newBirths;
                    break;
                case ParticleEventVisTrigger.ParticleEvent.Death_Per_Particle:
                    fire = a_newDeaths;
                    break;
            }
            if (fire) {
                self.m_activatedState = true;
                self.TriggerPlay();
            }
            self.m_pCount = count;
            if (count <= 0) {
                self.m_activatedState = false;
                self.m_uniqueID = 0;
            }
        }

        [Restores(PEV, "TriggerPlay")]
        public static void PEV_TriggerPlay(ParticleEventVisTrigger self) {
            VisTrigger[] triggers = self.m_visTriggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
        }

        // ================= ParticleEventMono =================
        const string PEM = "ParticleEventMono";

        [Restores(PEM, ".ctor")]
        public static void PEM_Ctor(ParticleEventMono self) {
            self.m_customData = new List<Vector4>();
        }

        [Restores(PEM, "OnEnable")]
        public static void PEM_OnEnable(ParticleEventMono self) {
            self.m_activatedState = false;
            int count = self.m_targetParticleSystem.particleCount;
            self.m_pCount = count;
            self.m_uniqueID = count;
            // Inlined UpdateManager.Add(this, LATE_UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
        }

        [Restores(PEM, "OnDisable")]
        public static void PEM_OnDisable(ParticleEventMono self) => self.End();

        [Restores(PEM, "OnDestroy")]
        public static void PEM_OnDestroy(ParticleEventMono self) => self.End();

        [Restores(PEM, "End")]
        public static void PEM_End(ParticleEventMono self) {
            self.m_pCount = 0;
            self.m_uniqueID = 0;
            self.m_activatedState = false;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
        }

        [Restores(PEM, "OnLateUpdate")]
        public static void PEM_OnLateUpdate(ParticleEventMono self) {
            self.UpdateParticleIDs(out bool newBirths, out bool newDeaths);
            PEM_Events(self, newBirths, newDeaths); // UpdateParticleEvents, inlined natively
        }

        [Restores(PEM, "UpdateParticleIDs")]
        public static void PEM_UpdateParticleIDs(ParticleEventMono self, out bool a_newBirths, out bool a_newDeaths) {
            int births = 0;
            self.m_targetParticleSystem.GetCustomParticleData(self.m_customData, ParticleSystemCustomData.Custom2);
            for (int i = 0; i < self.m_customData.Count; i++) {
                if (self.m_customData[i].x == 0f) {
                    self.m_customData[i] = new Vector4((float)self.m_uniqueID, 0f, 0f, 0f);
                    self.m_uniqueID++;
                    births++;
                }
            }
            int prevCount = self.m_pCount;
            int count = self.m_targetParticleSystem.particleCount;
            a_newBirths = births > 0;
            a_newDeaths = prevCount + births - count > 0;
            if (a_newBirths)
                self.m_targetParticleSystem.SetCustomParticleData(self.m_customData, ParticleSystemCustomData.Custom2);
        }

        [Restores(PEM, "UpdateParticleEvents")]
        public static void PEM_UpdateParticleEvents(ParticleEventMono self, bool a_newBirths, bool a_newDeaths) =>
            PEM_Events(self, a_newBirths, a_newDeaths);

        static void PEM_Events(ParticleEventMono self, bool a_newBirths, bool a_newDeaths) {
            int count = self.m_targetParticleSystem.particleCount;
            bool fire = false;
            switch (self.m_onParticleEvent) {
                case ParticleEventMono.ParticleEvent.Birth_First:
                    fire = (!self.m_activatedState && self.m_pCount == 0) & a_newBirths;
                    break;
                case ParticleEventMono.ParticleEvent.Death_First:
                    fire = !self.m_activatedState & a_newDeaths;
                    break;
                case ParticleEventMono.ParticleEvent.Birth_Per_Particle:
                    fire = a_newBirths;
                    break;
                case ParticleEventMono.ParticleEvent.Death_Per_Particle:
                    fire = a_newDeaths;
                    break;
            }
            if (fire) {
                self.m_activatedState = true;
                self.TriggerPlay();
            }
            self.m_pCount = count;
            if (count <= 0) {
                self.m_activatedState = false;
                self.m_uniqueID = 0;
            }
        }

        [Restores(PEM, "TriggerPlay")]
        public static void PEM_TriggerPlay(ParticleEventMono self) {
            if (self.m_audioTrigger != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_audioTrigger, true, false);
        }

        // ================= AudioEventsCommon =================
        const string AEC = "AudioEventsCommon";

        [Restores(AEC, ".ctor")]
        public static void AEC_Ctor(AudioEventsCommon self) {
            self.m_footfallDistanceMultiplier = 1f;
            self.prevFootfallPos = 1f;
        }

        [Restores(AEC, "Start")]
        public static void AEC_Start(AudioEventsCommon self) {
            self.m_footPlantWeight = new AnimatedFloat(self.m_animancerRef, "Footstep");
        }

        // A footstep plays whenever the "Footstep" animation curve crosses zero while the character is moving.
        [Restores(AEC, "LateUpdate")]
        public static void AEC_LateUpdate(AudioEventsCommon self) {
            float value = self.m_footPlantWeight.Value;
            if ((0f > self.prevFootfallPos && value > 0f) || (self.prevFootfallPos > 0f && 0f > value)) {
                float speed = self.m_actorVisualRef.m_smoothVelocity.z;
                if (speed > 0.01f) self.PlaySound_Footstep(speed, self.m_footfallDistanceMultiplier);
            }
            self.prevFootfallPos = value;
        }

        [Restores(AEC, "PlaySound_Footstep")]
        public static void AEC_PlaySound_Footstep(AudioEventsCommon self, float moveSpeed, float postDistMul) {
            PosC position = default;
            GridCell cell = default;
            int actorId = self.m_actorVisualRef.Id;
            if (!PosC.Components.TryGet(actorId, out position)) return;
            GridManager grids = SingletonManager<GridManager>.Instance;
            // Inlined LevelPosition.WorldPosition and GridManager.m_indexToGrid[level].
            ref LevelPosition levelPos = ref PosC.__f_m_levelPosition(ref position);
            Vector3 worldPos = LevelPosition.__f_m_localOffsetRotation(ref levelPos) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref levelPos)
                : LevelPosition.__bf_RotatedWorldPosition(ref levelPos);
            GridManager.Grid grid = grids.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return;
            if (!grids.TryGetCellForWorldPosition(grid, worldPos, out cell)) return;
            SoundData_FootFallLibrary library = self.m_actorVisualRef.m_NPCFootFall;
            if (library == null) return;
            SoundData_Random sound;
            switch (cell.Terrain.m_surfaceType) {
                case TerrainType.SurfaceID.Dirt: sound = library.dirtClips; break;
                case TerrainType.SurfaceID.Stone: sound = library.stoneClips; break;
                case TerrainType.SurfaceID.Grass: sound = library.grassClips; break;
                case TerrainType.SurfaceID.Wood: sound = library.woodClips; break;
                case TerrainType.SurfaceID.Sand: sound = library.sandClips; break;
                default: sound = library.genericClips; break;
            }
            float volumeScale = Mathf.Clamp01(moveSpeed * 1.15f + 0.25f);
            float volume = sound.GetVolume() * volumeScale;
            float distScale = Mathf.Clamp01(moveSpeed * 1.25f + 0.5f);
            float distMul = sound.GetDistMul() * distScale * postDistMul;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 unityPos = position.UnityWorldPosition;
            AudioClip clip = sound.GetClip();
            float pitch = sound.GetPitch();
            audio.PlaySoundPositional(unityPos, null, clip, volume, pitch, distMul, true, false);
        }

        // ================= AudioEventsGeneric =================
        const string AEG = "AudioEventsGeneric";

        [Restores(AEG + "/AudioEventHook", ".ctor")]
        public static void AEG_Hook_Ctor(AudioEventsGeneric.AudioEventHook self) {
            self.m_scaleMul = 1f;
        }

        [Restores(AEG, "Start")]
        public static void AEG_Start(AudioEventsGeneric self) {
            for (int i = 0; i < self.m_audioEvents.Length; i++) {
                AudioEventsGeneric.AudioEventHook hook = self.m_audioEvents[i];
                string curveName = hook.m_curveName;
                hook.m_prevValue = 1f;
                hook.m_animFloat = new AnimatedFloat(self.m_animancerRef, curveName);
            }
        }

        // A hook fires when its curve crosses zero downwards (or in either direction unless m_onlyOnDown).
        [Restores(AEG, "LateUpdate")]
        public static void AEG_LateUpdate(AudioEventsGeneric self) {
            AudioEventsGeneric.AudioEventHook[] hooks = self.m_audioEvents;
            MoveC move = default;
            for (int i = 0; i < hooks.Length; i++) {
                AudioEventsGeneric.AudioEventHook hook = hooks[i];
                float value = hook.m_animFloat.Value;
                float prev = hook.m_prevValue;
                if ((prev > 0f && 0f > value) || (!hook.m_onlyOnDown && 0f > prev && value > 0f)) {
                    float weight = 1f;
                    if (hook.m_scaleByMoveVelocity && MoveC.Components.TryGet(self.m_actorVisualRef.Id, out move)) {
                        float speed = move.Velocity.magnitude;
                        MoveableModule source = move.Source;
                        float maxSpeed = Mathf.Min(source.MaxVelocity, source.Acceleration / source.DecaySpeed);
                        weight = Mathf.Clamp01(speed / maxSpeed * hook.m_scaleMul);
                    }
                    self.PlaySound(hook.m_soundData, weight);
                }
                hook.m_prevValue = value;
            }
        }

        [Restores(AEG, "PlaySound")]
        public static void AEG_PlaySound(AudioEventsGeneric self, SoundData sound, float weight) {
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 position = self.transform.position;
            AudioClip clip = sound.GetClip();
            float volume = sound.GetVolume();
            float pitch = sound.GetPitch();
            float distMul = sound.GetDistMul();
            audio.PlaySoundPositional(position, null, clip, volume * weight, pitch, distMul, true, false);
        }

        // ================= SlothOSAudioEvent =================
        [Restores("SlothOSAudioEvent", "EVENT_SlothOSBootJingle")]
        public static void Sloth_EVENT_SlothOSBootJingle(SlothOSAudioEvent self) {
            if (self.m_slothOSBootJingle != null)
                SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_slothOSBootJingle, false, false);
        }
    }
}
