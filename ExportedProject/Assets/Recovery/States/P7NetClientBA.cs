using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Debugging;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using Core.States;
using Core.Tools.Extensions;
using Core.UI.Menus.Prompt;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States {
    // Core.Networking.ClientNetworking, second half (pass par7, area "netclientB"): construction, send path
    // (SendData / WriteMovementInput / Send*Input), disconnect handshake and small message handlers.
    // Translated from Ghidra pseudocode + ISIL + objdump of GameAssembly.dll.
    // Virtual slots: BinaryWriter 7 Flush, 10 Write(bool), 11 Write(byte), 19 Write(int), 20 Write(uint), 23 Write(float),
    // 24 Write(string); MemoryStream 12 get_Length, 41 GetBuffer. Interface slots: INetwork 17 get_IsConnected;
    // IConnection 11 Send, 13 Update; IMaintenanceSystem 3 OnStateChange, 4 OnActorStateChange.
    public static class P7NetClientBA {
        const string T = "Core.Networking.ClientNetworking";

        // 0x180960bd0
        [Restores(T, ".ctor")]
        public static void Ctor(ClientNetworking self) {
            self.m_serverPacketId = -1;
            self.m_prevServerPacketId = -1;
            self.m_timeout = 30f;
            self.m_levelTerrainInitUpdates = new Dictionary<LevelData.Level, Dictionary<int, TerrainType>>();
            self.m_actionRequests = new Dictionary<int, RuntimeActionPath>();
            self.m_actionInputs = new Dictionary<int, List<ClientNetworking.ActionInputInfo>>();
            self.m_toolInputs = new Dictionary<int, List<ClientNetworking.ToolInputInfo>>();
            self.m_messages = new NetworkMessage();
            self.m_preUpdateMessages = new NetworkMessage();
            self.m_disconnectMsg = new NetworkMessage_Disconnect();
            self.m_sharedWriter = new SerializerNetworkWrite();
            self.m_pendingSyncActorUpdate = new Dictionary<int, List<ClientNetworking.PendingSerializeComponent>>();
            self.m_pendingSyncActorFlux = new Dictionary<int, List<ClientNetworking.PendingFluxUpdate>>();
            self.m_pendingSyncActorAnim = new Dictionary<int, List<ClientNetworking.PendingAnimUpdate>>();
            self.m_pendingSyncPlayerInputActions = new Dictionary<int, List<ClientNetworking.PendingInputAction>>();
            self.m_pendingEndSyncUpdate = new List<int>();
            self.m_syncActorUpdates = new HashSet<int>();
            self.m_latency = new NetworkLatency();
            self.m_disconnectTimeout = -1f;
            self.m_localPlayersToProcess = new List<int>();
            self.m_remotePlayersToProcess = new List<int>();
            self.m_pendingActorCreationHierarchy = new Dictionary<int, HashSet<int>>();
            self.m_createdActors = new List<Actor>();
            self.m_actionRequestCmd = new NetworkMessage_ActionRequest();
            self.m_inputActionCmd = new NetworkMessage_InputAction();
            // Native inlines the NetworkMessage_InputTool constructor (its only statement is this field initialiser).
            NetworkMessage_InputTool toolCmd = new NetworkMessage_InputTool();
            NetworkMessage_InputTool.__f_s_writer(toolCmd) = new SerializerNetworkWrite();
            self.m_inputToolCmd = toolCmd;
            self.OnNetworkConnected = new Callback<INetwork, IConnection>();
            self.OnNetworkDisconnecting = new Callback<INetwork, IConnection>();
            self.OnNetworkDisconnected = new Callback();
            self.OnMessageReceived = new Callback<IConnection, NetworkMessage.MessageInfo>();
            self.NetworkComps = new NetworkComponents();
            self.m_packetSentTime = new Dictionary<int, float>();
        }

        // 0x180961be0
        [Restores(T, ".cctor")]
        public static void Cctor() {
            ClientNetworking.s_tickRateHz = 30;
            ClientNetworking.s_tickRateRate = 1f / ClientNetworking.s_tickRateHz;
            ClientNetworking.m_interpolator = new Interpolator();
        }

        // 0x18095b2e0. Runs every frame; returns right after the base call while no network is registered.
        [Restores(T, "DoLateUpdate")]
        public static void DoLateUpdate(ClientNetworking self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            if (self.m_network == null) return;
            self.m_network.Update();
            self.ProcessDisconnecting(a_deltaTime);
            if (self.m_network == null) return;
            if (self.m_initStatus != GameInitStatus.READY && self.m_connectionState == ConnectionState.CONNECTED) {
                float elapsed = SingletonManager<TimeManager>.Instance.AppTime_LastUnscaledDelta + self.m_initElapsed;
                self.m_initElapsed = elapsed;
                if (elapsed >= 30f) {
                    Log.Error(LogFilters.Network, (object)string.Format("Init handshake timed out after {0}s (status={1}) \u2014 disconnecting",
                        30f, self.m_initStatus), (UnityEngine.Object)null);
                    self.OnDisconnected(self.m_connection);
                    return;
                }
            }
            if (self.m_connectionState == ConnectionState.CONNECTED && !IsInGameState()) {
                float noData = SingletonManager<TimeManager>.Instance.AppTime_LastUnscaledDelta + self.m_noDataElapsed;
                self.m_noDataElapsed = noData;
                if (30f <= noData) {
                    Log.Error(LogFilters.Network, (object)string.Format("No data received from host for {0}s during load \u2014 disconnecting", 30f),
                        (UnityEngine.Object)null);
                    self.OnDisconnected(self.m_connection);
                    return;
                }
            }
            if (IsInGameState() && self.m_connection.SupportsNoPacketReceivedTimeout) {
                int unacked = self.m_clientPacketId - self.m_ackedClientPacketId;
                if ((float)ClientNetworking.s_tickRateHz * self.m_timeout < (float)unacked) {
                    self.OnDisconnected(self.m_connection);
                    return;
                }
            }
            foreach (PlayerWrapper_Local wrapper in SingletonManager<PlayerManager>.Instance.m_localPlayers.Values) {
                int actorId = wrapper.ActorId;
                ClientNetworking.m_interpolator.Clear(actorId);
                if (!VehicleDriverModule.Component.Components.TryGet(actorId, out VehicleDriverModule.Component driver)) continue;
                if (VehicleDriverModule.Component.__f_m_isDriving(ref driver))
                    ClientNetworking.m_interpolator.Clear(driver.VehicleActorId);
            }
            self.UpdatePendingSyncActorUpdates();
            ClientNetworking.m_interpolator.Update();
            self.SendData();
            self.ProcessTerrainOverrides();
            LogicSystem.DestroyDeferredActors();
            self.m_latency.Update();
        }

        // Inlined in native: current game state is GameState_Run / _Cinematic / _Pause / _WhatsNew (type checks).
        static bool IsInGameState() {
            object state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            return state is GameState_Run || state is GameState_Cinematic || state is GameState_Pause || state is GameState_WhatsNew;
        }

        // 0x180959790
        [Restores(T, "IsActorInDeferredSyncUpdate")]
        public static bool IsActorInDeferredSyncUpdate(ClientNetworking self, int a_actorId) =>
            self.m_syncActorUpdates.Contains(a_actorId);

        // 0x18095af50. Level validity (LevelIndex > 0), "is player" (ids 1..4) and the grid lookup are inlined.
        [Restores(T, "ShouldDoSetPosition")]
        public static bool ShouldDoSetPosition(ClientNetworking self, int a_actorId, bool a_isRoot, LevelData.Level a_currentLevel) {
            if (a_currentLevel.LevelIndex <= 0) return false;
            if (a_actorId > 0 && a_actorId < 5) return true;
            if (!a_isRoot) return false;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_currentLevel.LevelIndex];
            if (grid == null) return false;
            return grid.Actors.Contains(a_actorId);
        }

        // 0x18095b030
        [Restores(T, "ProcessDisconnecting")]
        public static void ProcessDisconnecting(ClientNetworking self, float a_deltaTime) {
            if ((uint)(self.m_connectionState - ConnectionState.DISCONNECT_WAIT_FOR_ACK) >= 4u) return;
            float timeout = self.m_disconnectTimeout - a_deltaTime;
            self.m_disconnectTimeout = timeout;
            bool acked = false;
            if (self.m_connectionState == ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK) {
                if (!self.m_messages.IsInFlight(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK))
                    acked = !self.m_messages.IsInFlight(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK_ACK);
            }
            if (0f >= timeout || acked) {
                self.OnDisconnected(self.m_connection);
                return;
            }
            object state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            if (state is GameState_Run || state is GameState_Cinematic || state is GameState_Pause || state is GameState_WhatsNew) {
                UIMenu_Prompt.CreateAlert(new LocalizedString("UI/MP/Prompts/Disconnected"), null);
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_Out>();
            }
        }

        // 0x18095bc80
        [Restores(T, "OnUseTool")]
        public static bool OnUseTool(ClientNetworking self, int a_playerActorId, bool a_isHoldingInteract) {
            if (!self.m_toolInputs.TryGetValue(a_playerActorId, out List<ClientNetworking.ToolInputInfo> list)) {
                list = new List<ClientNetworking.ToolInputInfo>();
                self.m_toolInputs.Add(a_playerActorId, list);
            }
            list.Add(new ClientNetworking.ToolInputInfo { HoldingInteract = a_isHoldingInteract });
            return true;
        }

        // 0x18095be10
        [Restores(T, "SetActionRequest")]
        public static void SetActionRequest(ClientNetworking self, int a_playerId, PotentialAction a_potentialAction) =>
            self.m_actionRequests[a_playerId] = RuntimeActionPath.FromPotentialAction(a_potentialAction);

        // 0x18095bec0
        [Restores(T, "OnInput")]
        public static bool OnInput(ClientNetworking self, Guid a_guid, IInputInteraction a_interaction, int a_actorId) {
            if (!self.m_actionInputs.TryGetValue(a_actorId, out List<ClientNetworking.ActionInputInfo> list)) {
                list = new List<ClientNetworking.ActionInputInfo>();
                self.m_actionInputs.Add(a_actorId, list);
            }
            list.Add(new ClientNetworking.ActionInputInfo { InputGuid = a_guid, InputInteraction = a_interaction });
            return true;
        }

        // 0x18095c0b0 (read from the disassembly: the float arguments are lost in ISIL / Ghidra).
        // Inlined: LevelPosition.WorldPosition (m_localOffsetRotation == 0 ? Raw : Rotated) and
        // GridManager.GetGridUnityOffset (m_worldOffsets lookup, throws when missing).
        [Restores(T, "WriteMovementInput")]
        public static void WriteMovementInput(ClientNetworking self) {
            BinaryWriter bw = Serializer.__f_m_bw(self.m_sharedWriter);
            if (self.m_connectionState == ConnectionState.CONNECTED) {
                foreach (KeyValuePair<ELocalPlayerId, PlayerWrapper_Local> kv in SingletonManager<PlayerManager>.Instance.m_localPlayers) {
                    PlayerWrapper_Local wrapper = kv.Value;
                    int actorId = wrapper.ActorId;
                    if (self.m_pendingSyncActorUpdate.TryGetValue(actorId, out List<ClientNetworking.PendingSerializeComponent> pending)
                        && pending.Count > 0) continue;
                    if (!VehicleDriverModule.Component.Components.TryGet(actorId, out VehicleDriverModule.Component driver)) continue;
                    int moveId = actorId;
                    if (VehicleDriverModule.Component.__f_m_isDriving(ref driver)) moveId = driver.VehicleActorId;
                    if (!PositionModule.Component.Components.TryGet(moveId, out PositionModule.Component pos)) continue;
                    if (!RotationModule.Component.Components.TryGet(moveId, out RotationModule.Component rot)) continue;
                    if (!MoveableModule.Component.Components.TryGet(moveId, out MoveableModule.Component move)) continue;
                    bw.Write(actorId);
                    bw.Write(Actor.ActorHasParent(actorId) ? Actor.GetParentActor(actorId) : 0);
                    ref PositionModule.Component.LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref pos);
                    Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                        ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref lp)
                        : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref lp);
                    bw.WriteFloat(world.x);
                    bw.WriteFloat(world.y);
                    bw.WriteFloat(world.z);
                    bw.WriteFloat(rot.Rotation.x);
                    bw.WriteFloat(rot.Rotation.y);
                    bw.WriteFloat(rot.Rotation.z);
                    bw.WriteFloat(rot.Rotation.w);
                    bw.WriteFloat(move.Velocity.x);
                    bw.WriteFloat(move.Velocity.y);
                    bw.WriteFloat(move.Velocity.z);
                    bw.WriteFloat(PlayerInputSubManager.Data.__f_m_moveVal(wrapper.m_inputModule.Data).x);
                    bw.WriteFloat(PlayerInputSubManager.Data.__f_m_moveVal(wrapper.m_inputModule.Data).y);
                    Vector3 camPos = wrapper.m_cameraModule.ViewingCameraTargetPosition;
                    GridManager gm = SingletonManager<GridManager>.Instance;
                    if (!gm.m_activeGrids.TryGetValue(kv.Key, out GridManager.Grid grid)) {
                        bw.WriteFloat(0f);
                        bw.WriteFloat(0f);
                    } else {
                        GridManager gm2 = SingletonManager<GridManager>.Instance;
                        if (!gm2.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(grid), out Vector3 offset))
                            throw new Exception(string.Format("Unable to find world offset for {0}", grid));
                        bw.WriteFloat(camPos.x - offset.x);
                        bw.WriteFloat(camPos.z - offset.z);
                    }
                    bw.Write((byte)PositionModule.Component.LevelPosition.__f_m_level(ref lp).LevelIndex);
                }
            }
            bw.Write(0);
        }

        // 0x18095c9f0
        [Restores(T, "SendActionRequest")]
        public static void SendActionRequest(ClientNetworking self) {
            if (self.m_connectionState == ConnectionState.CONNECTED) {
                foreach (KeyValuePair<int, RuntimeActionPath> kv in self.m_actionRequests) {
                    self.m_actionRequestCmd.PlayerId = kv.Key;
                    self.m_actionRequestCmd.ActionPath = kv.Value;
                    byte[] bytes = ((INetworkMessage)self.m_actionRequestCmd).Serialize();
                    NetworkMessage.SendMessage(NetworkMessage.MessageType.ACTION_REQUEST, bytes, false);
                }
            }
            self.m_actionRequests.Clear();
        }

        // 0x18095cce0
        [Restores(T, "SendActionInput")]
        public static void SendActionInput(ClientNetworking self) {
            foreach (KeyValuePair<int, List<ClientNetworking.ActionInputInfo>> kv in self.m_actionInputs) {
                int actorId = kv.Key;
                foreach (ClientNetworking.ActionInputInfo info in kv.Value) {
                    self.m_inputActionCmd.ActorId = actorId;
                    self.m_inputActionCmd.InputGuid = info.InputGuid;
                    INetworkMessage.SendToServer(NetworkMessage.MessageType.INPUT_ACTIONS, self.m_inputActionCmd, false, -1);
                }
            }
            self.m_actionInputs.Clear();
        }

        // 0x18095d0b0
        [Restores(T, "SendToolInput")]
        public static void SendToolInput(ClientNetworking self) {
            if (self.m_connectionState == ConnectionState.CONNECTED) {
                foreach (KeyValuePair<int, List<ClientNetworking.ToolInputInfo>> kv in self.m_toolInputs) {
                    int actorId = kv.Key;
                    foreach (ClientNetworking.ToolInputInfo info in kv.Value) {
                        self.m_inputToolCmd.ActorId = actorId;
                        self.m_inputToolCmd.Hold = info.HoldingInteract;
                        INetworkMessage.SendToServer(NetworkMessage.MessageType.INPUT_TOOLS, self.m_inputToolCmd, false, -1);
                    }
                }
            }
            self.m_toolInputs.Clear();
        }

        // 0x18095d480. Sends on an already open connection (no socket is opened here).
        [Restores(T, "SendData")]
        public static void SendData(ClientNetworking self) {
            float time = Time.unscaledDeltaTime + self.m_time;
            self.m_time = time;
            if (ClientNetworking.s_tickRateRate > time) return;
            self.m_time = 0f;
            if (self.m_network == null || !self.m_network.IsConnected) return;
            self.m_sharedWriter.Reset();
            BinaryWriter bw = Serializer.__f_m_bw(self.m_sharedWriter);
            IConnection.SendMode mode;
            if (self.m_initStatus == GameInitStatus.READY) {
                if (!self.m_connection.Update()) return;
                if (self.m_serverPacketId < 0) return;
                bw.Write(self.m_clientPacketId);
                bw.Write(self.m_serverPacketId);
                bw.Write(self.m_serverPacketRecvBitmap);
                bw.Write(self.m_sendEverything != null && self.m_sendEverything.GetValue());
                bw.Write(Time.unscaledTime);
                self.SendActionRequest();
                self.SendToolInput();
                float now = NetworkMessage.NowSec;
                float retransmit = Mathf.Max(ClientNetworking.k_retransmitTimeoutFloorSec,
                    (float)Mathf.RoundToInt(NetworkLatency.__f_m_smoothedLatency(self.m_latency)) * 2f / 1000f);
                self.m_messages.RequeueTimedOut(now, retransmit);
                self.m_messages.Serialize(self.m_sharedWriter, self.m_clientPacketId, now, null, null, false);
                self.WriteMovementInput();
                self.m_latency.OnPacketSent(self.m_clientPacketId);
                self.m_clientPacketId++;
                mode = IConnection.SendMode.FRAGMENTED;
            } else {
                bw.Write(NetworkingCore.GameProtocolInitId);
                self.m_initStatusId++;
                bw.Write(self.m_initStatusId);
                bw.Write((byte)self.m_initStatus);
                if (self.m_initStatus == GameInitStatus.VERSION_REQUEST)
                    bw.Write(NetworkState.NetworkingVersion);
                mode = IConnection.SendMode.RAW;
            }
            Serializer.__f_m_bw(self.m_sharedWriter).Flush();
            byte[] buffer = Serializer.__f_m_ms(self.m_sharedWriter).GetBuffer();
            int length = (int)Serializer.__f_m_ms(self.m_sharedWriter).Length;
            if (self.m_connection.Send(buffer, length, mode)) return;
            Log.Error(LogFilters.Network, (object)string.Format("error sending data, attempted to send {0} bytes", length), (UnityEngine.Object)null);
        }

        // 0x18095ea00
        [Restores(T, "ShouldSendEverything")]
        public static bool ShouldSendEverything(ClientNetworking self, IEnumerable<bool> a_arg) {
            foreach (bool value in a_arg)
                if (value) return true;
            return false;
        }

        // 0x18095eb50. ActorManager.TryGetActor is inlined (m_actors lookup).
        [Restores(T, "EVENT_OnTeleportToInterpSnapshot")]
        public static void EVENT_OnTeleportToInterpSnapshot(ClientNetworking self, NetworkMessage_TeleportToInterpSnapshot a_msg) {
            int actorId = a_msg.ActorId;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) return;
            if (!actor.IsInterpActor) return;
            bool isProp = Actor.__f_m_actorType(actor) is PropActorType;
            PositionModule.Component.SetPosition(actorId, a_msg.Pos, true, false, isProp);
            ClientNetworking.m_interpolator.Clear(actorId);
            if (VehicleModule.Component.Components.TryGet(actorId, out VehicleModule.Component vehicle) && vehicle.IsDriving)
                ClientNetworking.m_interpolator.Clear(vehicle.DriverActorId);
            if (!MoveableModule.Component.Components.TryGet(actorId, out MoveableModule.Component move)) return;
            move.ClearMovement();
            move.Commit(true);
        }

        // 0x18095ef00
        [Restores(T, "EVENT_OnMaintenanceState")]
        public static void EVENT_OnMaintenanceState(ClientNetworking self, NetworkMessage_MaintenanceState a_maintenanceState) {
            if (IMaintenanceSystem.Get == null) return;
            if (a_maintenanceState.ActorId < 1)
                IMaintenanceSystem.Get.OnStateChange(a_maintenanceState.Level, a_maintenanceState.CellIndex, a_maintenanceState.State);
            else
                IMaintenanceSystem.Get.OnActorStateChange(a_maintenanceState.ActorId, a_maintenanceState.State);
        }

        // 0x18095f0b0
        [Restores(T, "EVENT_OnBeginSyncActorUpdate")]
        public static void EVENT_OnBeginSyncActorUpdate(ClientNetworking self, NetworkMessage_BeginSyncActorUpdate a_beginSyncActorUpdate) =>
            self.m_syncActorUpdates.Add(a_beginSyncActorUpdate.TargetId);

        // 0x18095f130
        [Restores(T, "EndSyncActorUpdate")]
        public static void EndSyncActorUpdate(ClientNetworking self, int a_targetId) {
            if (self.m_pendingEndSyncUpdate.Contains(a_targetId)) return;
            self.m_pendingEndSyncUpdate.Add(a_targetId);
        }

        // 0x18095f240 (same statements as EndSyncActorUpdate, inlined)
        [Restores(T, "EVENT_OnEndSyncActorUpdate")]
        public static void EVENT_OnEndSyncActorUpdate(ClientNetworking self, NetworkMessage_EndSyncActorUpdate a_endSyncActorUpdate) {
            if (self.m_pendingEndSyncUpdate.Contains(a_endSyncActorUpdate.Value)) return;
            self.m_pendingEndSyncUpdate.Add(a_endSyncActorUpdate.Value);
        }

        [Restores(T, "EVENT_OnCreatePlayerFailed")]
        public static void EVENT_OnCreatePlayerFailed(ClientNetworking self, NetworkMessage_CreatePlayer a_obj) =>
            SingletonManager<PlayerManager>.Instance.OnCreatePlayerFailed(a_obj);

        [Restores(T, "EVENT_OnDisconnectAck")]
        public static void EVENT_OnDisconnectAck(ClientNetworking self, NetworkMessage_Disconnect a_createPlayer) {
            if (self.m_connectionState != ConnectionState.DISCONNECT_WAIT_FOR_ACK) return;
            NetworkMessage messages = self.m_messages;
            self.m_connectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK;
            messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.m_disconnectMsg.Serialize(), -1);
        }

        [Restores(T, "EVENT_OnDisconnectConfirm")]
        public static void EVENT_OnDisconnectConfirm(ClientNetworking self, NetworkMessage_Disconnect a_disconnect) {
            if (self.m_connectionState != ConnectionState.NONE && self.m_connectionState != ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM) return;
            NetworkMessage messages = self.m_messages;
            self.m_connectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK;
            messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.m_disconnectMsg.Serialize(), -1);
        }

        [Restores(T, "EVENT_OnDisconnectConfirmAck")]
        public static void EVENT_OnDisconnectConfirmAck(ClientNetworking self, NetworkMessage_Disconnect a_disconnect) {
            if (self.m_connectionState != ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK) return;
            NetworkMessage messages = self.m_messages;
            self.m_connectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK;
            messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK_ACK, self.m_disconnectMsg.Serialize(), -1);
        }

        // State NONE / CONNECTED (unsigned <= 1).
        [Restores(T, "EVENT_OnDisconnect")]
        public static void EVENT_OnDisconnect(ClientNetworking self, NetworkMessage_Disconnect a_disconnect) {
            if ((uint)self.m_connectionState > 1u) return;
            self.m_connectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM;
            self.m_disconnectTimeout = 2f;
            NetworkMessage messages = self.m_messages;
            self.m_disconnectReason = a_disconnect.Reason;
            messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_ACK, self.m_disconnectMsg.Serialize(), -1);
        }
    }
}
