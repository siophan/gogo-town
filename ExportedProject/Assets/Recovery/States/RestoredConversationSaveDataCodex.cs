using System.Collections.Generic;
using Core.Actors;
using Core.GameData.Data;
using Core.Serialization;
using Conversation = Core.GameData.Data.GameData_ConversationHistory.Conversation;

namespace GGT.Recovery.States
{
    public static class RestoredConversationSaveDataCodex
    {
        const string History = "Core.GameData.Data.GameData_ConversationHistory";
        const string Row = History + "/Conversation";

        [Restores(Row, ".ctor")]
        public static void Create(ref Conversation self, DialogueSO dialogue, int actorId)
        {
            self.Dialog = dialogue;
            self.ActorId = actorId;
            ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor);
            self.Actor = actor.ActorType;
        }

        [Restores(Row, "Matches")]
        public static bool Matches(ref Conversation self, DialogueSO dialogue, ActorType actor)
        {
            return (!dialogue || self.Dialog == dialogue) && self.Actor == actor;
        }

        [Restores(History, "HasSeen")]
        public static bool HasSeen(GameData_ConversationHistory self, DialogueSO dialogue)
        {
            foreach (var conversation in self.Conversations)
                if (conversation.Dialog == dialogue) return true;
            return false;
        }

        [Restores(History, "HasSeen")]
        public static bool HasSeen(GameData_ConversationHistory self, DialogueSO dialogue, ActorType actor)
        {
            foreach (var conversation in self.Conversations)
                if (conversation.Matches(dialogue,actor)) return true;
            return false;
        }

        [Restores(History, "MarkConversationAsSeen")]
        public static void Mark(GameData_ConversationHistory self, DialogueSO dialogue, int actorId)
        {
            if (self.HasSeen(dialogue,actorId)) return;
            var conversation = new Conversation(dialogue,actorId);
            self.Conversations.Add(conversation);
            self.OnConversationSeen?.Invoke(conversation);
        }

        [Restores(Row, "Serialize")]
        public static void Serialize(ref Conversation self, Serializer serializer) => serializer.SerializeStruct(ref self);

        [Restores(Row, "SerializeChild")]
        public static void SerializeChild(ref Conversation self, Serializer serializer)
        {
            serializer.AddSO(14, ref self.Dialog, null);
            serializer.AddSO(14, ref self.Actor, null);
            serializer.AddInt(14, ref self.ActorId, 0);
        }

        [Restores(History, "SerializeChild")]
        public static void SerializeHistory(GameData_ConversationHistory self, Serializer serializer)
        {
            self.UID.AddSerialize(serializer,14);
            serializer.AddChildList(34, ref GameData_ConversationHistory.__f_m_seenConversations(self), new List<Conversation>());
            serializer.AddListSO(34, ref GameData_ConversationHistory.__f_m_cinematicDialogueHistory(self), new List<DialogueSO>());
        }
    }
}
