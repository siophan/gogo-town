using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Assets;
using Core.Calendar;
using Core.Common;
using Core.Common.UIDValidation;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.RNG;
using Core.Sandbox;
using Core.Serialization;
using Core.Stock;
using Core.Trader;
using Core.Utils;
using RNG;

namespace GGT.Recovery.Menus
{
    // Native: StockItemCollection.txt, StockItem.txt, StockItem_NestedType_SourceRef.txt,
    // StockDisplayModule_NestedType_Component.txt, IStockItemCollection.txt (objdis checked for the roll / cost paths).
    public static class R7StockMenuStock
    {
        const string Coll = "Core.Stock.StockItemCollection";
        const string Item = "Core.Stock.StockItem";
        const string Src = "Core.Stock.StockItem/SourceRef";
        const string Disp = "Core.Stock.StockDisplayModule/Component";

        // ================================================================ StockItemCollection

        [Restores(Coll, "CanSpawnAny")]
        public static bool Coll_CanSpawnAny(StockItemCollection self, CalendarTime a_time)
        {
            StockItem[] inventory = self.m_inventory;
            for (int i = 0; i < inventory.Length; i++)
            {
                if (inventory[i].CanSpawn(a_time)) return true;
            }
            return false;
        }

        [Restores(Coll, "ValidateInventory")]
        public static void Coll_ValidateInventory(StockItemCollection self) { }

        [Restores(Coll, "OnBeforeSerializeInternal")]
        public static void Coll_OnBeforeSerializeInternal(StockItemCollection self, bool a_isNewOrDupe) { }

        [Restores(Coll, ".ctor")]
        public static void Coll_Ctor(StockItemCollection self) { }

        [Restores(Coll, "RollInitialStock")]
        public static void Coll_RollInitialStock(StockItemCollection self, CalendarTime a_time, int a_itemsToRoll, ref List<UID> a_initialStock)
        {
            if (a_itemsToRoll <= 0)
            {
                // No roll: every spawnable item is stocked.
                StockItem[] all = self.m_inventory;
                for (int i = 0; i < all.Length; i++)
                {
                    StockItem item = all[i];
                    if (item.CanSpawn(a_time)) a_initialStock.Add(StockItem.__f_m_uid(item));
                }
                return;
            }

            var table = new WeightedOptionTable<StockItem>();
            StockItem[] inventory = self.m_inventory;
            for (int i = 0; i < inventory.Length; i++)
            {
                StockItem item = inventory[i];
                if (item.CanSpawn(a_time)) table.AddOption(item, item.Weight);
            }
            table.RemoveOnRoll = true;

            int rolled = 0;
            do
            {
                if (!self.m_useRoundRobin)
                {
                    if (table.TryRoll(Rando.transitory, out StockItem result))
                        a_initialStock.Add(StockItem.__f_m_uid(result));
                }
                else
                {
                    // RandoGameData.RoundRobinRoll / ReportResult are inlined natively.
                    if (RandoGameData.Instance.GetHistory(self.m_randoGroup).RoundRobinRoll(table, out StockItem result))
                    {
                        RandoGameData.Instance.GetHistory(self.m_randoGroup).AddHistory(((IUIDSource)result).ID);
                        a_initialStock.Add(StockItem.__f_m_uid(result));
                    }
                }
                rolled++;
            }
            while (rolled < a_itemsToRoll);
        }

        [Restores(Coll, "RollInventory")]
        public static StockItem Coll_RollInventory(StockItemCollection self, List<UID> a_availableItems, List<UID> a_activeItems, ref CalendarTime a_time)
        {
            if (a_availableItems == null) return null;
            var table = new WeightedOptionTable<StockItem>();
            foreach (UID id in a_availableItems)
            {
                if (a_activeItems.Count != 0 && a_activeItems.Contains(id)) continue;
                if (!self.TryGetItem(id, out StockItem item)) continue;
                if (!item.CanSpawn(a_time)) continue;
                table.AddOption(item, item.Weight);
            }
            if (table.Options.Count == 0) return null;
            return table.TryRoll(Rando.transitory, out StockItem result) ? result : null;
        }

        // ================================================================ StockItem

        [Restores(Item, "get_ItemCost")]
        public static int Item_get_ItemCost(StockItem self) =>
            SandboxModeHelper.IsSandboxMode ? 0 : StockItem.__f_Cost(self);

        [Restores(Item, "get_IgnoreRequirements")]
        public static bool Item_get_IgnoreRequirements(StockItem self) => false;

        [Restores(Item, "CanProduce")]
        public static bool Item_CanProduce(StockItem self) => self.Item.CanProduce();

        // Items not on sale at the given area cost double.
        [Restores(Item, "GetCost")]
        public static int Item_GetCost(StockItem self, int a_traderAreaId)
        {
            if (a_traderAreaId > 0 && !TraderHelper.IsOnSaleAtArea(a_traderAreaId, self))
                return self.ItemCost + self.ItemCost;
            return self.ItemCost;
        }

        [Restores(Item, "CanAfford")]
        public static bool Item_CanAfford(StockItem self, int a_playerId, int a_traderAreaId)
        {
            if (self.Currency == null) return true;
            int cost = self.GetCost(a_traderAreaId);
            return self.Currency.CanAfford(cost);
        }

        [Restores(Item, "CanPurchase")]
        public static bool Item_CanPurchase(StockItem self, int a_playerId, int a_cost)
        {
            if (!self.Item.CanProduce()) return false;
            if (self.Currency == null) return true;
            return self.Currency.CanAfford(a_cost);
        }

        [Restores(Item, "TryPurchase")]
        public static bool Item_TryPurchase(StockItem self, int a_playerId, int a_cost, int a_spawnTarget)
        {
            if (!self.CanPurchase(a_playerId, a_cost)) return false;
            if (self.Currency != null) self.Currency.SubtractCost(a_cost);
            self.Item.SpawnAutoCollect(a_spawnTarget > 0 ? a_spawnTarget : a_playerId);
            return true;
        }

        [Restores(Item, "SpawnItem")]
        public static void Item_SpawnItem(StockItem self, int a_playerId, int a_spawnTarget) =>
            self.Item.Spawn(a_spawnTarget > 0 ? a_spawnTarget : a_playerId);

        [Restores(Item, "IsDiscovered")]
        public static bool Item_IsDiscovered(StockItem self)
        {
            IDiscoverable discoverable = self.Item.Produce as IDiscoverable;
            if (discoverable == null) return true;
            return IDiscoverable.IsDiscovered(discoverable);
        }

        [Restores(Item, ".ctor")]
        public static void Item_Ctor(StockItem self) { }

        // ================================================================ StockItem.SourceRef

        [Restores(Src, "get_DefaultItem")]
        public static StockItem Src_get_DefaultItem(StockItem.SourceRef self)
        {
            int id = StockItem.SourceRef.__f_m_stockDisplayId(self);
            if (id > 0 && StockDisplayModule.Component.Components.TryGet(id, out StockDisplayModule.Component display))
                return display.Item;
            return null;
        }

        [Restores(Src, "get_StockCollection")]
        public static IStockItemCollection Src_get_StockCollection(StockItem.SourceRef self)
        {
            int id = StockItem.SourceRef.__f_m_stockDisplayId(self);
            if (id > 0 && StockDisplayModule.Component.Components.TryGet(id, out StockDisplayModule.Component display))
                return display.StockCollection;
            if (!TraderModule.Component.Components.TryGet(StockItem.SourceRef.__f_m_traderId(self), out TraderModule.Component trader))
                return null;
            return trader.TraderData.Inventory;
        }

        [Restores(Src, "GetAvailableItems")]
        public static void Src_GetAvailableItems(StockItem.SourceRef self, ref List<UID> a_items)
        {
            int stallId = StockItem.SourceRef.__f_m_traderStallId(self);
            if (stallId > 0 && TraderStallModule.Component.Components.TryGet(stallId, out TraderStallModule.Component stall)
                && stall.AvailableStock != null)
                a_items.AddRange(stall.AvailableStock);
        }

        [Restores(Src, "FromBind")]
        public static void Src_FromBind(StockItem.SourceRef self, int a_bind)
        {
            StockItem.SourceRef.__f_m_stockDisplayId(self) = 0;
            StockItem.SourceRef.__f_m_traderId(self) = 0;
            StockItem.SourceRef.__f_m_traderStallId(self) = 0;
            StockItem.SourceRef.__f_m_traderAreaId(self) = 0;
            if (StockDisplayModule.Component.Components.Has(a_bind))
            {
                self.FromStockDisplay(a_bind);
                return;
            }
            if (TraderModule.Component.Components.Has(a_bind))
            {
                self.FromTrader(a_bind);
                return;
            }
            throw new Exception(string.Format("Unknown Bind Type for Stock Item : {0}", a_bind));
        }

        [Restores(Src, "FromStockDisplay")]
        public static void Src_FromStockDisplay(StockItem.SourceRef self, int a_stockDisplay)
        {
            StockItem.SourceRef.__f_m_stockDisplayId(self) = a_stockDisplay;
            StockItem.SourceRef.__f_m_traderId(self) = 0;
            StockItem.SourceRef.__f_m_traderStallId(self) = 0;
            StockItem.SourceRef.__f_m_traderAreaId(self) = 0;
            TraderAreaModule.Component.Components.TryGetInParents(StockItem.SourceRef.__f_m_stockDisplayId(self),
                out TraderAreaModule.Component area, out StockItem.SourceRef.__f_m_traderAreaId(self));
            TraderStallModule.Component.Components.TryGetInParents(StockItem.SourceRef.__f_m_stockDisplayId(self),
                out TraderStallModule.Component _, out StockItem.SourceRef.__f_m_traderStallId(self));
            if (StockItem.SourceRef.__f_m_traderAreaId(self) > 0)
                StockItem.SourceRef.__f_m_traderId(self) = area.CurrentTraderId;
        }

        [Restores(Src, "FromTrader")]
        public static void Src_FromTrader(StockItem.SourceRef self, int a_traderId)
        {
            StockItem.SourceRef.__f_m_traderId(self) = a_traderId;
            StockItem.SourceRef.__f_m_stockDisplayId(self) = 0;
            StockItem.SourceRef.__f_m_traderStallId(self) = 0;
            StockItem.SourceRef.__f_m_traderAreaId(self) = 0;
            if (!TraderModule.Component.Components.TryGet(a_traderId, out TraderModule.Component trader)) return;
            StockItem.SourceRef.__f_m_traderAreaId(self) = trader.TraderAreaId;
            if (TraderAreaModule.Component.Components.TryGet(StockItem.SourceRef.__f_m_traderAreaId(self), out TraderAreaModule.Component area))
                StockItem.SourceRef.__f_m_traderStallId(self) = area.CurrentStallId;
        }

        [Restores(Src, "GetKnownState")]
        public static bool Src_GetKnownState(StockItem.SourceRef self, StockItem a_item, out bool a_isSeen, out bool a_isNew)
        {
            a_isSeen = self.IsSeen(a_item);
            a_isNew = self.IsNew(a_item);
            if (self.IsStaticDisplay()) a_isSeen = true; // inlined natively
            return a_isSeen | a_isNew;
        }

        [Restores(Src, "IsStaticDisplay")]
        public static bool Src_IsStaticDisplay(StockItem.SourceRef self)
        {
            int id = StockItem.SourceRef.__f_m_stockDisplayId(self);
            if (id <= 0) return false;
            if (!StockDisplayModule.Component.Components.TryGet(id, out StockDisplayModule.Component display)) return false;
            if (display.Source == null) return false;
            return display.Source.StaticItemCollection != null;
        }

        [Restores(Src, "IsSeen")]
        public static bool Src_IsSeen(StockItem.SourceRef self, StockItem a_item)
        {
            if (GameDataManager.Instance.TryGetData<GameData_StockItemHistory>(out GameData_StockItemHistory history)
                && history.HasSeen(a_item))
                return true;
            IDiscoverable discoverable = a_item.Item.Produce as IDiscoverable;
            return discoverable != null && IDiscoverable.IsDiscovered(discoverable);
        }

        [Restores(Src, "IsNew")]
        public static bool Src_IsNew(StockItem.SourceRef self, StockItem a_item)
        {
            if (self.IsSeen(a_item)) return false;
            return TraderHelper.IsAvailableNow(a_item);
        }

        [Restores(Src, "IsOnSale")]
        public static bool Src_IsOnSale(StockItem.SourceRef self, StockItem a_item) =>
            TraderHelper.IsOnSaleAtArea(StockItem.SourceRef.__f_m_traderAreaId(self), a_item);

        [Restores(Src, "GetCost")]
        public static int Src_GetCost(StockItem.SourceRef self, StockItem a_item)
        {
            if (a_item.Currency == null) return 0;
            if (TraderHelper.IsOnSaleAtArea(StockItem.SourceRef.__f_m_traderAreaId(self), a_item))
                return a_item.ItemCost;
            return a_item.ItemCost + a_item.ItemCost;
        }

        [Restores(Src, "CanAfford")]
        public static bool Src_CanAfford(StockItem.SourceRef self, int a_playerId, StockItem a_item)
        {
            if (a_item.Currency == null) return true;
            int cost = self.GetCost(a_item);
            if (cost == 0) return true;
            return a_item.Currency.CanAfford(cost);
        }

        [Restores(Src, "HasStock")]
        public static bool Src_HasStock(StockItem.SourceRef self, StockItem a_item)
        {
            if (SandboxModeHelper.IsSandboxMode) return false;
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            return a_item.CanSpawn(calendar.m_time);
        }

        [Restores(Src, ".ctor")]
        public static void Src_Ctor(StockItem.SourceRef self) { }

        // ================================================================ IStockItemCollection

        [Restores("Core.Stock.IStockItemCollection", "TryResolve")]
        public static void Coll_TryResolve(UID a_stockCollectionId, UID a_stockItemId, out IStockItemCollection a_stockCollection, out StockItem a_item)
        {
            a_stockCollection = null;
            a_item = null;
            a_stockCollection = AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(a_stockCollectionId) as IStockItemCollection;
            if (a_stockCollection != null) a_item = a_stockCollection.GetStockItem(a_stockItemId);
        }

        // ================================================================ StockDisplayModule.Component

        [Restores(Disp, "SerializeChild")]
        public static void Disp_SerializeChild(ref StockDisplayModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(41, ref self.PurchasedQuantity, 0);
            IStockItemCollection collection = StockDisplayModule.Component.__f_m_stockCollection(ref self);
            UID collectionId = collection != null ? collection.SourceID : UID.Invalid;
            collectionId.AddSerialize(a_serializer, 41);
            UID itemId = self.Item != null ? StockItem.__f_m_uid(self.Item) : UID.Invalid;
            itemId.AddSerialize(a_serializer, 41);
            if (a_serializer.IsReading)
                IStockItemCollection.TryResolve(collectionId, itemId, out StockDisplayModule.Component.__f_m_stockCollection(ref self), out self.Item);
        }

        [Restores(Disp, "get_IsOutOfStock")]
        public static bool Disp_get_IsOutOfStock(ref StockDisplayModule.Component self)
        {
            if (self.Source != null && self.Source.StaticItemCollection != null) return false;
            if (self.Item == null) return true;
            return StockDisplayModule.Component.__f_m_stockCollection(ref self) == null;
        }

        [Restores(Disp, "get_StockCollection")]
        public static IStockItemCollection Disp_get_StockCollection(ref StockDisplayModule.Component self)
        {
            IStockItemCollection collection = StockDisplayModule.Component.__f_m_stockCollection(ref self);
            if (collection != null) return collection;
            if (self.Source == null) return null;
            return self.Source.StaticItemCollection;
        }

        [Restores(Disp, "SetStock")]
        public static void Disp_SetStock(ref StockDisplayModule.Component self, StockItemCollection a_collection, StockItem a_item)
        {
            StockDisplayModule.Component.__f_m_stockCollection(ref self) = a_collection;
            self.Item = a_item;
            self.PurchasedQuantity = 0;
        }

        [Restores(Disp, "TryPurchase")]
        public static bool Disp_TryPurchase(ref StockDisplayModule.Component self, int a_playerId, int a_agentId)
        {
            if (self.IsOutOfStock || self.Item == null) return false;
            int root = Actor.GetRootActor(self.ActorId);
            int areaId = TraderAreaModule.Component.Components.Has(root) ? root : -1;
            int cost = self.Item.GetCost(areaId); // inlined natively
            if (!self.Item.TryPurchase(a_playerId, cost, a_agentId)) return false;
            self.PurchasedQuantity++;
            return true;
        }
    }
}
