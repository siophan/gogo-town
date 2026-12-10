using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Cameras;
using Core.Emotes;
using Core.Events;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Sim.Systems;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using UnityEngine;

namespace GGT.Recovery.States {
    // par5 "story" area, part E: Core.Emotes.PlayerPingVisualBind (+ DirFXInstance).
    // Translated from isil-annotated/PlayerPingVisualBind*.txt and objdis.
    public static class P5StoryE {
        const string PING = "Core.Emotes.PlayerPingVisualBind";

        [Restores(PING, ".ctor")]
        public static void Ping_ctor(PlayerPingVisualBind self) {
            self.m_activeDirFXInstances = new Dictionary<int, PlayerPingVisualBind.DirFXInstance>();
        }

        [Restores(PING, ".cctor", IsStatic = true)]
        public static void Ping_cctor() {
            PlayerPingVisualBind.s_keysToRemove = new List<int>();
        }

        [Restores(PING, "OnSetBindsInternal")]
        public static void Ping_OnSetBindsInternal(PlayerPingVisualBind self, bool a_isFreshlyCreated) {
            // inlined UpdateManager.Add(self, UpdateType.PER_CAMERA_BEGIN)
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
            GlobalEvents.OnPingLocation.AddListener(self.EVENT_OnPing);
            GlobalEvents.OnLocateEmergency.AddListener(self.EVENT_OnLocateEmergency);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnDestroying);
        }

        [Restores(PING, "OnClearBindsInternal")]
        public static void Ping_OnClearBindsInternal(PlayerPingVisualBind self) {
            self.RemoveAllFX();
            if (self.m_isUpdating) {
                UpdateManager lateUpdates = SingletonManager<UpdateManager>.Instance;
                lateUpdates.Remove(ref self.HandleGroup.m_lateUpdateHandle, lateUpdates.m_lateUpdates);
                self.m_isUpdating = false;
            }
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
            GlobalEvents.OnPingLocation.RemoveListener(self.EVENT_OnPing);
            GlobalEvents.OnLocateEmergency.RemoveListener(self.EVENT_OnLocateEmergency);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnDestroying);
        }

        [Restores(PING, "EVENT_OnDestroying")]
        public static void Ping_EVENT_OnDestroying(PlayerPingVisualBind self, int a_obj) {
            if (!self.m_activeDirFXInstances.TryGetValue(a_obj, out PlayerPingVisualBind.DirFXInstance instance)) return;
            if (instance.m_dirPingFX != null) instance.m_dirPingFX.ReturnToPool(true);
            if (instance.m_currentTarget != null) instance.m_currentTarget.StopListen();
            self.m_activeDirFXInstances.Remove(a_obj);
        }

        [Restores(PING, "RemoveAllFX")]
        public static void Ping_RemoveAllFX(PlayerPingVisualBind self) {
            if (self.m_selfPingFX != null) {
                self.m_selfPingFX.ReturnToPool(true);
                self.m_selfPingFX = null;
            }
            foreach (PlayerPingVisualBind.DirFXInstance instance in self.m_activeDirFXInstances.Values) {
                if (instance.m_dirPingFX != null) instance.m_dirPingFX.ReturnToPool(true);
                if (instance.m_currentTarget != null) instance.m_currentTarget.StopListen();
            }
            self.m_activeDirFXInstances.Clear();
        }

        [Restores(PING, "EVENT_OnPing")]
        public static void Ping_EVENT_OnPing(PlayerPingVisualBind self, int a_target) {
            if (self.m_actorId == a_target) {
                self.ShowPingSource();
            } else {
                if (!SingletonManager<PlayerManager>.Instance.IsLocalPlayer(self.m_actorId)) return;
                self.ShowPingTo(a_target);
            }
            self.OnPingStartUpdating();
        }

        [Restores(PING, "EVENT_OnLocateEmergency")]
        public static void Ping_EVENT_OnLocateEmergency(PlayerPingVisualBind self) {
            int count = SingletonManager<ActorManager>.Instance.m_emergencies.Count;
            foreach (int emergency in SingletonManager<ActorManager>.Instance.m_emergencies) self.ShowPingTo(emergency);
            if (count > 0) self.OnPingStartUpdating();
        }

        [Restores(PING, "OnPingStartUpdating")]
        public static void Ping_OnPingStartUpdating(PlayerPingVisualBind self) {
            if (self.m_isUpdating) return;
            self.m_isUpdating = true;
            // inlined UpdateManager.Add(self, UpdateType.LATE)
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
        }

        [Restores(PING, "OnPingStopUpdating")]
        public static void Ping_OnPingStopUpdating(PlayerPingVisualBind self) {
            if (!self.m_isUpdating) return;
            if (self.m_selfPingFX != null) return;
            if (self.m_activeDirFXInstances.Count > 0) return;
            self.m_isUpdating = false;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
        }

        // Native does not call base.OnLateUpdate.
        [Restores(PING, "OnLateUpdate")]
        public static void Ping_OnLateUpdate(PlayerPingVisualBind self) {
            foreach (KeyValuePair<int, PlayerPingVisualBind.DirFXInstance> entry in self.m_activeDirFXInstances) {
                PlayerPingVisualBind.DirFXInstance instance = entry.Value;
                instance.m_targetTime -= Time.deltaTime;
                instance.RefreshTarget(self.m_actorId);
                if (instance.m_targetTime > 0f) continue;
                instance.m_dirPingFX.ReturnToPool(true);
                if (instance.m_currentTarget != null) instance.m_currentTarget.StopListen();
                PlayerPingVisualBind.s_keysToRemove.Add(entry.Key);
            }
            if (PlayerPingVisualBind.s_keysToRemove.Count > 0) {
                foreach (int key in PlayerPingVisualBind.s_keysToRemove) self.m_activeDirFXInstances.Remove(key);
                self.OnPingStopUpdating();
            }
            PlayerPingVisualBind.s_keysToRemove.Clear();
            if (self.m_selfPingFX == null) return;
            self.m_selfTime -= Time.deltaTime;
            if (self.m_selfTime > 0f) return;
            self.m_selfPingFX.ReturnToPool(true);
            self.m_selfPingFX = null;
            self.OnPingStopUpdating();
        }

        [Restores(PING, "ShowPingSource")]
        public static void Ping_ShowPingSource(PlayerPingVisualBind self) {
            if (self.m_selfPingFX != null) self.m_selfPingFX.ReturnToPool(false);
            self.m_selfPingFX = SingletonManager<PlayerManager>.Instance.GetPingSelfPFX(self.m_actorId, self.transform);
            self.m_selfTime = 5f;
            self.OnPingStartUpdating();
            if (self.m_selfPingAudio != null) SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_selfPingAudio, true, false);
        }

        [Restores(PING, "ShowPingTo")]
        public static void Ping_ShowPingTo(PlayerPingVisualBind self, int a_actorId) {
            PositionModule.Component target = PositionModule.Component.Components.Get(a_actorId);
            PositionModule.Component source = PositionModule.Component.Components.Get(self.m_actorId);
            // inlined LevelPosition.WorldPosition (m_localOffsetRotation == 0 ? RawWorldPosition : RotatedWorldPosition)
            Vector3 targetPosition = target.GridWorldPosition;
            Vector3 sourcePosition = source.GridWorldPosition;
            if (!(Vector2.Distance(new Vector2(targetPosition.x, targetPosition.z), new Vector2(sourcePosition.x, sourcePosition.z)) > 2f)) return;
            if (self.m_activeDirFXInstances.TryGetValue(a_actorId, out PlayerPingVisualBind.DirFXInstance instance)) {
                instance.m_targetTime = 6f;
                return;
            }
            instance = new PlayerPingVisualBind.DirFXInstance();
            instance.m_dirPingFX = SingletonManager<PlayerManager>.Instance.GetPingDirectionPFX(a_actorId, self.transform);
            instance.m_dirPingVisMapper = instance.m_dirPingFX.GO.GetComponent<PingVisualMapper>();
            instance.m_targetTime = 6f;
            UIV_RoutedLocationWidget.PlayerLocationCache.StartListen(self.m_actorId, a_actorId, out instance.m_currentTarget);
            instance.RefreshTarget(self.m_actorId);
            self.m_activeDirFXInstances.Add(a_actorId, instance);
            if (self.m_targetPingAudio != null) SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_targetPingAudio, true, false);
        }

        // Native does not call base.OnPerCameraBegin.
        [Restores(PING, "OnPerCameraBegin")]
        public static void Ping_OnPerCameraBegin(PlayerPingVisualBind self, PlayerCamera a_playerCamera) {
            foreach (PlayerPingVisualBind.DirFXInstance instance in self.m_activeDirFXInstances.Values) {
                if (instance.m_dirPingVisMapper == null) continue;
                instance.m_dirPingVisMapper.SetVisible(self.m_actorId == a_playerCamera.Source.ActorId);
            }
        }

        [Restores(PING + "/DirFXInstance", "RefreshTarget")]
        public static void DirFX_RefreshTarget(PlayerPingVisualBind.DirFXInstance self, int a_actorId) {
            if (self.m_currentTarget == null) return;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component position)) return;
            float dx = self.m_currentTarget.TargetUnityPosition.x - position.UnityWorldPosition.x;
            float dz = self.m_currentTarget.TargetUnityPosition.z - position.UnityWorldPosition.z;
            float angle = Mathf.Atan2(dx, dz);
            if (self.m_dirPingFX != null)
                self.m_dirPingFX.GO.transform.rotation = Quaternion.Euler(0f, angle * 57.29578f, 0f);
            Vector3 current = position.UnityWorldPosition;
            Vector3 targetPosition = self.m_currentTarget.TargetUnityPosition;
            if (Vector2.Distance(new Vector2(current.x, current.z), new Vector2(targetPosition.x, targetPosition.z)) <= 2f) self.m_targetTime = 0f;
        }
    }
}
