using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Interfaces;
using Core.Localization;
using Core.Produce;
using Core.Seeds;
using Core.Stock;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    // Native presentation/visibility queries only; no produce spawning or work execution.
    public static class RestoredProducePresentationCodex {
        const string P="Core.Produce.ProduceGroup";
        [Restores(P,"IsHiddenContent")]
        public static bool Hidden(ref ProduceGroup self)=>self.Produce&&self.Produce is IProduce p&&p.IsHiddenContent;
        [Restores(P,"GetName")]
        public static LocalizedString Name(ref ProduceGroup self)=>self.Produce&&self.Produce is IDisplayItem p?p.DisplayName:LocalizedString.Empty;
        [Restores(P,"GetIcon")]
        public static AssetReferenceSprite Icon(ref ProduceGroup self) {
            if(!self.Produce)return null;
            if(self.Produce is IDisplayItem display)return display.GetSpriteRef();
            if(self.Produce is IconModule.IIconProvider icon)return icon.GetSpriteRef();
            return null;
        }
        [Restores(P,"GetCategory")]
        public static LocalizedString Category(ref ProduceGroup self) {
            if(!self.Produce)return LocalizedString.Empty;
            if(self.Produce is SeedType)return new LocalizedString("UI/Import/Seeds_Title");
            if(self.Produce is IDisplayItem display)return display.DisplayCategory;
            return LocalizedString.Empty;
        }
        [Restores("Core.Stock.StockItemCollection","GetAllStockItems")]
        public static void All(StockItemCollection self,ref List<StockItem> output) {
            var inventory=self.m_inventory;
            for(int i=0;i<inventory.Length;i++) {
                var item=inventory[i];
                if(!item.Item.IsHiddenContent())output.Add(item);
            }
        }
    }
}
