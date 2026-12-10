using System;
using System.Collections.Generic;
using System.IO;
using Core.Assets;
using Core.Common;
using Core.Events;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Core.GameEvents.GameEventManager (lifecycle, generic trigger, networking), Core.Events.GlobalEvents networking,
    // GameEventCollection`1.Trigger(SerializerNetworkRead).
    public static class P5EventsA
    {
        const string M = "Core.GameEvents.GameEventManager";
        const string G = "Core.Events.GlobalEvents";

        // ---------------------------------------------------------------- GameEventManager lifecycle

        [Restores(M, "PostInitInternal")]
        public static void GEM_PostInitInternal(GameEventManager self)
        {
            self.GenericCollections = AssetManager.Instance.GetAssetsOfType<GameEventCollection_Generic>();
            GlobalEvents.InitNetworking(); // approx: inlined GlobalEvents.InitNetworking (same three statements)
        }

        [Restores(M, "OnGameExitInternal")]
        public static void GEM_OnGameExitInternal(GameEventManager self)
        {
            self.m_data.Clear();
            self.GenericCollections.Clear();
            self.DisposeNetworking(); // approx: inlined GameEventManager.DisposeNetworking
        }

        [Restores(M, "OnGameStart")]
        public static void GEM_OnGameStart(GameEventManager self, bool a_isNewGame)
        {
            self.__base_OnGameStart(a_isNewGame);
            self.InitNetworking();
        }

        [Restores(M, "DisposeInternal")]
        public static void GEM_DisposeInternal(GameEventManager self)
        {
            self.__base_DisposeInternal();
            GlobalEvents.DisposeNetworking();
        }

        // ---------------------------------------------------------------- generic events

        [Restores(M, "Trigger")]
        public static void GEM_Trigger(GameEventManager self, EGenericEventTypes a_genericEvent, int a_actorId, int a_ownerId)
        {
            if (self.m_genericEventGroups.TryGetValue(a_genericEvent, out GameEventManager.GenericEventGroup group))
            {
                group.OnChanged(a_genericEvent, a_actorId, a_ownerId);
                self.NetworkWrite_Generic(a_genericEvent, a_actorId, a_ownerId);
            }
        }

        // ---------------------------------------------------------------- networking

        [Restores(M, "InitNetworking")]
        public static void GEM_InitNetworking(GameEventManager self)
        {
            self.m_networkMessages = new NetworkStatusMessage<GameEventManager.ENetworkEvent>(NetworkMessage.MessageType.GAME_EVENT, self.GetType());
            // approx: inlined NetworkStatusMessage`1.Register (m_read.Add(event, callback)), seven times
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.Actor, new Action<SerializerNetworkRead>(self.NetworkRead_Actor));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.ActorAction, new Action<SerializerNetworkRead>(self.NetworkRead_ActorAction));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.SOAction, new Action<SerializerNetworkRead>(self.NetworkRead_SOAction));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.Tally, new Action<SerializerNetworkRead>(self.NetworkRead_Tally));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.Trigger, new Action<SerializerNetworkRead>(self.NetworkRead_Trigger));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.UID, new Action<SerializerNetworkRead>(self.NetworkRead_UID));
            self.m_networkMessages.Register(GameEventManager.ENetworkEvent.Generic, new Action<SerializerNetworkRead>(self.NetworkRead_Generic));
            self.m_networkMessages.Subscribe();
        }

        [Restores(M, "DisposeNetworking")]
        public static void GEM_DisposeNetworking(GameEventManager self)
        {
            if (self.m_networkMessages != null)
            {
                self.m_networkMessages.Unsubscribe();
                self.m_networkMessages = null;
            }
        }

        [Restores(M, "NetworkWrite_Generic")]
        public static void GEM_NetworkWrite_Generic(GameEventManager self, EGenericEventTypes a_event, int a_actorId, int a_ownerId)
        {
            if (!self.TryGetGenericEvent(a_event, out GameEventCollection_Generic.Data data))
                return;
            if (data == null)
                throw new NullReferenceException();
            // native reads NetworkState.CurrentState here and drops the value
            if (!NetworkStatusMessage.CanSend(self.m_networkMessages)) // approx: inlined NetworkStatusMessage.CanSend (null check + get_CanSend)
                return;
            if (PlayerManager.Instance.IsLocalPlayer(a_actorId))
                return;
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)GameEventManager.ENetworkEvent.Generic);
            Serializer.__f_m_bw(writer).WriteEnum(a_event);
            Serializer.__f_m_bw(writer).Write(a_actorId);
            Serializer.__f_m_bw(writer).Write(a_ownerId);
            self.m_networkMessages.Send(a_actorId, writer);
        }

        [Restores(M, "NetworkRead_Generic")]
        public static void GEM_NetworkRead_Generic(GameEventManager self, SerializerNetworkRead a_read)
        {
            EGenericEventTypes evt = Serializer.__f_m_br(a_read).ReadEnum<EGenericEventTypes>();
            int actorId = Serializer.__f_m_br(a_read).ReadInt32();
            int ownerId = Serializer.__f_m_br(a_read).ReadInt32();
            self.Trigger(evt, actorId, ownerId);
        }

        [Restores(M, "NetworkWrite")]
        public static void GEM_NetworkWrite<T>(GameEventManager self, GameEventCollection<T> a_collection, UID a_id, T a_event) where T : IGameEvent
        {
            if (!a_collection.TryGetValue(a_id, out GameEventCollection.Data data))
                return;
            // inlined GameEventCollection.Data.get_SendToClients
            if (GameEventCollection.Data.__f_m_eventType(data) == GameEventCollection.Data.EEventType.LocalOnly)
                return;
            if (NetworkState.CurrentState != NetworkState.ENetworkState.Host)
                return;
            // native reads NetworkState.CurrentState once more here and drops the value
            if (!NetworkStatusMessage.CanSend(self.m_networkMessages)) // approx: inlined NetworkStatusMessage.CanSend (null check + get_CanSend)
                return;
            int target = -1;
            // inlined GameEventCollection.Data.get_HasTargetPlayer
            if (GameEventCollection.Data.__f_m_eventType(data) == GameEventCollection.Data.EEventType.HostToTargetPlayer)
            {
                target = a_event.GetNetworkTarget();
                if (PlayerManager.Instance.IsLocalPlayer(target))
                    return;
            }
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)a_collection.NetworkEvent);
            Serializer.__f_m_bw(writer).WriteUID(a_id);
            a_collection.Serialize(writer, a_event);
            if (target == -1)
                self.m_networkMessages.Send(writer);
            else
                self.m_networkMessages.Send(target, writer);
        }

        [Restores(M, "NetworkTrigger")]
        public static void GEM_NetworkTrigger<TCollection, TEvent>(GameEventManager self, SerializerNetworkRead a_read)
            where TCollection : GameEventCollection<TEvent> where TEvent : IGameEvent
        {
            if (self.TryGetCollection<TCollection>(out TCollection collection))
                collection.Trigger(a_read);
        }

        // The six readers below are NetworkTrigger<TCollection, TEvent> inlined by the native compiler.
        [Restores(M, "NetworkRead_Actor")]
        public static void GEM_NetworkRead_Actor(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_Actor>(out GameEventCollection_Actor collection))
                collection.Trigger(a_read);
        }

        [Restores(M, "NetworkRead_ActorAction")]
        public static void GEM_NetworkRead_ActorAction(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_ActorAction>(out GameEventCollection_ActorAction collection))
                collection.Trigger(a_read);
        }

        [Restores(M, "NetworkRead_SOAction")]
        public static void GEM_NetworkRead_SOAction(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_SOAction>(out GameEventCollection_SOAction collection))
                collection.Trigger(a_read);
        }

        [Restores(M, "NetworkRead_Tally")]
        public static void GEM_NetworkRead_Tally(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_Tally>(out GameEventCollection_Tally collection))
                collection.Trigger(a_read);
        }

        [Restores(M, "NetworkRead_Trigger")]
        public static void GEM_NetworkRead_Trigger(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_Trigger>(out GameEventCollection_Trigger collection))
                collection.Trigger(a_read);
        }

        [Restores(M, "NetworkRead_UID")]
        public static void GEM_NetworkRead_UID(GameEventManager self, SerializerNetworkRead a_read)
        {
            if (self.TryGetCollection<GameEventCollection_UID>(out GameEventCollection_UID collection))
                collection.Trigger(a_read);
        }

        // ---------------------------------------------------------------- GameEventCollection`1

        [Restores("Core.GameEvents.GameEventCollection`1", "Trigger")]
        public static void Collection_TriggerRead<TEventType>(GameEventCollection<TEventType> self, SerializerNetworkRead a_read) where TEventType : IGameEvent
        {
            GameEventCollection<TEventType>.Collection collection = self.Get();
            BinaryReader reader = Serializer.__f_m_br(a_read);
            // inlined BinaryExtensions.ReadUID
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            UID id = UID.Create(a, b);
            TEventType data = self.Deserialize(a_read);
            collection.Trigger(id, data);
        }

        // ---------------------------------------------------------------- GlobalEvents networking

        [Restores(G, "InitNetworking")]
        public static void GE_InitNetworking()
        {
            GlobalEvents.__f_m_networkInitialized() = true;
            NetworkState.OnNetworkStateChanged.AddListener(new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(GlobalEvents.EVENT_OnNetworkStateChange));
            GlobalEvents.EVENT_OnNetworkStateChange(NetworkState.CurrentState, NetworkState.CurrentState);
        }

        [Restores(G, "EVENT_OnNetworkStateChange")]
        public static void GE_EVENT_OnNetworkStateChange(NetworkState.ENetworkState a_old, NetworkState.ENetworkState a_new)
        {
            foreach (NetworkCallbackBase callback in GlobalEvents.__f_m_networkCallbacks())
            {
                if (NetworkCallbackBase.__f_m_currentState(callback) == a_new)
                    continue;
                callback.EndState(NetworkCallbackBase.__f_m_currentState(callback));
                NetworkCallbackBase.__f_m_currentState(callback) = a_new;
                callback.BeginState(a_new);
            }
        }

        [Restores(G, "DisposeNetworking")]
        public static void GE_DisposeNetworking()
        {
            foreach (NetworkCallbackBase callback in GlobalEvents.__f_m_networkCallbacks())
            {
                if (NetworkCallbackBase.__f_m_currentState(callback) == NetworkState.ENetworkState.None)
                    continue;
                callback.EndState(NetworkCallbackBase.__f_m_currentState(callback));
                NetworkCallbackBase.__f_m_currentState(callback) = NetworkState.ENetworkState.None;
            }
            // approx: inlined CallbackBase`1.RemoveListener (m_listeners != null → m_listeners.Remove)
            NetworkState.OnNetworkStateChanged.RemoveListener(new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(GlobalEvents.EVENT_OnNetworkStateChange));
            GlobalEvents.__f_m_networkInitialized() = false;
        }
    }
}
