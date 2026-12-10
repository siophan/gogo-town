using Core.Localization;
using Core.Stock;
using Core.UI.Menus.StockItems;
using Core.UI.Style.Components;

namespace GGT.Recovery.States
{
    public static class RestoredStockConfirmPriceCodex
    {
        [Restores("Core.UI.Menus.StockItems.UIV_StockItemDisplay", "RefreshCostButton")]
        public static void RefreshCost(UIV_StockItemDisplay self, StockItem item)
        {
            bool hasPermission = self.m_permissionsBlocker.HasPermission;
            int cost = self.m_sourceRef.GetCost(item);
            if (!hasPermission)
            {
                UIStyle_Button.Apply(self.m_cantAffordColour, self.m_confirmButton);
                self.m_contextPrompt.Deactivate();
            }

            if (!item.Currency || cost == 0)
            {
                self.m_confirmButton.SetLabel(self.m_freeLabel);
                self.m_confirmIcon.Clear();
                UIStyle_Button.Apply(self.m_defaultButtonColour, self.m_confirmButton);
                self.m_contextPrompt.Activate();
                return;
            }

            self.m_confirmButton.SetLabel(LocalizationUtils.FormatNumber(cost));
            self.m_confirmIcon.Load(item.Currency.m_icon);
            if (!self.m_sourceRef.CanAfford(self.m_walletBindId, item))
            {
                UIStyle_Button.Apply(self.m_cantAffordColour, self.m_confirmButton);
                self.m_contextPrompt.Deactivate();
                return;
            }

            UIStyle_ButtonColour.Apply(item.Currency.Colour, self.m_confirmButton.Button, 0.1f);
            self.m_contextPrompt.Activate();
        }
    }
}
