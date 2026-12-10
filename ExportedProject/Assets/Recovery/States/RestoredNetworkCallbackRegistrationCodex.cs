using System;
using System.Collections.Generic;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Events;
using Core.GameData.Data;
using Core.Networking;
using Core.Utils;
using CallbackBaseType=Core.Utils.NetworkCallbackBase;
using SlotDataType=Core.GameData.Data.GameData_SlotUnlocks;
namespace GGT.Recovery.States {
    // Native evidence: Core/Utils/NetworkCallbackBase.txt, NetworkCallback`2.txt, NetworkSerializer`2.txt,
    // Core/Events/GlobalEvents.txt and Core/GameData/Data/GameData_SlotUnlocks.txt.
    // Minimum registry/listener lifecycle. Begin/End perform exact in-memory event subscription changes;
    // they never create connections. Packet transport, broadcast relay, InvokeNetwork, and slot actions
    // remain separate original methods, not replaced with an offline success flag.
    public static class RestoredNetworkCallbackRegistrationCodex {
        const string BaseType="Core.Utils.NetworkCallbackBase";
        const string PairType="Core.Utils.NetworkCallback`2";
        const string Slots="Core.GameData.Data.GameData_SlotUnlocks";
        [Restores(BaseType,".ctor")]
        public static void BaseCtor(CallbackBaseType self,NetworkMessage.MessageType a_msg)=>CallbackBaseType.__f_m_msg(self)=a_msg;
        [Restores(BaseType,"TryRegister")]
        public static void TryRegister(CallbackBaseType self)=>GlobalEvents.RegisterNetworkCallback(self);
        [Restores("Core.Events.GlobalEvents","RegisterNetworkCallback")]
        public static void Register(CallbackBaseType a_callback) {
            if(GlobalEvents.__f_m_networkCallbacks().Add(a_callback)&&GlobalEvents.__f_m_networkInitialized())
                a_callback.OnNetworkStateChange(NetworkState.CurrentState);
        }
        [Restores(BaseType,"OnNetworkStateChange")]
        public static void StateChanged(CallbackBaseType self,NetworkState.ENetworkState a_state) {
            if(CallbackBaseType.__f_m_currentState(self)==a_state)return;
            self.EndState(CallbackBaseType.__f_m_currentState(self));
            CallbackBaseType.__f_m_currentState(self)=a_state;
            self.BeginState(a_state);
        }
        [Restores(BaseType,"BeginState")]
        public static void Begin(CallbackBaseType self,NetworkState.ENetworkState a_state) {
            switch((int)a_state) {
                case 0:return;
                case 1:if(self.IsBroadcastMessage)ServerManager.Instance.OnMessageReceived.AddListener(self.EVENT_OnBroadcastMsg);return;
                case 2:ClientNetworking.Instance.OnMessageReceived.AddListener(self.EVENT_OnClientMsg);return;
                default:throw new ArgumentOutOfRangeException("a_state",a_state,null);
            }
        }
        [Restores(BaseType,"EndState")]
        public static void End(CallbackBaseType self,NetworkState.ENetworkState a_state) {
            switch((int)a_state) {
                case 0:return;
                case 1:if(self.IsBroadcastMessage)ServerManager.Instance.OnMessageReceived.RemoveListener(self.EVENT_OnBroadcastMsg);return;
                case 2:ClientNetworking.Instance.OnMessageReceived.RemoveListener(self.EVENT_OnClientMsg);return;
                default:throw new ArgumentOutOfRangeException("a_state",a_state,null);
            }
        }
        [Restores("Core.Utils.NetworkSerializer`2",".ctor")]
        public static void SerializerCtor<T1,T2>(NetworkSerializer<T1,T2> self,INetworkSerializer<T1> serializer1,INetworkSerializer<T2> serializer2) {
            NetworkSerializer<T1,T2>.__f_m_serializer1(self)=serializer1;
            NetworkSerializer<T1,T2>.__f_m_serializer2(self)=serializer2;
        }
        [Restores(PairType,".ctor")]
        public static void PairCtor<T1,T2>(NetworkCallback<T1,T2> self,NetworkMessage.MessageType a_msg,INetworkSerializer<T1> a_s1,INetworkSerializer<T2> a_s2,bool a_isBroadcastMessage) {
            NetworkCallback<T1,T2>.__f_m_callback(self)=new Callback<T1,T2>();
            CallbackBaseType.__f_m_msg(self)=a_msg;
            NetworkCallback<T1,T2>.__f_m_serializer(self)=new NetworkSerializer<T1,T2>(a_s1,a_s2);
            self.IsBroadcastMessage=a_isBroadcastMessage;
        }
        [Restores(PairType,"AddListener")]
        public static void Add<T1,T2>(NetworkCallback<T1,T2> self,Action<T1,T2> a_listener) {
            self.TryRegister();NetworkCallback<T1,T2>.__f_m_callback(self).AddListener(a_listener);
        }
        [Restores(PairType,"RemoveListener")]
        public static void Remove<T1,T2>(NetworkCallback<T1,T2> self,Action<T1,T2> a_listener)=>NetworkCallback<T1,T2>.__f_m_callback(self).RemoveListener(a_listener);
        [Restores(Slots,".ctor")]
        public static void SlotCtor(SlotDataType self) {
            SlotDataType.__f_m_unlocks(self)=new List<SlotDataType.Data>();
            SlotDataType.__f_InformNetworkSlotUnlocked(self)=new NetworkCallback<PropActorType,OwnerSlotDef>((NetworkMessage.MessageType)130,new NetworkValue_SO<PropActorType>(),new NetworkValue_SO<OwnerSlotDef>(),false);
        }
        [Restores(Slots,"PostInitInternal")]
        public static void SlotPost(SlotDataType self)=>SlotDataType.__f_InformNetworkSlotUnlocked(self).AddListener(self.NETWORKEVENT_OnInformNetworkSlotUnlocked);
        [Restores(Slots,"OnGameExit")]
        public static void SlotExit(SlotDataType self) {
            self.__base_OnGameExit();
            SlotDataType.__f_InformNetworkSlotUnlocked(self).RemoveListener(self.NETWORKEVENT_OnInformNetworkSlotUnlocked);
            // Native removes the local action but does not remove the callback from GlobalEvents registry.
        }
    }
}
