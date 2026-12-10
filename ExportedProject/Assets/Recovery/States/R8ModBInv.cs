using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Items;
using Core.Localization;
using Core.Managers;
using Core.Stats;
using Core.Tools.Extensions;
using Core.UI.Menus.Manage;
using ItemComp = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;

namespace GGT.Recovery.States
{
    // Native: ItemInventoryModule.txt.
    public static class R8ModBInv
    {
        const string IIM = "Core.Actors.Modules.Inventories.ItemInventoryModule";

        [Restores(IIM, "IsSet")]
        public static bool IsSet(ItemInventoryModule self, ItemActorType a_value) => a_value;

        // Caches the ids of the input / output storage children on the inventory component.
        [Restores(IIM, "PostInitChildrenInternal")]
        public static void PostInitChildrenInternal(ItemInventoryModule self, Actor a_actor)
        {
            if (!ItemComp.Components.TryGet(Actor.__f_m_id(a_actor), out ItemComp component)) return;
            bool changed = false;
            Actor input = self.GetInputStorage(Actor.__f_m_id(a_actor));
            if (input != null)
            {
                component.StorageInCache = Actor.__f_m_id(input);
                changed = true;
            }
            Actor output = self.GetOutputStorage(Actor.__f_m_id(a_actor));
            if (output != null) component.StorageOutCache = Actor.__f_m_id(output);
            else if (!changed) return;
            component.Commit(false);
        }

        [Restores(IIM, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(ItemInventoryModule self, ItemComp a_component, ref List<IManageItem> a_results)
        {
            ItemCollection validItems = ItemInventoryModule.__f_m_validItems(self);
            if (!validItems)
            {
                foreach (ItemActorType item in SingletonManager<AssetManager>.Instance.GetAssetsOfType<ItemActorType>())
                {
                    UIDCollectionBase<ActorCategoryCollection_Items.Data>.Ref[] categories = ItemInventoryModule.__f_m_validCategories(self);
                    if (categories != null && categories.Length != 0)
                    {
                        bool match = false;
                        for (int i = 0; i < categories.Length; i++)
                        {
                            if (item.ItemCategory.Equals(categories[i]))
                            {
                                match = true;
                                break;
                            }
                        }
                        if (!match) continue;
                    }
                    if (ItemInventoryModule.__f_m_onlyShowKnownItems(self) && !self.IsKnown(item)) continue;
                    if (self.HasManagedItem(a_component, item)) continue;
                    a_results.Add(new InventoryModuleBase<ItemActorType>.DisplayItem(item, -1));
                }
                return;
            }
            ItemActorType[] items = validItems.m_collection;
            for (int i = 0; i < items.Length; i++)
            {
                ItemActorType item = items[i];
                if (ItemInventoryModule.__f_m_onlyShowKnownItems(self) && !self.IsKnown(item)) continue;
                if (self.HasManagedItem(a_component, item)) continue;
                a_results.Add(new InventoryModuleBase<ItemActorType>.DisplayItem(item, -1));
            }
        }

        // GameData_Inventory<T>.IsDiscovered(T) inlined natively.
        [Restores(IIM, "IsKnown")]
        public static bool IsKnown(ItemInventoryModule self, ItemActorType a_item)
        {
            GameData_Inventory_GenericCollection data = SingletonManager<GameDataManager>.Instance.GetData<GameData_Inventory_GenericCollection>();
            return data.IsDiscovered(a_item.GUID);
        }

        [Restores(IIM, "IsCategoryMatch")]
        public static bool IsCategoryMatch(ItemInventoryModule self, ItemActorType a_item)
        {
            UIDCollectionBase<ActorCategoryCollection_Items.Data>.Ref[] categories = ItemInventoryModule.__f_m_validCategories(self);
            if (categories == null || categories.Length == 0) return true;
            for (int i = 0; i < categories.Length; i++)
            {
                if (a_item.ItemCategory.Equals(categories[i])) return true;
            }
            return false;
        }

        // First desire stat in the consume values of any valid category.
        [Restores(IIM, "GetDominantDesire")]
        public static StatType_Desire GetDominantDesire(ItemInventoryModule self)
        {
            UIDCollectionBase<ActorCategoryCollection_Items.Data>.Ref[] categories = ItemInventoryModule.__f_m_validCategories(self);
            for (int i = 0; i < categories.Length; i++)
            {
                if (!categories[i].TryResolve(out ActorCategoryCollection_Items.Data category)) continue;
                StatValueCollection.ApplyValue[] values = category.GetOnConsumeValues(0);
                if (values == null) continue;
                for (int j = 0; j < values.Length; j++)
                {
                    if (values[j].Stat is StatType_Desire desire) return desire;
                }
            }
            return null;
        }

        [Restores(IIM, "GetInputs")]
        public static void GetInputs(ItemInventoryModule self, ItemComp a_component, ref List<ActorType> a_items, bool a_unique)
        {
            Dictionary<int, ItemActorType> slots = ItemComp.__f_m_slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, ItemActorType> pair in slots)
            {
                if (!pair.Value) continue;
                if (!a_unique) a_items.Add(pair.Value);
                else a_items.AddUnique(pair.Value);
            }
        }

        // Item types already in the output storage first, then every set slot.
        [Restores(IIM, "GetItemOutputs")]
        public static void GetItemOutputs(ItemInventoryModule self, ItemComp a_component, ref HashSet<ItemActorType> a_items)
        {
            Actor output = self.GetOutputStorage(a_component.ActorId);
            if (output != null)
            {
                StorageModule.Component storage = StorageModule.Component.Components.Get(Actor.__f_m_id(output));
                foreach (int itemId in storage.StoredItems.Values)
                {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor actor)) continue;
                    if (Actor.__f_m_actorType(actor) is ItemActorType itemType) a_items.Add(itemType);
                }
            }
            Dictionary<int, ItemActorType> slots = ItemComp.__f_m_slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, ItemActorType> pair in slots)
            {
                if (!pair.Value) continue;
                a_items.Add(pair.Value);
            }
        }

        [Restores(IIM, "GetOutputs")]
        public static void GetOutputs(ItemInventoryModule self, ItemComp a_component, ref List<ActorType> a_items, bool a_unique)
        {
            Actor output = self.GetOutputStorage(a_component.ActorId);
            if (output != null)
            {
                StorageModule.Component storage = StorageModule.Component.Components.Get(Actor.__f_m_id(output));
                foreach (int itemId in storage.StoredItems.Values)
                {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor actor)) continue;
                    a_items.AddUnique(Actor.__f_m_actorType(actor));
                }
            }
            Dictionary<int, ItemActorType> slots = ItemComp.__f_m_slots(ref a_component);
            if (slots == null) return;
            foreach (KeyValuePair<int, ItemActorType> pair in slots)
            {
                if (!pair.Value) continue;
                if (!a_unique) a_items.Add(pair.Value);
                else a_items.AddUnique(pair.Value);
            }
        }

        [Restores(IIM, "GetAllowedItems")]
        public static void GetAllowedItems(ItemInventoryModule self, ItemComp a_component, StorageModule.EStorageType a_sourceStorageType,
            List<ItemActorType> a_items, out bool a_allowAnything)
        {
            if (!ItemInventoryModule.__f_m_restrictToSlottedItems(self))
            {
                a_allowAnything = true;
                return;
            }
            a_allowAnything = false;
            foreach (KeyValuePair<int, ItemActorType> pair in ItemComp.__f_m_slots(ref a_component))
            {
                if (!a_component.IsSlotManaged(pair.Key)) continue;
                a_items.Add(pair.Value);
            }
        }

        [Restores(IIM, "IsInput")]
        public static bool IsInput(ItemInventoryModule self, ItemActorType a_slotItem, ItemActorType a_item) => a_slotItem == a_item;

        [Restores(IIM, "IsOutput")]
        public static bool IsOutput(ItemInventoryModule self, ItemActorType a_slotItem, ItemActorType a_item) => a_slotItem == a_item;

        [Restores(IIM, "GetHeaderLabel")]
        public static LocalizedString GetHeaderLabel(ItemInventoryModule self, int a_guid) =>
            new LocalizedString("UI/Manage/Slots/Items");

        // Only the base constructor runs natively.
        [Restores(IIM, ".ctor")]
        public static void Ctor(ItemInventoryModule self) { }
    }
}
