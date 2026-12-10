using System.Collections.Generic;
using Core.Common;
using Core.Serialization;
using Core.Stock;
using StockHistoryData=Core.Stock.GameData_StockItemHistory;
namespace GGT.Recovery.States {
    // Evidence: IsilDump/DWC.Core/Core/Stock/GameData_StockItemHistory.txt.
    // Native guards null StockItem then Unity lifetime of Item; it does not record stale/destroyed SOs.
    // SerializeChild writes base GameData UID first (version14), then SO history hashset (version49).
    // SO hashset uses the original serializer's null-presence/version/network rules.
    public static class RestoredStockHistoryCodex {
        const string HistoryType="Core.Stock.GameData_StockItemHistory";
        [Restores(HistoryType,".ctor")]
        public static void Construct(StockHistoryData self)=>StockHistoryData.__f_m_seenItems(self)=new HashSet<ScriptableObjectWithGUID>();
        [Restores(HistoryType,"MarkAsSeen")]
        public static void Mark(StockHistoryData self,StockItem a_stockItem) {
            if(a_stockItem!=null&&a_stockItem.Item.Produce)StockHistoryData.__f_m_seenItems(self).Add(a_stockItem.Item.Produce);
        }
        [Restores(HistoryType,"HasSeen")]
        public static bool Seen(StockHistoryData self,StockItem a_stockItem)=>
            a_stockItem!=null&&a_stockItem.Item.Produce&&StockHistoryData.__f_m_seenItems(self).Contains(a_stockItem.Item.Produce);
        [Restores(HistoryType,"SerializeChild")]
        public static void Serialize(StockHistoryData self,Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer);
            a_serializer.AddHashSetSO(49,ref StockHistoryData.__f_m_seenItems(self),new HashSet<ScriptableObjectWithGUID>());
        }
        [Restores("Core.Serialization.SerializationExtensions","AddHashSetSO")]
        public static void SOHashSet<T>(Serializer a_serializer,int a_addedVersion,ref HashSet<T> a_list,HashSet<T> a_defaultValue) where T:ScriptableObjectWithGUID {
            // Native uses cached delegates. Equivalent typed delegates call original restored ReadSO/WriteSO;
            // no readonly cache-field mutation or substitute default values.
            a_serializer.AddHashSet(a_addedVersion,ref a_list,a_defaultValue,
                (serializer,version)=>SerializationExtensions.ReadSO<T>(serializer,version,null),
                (item,version,serializer)=>SerializationExtensions.WriteSO(serializer,version,item));
        }
    }
}
