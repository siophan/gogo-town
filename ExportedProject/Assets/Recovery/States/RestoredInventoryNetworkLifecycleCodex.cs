using Core.Common;
using Core.GameData.Data;
using Core.Networking;

namespace GGT.Recovery.States {
    // Native GameData_Inventory`1.txt InitNetworking/DisposeNetworking; shared generic RGCTX
    // resolves delegate slots to NetworkRead_OnAdded/OnInfinite/OnCreated in that order.
    // This restores lifecycle registration only: those readers and Add/SetInfinite/AddEntry remain separate work.
    public static class RestoredInventoryNetworkLifecycleCodex {
        const string T="Core.GameData.Data.GameData_Inventory`1";
        [Restores(T,"InitNetworking")]
        public static void Init<TItem>(GameData_Inventory<TItem> self) where TItem:ScriptableObjectWithGUID {
            var messages=new NetworkStatusMessage<GameData_Inventory<TItem>.ENetworkEvent>((NetworkMessage.MessageType)44,self.GetType());
            GameData_Inventory<TItem>.__f_m_networkMessages(self)=messages;
            messages.Register(GameData_Inventory<TItem>.ENetworkEvent.OnAdded,self.NetworkRead_OnAdded);
            messages.Register(GameData_Inventory<TItem>.ENetworkEvent.OnInfinite,self.NetworkRead_OnInfinite);
            messages.Register(GameData_Inventory<TItem>.ENetworkEvent.OnCreated,self.NetworkRead_OnCreated);
            messages.Subscribe();
        }
        [Restores(T,"DisposeNetworking")]
        public static void Dispose<TItem>(GameData_Inventory<TItem> self) where TItem:ScriptableObjectWithGUID {
            var messages=GameData_Inventory<TItem>.__f_m_networkMessages(self);
            if(messages==null)return;
            messages.Unsubscribe();
            GameData_Inventory<TItem>.__f_m_networkMessages(self)=null;
        }
    }
}
