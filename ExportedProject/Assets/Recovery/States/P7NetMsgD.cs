using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Commands;
using Core.Debugging;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;

namespace GGT.Recovery.States
{
    // CMD_AnimRequest, INetworkMessage statics, ClientListener`1 / ServerListener`1, NetworkMessageListener.
    public static class P7NetMsgD
    {
        // ---------------- CMD_AnimRequest ----------------
        [Restores("Core.Networking.Messages.CMD_AnimRequest", "RequestBind")]
        public static void Anim_RequestBind(int a_playerId, ActorEventSO a_event, bool a_pushState)
        {
            if (a_event == null)
                return;
            using (CommandPool<CMD_AnimRequest>.Get(a_playerId, out CMD_AnimRequest command))
            {
                CMD_AnimRequest.__f_Type(command) = CMD_AnimRequest.EType.Bind;
                CMD_AnimRequest.__f_Event(command) = a_event;
                CMD_AnimRequest.__f_CustomFadeValue(command) = a_event.DefaultFadeValue;
                CMD_AnimRequest.__f_PushState(command) = a_pushState;
                command.Execute();
            }
        }

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "RequestEnd")]
        public static void Anim_RequestEnd(int a_playerId, ActorEventSO a_event)
        {
            using (CommandPool<CMD_AnimRequest>.Get(a_playerId, out CMD_AnimRequest command))
            {
                CMD_AnimRequest.__f_Type(command) = CMD_AnimRequest.EType.End;
                CMD_AnimRequest.__f_Event(command) = a_event;
                CMD_AnimRequest.__f_CustomFadeValue(command) = false;
                CMD_AnimRequest.__f_CustomFadeOverride(command) = false;
                CMD_AnimRequest.__f_PushState(command) = false;
                command.Execute();
            }
        }

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "SerializeInternal")]
        public static void Anim_SerializeInternal(CMD_AnimRequest self, ref SerializerNetworkWrite a_writer)
        {
            BinaryExtensions.WriteEnum(a_writer.BinaryWriter, CMD_AnimRequest.__f_Type(self));
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, CMD_AnimRequest.__f_Event(self));
            // inlined BinaryExtensions.WriteBools(a, b, c)
            a_writer.BinaryWriter.Write((byte)((CMD_AnimRequest.__f_CustomFadeValue(self) ? 1 : 0)
                | (CMD_AnimRequest.__f_CustomFadeOverride(self) ? 2 : 0)
                | (CMD_AnimRequest.__f_PushState(self) ? 4 : 0)));
        }

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "DeserializeMessageInternal")]
        public static void Anim_DeserializeMessageInternal(CMD_AnimRequest self, ref SerializerNetworkRead a_reader)
        {
            CMD_AnimRequest.__f_Type(self) = BinaryExtensions.ReadEnum<CMD_AnimRequest.EType>(a_reader.BinaryReader);
            CMD_AnimRequest.__f_Event(self) = BinaryExtensions.ReadSO<ActorEventSO>(a_reader.BinaryReader);
            // inlined BinaryExtensions.ReadBools(a, b, c)
            byte bits = a_reader.BinaryReader.ReadByte();
            CMD_AnimRequest.__f_CustomFadeValue(self) = (bits & 1) != 0;
            CMD_AnimRequest.__f_CustomFadeOverride(self) = (bits & 2) != 0;
            CMD_AnimRequest.__f_PushState(self) = (bits & 4) != 0;
        }

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "ExecuteInternal")]
        public static void Anim_ExecuteInternal(CMD_AnimRequest self)
        {
            if (!ActorEventModule.Component.Components.TryGet(self.PlayerId, out ActorEventModule.Component eventC))
                return;
            switch (CMD_AnimRequest.__f_Type(self))
            {
                case CMD_AnimRequest.EType.Bind:
                    eventC.BindNewAction(CMD_AnimRequest.__f_Event(self), CMD_AnimRequest.__f_CustomFadeValue(self), CMD_AnimRequest.__f_PushState(self));
                    return;
                case CMD_AnimRequest.EType.End:
                    eventC.EndAction(CMD_AnimRequest.__f_Event(self), CMD_AnimRequest.__f_CustomFadeOverride(self), CMD_AnimRequest.__f_CustomFadeValue(self));
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ---------------- INetworkMessage statics ----------------
        [Restores("Core.Networking.Messages.INetworkMessage", "SendToServer")]
        public static void INM_SendToServer(NetworkMessage.MessageType a_type, INetworkMessage a_msg, bool a_replaceIfExist, int a_playerId)
        {
            if (a_msg == null)
                return;
            byte[] data = a_msg.Serialize();
            NetworkMessage.SendMessage(1, a_type, data, false, a_replaceIfExist, a_playerId);
        }

        [Restores("Core.Networking.Messages.INetworkMessage", "Send")]
        public static void INM_SendTo(int a_targetActorId, NetworkMessage.MessageType a_type, INetworkMessage a_msg, bool a_preUpdate)
        {
            if (a_msg == null)
                return;
            byte[] data = a_msg.Serialize();
            NetworkMessage.SendMessage(a_targetActorId, a_type, data, a_preUpdate, false, -1);
        }

        [Restores("Core.Networking.Messages.INetworkMessage", "Send")]
        public static void INM_Send(NetworkMessage.MessageType a_type, INetworkMessage a_msg, bool a_preUpdate)
        {
            if (a_msg == null)
                return;
            byte[] data = a_msg.Serialize();
            NetworkMessage.SendMessage(a_type, data, a_preUpdate);
        }

        // ---------------- ClientListener`1 ----------------
        [Restores("Core.Networking.Messages.ClientListener`1", ".ctor")]
        public static void CL_Ctor<TData>(ClientListener<TData> self) where TData : INetworkMessage, new()
        {
            ClientListener<TData>.__f_m_data(self) = Activator.CreateInstance<TData>();
            ClientListener<TData>.__f_m_callbacks(self) = new List<Action<TData>>();
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "get_HasListeners")]
        public static bool CL_HasListeners<TData>(ClientListener<TData> self) where TData : INetworkMessage, new()
        {
            return ClientListener<TData>.__f_m_callbacks(self).Count > 0;
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "ToString")]
        public static string CL_ToString<TData>(ClientListener<TData> self) where TData : INetworkMessage, new()
        {
            return string.Format("Callbacks: {0}", ClientListener<TData>.__f_m_callbacks(self).Count);
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "AddListener")]
        public static void CL_AddListener<TData>(ClientListener<TData> self, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            ClientListener<TData>.__f_m_callbacks(self).Add(a_callback);
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "RemoveListener")]
        public static void CL_RemoveListener<TData>(ClientListener<TData> self, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            ClientListener<TData>.__f_m_callbacks(self).Remove(a_callback);
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "OnMessageReceived")]
        public static void CL_OnMessageReceived<TData>(ClientListener<TData> self, IConnection a_connection, byte[] a_bytes) where TData : INetworkMessage, new()
        {
            try
            {
                ClientListener<TData>.__f_m_data(self).DeserializeMessage(a_bytes);
            }
            catch (Exception ex)
            {
                Log.Error((object)string.Format("Exception while deserializing {0} - callbacks will be ignored", typeof(TData)), null);
                UnityEngine.Debug.LogException(ex);
                return;
            }
            if (!ClientListener<TData>.__f_m_data(self).Validate())
            {
                Log.Error((object)string.Format("Invalid NetworkMessage Data for {0} - callbacks will be ignored", typeof(TData)), null);
                return;
            }
            foreach (Action<TData> callback in ClientListener<TData>.__f_m_callbacks(self))
                callback?.Invoke(ClientListener<TData>.__f_m_data(self));
        }

        [Restores("Core.Networking.Messages.ClientListener`1", "Dispose")]
        public static void CL_Dispose<TData>(ClientListener<TData> self) where TData : INetworkMessage, new()
        {
            // natively empty
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "Dispose")]
        public static void SL_Dispose<TData>(ServerListener<TData> self) where TData : INetworkMessage, new()
        {
            // natively empty
        }

        // ---------------- ServerListener`1 ----------------
        [Restores("Core.Networking.Messages.ServerListener`1", ".ctor")]
        public static void SL_Ctor<TData>(ServerListener<TData> self) where TData : INetworkMessage, new()
        {
            ServerListener<TData>.__f_m_data(self) = Activator.CreateInstance<TData>();
            ServerListener<TData>.__f_m_callbacks(self) = new List<Action<IConnection, TData>>();
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "get_HasListeners")]
        public static bool SL_HasListeners<TData>(ServerListener<TData> self) where TData : INetworkMessage, new()
        {
            return ServerListener<TData>.__f_m_callbacks(self).Count > 0;
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "ToString")]
        public static string SL_ToString<TData>(ServerListener<TData> self) where TData : INetworkMessage, new()
        {
            return string.Format("Callbacks: {0}", ServerListener<TData>.__f_m_callbacks(self).Count);
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "AddListener")]
        public static void SL_AddListener<TData>(ServerListener<TData> self, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            ServerListener<TData>.__f_m_callbacks(self).Add(a_callback);
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "RemoveListener")]
        public static void SL_RemoveListener<TData>(ServerListener<TData> self, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            ServerListener<TData>.__f_m_callbacks(self).Remove(a_callback);
        }

        [Restores("Core.Networking.Messages.ServerListener`1", "OnMessageReceived")]
        public static void SL_OnMessageReceived<TData>(ServerListener<TData> self, IConnection a_connection, byte[] a_bytes) where TData : INetworkMessage, new()
        {
            try
            {
                ServerListener<TData>.__f_m_data(self).DeserializeMessage(a_bytes);
            }
            catch (Exception ex)
            {
                Log.Error((object)string.Format("Exception while deserializing {0} - callbacks will be ignored", typeof(TData)), null);
                UnityEngine.Debug.LogException(ex);
                return;
            }
            if (!ServerListener<TData>.__f_m_data(self).Validate())
            {
                Log.Error((object)string.Format("Invalid NetworkMessage Data for {0} - callbacks will be ignored", typeof(TData)), null);
                return;
            }
            foreach (Action<IConnection, TData> callback in ServerListener<TData>.__f_m_callbacks(self))
                callback?.Invoke(a_connection, ServerListener<TData>.__f_m_data(self));
        }

        // ---------------- NetworkMessageListener ----------------
        const string NML = "Core.Networking.Messages.NetworkMessageListener";

        [Restores(NML, "GetOrCreateListener")]
        public static TListener NML_GetOrCreateListener<TData, TListener>(NetworkMessageListener self, NetworkMessage.MessageType a_type)
            where TData : INetworkMessage, new()
            where TListener : NetworkMessageListener.ITListener<TData>, new()
        {
            if (NetworkMessageListener.__f_m_listeners(self) == null)
                NetworkMessageListener.__f_m_listeners(self) = new Dictionary<NetworkMessage.MessageType, NetworkMessageListener.IListener>();
            if (!NetworkMessageListener.__f_m_listeners(self).TryGetValue(a_type, out NetworkMessageListener.IListener listener))
            {
                listener = new TListener();
                NetworkMessageListener.__f_m_listeners(self)[a_type] = listener;
            }
            if (!(listener is TListener))
            {
                Log.Error((object)string.Format("Current listener for {0} is ({1}) type {2} but we are expecting {3}", a_type, listener, listener.GetType(), typeof(TListener)), null);
                Log.Error((object)"This usually means that we have a client and server listener for the same message type", null);
                throw new SystemException("Invalid type when getting network listener");
            }
            return (TListener)listener;
        }

        [Restores(NML, "ListenOnClient")]
        public static void NML_ListenOnClient<TData>(NetworkMessageListener self, NetworkMessage.MessageType a_type, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            ClientListener<TData> listener = self.GetOrCreateListener<TData, ClientListener<TData>>(a_type);
            ClientListener<TData>.__f_m_callbacks(listener).Add(a_callback); // inlined ClientListener.AddListener
        }

        [Restores(NML, "StopListeningOnClient")]
        public static void NML_StopListeningOnClient<TData>(NetworkMessageListener self, NetworkMessage.MessageType a_type, Action<TData> a_callback) where TData : INetworkMessage, new()
        {
            var listeners = NetworkMessageListener.__f_m_listeners(self);
            if (listeners == null || !listeners.TryGetValue(a_type, out NetworkMessageListener.IListener listener))
                return;
            if (listener is ClientListener<TData> client)
            {
                ClientListener<TData>.__f_m_callbacks(client).Remove(a_callback); // inlined ClientListener.RemoveListener
                if (!NetworkMessageListener.__f_m_listeners(self)[a_type].HasListeners)
                {
                    NetworkMessageListener.__f_m_listeners(self)[a_type].Dispose();
                    NetworkMessageListener.__f_m_listeners(self).Remove(a_type);
                }
            }
        }

        [Restores(NML, "ListenOnServer")]
        public static void NML_ListenOnServer<TData>(NetworkMessageListener self, NetworkMessage.MessageType a_type, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            ServerListener<TData> listener = self.GetOrCreateListener<TData, ServerListener<TData>>(a_type);
            ServerListener<TData>.__f_m_callbacks(listener).Add(a_callback); // inlined ServerListener.AddListener
        }

        [Restores(NML, "StopListeningOnServer")]
        public static void NML_StopListeningOnServer<TData>(NetworkMessageListener self, NetworkMessage.MessageType a_type, Action<IConnection, TData> a_callback) where TData : INetworkMessage, new()
        {
            var listeners = NetworkMessageListener.__f_m_listeners(self);
            if (listeners == null || !listeners.TryGetValue(a_type, out NetworkMessageListener.IListener listener))
                return;
            if (listener is ServerListener<TData> server)
            {
                ServerListener<TData>.__f_m_callbacks(server).Remove(a_callback); // inlined ServerListener.RemoveListener
                if (!NetworkMessageListener.__f_m_listeners(self)[a_type].HasListeners)
                {
                    NetworkMessageListener.__f_m_listeners(self)[a_type].Dispose();
                    NetworkMessageListener.__f_m_listeners(self).Remove(a_type);
                }
            }
        }

        [Restores(NML, "OnBeginMP")]
        public static void NML_OnBeginMP(NetworkMessageListener self, bool a_isHost)
        {
            if (NetworkMessageListener.__f_m_isConnected(self))
                return;
            NetworkMessageListener.__f_m_isConnected(self) = true;
            NetworkMessageListener.__f_m_wasHost(self) = a_isHost;
            if (!a_isHost)
                SingletonManager<ClientNetworking>.Instance.OnMessageReceived.AddListener(self.EVENT_MessageReceivedOnClient);
            else
                SingletonManager<ServerManager>.Instance.OnMessageReceived.AddListener(self.EVENT_MessageReceivedOnServer);
        }

        [Restores(NML, "OnEndMP")]
        public static void NML_OnEndMP(NetworkMessageListener self)
        {
            if (!NetworkMessageListener.__f_m_isConnected(self))
                return;
            bool wasHost = NetworkMessageListener.__f_m_wasHost(self);
            NetworkMessageListener.__f_m_isConnected(self) = false;
            if (!wasHost)
                SingletonManager<ClientNetworking>.Instance.OnMessageReceived.RemoveListener(self.EVENT_MessageReceivedOnClient); // approx: inlined CallbackBase.RemoveListener
            else
                SingletonManager<ServerManager>.Instance.OnMessageReceived.RemoveListener(self.EVENT_MessageReceivedOnServer); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(NML, "EVENT_MessageReceivedOnServer")]
        public static void NML_EVENT_MessageReceivedOnServer(NetworkMessageListener self, IConnection a_connection, NetworkMessage.MessageInfo a_info)
        {
            var listeners = NetworkMessageListener.__f_m_listeners(self);
            if (listeners != null && listeners.TryGetValue(a_info.Type, out NetworkMessageListener.IListener listener))
                listener.OnMessageReceived(a_connection, a_info.Bytes);
        }
    }
}
