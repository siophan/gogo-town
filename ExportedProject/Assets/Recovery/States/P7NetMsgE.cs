using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Global-namespace NetworkMessage: reliable message queue (pending / in-flight / reorder buffer) and listener statics.
    public static class P7NetMsgE
    {
        // ---------------- counts ----------------
        [Restores("NetworkMessage", "get_PendingCount")]
        public static int NM_PendingCount(NetworkMessage self)
        {
            return NetworkMessage.__f_m_pending(self).Count;
        }

        [Restores("NetworkMessage", "get_InFlightCount")]
        public static int NM_InFlightCount(NetworkMessage self)
        {
            return NetworkMessage.__f_m_inFlight(self).Count;
        }

        [Restores("NetworkMessage", "get_ReorderBufferCount")]
        public static int NM_ReorderBufferCount(NetworkMessage self)
        {
            return NetworkMessage.__f_m_recvReorderBuffer(self).Count;
        }

        // ---------------- listener statics ----------------
        [Restores("NetworkMessage", "ListenOnClient")]
        public static void NM_ListenOnClient<TData>(NetworkMessage.MessageType a_type, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            // inlined NetworkMessageListener.ListenOnClient + ClientListener.AddListener
            ClientListener<TData> listener = NetworkMessage.__f_s_listener().GetOrCreateListener<TData, ClientListener<TData>>(a_type);
            ClientListener<TData>.__f_m_callbacks(listener).Add(a_callback);
        }

        [Restores("NetworkMessage", "StopListeningOnClient")]
        public static void NM_StopListeningOnClient<TData>(NetworkMessage.MessageType a_type, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            NetworkMessage.__f_s_listener().StopListeningOnClient(a_type, a_callback);
        }

        [Restores("NetworkMessage", "ListenOnServer")]
        public static void NM_ListenOnServer<TData>(NetworkMessage.MessageType a_type, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            // inlined NetworkMessageListener.ListenOnServer + ServerListener.AddListener
            ServerListener<TData> listener = NetworkMessage.__f_s_listener().GetOrCreateListener<TData, ServerListener<TData>>(a_type);
            ServerListener<TData>.__f_m_callbacks(listener).Add(a_callback);
        }

        [Restores("NetworkMessage", "StopListeningOnServer")]
        public static void NM_StopListeningOnServer<TData>(NetworkMessage.MessageType a_type, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            NetworkMessage.__f_s_listener().StopListeningOnServer(a_type, a_callback);
        }

        [Restores("NetworkMessage", "OnEndMP")]
        public static void NM_OnEndMP()
        {
            NetworkMessage.__f_s_listener().OnEndMP(); // approx: inlined NetworkMessageListener.OnEndMP (same body, restored in P7NetMsgD)
        }

        [Restores("NetworkMessage", "Init")]
        public static void NM_Init(NetworkMessage self, bool a_host)
        {
            NetworkMessage.__f_m_pending(self).Clear();
            NetworkMessage.__f_m_inFlight(self).Clear();
            NetworkMessage.__f_m_recvReorderBuffer(self).Clear();
            NetworkMessage.__f_m_nextSendSeq(self) = 0;
            NetworkMessage.__f_m_nextExpectedRecvSeq(self) = 0;
            NetworkMessage.__f_s_listener().OnBeginMP(a_host); // approx: inlined NetworkMessageListener.OnBeginMP (same body, restored in P7NetMsgD)
        }

        // ---------------- send ----------------
        [Restores("NetworkMessage", "SendMessage", IsStatic = true)]
        public static void NM_SendMessageTo(int a_actorId, NetworkMessage.MessageType a_type, byte[] a_data, bool a_preUpdate, bool a_replaceIfExist, int a_playerId)
        {
            if (!NetworkState.IsOnlineCoop)
                return;
            if (!NetworkState.IsOnlineCoopClient)
            {
                SingletonManager<ServerManager>.Instance.AddMessageToClient(a_actorId, a_type, a_data, a_preUpdate);
                return;
            }
            if (a_actorId != 1)
                throw new Exception("Client is attempting to send a message to another client");
            NetworkMessage messages = SingletonManager<ClientNetworking>.Instance.m_messages;
            if (!a_replaceIfExist)
                messages.AddMessage(a_type, a_data, -1);
            else
                messages.AddOrReplaceMessage(a_playerId, a_type, a_data);
        }

        [Restores("NetworkMessage", "AddOrReplaceMessage")]
        public static void NM_AddOrReplaceMessage(NetworkMessage self, int a_playerId, NetworkMessage.MessageType a_messageType, byte[] a_data)
        {
            List<NetworkMessage.MessageInfo> pending = NetworkMessage.__f_m_pending(self);
            for (int i = 0; i < pending.Count; i++)
            {
                if (pending[i].PlayerId == a_playerId && pending[i].Type == a_messageType)
                {
                    NetworkMessage.MessageInfo info = pending[i];
                    info.Bytes = a_data;
                    NetworkMessage.__f_m_pending(self)[i] = info;
                    return;
                }
            }
            self.AddMessage(a_messageType, a_data, a_playerId);
        }

        [Restores("NetworkMessage", "IsInFlight")]
        public static bool NM_IsInFlight(NetworkMessage self, NetworkMessage.MessageType a_type)
        {
            List<NetworkMessage.MessageInfo> pending = NetworkMessage.__f_m_pending(self);
            for (int i = 0; i < pending.Count; i++)
            {
                if (NetworkMessage.__f_m_pending(self)[i].Type == a_type)
                    return true;
            }
            List<NetworkMessage.InFlightInfo> inFlight = NetworkMessage.__f_m_inFlight(self);
            for (int j = 0; j < inFlight.Count; j++)
            {
                List<NetworkMessage.MessageInfo> messages = inFlight[j].Messages;
                for (int k = 0; k < messages.Count; k++)
                {
                    if (messages[k].Type == a_type)
                        return true;
                }
            }
            return false;
        }

        // ---------------- acks / resend ----------------
        [Restores("NetworkMessage", "OnPacketAcked")]
        public static void NM_OnPacketAcked(NetworkMessage self, int a_highestAcked, uint a_ackBitmap)
        {
            using (NetworkMessage.__f_s_onPacketAcked().Auto())
            {
                for (int i = NetworkMessage.__f_m_inFlight(self).Count - 1; i >= 0; i--)
                {
                    int packetId = NetworkMessage.__f_m_inFlight(self)[i].PacketId;
                    if (packetId > a_highestAcked)
                        continue;
                    if (packetId != a_highestAcked)
                    {
                        int diff = a_highestAcked - packetId;
                        if (diff > 32)
                            continue;
                        if ((a_ackBitmap & (1u << ((diff - 1) & 31))) == 0)
                            continue;
                    }
                    NetworkMessage.__f_m_inFlight(self).RemoveAt(i);
                }
            }
        }

        [Restores("NetworkMessage", "RequeueTimedOut")]
        public static void NM_RequeueTimedOut(NetworkMessage self, float a_nowSec, float a_timeoutSec)
        {
            using (NetworkMessage.__f_s_requeueTimedOut().Auto())
            {
                for (int i = 0; i < NetworkMessage.__f_m_inFlight(self).Count; i++)
                {
                    NetworkMessage.InFlightInfo info = NetworkMessage.__f_m_inFlight(self)[i];
                    if (a_timeoutSec > a_nowSec - info.SentAtSec)
                        continue;
                    NetworkMessage.__f_m_pending(self).InsertRange(0, info.Messages);
                    NetworkMessage.__f_m_inFlight(self).RemoveAt(i--);
                }
            }
        }

        // ---------------- receive ----------------
        [Restores("NetworkMessage", "Deserialize")]
        public static bool NM_Deserialize(NetworkMessage self, SerializerRead a_reader, ref List<NetworkMessage.MessageInfo> a_messages)
        {
            var br = a_reader.BinaryReader;
            int count = br.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                NetworkMessage.MessageType type = (NetworkMessage.MessageType)br.ReadByte();
                int seq = br.ReadInt32();
                int length = br.ReadInt32();
                byte[] bytes = length != 0 ? br.ReadBytes(length) : null;
                if (seq < NetworkMessage.__f_m_nextExpectedRecvSeq(self))
                    continue;
                var info = new NetworkMessage.MessageInfo { Seq = seq, Type = type, PlayerId = 0, Bytes = bytes };
                if (seq != NetworkMessage.__f_m_nextExpectedRecvSeq(self))
                {
                    self.InsertIntoReorderBuffer(info);
                    continue;
                }
                a_messages.Add(info);
                NetworkMessage.__f_m_nextExpectedRecvSeq(self)++;
                self.DrainReorderBuffer(a_messages);
            }
            return true;
        }

        [Restores("NetworkMessage", "InsertIntoReorderBuffer")]
        public static void NM_InsertIntoReorderBuffer(NetworkMessage self, NetworkMessage.MessageInfo a_info)
        {
            List<NetworkMessage.MessageInfo> buffer = NetworkMessage.__f_m_recvReorderBuffer(self);
            for (int i = 0; i < buffer.Count; i++)
            {
                int seq = buffer[i].Seq;
                if (seq == a_info.Seq)
                    return;
                if (seq > a_info.Seq)
                {
                    buffer.Insert(i, a_info);
                    return;
                }
            }
            buffer.Add(a_info);
        }

        [Restores("NetworkMessage", "DrainReorderBuffer")]
        public static void NM_DrainReorderBuffer(NetworkMessage self, List<NetworkMessage.MessageInfo> a_messages)
        {
            while (NetworkMessage.__f_m_recvReorderBuffer(self).Count > 0
                && NetworkMessage.__f_m_recvReorderBuffer(self)[0].Seq == NetworkMessage.__f_m_nextExpectedRecvSeq(self))
            {
                a_messages.Add(NetworkMessage.__f_m_recvReorderBuffer(self)[0]);
                NetworkMessage.__f_m_recvReorderBuffer(self).RemoveAt(0);
                NetworkMessage.__f_m_nextExpectedRecvSeq(self)++;
            }
        }

        // ---------------- packet write ----------------
        [Restores("NetworkMessage", "Serialize")]
        public static void NM_Serialize(NetworkMessage self, SerializerNetworkWrite a_writer, int a_packetId, float a_nowSec,
            Dictionary<int, Vector2> a_playerCameraPositions, List<PositionModule.Component> a_playerPositions, bool a_disconnecting)
        {
            if (a_playerCameraPositions != null && a_playerPositions != null)
                self.CullMessages(a_playerCameraPositions, a_playerPositions);
            if (a_disconnecting)
                self.RemoveNonDisconnectMessages();
            long startPos = a_writer.MemoryStream.Position; // approx: native reads Position here and at the end for a profiler counter whose update is compiled out of the player build
            var bw = a_writer.BinaryWriter;
            bw.Write(NetworkMessage.__f_m_pending(self).Count);
            if (NetworkMessage.__f_m_pending(self).Count != 0)
            {
                for (int i = 0; i < NetworkMessage.__f_m_pending(self).Count; i++)
                {
                    NetworkMessage.MessageInfo info = NetworkMessage.__f_m_pending(self)[i];
                    if (info.Seq < 0)
                    {
                        info.Seq = NetworkMessage.__f_m_nextSendSeq(self)++;
                        NetworkMessage.__f_m_pending(self)[i] = info;
                    }
                    bw.Write((byte)info.Type);
                    bw.Write(info.Seq);
                    int length = info.Bytes != null ? info.Bytes.Length : 0;
                    bw.Write(length);
                    if (length > 0)
                        bw.Write(info.Bytes);
                }
                NetworkMessage.__f_m_inFlight(self).Add(new NetworkMessage.InFlightInfo
                {
                    PacketId = a_packetId,
                    SentAtSec = a_nowSec,
                    Messages = new List<NetworkMessage.MessageInfo>(NetworkMessage.__f_m_pending(self))
                });
                NetworkMessage.__f_m_pending(self).Clear();
            }
            long endPos = a_writer.MemoryStream.Position;
        }

        [Restores("NetworkMessage", "CullMessages")]
        public static void NM_CullMessages(NetworkMessage self, Dictionary<int, Vector2> a_playerCameraPositions, List<PositionModule.Component> a_playerPositions)
        {
            using (NetworkMessage.__f_s_cullMessages().Auto())
            {
                for (int i = NetworkMessage.__f_m_pending(self).Count - 1; i >= 0; i--)
                {
                    NetworkMessage.MessageInfo info = NetworkMessage.__f_m_pending(self)[i];
                    if (info.Type != NetworkMessage.MessageType.FLUX
                        && info.Type != NetworkMessage.MessageType.GLOBAL_NPC_EMOTE
                        && info.Type != NetworkMessage.MessageType.GLOBAL_NPC_VOICE)
                        continue;
                    if (info.Bytes == null || info.Bytes.Length < 4)
                        continue;
                    int targetId = BitConverter.ToInt32(info.Bytes, 0);
                    if (self.IsInRange(targetId, a_playerCameraPositions, a_playerPositions))
                        continue;
                    NetworkMessage.__f_m_pending(self).RemoveAt(i);
                }
            }
        }

        [Restores("NetworkMessage", "IsDisconnectType")]
        public static bool NM_IsDisconnectType(NetworkMessage.MessageType a_type)
        {
            return (uint)(a_type - NetworkMessage.MessageType.DISCONNECT) <= 4u;
        }

        [Restores("NetworkMessage", "RemoveNonDisconnectMessages")]
        public static void NM_RemoveNonDisconnectMessages(NetworkMessage self)
        {
            for (int i = NetworkMessage.__f_m_pending(self).Count - 1; i >= 0; i--)
            {
                if (!NetworkMessage.IsDisconnectType(NetworkMessage.__f_m_pending(self)[i].Type)) // approx: inlined IsDisconnectType (same body)
                    NetworkMessage.__f_m_pending(self).RemoveAt(i);
            }
            for (int j = NetworkMessage.__f_m_inFlight(self).Count - 1; j >= 0; j--)
            {
                List<NetworkMessage.MessageInfo> messages = NetworkMessage.__f_m_inFlight(self)[j].Messages;
                for (int k = messages.Count - 1; k >= 0; k--)
                {
                    if (!NetworkMessage.IsDisconnectType(messages[k].Type)) // approx: inlined IsDisconnectType (same body)
                        messages.RemoveAt(k);
                }
                if (messages.Count == 0)
                    NetworkMessage.__f_m_inFlight(self).RemoveAt(j);
            }
        }
    }
}
