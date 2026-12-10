using Core.Stock;
using Source=Core.Stock.StockItem.SourceRef;
namespace GGT.Recovery.States {
    // SourceRef identity only. Trader/display binding resolution and transactions are separate.
    public static class RestoredStockSourceIdentityCodex {
        const string S="Core.Stock.StockItem/SourceRef";
        [Restores(S,"get_StockDisplayId")]
        public static int Display(Source self)=>Source.__f_m_stockDisplayId(self);
        [Restores(S,"get_TraderId")]
        public static int Trader(Source self)=>Source.__f_m_traderId(self);
        [Restores(S,"get_SpawnTarget")]
        public static int Target(Source self)=>Source.__f_m_stockDisplayId(self)>0?Source.__f_m_stockDisplayId(self):Source.__f_m_traderId(self);
        [Restores(S,"Clear")]
        public static void Clear(Source self) {
            Source.__f_m_stockDisplayId(self)=0;Source.__f_m_traderId(self)=0;
            Source.__f_m_traderStallId(self)=0;Source.__f_m_traderAreaId(self)=0;
        }
        [Restores(S,"IsRelatedActor")]
        public static bool Related(Source self,int id)=>id==Source.__f_m_traderId(self)||id==Source.__f_m_traderStallId(self)||id==Source.__f_m_traderAreaId(self)||id==Source.__f_m_stockDisplayId(self);
    }
}
