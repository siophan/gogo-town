using Core.GameData;
using Core.Managers;
using Core.Stock;
using Core.Utils;
namespace GGT.Recovery.States {
    // Stock identity, displayed raw price and seen history only. Sandbox pricing,
    // purchasing, spawning and trader/NPC execution remain separate native paths.
    public static class RestoredStockQueriesCodex {
        const string S="Core.Stock.StockItem";
        [Restores(S,"get_ID")]
        public static UID ID(StockItem self)=>StockItem.__f_m_uid(self);
        [Restores(S,"set_ID")]
        public static void ID(StockItem self,UID value)=>StockItem.__f_m_uid(self)=value;
        [Restores(S,"get_RawCost")]
        public static int RawCost(StockItem self)=>StockItem.__f_Cost(self);
        [Restores(S,"ToString")]
        public static string Text(StockItem self)=>self.Name+": "+(self.Item.Produce?self.Item.Produce.name:"null");
        [Restores(S,"CostAboveCurrencyCap")]
        public static bool AboveCap(StockItem self)=>self.Currency&&self.Currency.TryGetCap(out int cap)&&StockItem.__f_Cost(self)>cap;
        [Restores(S,"IsSeen")]
        public static bool Seen(StockItem self)=>!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_StockItemHistory history)||history.HasSeen(self);
        [Restores(S,"MarkAsSeen")]
        public static void MarkSeen(StockItem self) {
            if(SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_StockItemHistory history))history.MarkAsSeen(self);
        }
    }
}
