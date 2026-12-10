using System;
using System.Collections.Generic;
using Core;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Audio;
using Core.Calendar;
using Core.Cameras;
using Core.Managers;
using Core.Managers.Common;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using SpawnerC = Core.Actors.Modules.Spawning.SpawnerModule.Component;
using SpawnerState = Core.Actors.Modules.Spawning.SpawnerModule.Component.EState;

namespace GGT.Recovery.States {
    // VisualPlayerLightBind.OnPerCameraBegin (the player fill light that follows the camera direction and takes an
    // inverted sun tint) and VisualSpawnerBind (the vehicle that drives a spawner in / out of its spawn hub: animation
    // clip sync, threshold sounds and trailing objects shown / hidden by line percent).
    // Translated from the native disassembly (objdis).
    public static class P4GVisD {
        const string S = "VisualSpawnerBind";

        // ---------------------------------------------------------------- VisualPlayerLightBind
        [Restores("VisualPlayerLightBind", "OnPerCameraBegin")]
        public static void Light_OnPerCameraBegin(VisualPlayerLightBind self, PlayerCamera a_playerCamera) {
            if (self.m_actorId != a_playerCamera.LocalSource.ActorId) {
                self.m_lightRef.enabled = false;
                return;
            }
            EnviroDataSO enviro = SingletonManager<EnviroManager>.Instance.GetActiveEnviro(a_playerCamera.LocalSource.LocalId);
            if (!(enviro != null ? enviro.m_NeedsPlayerLighting : false)) {
                self.m_lightRef.enabled = false;
                return;
            }
            Vector3 forward = a_playerCamera.Camera.transform.forward;
            Vector3 basis = self.m_localPosBasis;
            Vector3 bias = self.m_lightRef.transform.parent.InverseTransformDirection(new Vector3(forward.x, 0f, forward.z) * self.m_cameraDirBias);
            self.m_lightRef.transform.localPosition = basis + bias;
            SharedRenderParamsSO shared = RenderManager.GetActiveSharedRenderParams();
            if (shared != null) {
                Color sun = shared.m_timeOfDayParams.sunCol;
                float max = Mathf.Max(0f, sun.r, sun.g, sun.b) + 0.5f;
                self.m_lightRef.color = new Color(Mathf.Max(0f, 2f - sun.r / max), Mathf.Max(0f, 2f - sun.g / max), Mathf.Max(0f, 2f - sun.b / max), sun.a);
            }
            self.m_lightRef.enabled = true;
        }

        // ---------------------------------------------------------------- VisualSpawnerBind
        [Restores(S, "OnSetBindsInternal")]
        public static void OnSetBindsInternal(VisualSpawnerBind self, bool a_isFreshlyCreated) {
            self.m_prevPercent = -99f;
            if (self.m_animSyncType == VisualSpawnerBind.AnimSyncType.ANIMATOR_CLIP && self.m_animationRef != null) {
                self.m_animationRef.Stop();
                self.m_animState = self.m_animationRef.PlayQueued(self.m_animationClip.name, QueueMode.PlayNow, PlayMode.StopSameLayer);
                self.m_animState.enabled = true;
                self.m_animState.weight = 1f;
                self.m_animState.speed = 0f;
                self.m_animState.normalizedTime = 0f;
                UpdateManager updates = UpdateManager.Instance;
                updates.Add(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
            }
            ComponentManager.Instance.Events.AddEventListener<PosC>(self.m_actorId, new EventDelegate(self.UpdateSpawnerVis));
            self.UpdateSpawnerVis(self.m_actorId);
        }

        [Restores(S, "OnClearBindsInternal")]
        public static void OnClearBindsInternal(VisualSpawnerBind self) {
            ComponentManager.Instance.Events.RemoveEventListener<PosC>(self.m_actorId, new EventDelegate(self.UpdateSpawnerVis));
            if (self.m_animSyncType == VisualSpawnerBind.AnimSyncType.ANIMATOR_CLIP && self.m_animationRef != null) {
                UpdateManager updates = UpdateManager.Instance;
                updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
            }
        }

        // Native inlines EvaluateAnimSync.
        [Restores(S, "OnLateUpdate")]
        public static void OnLateUpdate(VisualSpawnerBind self) {
            if (!SpawnerC.Components.TryGet(self.m_actorId, out SpawnerC spawnerC)) return;
            float percent = spawnerC.Progress.GetPercentComplete(SingletonManager<CalendarManager>.Instance.m_time);
            switch (spawnerC.State) {
                case SpawnerState.Idle: percent = 0f; break;
                case SpawnerState.In: percent *= 0.5f; break;
                case SpawnerState.Spawn: percent = 0.5f; break;
                case SpawnerState.Out: percent = percent * 0.5f + 0.5f; break;
            }
            self.EvaluateAnimSync(percent);
        }

        // Native inlines SoundAtPercent.Evaluate, GetLinePercent and SetShowHide.
        [Restores(S, "UpdateSpawnerVis")]
        public static void UpdateSpawnerVis(VisualSpawnerBind self, int a_actorId) {
            if (!SpawnerC.Components.TryGet(a_actorId, out SpawnerC spawnerC)) return;
            if (!HubC.Components.TryGet(spawnerC.SpawnHubId, out HubC hubC)) return;
            bool isIn = spawnerC.State == SpawnerState.In;
            SpawnHubModule hub = hubC.Source;
            PosC hubPosC = PosC.Components.Get(spawnerC.SpawnHubId);
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals) && visuals.TryGetVisualForActor(a_actorId, out ActorVisual visual))
                visual.SyncTransformWithMode(visual.m_transformUpdateMode);
            hub.SpawnInPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 inPos, out Quaternion heading);
            hub.LocalDockPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 dockPos, out heading);
            hub.SpawnOutPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 outPos, out heading);
            Vector3 start = (isIn ? inPos : dockPos) + hubPosC.UnityWorldPosition;
            Vector3 end = (isIn ? dockPos : outPos) + hubPosC.UnityWorldPosition;
            float distance = (start - end).magnitude;
            float percent = 0f;
            switch (spawnerC.State) {
                case SpawnerState.In:
                case SpawnerState.Out:
                    percent = (self.transform.position - start).magnitude / distance;
                    break;
                case SpawnerState.Spawn:
                    percent = 1f;
                    break;
            }
            if (self.m_prevPercent < 0f) self.m_prevPercent = percent;
            for (int i = 0; i < self.m_soundEvents.Length; i++)
                self.m_soundEvents[i].Evaluate(self.transform, self.m_prevPercent, percent, spawnerC.State);
            self.m_prevPercent = percent;
            if (!self.m_hideShowAtPercent) return;
            for (int i = 0; i < self.m_trailingObjects.Length; i++) {
                float linePercent = isIn
                    ? self.GetLinePercent(start, end, self.m_trailingObjects[i].position)
                    : self.GetLinePercent(end, start, self.m_trailingObjects[i].position);
                self.SetShowHide(self.m_trailingObjects[i].gameObject, linePercent > self.m_hideShowPercent);
            }
        }

        [Restores(S, "GetLinePercent")]
        public static float GetLinePercent(VisualSpawnerBind self, Vector3 start, Vector3 end, Vector3 point) {
            Vector3 line = end - start;
            return Vector3.Dot(point - start, line) / Vector3.Dot(line, line);
        }

        [Restores(S, "EvaluateAnimSync")]
        public static void EvaluateAnimSync(VisualSpawnerBind self, float a_percent) {
            if (self.m_animSyncType == VisualSpawnerBind.AnimSyncType.ANIMATOR_CLIP) self.m_animState.normalizedTime = a_percent;
        }

        [Restores(S, "SetShowHide")]
        public static void SetShowHide(VisualSpawnerBind self, GameObject a_go, bool a_isVisible) {
            a_go.SetActive(a_isVisible);
        }

        // Plays the sound when the percent crosses the threshold in the direction of the entry: upwards for "trans in"
        // entries (spawner state In or Spawn), downwards for the others.
        [Restores("VisualSpawnerBind/SoundAtPercent", "Evaluate")]
        public static void SoundAtPercent_Evaluate(VisualSpawnerBind.SoundAtPercent self, Transform t, float prevPercent, float derivedPercent, SpawnerState stateIn) {
            bool transIn = stateIn == SpawnerState.In ? true : stateIn == SpawnerState.Spawn;
            if (self.isTransIn != transIn) return;
            bool crossed;
            if (self.isTransIn) {
                if (!(self.threshold > prevPercent)) return;
                crossed = derivedPercent >= self.threshold;
            }
            else {
                if (!(prevPercent > self.threshold)) return;
                crossed = self.threshold >= derivedPercent;
            }
            if (!crossed) return;
            if (self.m_sfx != null) SingletonManager<AudioManager>.Instance.PlaySoundPositional(t, self.m_sfx, false, false);
        }
    }
}
