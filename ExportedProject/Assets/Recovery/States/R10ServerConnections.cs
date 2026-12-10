using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: connections and players (pass 10, area "server").
    // Translated from the ISIL dump + objdump of GameAssembly.dll. IConnection interface slots (from the
    // SteamRelayConnection vtable, cross-checked against argument shapes): 2 set_Mode, 3 get_Network, 4 set_PlayerId,
    // 5 get_PlayerId, 6 set_ClientIsFullyLoaded, 7 get_ClientIsFullyLoaded.
    public static class R10ServerConnections {
        const string T = "Core.Networking.ServerManager";

        [Restores(T, "HasRemotePlayerFullyLoaded")]
        public static bool HasRemotePlayerFullyLoaded(ServerManager self, int a_playerId) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return false;
            return info.Connection.ClientIsFullyLoaded;
        }

        [Restores(T, "OnConnected")]
        public static bool OnConnected(ServerManager self, IConnection a_connection) {
            a_connection.Mode = IConnection.UpdateMode.SERVER;
            NetworkState.SetNetworkState(NetworkState.ENetworkState.Host);
            ServerManager.ConnectionInfo info = new ServerManager.ConnectionInfo();
            info.Connection = a_connection;
            info.ConnectionState = ConnectionState.CONNECTED;
            info.Messages.Init(true);
            info.PreUpdateMessages.Init(true);
            self.m_connections.Add(info);
            if ((object)MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.NetworkSendFullState(info);
            if (self.OnConnectionAdded != null) self.OnConnectionAdded.Invoke(info);
            if ((object)MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.NetworkSendActorMaintenanceFullState(info);
            return true;
        }

        // 0x18097c9b0. Native try range (exception table): from the first PlayerManager access up to and including
        // OnRemotePlayerJoined.Invoke; the catch logs "Unable to create player" and the exception.
        [Restores(T, "CreatePlayer")]
        public static void CreatePlayer(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, ref PlayerActorType.Component a_playerComponent) {
            try {
                int id = SingletonManager<PlayerManager>.Instance.GetNextPlayerId();
                a_connectionInfo.PlayerIds.Add(id);
                a_connectionInfo.ClientAuthoritativeActors.Add(id);
                if (a_connectionInfo.PlayerIds.Count == 1) a_connectionInfo.Connection.PlayerId = id;
                PlayerManager pm = SingletonManager<PlayerManager>.Instance;
                PlayerWrapper_Remote wrapper = pm.GetOrCreateRemoteWrapper(id, ref a_playerComponent);
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor _)) pm.AddPlayerToGame(wrapper);
                ServerManager.MoveValues[id] = Vector2.zero;
                self.m_interpolator.Clear(id);
                PlayerActorType.Component comp = PlayerActorType.Component.Components.Get(id);
                comp.CloneFrom(ref a_playerComponent);
                PlayerPermissionSO.SetPermissions(ref comp, PlayerPermissionSO.GetDefaultPermissionsOrElse(self.m_defaultPlayerPermissions, false));
                comp.Commit(true);
                ComponentManager.Instance.Events.AddEventListener<PositionModule.Component>(id, self.OnPlayerPosUpdate);
                ComponentManager.Instance.Events.AddEventListener<RotationModule.Component>(id, self.OnPlayerPosUpdate);
                self.OnRemotePlayerJoined.Invoke(id);
            } catch (Exception e) {
                Log.Error(LogFilters.Network, (object)"Unable to create player", (UnityEngine.Object)null);
                Debug.LogException(e);
            }
        }

        [Restores(T, "OnDisconnected")]
        public static void OnDisconnected(ServerManager self, IConnection a_connection) {
            for (int i = 0; i < self.m_connections.Count; i++) {
                if (self.m_connections[i]?.Connection == null || self.m_connections[i].Connection == a_connection) {
                    self.RemovePlayers(i, false);
                    return;
                }
            }
        }

        [Restores(T, "AddClientAuthoritativeActor")]
        public static void AddClientAuthoritativeActor(ServerManager self, int a_playerId) {
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_playerId)) return;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return;
            info.ClientAuthoritativeActors.Add(a_playerId);
        }

        [Restores(T, "RemoveClientAuthoritativeActor")]
        public static void RemoveClientAuthoritativeActor(ServerManager self, int a_playerId) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return;
            info.ClientAuthoritativeActors.Remove(a_playerId);
        }

        [Restores(T, "AddTempServerAuthoritativeActor")]
        public static void AddTempServerAuthoritativeActor(ServerManager self, int a_playerId) {
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_playerId)) return;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return;
            self.m_interpolator.Clear(a_playerId);
            info.ServerAuthoritativeActors[a_playerId] = info.ServerPacketId;
        }

        [Restores(T, "AddServerAuthoritativeActor")]
        public static void AddServerAuthoritativeActor(ServerManager self, int a_playerId) {
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_playerId)) return;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return;
            self.m_interpolator.Clear(a_playerId);
            info.ServerAuthoritativeActors[a_playerId] = -1;
        }

        [Restores(T, "RemoveServerAuthoritativeActor")]
        public static void RemoveServerAuthoritativeActor(ServerManager self, int a_playerId) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return;
            info.ServerAuthoritativeActors.Remove(a_playerId);
        }

        [Restores(T, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(ServerManager self, int a_actorId) {
            if (SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is LogicActorType) return;
            self.DestroyedActors.Add(a_actorId);
        }

        [Restores(T, "RemovePlayer")]
        public static void RemovePlayer(ServerManager self, int a_playerId, bool a_removeConnectionIfFinalPlayerRemoved) {
            for (int i = 0; i < self.m_connections.Count; i++) {
                ServerManager.ConnectionInfo info = self.m_connections[i];
                if (!info.PlayerIds.Contains(a_playerId)) continue;
                info.PlayerIds.Remove(a_playerId);
                PlayerActorType.Component comp = PlayerActorType.Component.Components.Get(a_playerId);
                info.Identities.Remove(comp.SerializationFilename);
                info.PlayerCameraPositions.Remove(a_playerId);
                self.RemovePlayerEventSubscriptions(a_playerId);
                if (a_removeConnectionIfFinalPlayerRemoved && info.PlayerIds.Count <= 0) self.CloseConnection(info);
                return;
            }
            self.RemovePlayerEventSubscriptions(a_playerId);
        }

        [Restores(T, "RemovePlayerEventSubscriptions")]
        public static void RemovePlayerEventSubscriptions(ServerManager self, int a_playerId) {
            SingletonManager<PlayerManager>.Instance.RemovePlayer(a_playerId);
            ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(a_playerId, self.OnPlayerPosUpdate);
            ComponentManager.Instance.Events.RemoveEventListener<RotationModule.Component>(a_playerId, self.OnPlayerPosUpdate);
        }

        [Restores(T, "IsPrimaryPlayerForConnection")]
        public static bool IsPrimaryPlayerForConnection(ServerManager self, int a_playerId, out int a_connectionIndex) {
            for (int i = 0; i < self.m_connections.Count; i++) {
                ServerManager.ConnectionInfo info = self.m_connections[i];
                if (info.PlayerIds.Contains(a_playerId) && info.Connection.PlayerId == a_playerId) {
                    a_connectionIndex = i;
                    return true;
                }
            }
            a_connectionIndex = -1;
            return false;
        }

        // 0x18097ea00: state in DISCONNECT_WAIT_FOR_ACK..DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK ((uint)(state - 2) <= 3).
        [Restores(T, "ProcessDisconnecting")]
        public static void ProcessDisconnecting(ServerManager self, int a_connectionIndex, float a_deltaTime) {
            if (a_connectionIndex == -1) return;
            ServerManager.ConnectionInfo info = self.m_connections[a_connectionIndex];
            if (info == null) return;
            if ((uint)(info.ConnectionState - 2) > 3u) return;
            info.DisconnectTimeout -= a_deltaTime;
            bool timedOut = 0f >= info.DisconnectTimeout;
            bool acked = false;
            if (info.ConnectionState == ConnectionState.DISCONNECT_WAIT_FOR_CONFIRM_ACK_ACK) {
                if (!info.Messages.IsInFlight(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK))
                    acked = !info.Messages.IsInFlight(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK_ACK);
            }
            if (timedOut || acked) self.RemovePlayers(a_connectionIndex, false);
        }

        [Restores(T, "KickPlayer")]
        public static void KickPlayer(ServerManager self, int a_playerId) {
            if (!NetworkState.IsHostMachine) return;
            // approx: inlined IsPrimaryPlayerForConnection and RemovePlayers(int, bool) (same statements as those bodies)
            if (self.IsPrimaryPlayerForConnection(a_playerId, out int index)) self.RemovePlayers(index, true);
            else self.RemovePlayer(a_playerId, true);
        }

        [Restores(T, "RemovePlayers")]
        public static void RemovePlayers(ServerManager self, int a_connectionIndex, bool a_gracefulDisconnection) {
            if (a_connectionIndex < 0 || a_connectionIndex >= self.m_connections.Count) return;
            ServerManager.ConnectionInfo info = self.m_connections[a_connectionIndex];
            if (info == null) return;
            self.RemovePlayers(info, a_gracefulDisconnection, NetworkMessage_Disconnect.DisconnectReason.NONE);
        }

        [Restores(T, "RemovePlayers")]
        public static void RemovePlayers(ServerManager self, ServerManager.ConnectionInfo a_connection, bool a_gracefulDisconnection,
            NetworkMessage_Disconnect.DisconnectReason a_reason) {
            foreach (int id in BaseExtensions.ShallowClone(a_connection.PlayerIds)) {
                if (id > 0) self.RemovePlayer(id, false);
            }
            if (!a_gracefulDisconnection) {
                self.CloseConnection(a_connection);
                return;
            }
            a_connection.ConnectionState = ConnectionState.DISCONNECT_WAIT_FOR_ACK;
            a_connection.DisconnectTimeout = 2f;
            a_connection.Messages.Clear();
            NetworkMessage_Disconnect msg = new NetworkMessage_Disconnect();
            msg.Reason = a_reason;
            a_connection.Messages.AddMessage(NetworkMessage.MessageType.DISCONNECT, msg.Serialize(), -1);
        }

        [Restores(T, "CloseConnection")]
        public static void CloseConnection(ServerManager self, ServerManager.ConnectionInfo a_connection) {
            if (self.OnConnectionRemoved != null) self.OnConnectionRemoved.Invoke(a_connection);
            a_connection.Connection.Network.CloseConnection(a_connection.Connection);
            self.m_connections.Remove(a_connection);
            if (self.m_connections.Count == 0) NetworkState.EndOnlineCoop();
            if (self.OnConnectionClosed != null) self.OnConnectionClosed.Invoke();
        }

        // 0x18097f3d0. Native reads m_levelPosition (inlined Position getter) and m_isDriving directly.
        [Restores(T, "OnPlayerPosUpdate")]
        public static void OnPlayerPosUpdate(ServerManager self, int a_actorId) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_actorId);
            if (info == null) return;
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_actorId)) return;
            if (info.IsUpdatingFromClient) return;
            self.AddTempServerAuthoritativeActor(a_actorId);
            self.m_interpolator.Clear(a_actorId);
            PositionModule.Component pos = PositionModule.Component.Components.Get(a_actorId);
            self.m_interpolator.SetInterpPositionTarget(a_actorId, PositionModule.Component.__f_m_levelPosition(ref pos), 0f);
            if (!VehicleDriverModule.Component.Components.TryGet(a_actorId, out VehicleDriverModule.Component driver)) return;
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driver)) return;
            if (driver.VehicleActorId <= 0) return;
            self.m_interpolator.Clear(driver.VehicleActorId);
            PositionModule.Component vehiclePos = PositionModule.Component.Components.Get(driver.VehicleActorId);
            self.m_interpolator.SetInterpPositionTarget(driver.VehicleActorId, PositionModule.Component.__f_m_levelPosition(ref vehiclePos), 0f);
        }

        [Restores(T, "OnParentChanged")]
        public static void OnParentChanged(ServerManager self, Actor a_actor, int a_oldParent, int a_newParent) {
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_actor.Id)) return;
            if (a_newParent > 0 && VehicleModule.Component.Components.Has(a_newParent)) {
                self.m_interpolator.Clear(a_actor.Id);
                PositionModule.Component pos = PositionModule.Component.Components.Get(a_actor.Id);
                self.m_interpolator.SetInterpPositionTarget(a_actor.Id, PositionModule.Component.__f_m_levelPosition(ref pos), 0f);
                if (VehicleModule.Component.Components.Has(a_newParent)) {
                    self.m_interpolator.Clear(a_newParent);
                    PositionModule.Component parentPos = PositionModule.Component.Components.Get(a_newParent);
                    self.m_interpolator.SetInterpPositionTarget(a_newParent, PositionModule.Component.__f_m_levelPosition(ref parentPos), 0f);
                }
                ComponentManager.Instance.Events.AddEventListener<PositionModule.Component>(a_newParent, self.OnPlayerVehicleUpdated);
                ComponentManager.Instance.Events.AddEventListener<RotationModule.Component>(a_newParent, self.OnPlayerVehicleUpdated);
                return;
            }
            if (a_oldParent > 0 && VehicleModule.Component.Components.Has(a_oldParent)) {
                ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(a_oldParent, self.OnPlayerVehicleUpdated);
                ComponentManager.Instance.Events.RemoveEventListener<RotationModule.Component>(a_oldParent, self.OnPlayerVehicleUpdated);
            }
        }

        [Restores(T, "GetIsUpdatingFromClient")]
        public static bool GetIsUpdatingFromClient(ServerManager self, int a_actorId) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_actorId);
            if (info == null) return false;
            return info.IsUpdatingFromClient;
        }

        [Restores(T, "SetIsUpdatingFromClient")]
        public static void SetIsUpdatingFromClient(ServerManager self, int a_actorId, bool a_isUpdating) {
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_actorId);
            if (info != null) info.IsUpdatingFromClient = a_isUpdating;
        }

        [Restores(T, "GetConnectionInfo")]
        public static ServerManager.ConnectionInfo GetConnectionInfo(ServerManager self, IConnection a_connection) {
            foreach (ServerManager.ConnectionInfo info in self.m_connections) {
                if (info.Connection == a_connection) return info;
            }
            return null;
        }

        [Restores(T, "GetConnectionInfo")]
        public static ServerManager.ConnectionInfo GetConnectionInfo(ServerManager self, int a_playerId) {
            foreach (ServerManager.ConnectionInfo info in self.m_connections) {
                if (info.PlayerIds.Contains(a_playerId)) return info;
            }
            return null;
        }

        [Restores(T, "GetConnectionInfo")]
        public static ServerManager.ConnectionInfo GetConnectionInfo(ServerManager self, int a_playerId, out int a_index) {
            for (int i = 0; i < self.m_connections.Count; i++) {
                ServerManager.ConnectionInfo info = self.m_connections[i];
                if (info.PlayerIds.Contains(a_playerId)) {
                    a_index = i;
                    return info;
                }
            }
            a_index = -1;
            return null;
        }

        [Restores(T, "TryGetClientPlayerCameraGridPos")]
        public static bool TryGetClientPlayerCameraGridPos(ServerManager self, int a_playerId, out Vector2 a_camGridPos) {
            a_camGridPos = default;
            ServerManager.ConnectionInfo info = self.GetConnectionInfo(a_playerId);
            if (info == null) return false;
            return info.PlayerCameraPositions.TryGetValue(a_playerId, out a_camGridPos);
        }

        // Removes the first entry whose packet id (>= 0) has been acked, then stops.
        [Restores(T, "UpdateServerAuthoritativeActors")]
        public static void UpdateServerAuthoritativeActors(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            foreach (KeyValuePair<int, int> kv in a_connectionInfo.ServerAuthoritativeActors) {
                if (kv.Value < 0) continue;
                if (a_connectionInfo.AckedServerPacketId < kv.Value) continue;
                a_connectionInfo.ServerAuthoritativeActors.Remove(kv.Key);
                break;
            }
        }

        [Restores(T, "EVENT_OnPlayerFullyLoaded")]
        public static void EVENT_OnPlayerFullyLoaded(ServerManager self, IConnection a_connection,
            Core.Networking.Messages.NetworkMessage_PlayerFullyLoaded a_playerFullyLoaded) {
            a_connection.ClientIsFullyLoaded = true;
        }
    }
}
