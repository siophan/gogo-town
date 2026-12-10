using Core.UI.Menus.StockItems;
using GGT.Recovery.UI;

namespace GGT.Recovery.States
{
    public static class RestoredStockMenuFocusCodex
    {
        const string Menu = "Core.UI.Menus.StockItems.UIMenu_StockItems";

        [Restores(Menu, "OnFocusSetInternal")]
        public static void Focus(UIMenu_StockItems self)
        {
            var table = self.m_table;
            table.EnableSelection(true);
            var item = self.m_sourceRef.DefaultItem;
            if (item != null)
                table.TrySelectData(item, true);
            else if (table.Data.Count > 0)
                table.SelectItemAtIndex(0, true);
            self.m_stockItemDisplay.Set(table.SelectedData);
            if (table.TryGetSelectedVisual(out var selected))
            {
                selected.m_toggleContainer.SetActive(true);
                selected.TryMarkAsSeen();
            }
        }

        [Restores(Menu, "OnFocusClearedInternal")]
        public static void Blur(UIMenu_StockItems self)
        {
            RestoredUIMenuController.OnFocusClearedInternal(self);
            self.m_table.EnableSelection(false);
        }
    }
}
