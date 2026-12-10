using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Localization;
using Core.Stock;
using Core.Trader;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: UIV_TraderItemStatus.txt (Set 0x180836e30, <>c__DisplayClass6_0.<Set>b__0),
    // UIV_TraderNotificationItem.txt (.ctor, OnDeactivateInternal, SetInternal 0x1808373xx).
    public static class RestoredTraderUI
    {
        const string ItemStatus = "Core.Trader.UIV_TraderItemStatus";
        const string NotifItem = "Core.Trader.UIV_TraderNotificationItem";

        // ================================================================ UIV_TraderItemStatus

        [Restores(ItemStatus, ".ctor")]
        public static void ItemStatus_Ctor(UIV_TraderItemStatus self) { }

        // Icon of the stocked item, tinted / flagged when the item is new; the transition plays the ping sound for new items.
        [Restores(ItemStatus, "Set")]
        public static void ItemStatus_Set(UIV_TraderItemStatus self, StockItem.SourceRef a_ref, StockItem a_item, float a_transitionDelay, SoundData a_optionalAudio,
            float a_pitchMod)
        {
            a_ref.GetKnownState(a_item, out bool _, out bool isNew);
            self.m_isNewContainer.SetActive(isNew);
            self.m_image.Load(a_item.Item.GetIcon());
            self.m_tintImage.color = isNew ? self.m_newColour : self.m_defaultColour;
            self.m_triggeredTransition.TransitionIn(a_transitionDelay, -1f, () =>
            {
                // <>c__DisplayClass6_0.<Set>b__0
                if (!isNew) return;
                if (a_optionalAudio == null) return;
                AudioManager.Instance.PlaySoundUI(a_optionalAudio, a_pitchMod);
            });
        }

        // ================================================================ UIV_TraderNotificationItem

        [Restores(NotifItem, ".ctor")]
        public static void NotifItem_Ctor(UIV_TraderNotificationItem self)
        {
            self.m_icons = new List<UIV_TraderItemStatus>();
        }

        [Restores(NotifItem, "OnDeactivateInternal")]
        public static void NotifItem_OnDeactivateInternal(UIV_TraderNotificationItem self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal natively
            self.m_parent.ReturnAllChildren(self.m_prefab, ref self.m_icons);
        }

        // "<NAME> is open" text, one status icon per item on sale at the trader's stall, and the trader's portrait.
        [Restores(NotifItem, "SetInternal")]
        public static void NotifItem_SetInternal(UIV_TraderNotificationItem self)
        {
            TraderNotification notification = (TraderNotification)self.m_notification; // inlined Notification getter
            if (!TraderModule.Component.Components.TryGet(notification.TraderId, out TraderModule.Component traderC)) return;
            LocalizedString name = ActorUtils.GetActorName(traderC.ActorId, false);
            self.m_string.SetParameter("NAME", name);
            self.m_text.Set(self.m_string); // inlined natively
            StockItem.SourceRef source = new StockItem.SourceRef();
            source.FromTrader(traderC.ActorId);
            using (ThreadSafeListPool<UID>.Get(out List<UID> stock))
            {
                int stallId = StockItem.SourceRef.__f_m_traderStallId(source);
                if (stallId > 0 && TraderStallModule.Component.Components.TryGet(stallId, out TraderStallModule.Component stallC)
                    && stallC.AvailableStock != null)
                    stock.AddRange(stallC.AvailableStock);
                IStockItemCollection collection = source.StockCollection;
                if (collection == null) return;
                int index = 0;
                foreach (UID uid in stock)
                {
                    StockItem item = collection.GetStockItem(uid);
                    if (item == null) continue;
                    UIV_TraderItemStatus icon = self.m_parent.CreatePooledChild(self.m_prefab, self.m_iconContainer);
                    icon.Set(source, item, (index + 1) * 0.3f + 0.333f, self.m_newItemPingSFX, index * self.m_newItemPingPitchEsc);
                    self.m_icons.Add(icon);
                    index++;
                }
                TraderNotification again = (TraderNotification)self.m_notification; // inlined Notification getter
                if (NPCDefinitionModule.Component.Components.TryGet(again.TraderId, out NPCDefinitionModule.Component npcC))
                    self.m_addressableImage.Load(npcC.m_npcDef.Icon);
            }
        }
    }
}
