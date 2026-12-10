using System.Collections.Generic;
using Core.Actors;
using Core.Stock;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.StockItems;
using GGT.Recovery.UI;

namespace GGT.Recovery.States
{
    public static class RestoredStockMerchantMenuCodex
    {
        const string Menu = "Core.UI.Menus.StockItems.UIMenu_StockItems";

        [Restores(Menu, ".ctor")]
        public static void Construct(UIMenu_StockItems self)
        {
            self.m_sourceRef = new StockItem.SourceRef();
            self.m_stockItemCache = new List<StockItem>();
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(Menu, "CreateInternal")]
        public static void Create(UIMenu_StockItems self)
        {
            RestoredUIMenuController.CreateInternal(self);
            self.m_stockItemDisplay.Set(null);
        }

        [Restores(Menu, "AddBinds")]
        public static void Bind(UIMenu_StockItems self)
        {
            var source = self.m_sourceRef;
            source.FromBind(self.BindTarget);
            ActorManager.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            if (StockItem.SourceRef.__f_m_stockDisplayId(source) > 0)
                ComponentManager.Instance.Events.AddEventListener<StockDisplayModule.Component>(self.BindTarget, self.EVENT_OnStockUpdated);
            var collection = source.StockCollection;
            if (collection == null) return;
            self.m_title.Set(((Core.Interfaces.IDisplayItem)collection).DisplayName);
            self.m_table.Bind(source);
            self.m_stockItemDisplay.Bind(self.WalletBind,source);
            self.m_table.Clear(false);
            self.m_stockItemCache.Clear();
            collection.GetAllStockItems(ref self.m_stockItemCache);
            self.m_table.SetData(self.m_stockItemCache);
        }

        [Restores(Menu, "RemoveBinds")]
        public static void Unbind(UIMenu_StockItems self)
        {
            ActorManager.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroyed);
            int display = StockItem.SourceRef.__f_m_stockDisplayId(self.m_sourceRef);
            if (display > 0)
                ComponentManager.Instance.Events.RemoveEventListener<StockDisplayModule.Component>(display,self.EVENT_OnStockUpdated);
        }

        [Restores(Menu, "OnActivateInternal")]
        public static void Activate(UIMenu_StockItems self, bool save)
        {
            RestoredUIMenuController.OnActivateInternal(self,save);
            ActionMapMenu.IActionMapMenu.PushMap(self.OwnerActorId,self);
            UIManager.Instance.PlaySound(self.m_onOpenSound);
            self.m_table.OnSelect.AddListener(self.EVENT_OnSelectTableItem);
            self.m_stockItemDisplay.OnSuccessfulPurchaseEvent.AddListener(self.EVENT_OnSuccessfulPurchase);
        }

        [Restores(Menu, "OnDeactivateInternal")]
        public static void Deactivate(UIMenu_StockItems self, bool save)
        {
            RestoredUIMenuController.OnDeactivateInternal(self,save);
            ActionMapMenu.IActionMapMenu.PopMap(self.OwnerActorId,self);
            UIManager.Instance.PlaySound(self.m_onCloseSound);
            self.m_stockItemDisplay.Set(null);
            self.m_table.OnSelect.RemoveListener(self.EVENT_OnSelectTableItem);
            self.m_stockItemDisplay.OnSuccessfulPurchaseEvent.RemoveListener(self.EVENT_OnSuccessfulPurchase);
            self.m_table.Clear(false);
        }

        [Restores(Menu, "EVENT_OnStockUpdated")]
        public static void Updated(UIMenu_StockItems self, int actorId) => self.m_stockItemDisplay.FullRefresh();

        [Restores(Menu, "EVENT_OnActorDestroyed")]
        public static void ActorDestroyed(UIMenu_StockItems self, int actorId)
        {
            if (self.BindTarget == actorId || self.m_sourceRef.IsRelatedActor(actorId))
                self.OwnerPlayer.m_uiStack.Close(self);
        }
    }
}
