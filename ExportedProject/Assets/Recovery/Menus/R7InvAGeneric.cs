using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Grids;
using Core.Localization;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic<T> (ISIL InventoryMode_Generic`1.txt). Fields: +0x30 m_selectedIndex, +0x38 m_list,
    // +0x40 CurrentItem. Extra virtual slots: 51 GetCurrentUID, 52 SetCurrentFromUID, 53 ActiveList, 54 DisposeInternal.
    // InventoryItem slots: 4 GUID, 5 DisplayName, 6 Icon, 7 ItemState, 8 SetPlacementVisual, 9 IsSeen, 10 MarkAsSeen,
    // 11 DisplayDescription, 12 DisplayTag, 13 Colour, 14 Cost, 15 Quantity, 16 MeetsPlacementRequirements,
    // 17 IsValidZone, 18 Return.
    public static class R7InvAGeneric {
        const string G = "Core.UI.Inventory.Modes.InventoryMode_Generic`1";

        [Restores(G, "get_ActiveList")]
        public static List<T> get_ActiveList<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() => self.m_list;

        [Restores(G, "GetCurrentUID")]
        public static UID GetCurrentUID<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() {
            if (self.CurrentItem != null) return self.CurrentItem.GUID;
            return UID.Invalid;
        }

        [Restores(G, "SetCurrentFromUID")]
        public static void SetCurrentFromUID<T>(InventoryMode_Generic<T> self, UID a_uid) where T : InventoryItem, new() {
            foreach (T item in self.m_list) {
                if (item.GUID == a_uid) {
                    self.CurrentItem = item;
                    break;
                }
            }
        }

        [Restores(G, "get_NumItems")]
        public static int get_NumItems<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() => self.ActiveList.Count;

        [Restores(G, "IsSeen")]
        public static bool IsSeen<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].IsSeen;

        [Restores(G, "RefreshQuantities")]
        public static void RefreshQuantities<T>(InventoryMode_Generic<T> self, bool a_activeOnly) where T : InventoryItem, new() {
            // native body is empty (ret)
        }

        [Restores(G, "GetName")]
        public static LocalizedString GetName<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].DisplayName;

        [Restores(G, "GetDescription")]
        public static LocalizedString GetDescription<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].DisplayDescription;

        [Restores(G, "GetTag")]
        public static LocalizedString GetTag<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].DisplayTag;

        [Restores(G, "GetColour")]
        public static Color GetColour<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].Colour;

        [Restores(G, "GetCost")]
        public static int GetCost<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].Cost;

        [Restores(G, "GetIcon")]
        public static AssetReferenceSprite GetIcon<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].Icon;

        [Restores(G, "GetQuantity")]
        public static int GetQuantity<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].Quantity;

        [Restores(G, "MeetsPlacementRequirements")]
        public static bool MeetsPlacementRequirements<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].MeetsPlacementRequirements;

        [Restores(G, "GetItemState")]
        public static UIV_CarouselItem.EVisualState GetItemState<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index].ItemState;

        [Restores(G, "get_HasUnseen")]
        public static bool get_HasUnseen<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() {
            foreach (T item in self.m_list) {
                if (!item.IsSeen) return true;
            }
            return false;
        }

        [Restores(G, "SetHoverVisual")]
        public static void SetHoverVisual<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() {
            self.m_selectedIndex = a_index;
            T item = self.ActiveList[a_index];
            item.SetPlacementVisual(self.Inventory.ValidVisual);
        }

        [Restores(G, "IsValidZone")]
        public static bool IsValidZone<T>(InventoryMode_Generic<T> self, int a_index, HashSet<ZonedPropActorType> a_constructionZones, bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) where T : InventoryItem, new() {
            return self.ActiveList[a_index].IsValidZone(a_constructionZones, a_isStartingLevel, a_canPlaceAnywhere, ref a_cell);
        }

        [Restores(G, "SetCurrentIndexInternal")]
        public static void SetCurrentIndexInternal<T>(InventoryMode_Generic<T> self, int a_index, bool a_silent) where T : InventoryItem, new() {
            if (a_index < 0 || a_index >= self.ActiveList.Count) {
                self.CurrentItem = null;
                return;
            }
            self.CurrentItem = self.ActiveList[a_index];
            if (a_silent) return;
            self.MarkAsSeen(a_index);
            UIV_Inventory inventory = self.Inventory;
            if (inventory.m_activeMode != self) return;
            inventory.m_carousel.RefreshItem(a_index);
        }

        [Restores(G, "MarkAsSeen")]
        public static void MarkAsSeen<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() {
            self.ActiveList[a_index].MarkAsSeen();
            UIV_Inventory inventory = self.Inventory;
            UIV_CarouselMenu carousel = inventory.m_carousel;
            // Inlined UIV_CarouselMenu.RefreshSeenState(int).
            List<UIV_CarouselItem> items = carousel.Items;
            if (a_index >= 0 && a_index < items.Count) items[a_index].RefreshSeenState(a_index);
            inventory.RefreshSeenState();
        }

        [Restores(G, "GetIndexForCurrent")]
        public static int GetIndexForCurrent<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() => self.ActiveList.IndexOf(self.CurrentItem);

        [Restores(G, "Dispose")]
        public static void Dispose<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() => self.DisposeInternal();

        [Restores(G, "GetValueAtIndex")]
        public static T GetValueAtIndex<T>(InventoryMode_Generic<T> self, int a_index) where T : InventoryItem, new() => self.ActiveList[a_index];

        [Restores(G, "GetOrCreateItem")]
        public static T GetOrCreateItem<T>(List<T> a_cache) where T : InventoryItem, new() {
            if (a_cache.Count != 0) {
                T item = a_cache[0];
                a_cache.RemoveAt(0);
                return item;
            }
            return new T();
        }

        [Restores(G, "ReturnAll")]
        public static void ReturnAll<T>(List<T> a_inventory, List<T> a_cache) where T : InventoryItem, new() {
            foreach (T item in a_inventory) item.Return();
            a_cache.AddRange(a_inventory);
            a_inventory.Clear();
        }

        [Restores(G, ".ctor")]
        public static void Ctor<T>(InventoryMode_Generic<T> self) where T : InventoryItem, new() {
            self.m_list = new List<T>();
        }
    }
}
