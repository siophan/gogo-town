using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Common.Data;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Rumble;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;
using RumbleRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Rumble.RumbleCollection.RumbleOpData>.Data>.Ref;
using VisState = Core.Visuals.Types.ActorVisual_FishingRod.VisState;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.ActorVisual_FishingRod (cast arc, bobber nibbles, hook / reel visuals, line and audio), translated from
    // native code.
    public static class R8ItemVisRod {
        const string T = "Core.Visuals.Types.ActorVisual_FishingRod";

        static AudioManager Audio => SingletonManager<AudioManager>.Instance;

        [Restores(T, ".cctor")]
        public static void Cctor() {
            ActorVisual_FishingRod.s_tensionAudioTime = 0.9f;
            ActorVisual_FishingRod.s_hookStruggleAudioTimeMin = 0.25f;
            ActorVisual_FishingRod.s_hookStruggleAudioTimeMax = 0.45f;
            ActorVisual_FishingRod.s_tensionRandomStartPct = 0.55f;
            ActorVisual_FishingRod.s_tensionRandomChance = 0.05f;
            ActorVisual_FishingRod.castDelay = 0.6f;
            ActorVisual_FishingRod.castMidPointBias = 0.9f;
            ActorVisual_FishingRod.reelDelay = 1.2f;
            ActorVisual_FishingRod.reelSpeed = 1.8f;
            ActorVisual_FishingRod.reelMidPointBias = 0.5f;
        }

        // native inlines the ActorVisual_Tool field initialiser here
        [Restores(T, ".ctor")]
        public static void Ctor(ActorVisual_FishingRod self) => self.m_OnOverrideTransform = new Callback();

        [Restores("Core.Visuals.Types.ActorVisual_FishingRod/Nib", ".ctor")]
        public static void Nib_Ctor(ActorVisual_FishingRod.Nib self) { }

        [Restores(T, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_FishingRod self, bool a_isFreshlyCreated) {
            self.__base_SetActorBindInternal(a_isFreshlyCreated);
            self.DisableAttachSpring();
            self.ResetBobberPosToOrigin();
            self.m_audioTimer = 0f;
            self.m_currentState = VisState.UNKNOWN;
            self.m_reelTimer = 0f;
            self.RefreshFishingRod();
        }

        [Restores(T, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_FishingRod self) {
            self.__base_ReturnVisualInternal();
            self.RemoveHookedFX(true);
        }

        [Restores(T, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_FishingRod self) {
            self.__base_DoLateUpdate();
            self.RefreshFishingRod();
        }

        [Restores(T, "SetVisState")]
        public static void SetVisState(ActorVisual_FishingRod self, VisState a_visStateIn) {
            if (a_visStateIn == self.m_currentState) return;
            switch (a_visStateIn) {
                case VisState.ATTACHED_TO_ROD:
                    self.ResetBobberPosToOrigin();
                    self.EnableAttachSpring();
                    break;
                case VisState.CAST:
                    self.m_castStartPos = self.m_bobberObject.transform.position;
                    if (self.m_currentState == VisState.ATTACHED_TO_ROD) {
                        self.InteractRumble(self.m_rumbleCast);
                        Audio.PlaySoundPositional(self.m_castStartPos, self.m_soundCast, true, false);
                    }
                    break;
                case VisState.NIBBLE:
                    self.DisableAttachSpring();
                    self.RollNibbleVis();
                    self.RollAudioTimerTension(0f);
                    if (self.m_currentState == VisState.CAST) {
                        self.AddSplashFX();
                        Audio.PlaySoundPositional(self.m_castStartPos, self.m_soundBobberEnterWater, true, false);
                    }
                    break;
                case VisState.HOOK:
                    self.DisableAttachSpring();
                    if (self.m_currentState == VisState.NIBBLE) {
                        self.InteractRumble(self.m_hooked);
                        self.AddHookedAlertFX();
                        AudioManager audio = Audio;
                        audio.PlaySoundPositional(self.m_bobberObject.transform.position, self.m_soundHookedEntry, true, false);
                    }
                    break;
                case VisState.REEL_FAIL:
                    self.DisableAttachSpring();
                    self.m_reelTimer = 1f;
                    self.RemoveHookedFX(false);
                    if (self.m_currentState == VisState.HOOK || self.m_currentState == VisState.NIBBLE) {
                        self.AddSplashFX();
                        AudioManager audio = Audio;
                        audio.PlaySoundPositional(self.m_bobberParentTransform.position, self.m_soundReelIn, true, false);
                    }
                    break;
                case VisState.REEL_SUCCEED:
                    self.DisableAttachSpring();
                    self.m_reelTimer = 1f;
                    self.RemoveHookedFX(false);
                    if (self.m_currentState == VisState.HOOK || self.m_currentState == VisState.NIBBLE) {
                        self.InteractRumble(self.m_rumbleSuccess);
                        self.AddSplashFX();
                        AudioManager audio = Audio;
                        audio.PlaySoundPositional(self.m_bobberParentTransform.position, self.m_soundReelIn, true, false);
                    }
                    break;
            }
            self.m_currentState = a_visStateIn;
        }

        [Restores(T, "InteractRumble")]
        public static void InteractRumble(ActorVisual_FishingRod self, RumbleRef a_rumble) {
            if (!ToolModule.Component.Components.TryGet(self.Id, out ToolModule.Component tool)) return;
            if (tool.InteractorId <= 0) return;
            RumbleCollection.RumbleOpData op = DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(a_rumble, null);
            if (op == null) return;
            RumbleController.AddPulse(tool.InteractorId, ref op);
        }

        [Restores(T, "RefreshFishingRod")]
        public static void RefreshFishingRod(ActorVisual_FishingRod self) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor)) return;
            int parentId = Actor.__f_m_parentId(actor);
            if (parentId <= 0) return;
            if (!FishingModule.Component.Components.TryGet(parentId, out FishingModule.Component fishing)) return;
            // native inlines SetVisState for each case
            switch (fishing.FishingState) {
                case FishingModule.FishingState.NONE: self.SetVisState(VisState.ATTACHED_TO_ROD); break;
                case FishingModule.FishingState.CASTING_PHASE: self.SetVisState(VisState.CAST); break;
                case FishingModule.FishingState.NIBBLE_PHASE: self.SetVisState(VisState.NIBBLE); break;
                case FishingModule.FishingState.HOOK_PHASE: self.SetVisState(VisState.HOOK); break;
                case FishingModule.FishingState.HOOK_FAILED: self.SetVisState(VisState.REEL_FAIL); break;
                case FishingModule.FishingState.HOOK_SUCCEEDED: self.SetVisState(VisState.REEL_SUCCEED); break;
            }
            self.m_castDestPos = fishing.GetFishingWorldPosition();
            switch (self.m_currentState) {
                case VisState.CAST:
                    self.SetVisCasting(false, 1f - fishing.CastingWaitTimeRemaining / fishing.CastingWaitTime);
                    break;
                case VisState.NIBBLE: {
                    self.m_audioTimer = self.m_audioTimer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
                    if (self.m_audioTimer <= 0f) {
                        float pct = 1f - fishing.NibbleWaitTimeRemaining / fishing.NibbleWaitTime;
                        self.RollAudioTimerTension(pct);
                        if (self.TensionRandomChance(pct)) {
                            AudioManager audio = Audio;
                            audio.PlaySoundPositional(self.transform.position, self.m_soundTension, true, false);
                        }
                    }
                    self.SetVisInWater(false, fishing.NibbleWaitTime - fishing.NibbleWaitTimeRemaining);
                    break;
                }
                case VisState.HOOK: {
                    self.m_audioTimer = self.m_audioTimer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
                    if (self.m_audioTimer <= 0f) {
                        self.RollAudioTimerHooked();
                        AudioManager audio = Audio;
                        audio.PlaySoundPositional(self.transform.position, self.m_soundHookedStruggle, true, false);
                    }
                    self.SetVisInWater(true, fishing.HookWaitTime - fishing.HookWaitTimeRemaining);
                    break;
                }
                case VisState.REEL_FAIL:
                case VisState.REEL_SUCCEED:
                    self.m_reelTimer = self.m_reelTimer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta * ActorVisual_FishingRod.reelSpeed;
                    self.SetVisCasting(true, self.m_reelTimer);
                    break;
            }
        }

        [Restores(T, "RollAudioTimerTension")]
        public static void RollAudioTimerTension(ActorVisual_FishingRod self, float a_pct) =>
            self.m_audioTimer = ActorVisual_FishingRod.s_tensionAudioTime / (Mathf.Pow(a_pct, 8f) * 14f + 1f);

        [Restores(T, "TensionRandomChance")]
        public static bool TensionRandomChance(ActorVisual_FishingRod self, float a_pct) {
            if (!(a_pct > ActorVisual_FishingRod.s_tensionRandomStartPct)) return false;
            return UnityEngine.Random.value > ActorVisual_FishingRod.s_tensionRandomChance;
        }

        [Restores(T, "RollAudioTimerHooked")]
        public static void RollAudioTimerHooked(ActorVisual_FishingRod self) =>
            self.m_audioTimer = UnityEngine.Random.Range(ActorVisual_FishingRod.s_hookStruggleAudioTimeMin, ActorVisual_FishingRod.s_hookStruggleAudioTimeMax);

        static float Clamp01(float v) => 0f > v ? 0f : (v > 1f ? 1f : v);

        [Restores(T, "SetVisCasting")]
        public static void SetVisCasting(ActorVisual_FishingRod self, bool a_isReelingIn, float a_alpha) {
            float t;
            if (a_isReelingIn) t = Clamp01(a_alpha) * ActorVisual_FishingRod.reelDelay;
            else t = (Clamp01(a_alpha) - ActorVisual_FishingRod.castDelay) / (1f - ActorVisual_FishingRod.castDelay);
            t = Clamp01(t);
            if (0.0001f >= t) {
                self.EnableAttachSpring();
                self.ResetBobberPosToOrigin();
                self.m_castStartPos = self.m_bobberObject.transform.position;
                return;
            }
            float bias;
            if (a_isReelingIn) {
                self.m_castStartPos = self.m_bobberParentTransform.position;
                bias = ActorVisual_FishingRod.reelMidPointBias;
            } else {
                bias = ActorVisual_FishingRod.castMidPointBias;
            }
            self.DisableAttachSpring();
            Vector3 start = self.m_castStartPos;
            Vector3 dest = self.m_castDestPos;
            Vector3 mid = Vector3.Lerp(start, dest, bias) + Vector3.up * self.m_castHeightOffset;
            Vector3 end = self.m_castDestPos;
            // quadratic bezier (inlined helper), same operation order as native
            float u = 1f - t;
            float uu = u * u;
            float tu2 = (u + u) * t;
            float tt = t * t;
            Vector3 pos = new Vector3(
                uu * start.x + tu2 * mid.x + tt * end.x,
                tu2 * mid.y + uu * start.y + tt * end.y,
                tu2 * mid.z + uu * start.z + tt * end.z);
            self.m_bobberObject.transform.position = pos;
            Transform bobber = self.m_bobberObject.transform;
            Quaternion parentRot = self.m_bobberParentTransform.rotation;
            bobber.rotation = Quaternion.Lerp(parentRot, Quaternion.identity, t);
            self.UpdateLineDestPos(true);
        }

        [Restores(T, "SetVisInWater")]
        public static void SetVisInWater(ActorVisual_FishingRod self, bool a_isHooked, float a_timer) {
            Vector3 target = self.m_castDestPos;
            if (!a_isHooked) {
                float duck = 0f;
                for (int i = 0; i < self.m_nibs.Length; i++) {
                    ActorVisual_FishingRod.Nib nib = self.m_nibs[i];
                    if (a_timer > nib.startTime && nib.startTime + nib.duration > a_timer) {
                        duck += nib.duckAmount;
                        if (self.m_lastNib < i) {
                            self.m_lastNib = i;
                            self.AddNibFX();
                            AudioManager audio = Audio;
                            audio.PlaySoundPositional(self.m_bobberObject.transform.position, self.m_soundNibble, true, false);
                        }
                    }
                }
                target.y = target.y - duck * 0.2f;
            } else {
                self.AddHookedFX();
                target.y = target.y - 0.25f;
            }
            float dt = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            Vector3 current = self.m_bobberObject.transform.position;
            target.y = (target.y - current.y) * Clamp01(dt * 4f) + current.y;
            self.m_bobberObject.transform.position = target;
            self.UpdateLineDestPos(true);
            Quaternion wobble = Quaternion.Euler(Vector3.forward * Mathf.Sin(SingletonManager<TimeManager>.Instance.AppTime_Last * 1.7625f) * 16f);
            Transform bobber = self.m_bobberObject.transform;
            Quaternion rot = self.m_bobberObject.transform.rotation;
            bobber.rotation = Quaternion.Lerp(rot, wobble, dt * 3.5f);
        }

        [Restores(T, "AddSplashFX")]
        public static void AddSplashFX(ActorVisual_FishingRod self) =>
            GenericPooling.GetParticleObjectFromPool(self.m_fxWaterSplashPrefab, self.m_castDestPos, Quaternion.identity, true, 1);

        [Restores(T, "AddNibFX")]
        public static void AddNibFX(ActorVisual_FishingRod self) =>
            GenericPooling.GetParticleObjectFromPool(self.m_fxNibblePrefab, self.m_castDestPos, Quaternion.identity, true, 1);

        [Restores(T, "AddHookedAlertFX")]
        public static void AddHookedAlertFX(ActorVisual_FishingRod self) =>
            GenericPooling.GetParticleObjectFromPool(self.m_fxHookedAlertPrefab, self.m_castDestPos, Quaternion.identity, true, 1);

        [Restores(T, "AddHookedFX")]
        public static void AddHookedFX(ActorVisual_FishingRod self) {
            if (self.hookFX != null) return;
            self.hookFX = GenericPooling.GetParticleObjectFromPool(self.m_fxHookedPrefab, self.m_castDestPos, Quaternion.identity, false, 1);
        }

        [Restores(T, "RemoveHookedFX")]
        public static void RemoveHookedFX(ActorVisual_FishingRod self, bool a_isImmediate) {
            if (self.hookFX == null) return;
            self.hookFX.ReturnToPool(a_isImmediate);
            self.hookFX = null;
        }

        [Restores(T, "RollNibbleVis")]
        public static void RollNibbleVis(ActorVisual_FishingRod self) {
            self.m_lastNib = -1;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor)
                || Actor.__f_m_parentId(actor) <= 0
                || !FishingModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out FishingModule.Component fishing)) {
                Log.Error((object)"ERROR: Couldn't get actor/component for rolling the fishing nibbles. This should never happen :(", null);
                return;
            }
            float total = fishing.NibbleWaitTime;
            int maxNibs = Mathf.FloorToInt(total / (self.m_nibbleTimeMinWait + self.m_nibbleTimeMax));
            int upper;
            if (maxNibs <= 0) {
                Log.Error((object)"ERROR: no nibs possible! Decrease nibble max time and/or min wait time", null);
                upper = 1;
            } else {
                upper = maxNibs < 4 ? 1 : maxNibs / 2;
            }
            int count = UnityEngine.Random.Range(1, upper);
            self.m_nibs = new ActorVisual_FishingRod.Nib[count];
            float used = 0f;
            for (int i = 0; i < count; i++) {
                var nib = new ActorVisual_FishingRod.Nib();
                nib.duckAmount = UnityEngine.Random.Range(self.m_nibbleDuckMin, self.m_nibbleDuckMax);
                nib.duration = UnityEngine.Random.Range(self.m_nibbleTimeMin, self.m_nibbleTimeMax);
                used += nib.duration;
                self.m_nibs[i] = nib;
            }
            float remaining = total - used - count * self.m_nibbleTimeMinWait;
            float time = 0f;
            ActorVisual_FishingRod.Nib[] nibs = self.m_nibs;
            for (int i = 0; i < nibs.Length; i++) {
                ActorVisual_FishingRod.Nib nib = nibs[i];
                float wait = (UnityEngine.Random.value * 0.3f + 0.1f) * remaining;
                remaining -= wait;
                time += wait + self.m_nibbleTimeMinWait;
                nib.startTime = time;
                time += nib.duration;
            }
            if (time > total)
                Log.Error((object)string.Format("Nib timing FAILED! {0} used out of {1} available", time, total), null);
        }

        [Restores(T, "ResetBobberPosToOrigin")]
        public static void ResetBobberPosToOrigin(ActorVisual_FishingRod self) {
            self.m_bobberObject.transform.localPosition = Vector3.zero;
            self.m_bobberObject.transform.localRotation = Quaternion.identity;
            self.m_fishingLineRenderer.enabled = false;
        }

        [Restores(T, "UpdateLineDestPos")]
        public static void UpdateLineDestPos(ActorVisual_FishingRod self, bool a_enabled) {
            self.m_fishingLineRenderer.enabled = a_enabled;
            if (!a_enabled) return;
            LineRenderer line = self.m_fishingLineRenderer;
            Vector3 local = line.transform.InverseTransformPoint(self.m_fishingLineDestTransform.position);
            line.SetPosition(1, local);
        }

        [Restores(T, "EnableAttachSpring")]
        public static void EnableAttachSpring(ActorVisual_FishingRod self) {
            if (self.m_springRef.enabled) return;
            self.m_springRef.enabled = true;
        }

        [Restores(T, "DisableAttachSpring")]
        public static void DisableAttachSpring(ActorVisual_FishingRod self) {
            if (!self.m_springRef.enabled) return;
            if (self.m_springRef.m_resetsOnEnable) self.m_springRef.m_resetDeferred = true;
            self.m_springRef.enabled = false;
        }
    }
}
