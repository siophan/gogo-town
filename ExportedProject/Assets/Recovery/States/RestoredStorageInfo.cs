using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Assets;
using UnityEngine.Pool;
using Core.Data;
using Core.InputOutput;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using DataSource = Core.InputOutput.InputOutputSO.DataSource;
using IOInstance = Core.InputOutput.InputOutputSO.Instance;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // InputOutputSO data sources (ISIL Core/InputOutput/InputOutputSO_NestedType_*.txt, StorageInfoData.txt).
    // StorageInfoData caches which storages hold which items; the Manage menu's storage rows read their quantities
    // from it (GetQuantities). DataSource vslots: 4 HasUpdate, 5 TimeBetweenUpdates, 6 BuildAll, 7 Dispose,
    // 8 RegisterEvents, 9 DeregisterEvents, 10 OnActorCreated, 11 OnActorDestroyed, 12 DoLateUpdateInternal.
    public static class RestoredStorageInfo {
        const string DS = "Core.InputOutput.InputOutputSO/DataSource";
        const string IN = "Core.InputOutput.InputOutputSO/Instance";
        const string SI = "Core.InputOutput.StorageInfoData";
        const string SC = "Core.Actors.Modules.Interaction.StorageModule/Component";
        const string IH = "Core.Actors.Modules.Inventories.InventoryModuleHelper";

        // ---------------- DataSource ----------------
        [Restores(DS, ".ctor")]
        public static void DataSource_Ctor(DataSource self, IOInstance a_parent) {
            DataSource.__bf_TimeBetweenUpdates(self) = 1f;
            DataSource.__bf_Parent(self) = a_parent;
        }

        [Restores(DS, "DoLateUpdate")]
        public static void DataSource_DoLateUpdate(DataSource self, float a_deltaTime) {
            float left = self.TimeUntilUpdate - a_deltaTime;
            self.TimeUntilUpdate = left;
            if (0f < left) return;
            self.TimeUntilUpdate = self.TimeBetweenUpdates;
            self.DoLateUpdateInternal();
        }

        // ---------------- InputOutputSO.Instance ----------------
        [Restores(IN, ".ctor")]
        public static void Instance_Ctor(IOInstance self) {
            IOInstance.__f_m_dataSources(self) = new List<DataSource>();
        }

        [Restores(IN, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(IOInstance self) {
            IOInstance.__f_m_inputOutputData(self) = new InputOutputData(self);
            IOInstance.__f_m_storageData(self) = new StorageInfoData(self);
            IOInstance.__f_m_desirePropData(self) = new DesirePropInfoData(self);
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            actors.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
            actors.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            self.InitDataSource(IOInstance.__f_m_storageData(self));
            self.InitDataSource(IOInstance.__f_m_inputOutputData(self));
            self.InitDataSource(IOInstance.__f_m_desirePropData(self));
            SingletonManager<UpdateManager>.Instance.m_updateables.Add(self);
        }

        [Restores(IN, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(IOInstance self) {
            List<DataSource> sources = IOInstance.__f_m_dataSources(self);
            foreach (DataSource source in sources) {
                source.DeregisterEvents();
                source.Dispose();
            }
            sources.Clear();
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            actors.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
            actors.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroyed);
            SingletonManager<UpdateManager>.Instance.m_updateables.Remove(self);
        }

        [Restores(IN, "OnGameStart")]
        public static void Instance_OnGameStart(IOInstance self) => self.BuildAll(true);

        // Data sources only tick once the runtime is Ready.
        [Restores(IN, "DoLateUpdate")]
        public static void Instance_DoLateUpdate(IOInstance self, float a_deltaTime) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) return;
            foreach (DataSource source in IOInstance.__f_m_dataSources(self))
                if (source.HasUpdate) source.DoLateUpdate(a_deltaTime);
        }

        [Restores(IN, "InitDataSource")]
        public static void Instance_InitDataSource(IOInstance self, DataSource a_source) {
            a_source.RegisterEvents();
            IOInstance.__f_m_dataSources(self).Add(a_source);
        }

        [Restores(IN, "DisposeDataSource")]
        public static void Instance_DisposeDataSource(IOInstance self, DataSource a_source) {
            if (a_source == null) return;
            a_source.DeregisterEvents();
            a_source.Dispose();
        }

        [Restores(IN, "BuildAll")]
        public static void Instance_BuildAll(IOInstance self, bool a_clear) {
            foreach (DataSource source in IOInstance.__f_m_dataSources(self)) source.BuildAll(a_clear);
        }

        // Only props, agents, vehicles and modules can carry storage.
        [Restores(IN, "EVENT_OnActorCreated")]
        public static void Instance_EVENT_OnActorCreated(IOInstance self, Actor a_actor) {
            ActorType type = Actor.__f_m_actorType(a_actor);
            if (!(type is PropActorType || type is AgentActorType || type is VehicleActorType || type is ModuleActorType)) return;
            foreach (DataSource source in IOInstance.__f_m_dataSources(self)) source.OnActorCreated(a_actor.Id);
        }

        [Restores(IN, "EVENT_OnActorDestroyed")]
        public static void Instance_EVENT_OnActorDestroyed(IOInstance self, int a_actorId) {
            foreach (DataSource source in IOInstance.__f_m_dataSources(self)) source.OnActorDestroyed(a_actorId);
        }

        // ---------------- StorageInfoData ----------------
        // Placeholder constructors chain to the base with default args, so redo the DataSource work here.
        [Restores(SI, ".ctor")]
        public static void Storage_Ctor(StorageInfoData self, IOInstance a_parent) {
            DataSource_Ctor(self, a_parent);
            self.LockedStorageQuantities = new Dictionary<int, Dictionary<ItemActorType, int>>();
            self.StorageToItemCache = new Dictionary<int, HashSet<ItemActorType>>();
            self.ItemToStorageCache = new Dictionary<ItemActorType, HashSet<int>>();
            self.ItemToStorageCacheCourier = new Dictionary<ItemActorType, HashSet<int>>();
            StorageInfoData.__f_m_allowedItemCache(self) = new Dictionary<int, Dictionary<ItemActorType, bool>>();
            self.WorkerStorage = new HashSet<int>();
            self.TrackedStorage = new HashSet<int>();
            self.ItemSizes = new List<Vector3Int>();
        }

        [Restores(SI, ".cctor")]
        public static void Storage_Cctor() => StorageInfoData.OnItemUpdated = new Callback<ItemActorType>();

        [Restores(SI, "Dispose")]
        public static void Storage_Dispose(StorageInfoData self) {
            self.TrackedStorage.Clear();
            self.StorageToItemCache.Clear();
            self.LockedStorageQuantities.Clear();
            self.ItemToStorageCache.Clear();
            self.ItemToStorageCacheCourier.Clear();
            self.WorkerStorage.Clear();
            StorageInfoData.__f_m_allowedItemCache(self).Clear();
            self.ItemSizes.Clear();
        }

        [Restores(SI, "RegisterEvents")]
        public static void Storage_RegisterEvents(StorageInfoData self) {
            ComponentManager.Instance.Events.AddEventListener<StorageC>(self.EVENT_OnStorageChanged);
            ComponentManager.Instance.Events.AddEventListener<PermissionsModule.Component>(self.EVENT_OnPermissionsChanged);
        }

        [Restores(SI, "DeregisterEvents")]
        public static void Storage_DeregisterEvents(StorageInfoData self) {
            ComponentManager.Instance.Events.RemoveEventListener<StorageC>(self.EVENT_OnStorageChanged);
            ComponentManager.Instance.Events.RemoveEventListener<PermissionsModule.Component>(self.EVENT_OnPermissionsChanged);
        }

        [Restores(SI, "BuildAll")]
        public static void Storage_BuildAll(StorageInfoData self, bool a_clear) {
            if (a_clear) self.Dispose();
            self.CacheItemSizes();
            using (ThreadSafeListPool<int>.Get(out List<int> storages)) {
                StorageC.Components.GetActors(storages);
                foreach (int id in storages) self.TryAdd(id);
            }
        }

        [Restores(SI, "CacheItemSizes")]
        public static void Storage_CacheItemSizes(StorageInfoData self) {
            self.ItemSizes.Clear();
            foreach (ItemSize size in AssetManager.Instance.GetAssetsOfType<ItemSize>())
                self.ItemSizes.Add(size.m_itemSize);
        }

        [Restores(SI, "OnActorCreated")]
        public static void Storage_OnActorCreated(StorageInfoData self, int a_actorId) {
            if (!self.TrackedStorage.Contains(a_actorId)) self.TryAdd(a_actorId);
        }

        [Restores(SI, "OnActorDestroyed")]
        public static void Storage_OnActorDestroyed(StorageInfoData self, int a_actorId) {
            self.TrackedStorage.Remove(a_actorId);
            self.WorkerStorage.Remove(a_actorId);
            StorageInfoData.__f_m_allowedItemCache(self).Remove(a_actorId);
            if (self.StorageToItemCache.TryGetValue(a_actorId, out HashSet<ItemActorType> items))
                foreach (ItemActorType item in items) self.RemoveFromItemToStorage(item, a_actorId);
            self.StorageToItemCache.Remove(a_actorId);
        }

        [Restores(SI, "EVENT_OnPermissionsChanged")]
        public static void Storage_EVENT_OnPermissionsChanged(StorageInfoData self, int a_actorId) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return;
            if (!self.TrackedStorage.Contains(a_actorId)) return;
            if (self.IsWorkerStorage(storage)) self.WorkerStorage.Add(a_actorId);
            else self.WorkerStorage.Remove(a_actorId);
        }

        // Drops cached item types the storage no longer holds, then re-reads its contents.
        [Restores(SI, "EVENT_OnStorageChanged")]
        public static void Storage_EVENT_OnStorageChanged(StorageInfoData self, int a_actorId) {
            if (!self.TrackedStorage.Contains(a_actorId)) {
                self.TryAdd(a_actorId);
                return;
            }
            StorageC storage = StorageC.Components.Get(a_actorId);
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> previous)) {
                if (self.StorageToItemCache.TryGetValue(a_actorId, out HashSet<ItemActorType> cached)) {
                    previous.AddAll(cached);
                    foreach (ItemActorType item in previous) {
                        // Native dereferences StoredItems unconditionally; a storage without one counts as empty.
                        if (storage.StoredItems != null && storage.StoredItems.GetQuantity(item) > 0) continue;
                        cached.Remove(item);
                        self.RemoveFromItemToStorage(item, a_actorId);
                    }
                }
                self.UpdateStorage(storage);
            }
        }

        [Restores(SI, "RemoveFromItemToStorage")]
        public static void Storage_RemoveFromItemToStorage(StorageInfoData self, ItemActorType a_item, int a_actorId) {
            self.ItemToStorageCache.TryGetValue(a_item, out HashSet<int> storages);
            storages?.Remove(a_actorId);
            self.ItemToStorageCacheCourier.TryRemove(a_item, a_actorId);
        }

        [Restores(SI, "TryAdd")]
        public static void Storage_TryAdd(StorageInfoData self, int a_actorId) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return;
            if (!self.TrackedStorage.Contains(a_actorId)) {
                self.TrackedStorage.Add(a_actorId);
                if (self.IsWorkerStorage(storage)) self.WorkerStorage.Add(a_actorId);
            }
            self.UpdateStorage(storage);
        }

        // Indexes every stored item actor by type; storages couriers may withdraw from also go into the courier cache.
        [Restores(SI, "UpdateStorage")]
        public static void Storage_UpdateStorage(StorageInfoData self, StorageC a_storage) {
            if (a_storage.StoredItems == null) return;
            GlobalVariableManager.TryGet(out GlobalVars_Permissions permissions);
            int storageId = a_storage.ActorId;
            foreach (int itemId in a_storage.StoredItems.Values) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is ItemActorType type)) continue;
                self.StorageToItemCache.TryAdd(storageId, new HashSet<ItemActorType>());
                self.StorageToItemCache[storageId].Add(type);
                self.ItemToStorageCache.CreateAndAdd(type, storageId);
                if (StorageC.Components.TryGet(storageId, out StorageC current) && current.CanWithdraw(permissions.CourierPermission))
                    self.ItemToStorageCacheCourier.CreateAndAdd(type, storageId);
            }
            self.TryUpdateLockedQuantities(a_storage);
            StorageInfoData.__f_m_allowedItemCache(self).Remove(storageId);
        }

        // Recomputes how many of each locked item type fit, when the lock list changed.
        [Restores(SI, "TryUpdateLockedQuantities")]
        public static void Storage_TryUpdateLockedQuantities(StorageInfoData self, StorageC a_storage) {
            int storageId = a_storage.ActorId;
            if (!a_storage.IsLockedToAnyItem()) {
                self.LockedStorageQuantities.Remove(storageId);
                return;
            }
            self.LockedStorageQuantities.TryAdd(storageId, new Dictionary<ItemActorType, int>());
            Dictionary<ItemActorType, int> data = self.LockedStorageQuantities[storageId];
            IEnumerable<ItemActorType> current = data.Keys;
            bool changed = StorageModule.__f_m_storageType(a_storage.Source) == StorageModule.EStorageType.SpecificItems
                ? ListExtensions.GetChanges<ActorType>(StorageModule.__f_m_allowedItems(a_storage.Source).Actors, current, out _, out _)
                : ListExtensions.GetChanges(a_storage.LockedItems, current, out _, out _);
            if (!changed) return;
            data.Clear();
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> allowed)) {
                if (a_storage.TryGetAllowedItems(ref allowed, out bool _, true))
                    StorageUtils.CalculateOptimalLockedStorage(a_storage.StoredItems.Size, allowed, ref data);
            }
        }

        // Worker storage: a home/job agent's own storage, one couriers may withdraw from, or a recipe input/output.
        [Restores(SI, "IsWorkerStorage")]
        public static bool Storage_IsWorkerStorage(StorageInfoData self, StorageC a_storage) {
            GlobalVars_Permissions permissions = GlobalVariableManager.Get<GlobalVars_Permissions>();
            int root = Actor.GetRootActor(a_storage.ActorId);
            if (SingletonManager<ActorManager>.Instance.GetActorType(root) is AgentActorType &&
                PermissionsModule.Component.Components.TryGet(root, out PermissionsModule.Component perms) &&
                perms.HasPermission(permissions.WorkCategory))
                return true;
            PermissionsGroupDef withdraw = StorageModule.__f_m_allowedToWithdraw(a_storage.Source);
            if (withdraw != null && withdraw.CheckPermissions(permissions.CourierPermission)) return true;
            if (InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(a_storage.ActorId, out _)) return true;
            return InventoryModuleHelper.IsOutputStorage(a_storage);
        }

        // Total quantity over every storage caching the item; a_workerQuantity counts only worker storages.
        [Restores(SI, "GetQuantities")]
        public static int Storage_GetQuantities(StorageInfoData self, ItemActorType a_item, out int a_workerQuantity) {
            a_workerQuantity = 0;
            if (!self.ItemToStorageCache.TryGetValue(a_item, out HashSet<int> storages)) return 0;
            int total = 0;
            foreach (int id in storages) {
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                int quantity = storage.StoredItems.GetQuantity(a_item);
                total += quantity;
                if (self.WorkerStorage.Contains(id)) a_workerQuantity += quantity;
            }
            return total;
        }

        // Quantity held by the given storages that accept the item; a_totalCapacity sums how many more would fit.
        [Restores(SI, "GetQuantities")]
        public static int Storage_GetQuantities(StorageInfoData self, ItemActorType a_item, HashSet<int> a_storageToCheck, out int a_totalCapacity) {
            a_totalCapacity = 0;
            // Native dereferences the item's ItemSizeModule unconditionally; without one there is nothing to count.
            ItemSize itemSize = ItemSizeOf(a_item);
            if (itemSize == null || a_storageToCheck == null) return 0;
            Vector3Int size = itemSize.m_itemSize;
            int total = 0;
            foreach (int id in a_storageToCheck) {
                if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                if (!storage.CanAdd(a_item, out _, false)) continue;
                total += storage.StoredItems.GetQuantity(a_item);
                a_totalCapacity += storage.StoredItems.GetCanFitCount(size);
            }
            return total;
        }

        static ItemSize ItemSizeOf(ItemActorType a_item) {
            ItemSizeModule module = a_item?.GetModule<ItemSizeModule>();
            return module == null ? null : ItemSizeModule.__f_m_itemSize(module);
        }

        [Restores(SI, "IsItemAllowedInStorage")]
        public static bool Storage_IsItemAllowedInStorage(StorageInfoData self, ItemActorType a_itemType, int a_storageId) {
            if (!StorageC.Components.TryGet(a_storageId, out StorageC storage)) return false;
            Dictionary<int, Dictionary<ItemActorType, bool>> cache = StorageInfoData.__f_m_allowedItemCache(self);
            if (!cache.ContainsKey(a_storageId)) cache[a_storageId] = new Dictionary<ItemActorType, bool>();
            if (cache[a_storageId].TryGetValue(a_itemType, out bool allowed)) return allowed;
            allowed = storage.CanAdd(a_itemType, out _, false);
            cache[a_storageId][a_itemType] = allowed;
            return allowed;
        }

        // ---------------- StorageModule.Component ----------------
        [Restores(SC, "CanWithdraw")]
        public static bool Component_CanWithdraw(ref StorageC self, PermissionsDef a_permissionDef) {
            PermissionsGroupDef withdraw = StorageModule.__f_m_allowedToWithdraw(self.Source);
            return withdraw != null && withdraw.CheckPermissions(a_permissionDef);
        }

        [Restores(SC, "IsLockedToAnyItem")]
        public static bool Component_IsLockedToAnyItem(ref StorageC self) {
            StorageModule source = self.Source;
            if (StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.Anything && StorageModule.__f_m_canLock(source) &&
                self.LockedItems != null && self.LockedItems.Count > 0)
                return true;
            return StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.SpecificItems;
        }

        // ---------------- InventoryModuleHelper ----------------
        // The storage is the input storage of its own (or its parent's) recipe inventory.
        [Restores(IH, "TryGetRecipeInventoryFromInputStorage")]
        public static bool Helper_TryGetRecipeInventoryFromInputStorage(int a_ownerId, out InventoryModuleBase<Recipe>.Component a_component) {
            if (InventoryModuleBase<Recipe>.Components.TryGet(a_ownerId, out a_component)) return true;
            int parent = Actor.GetParentActor(a_ownerId);
            if (parent == -1 || parent == a_ownerId) return false;
            if (!InventoryModuleBase<Recipe>.Components.TryGet(parent, out a_component)) return false;
            Actor input = a_component.GetInputStorage();
            return input != null && input.Id == a_ownerId;
        }

        [Restores(IH, "IsOutputStorage")]
        public static bool Helper_IsOutputStorage(StorageC a_storageC) {
            int id = a_storageC.ActorId;
            if (InventoryModuleBase<Recipe>.Components.TryGet(id, out InventoryModuleBase<Recipe>.Component inventory)) return true;
            int parent = Actor.GetParentActor(id);
            if (parent == -1 || parent == id) return false;
            if (!InventoryModuleBase<Recipe>.Components.TryGet(parent, out inventory)) return false;
            Actor output = inventory.GetOutputStorage();
            return output != null && output.Id == id;
        }
    }
}
