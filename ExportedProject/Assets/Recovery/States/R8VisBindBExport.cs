using System;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using Core.Audio;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Round 8 (visbindB): actor visual binds M-Z, part 3 (mini export machine + ticket printer).
    public static class R8VisBindBExport {
        // ================= MiniExportBind =================
        const string MEB = "Core.Visuals.Types.Components.MiniExportBind";

        [Restores(MEB, ".ctor")]
        public static void MEB_Ctor(MiniExportBind self) {
            self.m_timerRotationAxis = Vector3.forward;
            self.m_miniExportId = -1;
            self.m_storageId = -1;
        }

        [Restores(MEB, "OnSetBindsInternal")]
        public static void MEB_OnSetBindsInternal(MiniExportBind self, bool a_isFreshlyCreated) {
            self.m_miniExportId = self.AddListener<MiniExportModule.Component>(new EventDelegate(self.EVENT_OnMiniExport));
            if (self.m_miniExportId == -1) return;
            MiniExportModule.Component export = MiniExportModule.Component.Components.Get(self.m_miniExportId);
            Actor storage = export.Source.MiniExportStorage.GetActor(self.m_miniExportId);
            if (storage != null) {
                self.m_storageId = Actor.__f_m_id(storage);
                ComponentManager.Instance.Events.AddEventListener<StorageModule.Component>(self.m_storageId, new EventDelegate(self.EVENT_OnStorageUpdated));
                self.EVENT_OnStorageUpdated(self.m_storageId); // inlined natively
            }
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "MINI_EXPORT", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnExport));
            // Inlined UpdateManager.Add(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            self.EVENT_OnMiniExport(self.m_miniExportId); // inlined natively
        }

        [Restores(MEB, "EVENT_OnExport")]
        public static void MEB_EVENT_OnExport(MiniExportBind self, UID a_eventId, GameEvent_Actor a_data) {
            if (a_data.SourceActor.Id != self.m_actorId) return;
            var triggers = self.m_onExportVisTriggers;
            if (triggers == null) return;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
        }

        [Restores(MEB, "OnClearBindsInternal")]
        public static void MEB_OnClearBindsInternal(MiniExportBind self) {
            if (self.m_miniExportId != -1) {
                self.RemoveListener<MiniExportModule.Component>(self.m_miniExportId, new EventDelegate(self.EVENT_OnMiniExport));
                self.m_miniExportId = -1;
                SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                    "MINI_EXPORT", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnExport));
                // Inlined UpdateManager.Remove(this, UPDATE).
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            }
            if (self.m_storageId != -1) {
                ComponentManager.Instance.Events.RemoveEventListener<StorageModule.Component>(self.m_storageId, new EventDelegate(self.EVENT_OnStorageUpdated));
                self.m_storageId = -1;
            }
        }

        [Restores(MEB, "OnUpdate")]
        public static void MEB_OnUpdate(MiniExportBind self) {
            if (self.m_timerContainer.activeSelf) self.SetTimerProgress();
        }

        // Auto mode shows the countdown timer instead of the level gauge.
        [Restores(MEB, "EVENT_OnMiniExport")]
        public static void MEB_EVENT_OnMiniExport(MiniExportBind self, int a_actorId) {
            MiniExportModule.Component export = MiniExportModule.Component.Components.Get(a_actorId);
            self.m_levelContainer.SetActive(!export.IsAutoMode);
            self.m_timerContainer.SetActive(export.IsAutoMode);
            if (export.IsAutoMode) self.SetTimerProgress();
        }

        [Restores(MEB, "SetTimerProgress")]
        public static void MEB_SetTimerProgress(MiniExportBind self) {
            if (SingletonManager<GameDataManager>.s_instance == null) return;
            var importExport = SingletonManager<GameDataManager>.Instance.m_importExport;
            if (importExport == null) return;
            float progress = 1f - ImportExportSO.Instance.__f_m_minutesUntilMiniExport(importExport) / (float)importExport.Source.MiniExportTimeInMinutes;
            self.m_timerTransform.localRotation = Quaternion.AngleAxis(progress * 360f, self.m_timerRotationAxis);
        }

        [Restores(MEB, "EVENT_OnStorageUpdated")]
        public static void MEB_EVENT_OnStorageUpdated(MiniExportBind self, int a_actorId) {
            if (self.m_miniExportId == -1) return;
            MiniExportModule.Component export = MiniExportModule.Component.Components.Get(self.m_miniExportId);
            bool ready = export.CanConsume();
            self.m_exportReadyLightOn.enabled = ready;
            self.m_exportReadyLightOff.enabled = !ready;
        }

        // ================= MiniExportTicketBind =================
        const string MTB = "Core.Visuals.Types.Components.MiniExportTicketBind";

        [Restores(MTB, ".ctor")]
        public static void MTB_Ctor(MiniExportTicketBind self) => self.m_miniExportId = -1;

        [Restores(MTB, "OnSetBindsInternal")]
        public static void MTB_OnSetBindsInternal(MiniExportTicketBind self, bool a_isFreshlyCreated) {
            self.m_isTicketVisible = false;
            self.m_miniExportId = self.AddListener<MiniExportModule.Component>(new EventDelegate(self.EVENT_OnMiniExport));
            if (self.m_miniExportId == -1) {
                self.SetTicketState(false, true);
                return;
            }
            MiniExportModule.Component.Components.Get(self.m_miniExportId); // native reads the component, the ticket state is always false
            self.SetTicketState(false, true);
            // Inlined UpdateManager.Add(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(MTB, "OnClearBindsInternal")]
        public static void MTB_OnClearBindsInternal(MiniExportTicketBind self) {
            self.SetTicketState(false, true);
            if (self.m_miniExportId == -1) return;
            self.RemoveListener<MiniExportModule.Component>(self.m_miniExportId, new EventDelegate(self.EVENT_OnMiniExport));
            // Inlined UpdateManager.Remove(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            self.m_miniExportId = -1;
        }

        [Restores(MTB, "Setup")]
        public static void MTB_Setup(MiniExportTicketBind self, int a_actorId) {
            MiniExportModule.Component.Components.Get(a_actorId);
            self.SetTicketState(false, true);
        }

        [Restores(MTB, "EVENT_OnMiniExport")]
        public static void MTB_EVENT_OnMiniExport(MiniExportTicketBind self, int a_actorId) {
            MiniExportModule.Component.Components.Get(a_actorId);
            self.SetTicketState(false, true);
        }

        [Restores(MTB, "OnUpdate")]
        public static void MTB_OnUpdate(MiniExportTicketBind self) =>
            self.TickTicketInterp(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);

        [Restores(MTB, "SetTicketLightOn")]
        public static void MTB_SetTicketLightOn(MiniExportTicketBind self, bool a_set) {
            self.m_ticketsReadyLightOn.SetActive(a_set);
            self.m_ticketsReadyLightOff.SetActive(!a_set);
            if (a_set && self.m_ticketLightPFX == null) {
                self.m_ticketLightPFX = GenericPooling.GetParticleObjectFromPool(self.m_ticketsReadyPFXPrefab, self.m_ticketsReadyTransform, false);
                return;
            }
            if (self.m_ticketLightPFX != null) self.m_ticketLightPFX.ReturnToPool(true);
            self.m_ticketLightPFX = null;
        }

        [Restores(MTB, "SetTicketState")]
        public static void MTB_SetTicketState(MiniExportTicketBind self, bool a_isTicketVisible, bool a_isImmediate) {
            if (!a_isTicketVisible) {
                self.m_isTicketTweening = false;
                self.SetTicketLightOn(false);
                self.m_ticketTransform.localRotation = self.m_defaultTicketRotation;
                self.m_isTicketVisible = false;
                return;
            }
            if (!a_isImmediate) {
                if (self.m_isTicketVisible) return;
                self.SetTicketLightOn(true);
                if (self.m_printTicketsSound != null)
                    SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_ticketTransform.position, self.m_printTicketsSound, true, false);
                self.m_isTicketVisible = true;
                self.m_isTicketTweening = true;
                return;
            }
            self.m_isTicketTweening = false;
            self.SetTicketLightOn(true);
            self.m_ticketTransform.localRotation = self.m_targetTicketRotation;
            self.m_isTicketVisible = true;
        }

        [Restores(MTB, "TickTicketInterp")]
        public static void MTB_TickTicketInterp(MiniExportTicketBind self, float a_tDelta) {
            if (!self.m_isTicketTweening) return;
            Transform ticket = self.m_ticketTransform;
            ticket.localRotation = Quaternion.RotateTowards(ticket.localRotation, self.m_targetTicketRotation, a_tDelta * 47f);
            if (Quaternion.Angle(self.m_ticketTransform.localRotation, self.m_targetTicketRotation) <= 0.0001f) {
                self.m_isTicketTweening = false;
                self.m_ticketTransform.localRotation = self.m_targetTicketRotation;
            }
        }
    }
}
