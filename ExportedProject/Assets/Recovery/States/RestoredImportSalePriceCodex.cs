using Core.GameData;
using Core.GameData.Data;
using Core.ImportExport.UI;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredImportSalePriceCodex
    {
        [Restores("Core.ImportExport.UI.UIVisual_ImportItem", "RefreshCost")]
        public static void RefreshPrice(UIVisual_ImportItem self)
        {
            self.m_priceString = GameDataManager.Instance.m_importExport.GetPriceString(
                self.Data, out self.m_price, out bool sale, false);
            self.m_canAfford = GameData_Coins.CanAfford(self.m_price);
            var style = self.m_canAfford ? self.m_positiveBGColour : self.m_negativeBGColour;
            var background = style.GetOrElse(Color.white);
            var foreground = ColourUtils.Darken(background, 0.5f);
            self.m_costBG.color = background;
            self.m_defaultCostContainer.SetActive(!sale);
            self.m_saleCostContainer.SetActive(sale);
            if (sale)
            {
                self.m_saleCostLabel.color = foreground;
                self.m_saleCostLabel.text = self.m_priceString;
                self.m_saleOriginalCostLabel.text = GameDataManager.Instance.m_importExport.GetPriceString(
                    self.Data, out _, out _, true);
            }
            else
            {
                self.m_defaultCostLabel.text = self.m_priceString;
                self.m_defaultCostLabel.color = foreground;
            }
            self.m_saleImage.enabled = sale;
        }

        [Restores("Core.ImportExport.UI.UIVisual_ImportCategoryItem", "SetSale")]
        public static void SetSale(UIVisual_ImportCategoryItem self, bool onSale) => self.m_saleImage.enabled = onSale;

        [Restores("Core.ImportExport.UI.UIVisual_ImportCategoryItem", "OnSetInternal")]
        public static void BoundCategory(UIVisual_ImportCategoryItem self) => self.Data.Populate(self);
    }
}
