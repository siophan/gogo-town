using System.Collections.Generic;
using Core.GameData;
using Core.GameData.Data;
using Core.Tools.Extensions;
using Core.Utils;
using H=Core.GameData.Data.GameData_ConversationHistory;
using V=Core.GameData.Data.GameData_GameVars;

namespace GGT.Recovery.States {
    // Evidence: IsilDump/DWC.Core/Core/GameData/Data/GameData_{ConversationHistory,GameVars}.txt.
    // History ctor independently verified at 0x180BA8B10; three containers at +0x18/+0x20/+0x28.
    // GameVars.GetStartingData 0x180BAA300 boxes default StartingData; InitStartingDataInternal
    // 0x180BAA340 updates only matching boxed type, regardless of isNewGame.
    // Native History.OnNewGame and GameVars.ctor are genuinely empty and are not rebound/count-padded.
    // Conversation marking/query paths that resolve ActorManager and collection serialization remain separate.
    public static class RestoredGameDataEntriesCodex {
        const string History="Core.GameData.Data.GameData_ConversationHistory";
        const string Vars="Core.GameData.Data.GameData_GameVars";
        [Restores(History,".ctor")]
        public static void Construct(H self) {
            H.__f_m_seenConversations(self)=new List<H.Conversation>();
            H.__f_m_cinematicDialogueHistory(self)=new List<DialogueSO>();
            self.OnConversationSeen=new Callback<H.Conversation>();
        }
        [Restores(History,"get_Conversations")]
        public static List<H.Conversation> Conversations(H self)=>H.__f_m_seenConversations(self);
        [Restores(History,"MarkCinematicDialogueAsSeen")]
        public static void MarkCinematic(H self,DialogueSO a_dialog)=>H.__f_m_cinematicDialogueHistory(self).AddUnique(a_dialog);
        [Restores(History,"IsCinematicDialogueSeen")]
        public static bool HasCinematic(H self,DialogueSO a_dialog)=>H.__f_m_cinematicDialogueHistory(self).Contains(a_dialog);
        [Restores(Vars,"get_InfiniteBattery")]
        public static bool InfiniteBattery(V self)=>V.__f_m_infiniteBattery(self);
        [Restores(Vars,"GetStartingData")]
        public static GameData.IStartingData StartingData()=>default(V.StartingData);
        [Restores(Vars,"InitStartingDataInternal")]
        public static void InitStarting(V self,bool a_isNewGame,GameData.IStartingData a_data) {
            if(a_data is V.StartingData data)V.__f_m_infiniteBattery(self)=data.InfiniteBattery;
        }
    }
}
