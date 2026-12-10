using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Commands;
using Core.Data;
using Core.GFX;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Chat;
using Core.NPC.Traits;
using Core.Player;
using Core.RuntimeData;
using Core.Serialization;
using Core.Stats;
using Core.Tools.Extensions;
using Core.UI.Multiplayer.Chat;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Three of the per-game runtime-data objects that RuntimeDataManager.OnGameStart creates:
    //  - StatModuleRuntimeData: per-actor cache of stat weights (schedule slots + NPC archetype) and normalised stat values.
    //  - RuntimeTraitData: per-actor cache of "has trait of type T" and the matching trait lists.
    //  - ChatHistory: multiplayer chat log (entries pooled in a static queue) + the chat-typing status callback.
    // Plus UIV_ChatHistory, the HUD view that lists the chat log.
    public static class RestoredRuntimeStats {
        const string SMRD = "Core.RuntimeData.StatModuleRuntimeData";
        const string SMRD_DATA = "Core.RuntimeData.StatModuleRuntimeData/Data";
        const string RTD = "Core.NPC.Traits.RuntimeTraitData";
        const string RTD_DATA = "Core.NPC.Traits.RuntimeTraitData/Data";

        // ================================================================ StatModuleRuntimeData

        // The base constructor (PooledActorData<Data>: m_data + OnActorDestroying listener) has already run.
        [Restores(SMRD, ".ctor")]
        public static void Stat_Ctor(StatModuleRuntimeData self) => StatModuleRuntimeData.Instance = self;

        [Restores(SMRD, "DisposeInternal")]
        public static void Stat_DisposeInternal(StatModuleRuntimeData self) => StatModuleRuntimeData.Instance = null;

        [Restores(SMRD, "GetStatWeight")]
        public static float Stat_GetStatWeight(StatModuleRuntimeData self, int a_actorId, StatType a_type) =>
            self.GetOrCreate(a_actorId, out bool _).GetStatWeight(a_type);

        [Restores(SMRD, "SetWeightsDirty")]
        public static void Stat_SetWeightsDirty(StatModuleRuntimeData self, int a_actorId) {
            if (RuntimeDataManager.PooledActorData<StatModuleRuntimeData.Data>.__f_m_data(self).TryGetValue(a_actorId, out StatModuleRuntimeData.Data data))
                data.SetDirty(); // inlined natively: data.StatWeights.Clear()
        }

        [Restores(SMRD, "GetNormalizedStat")]
        public static float Stat_GetNormalizedStat(StatModuleRuntimeData self, int a_actorId, StatType a_statStat) =>
            self.GetOrCreate(a_actorId, out bool _).GetNormalizedStat(a_statStat);

        [Restores(SMRD, "ClearNormalizedStats")]
        public static void Stat_ClearNormalizedStats(StatModuleRuntimeData self, int a_actorId) =>
            self.GetOrCreate(a_actorId, out bool _).NormalizedStats.Clear();

        // ---------------------------------------------------------------- StatModuleRuntimeData.Data

        [Restores(SMRD_DATA, ".cctor")]
        public static void StatData_Cctor() => StatModuleRuntimeData.Data.__f_s_statList() = new List<(float, bool)>();

        [Restores(SMRD_DATA, ".ctor")]
        public static void StatData_Ctor(StatModuleRuntimeData.Data self) {
            self.StatWeights = new Dictionary<StatType, float>();
            self.NormalizedStats = new Dictionary<StatType, float>();
        }

        // Cached floor(weight * value) clamped to [0, cap], as a fraction of the cap.
        [Restores(SMRD_DATA, "GetNormalizedStat")]
        public static float StatData_GetNormalizedStat(StatModuleRuntimeData.Data self, StatType a_type) {
            if (!self.NormalizedStats.TryGetValue(a_type, out float _)) {
                StatModule.Component stats = StatModule.Component.Components.Get(self.ActorId);
                int value = stats.GetStatValue(a_type, false);
                int cap = stats.GetCap(a_type, false);
                int weighted = Mathf.FloorToInt(stats.GetStatWeight(a_type) * value);
                self.NormalizedStats[a_type] = (float)Mathf.Clamp(weighted, 0, cap) / cap;
            }
            return self.NormalizedStats[a_type];
        }

        // Cached weight of a stat for this actor: one candidate per previously active schedule slot, one for the NPC
        // archetype, combined by ProcessStatWeight (1 when there is no candidate at all).
        [Restores(SMRD_DATA, "GetStatWeight")]
        public static float StatData_GetStatWeight(StatModuleRuntimeData.Data self, StatType a_type) {
            if (self.StatWeights.TryGetValue(a_type, out float cached)) return cached;
            List<(float, bool)> statList = StatModuleRuntimeData.Data.__f_s_statList();
            statList.Clear();
            if (ActorSchedule.Component.Components.TryGet(self.ActorId, out ActorSchedule.Component schedule)) {
                List<ActorSchedule.SlotRef> slots = ActorSchedule.Component.__f_m_prevActiveSlots(ref schedule); // PrevActiveSlots, inlined
                if (slots != null) {
                    foreach (ActorSchedule.SlotRef slotRef in slots) {
                        bool has = StatHelpers.GetStatWeight(slotRef.Slot.StatWeights, a_type, self.ActorId, out float slotWeight);
                        StatModuleRuntimeData.Data.__f_s_statList().Add((slotWeight, has));
                    }
                }
            }
            if (NPCArchetypeSO.TryGetArchetype(self.ActorId, out NPCArchetypeSO archetype)) {
                bool has = StatHelpers.GetStatWeight(archetype.StatWeights, a_type, self.ActorId, out float archetypeWeight);
                StatModuleRuntimeData.Data.__f_s_statList().Add((archetypeWeight, has));
            }
            float weight = 1f;
            if (StatModuleRuntimeData.Data.__f_s_statList().Count != 0)
                weight = StatModuleRuntimeData.Data.ProcessStatWeight(StatModuleRuntimeData.Data.__f_s_statList(), weight);
            self.StatWeights[a_type] = weight;
            return weight;
        }

        // Sum of the flagged entries; the second loop (first flagged entry) is in the native code although it cannot
        // find anything the first loop did not.
        [Restores(SMRD_DATA, "ProcessStatWeight")]
        public static float StatData_ProcessStatWeight(List<(float, bool)> a_list, float a_default) {
            float sum = 0f;
            bool any = false;
            foreach ((float, bool) entry in a_list) {
                if (!entry.Item2) continue;
                sum += entry.Item1;
                any = true;
            }
            if (any) return sum;
            foreach ((float, bool) entry in a_list) {
                if (entry.Item2) return entry.Item1;
            }
            return a_default;
        }

        [Restores(SMRD_DATA, "SetDirty")]
        public static void StatData_SetDirty(StatModuleRuntimeData.Data self) => self.StatWeights.Clear();

        // Only the weights are dropped when the entry goes back to the pool (NormalizedStats is kept, as in native).
        [Restores(SMRD_DATA, "OnRelease")]
        public static void StatData_OnRelease(StatModuleRuntimeData.Data self) => self.StatWeights.Clear();

        // ---------------------------------------------------------------- StatModule.Component (the two entry points)

        // Leaves outside the assigned area: the only callers of the weight cache above. Native has no null test on
        // StatModuleRuntimeData.Instance, so both need the data object to be registered in RuntimeDataManager.OnGameStart.
        [Restores("Core.Actors.Modules.StatModule/Component", "GetStatWeight")]
        public static float StatComponent_GetStatWeight(ref StatModule.Component self, StatType a_statType) =>
            StatModuleRuntimeData.Instance.GetStatWeight(self.ActorId, a_statType);

        [Restores("Core.Actors.Modules.StatModule/Component", "SetWeightsDirty")]
        public static void StatComponent_SetWeightsDirty(int a_executorTargetActor) =>
            StatModuleRuntimeData.Instance.SetWeightsDirty(a_executorTargetActor);

        // ================================================================ RuntimeTraitData

        [Restores(RTD, ".ctor")]
        public static void Trait_Ctor(RuntimeTraitData self) => RuntimeTraitData.Instance = self;

        [Restores(RTD, "DisposeInternal")]
        public static void Trait_DisposeInternal(RuntimeTraitData self) => RuntimeTraitData.Instance = null;

        // ---------------------------------------------------------------- RuntimeTraitData.Data

        [Restores(RTD_DATA, ".ctor")]
        public static void TraitData_Ctor(RuntimeTraitData.Data self) {
            RuntimeTraitData.Data.__f_m_hasTraits(self) = new Dictionary<Type, bool>();
            RuntimeTraitData.Data.__f_m_traitCache(self) = new Dictionary<Type, List<Trait>>();
        }

        [Restores(RTD_DATA, "OnRelease")]
        public static void TraitData_OnRelease(RuntimeTraitData.Data self) {
            RuntimeTraitData.Data.__f_m_traitCache(self).Clear();
            RuntimeTraitData.Data.__f_m_hasTraits(self).Clear();
        }

        [Restores(RTD_DATA, "HasTrait")]
        public static bool TraitData_HasTrait<T>(RuntimeTraitData.Data self) where T : Trait {
            if (RuntimeTraitData.Data.__f_m_hasTraits(self).TryGetValue(typeof(T), out bool has)) return has;
            return self.CacheTraits<T>();
        }

        [Restores(RTD_DATA, "HasTrait")]
        public static bool TraitData_HasTrait<T>(RuntimeTraitData.Data self, out List<Trait> a_trait) where T : Trait {
            Type type = typeof(T);
            a_trait = null;
            if (!RuntimeTraitData.Data.__f_m_hasTraits(self).TryGetValue(type, out bool has)) has = self.CacheTraits<T>();
            if (!has) return false;
            if (!RuntimeTraitData.Data.__f_m_traitCache(self).TryGetValue(type, out List<Trait> traits)) return false;
            a_trait = traits;
            return true;
        }

        [Restores(RTD_DATA, "CacheTraits")]
        public static bool TraitData_CacheTraits<T>(RuntimeTraitData.Data self) where T : Trait {
            Type type = typeof(T);
            using (ThreadSafeListPool<T>.Get(out List<T> found)) {
                if (!Trait.HasTrait<T>(self.ActorId, ref found)) {
                    RuntimeTraitData.Data.__f_m_hasTraits(self)[type] = false;
                    return false;
                }
                RuntimeTraitData.Data.__f_m_hasTraits(self)[type] = true;
                RuntimeTraitData.Data.__f_m_traitCache(self)[type] = new List<Trait>();
                RuntimeTraitData.Data.__f_m_traitCache(self)[type].AddRange(found);
                return true;
            }
        }
    }

    public static class RestoredRuntimeStatsChat {
        const string CH = "Core.Networking.Chat.ChatHistory";
        const string ENTRY = "Core.Networking.Chat.ChatHistory/Entry";
        const string VIEW = "Core.UI.Multiplayer.Chat.UIV_ChatHistory";

        // ================================================================ ChatHistory

        [Restores(CH, ".cctor")]
        public static void Chat_Cctor() {
            ChatHistory.__f_s_entryPool() = new Queue<ChatHistory.Entry>();
            ChatHistory.__f_m_lastChatInformTime() = new Dictionary<int, float>();
            ChatHistory.OnChatStatus = new NetworkCallback<int, ChatHistory.EChatStatus>(NetworkMessage.MessageType.CHAT_STATUS,
                NetworkSerializers.Int, new NetworkValue_Enum<ChatHistory.EChatStatus>(), true);
        }

        [Restores(CH, ".ctor")]
        public static void Chat_Ctor(ChatHistory self) {
            ChatHistory.__f_m_entries(self) = new List<ChatHistory.Entry>();
            ChatHistory.__f_m_chatConsumers(self) = new List<ChatHistory.IChatConsumer>();
            ChatHistory.__f_m_style(self) = GlobalVariableManager.Get<GlobalVars_FX>().ChatNotifStyle;
            ChatHistory.__f_m_listener(self) = new BroadcastCommandListener<ChatHistory.ChatMessage, string>(NetworkMessage.MessageType.CHAT,
                new Action<int, string>(self.ProcessChatMessage),
                new BroadcastCommandListener<ChatHistory.ChatMessage, string>.ReadDelegate(ChatHistory.ReadString),
                new BroadcastCommandListener<ChatHistory.ChatMessage, string>.WriteDelegate(ChatHistory.WriteString));
        }

        [Restores(CH, "get_Listener")]
        public static BroadcastCommandListener<ChatHistory.ChatMessage, string> Chat_get_Listener(ChatHistory self) =>
            ChatHistory.__f_m_listener(self);

        [Restores(CH, "Dispose")]
        public static void Chat_Dispose(ChatHistory self) {
            self.Clear();
            ChatHistory.__f_m_listener(self).Dispose();
            ChatHistory.__f_m_listener(self) = null;
        }

        // Chat exists only while more than one player is in the game.
        [Restores(CH, "CanChat")]
        public static bool Chat_CanChat() => SingletonManager<PlayerManager>.Instance.m_players.Count > 1; // Players, inlined

        [Restores(CH, "ReadString")]
        public static string Chat_ReadString(ref SerializerNetworkRead a_reader) => Serializer.__f_m_br(a_reader).ReadString();

        [Restores(CH, "WriteString")]
        public static void Chat_WriteString(string a_string, ref SerializerNetworkWrite a_writer) {
            if (a_string.Length > ChatHistory.MESSAGE_LENGTH) a_string = a_string.Substring(0, ChatHistory.MESSAGE_LENGTH);
            Serializer.__f_m_bw(a_writer).WriteString(a_string);
        }

        [Restores(CH, "ProcessPreChatMessage")]
        public static void Chat_ProcessPreChatMessage(ChatHistory self, int a_sourcePlayerId) { }

        // A chat line arrived (local or remote): log it, offer it to the open chat views and, when none of them showed
        // it and it is somebody else's line, raise a chat notification instead.
        [Restores(CH, "ProcessChatMessage")]
        public static void Chat_ProcessChatMessage(ChatHistory self, int a_sourcePlayerId, string a_message) {
            if (!ChatHistory.CanChat()) return;
            ChatHistory.Entry entry = self.GetEntry();
            entry.FromMessage(a_sourcePlayerId, a_message);
            ChatHistory.__f_m_entries(self).Add(entry);
            if (self.TryDispatchMessage(entry)) return;
            if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(entry.Player)) return;
            NotificationData.Add(new ChatNotification(ChatHistory.__f_m_style(self), entry));
        }

        [Restores(CH, "TryDispatchMessage")]
        public static bool Chat_TryDispatchMessage(ChatHistory self, ChatHistory.Entry a_entry) {
            bool seen = false;
            bool wasSeen = false;
            foreach (ChatHistory.IChatConsumer consumer in ChatHistory.__f_m_chatConsumers(self)) {
                if (consumer == null) continue;
                consumer.OnChatMessage(self, a_entry, out wasSeen);
                if (wasSeen) seen = true;
            }
            return seen;
        }

        [Restores(CH, "AddListener")]
        public static void Chat_AddListener(ChatHistory self, ChatHistory.IChatConsumer a_consumer) =>
            ChatHistory.__f_m_chatConsumers(self).Add(a_consumer);

        [Restores(CH, "RemoveListener")]
        public static void Chat_RemoveListener(ChatHistory self, ChatHistory.IChatConsumer a_consumer) =>
            ChatHistory.__f_m_chatConsumers(self).Remove(a_consumer);

        [Restores(CH, "GetEntry")]
        public static ChatHistory.Entry Chat_GetEntry(ChatHistory self) =>
            ChatHistory.__f_s_entryPool().Count > 0 ? ChatHistory.__f_s_entryPool().Dequeue() : new ChatHistory.Entry();

        [Restores(CH, "ReturnEntry")]
        public static void Chat_ReturnEntry(ChatHistory self, ChatHistory.Entry a_entry) {
            ChatHistory.__f_m_entries(self).Remove(a_entry);
            ChatHistory.__f_s_entryPool().Enqueue(a_entry);
        }

        [Restores(CH, "Clear")]
        public static void Chat_Clear(ChatHistory self) {
            foreach (ChatHistory.Entry entry in ChatHistory.__f_m_entries(self)) ChatHistory.__f_s_entryPool().Enqueue(entry);
            ChatHistory.__f_m_entries(self).Clear();
        }

        // "Is typing" broadcast, at most once per 5 seconds (CHAT_TYPING_LIMITER) per player.
        [Restores(CH, "InformChatTyping")]
        public static void Chat_InformChatTyping(int a_playerId) {
            float now = Time.realtimeSinceStartup;
            float last = ChatHistory.__f_m_lastChatInformTime().GetValueOrDefault(a_playerId, 0f);
            if (5f > now - last) return;
            ChatHistory.__f_m_lastChatInformTime()[a_playerId] = now;
            ChatHistory.OnChatStatus?.Invoke(a_playerId, ChatHistory.EChatStatus.Typing);
        }

        [Restores(CH, "InformChatStopped")]
        public static void Chat_InformChatStopped(int a_playerId) =>
            ChatHistory.OnChatStatus?.Invoke(a_playerId, ChatHistory.EChatStatus.Stopped);

        // ---------------------------------------------------------------- ChatHistory.Entry / ChatMessage

        // Both native constructors are empty (base constructor only).
        [Restores(ENTRY, ".ctor")]
        public static void Entry_Ctor(ChatHistory.Entry self) { }

        [Restores("Core.Networking.Chat.ChatHistory/ChatMessage", ".ctor")]
        public static void ChatMessage_Ctor(ChatHistory.ChatMessage self) { }

        [Restores(ENTRY, "PlayerDisplayName")]
        public static string Entry_PlayerDisplayName(ChatHistory.Entry self, int a_viewingPlayerId) =>
            SingletonManager<PlayerManager>.Instance.GetPlayerName(self.Player, a_viewingPlayerId);

        [Restores(ENTRY, "PrintMessage")]
        public static string Entry_PrintMessage(ChatHistory.Entry self, int a_viewingPlayerId) =>
            SingletonManager<PlayerManager>.Instance.GetPlayerName(self.Player, a_viewingPlayerId) + ": " + self.Message;

        [Restores(ENTRY, "FromMessage")]
        public static void Entry_FromMessage(ChatHistory.Entry self, int a_playerId, string a_message) {
            self.Message = a_message;
            self.Player = a_playerId;
        }

        // ================================================================ UIV_ChatHistory

        // Native: UIVisualBase..ctor() only.
        [Restores(VIEW, ".ctor")]
        public static void View_Ctor(UIV_ChatHistory self) { }

        [Restores(VIEW, "OnActivateInternal")]
        public static void View_OnActivateInternal(UIV_ChatHistory self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out ChatHistory history)) return;
            self.m_table.SetData(history.Entries);
            self.m_table.m_scrollRect.verticalNormalizedPosition = 0f; // ScrollRect getter, inlined
        }

        [Restores(VIEW, "RegisterEventsInternal")]
        public static void View_RegisterEventsInternal(UIV_ChatHistory self) {
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData(out ChatHistory history)) history.AddListener(self);
        }

        [Restores(VIEW, "DeregisterEventsInternal")]
        public static void View_DeregisterEventsInternal(UIV_ChatHistory self) {
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData(out ChatHistory history)) history.RemoveListener(self);
        }

        // New line while the view is open: append it and, if the list was scrolled to the bottom, keep it there.
        [Restores(VIEW, "OnChatMessage")]
        public static void View_OnChatMessage(UIV_ChatHistory self, ChatHistory a_history, ChatHistory.Entry a_entry, out bool a_wasSeen) {
            float scroll = self.m_table.m_scrollRect.verticalNormalizedPosition;
            self.m_table.AddEntry(a_entry); // inlined natively: CacheHeight + DisplayEntry + SetCurrentHeight
            if (scroll <= 0.02f) self.m_table.m_scrollRect.verticalNormalizedPosition = 0f;
            a_wasSeen = true;
        }
    }
}
