using Core.GameData.Data;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPromptHistoryCodex
    {
        [Restores("Core.GameData.Data.GameData_ConversationHistory", "HasSeen")]
        public static bool HasSeen(GameData_ConversationHistory self, DialogueSO dialogue, int actorId)
        {
            foreach (GameData_ConversationHistory.Conversation conversation in GameData_ConversationHistory.__f_m_seenConversations(self))
            {
                if (conversation.Matches(dialogue, actorId))
                {
                    return true;
                }
            }
            return false;
        }

        [Restores("Core.GameData.Data.GameData_ConversationHistory/Conversation", "Matches")]
        public static bool Matches(ref GameData_ConversationHistory.Conversation self, DialogueSO dialogue, int actorId)
        {
            if (dialogue && self.Dialog != dialogue)
            {
                return false;
            }
            return self.ActorId == actorId;
        }
    }
}
