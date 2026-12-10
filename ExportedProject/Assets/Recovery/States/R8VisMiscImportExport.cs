using System;
using Core.Audio;
using Core.GameData;
using Core.ImportExport;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using SlotGroup = Core.Visuals.Types.ActorVisual_ImportExport.SlotGroup;

namespace GGT.Recovery.States {
    // ActorVisual_ImportExport (the import/export depot's visual: ticket printer + light, completion particles and cheer,
    // export drone sequence trigger, progress bars) and its SlotGroup icon loader. Translated from
    // ActorVisual_ImportExport.txt / ActorVisual_ImportExport_NestedType_SlotGroup.txt (+ objdis for the float math).
    public static class R8VisMiscImportExport {
        const string VI = "Core.Visuals.Types.ActorVisual_ImportExport";
        const string SG = VI + "/SlotGroup";
        const string TICKET_COLLECTED = "TICKET_COLLECTED";

        // ======================= ActorVisual_ImportExport =======================

        [Restores(VI, ".ctor")]
        public static void Ctor(ActorVisual_ImportExport self) { }

        [Restores(VI, ".cctor")]
        public static void Cctor() {
            ActorVisual_ImportExport.s_svIconTexture = Shader.PropertyToID("_AlbedoMap");
        }

        // Native does not call base.InitInternal; it inlines SlotGroup.Init.
        [Restores(VI, "InitInternal")]
        public static void InitInternal(ActorVisual_ImportExport self) {
            foreach (SlotGroup group in self.m_slotGroups) {
                SlotGroup.__f_m_materialInstance(group) = new Material(group.IconRenderer.sharedMaterial);
                group.IconRenderer.material = SlotGroup.__f_m_materialInstance(group);
            }
        }

        // Native does not call base.OnActorBindInternal.
        [Restores(VI, "OnActorBindInternal")]
        public static void OnActorBindInternal(ActorVisual_ImportExport self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TICKET_COLLECTED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.EVENT_OnTicketCollected));
            self.RefreshProgress();
            ImportExportSO.Instance importExport = SingletonManager<GameDataManager>.Instance.m_importExport;
            self.SetTicketState(ImportExportSO.Instance.__f_m_pendingTickets(importExport) > 0, true);
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VI, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_ImportExport self) {
            self.SetTicketState(false, true);
            foreach (ParticleSystem particles in self.m_completeParticlesRef)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TICKET_COLLECTED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.EVENT_OnTicketCollected));
            foreach (SlotGroup group in self.m_slotGroups) group.ReleaseLoadIcon();
            ExportDroneSequence sequence = self.m_exportDroneSequenceRef;
            sequence.InternalDeactivate();
            sequence.m_timer = 0f;
            sequence.m_currentState = (ExportDroneSequence.ExportSeqFSM)0;
        }

        // Native does not call base.PostUpdateInternal.
        [Restores(VI, "PostUpdateInternal")]
        public static void PostUpdateInternal(ActorVisual_ImportExport self) {
            self.TickTicketInterp(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
        }

        [Restores(VI, "EVENT_OnTicketCollected")]
        public static void EVENT_OnTicketCollected(ActorVisual_ImportExport self, UID a_a_eventid, GameEvent_Tally a_a_data) {
            self.SetTicketState(false, false);
        }

        // Native inlines ExportDroneSequence's restart (state Idle / Launching -> Launching with the launch delay).
        [Restores(VI, "TriggerItemExportRequest")]
        public static void TriggerItemExportRequest(ActorVisual_ImportExport self) {
            ExportDroneSequence sequence = self.m_exportDroneSequenceRef;
            sequence.m_requests++;
            if ((int)sequence.m_currentState != 0 && (int)sequence.m_currentState != 1) return;
            sequence.InternalDeactivate();
            sequence.m_timer = sequence.m_delayLaunchTime;
            sequence.EnableTicking();
            sequence.m_currentState = (ExportDroneSequence.ExportSeqFSM)1;
        }

        // The cheer is played at the first completion particle system's transform.
        [Restores(VI, "TriggerCompleteFX")]
        public static void TriggerCompleteFX(ActorVisual_ImportExport self) {
            Transform soundAt = self.transform;
            foreach (ParticleSystem particles in self.m_completeParticlesRef) {
                if (self.transform == soundAt) soundAt = particles.transform;
                particles.Play(true);
            }
            if (self.m_cheerSound == null) return;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 position = soundAt.position;
            SoundData sound = self.m_cheerSound;
            AudioClip clip = sound.GetClip();
            float volume = sound.GetVolume();
            float pitch = sound.GetPitch();
            float distMul = sound.GetDistMul();
            audio.PlaySoundPositional(position, null, clip, volume, pitch, distMul, true, false);
        }

        // Native resets every bar to the empty height; the remaining body only null-checks the import/export data.
        [Restores(VI, "RefreshProgress", IsStatic = false)]
        public static void RefreshProgress(ActorVisual_ImportExport self) {
            foreach (SlotGroup group in self.m_slotGroups) {
                Vector3 position = group.ProgressBar.position;
                position.y = self.m_emptyBarPosition;
                group.ProgressBar.position = position;
            }
            ImportExportSO.Instance importExport = SingletonManager<GameDataManager>.Instance.m_importExport;
            if (importExport.Source == null || self.m_slotGroups == null) throw new NullReferenceException(); // approx: native keeps only these null checks (NRE), the rest of the body is compiled out
        }

        [Restores(VI, "RefreshProgress")]
        public static void RefreshProgressSlot(ActorVisual_ImportExport self, int a_slotIndex) { }

        // A second SetTicketLightOn(true) while the light FX is out returns it to the pool (native behaviour).
        [Restores(VI, "SetTicketLightOn")]
        public static void SetTicketLightOn(ActorVisual_ImportExport self, bool a_set) {
            self.m_ticketsReadyLightOn.SetActive(a_set);
            self.m_ticketsReadyLightOff.SetActive(!a_set);
            if (a_set && self.m_ticketLightPFX == null) {
                self.m_ticketLightPFX = GenericPooling.GetParticleObjectFromPool(self.m_ticketsReadyPFXPrefab, self.m_ticketsReadyTransform, false);
                return;
            }
            if (self.m_ticketLightPFX != null) self.m_ticketLightPFX.ReturnToPool(true);
            self.m_ticketLightPFX = null;
        }

        [Restores(VI, "SetTicketState")]
        public static void SetTicketState(ActorVisual_ImportExport self, bool a_isTicketVisible, bool a_isImmediate) {
            if (!a_isTicketVisible) {
                self.m_isTicketTweening = false;
                self.SetTicketLightOn(false);
                self.m_ticketTransform.localRotation = self.m_defaultTicketRotation;
                return;
            }
            if (a_isImmediate) {
                self.m_isTicketTweening = false;
                self.SetTicketLightOn(true);
                self.m_ticketTransform.localRotation = self.m_targetTicketRotation;
                return;
            }
            self.SetTicketLightOn(true);
            if (self.m_printTicketsSound != null) {
                AudioManager audio = SingletonManager<AudioManager>.Instance;
                audio.PlaySoundPositional(self.m_ticketTransform.position, self.m_printTicketsSound, true, false);
            }
            self.m_isTicketTweening = true;
        }

        // Native inlines Quaternion.RotateTowards (47 deg/s) and Quaternion.Angle.
        [Restores(VI, "TickTicketInterp")]
        public static void TickTicketInterp(ActorVisual_ImportExport self, float a_tDelta) {
            if (!self.m_isTicketTweening) return;
            Quaternion current = self.m_ticketTransform.localRotation;
            self.m_ticketTransform.localRotation = Quaternion.RotateTowards(current, self.m_targetTicketRotation, a_tDelta * 47f);
            if (Quaternion.Angle(self.m_ticketTransform.localRotation, self.m_targetTicketRotation) > 0.0001f) return;
            self.m_isTicketTweening = false;
            self.m_ticketTransform.localRotation = self.m_targetTicketRotation;
        }

        // ======================= SlotGroup =======================

        [Restores(SG, ".ctor")]
        public static void Slot_Ctor(SlotGroup self) { }

        [Restores(SG, "Init")]
        public static void Slot_Init(SlotGroup self) {
            SlotGroup.__f_m_materialInstance(self) = new Material(self.IconRenderer.sharedMaterial);
            self.IconRenderer.material = SlotGroup.__f_m_materialInstance(self);
        }

        [Restores(SG, "SetImage")]
        public static void Slot_SetImage(SlotGroup self) {
            Material material = SlotGroup.__f_m_materialInstance(self);
            Sprite sprite = SlotGroup.__f_m_handle(self).Result;
            material.SetTexture(ActorVisual_ImportExport.s_svIconTexture, sprite.texture);
        }

        [Restores(SG, "SetIcon")]
        public static void Slot_SetIcon(SlotGroup self, Texture2D a_texture) {
            SlotGroup.__f_m_materialInstance(self).SetTexture(ActorVisual_ImportExport.s_svIconTexture, a_texture);
        }

        [Restores(SG, "AsyncLoadIcon")]
        public static void Slot_AsyncLoadIcon(SlotGroup self, AssetReferenceSprite a_spriteAssetRef) {
            if ((object)a_spriteAssetRef == SlotGroup.__f_m_cachedSprite(self)) return;
            self.ReleaseLoadIcon();
            SlotGroup.__f_m_cachedSprite(self) = a_spriteAssetRef;
            AssetReferenceSprite cached = SlotGroup.__f_m_cachedSprite(self);
            if (cached == null || !cached.RuntimeKeyIsValid()) return;
            SlotGroup.__f_m_handle(self) = R8VisAct.LoadExported<Sprite>(cached);
            if (!SlotGroup.__f_m_handle(self).IsValid())
                throw new Exception(string.Format("Invalid handle for {0}", cached));
            if (SlotGroup.__f_m_handle(self).IsDone) {
                self.SetImage();
                return;
            }
            SlotGroup.__f_m_isLoading(self) = true;
            SlotGroup.__f_m_handle(self).Completed += new Action<AsyncOperationHandle<Sprite>>(self.LoadIconComplete);
        }

        [Restores(SG, "LoadIconComplete")]
        public static void Slot_LoadIconComplete(SlotGroup self, AsyncOperationHandle<Sprite> a_obj) {
            if (SlotGroup.__f_m_handle(self).Status != AsyncOperationStatus.Succeeded) return;
            SlotGroup.__f_m_isLoading(self) = false;
            SlotGroup.__f_m_handle(self).Completed -= new Action<AsyncOperationHandle<Sprite>>(self.LoadIconComplete);
            self.SetImage();
        }

        // Native inlines AssetReference.IsValid (the reference's own operation handle).
        [Restores(SG, "ReleaseLoadIcon")]
        public static void Slot_ReleaseLoadIcon(SlotGroup self) {
            AssetReferenceSprite cached = SlotGroup.__f_m_cachedSprite(self);
            if (cached != null && cached.IsValid() && SlotGroup.__f_m_handle(self).IsValid()) {
                if (SlotGroup.__f_m_isLoading(self))
                    SlotGroup.__f_m_handle(self).Completed -= new Action<AsyncOperationHandle<Sprite>>(self.LoadIconComplete);
                Addressables.Release(SlotGroup.__f_m_handle(self));
            }
            SlotGroup.__f_m_handle(self) = default;
            SlotGroup.__f_m_cachedSprite(self) = null;
            SlotGroup.__f_m_isLoading(self) = false;
        }
    }
}
