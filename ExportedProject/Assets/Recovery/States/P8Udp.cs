using System;
using System.Collections.Generic;
using Core.Debugging;
using Core.Networking;
using Unity.Collections;
using Unity.Jobs;
using Unity.Networking.Transport;

namespace GGT.Recovery.States
{
    // par8 udp: Core.Networking.UDPUnityNetwork (the Unity Transport UDP network) + ClientNetworking::ConnectIP.
    // Read from objdis (objdis.sh + objclean.py) of every method, Ghidra for Listen / Update.
    // The native code is the player build of com.unity.transport, which inlines several NetworkDriver /
    // NetworkConnection helpers (Listen, Connect, Disconnect, GetConnectionState, ScheduleFlushSend, JobHandle.Complete,
    // DataStreamWriter.WriteBytes); they are called here through the same public API.
    // The editor build of the package adds collection-safety checks to some of them (exceptions on misuse) that the
    // player build lacks; on the paths below they do not trigger.
    // Sockets (NetworkDriver.Create + Bind / Connect) are behind P7Gates "net:multiplayer" (off by default).
    public static class P8Udp
    {
        const string T = "Core.Networking.UDPUnityNetwork";

        // NetworkSettings.WithNetworkConfigParameters values of Listen and Connect (constants 0x184808B60 / 0x184808B70,
        // 0x200 / 0x578, then false).
        static NetworkSettings CreateSettings()
        {
            NetworkSettings settings = default;
            settings.WithNetworkConfigParameters(
                connectTimeoutMS: 500,
                maxConnectAttempts: 10,
                disconnectTimeoutMS: 0,
                heartbeatTimeoutMS: 500,
                reconnectionTimeoutMS: 2000,
                maxFrameTimeMS: 0,
                fixedFrameTimeMS: 0,
                receiveQueueCapacity: 512,
                sendQueueCapacity: 512,
                maxMessageSize: 1400,
                performPathMtuDiscovery: false);
            return settings;
        }

        [Restores(T, "Listen")]
        public static bool Listen(UDPUnityNetwork self)
        {
            if (!P7Gates.IsOn("net:multiplayer"))
            {
                // gate: net:multiplayer (off by default; see P7Gates)
                // native failure path when Bind fails (the driver it would Dispose is not created here)
                Log.Error(LogFilters.Network, (object)string.Format("Unable to listen to UDP socket on port {0}.", (object)UDPUnityNetwork.DefaultPort), (UnityEngine.Object)null);
                return false;
            }

            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            driver = NetworkDriver.Create(CreateSettings());
            ushort port = UDPUnityNetwork.DefaultPort;
            if (driver.Bind(NetworkEndpoint.AnyIpv4.WithPort(port)) != 0)
            {
                driver.Dispose();
                Log.Error(LogFilters.Network, (object)string.Format("Unable to listen to UDP socket on port {0}.", (object)port), (UnityEngine.Object)null);
            }
            else
            {
                driver.Listen();
                UDPUnityNetwork.__f_m_isServer(self) = true;
            }
            return false; // native returns false on both paths
        }

        [Restores(T, "Connect")]
        public static bool Connect(UDPUnityNetwork self, ConnectToServerInfo a_endpoint)
        {
            List<UDPConnection> connections = UDPUnityNetwork.__f_m_connections(self);
            if (!P7Gates.IsOn("net:multiplayer"))
            {
                // gate: net:multiplayer (off by default; see P7Gates)
                // native path when the driver cannot bind: connections dropped, m_connection = default, returns true
                foreach (UDPConnection connection in connections)
                {
                    if (connection.Connection.IsCreated)
                        connection.Dispose();
                }
                connections.Clear();
                UDPUnityNetwork.__f_m_connection(self) = default;
                UDPUnityNetwork.__f_m_isServer(self) = false;
                return true;
            }

            foreach (UDPConnection connection in connections)
            {
                if (connection.Connection.IsCreated)
                    connection.Dispose();
            }
            connections.Clear();
            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            driver = NetworkDriver.Create(CreateSettings());
            UDPUnityNetwork.__f_m_connection(self) = driver.Connect(a_endpoint.Endpoint);
            UDPUnityNetwork.__f_m_isServer(self) = false;
            return true;
        }

        [Restores(T, "get_IsConnected")]
        public static bool get_IsConnected(UDPUnityNetwork self)
        {
            NetworkConnection connection = UDPUnityNetwork.__f_m_connection(self);
            return connection.IsCreated && connection.GetState(UDPUnityNetwork.__f_m_driver(self)) == NetworkConnection.State.Connected;
        }

        [Restores(T, "Update")]
        public static void Update(UDPUnityNetwork self)
        {
            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            if (!driver.IsCreated)
            {
                if (UDPUnityNetwork.__f_m_isServer(self) && !UDPUnityNetwork.__f_m_sessionLostFired(self))
                {
                    Action onSessionLost = UDPUnityNetwork.__f_OnSessionLost(self);
                    UDPUnityNetwork.__f_m_sessionLostFired(self) = true;
                    if (onSessionLost != null)
                        onSessionLost();
                }
                return;
            }

            driver.ScheduleUpdate(default(JobHandle)).Complete();

            if (UDPUnityNetwork.__f_m_isServer(self) && !UDPUnityNetwork.__f_m_sessionLostFired(self)
                && (!driver.Bound || !driver.Listening))
            {
                UDPUnityNetwork.__f_m_sessionLostFired(self) = true;
                Log.Error(LogFilters.Network, (object)string.Format("UDP listening socket lost (Bound:{0} Listening:{1})", (object)driver.Bound, (object)driver.Listening), (UnityEngine.Object)null);
                Action onSessionLost = UDPUnityNetwork.__f_OnSessionLost(self);
                if (onSessionLost != null)
                    onSessionLost();
                return;
            }

            if (UDPUnityNetwork.__f_m_isServer(self))
            {
                NetworkConnection accepted;
                while ((accepted = driver.Accept()) != default(NetworkConnection))
                {
                    UDPConnection connection = new UDPConnection(self);
                    connection.Connection = accepted;
                    Func<IConnection, bool> onConnected = UDPUnityNetwork.__f_OnConnected(self);
                    if (onConnected == null || !onConnected(connection))
                    {
                        accepted.Disconnect(driver);
                        break;
                    }
                    UDPUnityNetwork.__f_m_connections(self).Add(connection);
                }

                for (int i = 0; i < UDPUnityNetwork.__f_m_connections(self).Count; i++)
                {
                    while (UDPUnityNetwork.__f_m_connections(self)[i] != null)
                    {
                        NetworkEvent.Type type = driver.PopEventForConnection(UDPUnityNetwork.__f_m_connections(self)[i].Connection, out DataStreamReader reader);
                        if (type == NetworkEvent.Type.Empty)
                            break;
                        self.ProcessNetworkEvent(type, ref reader, UDPUnityNetwork.__f_m_connections(self)[i]);
                    }
                }
            }
            else
            {
                while (UDPUnityNetwork.__f_m_connection(self).IsCreated)
                {
                    NetworkEvent.Type type = UDPUnityNetwork.__f_m_connection(self).PopEvent(driver, out DataStreamReader reader);
                    if (type == NetworkEvent.Type.Empty)
                        break;
                    List<UDPConnection> list = UDPUnityNetwork.__f_m_connections(self);
                    self.ProcessNetworkEvent(type, ref reader, list.Count > 0 ? list[0] : null);
                }
            }

            for (int i = UDPUnityNetwork.__f_m_connections(self).Count - 1; i >= 0; i--)
            {
                if (UDPUnityNetwork.__f_m_connections(self)[i] == null)
                    UDPUnityNetwork.__f_m_connections(self).RemoveAt(i);
            }
        }

        [Restores(T, "ProcessNetworkEvent")]
        public static void ProcessNetworkEvent(UDPUnityNetwork self, NetworkEvent.Type a_event, ref DataStreamReader a_networkStream, UDPConnection a_connection)
        {
            switch (a_event)
            {
                case NetworkEvent.Type.Data:
                    self.ReadData(ref a_networkStream, a_connection); // approx: inlined ReadData (same statements)
                    break;
                case NetworkEvent.Type.Connect:
                {
                    UDPConnection connection = new UDPConnection(self);
                    connection.Connection = UDPUnityNetwork.__f_m_connection(self);
                    UDPUnityNetwork.__f_m_connections(self).Add(connection);
                    Func<IConnection, bool> onConnected = UDPUnityNetwork.__f_OnConnected(self);
                    if (onConnected != null)
                        onConnected(connection);
                    break;
                }
                case NetworkEvent.Type.Disconnect:
                {
                    Action<IConnection> onDisconnected = UDPUnityNetwork.__f_OnDisconnected(self);
                    if (onDisconnected != null)
                        onDisconnected(a_connection);
                    break;
                }
            }
        }

        [Restores(T, "ReadData")]
        public static void ReadData(UDPUnityNetwork self, ref DataStreamReader a_networkStream, UDPConnection a_connection)
        {
            if (UDPUnityNetwork.__f_OnDataReceived(self) == null)
                return;
            ref byte[] buffer = ref UDPUnityNetwork.__f_m_sharedReadBuffer(self);
            if (buffer == null || buffer.Length < a_networkStream.Length)
                buffer = new byte[a_networkStream.Length];
            for (int i = 0; i < a_networkStream.Length; i++)
                buffer[i] = a_networkStream.ReadByte();
            UDPUnityNetwork.__f_OnDataReceived(self)(a_connection, buffer, a_networkStream.Length);
        }

        [Restores(T, "CloseConnection")]
        public static void CloseConnection(UDPUnityNetwork self, IConnection a_connection)
        {
            List<UDPConnection> connections = UDPUnityNetwork.__f_m_connections(self);
            for (int i = 0; i < connections.Count; i++)
            {
                UDPConnection connection = connections[i];
                if (connection == a_connection && connection.Connection.IsCreated)
                {
                    connection.Connection.Disconnect(UDPUnityNetwork.__f_m_driver(self));
                    connection.Dispose();
                    UDPUnityNetwork.__f_m_connections(self)[i] = null;
                    return;
                }
            }
        }

        [Restores(T, "Close")]
        public static void Close(UDPUnityNetwork self)
        {
            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            if (UDPUnityNetwork.__f_m_connection(self).IsCreated)
            {
                UDPUnityNetwork.__f_m_connection(self).Disconnect(driver);
                UDPUnityNetwork.__f_m_connection(self) = default;
            }
            if (driver.IsCreated)
            {
                for (int i = 0; i < UDPUnityNetwork.__f_m_connections(self).Count; i++)
                {
                    UDPConnection connection = UDPUnityNetwork.__f_m_connections(self)[i];
                    if (connection != null && connection.Connection.IsCreated)
                    {
                        connection.Connection.Disconnect(driver);
                        connection.Dispose();
                    }
                }
                UDPUnityNetwork.__f_m_connections(self).Clear();
                driver.ScheduleUpdate(default(JobHandle)).Complete();
                driver.Dispose();
                driver = default;
            }
            UDPUnityNetwork.__f_m_sharedReadBuffer(self) = null;
            UDPUnityNetwork.__f_m_sessionLostFired(self) = false;
        }

        [Restores(T, "Send")]
        public static bool Send(UDPUnityNetwork self, IConnection a_connection, byte[] a_bytes, int a_bytesLength)
        {
            int index = -1;
            for (int i = 0; i < UDPUnityNetwork.__f_m_connections(self).Count; i++)
            {
                if (UDPUnityNetwork.__f_m_connections(self)[i] == a_connection)
                {
                    index = i;
                    break;
                }
            }
            if (index == -1)
                return false;

            UDPConnection connection = UDPUnityNetwork.__f_m_connections(self)[index];
            if (!connection.Connection.IsCreated)
            {
                Log.Error(LogFilters.Network, (object)string.Format("UDP: Send - Invalid connection {0}", a_connection), (UnityEngine.Object)null);
                return false;
            }

            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            int status = driver.BeginSend(connection.Connection, out DataStreamWriter writer);
            if (status == (int)Unity.Networking.Transport.Error.StatusCode.NetworkSendQueueFull)
            {
                driver.ScheduleFlushSend(default(JobHandle)).Complete();
                status = driver.BeginSend(connection.Connection, out writer);
            }
            if (status < 0)
            {
                Log.Error(LogFilters.Network, (object)string.Format("UDP: Send - BeginSend failed: {0} - numbytes:{1}", (object)status, (object)a_bytesLength), (UnityEngine.Object)null);
                return false;
            }

            writer.WriteBytes(a_bytes.AsSpan(0, a_bytesLength));
            status = driver.EndSend(writer);
            if (status >= 0)
                return true;
            Log.Error(LogFilters.Network, (object)string.Format("UDP: Send - EndSend failed: {0} - numbytes:{1}", (object)status, (object)a_bytesLength), (UnityEngine.Object)null);
            return false;
        }

        [Restores(T, "SimulateSessionLost")]
        public static void SimulateSessionLost(UDPUnityNetwork self)
        {
            if (UDPUnityNetwork.__f_m_sessionLostFired(self))
                return;
            ref NetworkDriver driver = ref UDPUnityNetwork.__f_m_driver(self);
            if (driver.IsCreated)
                driver.Dispose();
            driver = default;
        }

        // ---------------- ClientNetworking ----------------

        [Restores("Core.Networking.ClientNetworking", "ConnectIP")]
        public static bool ConnectIP(ClientNetworking self, string a_address, out INetwork a_network)
        {
            a_network = null;
            if (!P7Gates.IsOn("net:multiplayer"))
            {
                // gate: net:multiplayer (off by default; see P7Gates)
                // native failure value (address not parsed): a_network = null, false
                return false;
            }

            if (self.m_network != null)
            {
                self.DeregisterNetwork(self.m_network);
                self.m_network.Close();
                self.m_network = null;
            }
            self.m_network = new UDPUnityNetwork();
            self.RegisterNetwork(self.m_network);

            ConnectToServerInfo info = default;
            if (a_address == null || a_address.Length == 0)
            {
                info.Endpoint = NetworkEndpoint.LoopbackIpv4.WithPort(UDPUnityNetwork.DefaultPort);
            }
            else
            {
                ushort port = UDPUnityNetwork.DefaultPort;
                if (!NetworkEndpoint.TryParse(a_address, port, out info.Endpoint, NetworkFamily.Ipv4)
                    && !NetworkEndpoint.TryParse(a_address, port, out info.Endpoint, NetworkFamily.Ipv6))
                    return false;
            }
            a_network = self.m_network;
            return self.m_network.Connect(info);
        }
    }
}
