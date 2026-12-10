using System;
using System.Collections.Generic;
using System.Diagnostics;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;
using Unity.Profiling;
using NM = NetworkMessage;
using NL = Core.Networking.Messages.NetworkMessageListener;

namespace GGT.Recovery.States {
    // Native evidence: IsilDump/DWC.Core/Core/Networking/NetworkStatusMessage{,`1}.txt,
    // Core/Networking/Messages/NetworkMessageListener.txt and NetworkMessage.txt.
    // Generic method boundaries rechecked with objdump (shared get_MessageType ISIL spills into other functions).
    // No transport implementation, platform service or online connection is restored here.
    // Send delegates to the original NetworkMessage.SendMessage overloads; tests do not call these entry points.
    public static class RestoredNetworkStatusCodex {
        const string S="Core.Networking.NetworkStatusMessage`1";
        const string B="Core.Networking.NetworkStatusMessage";
        const string L="Core.Networking.Messages.NetworkMessageListener";

        [Restores(S,".ctor")]
        public static void Construct<T>(NetworkStatusMessage<T> self, NM.MessageType a_messageType, Type a_sourceType) where T:Enum {
            NetworkStatusMessage<T>.__f_m_read(self)=new Dictionary<T,Action<SerializerNetworkRead>>();
            NetworkStatusMessage<T>.__bf_MessageType(self)=a_messageType;
            NetworkStatusMessage<T>.__bf_SourceType(self)=a_sourceType;
        }
        [Restores(S,"Register")]
        public static void Register<T>(NetworkStatusMessage<T> self,T a_event,Action<SerializerNetworkRead> a_readCallback) where T:Enum =>
            NetworkStatusMessage<T>.__f_m_read(self).Add(a_event,a_readCallback);
        [Restores(S,"Subscribe")]
        public static void Subscribe<T>(NetworkStatusMessage<T> self) where T:Enum => NM.Listener.ListenGenericOnClient(self.MessageType,self);
        [Restores(S,"Unsubscribe")]
        public static void Unsubscribe<T>(NetworkStatusMessage<T> self) where T:Enum => NM.Listener.StopGenericListenOnClient(self.MessageType,self);
        [Restores(S,"get_CanSend")]
        public static bool CanSend<T>(NetworkStatusMessage<T> self) where T:Enum => (int)NetworkState.__bf_CurrentState()==1;
        [Restores(B,"CanSend")]
        public static bool CanSendNullable<T>(NetworkStatusMessage<T> a_msg) where T:Enum => a_msg!=null&&a_msg.CanSend;
        [Restores(S,"OnNetworkMessageReceived")]
        public static void Received<T>(NetworkStatusMessage<T> self,NM.MessageInfo a_info) where T:Enum => self.DeserializeMessage(a_info.Bytes);
        [Restores(S,"DeserializeMessage")]
        public static void Deserialize<T>(NetworkStatusMessage<T> self,byte[] a_bytes) where T:Enum {
            var packet=new SerializerNetworkRead(a_bytes);
            var reader=Serializer.__f_m_br(packet);
            T kind=(T)Enum.ToObject(typeof(T),reader.ReadInt32());
            Type source=Type.GetType(reader.ReadString());
            if(source!=self.SourceType)return;
            if(!NetworkStatusMessage<T>.__f_m_read(self).TryGetValue(kind,out var callback))
                throw new Exception(string.Format("Unable to find message for {0}",kind));
            callback?.Invoke(packet);
            // Native does not dispose the packet: callback owns/consumes the remaining stream.
        }
        [Restores(S,"PrepareSend")]
        public static SerializerNetworkWrite Prepare<T>(NetworkStatusMessage<T> self,int a_event) where T:Enum {
            if(self.SourceType==null)throw new Exception("SourceType is Required");
            string name=self.SourceType.AssemblyQualifiedName;
            if(string.IsNullOrEmpty(name))throw new Exception(string.Format("Unable to get AssemblyQualifiedName for {0}",self.GetType()));
            var packet=new SerializerNetworkWrite();
            var writer=Serializer.__f_m_bw(packet);
            writer.Write(a_event);
            writer.Write(name);
            return packet;
        }
        [Restores(S,"Send")]
        public static void SendTo<T>(NetworkStatusMessage<T> self,int a_specificActorId,SerializerNetworkWrite a_writer) where T:Enum {
            if(a_specificActorId==-1){self.Send(a_writer);return;}
            Serializer.__f_m_bw(a_writer).Flush();
            NM.SendMessage(a_specificActorId,self.MessageType,Serializer.__f_m_ms(a_writer).ToArray(),false,false,-1);
        }
        [Restores(S,"Send")]
        public static void SendAll<T>(NetworkStatusMessage<T> self,SerializerNetworkWrite a_writer) where T:Enum {
            Serializer.__f_m_bw(a_writer).Flush();
            NM.SendMessage(self.MessageType,Serializer.__f_m_ms(a_writer).ToArray(),false);
        }

        // The original listener constructor is an actual no-op; its maps are allocated lazily here.
        // TryInsert(...,InsertionBehavior.None) preserves an existing list; duplicate listeners are allowed.
        [Restores(L,"ListenGenericOnClient")]
        public static void Listen(NL self,NM.MessageType a_type,NL.IGenericClientListener a_listener) {
            ref var listeners=ref NL.__f_m_genericClientListeners(self);
            if(listeners==null)listeners=new Dictionary<NM.MessageType,List<NL.IGenericClientListener>>();
            if(!listeners.ContainsKey(a_type))listeners.Add(a_type,new List<NL.IGenericClientListener>());
            listeners[a_type].Add(a_listener);
        }
        [Restores(L,"StopGenericListenOnClient")]
        public static void Stop(NL self,NM.MessageType a_type,NL.IGenericClientListener a_listener) {
            var listeners=NL.__f_m_genericClientListeners(self);
            if(listeners!=null&&listeners.TryGetValue(a_type,out var list))list.Remove(a_listener);
        }
        [Restores(L,"EVENT_MessageReceivedOnClient")]
        public static void ClientReceived(NL self,IConnection a_connection,NM.MessageInfo a_info) {
            var typed=NL.__f_m_listeners(self);
            if(typed!=null&&typed.TryGetValue(a_info.Type,out var listener))listener.OnMessageReceived(a_connection,a_info.Bytes);
            var generic=NL.__f_m_genericClientListeners(self);
            if(generic!=null&&generic.TryGetValue(a_info.Type,out var list))
                foreach(var receiver in list)receiver.OnNetworkMessageReceived(a_info);
        }
        [Restores("NetworkMessage","get_Listener")]
        public static NL Listener()=>NM.__f_s_listener();
        [Restores("NetworkMessage",".cctor")]
        public static void NetworkMessageStaticInit() {
            NM.__f_s_clock()=Stopwatch.StartNew();
            NM.__f_s_listener()=new NL();
            // Preserve all native static initializers, including Unity profiler markers.
            // A plain .NET host cannot supply Unity's profiler native calls; this is not silently bypassed.
            NM.__f_s_requeueTimedOut()=new ProfilerMarker("NetworkMessage.RequeueTimedOut");
            NM.__f_s_onPacketAcked()=new ProfilerMarker("NetworkMessage.OnPacketAcked");
            NM.__f_s_cullMessages()=new ProfilerMarker("NetworkMessage.CullMessages");
        }
    }
}
