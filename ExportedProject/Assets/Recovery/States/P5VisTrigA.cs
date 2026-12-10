using System;
using System.Collections.Generic;
using Core.Audio;
using Core.Calendar;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Visuals.Types.Components;
using UnityEngine;

namespace GGT.Recovery.States {
    // par5 (vistrig): VisSequence and the simple VisTrigger_* types (Anim, Light, Wait, Sound, SoundRepeat, Particles).
    // Translated from native code.
    public static class P5VisTrigA {
        // ================= VisTrigger_Anim =================
        const string VTA = "VisTrigger_Anim";

        [Restores(VTA, "OnClearBindsInternal")]
        public static void Anim_OnClearBindsInternal(VisTrigger_Anim self) {
            TransformAnim[] anims = self.m_transformAnims;
            for (int i = 0; i < anims.Length; i++) anims[i].OnClearBindsInternal();
        }

        [Restores(VTA, "OnSetBindsInternal")]
        public static void Anim_OnSetBindsInternal(VisTrigger_Anim self, bool a_isFreshlyCreated) {
            TransformAnim[] anims = self.m_transformAnims;
            for (int i = 0; i < anims.Length; i++) anims[i].OnSetBindsInternal(a_isFreshlyCreated);
        }

        [Restores(VTA, "InitInternal")]
        public static void Anim_InitInternal(VisTrigger_Anim self) {
            TransformAnim[] anims = self.m_transformAnims;
            for (int i = 0; i < anims.Length; i++) anims[i].InitInternal();
        }

        [Restores(VTA, "TriggerPlay")]
        public static void Anim_TriggerPlay(VisTrigger_Anim self, bool a_isRectify) {
            TransformAnim[] anims = self.m_transformAnims;
            for (int i = 0; i < anims.Length; i++) anims[i].TriggerPlay(a_isRectify);
        }

        [Restores(VTA, "TriggerStop")]
        public static void Anim_TriggerStop(VisTrigger_Anim self) {
            TransformAnim[] anims = self.m_transformAnims;
            for (int i = 0; i < anims.Length; i++) anims[i].TriggerStop();
        }

        // ================= VisTrigger_Light =================
        const string VTL = "VisTrigger_Light";

        [Restores(VTL, "OnClearBindsInternal")]
        public static void Light_OnClearBindsInternal(VisTrigger_Light self) { }

        [Restores(VTL, "OnSetBindsInternal")]
        public static void Light_OnSetBindsInternal(VisTrigger_Light self, bool a_isFreshlyCreated) { }

        [Restores(VTL, "TriggerPlay")]
        public static void Light_TriggerPlay(VisTrigger_Light self, bool a_isRectify) {
            LightMod[] mods = self.m_lightModInterfaces;
            for (int i = 0; i < mods.Length; i++) mods[i].m_codeHookEnabled = true;
        }

        [Restores(VTL, "TriggerStop")]
        public static void Light_TriggerStop(VisTrigger_Light self) {
            LightMod[] mods = self.m_lightModInterfaces;
            for (int i = 0; i < mods.Length; i++) mods[i].m_codeHookEnabled = false;
        }

        // ================= VisTrigger_Wait =================
        const string VTW = "VisTrigger_Wait";

        [Restores(VTW, "OnSetBindsInternal")]
        public static void Wait_OnSetBindsInternal(VisTrigger_Wait self, bool a_isFreshlyCreated) {
            // Inlined UpdateManager.Add(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VTW, "OnClearBindsInternal")]
        public static void Wait_OnClearBindsInternal(VisTrigger_Wait self) {
            self.m_timer = -1f;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VTW, "TriggerPlay")]
        public static void Wait_TriggerPlay(VisTrigger_Wait self, bool a_isRectify) {
            if (a_isRectify) {
                self.m_timer = -1f;
                self.PlayAllChildren(a_isRectify);
                return;
            }
            self.m_timer = self.m_waitTime;
        }

        [Restores(VTW, "TriggerStop")]
        public static void Wait_TriggerStop(VisTrigger_Wait self) {
            VisTrigger[] triggers = self.m_triggers;
            self.m_timer = -1f;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerStop();
        }

        // Native ignores the argument: the children are always played with a_isRectify = false.
        [Restores(VTW, "PlayAllChildren")]
        public static void Wait_PlayAllChildren(VisTrigger_Wait self, bool a_isRectify) {
            VisTrigger[] triggers = self.m_triggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
        }

        [Restores(VTW, "StopAllChildren")]
        public static void Wait_StopAllChildren(VisTrigger_Wait self) {
            VisTrigger[] triggers = self.m_triggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerStop();
        }

        [Restores(VTW, "OnUpdate")]
        public static void Wait_OnUpdate(VisTrigger_Wait self) {
            float timer = self.m_timer;
            if (timer > 0f) {
                timer -= SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
                self.m_timer = timer;
                if (!(0f < timer)) self.PlayAllChildren(false);
            }
        }

        // ================= VisSequence =================
        const string VSQ = "VisSequence";

        [Restores(VSQ, "OnSetBindsInternal")]
        public static void Seq_OnSetBindsInternal(VisSequence self, bool a_isFreshlyCreated) {
            if (self.m_prevInWindow == null) self.m_prevInWindow = new bool[self.m_onEnterTimeWindow.Length];
            if (self.m_sequenceType == VisSequence.SequenceType.TIME_WINDOW) {
                // Inlined UpdateManager.Add(this, UPDATE).
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
                self.UpdateWindowStates();
            } else if (self.m_sequenceType == VisSequence.SequenceType.ON_ENABLE_DISABLE) {
                self.TriggerGroupPlay(true);
            }
        }

        [Restores(VSQ, "OnClearBindsInternal")]
        public static void Seq_OnClearBindsInternal(VisSequence self) {
            self.TriggerGroupStop();
            if (self.m_sequenceType == VisSequence.SequenceType.TIME_WINDOW) {
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
            }
        }

        [Restores(VSQ, "OnUpdate")]
        public static void Seq_OnUpdate(VisSequence self) {
            if (!self.UpdateWindowStates()) return;
            if (!self.m_currentTriggered) self.TriggerGroupStop();
            else self.TriggerGroupPlay(false);
        }

        // True when one of the time windows was entered since the last call; m_currentTriggered = inside any window.
        [Restores(VSQ, "UpdateWindowStates")]
        public static bool Seq_UpdateWindowStates(VisSequence self) {
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            if (calendar == null) return false;
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            bool changed = false;
            self.m_currentTriggered = false;
            for (int i = 0; i < self.m_onEnterTimeWindow.Length; i++) {
                bool inWindow = self.m_onEnterTimeWindow[i].IsInTimeWindow(data, time); // approx: inlined TimeWindow.IsInTimeWindow(CalendarData, CalendarTime)
                self.m_currentTriggered = inWindow || self.m_currentTriggered;
                if (inWindow) {
                    if (self.m_prevInWindow[i] != inWindow) changed = true;
                }
                self.m_prevInWindow[i] = inWindow;
            }
            return changed;
        }

        [Restores(VSQ, "TriggerGroupPlay")]
        public static void Seq_TriggerGroupPlay(VisSequence self, bool a_isRectify) {
            VisTrigger[] triggers = self.m_triggers;
            self.m_prevTriggered = true;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(a_isRectify);
        }

        [Restores(VSQ, "TriggerGroupStop")]
        public static void Seq_TriggerGroupStop(VisSequence self) {
            if (!self.m_prevTriggered) return;
            VisTrigger[] triggers = self.m_triggers;
            self.m_prevTriggered = false;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerStop();
        }

        // ================= VisTrigger_Sound =================
        const string VTS = "VisTrigger_Sound";

        [Restores(VTS, ".ctor")]
        public static void Sound_Ctor(VisTrigger_Sound self) {
            self.m_randomTimeMinMax = Vector2.one;
            self.m_timer = float.NaN;
        }

        [Restores(VTS, "OnClearBindsInternal")]
        public static void Sound_OnClearBindsInternal(VisTrigger_Sound self) {
            if (self.m_soundOperation != VisTrigger_Sound.SoundOperation.POSITIONAL_RANDO) return;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VTS, "OnSetBindsInternal")]
        public static void Sound_OnSetBindsInternal(VisTrigger_Sound self, bool a_isFreshlyCreated) {
            if (self.m_soundOperation != VisTrigger_Sound.SoundOperation.POSITIONAL_RANDO) return;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VTS, "TriggerPlay")]
        public static void Sound_TriggerPlay(VisTrigger_Sound self, bool a_isRectify) {
            switch (self.m_soundOperation) {
                case VisTrigger_Sound.SoundOperation.POSITIONAL_BURST:
                    if (!a_isRectify)
                        SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_sound, false, false);
                    break;
                case VisTrigger_Sound.SoundOperation.GLOBAL_BURST:
                    if (!a_isRectify)
                        SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_sound, true, false);
                    break;
                case VisTrigger_Sound.SoundOperation.POSITIONAL_LOOPING: {
                    self.StopLooping(false);
                    AudioManager audio = SingletonManager<AudioManager>.Instance;
                    self.m_loopingAudioRef = audio.PlaySoundPositional(self.transform, self.m_sound, false, true);
                    float fadeIn = self.m_loopFadeInTime;
                    if (fadeIn > 0f) {
                        // Inlined AudioEvent.FadeUp(m_loopFadeInTime).
                        AudioManager.AudioEvent_Positional ev = self.m_loopingAudioRef;
                        AudioManager.AudioEvent.__f_m_IsFadeDirUp(ev) = true;
                        AudioManager.AudioEvent.__f_m_fadeSpeed(ev) = 1f / fadeIn;
                    }
                    break;
                }
                case VisTrigger_Sound.SoundOperation.POSITIONAL_RANDO:
                    self.m_timer = UnityEngine.Random.Range(self.m_randomTimeMinMax.x, self.m_randomTimeMinMax.y);
                    break;
            }
        }

        [Restores(VTS, "RollRandoTimer")]
        public static void Sound_RollRandoTimer(VisTrigger_Sound self) {
            self.m_timer = UnityEngine.Random.Range(self.m_randomTimeMinMax.x, self.m_randomTimeMinMax.y);
        }

        [Restores(VTS, "OnUpdate")]
        public static void Sound_OnUpdate(VisTrigger_Sound self) {
            float timer = self.m_timer;
            if (float.IsNaN(timer)) return;
            timer -= SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_timer = timer;
            if (0f < timer) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_sound, false, false);
            self.m_timer = UnityEngine.Random.Range(self.m_randomTimeMinMax.x, self.m_randomTimeMinMax.y);
        }

        [Restores(VTS, "TriggerStop")]
        public static void Sound_TriggerStop(VisTrigger_Sound self) {
            self.StopLooping(false);
            self.m_timer = float.NaN;
        }

        [Restores(VTS, "StopLooping")]
        public static void Sound_StopLooping(VisTrigger_Sound self, bool a_immediateRemove) {
            if (self.m_loopingAudioRef == null) return;
            if (!a_immediateRemove && 0f < self.m_loopFadeOutTime) {
                // Inlined AudioEvent.FadeDownAndRemove(m_loopFadeOutTime).
                float speed = 1f / self.m_loopFadeOutTime;
                AudioManager.AudioEvent_Positional ev = self.m_loopingAudioRef;
                AudioManager.AudioEvent.__f_m_IsFadeDirUp(ev) = false;
                AudioManager.AudioEvent.__f_m_fadeSpeed(ev) = speed;
            } else {
                AudioManager.AudioEvent_Positional ev = self.m_loopingAudioRef;
                SingletonManager<AudioManager>.Instance.TerminateEvent(ev);
            }
            self.m_loopingAudioRef = null;
        }

        // ================= VisTrigger_SoundRepeat =================
        const string VSR = "VisTrigger_SoundRepeat";

        [Restores(VSR, ".ctor")]
        public static void SoundRepeat_Ctor(VisTrigger_SoundRepeat self) {
            self.m_randomScale = 1f;
        }

        [Restores(VSR, "OnSetBindsInternal")]
        public static void SoundRepeat_OnSetBindsInternal(VisTrigger_SoundRepeat self, bool a_isFreshlyCreated) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VSR, "OnClearBindsInternal")]
        public static void SoundRepeat_OnClearBindsInternal(VisTrigger_SoundRepeat self) {
            self.m_timer = -1f;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VSR, "OnUpdate")]
        public static void SoundRepeat_OnUpdate(VisTrigger_SoundRepeat self) {
            float timer = self.m_timer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_timer = timer;
            if (0f < timer) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_sound, false, false);
            float waitTime = self.m_waitTime;
            float randomScale = self.m_randomScale;
            self.m_timer = Mathf.Lerp(1f, randomScale, UnityEngine.Random.value) * waitTime;
        }

        [Restores(VSR, "TriggerPlay")]
        public static void SoundRepeat_TriggerPlay(VisTrigger_SoundRepeat self, bool a_isRectify) { }

        [Restores(VSR, "PlaySound")]
        public static void SoundRepeat_PlaySound(VisTrigger_SoundRepeat self, bool a_isRectify) {
            if (a_isRectify) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_sound, false, false);
        }

        [Restores(VSR, "TriggerStop")]
        public static void SoundRepeat_TriggerStop(VisTrigger_SoundRepeat self) { }

        // ================= VisTrigger_Particles =================
        const string VTP = "VisTrigger_Particles";

        [Restores(VTP, "OnClearBindsInternal")]
        public static void Particles_OnClearBindsInternal(VisTrigger_Particles self) { }

        [Restores(VTP, "OnSetBindsInternal")]
        public static void Particles_OnSetBindsInternal(VisTrigger_Particles self, bool a_isFreshlyCreated) { }

        [Restores(VTP, "get_DestTransform")]
        public static Transform Particles_get_DestTransform(VisTrigger_Particles self) {
            if (self.m_overrideDestTransform != null) return self.m_overrideDestTransform;
            return self.transform;
        }

        [Restores(VTP, "TriggerPlay")]
        public static void Particles_TriggerPlay(VisTrigger_Particles self, bool a_isRectify) {
            Transform dest = self.m_overrideDestTransform != null ? self.m_overrideDestTransform : self.transform;
            switch (self.m_particleOperation) {
                case VisTrigger_Particles.ParticleOperation.SPAWN_BURST_PARTICLE:
                    if (a_isRectify) break;
                    if (!self.m_softAttachTransform)
                        GenericPooling.GetParticleObjectFromPool(self.m_particlePrefab, dest.position, dest.rotation, true, 1);
                    else
                        GenericPooling.GetParticleObjectFromPool(self.m_particlePrefab, dest, true);
                    break;
                case VisTrigger_Particles.ParticleOperation.SPAWN_LOOPING_PARTICLE:
                    self.StopLoopingSpawned(false);
                    if (!self.m_softAttachTransform)
                        self.m_loopParticleRef = GenericPooling.GetParticleObjectFromPool(self.m_particlePrefab, dest.position, dest.rotation, false, 1);
                    else
                        self.m_loopParticleRef = GenericPooling.GetParticleObjectFromPool(self.m_particlePrefab, dest, false);
                    break;
                case VisTrigger_Particles.ParticleOperation.INTERFACE_BURST_PARTICLE: {
                    ParticleSystem[] systems = self.m_particleRootSystems;
                    for (int i = 0; i < systems.Length; i++) systems[i].Play(true);
                    break;
                }
                case VisTrigger_Particles.ParticleOperation.INTERFACE_LOOPING_PARTICLE: {
                    ParticleSystem[] systems = self.m_particleRootSystems;
                    for (int i = 0; i < systems.Length; i++) systems[i].Play(true);
                    break;
                }
            }
        }

        [Restores(VTP, "TriggerStop")]
        public static void Particles_TriggerStop(VisTrigger_Particles self) {
            switch (self.m_particleOperation) {
                case VisTrigger_Particles.ParticleOperation.SPAWN_LOOPING_PARTICLE:
                    self.StopLoopingSpawned(false);
                    break;
                case VisTrigger_Particles.ParticleOperation.INTERFACE_LOOPING_PARTICLE: {
                    ParticleSystem[] systems = self.m_particleRootSystems;
                    for (int i = 0; i < systems.Length; i++) systems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    break;
                }
            }
        }

        [Restores(VTP, "StopLoopingSpawned")]
        public static void Particles_StopLoopingSpawned(VisTrigger_Particles self, bool a_immediateRemove) {
            if (self.m_loopParticleRef == null) return;
            self.m_loopParticleRef.ReturnToPool(a_immediateRemove);
            self.m_loopParticleRef = null;
        }
    }
}
