using System.Collections.Generic;
using System.IO;
using Core.GFX.Cinematics;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Pooling;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: receive chain and update-data clearing (pass 10, area "server").
    // Translated from objdump of GameAssembly.dll. BinaryReader virtual slots: 10 ReadByte, 15 ReadInt32,
    // 19 ReadSingle, 22 ReadString (typeinfo.sh System.IO.BinaryReader).
    public static class R10ServerReceive {
        const string T = "Core.Networking.ServerManager";

        // 0x1809849f0
        [Restores(T, "ReceiveVersion")]
        public static bool ReceiveVersion(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, SerializerRead a_reader) {
            if (a_connectionInfo.GameInitStatus == GameInitStatus.READY) return true;
            BinaryReader reader = Serializer.__f_m_br(a_reader);
            if (reader.ReadInt32() <= a_connectionInfo.ClientInitStatusId) return false;
            byte status = reader.ReadByte();
            if (status == (byte)GameInitStatus.VERSION_REQUEST) {
                string version = reader.ReadString();
                if (version == NetworkState.NetworkingVersion) a_connectionInfo.GameInitStatus = GameInitStatus.READY;
                else a_connectionInfo.GameInitStatus = GameInitStatus.VERSION_RESPONSE_FAIL;
                return false;
            }
            if (status == (byte)GameInitStatus.VERSION_RESPONSE_FAIL_ACK &&
                a_connectionInfo.GameInitStatus == GameInitStatus.VERSION_RESPONSE_FAIL) {
                a_connectionInfo.FailedVersionCheck = true;
                a_connectionInfo.GameInitStatus = GameInitStatus.VERSION_RESPONSE_FAIL_ACK;
            }
            return false;
        }

        // 0x180984b70. Constants: 0x184807F40 = 0.5f, 0x184807E28 = 0.1f, 0x184808048 = 1f, 0x184808660 = -1f.
        [Restores(T, "ReceiveInterpTime")]
        public static void ReceiveInterpTime(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, SerializerRead a_reader) {
            float remote = Serializer.__f_m_br(a_reader).ReadSingle();
            a_connectionInfo.RemoteTime = remote;
            if (a_connectionInfo.StartingRemoteTimeSet) {
                float elapsed = remote - a_connectionInfo.StartingRemoteTime;
                float target = Time.unscaledTime - elapsed;
                float diff = target - a_connectionInfo.StartingLocalTime;
                if (Mathf.Abs(diff) > 0.5f)
                    target = (diff >= 0f ? 1f : -1f) * 0.5f + a_connectionInfo.StartingLocalTime;
                a_connectionInfo.StartingLocalTime = (target - a_connectionInfo.StartingLocalTime) * 0.1f + a_connectionInfo.StartingLocalTime;
            } else {
                a_connectionInfo.StartingRemoteTime = remote;
                a_connectionInfo.StartingLocalTime = Time.unscaledTime;
                a_connectionInfo.StartingRemoteTimeSet = true;
            }
            // Inlined UpdateInterpolatorInfo.
            Interpolator interp = self.m_interpolator;
            interp.RemoteTime = a_connectionInfo.RemoteTime;
            interp.StartingLocalTime = a_connectionInfo.StartingLocalTime;
            interp.StartingRemoteTime = a_connectionInfo.StartingRemoteTime;
        }

        // 0x180984d10. The two native handlers are the disposal of the pooled list and of the enumerator.
        [Restores(T, "ReceiveMessages")]
        public static void ReceiveMessages(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, SerializerRead a_reader) {
            using (ThreadSafeListPool<NetworkMessage.MessageInfo>.Get(out List<NetworkMessage.MessageInfo> messages)) {
                if (!a_connectionInfo.Messages.Deserialize(a_reader, ref messages)) return;
                foreach (NetworkMessage.MessageInfo message in messages) {
                    if (self.OnMessageReceived != null) self.OnMessageReceived.Invoke(a_connectionInfo.Connection, message);
                    self.TryProcessMessageInternal(a_connectionInfo, message);
                }
            }
        }

        // 0x180985000
        [Restores(T, "TryProcessMessageInternal")]
        public static void TryProcessMessageInternal(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, NetworkMessage.MessageInfo a_message) {
            if (a_message.Type == NetworkMessage.MessageType.CINEMATIC_REQUEST_UI_CLOSE) {
                CinematicState state = SingletonManager<CinematicManager>.Instance.CinematicState;
                state.HOST_ProcessUIRequest(a_connectionInfo.Connection.PlayerId, a_connectionInfo.PlayerIds);
            } else if (a_message.Type == NetworkMessage.MessageType.CINEMATIC_REQUEST_MAP_SETUP) {
                CinematicState state = SingletonManager<CinematicManager>.Instance.CinematicState;
                int playerId = a_connectionInfo.Connection.PlayerId;
                CinematicState.__f_m_manager(state).PopPlayerMap(playerId);
                NetworkMessage.SendMessage(playerId, NetworkMessage.MessageType.CINEMATIC_REQUEST_MAP_SETUP, null, false, false, -1);
            } else if (a_message.Type == NetworkMessage.MessageType.CINEMATIC_REQUEST_END) {
                CinematicState state = SingletonManager<CinematicManager>.Instance.CinematicState;
                int playerId = a_connectionInfo.Connection.PlayerId;
                CinematicState.__f_m_remotePlayersInCinematics(state).Remove(playerId);
                NetworkMessage.SendMessage(playerId, NetworkMessage.MessageType.CINEMATIC_REQUEST_END, null, false, false, -1);
            }
        }

        // 0x180987750
        [Restores(T, "ClearCompUpdateData")]
        public static void ClearCompUpdateData(ServerManager self) {
            self.NewActors.Clear();
            self.DestroyedActors.Clear();
            self.UpdatedComps.Clear();
            self.NewComps.Clear();
            self.RemovedComps.Clear();
        }

        // 0x180987920
        [Restores(T, "ClearConnectionUpdateData")]
        public static void ClearConnectionUpdateData(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            a_connectionInfo.NewActors.Clear();
            a_connectionInfo.DestroyedActors.Clear();
            a_connectionInfo.UpdatedComps.Clear();
            a_connectionInfo.NewComps.Clear();
            a_connectionInfo.RemovedComps.Clear();
        }
    }
}
