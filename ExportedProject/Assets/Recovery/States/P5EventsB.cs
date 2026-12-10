using System;
using System.Collections.Generic;
using System.IO;
using Core.Calendar;
using Core.Calendar.Attributes;
using Core.Commands;
using Core.Common;
using Core.Emotes;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;
using Core.Networking;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Core.GameEvents.Collections.* (network serialisers, logic events), Core.Commands (manager, base, history),
    // Core.Calendar leftovers.
    public static class P5EventsB
    {
        const string C = "Core.GameEvents.Collections.";

        // ---------------------------------------------------------------- GameEventCollection_Actor

        [Restores(C + "GameEventCollection_Actor", "get_NetworkEvent")]
        public static GameEventManager.ENetworkEvent Actor_get_NetworkEvent(GameEventCollection_Actor self)
        {
            return GameEventManager.ENetworkEvent.Actor;
        }

        [Restores(C + "GameEventCollection_Actor", "Deserialize")]
        public static GameEvent_Actor Actor_Deserialize(GameEventCollection_Actor self, SerializerNetworkRead a_read)
        {
            GameEvent_Actor result = default;
            result.SourceActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            return result;
        }

        [Restores(C + "GameEventCollection_Actor", "Serialize")]
        public static void Actor_Serialize(GameEventCollection_Actor self, SerializerNetworkWrite a_serializer, GameEvent_Actor a_event)
        {
            BinaryWriter writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.SourceActor != null ? a_event.SourceActor.Id : -1);
        }

        // ---------------------------------------------------------------- GameEventCollection_ActorAction

        [Restores(C + "GameEventCollection_ActorAction", "Deserialize")]
        public static GameEvent_ActorAction ActorAction_Deserialize(GameEventCollection_ActorAction self, SerializerNetworkRead a_read)
        {
            GameEvent_ActorAction result = default;
            result.SourceActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            result.TargetActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            result.LocationActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            result.Quantity = Serializer.__f_m_br(a_read).ReadInt32();
            return result;
        }

        [Restores(C + "GameEventCollection_ActorAction", "Serialize")]
        public static void ActorAction_Serialize(GameEventCollection_ActorAction self, SerializerNetworkWrite a_serializer, GameEvent_ActorAction a_event)
        {
            BinaryWriter writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.SourceActor != null ? a_event.SourceActor.Id : -1);
            writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.TargetActor != null ? a_event.TargetActor.Id : -1);
            writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.LocationActor != null ? a_event.LocationActor.Id : -1);
            Serializer.__f_m_bw(a_serializer).Write(a_event.Quantity);
        }

        // ---------------------------------------------------------------- GameEventCollection_SOAction

        [Restores(C + "GameEventCollection_SOAction", "Deserialize")]
        public static GameEvent_SOAction SOAction_Deserialize(GameEventCollection_SOAction self, SerializerNetworkRead a_read)
        {
            GameEvent_SOAction result = default;
            result.AgentActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            result.OwnerActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            result.Target = Serializer.__f_m_br(a_read).ReadSO<ScriptableObjectWithGUID>();
            return result;
        }

        [Restores(C + "GameEventCollection_SOAction", "Serialize")]
        public static void SOAction_Serialize(GameEventCollection_SOAction self, SerializerNetworkWrite a_serializer, GameEvent_SOAction a_event)
        {
            BinaryWriter writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.AgentActor != null ? a_event.AgentActor.Id : -1);
            writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.OwnerActor != null ? a_event.OwnerActor.Id : -1);
            Serializer.__f_m_bw(a_serializer).WriteSO<ScriptableObjectWithGUID>(a_event.Target);
        }

        // ---------------------------------------------------------------- GameEventCollection_Tally

        [Restores(C + "GameEventCollection_Tally", "Deserialize")]
        public static GameEvent_Tally Tally_Deserialize(GameEventCollection_Tally self, SerializerNetworkRead a_read)
        {
            GameEvent_Tally result = default;
            result.AgentActor = IGameEventActor.Resolve(Serializer.__f_m_br(a_read).ReadInt32());
            BinaryReader reader = Serializer.__f_m_br(a_read);
            // inlined BinaryExtensions.ReadUID
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            result.Source = UID.Create(a, b);
            result.Quantity = Serializer.__f_m_br(a_read).ReadInt32();
            return result;
        }

        [Restores(C + "GameEventCollection_Tally", "Serialize")]
        public static void Tally_Serialize(GameEventCollection_Tally self, SerializerNetworkWrite a_serializer, GameEvent_Tally a_event)
        {
            BinaryWriter writer = Serializer.__f_m_bw(a_serializer);
            writer.Write(a_event.AgentActor != null ? a_event.AgentActor.Id : -1);
            Serializer.__f_m_bw(a_serializer).WriteUID(a_event.Source);
            Serializer.__f_m_bw(a_serializer).Write(a_event.Quantity);
        }

        // ---------------------------------------------------------------- GameEventCollection_Trigger

        [Restores(C + "GameEventCollection_Trigger", "Deserialize")]
        public static GameEvent_Trigger Trigger_Deserialize(GameEventCollection_Trigger self, SerializerNetworkRead a_read)
        {
            return default;
        }

        [Restores(C + "GameEventCollection_Trigger", "Serialize")]
        public static void Trigger_Serialize(GameEventCollection_Trigger self, SerializerNetworkWrite a_serializer, GameEvent_Trigger a_event)
        {
        }

        // ---------------------------------------------------------------- GameEventCollection_UID

        [Restores(C + "GameEventCollection_UID", "Deserialize")]
        public static GameEvent_UID UID_Deserialize(GameEventCollection_UID self, SerializerNetworkRead a_read)
        {
            GameEvent_UID result = default;
            BinaryReader reader = Serializer.__f_m_br(a_read);
            // inlined BinaryExtensions.ReadUID
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            result.Id = UID.Create(a, b);
            result.actorId = Serializer.__f_m_br(a_read).ReadInt32();
            return result;
        }

        [Restores(C + "GameEventCollection_UID", "Serialize")]
        public static void UID_Serialize(GameEventCollection_UID self, SerializerNetworkWrite a_serializer, GameEvent_UID a_event)
        {
            Serializer.__f_m_bw(a_serializer).WriteUID(a_event.Id);
            Serializer.__f_m_bw(a_serializer).Write(a_event.actorId);
        }

        // ---------------------------------------------------------------- GameEvent_Actor (+Logic)

        [Restores(C + "GameEvent_Actor", "GetLogicEvent")]
        public static ILogicEvent Actor_GetLogicEvent(ref GameEvent_Actor self)
        {
            return new GameEvent_Actor.Logic { Actor = new VariableActor.Ref() };
        }

        [Restores(C + "GameEvent_Actor/Logic", "IsValid")]
        public static bool ActorLogic_IsValid(ref GameEvent_Actor.Logic self, IGameEvent a_data, Blackboard.Instance a_blackboard)
        {
            if (a_data == null)
                throw new NullReferenceException();
            if (!(a_data is GameEvent_Actor data))
            {
                Core.Debugging.Log.Error((object)string.Format("Invalid data format.  Got {0}, expected {1}", a_data.GetType(), typeof(GameEvent_Actor)), null);
                return true;
            }
            return ILogicEvent.CheckValue(self.Actor, data.SourceActor, a_blackboard);
        }

        [Restores(C + "GameEvent_Actor/Logic", "Create")]
        public static IGameEvent ActorLogic_Create<T>(ref GameEvent_Actor.Logic self, T a_owner) where T : ILogicOwner
        {
            GameEvent_Actor result = default;
            result.SourceActor = IGameEventActor.Resolve(self.Actor.GetValue(a_owner));
            return result;
        }

        // ---------------------------------------------------------------- GameEvent_SOAction (+Logic)

        [Restores(C + "GameEvent_SOAction", "GetLogicEvent")]
        public static ILogicEvent SOAction_GetLogicEvent(ref GameEvent_SOAction self)
        {
            return new GameEvent_SOAction.Logic
            {
                AgentActor = new VariableActor.Ref(),
                OwnerActor = new VariableActor.Ref(),
                Target = null
            };
        }

        [Restores(C + "GameEvent_SOAction/Logic", "IsValid")]
        public static bool SOActionLogic_IsValid(ref GameEvent_SOAction.Logic self, IGameEvent a_data, Blackboard.Instance a_blackboard)
        {
            if (a_data == null)
                throw new NullReferenceException();
            if (!(a_data is GameEvent_SOAction data))
            {
                Core.Debugging.Log.Error((object)string.Format("Invalid data format.  Got {0}, expected {1}", a_data.GetType(), typeof(GameEvent_SOAction)), null);
                return true;
            }
            // native evaluates both comparisons before looking at Target
            bool agent = ILogicEvent.CheckValue(self.AgentActor, data.AgentActor, a_blackboard);
            bool owner = ILogicEvent.CheckValue(self.OwnerActor, data.OwnerActor, a_blackboard);
            if (self.Target == null)
                return agent & owner;
            return (agent & owner) & (self.Target == data.Target);
        }

        [Restores(C + "GameEvent_SOAction/Logic", "Create")]
        public static IGameEvent SOActionLogic_Create<T>(ref GameEvent_SOAction.Logic self, T a_owner) where T : ILogicOwner
        {
            GameEvent_SOAction result = default;
            result.AgentActor = IGameEventActor.Resolve(self.AgentActor.GetValue(a_owner));
            result.OwnerActor = IGameEventActor.Resolve(self.OwnerActor.GetValue(a_owner));
            result.Target = self.Target;
            return result;
        }

        // ---------------------------------------------------------------- GameEvent_Tally.Logic

        [Restores(C + "GameEvent_Tally/Logic", "IsValid")]
        public static bool TallyLogic_IsValid(ref GameEvent_Tally.Logic self, IGameEvent a_data, Blackboard.Instance a_blackboard)
        {
            if (a_data == null)
                throw new NullReferenceException();
            if (!(a_data is GameEvent_Tally data))
            {
                Core.Debugging.Log.Error((object)string.Format("Invalid data format.  Got {0}, expected {1}", a_data.GetType(), typeof(GameEvent_Tally)), null);
                return true;
            }
            return ILogicEvent.CheckValue(self.AgentActor, data.AgentActor, a_blackboard);
        }

        [Restores(C + "GameEvent_Tally/Logic", "Create")]
        public static IGameEvent TallyLogic_Create<T>(ref GameEvent_Tally.Logic self, T a_owner) where T : ILogicOwner
        {
            GameEvent_Tally result = default;
            result.AgentActor = IGameEventActor.Resolve(self.AgentActor.GetValue(a_owner));
            result.Quantity = self.Quantity;
            return result;
        }

        // ---------------------------------------------------------------- GameEvent_UID.Logic

        [Restores(C + "GameEvent_UID/Logic", "Create")]
        public static IGameEvent UIDLogic_Create<T>(ref GameEvent_UID.Logic self, T a_owner) where T : ILogicOwner
        {
            int actorId = self.SourceActor.GetValue(a_owner);
            GameEvent_UID result = default;
            result.Id = self.Id;
            result.actorId = actorId;
            return result;
        }

        // ---------------------------------------------------------------- Core.Commands.CommandManager

        [Restores("Core.Commands.CommandManager", "OnGameExitInternal")]
        public static void CommandManager_OnGameExitInternal(CommandManager self)
        {
            if (self.EmoteListener != null)
            {
                self.EmoteListener.Dispose();
                self.EmoteListener = null;
            }
        }

        [Restores("Core.Commands.CommandManager", "OnGameStart")]
        public static void CommandManager_OnGameStart(CommandManager self, bool a_isNewGame)
        {
            self.__base_OnGameStart(a_isNewGame);
            self.EmoteListener = new BroadcastCommandListener<CommandManager.EmoteMessage, IPlayerEmote>(
                NetworkMessage.MessageType.PLAYER_EMOTE,
                new Action<int, IPlayerEmote>(self.EVENT_OnEmote),
                new BroadcastCommandListener<CommandManager.EmoteMessage, IPlayerEmote>.ReadDelegate(self.ReadEmote),
                new BroadcastCommandListener<CommandManager.EmoteMessage, IPlayerEmote>.WriteDelegate(self.WriteEmote));
        }

        [Restores("Core.Commands.CommandManager", "WriteEmote")]
        public static void CommandManager_WriteEmote(CommandManager self, IPlayerEmote a_data, ref SerializerNetworkWrite a_writer)
        {
            if (a_data is ScriptableObjectWithGUID so)
                Serializer.__f_m_bw(a_writer).WriteSO<ScriptableObjectWithGUID>(so);
        }

        [Restores("Core.Commands.CommandManager", "ReadEmote")]
        public static IPlayerEmote CommandManager_ReadEmote(CommandManager self, ref SerializerNetworkRead a_reader)
        {
            return Serializer.__f_m_br(a_reader).ReadSO<ScriptableObjectWithGUID>() as IPlayerEmote;
        }

        [Restores("Core.Commands.CommandManager", "EVENT_OnEmote")]
        public static void CommandManager_EVENT_OnEmote(CommandManager self, int a_sourcePlayerId, IPlayerEmote a_emote)
        {
            a_emote.Trigger(a_sourcePlayerId);
        }

        // ---------------------------------------------------------------- Core.Commands.CommandBase

        [Restores("Core.Commands.CommandBase", "get_OnePerTick")]
        public static bool CommandBase_get_OnePerTick(CommandBase self)
        {
            return false;
        }

        [Restores("Core.Commands.CommandBase", "Serialize")]
        public static byte[] CommandBase_Serialize(CommandBase self)
        {
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            int playerId = self.PlayerId;
            BinaryWriter bw = Serializer.__f_m_bw(writer);
            if (playerId >= -1 && playerId < 254)
            {
                bw.Write((byte)(playerId + 1));
            }
            else
            {
                bw.Write((byte)255);
                bw.Write(playerId);
            }
            self.SerializeInternal(ref writer);
            Serializer.__f_m_bw(writer).Flush();
            return Serializer.__f_m_ms(writer).ToArray();
        }

        [Restores("Core.Commands.CommandBase", "DeserializeMessage")]
        public static void CommandBase_DeserializeMessage(CommandBase self, byte[] a_bytes)
        {
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            BinaryReader br = Serializer.__f_m_br(reader);
            int playerId = br.ReadByte() - 1;
            if (playerId == 254)
                playerId = br.ReadInt32();
            self.PlayerId = playerId;
            self.DeserializeMessageInternal(ref reader);
        }

        [Restores("Core.Commands.CommandBase", "ExecuteServerCommand")]
        public static void CommandBase_ExecuteServerCommand<T>(IConnection a_connection, T a_data) where T : CommandBase
        {
            a_data.Execute();
        }

        [Restores("Core.Commands.CommandBase", "LogCommand")]
        public static void CommandBase_LogCommand(int a_sourcePlayerId, NetworkMessage.MessageType a_msg)
        {
            if (NetworkState.IsHostMachine)
                return;
            CommandBase.__f_s_commandHistory().TryAdd(a_sourcePlayerId, new CommandHistory());
            CommandHistory history = CommandBase.__f_s_commandHistory()[a_sourcePlayerId];
            int packetId = ClientNetworking.Instance.m_clientPacketId;
            CommandHistory.__f_m_history(history)[a_msg] = packetId; // inlined CommandHistory.LogCommand
        }

        [Restores("Core.Commands.CommandBase", "IsOnCooldown")]
        public static bool CommandBase_IsOnCooldown(int a_sourcePlayerId, NetworkMessage.MessageType a_msg, int a_packetDiff)
        {
            if (NetworkState.IsHostMachine)
                return false;
            if (!CommandBase.__f_s_commandHistory().TryGetValue(a_sourcePlayerId, out CommandHistory history))
                return false;
            // inlined CommandHistory.IsOnCooldown
            if (CommandHistory.__f_m_history(history).TryGetValue(a_msg, out int _))
                return false;
            return ClientNetworking.Instance.m_clientPacketId - a_packetDiff <= 0;
        }

        // ---------------------------------------------------------------- Core.Commands.CommandHistory

        [Restores("Core.Commands.CommandHistory", "LogCommand")]
        public static void CommandHistory_LogCommand(CommandHistory self, NetworkMessage.MessageType a_msg, int a_packetId)
        {
            CommandHistory.__f_m_history(self)[a_msg] = a_packetId;
        }

        [Restores("Core.Commands.CommandHistory", "IsOnCooldown")]
        public static bool CommandHistory_IsOnCooldown(CommandHistory self, NetworkMessage.MessageType a_msg, int a_packetDiff)
        {
            // native: a recorded message type is never on cooldown; an unrecorded one compares the client packet id
            if (CommandHistory.__f_m_history(self).TryGetValue(a_msg, out int _))
                return false;
            return ClientNetworking.Instance.m_clientPacketId - a_packetDiff <= 0;
        }

        // ---------------------------------------------------------------- Core.Calendar

        [Restores("Core.Calendar.CalendarManager", "DisposeInternal")]
        public static void CalendarManager_DisposeInternal(CalendarManager self)
        {
            self.__base_DisposeInternal();
            if (self.m_pauseTimeOfDay != null)
            {
                // approx: inlined CallbackBase`1.RemoveListener (m_listeners != null → m_listeners.Remove)
                self.m_pauseTimeOfDay.OnChanged.RemoveListener(new Action<bool>(self.OnTimeOfDayPauseChange));
            }
        }

        [Restores("Core.Calendar.Attributes.CalendarMinutesAttribute", ".ctor")]
        public static void CalendarMinutesAttribute_ctor(CalendarMinutesAttribute self, bool showDays)
        {
            CalendarMinutesAttribute.__f_m_showDays(self) = showDays;
        }
    }
}
