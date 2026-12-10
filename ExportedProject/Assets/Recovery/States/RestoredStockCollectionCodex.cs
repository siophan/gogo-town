using Core.Common.UIDValidation;
using Core.Localization;
using Core.Stock;
using Core.Utils;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    // Native StockItemCollection field/query/UID-validation entry points.
    // No stock rolling, spawning, purchase, trader execution or hidden-content policy.
    public static class RestoredStockCollectionCodex {
        const string S="Core.Stock.StockItemCollection";
        [Restores(S,"get_Inventory")]
        public static StockItem[] Inventory(StockItemCollection self)=>self.m_inventory;
        [Restores(S,"get_SourceID")]
        public static UID SourceID(StockItemCollection self)=>self.GUID;
        [Restores(S,"TryGetItem")]
        public static bool TryGet(StockItemCollection self,UID id,out StockItem item) {
            var inventory=self.m_inventory;
            for(int i=0;i<inventory.Length;i++) {
                var candidate=inventory[i];
                if(StockItem.__f_m_uid(candidate)==id){item=candidate;return true;}
            }
            item=null;return false;
        }
        [Restores(S,"GetStockItem")]
        public static StockItem Get(StockItemCollection self,UID id) {
            var inventory=self.m_inventory;
            for(int i=0;i<inventory.Length;i++) {
                var candidate=inventory[i];
                if(StockItem.__f_m_uid(candidate)==id)return candidate;
            }
            return null;
        }
        [Restores(S,"get_UIDValidatorCount")]
        public static int Validators(StockItemCollection self)=>1;
        [Restores(S,"UIDSourceCount")]
        public static int Count(StockItemCollection self,int validator)=>self.m_inventory.Length;
        [Restores(S,"GetUIDSourceAt")]
        public static IUIDSource Source(StockItemCollection self,int validator,int index)=>self.m_inventory[index];
        [Restores(S,"SetUIDSourceAt")]
        public static void SetSource(StockItemCollection self,int validator,int index,UID uid)=>StockItem.__f_m_uid(self.m_inventory[index])=uid;
        [Restores(S,"GetSpriteRef")]
        public static AssetReferenceSprite Sprite(StockItemCollection self)=>self.m_icon;
        [Restores(S,"get_DisplayName")]
        public static LocalizedString Name(StockItemCollection self)=>self.m_displayName;
    }
}
