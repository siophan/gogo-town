using System;
using Animancer;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Audio;
using Core.Commands;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Placement visual modules: PlacementVisualModuleBase, PlacementDrone, ActorDrone (+ its network commands),
    // ActorVisualisationModule, BoundsVisualisationModule.BoundsColors (ISIL PlacementVisualModuleBase.txt, PlacementDrone.txt,
    // ActorDrone*.txt, ActorVisualisationModule.txt; float maths read from objdis).
    // PlacementVisualModuleBase virtual slots: 4 CreateInternal, 5 ActivateInternal, 6 DeactivateInternal.
    public static class R8PlaceModsDrone {
        const string BASE = "Core.UI.WorldSpace.Modules.PlacementVisualModuleBase";
        const string PD = "Core.UI.WorldSpace.Modules.PlacementDrone";
        const string AD = "Core.UI.WorldSpace.Modules.ActorDrone";
        const string CREATE = "Core.UI.WorldSpace.Modules.ActorDrone/CMD_CreateDrone_Request";
        const string SETPOS = "Core.UI.WorldSpace.Modules.ActorDrone/CMD_SetDronePosition";
        const string DISMISS = "Core.UI.WorldSpace.Modules.ActorDrone/CMD_DismissDrone";
        const string AVM = "Core.UI.WorldSpace.Modules.ActorVisualisationModule";
        const string BCOL = "Core.UI.WorldSpace.Modules.BoundsVisualisationModule/BoundsColors";

        // ---------------- PlacementVisualModuleBase ----------------

        [Restores(BASE, "Create")]
        public static void Base_Create(PlacementVisualModuleBase self, PlacementVisual a_visual) {
            self.Parent = a_visual;
            self.CreateInternal();
        }

        [Restores(BASE, "CreateInternal")]
        public static void Base_CreateInternal(PlacementVisualModuleBase self) { }

        [Restores(BASE, "Activate")]
        public static void Base_Activate(PlacementVisualModuleBase self) {
            if (self.IsActive) return;
            self.IsActive = true;
            self.ActivateInternal();
        }

        [Restores(BASE, "ActivateInternal")]
        public static void Base_ActivateInternal(PlacementVisualModuleBase self) { }

        [Restores(BASE, "Deactivate")]
        public static void Base_Deactivate(PlacementVisualModuleBase self) {
            if (!self.IsActive) return;
            self.IsActive = false;
            self.DeactivateInternal();
        }

        [Restores(BASE, "DeactivateInternal")]
        public static void Base_DeactivateInternal(PlacementVisualModuleBase self) { }

        [Restores(BASE, "OnLateUpdate")]
        public static void Base_OnLateUpdate(PlacementVisualModuleBase self) { }

        [Restores(BASE, "OnSuccessAction")]
        public static void Base_OnSuccessAction(PlacementVisualModuleBase self, InventoryMode a_mode) { }

        [Restores(BASE, "OnWorldPositionSet")]
        public static void Base_OnWorldPositionSet(PlacementVisualModuleBase self) { }

        [Restores(BASE, "SetVisible")]
        public static void Base_SetVisible(PlacementVisualModuleBase self, bool a_bIsVisible) { }

        [Restores(BASE, "ClearValidationMode")]
        public static void Base_ClearValidationMode(PlacementVisualModuleBase self) { }

        [Restores(BASE, "OnGridPositionSet")]
        public static void Base_OnGridPositionSet(PlacementVisualModuleBase self, Vector3 a_visualPosition) { }

        [Restores(BASE, ".ctor")]
        public static void Base_Ctor(PlacementVisualModuleBase self) { }

        // ---------------- PlacementDrone ----------------

        [Restores(PD, "CreateInternal")]
        public static void PD_CreateInternal(PlacementDrone self) {
            self.InitDrone();
        }

        // Native ActivateInternal and ActivateDrone are the same folded body.
        [Restores(PD, "ActivateInternal")]
        public static void PD_ActivateInternal(PlacementDrone self) {
            PD_ActivateDrone(self);
        }

        [Restores(PD, "ActivateDrone")]
        public static void PD_ActivateDrone(PlacementDrone self) {
            if (self.m_isDroneReady) self.SetDroneReady();
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Transform droneT = self.m_droneGameObject.transform;
            self.m_activeDroneLooping = audio.PlaySoundPositional(droneT, self.m_droneLoopSound, false, true);
        }

        // Native DeactivateInternal and EndDroneAudio are the same folded body.
        [Restores(PD, "DeactivateInternal")]
        public static void PD_DeactivateInternal(PlacementDrone self) {
            PD_EndDroneAudio(self);
        }

        [Restores(PD, "EndDroneAudio")]
        public static void PD_EndDroneAudio(PlacementDrone self) {
            self.m_activeDroneLooping.FadeDownAndRemove(0.5f); // inlined: m_fadeSpeed = 1 / 0.5, m_IsFadeDirUp = false
            self.m_activeDroneLooping = null;
        }

        [Restores(PD, "OnLateUpdate")]
        public static void PD_OnLateUpdate(PlacementDrone self) {
            if (self.m_isDroneReady) self.SimulateDrone();
        }

        [Restores(PD, "OnWorldPositionSet")]
        public static void PD_OnWorldPositionSet(PlacementDrone self) {
            if (!self.m_isDroneReady) self.SetDroneReady();
        }

        [Restores(PD, "OnSuccessAction")]
        public static void PD_OnSuccessAction(PlacementDrone self, InventoryMode a_mode) {
            self.DroneBuildAction(a_mode);
        }

        [Restores(PD, "InitDrone")]
        public static void PD_InitDrone(PlacementDrone self) {
            self.m_isDroneReady = false;
            self.m_droneGameObject.SetActive(false);
            if (self.m_SODPos == null) {
                self.m_SODPos = new SODSolverV3(self.m_droneSODPos.x, self.m_droneSODPos.y, self.m_droneSODPos.z, Vector3.zero);
            }
            if (!self.m_droneAnimancer) return;

            self.m_droneIdleLayer = self.m_droneAnimancer.Layers[0];
            self.m_droneAnimancer.Layers[0].SetMask(self.m_droneMaskNoRotors);
            if (self.m_droneIdleLayer.IsAnyStatePlaying()) self.m_droneIdleLayer.CurrentState.Destroy();
            self.m_droneIdleState = self.m_droneIdleLayer.Play(self.m_droneIdleTransition);
            self.m_droneIdleState.Events.OnEnd = self.ChooseIdleRandom;

            self.m_droneActionLayer = self.m_droneAnimancer.Layers[1];
            self.m_droneAnimancer.Layers[1].SetMask(self.m_droneMaskNoRotors);
            if (self.m_droneActionLayer.IsAnyStatePlaying()) self.m_droneActionLayer.CurrentState.Destroy();
        }

        [Restores(PD, "BeginDroneAudio")]
        public static void PD_BeginDroneAudio(PlacementDrone self) {
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Transform droneT = self.m_droneGameObject.transform;
            self.m_activeDroneLooping = audio.PlaySoundPositional(droneT, self.m_droneLoopSound, false, true);
        }

        [Restores(PD, "UpdateDroneAudio")]
        public static void PD_UpdateDroneAudio(PlacementDrone self) {
            self.m_activeDroneLooping.SetPitchImmediate(Mathf.Clamp01(self.m_droneSmoothVel * 0.3f) * 0.8f + 0.9f);
            self.m_activeDroneLooping.SetModVolumeImmediate(Mathf.Clamp01(self.m_droneSmoothVel * 0.25f) * 0.45f + 0.25f);
        }

        [Restores(PD, "PlayPootSound")]
        public static void PD_PlayPootSound(PlacementDrone self) {
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 pos = self.m_droneGameObject.transform.position;
            audio.PlaySoundPositional(pos, self.m_dronePootSound, false, false);
        }

        [Restores(PD, "SetDroneReady")]
        public static void PD_SetDroneReady(PlacementDrone self) {
            self.m_isDroneReady = true;
            self.m_droneGameObject.SetActive(true);
            Vector3 start = self.Parent.RawUnityPosition + PlacementDrone.s_droneStartOffset; // inlined GetDroneStartPos
            self.m_droneGameObject.transform.position = start;
            self.m_SODPos.Reset(start, true); // inlined
        }

        [Restores(PD, "GetDroneStartPos")]
        public static Vector3 PD_GetDroneStartPos(PlacementDrone self) {
            return self.Parent.RawUnityPosition + PlacementDrone.s_droneStartOffset;
        }

        [Restores(PD, "GetDroneTargetPos")]
        public static Vector3 PD_GetDroneTargetPos(PlacementDrone self) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.Parent.BoundLocalPlayerId];
            Vector3 pos = self.Parent.RawUnityPosition;
            Vector3 gridPos = self.Parent.RawGridPosition;
            if (grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(gridPos.x), Mathf.FloorToInt(gridPos.z)), out GridCell cell)) {
                pos.y = cell.Terrain.m_heightBasis;
            }
            pos.y += PlacementDrone.s_droneVertOffset;
            pos.y = pos.y + Mathf.Sin(Time.time * self.m_droneBobbing.x) * self.m_droneBobbing.y;
            return pos;
        }

        [Restores(PD, "UpdateParams")]
        public static void PD_UpdateParams(PlacementDrone self) {
            if (self.m_SODPos == null) return;
            self.m_SODPos.SetConstants(self.m_droneSODPos.x, self.m_droneSODPos.y, self.m_droneSODPos.z);
        }

        [Restores(PD, "SimulateDrone")]
        public static void PD_SimulateDrone(PlacementDrone self) {
            if (Time.deltaTime <= float.Epsilon) return;

            Vector3 dronePos = self.m_droneGameObject.transform.position;
            Vector3 rootPos = self.m_droneRootTransform.position;
            Vector3 target = self.GetDroneTargetPos();
            float moveT = 1f - Mathf.Exp(-self.m_droneMoveSpeed * Time.deltaTime);
            Vector3 smoothed = Vector3.Slerp(dronePos, target, moveT);
            Vector3 sod = self.m_SODPos.Evaluate(Time.deltaTime, smoothed);
            self.m_droneGameObject.transform.position = sod;

            // Tilt from how far the smoothed target moved this frame.
            float dx = Mathf.Clamp((dronePos.x - smoothed.x) * self.m_droneRotateMoveScale.x, -1f, 1f);
            float dz = Mathf.Clamp((dronePos.z - smoothed.z) * self.m_droneRotateMoveScale.z, -1f, 1f);
            Quaternion tilt = Quaternion.Euler(dz * self.m_droneRotateDeg.x, dx * self.m_droneRotateDeg.y, dx * self.m_droneRotateDeg.z);
            Quaternion desired = self.m_droneBaseRotation * tilt;
            Transform droneT = self.m_droneGameObject.transform;
            Quaternion current = self.m_droneGameObject.transform.rotation;
            float rotT = 1f - Mathf.Exp(-self.m_droneRotateSpeed * Time.deltaTime);
            droneT.rotation = Quaternion.Slerp(current, desired, rotT);

            float dt = Time.deltaTime;
            if (dt <= 0f) dt = 0.01f;
            Vector3 rootNow = self.m_droneRootTransform.position;
            float speed = (rootPos - rootNow).magnitude / dt;
            self.m_droneSmoothVel = Mathf.Lerp(self.m_droneSmoothVel, speed, 1f - Mathf.Exp(-self.m_droneAudioSloughSpeed * dt));

            self.UpdateTargetActiveFX();
            self.UpdateDroneAudio(); // inlined in native
        }

        [Restores(PD, "DroneBuildAction")]
        public static void PD_DroneBuildAction(PlacementDrone self, InventoryMode a_mode) {
            if (self.m_droneActionState != null) self.m_droneActionState.Stop();
            self.m_droneActionState = self.m_droneActionLayer.Play(self.m_droneBuildTransition);
            self.PlayPootSound(); // inlined in native
            self.BeginTargetActiveFX(self.m_buildBeamFX, self.Parent.RawUnityPosition); // inlined in native

            if (!(a_mode is InventoryMode_Generic_Terrain terrainMode)) return;
            Vector3 tint = terrainMode.ActiveList[terrainMode.CurrentIndex].Data.m_colorLX_V3; // inlined GetValueAtIndex(CurrentIndex)

            Vector3 unityPos = self.Parent.RawUnityPosition;
            float x = Mathf.Floor(unityPos.x) + 0.5f;
            float z = Mathf.Floor(unityPos.z) + 0.5f;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.Parent.BoundLocalPlayerId];
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(x), Mathf.FloorToInt(z)), out GridCell cell)) return;
            float height = cell.Terrain.m_heightBasis;
            GroundFracture fracture = self.m_groundFractureRef[self.m_fractureIDX % self.m_groundFractureRef.Length];
            self.m_fractureIDX++;
            fracture.transform.position = new Vector3(x, height, z);
            fracture.PlayGroundFracture(tint, self.m_groundFracOriginT);
        }

        [Restores(PD, "BeginTargetActiveFX")]
        public static void PD_BeginTargetActiveFX(PlacementDrone self, ParticleSystem a_fxCandidate, Vector3 a_targetPos) {
            self.m_targetFXPos = a_targetPos;
            self.m_activeTargetFX = a_fxCandidate;
            self.m_activeTargetFX.Play(true);
            self.UpdateTargetActiveFX();
        }

        [Restores(PD, "UpdateTargetActiveFX")]
        public static void PD_UpdateTargetActiveFX(PlacementDrone self) {
            if (self.m_activeTargetFX == null) return;
            if (!self.m_activeTargetFX.IsAlive(true)) {
                self.m_activeTargetFX = null;
                return;
            }
            Transform fxT = self.m_activeTargetFX.transform;
            Vector3 fxPos = self.m_activeTargetFX.transform.position;
            fxT.rotation = Quaternion.LookRotation(self.m_targetFXPos - fxPos, Vector3.forward);
        }

        [Restores(PD, "ChooseIdleRandom")]
        public static void PD_ChooseIdleRandom(PlacementDrone self) {
            if (self.m_idleIDX >= 0) {
                self.m_idleIDX = -1;
            } else if (UnityEngine.Random.value < 0.66f) {
                self.m_idleIDX = UnityEngine.Random.Range(0, self.m_droneIdleSpiceClips.Length);
            }
            self.m_droneIdleState.Time = 0f;
            AnimationClip clip = self.m_idleIDX < 0 ? self.m_droneIdleBaseClip : self.m_droneIdleSpiceClips[self.m_idleIDX];
            self.m_droneIdleState.Clip = clip;
        }

        [Restores(PD, ".ctor")]
        public static void PD_Ctor(PlacementDrone self) {
            self.m_droneMoveSpeed = 3f;
            self.m_droneRotateSpeed = 3f;
            self.m_droneAudioSloughSpeed = 3f;
            self.m_droneBaseRotation = Quaternion.identity;
            self.m_idleIDX = -1;
        }

        [Restores(PD, ".cctor")]
        public static void PD_Cctor() {
            PlacementDrone.s_droneVertOffset = 2f;
            PlacementDrone.s_droneStartOffset = new Vector3(-4f, 8f, 3f);
        }

        // ---------------- ActorDrone ----------------

        [Restores(AD, "ActivateInternal")]
        public static void AD_ActivateInternal(ActorDrone self) {
            self.m_isWaitingForDrone = true;
            ActorDrone.OnDroneCreated.AddListener(self.EVENT_OnDroneCreated);
            ActorDrone.CMD_CreateDrone_Request.Run(self.Parent.m_boundPlayerID, self.m_droneActorType);
        }

        [Restores(AD, "EVENT_OnDroneCreated")]
        public static void AD_EVENT_OnDroneCreated(ActorDrone self, int a_playerId, int a_droneId) {
            if (a_playerId != self.Parent.m_boundPlayerID) return;
            self.m_isWaitingForDrone = false;
            self.m_activeDroneId = a_droneId;
            ActorDrone.OnDroneCreated.RemoveListener(self.EVENT_OnDroneCreated);
        }

        [Restores(AD, "DeactivateInternal")]
        public static void AD_DeactivateInternal(ActorDrone self) {
            if (!self.m_isWaitingForDrone) {
                ActorDrone.CMD_DismissDrone.Run(self.Parent.m_boundPlayerID, self.m_activeDroneId);
            } else {
                ActorDrone.OnDroneCreated.RemoveListener(self.EVENT_OnDroneCreated);
                self.m_isWaitingForDrone = false;
            }
            self.m_activeDroneId = -1;
        }

        [Restores(AD, "OnSuccessAction")]
        public static void AD_OnSuccessAction(ActorDrone self, InventoryMode a_mode) {
            TerrainType terrain = null;
            if (a_mode is InventoryMode_Generic_Terrain terrainMode) {
                terrain = terrainMode.ActiveList[terrainMode.CurrentIndex].Data; // inlined GetValueAtIndex(CurrentIndex)
            }
            ActorDrone.OnDroneEvent.Invoke(self.m_activeDroneId, terrain);
        }

        [Restores(AD, "OnLateUpdate")]
        public static void AD_OnLateUpdate(ActorDrone self) {
            if (self.m_activeDroneId <= 0) return;
            PlacementVisual parent = self.Parent;
            Vector3 gridPos = parent.RawGridPosition;
            ActorDrone.CMD_SetDronePosition.Run(parent.m_boundPlayerID, self.m_activeDroneId, new Vector2(gridPos.x, gridPos.z));
        }

        [Restores(AD, "SetDroneTargetPos")]
        public static void AD_SetDroneTargetPos(ActorDrone self) {
            PlacementVisual parent = self.Parent;
            Vector3 gridPos = parent.RawGridPosition;
            ActorDrone.CMD_SetDronePosition.Run(parent.m_boundPlayerID, self.m_activeDroneId, new Vector2(gridPos.x, gridPos.z));
        }

        [Restores(AD, ".ctor")]
        public static void AD_Ctor(ActorDrone self) { }

        [Restores(AD, ".cctor")]
        public static void AD_Cctor() {
            ActorDrone.OnDroneCreated = new NetworkCallback<int, int>(NetworkMessage.MessageType.DRONE_CREATE_RESPONSE,
                NetworkSerializers.Int, NetworkSerializers.Int, false);
            ActorDrone.OnDroneEvent = new NetworkCallback<int, TerrainType>(NetworkMessage.MessageType.DRONE_EVENT,
                NetworkSerializers.Int, new NetworkValue_SO<TerrainType>(), true);
        }

        // ---------------- ActorDrone.CMD_CreateDrone_Request (DRONE_CREATE) ----------------

        [Restores(CREATE, "Run")]
        public static void Create_Run(int a_playerId, AgentActorType a_drone) {
            using (CommandPool<ActorDrone.CMD_CreateDrone_Request>.Get(a_playerId, out ActorDrone.CMD_CreateDrone_Request command)) {
                command.DroneType = a_drone;
                command.Execute();
            }
        }

        [Restores(CREATE, "SerializeInternal")]
        public static void Create_SerializeInternal(ActorDrone.CMD_CreateDrone_Request self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.WriteSO(self.DroneType);
        }

        [Restores(CREATE, "DeserializeMessageInternal")]
        public static void Create_DeserializeMessageInternal(ActorDrone.CMD_CreateDrone_Request self, ref SerializerNetworkRead a_reader) {
            // Inlined BinaryExtensions.ReadSO<AgentActorType>.
            int index = a_reader.BinaryReader.ReadInt32();
            self.DroneType = SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<AgentActorType>(index, null);
        }

        [Restores(CREATE, "ValidateInternal")]
        public static bool Create_ValidateInternal(ActorDrone.CMD_CreateDrone_Request self) {
            if (self.PlayerId < 1 || self.PlayerId > 4) return false;
            return SingletonManager<ActorManager>.Instance.HasActor(self.PlayerId, true);
        }

        [Restores(CREATE, "ExecuteInternal")]
        public static void Create_ExecuteInternal(ActorDrone.CMD_CreateDrone_Request self) {
            if (!PositionModule.Component.Components.TryGet(self.PlayerId, out PositionModule.Component playerPosC)) return;
            Actor drone = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(self.DroneType,
                PositionModule.Component.__f_m_levelPosition(ref playerPosC), -1, null, "", -1, false, false, false, 0);
            if (drone == null) return;
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData infoData);
            infoData.RegisterDrone(self.PlayerId, drone.Id); // inlined in native
            if (ActorDrone.OnDroneCreated != null) ActorDrone.OnDroneCreated.Invoke(self.PlayerId, drone.Id);
        }

        [Restores(CREATE, ".ctor")]
        public static void Create_Ctor(ActorDrone.CMD_CreateDrone_Request self) { }

        // ---------------- ActorDrone.CMD_SetDronePosition (DRONE_POS) ----------------

        [Restores(SETPOS, "Run")]
        public static void SetPos_Run(int a_playerId, int a_droneId, Vector2 a_gridSpacePosition) {
            using (CommandPool<ActorDrone.CMD_SetDronePosition>.Get(a_playerId, out ActorDrone.CMD_SetDronePosition command)) {
                command.DroneId = a_droneId;
                command.GridSpacePosition = a_gridSpacePosition;
                command.Execute();
            }
        }

        [Restores(SETPOS, "SerializeInternal")]
        public static void SetPos_SerializeInternal(ActorDrone.CMD_SetDronePosition self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.DroneId);
            System.IO.BinaryWriter writer = a_writer.BinaryWriter;
            float y = self.GridSpacePosition.y;
            writer.Write(self.GridSpacePosition.x);
            writer.Write(y);
        }

        [Restores(SETPOS, "DeserializeMessageInternal")]
        public static void SetPos_DeserializeMessageInternal(ActorDrone.CMD_SetDronePosition self, ref SerializerNetworkRead a_reader) {
            self.DroneId = a_reader.BinaryReader.ReadInt32();
            System.IO.BinaryReader reader = a_reader.BinaryReader;
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            self.GridSpacePosition = new Vector2(x, y);
        }

        [Restores(SETPOS, "ValidateInternal")]
        public static bool SetPos_ValidateInternal(ActorDrone.CMD_SetDronePosition self) {
            return SingletonManager<ActorManager>.Instance.HasActor(self.DroneId, true);
        }

        [Restores(SETPOS, "ExecuteInternal")]
        public static void SetPos_ExecuteInternal(ActorDrone.CMD_SetDronePosition self) {
            if (!PositionModule.Component.Components.TryGet(self.DroneId, out PositionModule.Component posC)) return;
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC));
            // Inlined LevelPosition(Vector3, Level) ctor: no local offsets, raw = rotated = position.
            var position = new PositionModule.Component.LevelPosition(new Vector3(self.GridSpacePosition.x, 0f, self.GridSpacePosition.y), level);
            PositionModule.Component.SetPosition(self.DroneId, position, true, false, false);
        }

        [Restores(SETPOS, ".ctor")]
        public static void SetPos_Ctor(ActorDrone.CMD_SetDronePosition self) { }

        // ---------------- ActorDrone.CMD_DismissDrone (DRONE_DISMISS) ----------------

        [Restores(DISMISS, "Run")]
        public static void Dismiss_Run(int a_playerId, int a_droneId) {
            using (CommandPool<ActorDrone.CMD_DismissDrone>.Get(a_playerId, out ActorDrone.CMD_DismissDrone command)) {
                command.DroneId = a_droneId;
                command.Execute();
            }
        }

        [Restores(DISMISS, "SerializeInternal")]
        public static void Dismiss_SerializeInternal(ActorDrone.CMD_DismissDrone self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.DroneId);
        }

        [Restores(DISMISS, "DeserializeMessageInternal")]
        public static void Dismiss_DeserializeMessageInternal(ActorDrone.CMD_DismissDrone self, ref SerializerNetworkRead a_reader) {
            self.DroneId = a_reader.BinaryReader.ReadInt32();
        }

        [Restores(DISMISS, "ExecuteInternal")]
        public static void Dismiss_ExecuteInternal(ActorDrone.CMD_DismissDrone self) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.DroneId, out Actor _)) return;
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData infoData);
            infoData.DroneDismissed(self.DroneId);
            SingletonManager<ActorManager>.Instance.DestroyActorImmediate(self.DroneId);
        }

        [Restores(DISMISS, ".ctor")]
        public static void Dismiss_Ctor(ActorDrone.CMD_DismissDrone self) { }

        // ---------------- ActorVisualisationModule ----------------

        [Restores(AVM, "ClearValidationMode")]
        public static void AVM_ClearValidationMode(ActorVisualisationModule self) {
            if ((object)self.m_fakeVisuals != null) self.m_fakeVisuals.Clear();
        }

        [Restores(AVM, "OnGridPositionSet")]
        public static void AVM_OnGridPositionSet(ActorVisualisationModule self, Vector3 a_visualPosition) {
            if (self.Parent.m_activePlacementValidation is PlacementValidation_Dockable) return;
            PositionModule.Component playerPosC = PositionModule.Component.Components.Get(self.Parent.m_boundPlayerID);
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref playerPosC));
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            Vector3 gridPos = grid.UnityWorldToGridSpace(a_visualPosition);
            a_visualPosition.y = SingletonManager<GridManager>.Instance.SampleFloorHeight(level, gridPos);
            self.m_fakeVisuals.transform.position = a_visualPosition;
        }

        [Restores(AVM, "OnWorldPositionSet")]
        public static void AVM_OnWorldPositionSet(ActorVisualisationModule self) {
            if (!(self.Parent.m_activePlacementValidation is PlacementValidation_Dockable dockable)) return;
            PlacementVisual parent = self.Parent;
            Vector3 pos = dockable.OnWorldPositionSet(parent.BoundLocalPlayerId, parent.RawGridPosition, parent.RawUnityPosition);
            self.m_fakeVisuals.transform.position = pos;
        }

        [Restores(AVM, ".ctor")]
        public static void AVM_Ctor(ActorVisualisationModule self) { }

        // ---------------- BoundsVisualisationModule.BoundsColors ----------------

        [Restores(BCOL, ".ctor")]
        public static void BoundsColors_Ctor(BoundsVisualisationModule.BoundsColors self) { }

        // ---------------- BoundsVisualisationModule ----------------
        // The (int, string, Bounds, mode) ShowBounds overload, HideBounds, ClearAllBounds etc. are restored in
        // States/RestoredBoundsVisualLifecycleCodex.cs; these are the overloads and methods still left.

        const string BVM = "Core.UI.WorldSpace.Modules.BoundsVisualisationModule";

        [Restores(BVM, "OnWorldPositionSet")]
        public static void BVM_OnWorldPositionSet(BoundsVisualisationModule self) {
            PlacementValidation validation = self.Parent.m_activePlacementValidation;
            if (validation == null) {
                self.ClearAllBounds();
                return;
            }
            if (validation is PlacementValidation_BoundsSelect) return;
            if (validation is PlacementValidation_ActorInspect inspect) {
                self.ShowBounds(inspect.ActorId, BoundsVisualisationModule.EBoundsTintMode.SELECTED);
                return;
            }
            PlacementValidation_Dockable dockable = validation as PlacementValidation_Dockable;
            if (dockable == null || dockable.m_currentDock > 0) {
                self.ClearAllBounds();
                return;
            }
            using (ThreadSafeHashSetPool<int>.Get(out System.Collections.Generic.HashSet<int> docks)) {
                dockable.GetPotentialDocks(ref docks);
                self.HideAnythingNotIn(docks);
                foreach (int dockId in docks) {
                    Core.Actors.Dockable.DockModule.Component dockC = Core.Actors.Dockable.DockModule.Component.Components.Get(dockId);
                    if (dockC.Source.DockType != Core.Actors.Dockable.DockHelper.GetDockType(dockable.m_type)) continue;
                    self.ShowBounds(dockId, BoundsVisualisationModule.EBoundsTintMode.POTENTIAL);
                }
            }
        }

        [Restores(BVM, "ShowBounds")]
        public static void BVM_ShowBounds_Named(BoundsVisualisationModule self, int a_actorId, string a_boundsId,
                                                BoundsVisualisationModule.EBoundsTintMode a_mode) {
            if (a_mode == BoundsVisualisationModule.EBoundsTintMode.SELECTED && self.m_activeItem != a_actorId) self.HideBounds(self.m_activeItem);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return; // inlined HasActor lookup
            var key = new BoundsVisualisationModule.BoundsRef(a_actorId, a_boundsId);
            if (self.m_activeBounds.ContainsKey(key)) return;
            if (!ActorBoundsModule.GetBoundsWithName(a_actorId, a_boundsId, out Bounds bounds) &&
                !ActorBoundsModule.TryGetFirstBounds(a_actorId, out bounds)) {
                bounds = ActorBoundsModule.GetBoundsForProp(a_actorId);
            }
            Core.UI.WorldSpace.BoundsVisual visual = self.GetBounds();
            self.m_activeBounds[key] = visual;
            if (a_mode == BoundsVisualisationModule.EBoundsTintMode.SELECTED) self.m_activeItem = a_actorId;
            visual.transform.position = bounds.center;
            visual.transform.localScale = bounds.size;
            self.SetMaterials(visual, a_mode);
        }

        [Restores(BVM, "ShowBounds")]
        public static void BVM_ShowBounds_Actor(BoundsVisualisationModule self, int a_actorId, BoundsVisualisationModule.EBoundsTintMode a_mode) {
            if (a_mode == BoundsVisualisationModule.EBoundsTintMode.SELECTED && self.m_activeItem != a_actorId) self.HideBounds(self.m_activeItem);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return; // inlined HasActor lookup
            var key = new BoundsVisualisationModule.BoundsRef(a_actorId, "");
            if (self.m_activeBounds.ContainsKey(key)) return;
            if (!ActorBoundsModule.TryGetFirstBounds(a_actorId, out Bounds bounds)) {
                bounds = ActorBoundsModule.GetBoundsForProp(a_actorId);
            }
            Core.UI.WorldSpace.BoundsVisual visual = self.GetBounds();
            self.m_activeBounds[key] = visual;
            if (a_mode == BoundsVisualisationModule.EBoundsTintMode.SELECTED) self.m_activeItem = a_actorId;
            visual.transform.position = bounds.center;
            visual.transform.localScale = bounds.size;
            self.SetMaterials(visual, a_mode);
        }

        [Restores(BVM, "ShowBounds")]
        public static void BVM_ShowBounds_Set(BoundsVisualisationModule self, System.Collections.Generic.HashSet<int> a_actors,
                                              BoundsVisualisationModule.EBoundsTintMode a_mode, int a_actorToIgnore, string a_boundsIdToIgnore) {
            if (a_actors == null) return;
            using (ThreadSafeListPool<ActorBoundsModule>.Get(out System.Collections.Generic.List<ActorBoundsModule> modules))
            using (ThreadSafeListPool<ActorBoundsModule.RuntimeBounds>.Get(out System.Collections.Generic.List<ActorBoundsModule.RuntimeBounds> _)) {
                foreach (int actorId in a_actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    modules.Clear();
                    actor.ActorType.TryGetModules(ref modules);
                    if (modules.Count > 0) {
                        foreach (ActorBoundsModule module in modules) {
                            if (actorId == a_actorToIgnore && module.Id == a_boundsIdToIgnore) continue;
                            self.ShowBounds(actorId, module.Id, a_mode);
                        }
                    } else {
                        if (actorId == a_actorToIgnore) continue;
                        self.ShowBounds(actorId, a_mode);
                    }
                }
            }
        }

        [Restores(BVM, "HideAnythingNotIn")]
        public static void BVM_HideAnythingNotIn(BoundsVisualisationModule self, System.Collections.Generic.HashSet<int> a_actorIds) {
            using (ThreadSafeListPool<int>.Get(out System.Collections.Generic.List<int> toHide)) {
                foreach (var pair in self.m_activeBounds) {
                    if (!a_actorIds.Contains(pair.Key.ActorId)) toHide.Add(pair.Key.ActorId);
                }
                foreach (int actorId in toHide) self.HideBounds(actorId);
            }
        }
    }
}
