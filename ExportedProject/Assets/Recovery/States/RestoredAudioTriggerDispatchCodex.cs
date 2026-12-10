using System.Collections.Generic;
using Core.Audio;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioTriggerDispatchCodex
    {
        [Restores("Core.Audio.AudioManager", "TriggerSoundGlobal")]
        public static void TriggerGlobal(AudioManager self, SoundData sound, bool preventDuplicates, bool looping)
        {
            self.TriggerGlobal.Invoke(sound, preventDuplicates, looping);
        }

        [Restores("Core.Audio.AudioManager", "TriggerSoundActor")]
        public static void TriggerActor(AudioManager self, int actorId, Vector3 offset, SoundData sound)
        {
            self.TriggerActor.Invoke(actorId, offset, sound);
        }

        [Restores("Core.Utils.NetworkCallback`3", "Invoke")]
        public static void Invoke<T1, T2, T3>(NetworkCallback<T1, T2, T3> self, T1 first, T2 second, T3 third)
        {
            self.TryRegister();
            NetworkCallback<T1, T2, T3>.__f_m_callback(self).Invoke(first, second, third);
            self.InvokeNetwork(first, second, third);
        }

        [Restores("Core.Utils.NetworkCallback`3", "InvokeNetwork")]
        public static void InvokeNetwork<T1, T2, T3>(NetworkCallback<T1, T2, T3> self, T1 first, T2 second, T3 third)
        {
            if (!self.CanInvokeNetwork() || NetworkCallback<T1, T2, T3>.__f_m_serializer(self) == null)
                return;
            var writer = new SerializerNetworkWrite();
            NetworkCallback<T1, T2, T3>.__f_m_serializer(self).Write(writer, first, second, third);
            writer.BinaryWriter.Flush();
            self.SendMessage(writer.MemoryStream.ToArray());
        }

        [Restores("Core.Utils.NetworkCallbackBase", "SendMessage")]
        public static void SendCallback(NetworkCallbackBase self, byte[] bytes)
        {
            NetworkMessage.SendMessage(NetworkCallbackBase.__f_m_msg(self), bytes, false);
        }

        [Restores("NetworkMessage", "SendMessage", IsStatic = true)]
        public static void Send(NetworkMessage.MessageType type, byte[] bytes, bool preUpdate)
        {
            if (!NetworkState.IsOnlineCoop)
                return;
            if (NetworkState.IsOnlineCoopClient)
                ClientNetworking.Instance.m_messages.AddMessage(type, bytes, -1);
            else
                ServerManager.Instance.AddMessageAllClients(type, bytes, preUpdate);
        }

        [Restores("NetworkMessage", ".ctor")]
        public static void InitializeQueue(NetworkMessage self)
        {
            NetworkMessage.__f_m_pending(self) = new List<NetworkMessage.MessageInfo>();
            NetworkMessage.__f_m_inFlight(self) = new List<NetworkMessage.InFlightInfo>();
            NetworkMessage.__f_m_recvReorderBuffer(self) = new List<NetworkMessage.MessageInfo>();
        }

        [Restores("NetworkMessage", "AddMessage")]
        public static void AddMessage(NetworkMessage self, NetworkMessage.MessageType type, byte[] bytes, int playerId)
        {
            NetworkMessage.__f_m_pending(self).Add(new NetworkMessage.MessageInfo
            {
                Seq = -1,
                Type = type,
                PlayerId = playerId,
                Bytes = bytes
            });
        }

        [Restores("Core.Networking.ServerManager", "AddMessageAllClients")]
        public static void AddAll(ServerManager self, NetworkMessage.MessageType type, byte[] bytes, bool preUpdate)
        {
            foreach (var connection in self.m_connections)
            {
                var queue = preUpdate ? connection.PreUpdateMessages : connection.Messages;
                queue.AddMessage(type, bytes, -1);
            }
        }
    }
}
