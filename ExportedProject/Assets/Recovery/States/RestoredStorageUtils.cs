using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.GameData;
using Core.InputOutput;
using Core.Items;
using Core.Managers;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using UnityEngine.Pool;
using Core.Actors.Makers;
using Core.Grids;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Locked storage (ISIL StorageUtils.txt, StorageModule_NestedType_Component.txt, ListExtensions.txt):
    // which items a storage may hold, how many of each a locked storage is planned to keep
    // (StorageInfoData.LockedStorageQuantities) and the leftover ListExtensions helpers they use.
    public static class RestoredStorageUtils {
        const string SU = "Core.Actors.Modules.Interaction.StorageUtils";
        const string SC = "Core.Actors.Modules.Interaction.StorageModule/Component";
        const string L = "Core.Tools.Extensions.ListExtensions";

        static Dictionary<int, Dictionary<ItemActorType, int>> LockedQuantities =>
            InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput).LockedStorageQuantities;

        // ---- StorageModule.Component ----

        [Restores(SC, "IsLockedToItem")]
        public static bool Storage_IsLockedToItem(ref StorageC self, ItemActorType a_type) {
            StorageModule source = self.Source;
            if (StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.Anything && StorageModule.__f_m_canLock(source)
                && self.LockedItems != null && self.LockedItems.Contains(a_type))
                return true;
            if (StorageModule.__f_m_storageType(self.Source) != StorageModule.EStorageType.SpecificItems) return false;
            return System.Linq.Enumerable.Contains<ActorType>(StorageModule.__f_m_allowedItems(self.Source).Actors, a_type);
        }

        [Restores(SC, "TryGetAllowedItems")]
        public static bool Storage_TryGetAllowedItems(ref StorageC self, ref List<ItemActorType> a_items, out bool a_allowAnything, bool a_unique) {
            a_allowAnything = false;
            StorageModule.EStorageType type = StorageModule.__f_m_storageType(self.Source);
            switch (type) {
                case StorageModule.EStorageType.Anything:
                    if (StorageModule.__f_m_canLock(self.Source) && self.LockedItems != null && self.LockedItems.Count > 0) {
                        a_items.AddRange(self.LockedItems);
                        return true;
                    }
                    a_allowAnything = true;
                    return false;
                case StorageModule.EStorageType.SpecificItems: {
                    ActorCollection allowed = StorageModule.__f_m_allowedItems(self.Source);
                    foreach (ActorType actor in allowed.Actors)
                        if (actor is ItemActorType item) a_items.Add(item);
                    return allowed.Actors.Length > 0;
                }
                case StorageModule.EStorageType.Inventory_Input:
                case StorageModule.EStorageType.Inventory_Output: {
                    int parent = Actor.GetParentActor(self.ActorId);
                    if (InventoryModuleBase<Recipe>.Components.TryGet(parent, out InventoryModuleBase<Recipe>.Component recipeC)) {
                        recipeC.Source.GetAllowedItems(recipeC, type, a_items, out a_allowAnything);
                        return a_items.Count > 0;
                    }
                    if (InventoryModuleBase<ItemActorType>.Components.TryGet(parent, out InventoryModuleBase<ItemActorType>.Component itemC)) {
                        itemC.Source.GetAllowedItems(itemC, type, a_items, out a_allowAnything);
                        return a_items.Count > 0;
                    }
                    if (MaintenanceRepairModule.Component.Components.TryGet(self.ActorId, out MaintenanceRepairModule.Component maintC))
                        return maintC.GetAllowedItems(ref a_items);
                    return false;
                }
                case StorageModule.EStorageType.CalculatedFromConstruction: {
                    int parent = Actor.GetParentActor(self.ActorId);
                    if (!ConstructionActorType.Component.Components.TryGet(parent, out ConstructionActorType.Component constructionC)) return false;
                    foreach (Recipe.Ingredient ingredient in constructionC.ConstructionCost) {
                        if (a_unique) a_items.AddUnique(ingredient.Item);
                        else a_items.AddMultiple(ingredient.Item, ingredient.Quantity);
                    }
                    return a_items.Count > 0;
                }
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "GetAllowedItems")]
        public static bool Maint_GetAllowedItems(ref MaintenanceRepairModule.Component self, ref List<ItemActorType> a_items) {
            MaintenanceRepairModule.Ingredient[] ingredients = self.Ingredients;
            foreach (MaintenanceRepairModule.Ingredient ingredient in ingredients)
                if (ingredient.Quantity > 0) a_items.AddUnique(ingredient.Item);
            return a_items.Count > 0;
        }

        [Restores("Core.Actors.ActorCollection", "GetActorsOfType")]
        public static void Collection_GetActorsOfType<T>(ActorCollection self, ref List<T> a_list) where T : ActorType {
            foreach (ActorType actor in self.Actors)
                if (actor is T typed) a_list.Add(typed);
        }

        // ---- StorageUtils ----

        // Not locked to the item (or no plan for it) counts as "at capacity".
        [Restores(SU, "IsAtLockedCapacityForItem")]
        public static bool IsAtLockedCapacityForItem(int a_currentQuantity, ref StorageC a_storageC, ItemActorType a_item) {
            if (!a_storageC.IsLockedToItem(a_item)) return true;
            if (!LockedQuantities.TryGetValue(a_storageC.ActorId, out Dictionary<ItemActorType, int> data)) return true;
            if (!data.TryGetValue(a_item, out int locked)) return true;
            return a_storageC.GetQuantity(a_item) + a_currentQuantity >= locked;
        }

        [Restores(SU, "GetAvailableLockedCapacity")]
        public static int GetAvailableLockedCapacity(ref StorageC a_storageC, ItemActorType a_item) {
            if (!a_storageC.IsLockedToItem(a_item)) return 0;
            if (!LockedQuantities.TryGetValue(a_storageC.ActorId, out Dictionary<ItemActorType, int> data)) return 0;
            if (!data.TryGetValue(a_item, out int locked)) return 0;
            return locked - a_storageC.GetQuantity(a_item);
        }

        [Restores(SU, "HaveLockedItemsChanged")]
        public static bool HaveLockedItemsChanged(StorageC a_storage, Dictionary<ItemActorType, int>.KeyCollection a_keys) {
            if (StorageModule.__f_m_storageType(a_storage.Source) == StorageModule.EStorageType.SpecificItems)
                return ListExtensions.GetChanges<ActorType>(StorageModule.__f_m_allowedItems(a_storage.Source).Actors, a_keys, out _, out _);
            return ListExtensions.GetChanges(a_storage.LockedItems, a_keys, out _, out _);
        }

        // Prefers the storage with more free locked space when the distances are within 10 units, else the closer one.
        [Restores(SU, "IsBetterLockedStorage")]
        public static bool IsBetterLockedStorage(ItemActorType a_item, StorageC a_storage, int a_distance, int a_closestLockedStorage,
            float a_closestLockDistance, ref int a_freeLockedSpace) {
            int available = GetAvailableLockedCapacity(ref a_storage, a_item);
            if (a_closestLockedStorage != -1) {
                float distance = a_distance;
                bool closer = a_closestLockDistance > distance;
                float diff = Mathf.Abs(distance - a_closestLockDistance);
                if (!(available > 0 && available > a_freeLockedSpace && 10f > diff))
                    return diff >= 10f && closer;
            }
            a_freeLockedSpace = available;
            return true;
        }

        [Restores(SU, "HasLockedStorageForItem")]
        public static bool HasLockedStorageForItem(ItemActorType a_type, int a_actor, IEnumerable<int> a_availableStorageLocations) {
            int carried = 0;
            if (StorageC.Components.TryGet(a_actor, out StorageC agentStorage))
                carried = agentStorage.StoredItems.GetQuantity(a_type);
            foreach (int id in a_availableStorageLocations) {
                if (!SingletonManager<ActorManager>.Instance.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (a_actor != -1 && !storage.CanAgentDeposit(a_actor)) continue;
                if (!storage.CanAdd(a_type, out _, false)) continue;
                if (!storage.IsLockedToItem(a_type)) continue;
                if (IsAtLockedCapacityForItem(carried, ref storage, a_type)) continue;
                return true;
            }
            return false;
        }

        // (stored quantity, planned locked quantity, any of them still has room) over the storages locked to the item.
        [Restores(SU, "GetTotalLockedCapacity")]
        public static (int, int, bool) GetTotalLockedCapacity(ItemActorType a_type, IEnumerable<int> a_availableStorageLocations) {
            int current = 0, locked = 0;
            bool canAdd = false;
            Dictionary<int, Dictionary<ItemActorType, int>> quantities = LockedQuantities;
            foreach (int id in a_availableStorageLocations) {
                if (!SingletonManager<ActorManager>.Instance.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAdd(a_type, out _, false)) continue;
                if (!storage.IsLockedToItem(a_type)) continue;
                current += storage.StoredItems.GetQuantity(a_type);
                if (!quantities.TryGetValue(id, out Dictionary<ItemActorType, int> data)) continue;
                if (!data.TryGetValue(a_type, out int quantity)) continue;
                locked += quantity;
                if (storage.CanAdd(a_type, out _, true)) canAdd = true;
            }
            return (current, locked, canAdd);
        }

        // Packs the items round-robin into an empty storage of the same size; each item's share is how many fitted.
        // A zero-size storage has no limit (-1).
        [Restores(SU, "CalculateOptimalLockedStorage")]
        public static void CalculateOptimalLockedStorage(Vector3Int a_storageSize, IEnumerable<ItemActorType> a_items,
            ref Dictionary<ItemActorType, int> a_data) {
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> items)) {
                foreach (ItemActorType item in a_items) items.AddUnique(item);
                if (a_storageSize == Vector3Int.zero) {
                    foreach (ItemActorType item in items) a_data.TryAdd(item, -1);
                    return;
                }
                ActorItemStorage storage = new ActorItemStorage(a_storageSize);
                StorageUtils.__f_s_actorItemStorage() = storage;
                bool added = true;
                while (added) {
                    added = false;
                    for (int i = 0; i < items.Count; i++) {
                        ItemSizeModule size = items[i].GetModule<ItemSizeModule>();
                        if (size == null) continue;
                        if (storage.TryAdd(ItemSizeModule.__f_m_itemSize(size).m_itemSize, i)) added = true;
                    }
                }
                List<ItemStorage<ItemActorType>.Item> stored = storage.Items;
                for (int i = 0; i < (stored?.Count ?? 0); i++) {
                    ItemActorType type = items[stored[i].Value];
                    a_data.TryAdd(type, 0);
                    a_data[type] = a_data[type] + 1;
                }
            }
        }

        // ---- ListExtensions leftovers ----

        [Restores(L, "Random")]
        public static T List_Random<T>(List<T> list) {
            if (list == null || list.Count <= 0) return default;
            return list[Rando.global.Next(list.Count)];
        }

        [Restores(L, "Shuffle")]
        public static void List_Shuffle<T>(IList<T> list) {
            int n = list.Count;
            while (n > 1) {
                int k = Rando.global.Next(n);
                n--;
                (list[k], list[n]) = (list[n], list[k]);
            }
        }

        [Restores(L, "ContainsAny")]
        public static bool List_ContainsAny<T>(List<T> a_first, IEnumerable<T> a_second) {
            foreach (T value in a_second) if (a_first.Contains(value)) return true;
            return false;
        }

        [Restores(L, "ContainsAny")]
        public static bool Set_ContainsAny<T>(HashSet<T> a_first, IEnumerable<T> a_second) {
            foreach (T value in a_second) if (a_first.Contains(value)) return true;
            return false;
        }

        [Restores(L, "ContainsAny")]
        public static bool Array_ContainsAny<T>(T[] a_collectionA, IEnumerable<T> a_collectionB) {
            foreach (T value in a_collectionB) if (System.Array.IndexOf(a_collectionA, value) >= 0) return true;
            return false;
        }

        [Restores(L, "ContainsAll")]
        public static bool List_ContainsAll<T>(List<T> a_collectionA, T[] a_collectionB) {
            foreach (T value in a_collectionB) if (!a_collectionA.Contains(value)) return false;
            return true;
        }

        // existing-and-new -> unchanged, existing-only -> removed, new-only -> added.
        [Restores(L, "GetChanges")]
        public static void List_GetChanges<T>(List<T> a_existing, List<T> a_new, ref List<T> a_added, ref List<T> a_removed, ref List<T> a_unchanged) {
            foreach (T value in a_existing) {
                if (a_new.IndexOf(value) != -1) a_unchanged.Add(value);
                else a_removed.Add(value);
            }
            foreach (T value in a_new)
                if (a_existing.IndexOf(value) == -1) a_added.Add(value);
        }

        [Restores(L, "GetChanges")]
        public static bool Enumerable_GetChangeCounts<T>(IEnumerable<T> a_existing, IEnumerable<T> a_new, out int a_added, out int a_removed) {
            using (ThreadSafeListPool<T>.Get(out List<T> existing))
            using (ThreadSafeListPool<T>.Get(out List<T> next))
            using (ThreadSafeListPool<T>.Get(out List<T> added))
            using (ThreadSafeListPool<T>.Get(out List<T> removed)) {
                bool changed = Diff(a_existing, a_new, existing, next, added, removed);
                a_added = added.Count;
                a_removed = removed.Count;
                return changed;
            }
        }

        [Restores(L, "GetChanges")]
        public static bool Enumerable_GetChanges<T>(IEnumerable<T> a_existing, IEnumerable<T> a_new, ref List<T> a_added, ref List<T> a_removed) {
            using (ThreadSafeListPool<T>.Get(out List<T> existing))
            using (ThreadSafeListPool<T>.Get(out List<T> next))
                return Diff(a_existing, a_new, existing, next, a_added, a_removed);
        }

        static bool Diff<T>(IEnumerable<T> a_existing, IEnumerable<T> a_new, List<T> existing, List<T> next, List<T> added, List<T> removed) {
            existing.AddRange(a_existing);
            next.AddRange(a_new);
            bool changed = false;
            foreach (T value in existing)
                if (next.IndexOf(value) == -1) { changed = true; removed.Add(value); }
            foreach (T value in next)
                if (existing.IndexOf(value) == -1) { changed = true; added.Add(value); }
            return changed;
        }
    }

    // Hauler storage selection (ISIL StorageUtils.txt, BestStorageSort.txt, EasySourceSort.txt): where an agent drops
    // an item off, where it picks one up, and how much of each resource every storage can still take.
    public static class RestoredStorageSelection {
        const string SU = "Core.Actors.Modules.Interaction.StorageUtils";
        const string BS = "Core.Actors.Modules.Interaction.BestStorageSort";
        const string ES = "Core.Actors.Modules.Interaction.EasySourceSort";

        static PosC.LevelPosition LevelPos(int a_actor) {
            PosC posC = PosC.Components.Get(a_actor);
            return PosC.__f_m_levelPosition(ref posC);
        }

        static bool TryDistance(int a_from, PosC.LevelPosition a_to, out int a_distance) =>
            GridHelper.TryGetDistance(LevelPos(a_from), a_to, out a_distance);

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ---- StorageUtils ----

        [Restores(SU, ".cctor")]
        public static void StorageUtils_Cctor() {
            StorageUtils.__f_s_actorItemStorage() = new ActorItemStorage();
            StorageUtils.__f_s_easySort() = new EasySourceSort();
            StorageUtils.__f_s_storageSort() = new BestStorageSort();
        }

        // Closest storage that can take the item, unless a storage locked to the item wins (IsBetterLockedStorage).
        [Restores(SU, "FindBestStorageForItem")]
        public static int FindBestStorageForItem(ItemActorType a_type, int a_actor, IEnumerable<int> a_availableStorageLocations) {
            int closest = -1, closestLocked = -1, freeLockedSpace = 0;
            float closestDistance = float.PositiveInfinity, closestLockDistance = float.PositiveInfinity;
            PosC.LevelPosition agentPos = LevelPos(a_actor);
            foreach (int id in a_availableStorageLocations) {
                if (!Actors.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAgentDeposit(a_actor)) continue;
                if (!storage.CanAdd(a_type, out _, true)) continue;
                if (!TryDistance(id, agentPos, out int distance)) continue;
                if (closestDistance > distance) { closestDistance = distance; closest = id; }
                if (!storage.IsLockedToItem(a_type)) continue;
                if (!StorageUtils.IsBetterLockedStorage(a_type, storage, distance, closestLocked, closestLockDistance, ref freeLockedSpace)) continue;
                closestLockDistance = distance;
                closestLocked = id;
            }
            return closestLocked != -1 ? closestLocked : closest;
        }

        [Restores(SU, "FindBestStorageForItem")]
        public static void FindBestStorageForItem(ItemActorType a_type, int a_actor, IEnumerable<int> a_availableStorageLocations,
            ref List<int> a_sortedStorageLocations) {
            StorageUtils.FilterStorageByCanAdd(a_type, a_actor, a_availableStorageLocations, ref a_sortedStorageLocations);
            StorageUtils.__f_s_storageSort().Sort(a_type, a_actor, ref a_sortedStorageLocations);
        }

        [Restores(SU, "FilterStorageByCanAdd")]
        public static void FilterStorageByCanAdd(ItemActorType a_type, int a_actor, IEnumerable<int> a_availableStorageLocations,
            ref List<int> a_sortedStorageLocations) {
            foreach (int id in a_availableStorageLocations) {
                if (!Actors.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAgentDeposit(a_actor)) continue;
                if (!storage.CanAdd(a_type, out _, true)) continue;
                a_sortedStorageLocations.Add(id);
            }
        }

        [Restores(SU, "GetClosestItemOnFloor")]
        public static int GetClosestItemOnFloor(int a_agent, IEnumerable<int> a_items) {
            int closest = -1;
            float closestDistance = float.PositiveInfinity;
            PosC.LevelPosition agentPos = LevelPos(a_agent);
            foreach (int id in a_items) {
                if (!Actors.HasActor(id, true)) continue;
                if (!TryDistance(id, agentPos, out int distance)) continue;
                if (closestDistance > distance) { closestDistance = distance; closest = id; }
            }
            return closest;
        }

        [Restores(SU, "GetClosestItemInStorage")]
        public static int GetClosestItemInStorage(ItemActorType a_type, int a_actor, IEnumerable<int> a_availableStorageLocations) {
            int closest = -1;
            float closestDistance = float.PositiveInfinity;
            PosC.LevelPosition agentPos = LevelPos(a_actor);
            foreach (int id in a_availableStorageLocations) {
                if (!Actors.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAgentWithdraw(a_actor)) continue;
                if (storage.StoredItems.GetQuantity(a_type) <= 0) continue;
                if (!TryDistance(id, agentPos, out int distance)) continue;
                if (closestDistance > distance) { closestDistance = distance; closest = id; }
            }
            return closest;
        }

        // Storages the agent may take the item from, plus loose items of that type on the floor, nearest first.
        [Restores(SU, "GetEasyItemSources")]
        public static void GetEasyItemSources(ItemActorType a_type, int a_actorId, HashSet<int> a_storageLocations,
            Dictionary<ItemActorType, HashSet<int>> a_floorItems, ref List<int> a_easySources) {
            foreach (int id in a_storageLocations) {
                if (!Actors.HasActor(id, true)) continue;
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAgentWithdraw(a_actorId)) continue;
                if (storage.StoredItems.GetQuantity(a_type) <= 0) continue;
                a_easySources.Add(id);
            }
            if (a_floorItems.TryGetValue(a_type, out HashSet<int> floorItems)) {
                foreach (int id in floorItems) {
                    if (!Actors.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (Actor.__f_m_actorType(actor) != a_type) continue;
                    a_easySources.Add(id);
                }
            }
            StorageUtils.__f_s_easySort().SortSource(a_type, a_actorId, ref a_easySources);
        }

        // How many more of the resource fit into the storage (0 when it does not accept it or has no item size).
        [Restores(SU, "CalculateStorageCapacity")]
        public static int CalculateStorageCapacity(ItemActorType a_resource, int a_actorId) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return 0;
            if (!storage.CanAdd(a_resource, out _, false)) return 0;
            if (!a_resource.HasModule(out ItemSizeModule size)) return 0;
            return storage.StoredItems.GetCanFitCount(ItemSizeModule.__f_m_itemSize(size).m_itemSize);
        }

        [Restores(SU, "CalculateStorageCapacity")]
        public static void CalculateStorageCapacity(HashSet<int> a_dirtyStorage, HashSet<ItemActorType> a_resourceList,
            HashSet<int> a_storageList, ref Dictionary<ItemActorType, Dictionary<int, int>> a_dictionary) {
            foreach (int id in a_dirtyStorage) {
                foreach (KeyValuePair<ItemActorType, Dictionary<int, int>> entry in a_dictionary) entry.Value.Remove(id);
                if (!a_storageList.Contains(id)) continue;
                AddCapacities(a_resourceList, id, id, a_dictionary);
            }
        }

        // Makers are keyed by maker id but measured on their input storage.
        [Restores(SU, "CalculateStorageCapacity")]
        public static void CalculateStorageCapacity(HashSet<int> a_dirtyStorage, HashSet<ItemActorType> a_resourceList,
            Dictionary<int, MakerModule.Ref> a_makersList, ref Dictionary<ItemActorType, Dictionary<int, int>> a_dictionary) {
            foreach (int id in a_dirtyStorage) {
                foreach (KeyValuePair<ItemActorType, Dictionary<int, int>> entry in a_dictionary) entry.Value.Remove(id);
                if (!a_makersList.TryGetValue(id, out MakerModule.Ref maker)) continue;
                AddCapacities(a_resourceList, id, maker.InputId, a_dictionary);
            }
        }

        static void AddCapacities(HashSet<ItemActorType> a_resources, int a_key, int a_storage,
            Dictionary<ItemActorType, Dictionary<int, int>> a_dictionary) {
            foreach (ItemActorType resource in a_resources) {
                int capacity = StorageUtils.CalculateStorageCapacity(resource, a_storage);
                if (capacity <= 0) continue;
                a_dictionary.TryAdd(resource, new Dictionary<int, int>());
                a_dictionary[resource].TryAdd(a_key, capacity);
            }
        }

        // ---- BestStorageSort: most free locked space first, then nearest ----

        [Restores(BS, ".ctor")]
        public static void BestSort_Ctor(BestStorageSort self) {
            BestStorageSort.__f_m_quickDistances(self) = new Dictionary<int, float>();
            BestStorageSort.__f_m_lockedCapacities(self) = new Dictionary<int, int>();
        }

        [Restores(BS, "SortByDistance")]
        public static void BestSort_SortByDistance(BestStorageSort self, int a_agent, ref List<int> a_list) {
            Dictionary<int, float> distances = BestStorageSort.__f_m_quickDistances(self);
            distances.Clear();
            PosC.LevelPosition agentPos = LevelPos(a_agent);
            foreach (int id in a_list)
                if (TryDistance(id, agentPos, out int distance)) distances.Add(id, distance);
            a_list.Sort(self.DoSortByDistance);
        }

        [Restores(BS, "DoSortByDistance")]
        public static int BestSort_DoSortByDistance(BestStorageSort self, int a, int b) =>
            Distance(BestStorageSort.__f_m_quickDistances(self), a).CompareTo(Distance(BestStorageSort.__f_m_quickDistances(self), b));

        [Restores(BS, "Sort")]
        public static void BestSort_Sort(BestStorageSort self, ItemActorType a_item, int a_agent, ref List<int> a_list) {
            Dictionary<int, float> distances = BestStorageSort.__f_m_quickDistances(self);
            Dictionary<int, int> capacities = BestStorageSort.__f_m_lockedCapacities(self);
            distances.Clear();
            capacities.Clear();
            PosC.LevelPosition agentPos = LevelPos(a_agent);
            foreach (int id in a_list) {
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (TryDistance(id, agentPos, out int distance)) distances.Add(id, distance);
                if (storage.IsLockedToItem(a_item)) capacities[id] = StorageUtils.GetAvailableLockedCapacity(ref storage, a_item);
            }
            a_list.Sort(self.DoSort);
        }

        [Restores(BS, "DoSort")]
        public static int BestSort_DoSort(BestStorageSort self, int a, int b) {
            Dictionary<int, int> capacities = BestStorageSort.__f_m_lockedCapacities(self);
            int capacityA = capacities.TryGetValue(a, out int ca) ? ca : -1;
            int capacityB = capacities.TryGetValue(b, out int cb) ? cb : -1;
            if (capacityB < capacityA) return -1;
            if (capacityB > capacityA) return 1;
            Dictionary<int, float> distances = BestStorageSort.__f_m_quickDistances(self);
            return Distance(distances, a).CompareTo(Distance(distances, b));
        }

        static float Distance(Dictionary<int, float> a_distances, int a_id) =>
            a_distances.TryGetValue(a_id, out float distance) ? distance : float.PositiveInfinity;

        // ---- EasySourceSort: nearest first ----

        [Restores(ES, "SortSource")]
        public static void EasySort_SortSource(EasySourceSort self, ItemActorType a_type, int a_agent, ref List<int> a_sortedList) {
            Dictionary<int, float> distances = EasySourceSort.__f_m_quickDistances(self);
            distances.Clear();
            PosC.LevelPosition agentPos = LevelPos(a_agent);
            foreach (int id in a_sortedList)
                if (TryDistance(id, agentPos, out int distance)) distances.Add(id, distance);
            a_sortedList.Sort(self.DoSort);
        }

        [Restores(ES, "DoSort")]
        public static int EasySort_DoSort(EasySourceSort self, int a, int b) =>
            Distance(EasySourceSort.__f_m_quickDistances(self), a).CompareTo(Distance(EasySourceSort.__f_m_quickDistances(self), b));
    }
}
