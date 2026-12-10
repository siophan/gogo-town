using System;
using Core.Commands;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Utils.NetworkCallbackBase / NetworkCallback (all arities): the invoke, network-send and network-receive
    // halves that were still placeholders (ISIL NetworkCallbackBase.txt, NetworkCallback.txt, NetworkCallback`1/2/4/5.txt).
    // Constructors, listeners, TryRegister, CanInvokeNetwork, SendMessage and the whole `3 arity live in the
    // RestoredNetworkCallback*Codex / RestoredAudio*Codex files.
    public static class RestoredNetCallbacks {
        const string BaseType = "Core.Utils.NetworkCallbackBase";
        const string Plain = "Core.Utils.NetworkCallback";
        const string One = "Core.Utils.NetworkCallback`1";
        const string Two = "Core.Utils.NetworkCallback`2";
        const string Four = "Core.Utils.NetworkCallback`4";
        const string Five = "Core.Utils.NetworkCallback`5";

        // ------------------------------------------------------------------ NetworkCallbackBase

        // Host side of a broadcast callback: replay locally, then relay to every connection that does not own the
        // sending player.
        [Restores(BaseType, "EVENT_OnBroadcastMsg")]
        public static void Base_EVENT_OnBroadcastMsg(NetworkCallbackBase self, IConnection a_arg1, NetworkMessage.MessageInfo a_arg2) {
            if (a_arg2.Type != NetworkCallbackBase.__f_m_msg(self)) return;
            try {
                self.OnClientMsgInternal(a_arg2.Bytes);
                if (NetworkState.CurrentState == NetworkState.ENetworkState.Host) {
                    foreach (ServerManager.ConnectionInfo info in ServerManager.Instance.m_connections) {
                        if (info.PlayerIds.Contains(a_arg1.PlayerId)) continue;
                        NetworkMessage.SendMessage(info.Connection.PlayerId, NetworkCallbackBase.__f_m_msg(self), a_arg2.Bytes, false, false, -1);
                    }
                }
            } catch (Exception e) {
                Core.Debugging.Log.Error(string.Format("Exception after trying to process {0}", NetworkCallbackBase.__f_m_msg(self)), null);
                Debug.LogException(e);
            }
        }

        [Restores(BaseType, "EVENT_OnClientMsg")]
        public static void Base_EVENT_OnClientMsg(NetworkCallbackBase self, IConnection a_arg1, NetworkMessage.MessageInfo a_arg2) {
            if (a_arg2.Type != NetworkCallbackBase.__f_m_msg(self)) return;
            try {
                self.OnClientMsgInternal(a_arg2.Bytes);
            } catch (Exception e) {
                Core.Debugging.Log.Error(string.Format("Exception after trying to process {0}", NetworkCallbackBase.__f_m_msg(self)), null);
                Debug.LogException(e);
            }
        }

        // ------------------------------------------------------------------ NetworkCallback (no arguments)

        [Restores(Plain, "Invoke")]
        public static void Plain_Invoke(NetworkCallback self) {
            self.TryRegister();
            NetworkCallback.__f_m_callback(self).Invoke();
            // InvokeNetwork is inlined natively.
            if (self.CanInvokeNetwork())
                NetworkMessage.SendMessage(NetworkCallbackBase.__f_m_msg(self), null, false);
        }

        [Restores(Plain, "InvokeNetwork")]
        public static void Plain_InvokeNetwork(NetworkCallback self) {
            if (self.CanInvokeNetwork())
                NetworkMessage.SendMessage(NetworkCallbackBase.__f_m_msg(self), null, false);
        }

        [Restores(Plain, "OnClientMsgInternal")]
        public static void Plain_OnClientMsgInternal(NetworkCallback self, byte[] a_msg) {
            NetworkCallback.__f_m_callback(self).Invoke();
        }

        // ------------------------------------------------------------------ NetworkCallback`1
        // NetworkSerializer`1.Write / Read are inlined natively in all three methods.

        [Restores(One, "Invoke")]
        public static void One_Invoke<T1>(NetworkCallback<T1> self, T1 a_1) {
            self.TryRegister();
            NetworkCallback<T1>.__f_m_callback(self).Invoke(a_1);
            One_InvokeNetwork(self, a_1); // inlined natively
        }

        [Restores(One, "InvokeNetwork")]
        public static void One_InvokeNetwork<T1>(NetworkCallback<T1> self, T1 a_1) {
            if (!self.CanInvokeNetwork() || NetworkCallback<T1>.__f_m_serializer(self) == null) return;
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            INetworkSerializer<T1> s1 = NetworkSerializer<T1>.__f_m_serializer1(NetworkCallback<T1>.__f_m_serializer(self));
            if (s1 != null) s1.Write(writer, a_1);
            writer.BinaryWriter.Flush();
            self.SendMessage(writer.MemoryStream.ToArray());
        }

        [Restores(One, "OnClientMsgInternal")]
        public static void One_OnClientMsgInternal<T1>(NetworkCallback<T1> self, byte[] a_msg) {
            if (NetworkCallback<T1>.__f_m_serializer(self) == null) return;
            SerializerNetworkRead reader = new SerializerNetworkRead(a_msg);
            T1 v1 = NetworkSerializer<T1>.__f_m_serializer1(NetworkCallback<T1>.__f_m_serializer(self)).Read(reader);
            NetworkCallback<T1>.__f_m_callback(self).Invoke(v1);
        }

        // ------------------------------------------------------------------ NetworkCallback`2
        // NetworkSerializer`2.Write / Read are inlined natively.

        [Restores(Two, "Invoke")]
        public static void Two_Invoke<T1, T2>(NetworkCallback<T1, T2> self, T1 a_1, T2 a_2) {
            self.TryRegister();
            NetworkCallback<T1, T2>.__f_m_callback(self).Invoke(a_1, a_2);
            self.InvokeNetwork(a_1, a_2);
        }

        [Restores(Two, "InvokeNetwork")]
        public static void Two_InvokeNetwork<T1, T2>(NetworkCallback<T1, T2> self, T1 a_1, T2 a_2) {
            if (!self.CanInvokeNetwork() || NetworkCallback<T1, T2>.__f_m_serializer(self) == null) return;
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            NetworkSerializer<T1, T2> serializer = NetworkCallback<T1, T2>.__f_m_serializer(self);
            INetworkSerializer<T1> s1 = NetworkSerializer<T1, T2>.__f_m_serializer1(serializer);
            if (s1 != null) s1.Write(writer, a_1);
            INetworkSerializer<T2> s2 = NetworkSerializer<T1, T2>.__f_m_serializer2(serializer);
            if (s2 != null) s2.Write(writer, a_2);
            writer.BinaryWriter.Flush();
            self.SendMessage(writer.MemoryStream.ToArray());
        }

        [Restores(Two, "OnClientMsgInternal")]
        public static void Two_OnClientMsgInternal<T1, T2>(NetworkCallback<T1, T2> self, byte[] a_msg) {
            if (NetworkCallback<T1, T2>.__f_m_serializer(self) == null) return;
            SerializerNetworkRead reader = new SerializerNetworkRead(a_msg);
            NetworkSerializer<T1, T2> serializer = NetworkCallback<T1, T2>.__f_m_serializer(self);
            T1 v1 = NetworkSerializer<T1, T2>.__f_m_serializer1(serializer).Read(reader);
            T2 v2 = NetworkSerializer<T1, T2>.__f_m_serializer2(serializer).Read(reader);
            NetworkCallback<T1, T2>.__f_m_callback(self).Invoke(v1, v2);
        }

        // ------------------------------------------------------------------ NetworkCallback`4
        // `4 and `5 reuse one static writer per closed type instead of allocating one per send.

        [Restores(Four, ".cctor")]
        public static void Four_Cctor<T1, T2, T3, T4>() {
            NetworkCallback<T1, T2, T3, T4>.__f_s_writer() = new SerializerNetworkWrite();
        }

        [Restores(Four, "Invoke")]
        public static void Four_Invoke<T1, T2, T3, T4>(NetworkCallback<T1, T2, T3, T4> self, T1 a_1, T2 a_2, T3 a_3, T4 a_4) {
            self.TryRegister();
            NetworkCallback<T1, T2, T3, T4>.__f_m_callback(self).Invoke(a_1, a_2, a_3, a_4);
            self.InvokeNetwork(a_1, a_2, a_3, a_4);
        }

        // NetworkSerializer`4.Write is inlined natively; the game method is restored, so it is called here.
        [Restores(Four, "InvokeNetwork")]
        public static void Four_InvokeNetwork<T1, T2, T3, T4>(NetworkCallback<T1, T2, T3, T4> self, T1 a_1, T2 a_2, T3 a_3, T4 a_4) {
            if (!self.CanInvokeNetwork() || NetworkCallback<T1, T2, T3, T4>.__f_m_serializer(self) == null) return;
            NetworkCallback<T1, T2, T3, T4>.__f_s_writer().Reset();
            NetworkCallback<T1, T2, T3, T4>.__f_m_serializer(self).Write(NetworkCallback<T1, T2, T3, T4>.__f_s_writer(), a_1, a_2, a_3, a_4);
            NetworkCallback<T1, T2, T3, T4>.__f_s_writer().BinaryWriter.Flush();
            self.SendMessage(NetworkCallback<T1, T2, T3, T4>.__f_s_writer().MemoryStream.ToArray());
        }

        // ------------------------------------------------------------------ NetworkCallback`5

        [Restores(Five, ".cctor")]
        public static void Five_Cctor<T1, T2, T3, T4, T5>() {
            NetworkCallback<T1, T2, T3, T4, T5>.__f_s_writer() = new SerializerNetworkWrite();
        }

        [Restores(Five, "InvokeNetwork")]
        public static void Five_InvokeNetwork<T1, T2, T3, T4, T5>(NetworkCallback<T1, T2, T3, T4, T5> self, T1 a_1, T2 a_2, T3 a_3, T4 a_4, T5 a_5) {
            if (!self.CanInvokeNetwork() || NetworkCallback<T1, T2, T3, T4, T5>.__f_m_serializer(self) == null) return;
            NetworkCallback<T1, T2, T3, T4, T5>.__f_s_writer().Reset();
            NetworkCallback<T1, T2, T3, T4, T5>.__f_m_serializer(self).Write(NetworkCallback<T1, T2, T3, T4, T5>.__f_s_writer(), a_1, a_2, a_3, a_4, a_5);
            NetworkCallback<T1, T2, T3, T4, T5>.__f_s_writer().BinaryWriter.Flush();
            self.SendMessage(NetworkCallback<T1, T2, T3, T4, T5>.__f_s_writer().MemoryStream.ToArray());
        }

        [Restores(Five, "OnClientMsgInternal")]
        public static void Five_OnClientMsgInternal<T1, T2, T3, T4, T5>(NetworkCallback<T1, T2, T3, T4, T5> self, byte[] a_msg) {
            if (NetworkCallback<T1, T2, T3, T4, T5>.__f_m_serializer(self) == null) return;
            SerializerNetworkRead reader = new SerializerNetworkRead(a_msg);
            (T1, T2, T3, T4, T5) values = NetworkCallback<T1, T2, T3, T4, T5>.__f_m_serializer(self).Read(reader);
            NetworkCallback<T1, T2, T3, T4, T5>.__f_m_callback(self).Invoke(values.Item1, values.Item2, values.Item3, values.Item4, values.Item5);
        }
    }

    // Core.Utils.NetworkSerializer`1 / `2 / `5: leaves outside the netcb area (rule 4). NetworkCallback`5 calls
    // Write / Read of its serializer natively, so its network path needs them; `3 and `4 are already restored.
    public static class RestoredNetCallbacksSerializers {
        const string S1 = "Core.Utils.NetworkSerializer`1";
        const string S2 = "Core.Utils.NetworkSerializer`2";
        const string S5 = "Core.Utils.NetworkSerializer`5";

        [Restores(S1, ".ctor")]
        public static void S1_Ctor<T1>(NetworkSerializer<T1> self, INetworkSerializer<T1> serializer1) {
            NetworkSerializer<T1>.__f_m_serializer1(self) = serializer1;
        }

        [Restores(S1, "Write")]
        public static void S1_Write<T1>(NetworkSerializer<T1> self, SerializerNetworkWrite writer, T1 value1) {
            INetworkSerializer<T1> s1 = NetworkSerializer<T1>.__f_m_serializer1(self);
            if (s1 != null) s1.Write(writer, value1);
        }

        [Restores(S1, "Read")]
        public static T1 S1_Read<T1>(NetworkSerializer<T1> self, SerializerNetworkRead reader) {
            return NetworkSerializer<T1>.__f_m_serializer1(self).Read(reader);
        }

        [Restores(S2, "Write")]
        public static void S2_Write<T1, T2>(NetworkSerializer<T1, T2> self, SerializerNetworkWrite writer, T1 value1, T2 value2) {
            INetworkSerializer<T1> s1 = NetworkSerializer<T1, T2>.__f_m_serializer1(self);
            if (s1 != null) s1.Write(writer, value1);
            INetworkSerializer<T2> s2 = NetworkSerializer<T1, T2>.__f_m_serializer2(self);
            if (s2 != null) s2.Write(writer, value2);
        }

        [Restores(S2, "Read")]
        public static (T1, T2) S2_Read<T1, T2>(NetworkSerializer<T1, T2> self, SerializerNetworkRead reader) {
            T1 v1 = NetworkSerializer<T1, T2>.__f_m_serializer1(self).Read(reader);
            T2 v2 = NetworkSerializer<T1, T2>.__f_m_serializer2(self).Read(reader);
            return (v1, v2);
        }

        [Restores(S5, "Write")]
        public static void S5_Write<T1, T2, T3, T4, T5>(NetworkSerializer<T1, T2, T3, T4, T5> self, SerializerNetworkWrite writer, T1 value1, T2 value2, T3 value3, T4 value4, T5 value5) {
            INetworkSerializer<T1> s1 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer1(self);
            if (s1 != null) s1.Write(writer, value1);
            INetworkSerializer<T2> s2 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer2(self);
            if (s2 != null) s2.Write(writer, value2);
            INetworkSerializer<T3> s3 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer3(self);
            if (s3 != null) s3.Write(writer, value3);
            INetworkSerializer<T4> s4 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer4(self);
            if (s4 != null) s4.Write(writer, value4);
            INetworkSerializer<T5> s5 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer5(self);
            if (s5 != null) s5.Write(writer, value5);
        }

        [Restores(S5, "Read")]
        public static (T1, T2, T3, T4, T5) S5_Read<T1, T2, T3, T4, T5>(NetworkSerializer<T1, T2, T3, T4, T5> self, SerializerNetworkRead reader) {
            T1 v1 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer1(self).Read(reader);
            T2 v2 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer2(self).Read(reader);
            T3 v3 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer3(self).Read(reader);
            T4 v4 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer4(self).Read(reader);
            T5 v5 = NetworkSerializer<T1, T2, T3, T4, T5>.__f_m_serializer5(self).Read(reader);
            return (v1, v2, v3, v4, v5);
        }
    }

    // Core.Commands.BroadcastCommandListener`2 (+Message): a player command that every machine replays. With no
    // listener bound (single player) Send runs the callback directly; a host relays a client's message to the
    // other connections; a client sends to the host and also runs it locally.
    // ISIL BroadcastCommandListener`2.txt, BroadcastCommandListener`2_NestedType_Message.txt.
    public static class RestoredNetCallbacksBroadcast {
        const string T = "Core.Commands.BroadcastCommandListener`2";
        const string M = "Core.Commands.BroadcastCommandListener`2/Message";

        [Restores(T, ".cctor")]
        public static void Cctor<TMessage, TData>() where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            BroadcastCommandListener<TMessage, TData>.__f_s_message() = Activator.CreateInstance<TMessage>();
        }

        [Restores(T, ".ctor")]
        public static void Ctor<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self, NetworkMessage.MessageType a_type,
            Action<int, TData> a_callback, BroadcastCommandListener<TMessage, TData>.ReadDelegate a_read,
            BroadcastCommandListener<TMessage, TData>.WriteDelegate a_write)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self) = a_type;
            BroadcastCommandListener<TMessage, TData>.__f_m_callback(self) = a_callback;
            BroadcastCommandListener<TMessage, TData>.ReadCallback = a_read;
            BroadcastCommandListener<TMessage, TData>.WriteCallback = a_write;
            NetworkState.OnNetworkStateChanged.AddListener(self.EVENT_OnNetworkStateChanged);
            if (NetworkState.CurrentState != NetworkState.ENetworkState.None)
                self.EVENT_OnNetworkStateChanged(NetworkState.ENetworkState.None, NetworkState.CurrentState);
        }

        [Restores(T, "Dispose")]
        public static void Dispose<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            NetworkState.OnNetworkStateChanged.RemoveListener(self.EVENT_OnNetworkStateChanged);
            RemoveBinds(self); // inlined natively
        }

        [Restores(T, "EVENT_OnNetworkStateChanged")]
        public static void EVENT_OnNetworkStateChanged<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self,
            NetworkState.ENetworkState a_oldState, NetworkState.ENetworkState a_newState)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            if (a_oldState == NetworkState.ENetworkState.Host) {
                if (BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self)) {
                    NetworkMessage.StopListeningOnServer<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnServerMsg);
                    BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self) = false;
                }
            } else if (a_oldState == NetworkState.ENetworkState.Client) {
                if (BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self)) {
                    NetworkMessage.StopListeningOnClient<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnClientMsg);
                    BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self) = false;
                }
            }
            if (a_newState == NetworkState.ENetworkState.Host) {
                if (!BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self)) {
                    NetworkMessage.ListenOnServer<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnServerMsg);
                    BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self) = true;
                }
            } else if (a_newState == NetworkState.ENetworkState.Client) {
                if (!BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self)) {
                    NetworkMessage.ListenOnClient<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnClientMsg);
                    BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self) = true;
                }
            }
        }

        [Restores(T, "RemoveBinds")]
        public static void RemoveBinds<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            if (BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self))
                NetworkMessage.StopListeningOnClient<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnClientMsg);
            if (BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self))
                NetworkMessage.StopListeningOnServer<TMessage>(BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), self.EVENT_OnServerMsg);
            BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self) = false;
            BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self) = false;
        }

        [Restores(T, "EVENT_OnServerMsg")]
        public static void EVENT_OnServerMsg<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self, IConnection a_connection, TMessage a_message)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            Action<int, TData> callback = BroadcastCommandListener<TMessage, TData>.__f_m_callback(self);
            if (callback != null) callback(a_message.SourceActorId, a_message.Data);
            foreach (ServerManager.ConnectionInfo info in ServerManager.Instance.m_connections) {
                if (info.PlayerIds.Contains(a_message.SourceActorId)) continue;
                INetworkMessage.Send(info.Connection.PlayerId, BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self), a_message, false);
            }
        }

        [Restores(T, "EVENT_OnClientMsg")]
        public static void EVENT_OnClientMsg<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self, TMessage a_message)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            Action<int, TData> callback = BroadcastCommandListener<TMessage, TData>.__f_m_callback(self);
            if (callback != null) callback(a_message.SourceActorId, a_message.Data);
        }

        [Restores(T, "Send")]
        public static void Send<TMessage, TData>(BroadcastCommandListener<TMessage, TData> self, int a_from, TData a_data)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            Action<int, TData> callback;
            if (!BroadcastCommandListener<TMessage, TData>.__f_m_clientListener(self) && !BroadcastCommandListener<TMessage, TData>.__f_m_serverListener(self)) {
                callback = BroadcastCommandListener<TMessage, TData>.__f_m_callback(self);
                if (callback != null) callback(a_from, a_data);
                return;
            }
            BroadcastCommandListener<TMessage, TData>.__f_s_message().SourceActorId = a_from;
            BroadcastCommandListener<TMessage, TData>.__f_s_message().Data = a_data;
            // INetworkMessage.Send(type, msg, false) is inlined natively.
            NetworkMessage.MessageType type = BroadcastCommandListener<TMessage, TData>.__f_m_messageType(self);
            byte[] bytes = ((INetworkMessage)BroadcastCommandListener<TMessage, TData>.__f_s_message()).Serialize();
            NetworkMessage.SendMessage(type, bytes, false);
            callback = BroadcastCommandListener<TMessage, TData>.__f_m_callback(self);
            if (callback != null) callback(a_from, a_data);
        }

        // ------------------------------------------------------------------ Message

        [Restores(M, "Serialize")]
        public static byte[] Message_Serialize<TMessage, TData>(BroadcastCommandListener<TMessage, TData>.Message self)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            writer.BinaryWriter.Write(self.SourceActorId);
            BroadcastCommandListener<TMessage, TData>.WriteCallback.Invoke(self.Data, ref writer);
            writer.BinaryWriter.Flush();
            return writer.MemoryStream.ToArray();
        }

        [Restores(M, "DeserializeMessage")]
        public static void Message_DeserializeMessage<TMessage, TData>(BroadcastCommandListener<TMessage, TData>.Message self, byte[] a_bytes)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            self.SourceActorId = reader.BinaryReader.ReadInt32();
            self.Data = BroadcastCommandListener<TMessage, TData>.ReadCallback.Invoke(ref reader);
        }

        [Restores(M, "Validate")]
        public static bool Message_Validate<TMessage, TData>(BroadcastCommandListener<TMessage, TData>.Message self)
            where TMessage : BroadcastCommandListener<TMessage, TData>.Message, new() {
            return true;
        }
    }

    // Core.Commands.CommandListener: the host binds / unbinds the server handler of every player command
    // (straight-line native code: 60 ListenOnServer / StopListeningOnServer calls, same order in both).
    public static class RestoredNetCallbacksCommands {
        [Restores("Core.Commands.CommandListener", "RegisterCommands")]
        public static void RegisterCommands(CommandListener self) {
            NetworkMessage.ListenOnServer<CMD_DropItem>(NetworkMessage.MessageType.STORAGE_DROPITEM, CommandBase.ExecuteServerCommand<CMD_DropItem>);
            NetworkMessage.ListenOnServer<CMD_AddToStorage>(NetworkMessage.MessageType.STORAGE_ADDITEM, CommandBase.ExecuteServerCommand<CMD_AddToStorage>);
            NetworkMessage.ListenOnServer<CMD_TransferStorage>(NetworkMessage.MessageType.STORAGE_TRANSFERITEM, CommandBase.ExecuteServerCommand<CMD_TransferStorage>);
            NetworkMessage.ListenOnServer<CMD_Storage_DropInvalidStorage>(NetworkMessage.MessageType.STORAGE_DUMPINVALID, CommandBase.ExecuteServerCommand<CMD_Storage_DropInvalidStorage>);
            NetworkMessage.ListenOnServer<CMD_Storage_HoldItem>(NetworkMessage.MessageType.STORAGE_HOLD, CommandBase.ExecuteServerCommand<CMD_Storage_HoldItem>);
            NetworkMessage.ListenOnServer<CMD_Storage_ToggleLock>(NetworkMessage.MessageType.STORAGE_LOCK, CommandBase.ExecuteServerCommand<CMD_Storage_ToggleLock>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Planter>(NetworkMessage.MessageType.MANAGE_EQUIP_PLANTER, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Planter>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Recipe>(NetworkMessage.MessageType.MANAGE_EQUIP_RECIPE, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Recipe>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Item>(NetworkMessage.MessageType.MANAGE_EQUIP_ITEM, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Item>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Fitout>(NetworkMessage.MessageType.MANAGE_EQUIP_FITOUT, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Fitout>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_UserIcon>(NetworkMessage.MessageType.MANAGE_EQUIP_USERICON, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_UserIcon>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Owner>(NetworkMessage.MessageType.MANAGE_EQUIP_OWNER, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Owner>);
            NetworkMessage.ListenOnServer<CMD_EquipManagedItem_Treasure>(NetworkMessage.MessageType.MANAGE_EQUIP_TREASURE, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Treasure>);
            NetworkMessage.ListenOnServer<CMD_Manage_CourierPriority>(NetworkMessage.MessageType.MANAGE_COURIER_PRIORITY, CommandBase.ExecuteServerCommand<CMD_Manage_CourierPriority>);
            NetworkMessage.ListenOnServer<CMD_Manage_SetManagedOutput>(NetworkMessage.MessageType.MANAGE_MANAGED_OUTPUT, CommandBase.ExecuteServerCommand<CMD_Manage_SetManagedOutput>);
            NetworkMessage.ListenOnServer<CMD_Build_Place>(NetworkMessage.MessageType.BUILD_PLACE, CommandBase.ExecuteServerCommand<CMD_Build_Place>);
            NetworkMessage.ListenOnServer<CMD_Build_SetVariation>(NetworkMessage.MessageType.BUILD_CYCLEVARIATION, CommandBase.ExecuteServerCommand<CMD_Build_SetVariation>);
            NetworkMessage.ListenOnServer<CMD_Build_Terrain>(NetworkMessage.MessageType.BUILD_TERRAIN, CommandBase.ExecuteServerCommand<CMD_Build_Terrain>);
            NetworkMessage.ListenOnServer<CMD_Build_Colour>(NetworkMessage.MessageType.BUILD_COLOUR, CommandBase.ExecuteServerCommand<CMD_Build_Colour>);
            NetworkMessage.ListenOnServer<CMD_Build_Wallpaper>(NetworkMessage.MessageType.BUILD_WALLPAPER, CommandBase.ExecuteServerCommand<CMD_Build_Wallpaper>);
            NetworkMessage.ListenOnServer<CMD_Build_EditZone>(NetworkMessage.MessageType.BUILD_EDITZONE, CommandBase.ExecuteServerCommand<CMD_Build_EditZone>);
            NetworkMessage.ListenOnServer<CMD_Build_Delete>(NetworkMessage.MessageType.BUILD_DELETE, CommandBase.ExecuteServerCommand<CMD_Build_Delete>);
            NetworkMessage.ListenOnServer<CMD_Build_Move>(NetworkMessage.MessageType.BUILD_MOVE, CommandBase.ExecuteServerCommand<CMD_Build_Move>);
            NetworkMessage.ListenOnServer<CMD_Build_PlaceDockable>(NetworkMessage.MessageType.BUILD_PLACE_DOCKABLE, CommandBase.ExecuteServerCommand<CMD_Build_PlaceDockable>);
            NetworkMessage.ListenOnServer<CMD_Build_Blockers>(NetworkMessage.MessageType.BUILD_BLOCKER, CommandBase.ExecuteServerCommand<CMD_Build_Blockers>);
            NetworkMessage.ListenOnServer<CMD_TechTree_UnlockPackage>(NetworkMessage.MessageType.TECH_TREE_UNLOCK_REQUEST, CommandBase.ExecuteServerCommand<CMD_TechTree_UnlockPackage>);
            NetworkMessage.ListenOnServer<CMD_ResearchTree_UnlockPackage>(NetworkMessage.MessageType.RESEARCH_TREE_UNLOCK_REQUEST, CommandBase.ExecuteServerCommand<CMD_ResearchTree_UnlockPackage>);
            NetworkMessage.ListenOnServer<CMD_TechMode_Rebuy>(NetworkMessage.MessageType.TECH_TREE_REBUY_REQUEST, CommandBase.ExecuteServerCommand<CMD_TechMode_Rebuy>);
            NetworkMessage.ListenOnServer<CMD_Dialogue_Begin>(NetworkMessage.MessageType.DIALOGUE_BEGIN, CommandBase.ExecuteServerCommand<CMD_Dialogue_Begin>);
            NetworkMessage.ListenOnServer<CMD_Dialogue_End>(NetworkMessage.MessageType.DIALOGUE_END, CommandBase.ExecuteServerCommand<CMD_Dialogue_End>);
            NetworkMessage.ListenOnServer<CMD_LookAt>(NetworkMessage.MessageType.LOOK_AT, CommandBase.ExecuteServerCommand<CMD_LookAt>);
            NetworkMessage.ListenOnServer<Core.Stock.CMD_PurchaseStockItem>(NetworkMessage.MessageType.TRADER_PURCHASE, CommandBase.ExecuteServerCommand<Core.Stock.CMD_PurchaseStockItem>);
            NetworkMessage.ListenOnServer<CMD_ActionStageRequest>(NetworkMessage.MessageType.ACTION_STAGE, CommandBase.ExecuteServerCommand<CMD_ActionStageRequest>);
            NetworkMessage.ListenOnServer<CMD_SetStagePerformerData>(NetworkMessage.MessageType.ACTION_STAGE_SET_PERFORMER_DATA, CommandBase.ExecuteServerCommand<CMD_SetStagePerformerData>);
            NetworkMessage.ListenOnServer<CMD_Customisation_Apply>(NetworkMessage.MessageType.CUSTOMISATION_APPLY, CommandBase.ExecuteServerCommand<CMD_Customisation_Apply>);
            NetworkMessage.ListenOnServer<CMD_Customisation_Colour>(NetworkMessage.MessageType.CUSTOMISATION_COLOUR, CommandBase.ExecuteServerCommand<CMD_Customisation_Colour>);
            NetworkMessage.ListenOnServer<CMD_Customisation_ClearCustomClothing>(NetworkMessage.MessageType.CUSTOMISATION_CLEAR, CommandBase.ExecuteServerCommand<CMD_Customisation_ClearCustomClothing>);
            NetworkMessage.ListenOnServer<CMD_DetachDriver>(NetworkMessage.MessageType.DETACH_DRIVER, CommandBase.ExecuteServerCommand<CMD_DetachDriver>);
            NetworkMessage.ListenOnServer<CMD_DropOrDockTool>(NetworkMessage.MessageType.DROP_OR_DOCK_TOOL, CommandBase.ExecuteServerCommand<CMD_DropOrDockTool>);
            NetworkMessage.ListenOnServer<CMD_WidgetData_Add>(NetworkMessage.MessageType.WIDGET_ADD, CommandBase.ExecuteServerCommand<CMD_WidgetData_Add>);
            NetworkMessage.ListenOnServer<CMD_WidgetData_Remove>(NetworkMessage.MessageType.WIDGET_REMOVE, CommandBase.ExecuteServerCommand<CMD_WidgetData_Remove>);
            NetworkMessage.ListenOnServer<CMD_MapFilter_Set>(NetworkMessage.MessageType.MAP_FILTER_SET, CommandBase.ExecuteServerCommand<CMD_MapFilter_Set>);
            NetworkMessage.ListenOnServer<CMD_MarkAsSeen>(NetworkMessage.MessageType.MARK_AS_SEEN, CommandBase.ExecuteServerCommand<CMD_MarkAsSeen>);
            NetworkMessage.ListenOnServer<CMD_Import_Purchase>(NetworkMessage.MessageType.IMPORT_PURCHASE, CommandBase.ExecuteServerCommand<CMD_Import_Purchase>);
            NetworkMessage.ListenOnServer<CMD_Import_TrySpawnDrone>(NetworkMessage.MessageType.IMPORT_TRYSPAWNDRONE, CommandBase.ExecuteServerCommand<CMD_Import_TrySpawnDrone>);
            NetworkMessage.ListenOnServer<CMD_Unstuck>(NetworkMessage.MessageType.UNSTUCK, CommandBase.ExecuteServerCommand<CMD_Unstuck>);
            NetworkMessage.ListenOnServer<CMD_JoinRequest>(NetworkMessage.MessageType.NPC_REQUEST, CommandBase.ExecuteServerCommand<CMD_JoinRequest>);
            NetworkMessage.ListenOnServer<CMD_Recipe_Begin>(NetworkMessage.MessageType.RECIPE_BEGIN, CommandBase.ExecuteServerCommand<CMD_Recipe_Begin>);
            NetworkMessage.ListenOnServer<CMD_Recipe_Suspend>(NetworkMessage.MessageType.RECIPE_SUSPEND, CommandBase.ExecuteServerCommand<CMD_Recipe_Suspend>);
            NetworkMessage.ListenOnServer<CMD_Recipe_Progress>(NetworkMessage.MessageType.RECIPE_PROGRESS, CommandBase.ExecuteServerCommand<CMD_Recipe_Progress>);
            NetworkMessage.ListenOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_CreateDrone_Request>(NetworkMessage.MessageType.DRONE_CREATE, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_CreateDrone_Request>);
            NetworkMessage.ListenOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone>(NetworkMessage.MessageType.DRONE_DISMISS, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone>);
            NetworkMessage.ListenOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition>(NetworkMessage.MessageType.DRONE_POS, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition>);
            NetworkMessage.ListenOnServer<Core.Networking.Messages.CMD_AnimRequest>(NetworkMessage.MessageType.ANIM_EVENT_REQUEST, CommandBase.ExecuteServerCommand<Core.Networking.Messages.CMD_AnimRequest>);
            NetworkMessage.ListenOnServer<Core.UI.Menus.Feedback.CMD_RequestSaveUpload>(NetworkMessage.MessageType.FEEDBACK_REQUEST_SAVE, CommandBase.ExecuteServerCommand<Core.UI.Menus.Feedback.CMD_RequestSaveUpload>);
            NetworkMessage.ListenOnServer<CMD_SetCustomName>(NetworkMessage.MessageType.SET_CUSTOM_NAME, CommandBase.ExecuteServerCommand<CMD_SetCustomName>);
            NetworkMessage.ListenOnServer<CMD_DisposeActors>(NetworkMessage.MessageType.DISPOSE_ACTORS, CommandBase.ExecuteServerCommand<CMD_DisposeActors>);
            NetworkMessage.ListenOnServer<CMD_OnCustomisationComplete>(NetworkMessage.MessageType.CUSTOMISATION_COMPLETE, CommandBase.ExecuteServerCommand<CMD_OnCustomisationComplete>);
            NetworkMessage.ListenOnServer<CMD_Trigger_Logic>(NetworkMessage.MessageType.TRIGGER_LOGIC, CommandBase.ExecuteServerCommand<CMD_Trigger_Logic>);
            NetworkMessage.ListenOnServer<CMD_SetAchievementStat>(NetworkMessage.MessageType.ACHIEVEMENT_CLIENT_INFORM_SET, CommandBase.ExecuteServerCommand<CMD_SetAchievementStat>);
        }

        [Restores("Core.Commands.CommandListener", "DeregisterCommands")]
        public static void DeregisterCommands(CommandListener self) {
            NetworkMessage.StopListeningOnServer<CMD_DropItem>(NetworkMessage.MessageType.STORAGE_DROPITEM, CommandBase.ExecuteServerCommand<CMD_DropItem>);
            NetworkMessage.StopListeningOnServer<CMD_AddToStorage>(NetworkMessage.MessageType.STORAGE_ADDITEM, CommandBase.ExecuteServerCommand<CMD_AddToStorage>);
            NetworkMessage.StopListeningOnServer<CMD_TransferStorage>(NetworkMessage.MessageType.STORAGE_TRANSFERITEM, CommandBase.ExecuteServerCommand<CMD_TransferStorage>);
            NetworkMessage.StopListeningOnServer<CMD_Storage_DropInvalidStorage>(NetworkMessage.MessageType.STORAGE_DUMPINVALID, CommandBase.ExecuteServerCommand<CMD_Storage_DropInvalidStorage>);
            NetworkMessage.StopListeningOnServer<CMD_Storage_HoldItem>(NetworkMessage.MessageType.STORAGE_HOLD, CommandBase.ExecuteServerCommand<CMD_Storage_HoldItem>);
            NetworkMessage.StopListeningOnServer<CMD_Storage_ToggleLock>(NetworkMessage.MessageType.STORAGE_LOCK, CommandBase.ExecuteServerCommand<CMD_Storage_ToggleLock>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Planter>(NetworkMessage.MessageType.MANAGE_EQUIP_PLANTER, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Planter>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Recipe>(NetworkMessage.MessageType.MANAGE_EQUIP_RECIPE, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Recipe>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Item>(NetworkMessage.MessageType.MANAGE_EQUIP_ITEM, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Item>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Fitout>(NetworkMessage.MessageType.MANAGE_EQUIP_FITOUT, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Fitout>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_UserIcon>(NetworkMessage.MessageType.MANAGE_EQUIP_USERICON, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_UserIcon>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Owner>(NetworkMessage.MessageType.MANAGE_EQUIP_OWNER, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Owner>);
            NetworkMessage.StopListeningOnServer<CMD_EquipManagedItem_Treasure>(NetworkMessage.MessageType.MANAGE_EQUIP_TREASURE, CommandBase.ExecuteServerCommand<CMD_EquipManagedItem_Treasure>);
            NetworkMessage.StopListeningOnServer<CMD_Manage_CourierPriority>(NetworkMessage.MessageType.MANAGE_COURIER_PRIORITY, CommandBase.ExecuteServerCommand<CMD_Manage_CourierPriority>);
            NetworkMessage.StopListeningOnServer<CMD_Manage_SetManagedOutput>(NetworkMessage.MessageType.MANAGE_MANAGED_OUTPUT, CommandBase.ExecuteServerCommand<CMD_Manage_SetManagedOutput>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Place>(NetworkMessage.MessageType.BUILD_PLACE, CommandBase.ExecuteServerCommand<CMD_Build_Place>);
            NetworkMessage.StopListeningOnServer<CMD_Build_SetVariation>(NetworkMessage.MessageType.BUILD_CYCLEVARIATION, CommandBase.ExecuteServerCommand<CMD_Build_SetVariation>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Terrain>(NetworkMessage.MessageType.BUILD_TERRAIN, CommandBase.ExecuteServerCommand<CMD_Build_Terrain>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Colour>(NetworkMessage.MessageType.BUILD_COLOUR, CommandBase.ExecuteServerCommand<CMD_Build_Colour>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Wallpaper>(NetworkMessage.MessageType.BUILD_WALLPAPER, CommandBase.ExecuteServerCommand<CMD_Build_Wallpaper>);
            NetworkMessage.StopListeningOnServer<CMD_Build_EditZone>(NetworkMessage.MessageType.BUILD_EDITZONE, CommandBase.ExecuteServerCommand<CMD_Build_EditZone>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Delete>(NetworkMessage.MessageType.BUILD_DELETE, CommandBase.ExecuteServerCommand<CMD_Build_Delete>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Move>(NetworkMessage.MessageType.BUILD_MOVE, CommandBase.ExecuteServerCommand<CMD_Build_Move>);
            NetworkMessage.StopListeningOnServer<CMD_Build_PlaceDockable>(NetworkMessage.MessageType.BUILD_PLACE_DOCKABLE, CommandBase.ExecuteServerCommand<CMD_Build_PlaceDockable>);
            NetworkMessage.StopListeningOnServer<CMD_Build_Blockers>(NetworkMessage.MessageType.BUILD_BLOCKER, CommandBase.ExecuteServerCommand<CMD_Build_Blockers>);
            NetworkMessage.StopListeningOnServer<CMD_TechTree_UnlockPackage>(NetworkMessage.MessageType.TECH_TREE_UNLOCK_REQUEST, CommandBase.ExecuteServerCommand<CMD_TechTree_UnlockPackage>);
            NetworkMessage.StopListeningOnServer<CMD_ResearchTree_UnlockPackage>(NetworkMessage.MessageType.RESEARCH_TREE_UNLOCK_REQUEST, CommandBase.ExecuteServerCommand<CMD_ResearchTree_UnlockPackage>);
            NetworkMessage.StopListeningOnServer<CMD_TechMode_Rebuy>(NetworkMessage.MessageType.TECH_TREE_REBUY_REQUEST, CommandBase.ExecuteServerCommand<CMD_TechMode_Rebuy>);
            NetworkMessage.StopListeningOnServer<CMD_Dialogue_Begin>(NetworkMessage.MessageType.DIALOGUE_BEGIN, CommandBase.ExecuteServerCommand<CMD_Dialogue_Begin>);
            NetworkMessage.StopListeningOnServer<CMD_Dialogue_End>(NetworkMessage.MessageType.DIALOGUE_END, CommandBase.ExecuteServerCommand<CMD_Dialogue_End>);
            NetworkMessage.StopListeningOnServer<CMD_LookAt>(NetworkMessage.MessageType.LOOK_AT, CommandBase.ExecuteServerCommand<CMD_LookAt>);
            NetworkMessage.StopListeningOnServer<Core.Stock.CMD_PurchaseStockItem>(NetworkMessage.MessageType.TRADER_PURCHASE, CommandBase.ExecuteServerCommand<Core.Stock.CMD_PurchaseStockItem>);
            NetworkMessage.StopListeningOnServer<CMD_ActionStageRequest>(NetworkMessage.MessageType.ACTION_STAGE, CommandBase.ExecuteServerCommand<CMD_ActionStageRequest>);
            NetworkMessage.StopListeningOnServer<CMD_SetStagePerformerData>(NetworkMessage.MessageType.ACTION_STAGE_SET_PERFORMER_DATA, CommandBase.ExecuteServerCommand<CMD_SetStagePerformerData>);
            NetworkMessage.StopListeningOnServer<CMD_Customisation_Apply>(NetworkMessage.MessageType.CUSTOMISATION_APPLY, CommandBase.ExecuteServerCommand<CMD_Customisation_Apply>);
            NetworkMessage.StopListeningOnServer<CMD_Customisation_Colour>(NetworkMessage.MessageType.CUSTOMISATION_COLOUR, CommandBase.ExecuteServerCommand<CMD_Customisation_Colour>);
            NetworkMessage.StopListeningOnServer<CMD_Customisation_ClearCustomClothing>(NetworkMessage.MessageType.CUSTOMISATION_CLEAR, CommandBase.ExecuteServerCommand<CMD_Customisation_ClearCustomClothing>);
            NetworkMessage.StopListeningOnServer<CMD_DetachDriver>(NetworkMessage.MessageType.DETACH_DRIVER, CommandBase.ExecuteServerCommand<CMD_DetachDriver>);
            NetworkMessage.StopListeningOnServer<CMD_DropOrDockTool>(NetworkMessage.MessageType.DROP_OR_DOCK_TOOL, CommandBase.ExecuteServerCommand<CMD_DropOrDockTool>);
            NetworkMessage.StopListeningOnServer<CMD_WidgetData_Add>(NetworkMessage.MessageType.WIDGET_ADD, CommandBase.ExecuteServerCommand<CMD_WidgetData_Add>);
            NetworkMessage.StopListeningOnServer<CMD_WidgetData_Remove>(NetworkMessage.MessageType.WIDGET_REMOVE, CommandBase.ExecuteServerCommand<CMD_WidgetData_Remove>);
            NetworkMessage.StopListeningOnServer<CMD_MapFilter_Set>(NetworkMessage.MessageType.MAP_FILTER_SET, CommandBase.ExecuteServerCommand<CMD_MapFilter_Set>);
            NetworkMessage.StopListeningOnServer<CMD_MarkAsSeen>(NetworkMessage.MessageType.MARK_AS_SEEN, CommandBase.ExecuteServerCommand<CMD_MarkAsSeen>);
            NetworkMessage.StopListeningOnServer<CMD_Import_Purchase>(NetworkMessage.MessageType.IMPORT_PURCHASE, CommandBase.ExecuteServerCommand<CMD_Import_Purchase>);
            NetworkMessage.StopListeningOnServer<CMD_Import_TrySpawnDrone>(NetworkMessage.MessageType.IMPORT_TRYSPAWNDRONE, CommandBase.ExecuteServerCommand<CMD_Import_TrySpawnDrone>);
            NetworkMessage.StopListeningOnServer<CMD_Unstuck>(NetworkMessage.MessageType.UNSTUCK, CommandBase.ExecuteServerCommand<CMD_Unstuck>);
            NetworkMessage.StopListeningOnServer<CMD_JoinRequest>(NetworkMessage.MessageType.NPC_REQUEST, CommandBase.ExecuteServerCommand<CMD_JoinRequest>);
            NetworkMessage.StopListeningOnServer<CMD_Recipe_Begin>(NetworkMessage.MessageType.RECIPE_BEGIN, CommandBase.ExecuteServerCommand<CMD_Recipe_Begin>);
            NetworkMessage.StopListeningOnServer<CMD_Recipe_Suspend>(NetworkMessage.MessageType.RECIPE_SUSPEND, CommandBase.ExecuteServerCommand<CMD_Recipe_Suspend>);
            NetworkMessage.StopListeningOnServer<CMD_Recipe_Progress>(NetworkMessage.MessageType.RECIPE_PROGRESS, CommandBase.ExecuteServerCommand<CMD_Recipe_Progress>);
            NetworkMessage.StopListeningOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_CreateDrone_Request>(NetworkMessage.MessageType.DRONE_CREATE, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_CreateDrone_Request>);
            NetworkMessage.StopListeningOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone>(NetworkMessage.MessageType.DRONE_DISMISS, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone>);
            NetworkMessage.StopListeningOnServer<Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition>(NetworkMessage.MessageType.DRONE_POS, CommandBase.ExecuteServerCommand<Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition>);
            NetworkMessage.StopListeningOnServer<Core.Networking.Messages.CMD_AnimRequest>(NetworkMessage.MessageType.ANIM_EVENT_REQUEST, CommandBase.ExecuteServerCommand<Core.Networking.Messages.CMD_AnimRequest>);
            NetworkMessage.StopListeningOnServer<Core.UI.Menus.Feedback.CMD_RequestSaveUpload>(NetworkMessage.MessageType.FEEDBACK_REQUEST_SAVE, CommandBase.ExecuteServerCommand<Core.UI.Menus.Feedback.CMD_RequestSaveUpload>);
            NetworkMessage.StopListeningOnServer<CMD_SetCustomName>(NetworkMessage.MessageType.SET_CUSTOM_NAME, CommandBase.ExecuteServerCommand<CMD_SetCustomName>);
            NetworkMessage.StopListeningOnServer<CMD_DisposeActors>(NetworkMessage.MessageType.DISPOSE_ACTORS, CommandBase.ExecuteServerCommand<CMD_DisposeActors>);
            NetworkMessage.StopListeningOnServer<CMD_OnCustomisationComplete>(NetworkMessage.MessageType.CUSTOMISATION_COMPLETE, CommandBase.ExecuteServerCommand<CMD_OnCustomisationComplete>);
            NetworkMessage.StopListeningOnServer<CMD_Trigger_Logic>(NetworkMessage.MessageType.TRIGGER_LOGIC, CommandBase.ExecuteServerCommand<CMD_Trigger_Logic>);
            NetworkMessage.StopListeningOnServer<CMD_SetAchievementStat>(NetworkMessage.MessageType.ACHIEVEMENT_CLIENT_INFORM_SET, CommandBase.ExecuteServerCommand<CMD_SetAchievementStat>);
        }
    }
}
