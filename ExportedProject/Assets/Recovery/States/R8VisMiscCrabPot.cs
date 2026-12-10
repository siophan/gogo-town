using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Audio;
using Core.Common.Data;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Input.Wrapper;
using Core.Rumble;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Visuals.Types;
using UnityEngine;
using LP = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // ActorVisual_CrabPotCrane: lowers / raises the crab pot between the crane start point and the water surface of the
    // cell in front of the crane while the actor's "working" state (ActorStateModule state 3) changes, plays the reel
    // sound + rumble + release animation, the splash FX, and keeps a "ready" splash loop while the storage is full.
    // Translated from ActorVisual_CrabPotCrane.txt (+ objdis for the float math).
    public static class R8VisMiscCrabPot {
        const string VC = "Core.Visuals.Types.ActorVisual_CrabPotCrane";

        static ComponentManagerEvents Events => ComponentManager.Instance.Events;

        [Restores(VC, ".ctor")]
        public static void Ctor(ActorVisual_CrabPotCrane self) {
            self.m_lifeSpan = 0.5f;
        }

        // Native does not call base.SetActorBindInternal; it tail-calls the virtual SetSampledYPos(true) (slot 30).
        [Restores(VC, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_CrabPotCrane self, bool a_isFreshlyCreated) {
            self.SetSampledYPos(true);
        }

        // Native does not call base.OnActorBindInternal.
        [Restores(VC, "OnActorBindInternal")]
        public static void OnActorBindInternal(ActorVisual_CrabPotCrane self) {
            Events.AddEventListener<ActorStateModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStateChange));
            Events.AddEventListener<StorageModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStorageChange));
            self.SetState(true);
            self.UpdateReadyFXState(true);
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VC, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_CrabPotCrane self) {
            self.m_progress = 0f;
            Events.RemoveEventListener<ActorStateModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStateChange));
            Events.RemoveEventListener<StorageModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStorageChange));
            self.RemoveFX(true);
            if (!self.m_isAnimating) return;
            self.m_animState.Stop();
            self.m_isAnimating = false;
        }

        [Restores(VC, "EVENT_OnStateChange")]
        public static void EVENT_OnStateChange(ActorVisual_CrabPotCrane self, int a_actorId) {
            self.SetState(false);
            self.UpdateReadyFXState(false);
        }

        [Restores(VC, "EVENT_OnStorageChange")]
        public static void EVENT_OnStorageChange(ActorVisual_CrabPotCrane self, int a_actorId) => self.UpdateReadyFXState(false);

        [Restores(VC, "UpdateReadyFXState")]
        public static void UpdateReadyFXState(ActorVisual_CrabPotCrane self, bool a_immediate) {
            if (!StorageModule.Component.Components.TryGet(self.Id, out StorageModule.Component storageC)) return;
            if (storageC.IsFull && self.m_isActivated) {
                if (self.m_activeReadyFX != null) return;
                self.m_activeReadyFX = GenericPooling.GetParticleObjectFromPool(self.m_splashReadyFXPrefab, self.m_waterRing.transform, false);
                return;
            }
            if (self.m_activeReadyFX != null) self.RemoveFX(a_immediate);
        }

        [Restores(VC, "RemoveFX")]
        public static void RemoveFX(ActorVisual_CrabPotCrane self, bool a_immediate) {
            if (self.m_activeReadyFX != null) self.m_activeReadyFX.ReturnToPool(a_immediate);
            self.m_activeReadyFX = null;
        }

        [Restores(VC, "SetState")]
        public static void SetState(ActorVisual_CrabPotCrane self, bool a_force) {
            if (!ActorStateModule.Component.Components.TryGet(self.Id, out ActorStateModule.Component stateC)) return;
            self.m_isActivated = stateC.States.Contains((ActorStateModule.EState)3);
            if (a_force) self.Snap(self.m_isActivated);
            else self.m_isLowering = true;
        }

        [Restores(VC, "Snap")]
        public static void Snap(ActorVisual_CrabPotCrane self, bool a_isWorking) {
            self.m_progress = a_isWorking ? 1f : 0f;
            self.m_isLowering = false;
            if (self.m_isAnimating) {
                self.m_animState.StartFade(0f, 0.15f);
                self.m_isAnimating = false;
            }
            self.SetPosition(a_isWorking ? 1f : 0f);
        }

        // Native inlines Mathf.Clamp01.
        [Restores(VC, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_CrabPotCrane self) {
            if (!self.m_isLowering) {
                self.SetPosition(self.m_isActivated ? 1f : 0f);
                return;
            }
            float step = SingletonManager<TimeManager>.Instance.AppTime_LastDelta / self.m_lifeSpan;
            float progress = self.m_isActivated ? self.m_progress + step : self.m_progress - step;
            self.m_progress = progress;
            if (0f > progress) progress = 0f;
            else if (progress > 1f) progress = 1f;
            self.SetPosition(progress);
            if (0f >= self.m_progress || self.m_progress >= 1f) {
                self.m_isLowering = false;
                self.Snap(self.m_isActivated);
                if (self.m_progress < 1f) return;
                GenericPooling.GetParticleObjectFromPool(self.m_splashEnterFXPrefab, self.m_waterRing.position, Quaternion.identity, true, 1);
                return;
            }
            if (self.m_isAnimating) return;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 position = self.RotationTransform.position;
            SoundData sound = self.m_isActivated ? self.m_reelDownAudio : self.m_reelUpAudio;
            audio.PlaySoundPositional(position, sound, true, false);
            self.InteractRumble();
            self.m_animState = self.m_animancer.Play(self.m_onReleasingAnim);
            self.m_isAnimating = true;
        }

        // Rumbles the local player whose active action map is provided by this crane.
        [Restores(VC, "InteractRumble")]
        public static void InteractRumble(ActorVisual_CrabPotCrane self) {
            int playerActor = 0;
            foreach (PlayerWrapper_Local player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                if (player.ActorId <= 0) continue;
                if (!ActionMapModule.Component.Components.TryGet(player.ActorId, out ActionMapModule.Component actionMapC)) continue;
                if (ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Provider != self.Id) continue;
                playerActor = player.ActorId;
                break;
            }
            if (playerActor <= 0) return;
            RumbleCollection.RumbleOpData data = DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(self.RumbleCrane, null);
            if (data != null) RumbleController.AddPulse(playerActor, ref data);
        }

        // Native inlines GridHelper world->cell clamping and the cell lookup in front of the crane (the cell (0, -1) rotated
        // by the footprint rotation), then places the pot between the start point and that cell's terrain height.
        [Restores(VC, "SetPosition")]
        public static void SetPosition(ActorVisual_CrabPotCrane self, float a_normalizedProgress) {
            if (!PositionModule.Component.Components.TryGet(self.Id, out PositionModule.Component positionC)) return;
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.Id);
            ref LP levelPos = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LP.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return;
            Vector3 world = LP.__f_m_localOffsetRotation(ref levelPos) != 0 ? LP.__bf_RotatedWorldPosition(ref levelPos) : LP.__bf_RawWorldPosition(ref levelPos);
            int cellX = Mathf.FloorToInt(world.x);
            int cellZ = Mathf.FloorToInt(world.z);
            if (cellX < 0) cellX = 0;
            else if (cellX > grid.Width - 1) cellX = grid.Width - 1;
            if (cellZ < 0) cellZ = 0;
            else if (cellZ > grid.Height - 1) cellZ = grid.Height - 1;
            Vector2 front = Vector2Extensions.RotateAroundPoint(new Vector2(0f, -1f), Vector2.zero, (float)footprintC.LocalRotation);
            int targetX = Mathf.RoundToInt(front.x) + cellX;
            int targetZ = Mathf.RoundToInt(front.y) + cellZ;
            float fx = targetX;
            float fz = targetZ;
            if (0f > fx) fx = 0f;
            else if (fx > (float)(grid.Width - 1)) fx = grid.Width - 1;
            if (0f > fz) fz = 0f;
            else if (fz > (float)(grid.Height - 1)) fz = grid.Height - 1;
            int index = (int)fz * grid.Width + (int)fx;
            if (index < 0 || index >= grid.TotalCells) return;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[index];
            float height = cell.Terrain.m_heightBasis;
            Vector3 start = self.m_startPos.position;
            Vector3 startY = self.m_startPos.position;
            float potY = (height + self.m_floorOffset) * a_normalizedProgress + startY.y;
            self.m_potTarget.position = new Vector3(start.x, potY, start.z);
            self.m_waterRing.position = new Vector3(start.x, height + 0.005f, start.z);
            float ring = a_normalizedProgress * 4f + 0.001f;
            if (0f > ring) ring = 0f;
            else if (ring > 1f) ring = 1f;
            self.m_waterRing.localScale = Vector3.one * ring;
        }
    }
}
