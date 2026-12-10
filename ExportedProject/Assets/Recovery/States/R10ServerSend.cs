using System.IO;
using Core.Networking;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: send loop (pass 10, area "server"). Translated from the ISIL dump + objdump of
    // GameAssembly.dll. Virtual slots (typeinfo.sh): BinaryWriter 7 Flush, 11 Write(byte), 19 Write(int),
    // 20 Write(uint), 23 Write(float), 24 Write(string); MemoryStream 12 get_Length, 14 set_Position, 33 SetLength,
    // 41 GetBuffer. IConnection interface slots 11 Send, 13 Update.
    public static class R10ServerSend {
        const string T = "Core.Networking.ServerManager";

        // 0x180980a40
        [Restores(T, "SendVersionInfo")]
        public static bool SendVersionInfo(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            if (a_connectionInfo.GameInitStatus != GameInitStatus.READY) {
                BinaryWriter bw = Serializer.__f_m_bw(a_writer);
                bw.Write(NetworkingCore.GameProtocolInitId);
                bw.Write((byte)a_connectionInfo.GameInitStatus);
                if (a_connectionInfo.GameInitStatus == GameInitStatus.VERSION_RESPONSE_FAIL)
                    bw.Write(NetworkState.NetworkingVersion); // approx: inlined NetworkState.get_NetworkingVersion (Application.version)
                bw.Flush();
                IConnection connection = a_connectionInfo.Connection;
                byte[] buffer = Serializer.__f_m_ms(a_writer).GetBuffer();
                connection.Send(buffer, (int)Serializer.__f_m_ms(a_writer).Length, IConnection.SendMode.RAW);
                return false;
            }
            if (a_connectionInfo.AckedServerPacketId >= 0) return true;
            BinaryWriter writer = Serializer.__f_m_bw(a_writer);
            writer.Write(NetworkingCore.GameProtocolInitId);
            writer.Write((byte)GameInitStatus.READY);
            writer.Flush();
            IConnection conn = a_connectionInfo.Connection;
            byte[] bytes = Serializer.__f_m_ms(a_writer).GetBuffer();
            conn.Send(bytes, (int)Serializer.__f_m_ms(a_writer).Length, IConnection.SendMode.RAW);
            Serializer.__f_m_ms(a_writer).SetLength(0);
            Serializer.__f_m_ms(a_writer).Position = 0;
            return true;
        }

        // 0x18097fe50. The native exception handlers are only the disposal of the profiler scope and of the list
        // enumerators. IConnection slots: 0 SupportsNoPacketReceivedTimeout, 7 ClientIsFullyLoaded, 9 HasAckedFirstPacket;
        // INetwork slot 5 Update. 0x184808274 = 5f (k_preLoadSilenceTimeoutSec).
        [Restores(T, "DoLateUpdate")]
        public static void DoLateUpdate(ServerManager self, float a_deltaTime) {
            using (ServerManager.s_update.Auto()) {
                self.__base_DoLateUpdate(a_deltaTime);
                if (self.m_networks.Count == 0) return;
                for (int i = self.m_networks.Count - 1; i >= 0; i--)
                    self.m_networks[i].Update();
                for (int i = self.m_connections.Count - 1; i >= 0; i--)
                    self.ProcessDisconnecting(i, a_deltaTime); // approx: inlined ProcessDisconnecting (same statements)
                if (self.m_connections.Count == 0) return;
                for (int i = self.m_connections.Count - 1; i >= 0; i--) {
                    ServerManager.ConnectionInfo info = self.m_connections[i];
                    if (info.GameInitStatus == GameInitStatus.VERSION_RESPONSE_FAIL_ACK && info.FailedVersionCheck)
                        self.CloseConnection(info);
                    info.Latency.Update();
                    bool remove = false;
                    if (!info.Connection.ClientIsFullyLoaded && info.ConnectionState == ConnectionState.CONNECTED) {
                        info.NoDataElapsed += a_deltaTime;
                        float timeout = info.Connection.HasAckedFirstPacket ? (float)ServerManager.m_timeout : 5f;
                        if (info.NoDataElapsed >= timeout) {
                            // approx: unverified, the boxed format argument (class 0x184F250E8) is taken as System.Single
                            // because the value is stored with movss before il2cpp_value_box.
                            Core.Debugging.Log.Error(Core.Debugging.LogFilters.Network,
                                (object)string.Format("Connection silent for {0}s before completing load — removing", timeout),
                                (UnityEngine.Object)null);
                            remove = true;
                        }
                    }
                    if (!remove) {
                        if (!info.Connection.SupportsNoPacketReceivedTimeout) continue;
                        if (!info.Connection.ClientIsFullyLoaded) continue;
                        if (info.ServerPacketId - info.AckedServerPacketId <= ServerManager.s_tickRateHz * ServerManager.m_timeout) continue;
                    }
                    self.RemovePlayers(info, false, NetworkMessage_Disconnect.DisconnectReason.NONE);
                }
                self.ProcessPendingActionInputs();
                self.UpdateGameState();
                foreach (ServerManager.ConnectionInfo info in self.m_connections)
                    self.UpdateServerAuthoritativeActors(info);
                foreach (ServerManager.ConnectionInfo info in self.m_connections) {
                    info.IsUpdatingFromClient = true;
                    // Inlined UpdateInterpolatorInfo.
                    self.m_interpolator.RemoteTime = info.RemoteTime;
                    self.m_interpolator.StartingLocalTime = info.StartingLocalTime;
                    self.m_interpolator.StartingRemoteTime = info.StartingRemoteTime;
                    foreach (int id in info.PlayerIds) {
                        self.m_interpolator.Update(id);
                        if (!Core.Actors.Modules.VehicleDriverModule.Component.Components.TryGet(id,
                                out Core.Actors.Modules.VehicleDriverModule.Component driver)) continue;
                        if (!Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isDriving(ref driver)) continue;
                        self.m_interpolator.Update(driver.VehicleActorId);
                    }
                    info.IsUpdatingFromClient = false;
                }
            }
        }

        // 0x180980e10
        [Restores(T, "UpdateGameState")]
        public static void UpdateGameState(ServerManager self) {
            float time = self.m_time + Time.unscaledDeltaTime;
            self.m_time = time;
            if (ServerManager.s_tickRateRate > time && !self.SendNow) return;
            self.SendNow = false;
            self.m_time = 0f;
            foreach (ServerManager.ConnectionInfo info in self.m_connections) {
                self.CloneCompUpdateDataToConnection(info);
                MemoryStream ms = Serializer.__f_m_ms(self.m_sharedWriterMain);
                ms.SetLength(0);
                Serializer.__f_m_ms(self.m_sharedWriterMain).Position = 0;
                if (!self.SendVersionInfo(info, self.m_sharedWriterMain)) continue;
                if (!info.Connection.Update()) continue;
                // Inlined UpdateInterpolatorInfo.
                self.m_interpolator.RemoteTime = info.RemoteTime;
                self.m_interpolator.StartingLocalTime = info.StartingLocalTime;
                self.m_interpolator.StartingRemoteTime = info.StartingRemoteTime;
                if (info.ServerPacketId > 0 && info.AckedServerPacketId < 0) continue;
                BinaryWriter bw = Serializer.__f_m_bw(self.m_sharedWriterMain);
                bw.Write(info.ServerPacketId);
                bw.Write(info.AckedServerPacketId);
                bw.Write(info.ClientPacketId);
                bw.Write(info.ClientPacketRecvBitmap);
                bw.Write(Time.unscaledTime);
                self.SendGameState(info, self.m_sharedWriterMain);
                bw.Flush();
                IConnection connection = info.Connection;
                byte[] buffer = Serializer.__f_m_ms(self.m_sharedWriterMain).GetBuffer();
                connection.Send(buffer, (int)Serializer.__f_m_ms(self.m_sharedWriterMain).Length, IConnection.SendMode.FRAGMENTED);
                info.Latency.OnPacketSent(info.ServerPacketId);
                info.ServerPacketId++;
                self.ClearConnectionUpdateData(info);
            }
            self.ClearCompUpdateData();
        }
    }
}
