using Core.Localization;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoItemStatWidgetCodex
    {
        private const string Type = "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_ItemStatWidget";

        [Restores(Type, "AddBinds")]
        public static void Add(UIV_ItemStatWidget self)
        {
            self.BindTarget.Demand.OnValueChanged.AddListener(self.EVENT_OnValueChanged);
            self.BindTarget.Stock.OnValueChanged.AddListener(self.EVENT_OnValueChanged);
            self.BindTarget.Sources.OnValueChanged.AddListener(self.EVENT_OnValueChanged);
        }

        [Restores(Type, "RemoveBinds")]
        public static void Remove(UIV_ItemStatWidget self)
        {
            self.BindTarget.Demand.OnValueChanged.RemoveListener(self.EVENT_OnValueChanged);
            self.BindTarget.Stock.OnValueChanged.RemoveListener(self.EVENT_OnValueChanged);
            self.BindTarget.Sources.OnValueChanged.RemoveListener(self.EVENT_OnValueChanged);
        }

        [Restores(Type, "EVENT_OnValueChanged")]
        public static void Changed(UIV_ItemStatWidget self, int value)
        {
            self.BindsChanged();
        }

        [Restores(Type, "BindsChanged")]
        public static void UpdateDisplay(UIV_ItemStatWidget self)
        {
            int demand = self.BindTarget.Demand.Value;
            int stock = self.BindTarget.Stock.Value;
            float fraction = Mathf.Clamp01((float)stock / demand);
            if (demand == 0 && stock == 0)
                self.m_statusImage.sprite = self.m_nothingSprite;
            else if (demand == 0)
                self.m_statusImage.sprite = self.m_noNeedSprite;
            else if (fraction >= 1f)
                self.m_statusImage.sprite = self.m_goodSprite;
            else if (fraction <= 0f)
                self.m_statusImage.sprite = self.m_badSprite;
            else
                self.m_statusImage.sprite = self.m_fallbackSprite;

            var demandText = new LocalizedString("UI/ItemStats/Demand");
            var stockText = new LocalizedString("UI/ItemStats/Stock");
            var sourcesText = new LocalizedString("UI/ItemStats/Sources");
            demandText.SetParameter("VALUE", demand);
            stockText.SetParameter("VALUE", stock);
            sourcesText.SetParameter("VALUE", self.BindTarget.Sources.Value);
            self.m_label.text = string.Concat(demandText.GetTranslation(), "\n",
                stockText.GetTranslation(), "\n", sourcesText.GetTranslation());
        }

        [Restores(Type, "Refresh")]
        public static void Refresh(UIV_ItemStatWidget self)
        {
            if (self.BindTarget != null)
                self.BindsChanged();
        }
    }
}
