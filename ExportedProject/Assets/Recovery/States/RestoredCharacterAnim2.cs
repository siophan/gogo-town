using System;
using Animancer;
using Core.Audio;
using Core.Events;
using Core.Managers;
using Core.NPC;
using Core.Sim.Systems;
using Core.Visuals;
using UnityEngine;
using VoiceSound = Core.Audio.SoundData_NPCVoice.VoiceSound;

namespace GGT.Recovery.States {
    // Facial animation, translated from native code: FacialFeatures emote playback (mouth and eye AnimancerComponents
    // on the face prefab), the IFacialAnimTrigger event plumbing implemented by the human visual, and NPCEmoteSO.
    public static class RestoredCharacterAnim2 {
        // =====================================================================================
        // FacialFeatures: emotes
        // =====================================================================================
        [Restores("Core.NPC.FacialFeatures", "TriggerEmote")]
        public static void Facial_TriggerEmote(FacialFeatures self, int a_actorID, SoundData_NPCVoice a_soundVoice, NPCEmoteSO a_emoteIn, float a_holdTime, float a_audioChance) {
            if (a_emoteIn == null) return;
            self.ClearEyeColorOverride();
            self.m_activeEmote = a_emoteIn;
            self.m_activeEmote.TriggerEmote(a_actorID, a_soundVoice, self.transform, self.m_mouthAnimancer, self.m_eyeAnimancer, a_audioChance, out self.m_mouthAnimState, out self.m_eyeAnimState);
            self.m_emoteTimer = a_holdTime > 0f ? a_holdTime : self.m_activeEmote.GetMaxClipLength();
        }

        // Actor ids up to 4 are the players: they never play NPC voice lines.
        [Restores("Core.NPC.FacialFeatures", "TriggerVoice")]
        public static void Facial_TriggerVoice(FacialFeatures self, int a_actorID, SoundData_NPCVoice a_soundVoice, VoiceSound a_voiceIn) {
            if (a_voiceIn == VoiceSound.NONE || a_actorID <= 4) return;
            if (a_soundVoice == null) return;
            SoundData sfx = a_soundVoice.GetSFXByVoiceSound(a_voiceIn);
            if (sfx == null) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform, sfx, true, false);
        }

        // Counts the active emote down and returns the face to its neutral clips, then updates the teeth offsets.
        [Restores("Core.NPC.FacialFeatures", "TickExpressions")]
        public static void Facial_TickExpressions(FacialFeatures self, float a_deltaT) {
            if (self.m_activeEmote != null) {
                self.m_emoteTimer -= a_deltaT;
                if (self.m_emoteTimer <= 0f) {
                    self.ClearEyeColorOverride();
                    self.m_activeEmote.EndHeldEmote(self.m_mouthAnimancer, self.m_eyeAnimancer, self.m_emoteNeutralMouth, self.m_emoteNeutralEye);
                    self.m_activeEmote = null;
                    self.m_mouthAnimState = null;
                    self.m_eyeAnimState = null;
                }
            }
            self.TickMaterials();
        }

        [Restores("Core.NPC.FacialFeatures", "SetEyeColorOverride")]
        public static void Facial_SetEyeColorOverride(FacialFeatures self, Color a_eyeColor) {
            if (self.m_materialInstanceEye != null && self.m_activeEmote != null)
                self.m_materialInstanceEye.SetColor(FacialFeatures.s_SV_eyeColourOverride, a_eyeColor);
        }

        [Restores("Core.NPC.FacialFeatures", "ClearEyeColorOverride")]
        public static void Facial_ClearEyeColorOverride(FacialFeatures self) {
            if (self.m_materialInstanceEye != null && self.m_activeEmote != null)
                self.m_materialInstanceEye.SetColor(FacialFeatures.s_SV_eyeColourOverride, FacialFeatures.s_colClear);
        }

        // Poses the face at a normalized time of the given clips (used for portraits / previews).
        [Restores("Core.NPC.FacialFeatures", "ManualSampleEmote")]
        public static void Facial_ManualSampleEmote(FacialFeatures self, AnimationClip a_mouthClip, float a_mouthTime, AnimationClip a_eyeClip, float a_eyeTime, bool a_editorMode) {
            if (self.m_supportsMouth) {
                self.m_mouthAnimState = self.m_mouthAnimancer.Play(a_mouthClip);
                self.m_mouthAnimState.Time = self.m_mouthAnimState.Length * a_mouthTime;
                self.m_mouthAnimState.Speed = 0f;
                self.m_mouthAnimancer.Evaluate();
            }
            if (self.m_supportsEyes) {
                self.m_eyeAnimState = self.m_eyeAnimancer.Play(a_eyeClip);
                self.m_eyeAnimState.Time = self.m_eyeAnimState.Length * a_eyeTime;
                self.m_eyeAnimState.Speed = 0f;
                self.m_eyeAnimancer.Evaluate();
            }
        }

        // =====================================================================================
        // FacialFeatures.IFacialAnimTrigger (default interface methods) and its ActorVisualHuman implementation
        // =====================================================================================
        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "SetActorId")]
        public static void FacialTrigger_SetActorId(FacialFeatures.IFacialAnimTrigger self, int a_actorId) => self.FacialBindId = a_actorId;

        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "ClearActorId")]
        public static void FacialTrigger_ClearActorId(FacialFeatures.IFacialAnimTrigger self) => self.FacialBindId = -1;

        // Bind / Clear: native adds the listeners unconditionally. The null checks are left over from when the restored
        // GlobalEvents static constructor (Menus/RestoredFrontEnd.cs) did not create the NetworkCallback fields; it
        // does now, so they never skip.
        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "BindFacialEvents")]
        public static void FacialTrigger_BindFacialEvents(FacialFeatures.IFacialAnimTrigger self) {
            if (GlobalEvents.OnFacialAnimationEvent != null)
                GlobalEvents.OnFacialAnimationEvent.AddListener(new Action<int, NPCEmoteSO, float, float>(self.EVENT_OnAnim));
            if (GlobalEvents.OnFacialSoundEvent != null)
                GlobalEvents.OnFacialSoundEvent.AddListener(new Action<int, VoiceSound>(self.EVENT_OnSound));
        }

        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "ClearFacialEvents")]
        public static void FacialTrigger_ClearFacialEvents(FacialFeatures.IFacialAnimTrigger self) {
            if (GlobalEvents.OnFacialAnimationEvent != null)
                GlobalEvents.OnFacialAnimationEvent.RemoveListener(new Action<int, NPCEmoteSO, float, float>(self.EVENT_OnAnim));
            if (GlobalEvents.OnFacialSoundEvent != null)
                GlobalEvents.OnFacialSoundEvent.RemoveListener(new Action<int, VoiceSound>(self.EVENT_OnSound));
        }

        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "EVENT_OnSound")]
        public static void FacialTrigger_EVENT_OnSound(FacialFeatures.IFacialAnimTrigger self, int a_actorId, VoiceSound a_voice) {
            if (a_actorId == self.FacialBindId) self.InvokeFacialVoiceEvent(a_voice);
        }

        [Restores("Core.NPC.FacialFeatures/IFacialAnimTrigger", "EVENT_OnAnim")]
        public static void FacialTrigger_EVENT_OnAnim(FacialFeatures.IFacialAnimTrigger self, int a_actorId, NPCEmoteSO a_emote, float a_holdTime, float a_audioChance) {
            if (a_actorId == self.FacialBindId) self.InvokeFacialAnimationEvent(a_emote, a_holdTime, a_audioChance);
        }

        [Restores("Core.Visuals.ActorVisualHuman", "Core.NPC.FacialFeatures.IFacialAnimTrigger.get_FacialBindId")]
        public static int Human_get_FacialBindId(ActorVisualHuman self) => ActorVisualHuman.__bf_Core_NPC_FacialFeatures_IFacialAnimTrigger_FacialBindId(self);

        [Restores("Core.Visuals.ActorVisualHuman", "Core.NPC.FacialFeatures.IFacialAnimTrigger.set_FacialBindId")]
        public static void Human_set_FacialBindId(ActorVisualHuman self, int value) => ActorVisualHuman.__bf_Core_NPC_FacialFeatures_IFacialAnimTrigger_FacialBindId(self) = value;

        [Restores("Core.Visuals.ActorVisualHuman", "InvokeFacialAnimationEvent")]
        public static void Human_InvokeFacialAnimationEvent(ActorVisualHuman self, NPCEmoteSO a_emoteIn, float a_holdTime, float a_audioChance) {
            if (self.m_facialFeatures != null) self.m_facialFeatures.TriggerEmote(self.Id, self.m_NPCVoice, a_emoteIn, a_holdTime, a_audioChance);
        }

        [Restores("Core.Visuals.ActorVisualHuman", "InvokeFacialVoiceEvent")]
        public static void Human_InvokeFacialVoiceEvent(ActorVisualHuman self, VoiceSound a_voiceIn) {
            if (self.m_facialFeatures != null) self.m_facialFeatures.TriggerVoice(self.Id, self.m_NPCVoice, a_voiceIn);
        }

        // =====================================================================================
        // NPCEmoteSO
        // =====================================================================================
        [Restores("Core.NPC.NPCEmoteSO", ".cctor")]
        public static void Emote_Cctor() => NPCEmoteSO.s_defaultTransition = 0.25f;

        [Restores("Core.NPC.NPCEmoteSO", "GetMaxClipLength")]
        public static float Emote_GetMaxClipLength(NPCEmoteSO self) {
            float mouth = self.m_animClipMouth != null ? self.m_animClipMouth.Length : 0f;
            float eye = self.m_animClipEye != null ? self.m_animClipEye.Length : 0f;
            return mouth >= eye ? mouth : eye;
        }

        [Restores("Core.NPC.NPCEmoteSO", "GetMouthClip")]
        public static AnimationClip Emote_GetMouthClip(NPCEmoteSO self) => self.ClipFromTransition(self.m_animClipMouth);

        [Restores("Core.NPC.NPCEmoteSO", "GetEyeClip")]
        public static AnimationClip Emote_GetEyeClip(NPCEmoteSO self) => self.ClipFromTransition(self.m_animClipEye);

        // The looping (held) clip of an emote sequence: the first clip unless a later one is the looping one.
        [Restores("Core.NPC.NPCEmoteSO", "ClipFromTransition")]
        public static AnimationClip Emote_ClipFromTransition(NPCEmoteSO self, ClipTransitionSequence a_seq) {
            if (!a_seq.IsLooping && a_seq.Others != null && a_seq.Others.Length != 0) {
                var others = a_seq.Others;
                for (int i = 0; i < others.Length; i++)
                    if (others[i].IsLooping) return others[i].Clip;
            }
            return a_seq.Clip;
        }

        // TriggerEmoteEvent / TriggerEmoteLocal: native calls the callback unconditionally. The null checks are left
        // over from when GlobalEvents..cctor did not create OnFacialAnimationEvent; it does now, so they never skip.
        [Restores("Core.NPC.NPCEmoteSO", "TriggerEmoteEvent")]
        public static void Emote_TriggerEmoteEvent(NPCEmoteSO self, int a_actorId, float a_holdTime, float a_audioChance) {
            if (a_actorId == -1) return;
            if (GlobalEvents.OnFacialAnimationEvent == null) return;
            GlobalEvents.OnFacialAnimationEvent.Invoke(a_actorId, self, a_holdTime, a_audioChance);
        }

        [Restores("Core.NPC.NPCEmoteSO", "TriggerEmoteLocal")]
        public static void Emote_TriggerEmoteLocal(NPCEmoteSO self, int a_actorId, float a_holdTime, float a_audioChance) {
            if (a_actorId == -1) return;
            if (GlobalEvents.OnFacialAnimationEvent == null) return;
            GlobalEvents.OnFacialAnimationEvent.InvokeLocal(a_actorId, self, a_holdTime, a_audioChance);
        }

        // Plays the emote's mouth / eye sequences on the face animancers plus its burst particles, sound effect and
        // (NPCs only, by chance) voice line at the head bone.
        // approx: native inlines AnimancerComponent.Play(ITransition, float, FadeMode) (InitializePlayable,
        // Playable.States.GetOrCreate, Playable.Play, transition.Apply); the public Play overload is called instead.
        [Restores("Core.NPC.NPCEmoteSO", "TriggerEmote")]
        public static void Emote_TriggerEmote(NPCEmoteSO self, int a_actorID, SoundData_NPCVoice a_soundVoice, Transform a_headBoneTarget, AnimancerComponent a_mouthAnimancerTarget, AnimancerComponent a_eyeAnimancerTarget, float a_audioChance, out AnimancerState a_mouthAnimState, out AnimancerState a_eyeAnimState) {
            a_mouthAnimState = a_mouthAnimancerTarget != null
                ? a_mouthAnimancerTarget.Play(self.m_animClipMouth, NPCEmoteSO.s_defaultTransition, FadeMode.FixedSpeed)
                : null;
            a_eyeAnimState = a_eyeAnimancerTarget != null
                ? a_eyeAnimancerTarget.Play(self.m_animClipEye, NPCEmoteSO.s_defaultTransition, FadeMode.FixedSpeed)
                : null;

            if (a_headBoneTarget == null) return;
            if (self.m_burstParticleFX != null) GenericPooling.GetParticleObjectFromPool(self.m_burstParticleFX, a_headBoneTarget, true);
            if (self.m_soundFX != null) SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_headBoneTarget, self.m_soundFX, true, false);

            if (self.m_npcVoiceSound == VoiceSound.NONE || a_actorID <= 4 || a_soundVoice == null) return;
            if (a_audioChance >= 0f && a_audioChance <= UnityEngine.Random.value) return;
            SoundData voice = a_soundVoice.GetSFXByVoiceSound(self.m_npcVoiceSound);
            if (voice != null) SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_headBoneTarget, voice, true, false);
        }

        [Restores("Core.NPC.NPCEmoteSO", "EndHeldEmote")]
        public static void Emote_EndHeldEmote(NPCEmoteSO self, AnimancerComponent a_mouthAnimancerTarget, AnimancerComponent a_eyeAnimancerTarget, AnimationClip emoteMouth, AnimationClip emoteEye) {
            if (a_mouthAnimancerTarget != null) a_mouthAnimancerTarget.Play(emoteMouth, NPCEmoteSO.s_defaultTransition, FadeMode.FixedSpeed);
            if (a_eyeAnimancerTarget != null) a_eyeAnimancerTarget.Play(emoteEye, NPCEmoteSO.s_defaultTransition, FadeMode.FixedSpeed);
        }

        // =====================================================================================
        // SoundData_NPCVoice
        // =====================================================================================
        [Restores("Core.Audio.SoundData_NPCVoice", "GetSFXByVoiceSound")]
        public static SoundData Voice_GetSFXByVoiceSound(SoundData_NPCVoice self, VoiceSound a_voiceSoundIn) {
            switch (a_voiceSoundIn) {
                case VoiceSound.EMOTE_NEUTRAL: return self.m_emoteNeutral;
                case VoiceSound.EMOTE_HAPPY: return self.m_emoteHappy;
                case VoiceSound.EMOTE_SAD: return self.m_emoteSad;
                case VoiceSound.EMOTE_SURPRISE: return self.m_emoteSurprise;
                case VoiceSound.EMOTE_DISGUST: return self.m_emoteDisgust;
                case VoiceSound.EMOTE_UNIMPRESSED: return self.m_emoteUnimpressed;
                case VoiceSound.ACTION_VOMIT: return self.m_actionVomit;
                case VoiceSound.ACTION_STUNNED: return self.m_actionStunned;
                case VoiceSound.ACTION_HIT: return self.m_actionHit;
                default: return null;
            }
        }
    }
}
