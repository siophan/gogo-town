using Core.Assets;
using Core.Common;
using Core.GameData.Data;
using Core.Managers;
using Core.Networking;
using Core.Serialization;

namespace GGT.Recovery.States {
    // GameData_Inventory`1.txt and shared generic RGCTX: BinaryExtensions.ReadSO/WriteSO
    // use raw Int32 network asset indices, not UID/encoded integers. No packet disposal in native.
    public static class RestoredInventoryNetworkPayloadCodex {
        const string T="Core.GameData.Data.GameData_Inventory`1";
        [Restores(T,"NetworkRead_OnAdded")]
        public static void ReadAdded<TItem>(GameData_Inventory<TItem> self,SerializerNetworkRead packet) where TItem:ScriptableObjectWithGUID {
            var reader=packet.BinaryReader;
            int player=reader.ReadInt32();bool serialized=reader.ReadBoolean();
            int index=reader.ReadInt32();
            var item=SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<TItem>(index,null);
            int amount=reader.ReadInt32();bool silent=reader.ReadBoolean();
            self.Add(player,serialized,item,amount,silent);
        }
        [Restores(T,"NetworkRead_OnInfinite")]
        public static void ReadInfinite<TItem>(GameData_Inventory<TItem> self,SerializerNetworkRead packet) where TItem:ScriptableObjectWithGUID {
            var reader=packet.BinaryReader;int player=reader.ReadInt32();
            int index=reader.ReadInt32();
            var item=SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<TItem>(index,null);
            bool silent=reader.ReadBoolean();self.SetInfinite(player,item,silent);
        }
        [Restores(T,"NetworkRead_OnCreated")]
        public static void ReadCreated<TItem>(GameData_Inventory<TItem> self,SerializerNetworkRead packet) where TItem:ScriptableObjectWithGUID {
            var reader=packet.BinaryReader;int player=reader.ReadInt32();
            int index=reader.ReadInt32();
            var item=SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<TItem>(index,null);
            bool silent=reader.ReadBoolean();self.AddEntry(player,item,silent);
        }
        [Restores(T,"NetworkWrite_Common_SOEvent")]
        public static void WriteCommon<TItem>(GameData_Inventory<TItem> self,GameData_Inventory<TItem>.ENetworkEvent kind,int player,TItem item,bool silent) where TItem:ScriptableObjectWithGUID {
            var messages=GameData_Inventory<TItem>.__f_m_networkMessages(self);
            if(!NetworkStatusMessage.CanSend(messages))return;
            var packet=messages.PrepareSend((int)kind);var writer=packet.BinaryWriter;
            writer.Write(player);packet.WriteSO(0,item);writer.Write(silent);
            GameData_Inventory<TItem>.__f_m_networkMessages(self).Send(packet);
        }
        [Restores(T,"NetworkWrite_OnAdded")]
        public static void WriteAdded<TItem>(GameData_Inventory<TItem> self,int player,bool serialized,TItem item,int amount,bool silent) where TItem:ScriptableObjectWithGUID {
            var messages=GameData_Inventory<TItem>.__f_m_networkMessages(self);
            if(!NetworkStatusMessage.CanSend(messages))return;
            var packet=messages.PrepareSend((int)GameData_Inventory<TItem>.ENetworkEvent.OnAdded);var writer=packet.BinaryWriter;
            writer.Write(player);writer.Write(serialized);packet.WriteSO(0,item);writer.Write(amount);writer.Write(silent);
            GameData_Inventory<TItem>.__f_m_networkMessages(self).Send(packet);
        }
        [Restores(T,"NetworkWrite_OnSetInfinite")]
        public static void WriteInfinite<TItem>(GameData_Inventory<TItem> self,int player,TItem item,bool silent) where TItem:ScriptableObjectWithGUID =>
            self.NetworkWrite_Common_SOEvent(GameData_Inventory<TItem>.ENetworkEvent.OnInfinite,player,item,silent);
        [Restores(T,"NetworkWrite_OnEntryCreated")]
        public static void WriteCreated<TItem>(GameData_Inventory<TItem> self,int player,TItem item,bool silent) where TItem:ScriptableObjectWithGUID =>
            self.NetworkWrite_Common_SOEvent(GameData_Inventory<TItem>.ENetworkEvent.OnCreated,player,item,silent);
    }
}
