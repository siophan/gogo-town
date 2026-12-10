using Core.Calendar;
using Core.Common.Data;
using Core.GameData;
using Core.ImportExport.UI;
using Core.Localization;
using Core.Sandbox;

namespace GGT.Recovery.States
{
    public static class RestoredImportStockLabelsCodex
    {
        const string Card = "Core.ImportExport.UI.UIVisual_ImportItem";

        [Restores(Card, "RefreshPrompt")]
        public static void Prompt(UIVisual_ImportItem self)
        {
            if (!self.m_canAfford)
            {
                self.m_purchasePrompt.Deactivate();
                return;
            }
            self.m_canPurchasePrompt.ClearParameters();
            self.m_canPurchasePrompt.AddParameter("VALUE", self.m_priceString);
            self.m_purchasePrompt.SetAction(self.m_canPurchasePrompt);
            self.m_purchasePrompt.Activate();
        }

        [Restores(Card, "RefreshQuantity")]
        public static void Quantity(UIVisual_ImportItem self)
        {
            if (self.m_labelString.IsEmpty)
                self.m_labelString = new LocalizedString("UI/ImportApp/ImportItemTitle");
            int quantity = DataSourceValue<int>.GetOrElse(self.Data.Quantity, 1);
            self.m_labelString.SetParameter("QUANTITY", quantity.ToString());
            self.m_labelString.SetParameter("NAME", self.Data.Contents.DisplayName.GetTranslation());
            self.m_label.Set(self.m_labelString);
        }

        [Restores(Card, "RefreshRemaining")]
        public static void Remaining(UIVisual_ImportItem self)
        {
            if (SandboxModeHelper.IsSandboxMode || !self.Data.HasLimitedQuantityBeforeRestock)
            {
                self.m_remainingLabel.gameObject.SetActive(false);
                self.m_outOfStockContainer.SetActive(false);
                self.m_isOutOfStock = false;
                return;
            }
            self.m_remainingLabel.gameObject.SetActive(true);
            if (self.m_remainingString.IsEmpty)
                self.m_remainingString = new LocalizedString("UI/ImportApp/ImportItemRemaining");
            int limit = DataSourceValue<int>.GetOrElse(self.Data.QuantityBeforeRestock, 1);
            int remaining = limit - GameDataManager.Instance.m_importExport.GetPurchaseHistoryCount(self.Data.ID);
            self.m_remainingString.SetParameter("QUANTITY", remaining.ToString());
            self.m_remainingLabel.Set(self.m_remainingString);
            self.m_outOfStockContainer.SetActive(remaining <= 0);
            if (remaining <= 0)
                self.RefreshOutOfStock();
            self.m_isOutOfStock = remaining <= 0;
        }

        [Restores("Core.ImportExport.UI.UIVisual_ImportRestockTimer", "DoLateUpdateInternal")]
        public static void Restock(UIVisual_ImportRestockTimer self, float deltaTime)
        {
            int refreshHour = GameDataManager.Instance.m_importExport.NextRefreshHour;
            var calendar = CalendarManager.Instance;
            int remaining = refreshHour * calendar.m_data.MinutesPerHour - calendar.m_data.TimeInMinutes(calendar.m_time);
            if (self.m_lastTime == remaining)
                return;
            UIVisual_ImportRestockTimer.s_restockTimer = self.m_string;
            self.m_lastTime = remaining;
            UIVisual_ImportRestockTimer.s_restockTimer.SetParameter("TIME", LocalizationUtils.FormatMinutes(remaining));
            self.m_label.Set(UIVisual_ImportRestockTimer.s_restockTimer);
        }
    }
}
