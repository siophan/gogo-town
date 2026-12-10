using Core.Commands;
using Core.Networking;
using Core.Stock;
using Core.Trader;
using Core.UI;
using Core.UI.Menus.StockItems;
using Core.UI.Visuals.Buttons;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredStockPurchaseDisplayCodex
    {
        const string Display = "Core.UI.Menus.StockItems.UIV_StockItemDisplay";
        const string Menu = "Core.UI.Menus.StockItems.UIMenu_StockItems";

        [Restores(Display,".ctor")]
        public static void Construct(UIV_StockItemDisplay self) => self.OnSuccessfulPurchaseEvent=new Core.Utils.Callback();

        [Restores(Display,"RegisterEventsInternal")]
        public static void Register(UIV_StockItemDisplay self)
        {
            self.m_confirmButton.OnSubmitted.AddListener(self.EVENT_OnConfirm);
            self.OwnerPlayer.GetAction(self.m_contextPrompt.ActionReference).Enable();
            self.m_permissionsBlocker.OnPermissionsChanged.AddListener(self.EVENT_OnPermissionsChanged);
        }

        [Restores(Display,"DeregisterEventsInternal")]
        public static void Deregister(UIV_StockItemDisplay self)
        {
            self.m_confirmButton.OnSubmitted.RemoveListener(self.EVENT_OnConfirm);
            self.OwnerPlayer.GetAction(self.m_contextPrompt.ActionReference).Disable();
            self.m_permissionsBlocker.OnPermissionsChanged.RemoveListener(self.EVENT_OnPermissionsChanged);
        }

        [Restores(Display,"get_StockMenuParent")]
        public static UIMenu_StockItems Parent(UIV_StockItemDisplay self) => self.m_parent as UIMenu_StockItems;

        [Restores(Display,"Bind")]
        public static void Bind(UIV_StockItemDisplay self,int wallet,StockItem.SourceRef source)
        {
            self.m_sourceRef=source;
            self.m_walletBindId=wallet;
        }

        [Restores(Display,"Set")]
        public static void Set(UIV_StockItemDisplay self,StockItem item)
        {
            if(self.m_stockItem==item)return;
            self.m_stockItem=item;
            self.FullRefresh();
        }

        [Restores(Display,"SetVisible")]
        public static void Visible(UIV_StockItemDisplay self,bool visible) => self.gameObject.SetActive(visible);

        [Restores(Display,"EVENT_OnConfirm")]
        public static void Confirm(UIV_StockItemDisplay self,UIV_ButtonWrapper sender) => self.TryPurchase();

        [Restores(Display,"INPUT_OnControllerPurchase")]
        public static void ControllerConfirm(UIV_StockItemDisplay self)
        {
            if(self.m_contextPrompt.Active)self.TryPurchase();
        }

        [Restores(Display,"TryPurchase")]
        public static void TryPurchase(UIV_StockItemDisplay self)
        {
            if(CommandBase.IsOnCooldown(self.OwnerActorId,NetworkMessage.MessageType.TRADER_PURCHASE) ||
               !PlayerPermissionSO.HasPermission(self.OwnerActorId,PlayerPermissionSO.EMPPermission.Purchase_Traders))return;
            if(!CMD_PurchaseStockItem.CanPurchase(self.m_walletBindId,self.StockMenuParent.SourceRef,self.m_stockItem.ID,out _))
            {
                UIManager.Instance.PlaySound(self.m_cantBuySound);
                return;
            }
            CMD_PurchaseStockItem.Run(self.OwnerActorId,self.m_walletBindId,self.StockMenuParent.BindTarget,self.m_stockItem.ID);
            self.OnSuccessfulPurchase();
            UIManager.Instance.PlaySound(self.m_purchaseSound);
            self.FullRefresh();
            self.OnSuccessfulPurchaseEvent?.Invoke();
        }

        [Restores(Display,"OnSuccessfulPurchase")]
        public static void Purchased(UIV_StockItemDisplay self)
        {
            var image=self.m_onPurchaseFXImage;
            image.gameObject.SetActive(true);
            image.color=Color.white;
            var rect=image.rectTransform;
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            var seq=DOTween.Sequence();
            self.m_sequence=seq;
            seq.Insert(0,image.DOFade(0,.5f).SetEase(self.m_purchaseFXAlphaCurve));
            seq.Insert(0,rect.DOAnchorMin(new Vector2(-.1f,0),.5f).SetEase((Ease)18));
            seq.Insert(0,rect.DOAnchorMax(new Vector2(1.1f,1),.5f).SetEase((Ease)18));
            seq.OnComplete(self.OnSuccessfulComplete);
        }

        [Restores(Display,"OnSuccessfulComplete")]
        public static void PurchaseFxComplete(UIV_StockItemDisplay self)
        {
            var image=self.m_onPurchaseFXImage;
            image.gameObject.SetActive(false);
            image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one;
            if(self.m_sequence==null)return;
            self.m_sequence.Kill();
            self.m_sequence=null;
        }

        [Restores(Display,"FullRefresh")]
        public static void Refresh(UIV_StockItemDisplay self)
        {
            var item=self.m_stockItem;
            if(item==null){self.Deactivate();return;}
            self.Activate();
            bool known=self.m_sourceRef.GetKnownState(item,out _,out _);
            self.m_knownContainer.SetActive(known);
            self.m_unknownContainer.SetActive(!known);
            if(!known)return;
            self.PopulateVisual();
            bool stock=self.m_sourceRef.HasStock(item);
            self.m_outOfStockContainer.SetActive(!stock);
            self.m_purchaseContainer.SetActive(stock);
            self.m_saleContainer.SetActive(stock && TraderHelper.IsOnSaleAtArea(StockItem.SourceRef.__f_m_traderAreaId(self.m_sourceRef),item));
            if(stock)
            {
                self.RegisterCurrencyEvent(item);
                self.RefreshCostButton(item);
            }
        }

        [Restores(Display,"OnActivateInternal")]
        public static void Activate(UIV_StockItemDisplay self,bool save)
        {
            if(save)self.m_desiredActiveState=UIBehaviour.EState.True;
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
        }

        [Restores(Display,"OnDeactivateInternal")]
        public static void Deactivate(UIV_StockItemDisplay self,bool save)
        {
            if(save && self.m_desiredActiveState!=0)self.m_desiredActiveState=UIBehaviour.EState.False;
            if(self.m_sequence!=null){self.m_sequence.Kill();self.m_sequence=null;}
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.DeregisterCurrencyEvent();
            self.m_sourceRef=null;
            self.m_walletBindId=-1;
            self.m_stockItem=null;
        }

        [Restores(Display,"RegisterCurrencyEvent")]
        public static void RegisterCurrency(UIV_StockItemDisplay self,StockItem item)
        {
            if(item==null || !item.Currency){self.DeregisterCurrencyEvent();return;}
            if(self.m_registeredCurrency==item.Currency)return;
            self.DeregisterCurrencyEvent();
            self.m_registeredCurrency=item.Currency;
            if(self.m_registeredCurrency)self.m_registeredCurrency.AddOnChangedListener(self.EVENT_OnCurrencyChanged);
        }

        [Restores(Display,"DeregisterCurrencyEvent")]
        public static void DeregisterCurrency(UIV_StockItemDisplay self)
        {
            if(self.m_registeredCurrency)self.m_registeredCurrency.RemoveOnChangedListener(self.EVENT_OnCurrencyChanged);
            self.m_registeredCurrency=null;
        }

        [Restores(Display,"EVENT_OnCurrencyChanged")]
        public static void CurrencyChanged(UIV_StockItemDisplay self,int value,int change) => self.RefreshCostButton();
        [Restores(Display,"EVENT_OnPermissionsChanged")]
        public static void PermissionsChanged(UIV_StockItemDisplay self,bool value) => self.RefreshCostButton();
        [Restores(Display,"RefreshCostButton")]
        public static void RefreshPrice(UIV_StockItemDisplay self) => self.RefreshCostButton(self.m_stockItem);

        [Restores(Menu,"EVENT_OnSuccessfulPurchase")]
        public static void RefreshTable(UIMenu_StockItems self) => self.m_table.RefreshVisuals();
        [Restores(Menu,"EVENT_OnSelectTableItem")]
        public static void Select(UIMenu_StockItems self,UIV_StockListItem card,StockItem item)
        {
            if(item==null)return;
            self.m_stockItemDisplay.Set(item);
            self.m_table.RefreshVisuals();
        }
    }
}
