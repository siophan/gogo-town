using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.InputActions;
using Core.Actors.Types;
using Core.Commands;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Platform;
using Core.Player;
using Core.Serialization;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: construction, listening lifecycle, network registration (pass 10, area "server").
    // Translated from the ISIL dump + objdump of GameAssembly.dll (StartListening 0x18097acf0, StopListening
    // 0x18097b930, Close 0x18097d9f0, .ctor 0x18098a140, .cctor 0x18098abd0).
    // Interface slots (from the SteamRelayNetwork / SteamRelayConnection vtables): INetwork 0 Listen, 3 CloseConnection,
    // 4 Close, 6/7 OnConnected, 8/9 OnDisconnected, 10/11 OnDataReceived, 12/13 OnListenFailed, 14/15 OnSessionLost,
    // 18 IsServerStartingUp, 19 IsServerShuttingDown.
    public static class R10ServerLifecycle {
        const string T = "Core.Networking.ServerManager";

        [Restores(T, ".ctor")]
        public static void Ctor(ServerManager self) {
            self.m_commandListener = new CommandListener();
            self.m_connections = new List<ServerManager.ConnectionInfo>();
            self.m_interpolator = new Interpolator();
            self.m_playerInputActions = new Dictionary<int, PlayerInputAction>();
            self.OnMessageReceived = new Callback<IConnection, NetworkMessage.MessageInfo>();
            self.m_networks = new List<INetwork>();
            self.m_sharedWriterMain = new SerializerNetworkWrite();
            self.m_disconnectMsg = new NetworkMessage_Disconnect();
            self.m_pendingActions = new List<ServerManager.ActionInputData>();
            self.DestroyedActors = new HashSet<int>();
            self.NewActors = new HashSet<int>();
            self.NewComps = new HashSet<long>();
            self.UpdatedComps = new HashSet<long>();
            self.RemovedComps = new Dictionary<int, List<SerializedComponentId>>();
            self.OnConnectionAdded = new Callback<ServerManager.ConnectionInfo>();
            self.OnConnectionRemoved = new Callback<ServerManager.ConnectionInfo>();
            self.OnConnectionClosed = new Callback();
            self.OnRemotePlayerJoined = new Callback<int>();
            self.m_newActorsScratch = new HashSet<int>();
            self.m_newCompsScratch = new HashSet<long>();
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            ServerManager.m_timeout = 30;
            ServerManager.s_tickRateHz = 20;
            ServerManager.s_tickRateRate = 1f / ServerManager.s_tickRateHz;
            ServerManager.s_update = new ProfilerMarker("ServerManager.DoLateUpdate");
            ServerManager.MoveValues = new Dictionary<int, Vector2>();
        }

        [Restores(T, "get_HasActiveNetwork")]
        public static bool get_HasActiveNetwork(ServerManager self) => self.m_networks.Count > 0;

        [Restores(T, "add_OnListeningStopped")]
        public static void add_OnListeningStopped(ServerManager self, Action value) {
            // approx: the event and its backing field share one name in the publicized DLL (CS0229) and no __f_ accessor is
            // generated for it, so the field is reached by reflection (precedent: Menus/R9PhoneRootBCoop.cs:48-56); native
            // is the usual Delegate.Combine + Interlocked.CompareExchange loop (compare RestoredExpandableMutationCodex.cs:22),
            // which cannot be written without a ref to the field. The exported accessor bodies are empty.
            s_listeningStopped.SetValue(self, (Action)Delegate.Combine(ListeningStopped(self), value));
        }

        [Restores(T, "remove_OnListeningStopped")]
        public static void remove_OnListeningStopped(ServerManager self, Action value) {
            // approx: see add_OnListeningStopped.
            s_listeningStopped.SetValue(self, (Action)Delegate.Remove(ListeningStopped(self), value));
        }

        static readonly System.Reflection.FieldInfo s_listeningStopped = typeof(ServerManager).GetField("OnListeningStopped",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        static Action ListeningStopped(ServerManager self) => (Action)s_listeningStopped.GetValue(self);

        [Restores(T, "get_IsShuttingDown")]
        public static bool get_IsShuttingDown(ServerManager self) {
            for (int i = 0; i < self.m_networks.Count; i++)
                if (self.m_networks[i].IsServerShuttingDown) return true;
            return false;
        }

        [Restores(T, "get_IsStartingUp")]
        public static bool get_IsStartingUp(ServerManager self) {
            for (int i = 0; i < self.m_networks.Count; i++)
                if (self.m_networks[i].IsServerStartingUp) return true;
            return false;
        }

        [Restores(T, "ActorAdd")]
        public static void ActorAdd(ServerManager self, int a_actorId) => self.NewActors.Add(a_actorId);

        [Restores(T, "ComponentAdd")]
        public static void ComponentAdd(ServerManager self, int a_actorId, SerializedComponentId a_serializedComp) =>
            self.NewComps.Add(((long)a_actorId << 32) | (uint)a_serializedComp);

        [Restores(T, "ComponentCommit")]
        public static void ComponentCommit(ServerManager self, int a_actorId, SerializedComponentId a_serializedComp) =>
            self.UpdatedComps.Add(((long)a_actorId << 32) | (uint)a_serializedComp);

        [Restores(T, "ComponentRemove")]
        public static void ComponentRemove(ServerManager self, int a_actorId, SerializedComponentId a_serializedComp) =>
            Core.Tools.Extensions.DictionaryExtensions.CreateAndAdd(self.RemovedComps, a_actorId, a_serializedComp);

        [Restores(T, "StartListening")]
        public static void StartListening(ServerManager self) {
            self.Listen();
            self.IsListening = true;
            self.m_commandListener.RegisterCommands();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            SingletonManager<ActorManager>.Instance.OnParentChanged.AddListener(self.OnParentChanged);
            NetworkMessage.ListenOnServer<NetworkMessage_CreatePlayer>(NetworkMessage.MessageType.CREATE_PLAYER, self.EVENT_OnCreatePlayer);
            NetworkMessage.ListenOnServer<NetworkMessage_DestroyPlayer>(NetworkMessage.MessageType.DESTROY_PLAYER, self.EVENT_OnDestroyPlayer);
            NetworkMessage.ListenOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT, self.EVENT_OnDisconnect);
            NetworkMessage.ListenOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_ACK, self.EVENT_OnDisconnectAck);
            NetworkMessage.ListenOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.EVENT_OnDisconnectConfirm);
            NetworkMessage.ListenOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.EVENT_OnDisconnectConfirmAck);
            NetworkMessage.ListenOnServer<NetworkMessage_Vehicle_DetachDriverRequest>(NetworkMessage.MessageType.DRIVER_HAS_DETACHED, self.EVENT_OnDriverHasDetached);
            NetworkMessage.ListenOnServer<NetworkMessage_Vehicle_Attach>(NetworkMessage.MessageType.ATTACH_DRIVER, self.EVENT_OnDriverAttach);
            NetworkMessage.ListenOnServer<NetworkMessage_EndSyncActorUpdate>(NetworkMessage.MessageType.END_SYNC_ACTOR_UPDATE, self.EVENT_OnEndSyncActorUpdate);
            NetworkMessage.ListenOnServer<NetworkMessage_VehicleHitComplete_ClientAck>(NetworkMessage.MessageType.VEHICLE_HIT_COMPLETE_CLIENT_ACK, self.EVENT_OnVehicleHitComplete);
            NetworkMessage.ListenOnServer<NetworkMessage_InputAction>(NetworkMessage.MessageType.INPUT_ACTIONS, self.EVENT_OnPlayerActionInput);
            NetworkMessage.ListenOnServer<NetworkMessage_ActionRequest>(NetworkMessage.MessageType.ACTION_REQUEST, self.EVENT_OnPlayerActionRequest);
            NetworkMessage.ListenOnServer<NetworkMessage_InputTool>(NetworkMessage.MessageType.INPUT_TOOLS, self.EVENT_OnPlayerToolInput);
            NetworkMessage.ListenOnServer<NetworkMessage_PlayerFullyLoaded>(NetworkMessage.MessageType.PLAYER_FULLY_LOADED, self.EVENT_OnPlayerFullyLoaded);
            foreach (KeyValuePair<ELocalPlayerId, PlayerWrapper_Local> kv in SingletonManager<PlayerManager>.Instance.m_localPlayers) {
                PlayerWrapper_Local wrapper = kv.Value;
                PlayerActorType.Component comp = PlayerActorType.Component.Components.Get(wrapper.ActorId);
                PlatformController.__f_m_platform(Singleton<PlatformController>.Instance).SetPlayerComponent(wrapper.LocalId, ref comp);
                PlayerActorType.Component.Components.Commit(comp, true);
            }
        }

        [Restores(T, "StopListening")]
        public static void StopListening(ServerManager self) {
            self.Close();
            NetworkState.EndOnlineCoop();
            NetworkMessage.OnEndMP();
            self.IsListening = false;
            self.m_commandListener.DeregisterCommands();
            // Inlined CallbackBase.RemoveListener: if (m_listeners != null) m_listeners.Remove(listener).
            Callback<Actor, int, int> parentChanged = SingletonManager<ActorManager>.Instance.OnParentChanged;
            Action<Actor, int, int> onParentChanged = self.OnParentChanged;
            List<Action<Actor, int, int>> parentListeners = CallbackBase<Action<Actor, int, int>>.__f_m_listeners(parentChanged);
            if (parentListeners != null) parentListeners.Remove(onParentChanged);
            NetworkMessage.StopListeningOnServer<NetworkMessage_CreatePlayer>(NetworkMessage.MessageType.CREATE_PLAYER, self.EVENT_OnCreatePlayer);
            NetworkMessage.StopListeningOnServer<NetworkMessage_DestroyPlayer>(NetworkMessage.MessageType.DESTROY_PLAYER, self.EVENT_OnDestroyPlayer);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT, self.EVENT_OnDisconnect);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_ACK, self.EVENT_OnDisconnectAck);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.EVENT_OnDisconnectConfirm);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.EVENT_OnDisconnectConfirmAck);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Vehicle_DetachDriverRequest>(NetworkMessage.MessageType.DRIVER_HAS_DETACHED, self.EVENT_OnDriverHasDetached);
            NetworkMessage.StopListeningOnServer<NetworkMessage_Vehicle_Attach>(NetworkMessage.MessageType.ATTACH_DRIVER, self.EVENT_OnDriverAttach);
            NetworkMessage.StopListeningOnServer<NetworkMessage_EndSyncActorUpdate>(NetworkMessage.MessageType.END_SYNC_ACTOR_UPDATE, self.EVENT_OnEndSyncActorUpdate);
            NetworkMessage.StopListeningOnServer<NetworkMessage_VehicleHitComplete_ClientAck>(NetworkMessage.MessageType.VEHICLE_HIT_COMPLETE_CLIENT_ACK, self.EVENT_OnVehicleHitComplete);
            NetworkMessage.StopListeningOnServer<NetworkMessage_InputAction>(NetworkMessage.MessageType.INPUT_ACTIONS, self.EVENT_OnPlayerActionInput);
            NetworkMessage.StopListeningOnServer<NetworkMessage_ActionRequest>(NetworkMessage.MessageType.ACTION_REQUEST, self.EVENT_OnPlayerActionRequest);
            NetworkMessage.StopListeningOnServer<NetworkMessage_InputTool>(NetworkMessage.MessageType.INPUT_TOOLS, self.EVENT_OnPlayerToolInput);
            NetworkMessage.StopListeningOnServer<NetworkMessage_PlayerFullyLoaded>(NetworkMessage.MessageType.PLAYER_FULLY_LOADED, self.EVENT_OnPlayerFullyLoaded);
            Action stopped = ListeningStopped(self);
            if (stopped != null) stopped();
        }

        [Restores(T, "TryGetNetwork")]
        public static bool TryGetNetwork<TNet>(ServerManager self, out TNet a_network) where TNet : INetwork {
            foreach (INetwork network in self.m_networks) {
                if (network is TNet typed) {
                    a_network = typed;
                    return true;
                }
            }
            a_network = default;
            return false;
        }

        [Restores(T, "Listen")]
        public static void Listen(ServerManager self) {
            if (self.m_networks.Count > 0) {
                Log.Error(LogFilters.Network, (object)"Attempting to listen when we are already listening", (UnityEngine.Object)null);
                return;
            }
            self.m_interpolator.Clear();
            if (self.m_networks.Count == 0) {
                SteamRelayNetwork network = new SteamRelayNetwork();
                self.m_networks.Add(network);
                self.RegisterNetwork(network);
            }
            foreach (INetwork network in self.m_networks)
                network.Listen();
        }

        [Restores(T, "RegisterNetwork")]
        public static void RegisterNetwork(ServerManager self, INetwork a_network) {
            a_network.OnConnected += self.OnConnected;
            a_network.OnDisconnected += self.OnDisconnected;
            a_network.OnDataReceived += self.OnReceivedData;
            a_network.OnListenFailed += self.EVENT_OnListenFailed;
            a_network.OnSessionLost += self.EVENT_OnSessionLost;
        }

        [Restores(T, "DeregisterNetwork")]
        public static void DeregisterNetwork(ServerManager self, INetwork a_network) {
            a_network.OnConnected -= self.OnConnected;
            a_network.OnDisconnected -= self.OnDisconnected;
            a_network.OnDataReceived -= self.OnReceivedData;
            a_network.OnListenFailed -= self.EVENT_OnListenFailed;
            a_network.OnSessionLost -= self.EVENT_OnSessionLost;
        }

        // Native inlines SingletonManager<ServerManager>.InitInternal (set_Instance(this)).
        [Restores(T, "InitInternal")]
        public static void InitInternal(ServerManager self) {
            SingletonManager<ServerManager>.Instance = self;
            self.InitNetworkSerialisation();
        }

        [Restores(T, "DisposeOnQuitInternal")]
        public static void DisposeOnQuitInternal(ServerManager self) => self.StopListening();

        // Native inlines SingletonManager<ServerManager>.DisposeInternal (set_Instance(null)).
        [Restores(T, "DisposeInternal")]
        public static void DisposeInternal(ServerManager self) {
            SingletonManager<ServerManager>.Instance = null;
            self.StopListening();
        }

        [Restores(T, "OnGameExitInternal")]
        public static void OnGameExitInternal(ServerManager self) => self.StopListening();

        [Restores(T, "Close")]
        public static void Close(ServerManager self) {
            self.ClearCompUpdateData();
            for (int i = self.m_networks.Count - 1; i >= 0; i--) {
                INetwork network = self.m_networks[i];
                self.DeregisterNetwork(network);
                self.m_networks.RemoveAt(i);
                network.Close();
            }
            foreach (ServerManager.ConnectionInfo connection in self.m_connections) {
                // approx: inlined BaseExtensions.ShallowClone<int> (native: new List<int>(PlayerIds), same as the restored body;
                // a null source throws ArgumentNullException in both)
                List<int> ids = BaseExtensions.ShallowClone(connection.PlayerIds);
                foreach (int id in ids) {
                    if (id > 0) self.RemovePlayerEventSubscriptions(id);
                }
                connection.PlayerIds.Clear();
                connection.Identities.Clear();
                connection.PlayerCameraPositions.Clear();
            }
            self.m_interpolator.Clear();
            self.m_connections.Clear();
            self.m_sharedReaderMainBuffer = null;
            self.m_sharedReaderMain = null;
            Singleton<BufferPool>.Instance.FreeMemory();
            if (SingletonManager<ActorManager>.Instance) {
                // Inlined CallbackBase.RemoveListener.
                Callback<int> destroying = SingletonManager<ActorManager>.Instance.OnActorDestroying;
                Action<int> onDestroyed = self.EVENT_OnActorDestroyed;
                List<Action<int>> listeners = CallbackBase<Action<int>>.__f_m_listeners(destroying);
                if (listeners != null) listeners.Remove(onDestroyed);
            }
        }

        // 0x180989d90
        [Restores(T, "EVENT_OnListenFailed")]
        public static void EVENT_OnListenFailed(ServerManager self) {
            Log.Error(LogFilters.Network, (object)"Listen failed - stopping hosting", (UnityEngine.Object)null);
            self.StopListening();
        }

        // 0x180989e50
        [Restores(T, "EVENT_OnSessionLost")]
        public static void EVENT_OnSessionLost(ServerManager self) {
            if (!self.IsListening) return;
            Log.Error(LogFilters.Network, (object)"Session lost - stopping hosting", (UnityEngine.Object)null);
            self.StopListening();
        }

        // 0x180989f20
        [Restores(T, "HasInvitePlatform")]
        public static bool HasInvitePlatform(ServerManager self) =>
            PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) is ICodeInvitePlatform;

        // 0x180989f90 (ICodeInvitePlatform slot 2 = TryGetInviteCode, tail call)
        [Restores(T, "TryGetInviteCode")]
        public static bool TryGetInviteCode(ServerManager self, out string a_code) {
            a_code = string.Empty;
            if (self.m_networks.Count <= 0) return false;
            ICodeInvitePlatform platform = PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) as ICodeInvitePlatform;
            if (platform == null) return false;
            return platform.TryGetInviteCode(out a_code);
        }
    }

    public static class R10ServerConnectionInfo {
        const string T = "Core.Networking.ServerManager/ConnectionInfo";

        [Restores(T, ".ctor")]
        public static void Ctor(ServerManager.ConnectionInfo self) {
            self.PlayerIds = new List<int>();
            self.Identities = new HashSet<string>();
            self.PlayerCameraPositions = new Dictionary<int, Vector2>();
            self.AckedServerPacketId = -1;
            self.ClientPacketId = -1;
            self.PreUpdateMessages = new NetworkMessage();
            self.Messages = new NetworkMessage();
            self.NetworkComps = new NetworkComponents();
            self.DisconnectTimeout = -1f;
            self.DestroyedActors = new HashSet<int>();
            self.NewActors = new HashSet<int>();
            self.NewComps = new HashSet<long>();
            self.UpdatedComps = new HashSet<long>();
            self.RemovedComps = new Dictionary<int, List<SerializedComponentId>>();
            self.ClientAuthoritativeActors = new HashSet<int>();
            self.ServerAuthoritativeActors = new Dictionary<int, int>();
            self.Latency = new NetworkLatency();
        }

        [Restores(T, "get_HasPlayers")]
        public static bool get_HasPlayers(ServerManager.ConnectionInfo self) => self.PlayerIds.Count > 0;
    }
}
