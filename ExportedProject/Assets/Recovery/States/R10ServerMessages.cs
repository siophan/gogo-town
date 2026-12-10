using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.GameLogic.Logic.Elements;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: message handlers and small senders (pass 10, area "server").
    // Translated from the ISIL dump + objdump of GameAssembly.dll; null checks / early returns were read from the
    // unfiltered disassembly.
    public static class R10ServerMessages {
        const string T = "Core.Networking.ServerManager";

        // 0x18097f6b0
        [Restores(T, "OnPlayerVehicleUpdated")]
        public static void OnPlayerVehicleUpdated(ServerManager self, int a_actorId) {
            if (!VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicle)) return;
            if (vehicle.DriverActorId <= 0) return;
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(vehicle.DriverActorId)) return;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(vehicle.DriverActorId);
            if (info == null) return;
            if (info.IsUpdatingFromClient) return;
            self.AddTempServerAuthoritativeActor(vehicle.DriverActorId);
            self.m_interpolator.Clear(vehicle.ActorId);
            PositionModule.Component pos = PositionModule.Component.Components.Get(vehicle.ActorId);
            self.m_interpolator.SetInterpPositionTarget(a_actorId, PositionModule.Component.__f_m_levelPosition(ref pos), 0f);
        }

        // 0x180981a40
        [Restores(T, "EVENT_OnPlayerToolInput")]
        public static void EVENT_OnPlayerToolInput(ServerManager self, IConnection a_connection, NetworkMessage_InputTool a_input) {
            if (self.GetConnectionInfo(a_input.ActorId) == null) return;
            if (!ToolInteractorModule.Component.Components.TryGet(a_input.ActorId, out ToolInteractorModule.Component tool)) return;
            tool.OnUseTool(a_input.Hold);
        }

        // 0x180981b10
        [Restores(T, "EVENT_OnPlayerActionRequest")]
        public static void EVENT_OnPlayerActionRequest(ServerManager self, IConnection a_connection, NetworkMessage_ActionRequest a_request) {
            if (self.GetConnectionInfo(a_request.PlayerId) == null) return;
            PlayerActionSystem.TryExecute(a_request.PlayerId, a_request.ActionPath);
        }

        // 0x180981bc0
        [Restores(T, "EVENT_OnPlayerActionInput")]
        public static void EVENT_OnPlayerActionInput(ServerManager self, IConnection a_connection, NetworkMessage_InputAction a_input) {
            if (self.GetConnectionInfo(a_input.ActorId) == null) return;
            self.m_pendingActions.Add(new ServerManager.ActionInputData { GUID = a_input.InputGuid, ActorId = a_input.ActorId });
        }

        // 0x180983540
        [Restores(T, "EVENT_OnVehicleHitComplete")]
        public static void EVENT_OnVehicleHitComplete(ServerManager self, IConnection a_connection,
            NetworkMessage_VehicleHitComplete_ClientAck a_endSyncActorUpdate) {
            int target = a_endSyncActorUpdate.TargetId;
            int source = a_endSyncActorUpdate.SourceId;
            VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(VehicleSystem.Instance)[target] = source;
        }

        // 0x180983620
        [Restores(T, "EVENT_OnEndSyncActorUpdate")]
        public static void EVENT_OnEndSyncActorUpdate(ServerManager self, IConnection a_connection,
            NetworkMessage_EndSyncActorUpdate a_endSyncActorUpdate) {
            PlayerManager pm = SingletonManager<PlayerManager>.Instance;
            if (!pm.IsRemotePlayer(a_endSyncActorUpdate.Value)) return;
            // approx: inlined RemoveServerAuthoritativeActor (same statements)
            int id = a_endSyncActorUpdate.Value;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(id);
            if (info == null) return;
            info.ServerAuthoritativeActors.Remove(id);
        }

        // 0x1809836e0
        [Restores(T, "EVENT_OnDriverAttach")]
        public static void EVENT_OnDriverAttach(ServerManager self, IConnection a_connection, NetworkMessage_Vehicle_Attach a_attach) {
            LogicElement_Vehicle_Attach.Attach(a_attach.PlayerId, a_attach.VehicleId);
            if (self.GetConnectionInfo(a_connection) == null) return;
            self.m_interpolator.Clear(a_attach.PlayerId);
            self.m_interpolator.Clear(a_attach.VehicleId);
        }

        // 0x180983760
        [Restores(T, "EVENT_OnDriverHasDetached")]
        public static void EVENT_OnDriverHasDetached(ServerManager self, IConnection a_connection,
            NetworkMessage_Vehicle_DetachDriverRequest a_detachDriver) {
            int playerId = a_detachDriver.PlayerId;
            int vehicleId = a_detachDriver.VehicleId;
            PositionModule.Component.LevelPosition msgPos = a_detachDriver.VehiclePos;
            Quaternion rot = a_detachDriver.VehicleRot;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(playerId);
            if (info == null) return;
            bool wasUpdating = info.IsUpdatingFromClient;
            info.IsUpdatingFromClient = true;
            PositionModule.Component.SetPosition(vehicleId, msgPos, true, false, false);
            RotationModule.Component.SetRotation(vehicleId, rot);
            info.IsUpdatingFromClient = wasUpdating;
            LogicElement_Vehicle_Detach.Detach(playerId, vehicleId);
            self.m_interpolator.CopyInterp(playerId, vehicleId);
            PositionModule.Component vehiclePos = PositionModule.Component.Components.Get(vehicleId);
            // approx: inlined LevelPosition.get_WorldPosition and LevelPosition..ctor(Vector3, Level) (both restored; same statements)
            PositionModule.Component.LevelPosition target = new PositionModule.Component.LevelPosition(msgPos.WorldPosition,
                PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref vehiclePos)));
            self.m_interpolator.SetInterpPositionTarget(vehicleId, target, 0f);
            self.m_interpolator.SetInterpRotationTarget(vehicleId, rot, 0f);
            self.m_interpolator.Clear(playerId);
        }

        // 0x180983b10: state NONE / CONNECTED (unsigned <= 1)
        [Restores(T, "EVENT_OnDisconnect")]
        public static void EVENT_OnDisconnect(ServerManager self, IConnection a_connection, NetworkMessage_Disconnect a_createPlayer) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_connection);
            if (info == null) return;
            if ((uint)info.ConnectionState > 1u) return;
            info.ConnectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM;
            info.DisconnectTimeout = 2f;
            info.Messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_ACK, self.m_disconnectMsg.Serialize(), -1);
        }

        [Restores(T, "EVENT_OnDisconnectConfirmAck")]
        public static void EVENT_OnDisconnectConfirmAck(ServerManager self, IConnection a_connection, NetworkMessage_Disconnect a_createPlayer) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_connection);
            if (info == null) return;
            if (info.ConnectionState != ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK) return;
            info.ConnectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK;
            info.Messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK_ACK, self.m_disconnectMsg.Serialize(), -1);
        }

        [Restores(T, "EVENT_OnDisconnectConfirm")]
        public static void EVENT_OnDisconnectConfirm(ServerManager self, IConnection a_connection, NetworkMessage_Disconnect a_disconnect) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_connection);
            if (info == null) return;
            if (info.ConnectionState != ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM) return;
            info.ConnectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK;
            info.Messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.m_disconnectMsg.Serialize(), -1);
        }

        [Restores(T, "EVENT_OnDisconnectAck")]
        public static void EVENT_OnDisconnectAck(ServerManager self, IConnection a_connection, NetworkMessage_Disconnect a_disconnect) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_connection);
            if (info == null) return;
            if (info.ConnectionState != ConnectionState.DISCONNECT_WAIT_FOR_ACK) return;
            info.ConnectionState = ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK;
            info.Messages.AddMessage(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.m_disconnectMsg.Serialize(), -1);
        }

        // 0x180983d10
        [Restores(T, "EVENT_OnCreatePlayer")]
        public static void EVENT_OnCreatePlayer(ServerManager self, IConnection a_connection, NetworkMessage_CreatePlayer a_createPlayer) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_connection);
            if (info == null) return;
            if (a_connection.PlayerId > 0) {
                if (!PlayerPermissionSO.HasPermission(a_connection.PlayerId, PlayerPermissionSO.EMPPermission.Can_Add_Local)) return;
            }
            if (SingletonManager<PlayerManager>.Instance.m_players.Count >= 4) {
                if (a_connection.PlayerId <= 0) {
                    self.RemovePlayers(info, true, NetworkMessage_Disconnect.DisconnectReason.FULL);
                    return;
                }
                int playerId = a_connection.PlayerId;
                SerializerNetworkWrite writer = new SerializerNetworkWrite();
                a_createPlayer.Identity.Serialize(writer);
                Serializer.__f_m_bw(writer).Flush();
                byte[] bytes = Serializer.__f_m_ms(writer).ToArray();
                NetworkMessage.SendMessage(playerId, NetworkMessage.MessageType.CREATE_PLAYER_FAILED, bytes, false, false, -1);
                return;
            }
            PlayerActorType.Component identity = a_createPlayer.Identity;
            if (!info.Identities.Add(identity.SerializationFilename)) return;
            self.CreatePlayer(info, ref identity);
        }

        // 0x180984050
        [Restores(T, "EVENT_OnDestroyPlayer")]
        public static void EVENT_OnDestroyPlayer(ServerManager self, IConnection a_connection, NetworkMessage_DestroyPlayer a_destroyPlayer) {
            if (self.GetConnectionInfo(a_connection) == null) return;
            self.KickPlayer(a_destroyPlayer.Value);
        }

        [Restores(T, "UpdateInterpolatorInfo")]
        public static void UpdateInterpolatorInfo(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            Interpolator interp = self.m_interpolator;
            interp.RemoteTime = a_connectionInfo.RemoteTime;
            interp.StartingLocalTime = a_connectionInfo.StartingLocalTime;
            interp.StartingRemoteTime = a_connectionInfo.StartingRemoteTime;
        }

        [Restores(T, "AddMessage")]
        public static void AddMessage(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, NetworkMessage.MessageType a_type,
            byte[] a_data, bool a_preUpdate) {
            NetworkMessage messages = a_preUpdate ? a_connectionInfo.PreUpdateMessages : a_connectionInfo.Messages;
            messages.AddMessage(a_type, a_data, -1);
        }

        [Restores(T, "AddMessageToClient")]
        public static void AddMessageToClient(ServerManager self, int a_clientId, NetworkMessage.MessageType a_type, byte[] a_data, bool a_preUpdate) {
            foreach (ServerManager.ConnectionInfo info in self.m_connections) {
                if (!info.PlayerIds.Contains(a_clientId)) continue;
                NetworkMessage messages = a_preUpdate ? info.PreUpdateMessages : info.Messages;
                messages.AddMessage(a_type, a_data, -1);
            }
        }

        [Restores(T, "SendTeleportToInterpSnapshot")]
        public static void SendTeleportToInterpSnapshot(ServerManager self, int a_actorId, PositionModule.Component.LevelPosition a_pos) {
            NetworkMessage_TeleportToInterpSnapshot msg = new NetworkMessage_TeleportToInterpSnapshot();
            msg.ActorId = a_actorId;
            msg.Pos = a_pos;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.TELEPORT_TO_INTERP_SNAPSHOT, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(T, "SendAnimEventEnd")]
        public static void SendAnimEventEnd(ServerManager self, int a_actorId, ActorEventSO a_actorEvent, bool a_forceFadeOutOverride, bool a_fadeOut) {
            NetworkMessage_AnimEvent_EndAction msg = new NetworkMessage_AnimEvent_EndAction();
            msg.ActorId = a_actorId;
            msg.Event = a_actorEvent;
            msg.CustomFadeValue = a_fadeOut;
            msg.CustomFadeValueOverride = a_forceFadeOutOverride;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.ANIM_EVENT_END, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(T, "SendAnimEventClearAll")]
        public static void SendAnimEventClearAll(ServerManager self, int a_actorId, bool a_forceFadeOutOverride, bool a_fadeOut) {
            NetworkMessage_AnimEvent_ClearAll msg = new NetworkMessage_AnimEvent_ClearAll();
            msg.ActorId = a_actorId;
            msg.CustomFadeValueOverride = a_forceFadeOutOverride;
            msg.CustomFadeValue = a_fadeOut;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.ANIM_EVENT_CLEAR_ALL, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(T, "SendAnimEventBind")]
        public static void SendAnimEventBind(ServerManager self, int a_actorId, ActorEventSO a_actorEvent, bool a_customFadeValue, bool a_pushState) {
            NetworkMessage_AnimEvent_Bind msg = new NetworkMessage_AnimEvent_Bind();
            msg.ActorId = a_actorId;
            msg.Event = a_actorEvent;
            msg.PushState = a_pushState;
            msg.CustomFadeValue = a_customFadeValue;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.ANIM_EVENT_BIND, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(T, "StartInputAction")]
        public static void StartInputAction(ServerManager self, int a_playerId, PlayerInputAction a_action) =>
            self.m_playerInputActions[a_playerId] = a_action;

        [Restores(T, "StopInputAction")]
        public static void StopInputAction(ServerManager self, int a_playerId) =>
            self.m_playerInputActions[a_playerId] = null;

        // 0x180985c60
        [Restores(T, "ProcessPendingActionInputs")]
        public static void ProcessPendingActionInputs(ServerManager self) {
            foreach (ServerManager.ActionInputData data in self.m_pendingActions) {
                if (!ActionTargetModule.Component.Components.TryGet(data.ActorId, out ActionTargetModule.Component target)) continue;
                target.OnInput(data.GUID, null, data.ActorId);
            }
            self.m_pendingActions.Clear();
        }

        [Restores(T, "SendManagerData")]
        public static void SendManagerData(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, ref SerializerNetworkWrite a_writer) =>
            SingletonManager<CalendarManager>.Instance.Serialize(a_writer);
    }
}
