using System;
using System.Collections.Generic;
using Animancer;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.UI.WorldSpace.Modules;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // ActorVisualDrone: the player's build drone. Hovers above its actor position (terrain height + offset + sine bob),
    // follows it with an exponential slerp fed through a second-order-dynamics solver, banks by its movement, tints its
    // material with the owning player's colour, plays the build animation / beam / ground fracture on ActorDrone.OnDroneEvent
    // and drives a looping rotor sound from its smoothed speed.
    // Translated from the native disassembly (objdis) + Ghidra pseudocode.
    public static class P4GVisB {
        const string D = "ActorVisualDrone";

        // PositionModule.Component.Position.WorldPosition (inlined in native)
        static Vector3 WorldPos(ref PosC a_posC) {
            ref var lp = ref PosC.__f_m_levelPosition(ref a_posC);
            return LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
        }

        // GridManager.Instance.m_indexToGrid[level] (inlined in native)
        static GridManager.Grid GridOf(ref PosC a_posC) =>
            SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref a_posC)).LevelIndex];

        [Restores(D, ".ctor")]
        public static void Ctor(ActorVisualDrone self) {
            self.m_droneMoveSpeed = 3f;
            self.m_droneRotateSpeed = 3f;
            self.m_droneAudioSloughSpeed = 3f;
            self.m_droneBaseRotation = Quaternion.identity;
            self.m_idleIDX = -1;
        }

        [Restores(D, ".cctor")]
        public static void Cctor() {
            ActorVisualDrone.s_droneVertOffset = 2f;
            ActorVisualDrone.s_droneStartOffset = new Vector3(-4f, 8f, 3f);
            ActorVisualDrone.s_triColor1 = Shader.PropertyToID("_TriColor1");
        }

        // Native does not call base.SetActorBindInternal; it inlines BeginDroneAudio and NetworkCallback.AddListener.
        [Restores(D, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisualDrone self, bool a_isFreshlyCreated) {
            self.InitDrone();
            self.SetDroneReady(a_isFreshlyCreated);
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            self.m_activeDroneLooping = audio.PlaySoundPositional(self.transform, self.m_droneLoopSound, false, true);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            int id = self.Id;
            int owner = info.GetDroneOwner(id, SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.ActorId);
            self.UpdatePlayerColor(owner);
            ActorDrone.OnDroneEvent.AddListener(new Action<int, TerrainType>(self.EVENT_OnDroneEvent));
            info.OnDroneInfoChanged.AddListener(new Action<int, int>(self.EVENT_OnDroneInfoChanged));
        }

        [Restores(D, "UpdatePlayerColor")]
        public static void UpdatePlayerColor(ActorVisualDrone self, int a_playerId) {
            if (self.m_materialInst == null) {
                self.m_materialInst = new Material(self.m_rendererRef.sharedMaterial);
                self.m_rendererRef.material = self.m_materialInst;
            }
            PlayerColourSO.PlayerColours[] colours = SingletonManager<PlayerManager>.Instance.m_playerColourData.Colours;
            Color c;
            if (a_playerId - 1 < colours.Length) c = colours[a_playerId - 1].BaseColour;
            else c = ColourUtils.GetRandomColour(a_playerId - 1, 0f, 1f);
            float a = (1f - (c.a + c.a)) * 0.33f + c.a + c.a;
            float r = (0.6f - c.r * 2f) * 0.33f + c.r * 2f;
            float g = (0.6f - (c.g + c.g)) * 0.33f + c.g + c.g;
            float b = (0.6f - (c.b + c.b)) * 0.33f + c.b + c.b;
            self.m_materialInst.SetColor(ActorVisualDrone.s_triColor1, new Color(r, g, b, a));
        }

        // Native inlines the SODSolverV3 constructor, AnimancerComponent.Layers[i], AnimancerLayer.SetMask and
        // AnimancerState.Events.OnEnd.
        [Restores(D, "InitDrone")]
        public static void InitDrone(ActorVisualDrone self) {
            if (self.m_SODPos == null) {
                Vector3 constants = self.m_droneSODPos;
                Vector3 start = Vector3.zero;
                SODSolverV3 solver = new SODSolverV3(constants.x, constants.y, constants.z, start);
                // inlined constructor body (the game constructor is still a placeholder)
                solver.SetConstants(constants.x, constants.y, constants.z);
                SODSolverV3.__f_statePrev(solver) = start;
                SODSolverV3.__f_stateEval(solver) = start;
                SODSolverV3.__f_stateVel(solver) = Vector3.zero;
                self.m_SODPos = solver;
            }
            if (self.m_droneAnimancer != null) {
                self.m_droneIdleLayer = self.m_droneAnimancer.Layers[0];
                self.m_droneAnimancer.Layers[0].SetMask(self.m_droneMaskNoRotors);
                if (self.m_droneIdleLayer.IsAnyStatePlaying()) self.m_droneIdleLayer.CurrentState.Destroy();
                ITransition idle = self.m_droneIdleTransition;
                self.m_droneIdleState = self.m_droneIdleLayer.Play(idle, idle.FadeDuration, idle.FadeMode);
                self.m_droneIdleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
                self.m_droneActionLayer = self.m_droneAnimancer.Layers[1];
                self.m_droneAnimancer.Layers[1].SetMask(self.m_droneMaskNoRotors);
                if (self.m_droneActionLayer.IsAnyStatePlaying()) self.m_droneActionLayer.CurrentState.Destroy();
            }
        }

        // Native does not call base.OnDestroy.
        [Restores(D, "OnDestroy")]
        public static void OnDestroy(ActorVisualDrone self) {
            if (self.m_materialInst != null) UnityEngine.Object.Destroy(self.m_materialInst);
        }

        // Native does not call base.ReturnVisualInternal; it inlines EndDroneAudio and NetworkCallback.RemoveListener.
        [Restores(D, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisualDrone self) {
            self.m_droneActionState = null;
            if (self.m_activeDroneLooping != null) {
                self.m_activeDroneLooping.FadeDownAndRemove(0.5f);
                self.m_activeDroneLooping = null;
            }
            ActorDrone.OnDroneEvent.RemoveListener(new Action<int, TerrainType>(self.EVENT_OnDroneEvent));
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            info.OnDroneInfoChanged.RemoveListener(new Action<int, int>(self.EVENT_OnDroneInfoChanged));
        }

        [Restores(D, "EVENT_OnDroneInfoChanged")]
        public static void EVENT_OnDroneInfoChanged(ActorVisualDrone self, int a_playerId, int a_droneId) {
            if (a_droneId != self.Id) return;
            self.UpdatePlayerColor(a_playerId);
        }

        [Restores(D, "EVENT_OnDroneEvent")]
        public static void EVENT_OnDroneEvent(ActorVisualDrone self, int a_droneId, TerrainType a_terrainType) {
            if (a_droneId != self.Id) return;
            self.DroneBuildAction(a_terrainType);
        }

        // Native inlines GetDroneStartPos and SODSolverV3.Reset(pos, true).
        [Restores(D, "SetDroneReady")]
        public static void SetDroneReady(ActorVisualDrone self, bool a_isFreshlyCreated) {
            Vector3 pos;
            if (!a_isFreshlyCreated) pos = self.GetDroneTargetPos();
            else {
                PosC posC = PosC.Components.Get(self.Id);
                pos = posC.UnityWorldPosition + ActorVisualDrone.s_droneStartOffset;
            }
            self.transform.position = pos;
            SODSolverV3 solver = self.m_SODPos;
            SODSolverV3.__f_statePrev(solver) = pos;
            SODSolverV3.__f_stateEval(solver) = pos;
            SODSolverV3.__f_stateVel(solver) = Vector3.zero;
        }

        // Native does not call base.SyncTransformWithMode; it inlines UpdateDroneAudio at the end.
        [Restores(D, "SyncTransformWithMode")]
        public static void SyncTransformWithMode(ActorVisualDrone self, ActorVisual.ETransformUpdateMode a_syncTransformMode) {
            Vector3 current = self.transform.position;
            Vector3 rootBefore = self.m_droneRootTransform.position;
            Vector3 target = self.GetDroneTargetPos();
            float moveBlend = 1f - Mathf.Exp(-self.m_droneMoveSpeed * Time.deltaTime);
            Vector3 slerped = Vector3.Slerp(current, target, moveBlend);
            SODSolverV3 solver = self.m_SODPos;
            Vector3 evaluated = solver.Evaluate(Time.deltaTime, slerped);
            self.transform.position = evaluated;

            float moveX = (current.x - slerped.x) * self.m_droneRotateMoveScale.x;
            if (-1f > moveX) moveX = -1f;
            else if (moveX > 1f) moveX = 1f;
            float moveZ = (current.z - slerped.z) * self.m_droneRotateMoveScale.z;
            if (-1f > moveZ) moveZ = -1f;
            else if (moveZ > 1f) moveZ = 1f;
            // Quaternion.Euler(x, y, z) inlined (components * Deg2Rad -> Internal_FromEulerRad)
            Quaternion targetRot = self.m_droneBaseRotation * Quaternion.Euler(
                moveZ * self.m_droneRotateDeg.x, moveX * self.m_droneRotateDeg.y, moveX * self.m_droneRotateDeg.z);
            Transform t = self.transform;
            Quaternion currentRot = self.transform.rotation;
            float rotateBlend = 1f - Mathf.Exp(-self.m_droneRotateSpeed * Time.deltaTime);
            t.rotation = Quaternion.Slerp(currentRot, targetRot, rotateBlend);

            float deltaTime = Time.deltaTime;
            if (0f >= deltaTime) deltaTime = 0.01f;
            Vector3 rootAfter = self.m_droneRootTransform.position;
            float speed = (rootBefore - rootAfter).magnitude / deltaTime;
            float previous = self.m_droneSmoothVel;
            float blend = 1f - Mathf.Exp(-self.m_droneAudioSloughSpeed * deltaTime);
            if (0f > blend) blend = 0f;
            else if (blend > 1f) blend = 1f;
            self.m_droneSmoothVel = (speed - previous) * blend + previous;
            self.UpdateTargetActiveFX();
            self.UpdateDroneAudio();
        }

        [Restores(D, "GetDroneStartPos")]
        public static Vector3 GetDroneStartPos(ActorVisualDrone self) {
            PosC posC = PosC.Components.Get(self.Id);
            return posC.UnityWorldPosition + ActorVisualDrone.s_droneStartOffset;
        }

        [Restores(D, "GetDroneTargetPos")]
        public static Vector3 GetDroneTargetPos(ActorVisualDrone self) {
            PosC posC = PosC.Components.Get(self.Id);
            Vector3 result = posC.UnityWorldPosition;
            GridManager.Grid grid = GridOf(ref posC);
            Vector3 world = WorldPos(ref posC);
            if (grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z)), out GridCell cell))
                result.y = cell.Terrain.m_heightBasis;
            result.y += ActorVisualDrone.s_droneVertOffset;
            float y = result.y;
            result.y = Mathf.Sin(Time.time * self.m_droneBobbing.x) * self.m_droneBobbing.y + y;
            return result;
        }

        [Restores(D, "UpdateTargetActiveFX")]
        public static void UpdateTargetActiveFX(ActorVisualDrone self) {
            if (self.m_activeTargetFX == null) return;
            if (!self.m_activeTargetFX.IsAlive(true)) {
                self.m_activeTargetFX = null;
                return;
            }
            Transform fx = self.m_activeTargetFX.transform;
            Vector3 targetPos = self.m_targetFXPos;
            Vector3 fxPos = self.m_activeTargetFX.transform.position;
            fx.rotation = Quaternion.LookRotation(targetPos - fxPos, Vector3.forward);
        }

        [Restores(D, "BeginDroneAudio")]
        public static void BeginDroneAudio(ActorVisualDrone self) {
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            self.m_activeDroneLooping = audio.PlaySoundPositional(self.transform, self.m_droneLoopSound, false, true);
        }

        // Native inlines Mathf.Clamp01, AudioEvent.SetPitchImmediate and SetModVolumeImmediate.
        [Restores(D, "UpdateDroneAudio")]
        public static void UpdateDroneAudio(ActorVisualDrone self) {
            float pitch = self.m_droneSmoothVel * 0.3f;
            if (0f > pitch) pitch = 0f;
            else if (pitch > 1f) pitch = 1f;
            self.m_activeDroneLooping.SetPitchImmediate(pitch * 0.8f + 0.9f);
            float volume = self.m_droneSmoothVel * 0.25f;
            if (0f > volume) volume = 0f;
            else if (volume > 1f) volume = 1f;
            self.m_activeDroneLooping.SetModVolumeImmediate(volume * 0.45f + 0.25f);
        }

        // Native inlines AudioEvent.FadeDownAndRemove(0.5f).
        [Restores(D, "EndDroneAudio")]
        public static void EndDroneAudio(ActorVisualDrone self) {
            if (self.m_activeDroneLooping == null) return;
            self.m_activeDroneLooping.FadeDownAndRemove(0.5f);
            self.m_activeDroneLooping = null;
        }

        [Restores(D, "ChooseIdleRandom")]
        public static void ChooseIdleRandom(ActorVisualDrone self) {
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (0.66f > UnityEngine.Random.value)
                self.m_idleIDX = UnityEngine.Random.Range(0, self.m_droneIdleSpiceClips.Length);
            self.m_droneIdleState.Time = 0f;
            AnimancerState state = self.m_droneIdleState;
            AnimationClip clip = self.m_idleIDX < 0 ? self.m_droneIdleBaseClip : self.m_droneIdleSpiceClips[self.m_idleIDX];
            state.Clip = clip;
        }

        // The three native local functions (<DroneBuildAction>g__PlayPootSound|52_0, g__BeginTargetActiveFX|52_1,
        // g__UpdateTargetActiveFX|52_2) take the compiler-generated closure struct by ref and cannot be bound: they are
        // written as C# local functions here (the first two are inlined in native as well).
        [Restores(D, "DroneBuildAction")]
        public static void DroneBuildAction(ActorVisualDrone self, TerrainType a_terrainType) {
            Vector3 targetFXPos = default;
            ParticleSystem activeTargetFX = null;

            void PlayPootSound() {
                AudioManager audio = SingletonManager<AudioManager>.Instance;
                audio.PlaySoundPositional(self.transform.position, self.m_dronePootSound, false, false);
            }

            void UpdateTargetActiveFX() {
                if (activeTargetFX == null) return;
                if (!activeTargetFX.IsAlive(true)) {
                    activeTargetFX = null;
                    return;
                }
                Transform fx = activeTargetFX.transform;
                Vector3 targetPos = targetFXPos;
                Vector3 fxPos = activeTargetFX.transform.position;
                fx.rotation = Quaternion.LookRotation(targetPos - fxPos, Vector3.forward);
            }

            void BeginTargetActiveFX(ParticleSystem a_fxCandidate, Vector3 a_targetPos) {
                targetFXPos = a_targetPos;
                activeTargetFX = a_fxCandidate;
                activeTargetFX.Play(true);
                UpdateTargetActiveFX();
            }

            if (self.m_droneActionState != null) self.m_droneActionState.Stop();
            ITransition build = self.m_droneBuildTransition;
            self.m_droneActionState = self.m_droneActionLayer.Play(build, build.FadeDuration, build.FadeMode);
            Vector3 pos = self.transform.position;
            PlayPootSound();
            BeginTargetActiveFX(self.m_buildBeamFX, pos);
            if (a_terrainType == null) return;
            Vector3 tint = a_terrainType.m_colorLX_V3;
            PosC posC = PosC.Components.Get(self.Id);
            GridManager.Grid grid = GridOf(ref posC);
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, pos);
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(gridPos.x), Mathf.FloorToInt(gridPos.z)), out GridCell cell)) return;
            Vector3 cellWorld = GridHelper.GridToUnityWorldSpace(grid, cell.WorldPosition);
            float z = cellWorld.z + 0.5f;
            float x = cellWorld.x + 0.5f;
            float y = cell.Terrain.m_heightBasis;
            GroundFracture[] fractures = self.m_groundFractureRef;
            GroundFracture fracture = fractures[self.m_fractureIDX % fractures.Length];
            self.m_fractureIDX++;
            fracture.transform.position = new Vector3(x, y, z);
            fracture.PlayGroundFracture(tint, self.m_groundFracOriginT);
        }
    }
}
