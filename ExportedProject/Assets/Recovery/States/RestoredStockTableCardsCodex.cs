using Core.Stock;
using Core.Localization;
using Core.Sandbox;
using Core.Trader;
using Core.UI.Menus.StockItems;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredStockTableCardsCodex
    {
        private const string Table = "Core.UI.Menus.StockItems.UIV_StockItemTable";
        private const string Card = "Core.UI.Menus.StockItems.UIV_StockListItem";
        private const string Menu = "Core.UI.Menus.StockItems.UIMenu_StockItems";

        [Restores(Table,"Bind")]
        public static void Bind(UIV_StockItemTable self, StockItem.SourceRef source) => self.m_sourceRef = source;

        [Restores(Table,"PopulateItem")]
        public static void Populate(UIV_StockItemTable self, UIV_StockListItem visual, StockItem data) => visual.Set(self.m_sourceRef, data);

        [Restores(Table,"RefreshVisual")]
        public static void RefreshCard(UIV_StockItemTable self, UIV_StockListItem visual) => visual.Refresh();

        [Restores(Menu,"IsSelectedItem")]
        public static bool IsSelected(UIMenu_StockItems self, StockItem item) => ReferenceEquals(self.m_stockItemDisplay.m_stockItem,item);

        [Restores(Card,"get_StockItemMenu")]
        public static UIMenu_StockItems ParentMenu(UIV_StockListItem self) => self.m_parent as UIMenu_StockItems;

        [Restores(Card,"SetActive")]
        public static void SetActive(GameObject[] containers, bool active)
        {
            foreach (var container in containers) container.SetActive(active);
        }

        [Restores(Card,"Set")]
        public static void Set(UIV_StockListItem self, StockItem.SourceRef source, StockItem item)
        {
            self.m_sourceRef = source;
            self.m_data = item;
            self.RegisterCurrencyEvent(item);
            self.m_image.Load(item.Item.GetIcon());
            bool known = source.GetKnownState(item,out _,out _);
            self.m_unknownContainer.SetActive(!known);
            UIV_StockListItem.SetActive(self.m_knownContainers, known);
            UIV_StockListItem.SetActive(self.m_saleContainers, TraderHelper.IsOnSaleAtArea(StockItem.SourceRef.__f_m_traderAreaId(source),item));
            self.Refresh();
        }

        [Restores(Card,"Refresh")]
        public static void Refresh(UIV_StockListItem self)
        {
            self.m_toggleContainer.SetActive(self.StockItemMenu.IsSelectedItem(self.m_data));
            self.UpdateCost();
            self.UpdateUnseen();
        }

        [Restores(Card,"UpdateUnseen")]
        public static void UpdateUnseen(UIV_StockListItem self)
        {
            bool known = self.m_sourceRef.GetKnownState(self.m_data, out bool seen, out _);
            self.m_unseenContainer.SetActive(known && !seen);
        }

        [Restores(Card,"TryMarkAsSeen")]
        public static void MarkSeen(UIV_StockListItem self)
        {
            if (self.m_sourceRef.GetKnownState(self.m_data, out bool seen, out _) && !seen)
            {
                self.m_data.MarkAsSeen();
                self.UpdateUnseen();
            }
        }

        [Restores(Card,"OnHoveredInternal")]
        public static void Hover(UIV_StockListItem self, bool hovered) => self.TryMarkAsSeen();

        [Restores(Card,"OnSelectedInternal")]
        public static void Select(UIV_StockListItem self, bool selected) => self.TryMarkAsSeen();

        [Restores(Card,"SetToggle")]
        public static void Toggle(UIV_StockListItem self, bool active)
        {
            self.m_toggleContainer.SetActive(active);
            if (active) self.TryMarkAsSeen();
        }

        [Restores(Menu,"get_WalletBind")]
        public static int WalletBind(UIMenu_StockItems self) => self.m_usePrimaryPlayersWallet ? 1 : self.OwnerActorId;

        [Restores(Card,"RegisterCurrencyEvent")]
        public static void RegisterCurrency(UIV_StockListItem self, StockItem item)
        {
            if (item == null || !item.Currency)
            {
                self.DeregisterCurrencyEvent();
                return;
            }
            if (item.Currency == self.m_registeredCurrency) return;
            self.DeregisterCurrencyEvent();
            self.m_registeredCurrency = item.Currency;
            if (self.m_registeredCurrency)
                self.m_registeredCurrency.AddOnChangedListener(self.EVENT_OnCurrencyChanged);
        }

        [Restores(Card,"DeregisterCurrencyEvent")]
        public static void DeregisterCurrency(UIV_StockListItem self)
        {
            if (self.m_registeredCurrency)
            {
                self.m_registeredCurrency.RemoveOnChangedListener(self.EVENT_OnCurrencyChanged);
                self.m_registeredCurrency = null;
            }
        }

        [Restores(Card,"EVENT_OnCoinsChanged")]
        public static void CoinsChanged(UIV_StockListItem self, int actorId) => self.OnWalletChange();

        [Restores(Card,"EVENT_OnCurrencyChanged")]
        public static void CurrencyChanged(UIV_StockListItem self, int value, int delta) => self.OnWalletChange();

        [Restores(Card,"OnWalletChange")]
        public static void WalletChanged(UIV_StockListItem self)
        {
            var item = self.m_data;
            if (SandboxModeHelper.IsSandboxMode || !item.Item.CanProduce() || !item.Currency || item.ItemCost <= 0) return;
            self.m_currencyTint.color = self.m_sourceRef.CanAfford(self.StockItemMenu.WalletBind, item) ? item.Currency.Colour : Color.red;
        }

        [Restores(Card,"UpdateCost")]
        public static void UpdateCost(UIV_StockListItem self)
        {
            var item = self.m_data;
            bool known = self.m_sourceRef.GetKnownState(item,out _,out _);
            self.m_costContainer.SetActive(known);
            if (!known) return;
            int cost = self.m_sourceRef.GetCost(item);
            bool available = !SandboxModeHelper.IsSandboxMode && item.Item.CanProduce();
            bool paid = available && item.Currency && cost != 0;
            self.m_currencyContainer.SetActive(paid);
            self.m_freeContainer.SetActive(available && !paid);
            self.m_purchasedContainer.SetActive(!available);
            if (paid)
            {
                self.m_currencyLabel.text = LocalizationUtils.FormatNumber(cost);
                self.m_currencyIcon.Load(item.Currency.m_icon);
                self.m_currencyTint.color = item.Currency.Colour;
            }
            else
            {
                var colour = available ? self.m_freeColour : self.m_purchasedColour;
                self.m_currencyTint.color = colour.GetOrElse(new Color(.35f,.69f,.29f,1f));
            }
            self.OnWalletChange();
        }

        [Restores(Card,"OnReturnToPoolInternal")]
        public static void ReturnCard(UIV_StockListItem self)
        {
            self.__base_OnReturnToPoolInternal();
            self.DeregisterCurrencyEvent();
            self.m_toggleContainer.SetActive(false);
        }
    }
}
