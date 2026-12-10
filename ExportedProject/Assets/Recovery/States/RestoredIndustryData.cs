using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Makers;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Calendar;
using Core.GameData;
using Core.Grids;
using Core.InputOutput;
using Core.Managers;
using Core.NPC.Traits;
using Core.Recipes;
using Core.Serialization;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine;
using ID_ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;
using ID_ActionLogic = Core.Actors.Actions.ActionDef.ActionLogic;
using ID_Collection = Core.Actors.Actions.PotentialAction.Collection;
using ID_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using ID_Instance = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance;
using ID_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using ID_MapC = Core.Actors.Modules.ActionMapModule.Component;
using ID_PosC = Core.Actors.Modules.PositionModule.Component;
using ID_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using ID_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // Industry worker data (ISIL WorkerData.txt, IndustryWorkComponent.txt, IndustryWorkExtensions.txt,
    // ScheduleSystemUtils.txt, IndustryWorkScheduleManager.txt).
    //
    // WorkerData is the per-worker cache an IndustryWorkScheduleManager.Instance keeps in RuntimeWorkerData: which of the
    // zone's makers / storages / auto foragers this worker can reach and has not recently failed on (Populate), plus the
    // "does the item still fit somewhere" queries the schedule manager modules ask before sending the worker to collect.
    // IndustryWorkComponent remembers what the worker was last sent to do (task + recipe + item); IndustryWorkExtensions
    // uses it so that two workers do not both go for the same pick-up / deposit when only one of them can finish it.
    public static class RestoredIndustryData {
        const string WD = "Core.Actors.Actions.Scheduling.WorkerData";
        const string IWC = "Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent";
        const string IWE = "Core.Actors.Actions.Scheduling.IndustryWorkExtensions";
        const string SSU = "Core.Actors.Actions.Scheduling.ScheduleSystemUtils";
        const string IWSM = "Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ================================================================ WorkerData

        [Restores(WD, ".cctor")]
        public static void WorkerData_Cctor() {
            WorkerData.__f_s_canAdd() = new ProfilerMarker("WorkerData.CanAdd");
            WorkerData.__f_s_CanFitInZone() = new ProfilerMarker("WorkerData.CanFitInZone");
            WorkerData.__f_s_CanFitInMaker() = new ProfilerMarker("WorkerData.CanFitInMaker");
            WorkerData.__f_s_CanFitInStorage() = new ProfilerMarker("WorkerData.CanFitInStorage");
        }

        [Restores(WD, ".ctor")]
        public static void WorkerData_Ctor(WorkerData self, int a_actorId) {
            self.AutoForagers = new HashSet<int>();
            self.DepositMakers = new Dictionary<int, MakerModule.Ref>();
            self.CanDepositStorage = new HashSet<int>();
            self.WithdrawMakers = new Dictionary<int, MakerModule.Ref>();
            self.CanWithdrawStorage = new HashSet<int>();
            WorkerData.__f_m_canAdd(self) = new Dictionary<int, Dictionary<ItemActorType, bool>>();
            self.ActorId = a_actorId;
        }

        // IsPopulated is left as it is: only Populate sets it.
        [Restores(WD, "Clear")]
        public static void WorkerData_Clear(WorkerData self) {
            self.DepositMakers.Clear();
            self.WithdrawMakers.Clear();
            self.AutoForagers.Clear();
            self.CanDepositStorage.Clear();
            self.CanWithdrawStorage.Clear();
            foreach (Dictionary<ItemActorType, bool> canAdd in WorkerData.__f_m_canAdd(self).Values) canAdd.Clear();
        }

        [Restores(WD, "Populate")]
        public static void WorkerData_Populate(WorkerData self, CalendarTime a_time, ref ID_ScheduleC a_scheduleC, ID_Instance a_instance) {
            self.Clear();
            self.FilterMakers(a_time, ref a_scheduleC, a_instance);
            self.FilterActors(a_time, ref a_scheduleC, a_instance.AutoForagers, ref self.AutoForagers);
            self.FilterActors(a_time, ref a_scheduleC, a_instance.m_canDepositStorage, ref self.CanDepositStorage);
            self.FilterActors(a_time, ref a_scheduleC, a_instance.m_canWithdrawStorage, ref self.CanWithdrawStorage);
            self.IsPopulated = true;
        }

        // Every reachable maker goes into WithdrawMakers; DepositMakers only gets those nobody else is already filling.
        [Restores(WD, "FilterMakers")]
        public static void WorkerData_FilterMakers(WorkerData self, CalendarTime a_time, ref ID_ScheduleC a_scheduleC, ID_Instance a_instance) {
            foreach (KeyValuePair<int, MakerModule.Ref> maker in a_instance.m_makers) {
                if (self.ShouldIgnore(maker.Key, ref a_scheduleC, a_time)) continue;
                if (self.ShouldIgnore(maker.Value.InputId, ref a_scheduleC, a_time)) continue;
                if (self.ShouldIgnore(maker.Value.OutputId, ref a_scheduleC, a_time)) continue;
                if (IndustryWorkExtensions.CanPerform(a_instance, self.ActorId, maker.Key, GlobalVars_Actions.Instance.Archetype_ItemPlace))
                    self.DepositMakers.Add(maker.Key, maker.Value);
                self.WithdrawMakers.Add(maker.Key, maker.Value);
            }
        }

        [Restores(WD, "FilterActors")]
        public static void WorkerData_FilterActors(WorkerData self, CalendarTime a_time, ref ID_ScheduleC a_scheduleC, IEnumerable<int> a_source, ref HashSet<int> a_destination) {
            foreach (int actorId in a_source) {
                if (self.ShouldIgnore(actorId, ref a_scheduleC, a_time)) continue;
                a_destination.Add(actorId);
            }
        }

        [Restores(WD, "CanCollectAndStoreItem")]
        public static bool WorkerData_CanCollectAndStoreItem(WorkerData self, ItemActorType a_itemType, ref ID_ScheduleC a_scheduleC, CalendarTime a_time) => false;

        [Restores(WD, "CanPath")]
        public static bool WorkerData_CanPath(WorkerData self, int a_agentId, int a_storageId) {
            ID_PosC agentPos = ID_PosC.Components.Get(a_agentId);
            ID_PosC storagePos = ID_PosC.Components.Get(a_storageId);
            ID_LevelPosition from = ID_PosC.__f_m_levelPosition(ref agentPos);
            ID_LevelPosition to = ID_PosC.__f_m_levelPosition(ref storagePos);
            return SingletonManager<GridManager>.Instance.CanPathTo(ref from, ref to, 1, 1, out int _);
        }

        // True as soon as the makers' input storages together hold room for MORE than a_value items.
        [Restores(WD, "HasCapacity")]
        public static bool WorkerData_HasCapacity(WorkerData self, ItemActorType a_item, Vector3Int a_itemSize, Dictionary<int, MakerModule.Ref> a_storageCache, int a_value) {
            foreach (KeyValuePair<int, MakerModule.Ref> maker in a_storageCache) {
                a_value -= self.GetCanFitCount(maker.Value.InputId, a_item, a_itemSize);
                if (a_value < 0) return true;
            }
            return a_value < 0;
        }

        [Restores(WD, "HasCapacity")]
        public static bool WorkerData_HasCapacity(WorkerData self, ItemActorType a_item, Vector3Int a_itemSize, HashSet<int> a_storageCache, int a_value) {
            foreach (int storageId in a_storageCache) {
                a_value -= self.GetCanFitCount(storageId, a_item, a_itemSize);
                if (a_value < 0) return true;
            }
            return a_value < 0;
        }

        // StorageModule.Component.CanAdd(item) per storage, cached until the next Clear.
        [Restores(WD, "CanAdd")]
        public static bool WorkerData_CanAdd(WorkerData self, int a_storageId, ItemActorType a_item) {
            using (WorkerData.__f_s_canAdd().Auto()) {
                if (!ID_StorageC.Components.TryGet(a_storageId, out ID_StorageC storageC)) return false;
                WorkerData.__f_m_canAdd(self).TryAdd(a_storageId, new Dictionary<ItemActorType, bool>());
                if (WorkerData.__f_m_canAdd(self)[a_storageId].TryGetValue(a_item, out bool cached)) return cached;
                bool canAdd = storageC.CanAdd(a_item, out _, true);
                WorkerData.__f_m_canAdd(self)[a_storageId][a_item] = canAdd;
                return canAdd;
            }
        }

        [Restores(WD, "GetCanFitCount")]
        public static int WorkerData_GetCanFitCount(WorkerData self, int a_storageId, ItemActorType a_item, Vector3Int a_itemSize) {
            if (!self.CanAdd(a_storageId, a_item)) return 0;
            if (!ID_StorageC.Components.TryGet(a_storageId, out ID_StorageC storageC)) return 0;
            return storageC.StoredItems.GetCanFitCount(a_itemSize);
        }

        // Limits a_quantity to what the worker's backpack takes and to what the zone can still store once everything the
        // workers already carry (and this worker's own stock of the item) has been put away. 0 when nothing fits.
        [Restores(WD, "ClampCanFit")]
        public static void WorkerData_ClampCanFit(WorkerData self, ID_Instance a_instance, ItemActorType a_item, ref int a_quantity, bool a_checkDepositMakers) {
            if (!a_item.HasModule(out ItemSizeModule sizeModule)) {
                a_quantity = 0;
                return;
            }
            ID_StorageC backpack = ID_StorageC.Components.Get(self.ActorId);
            if (!backpack.CanAdd(a_item, out _, true)) {
                a_quantity = 0;
                return;
            }
            Vector3Int size = ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize;
            int backpackFit = backpack.StoredItems.GetCanFitCount(size);
            int held = backpack.StoredItems.GetQuantity(a_item);
            if (backpackFit < a_quantity && backpackFit >= 0) a_quantity = backpackFit;
            int capacity = 0;
            int carried = a_instance.GetWorkerQuantity(a_item, self.ActorId);
            foreach (int storageId in self.CanDepositStorage) capacity += self.GetCanFitCount(storageId, a_item, size);
            if (a_checkDepositMakers) {
                foreach (KeyValuePair<int, MakerModule.Ref> maker in self.DepositMakers) capacity += self.GetCanFitCount(maker.Value.InputId, a_item, size);
            }
            capacity -= carried;
            capacity -= held;
            if (capacity < 0) {
                a_quantity = 0;
                return;
            }
            if (a_quantity > capacity) a_quantity = capacity;
        }

        [Restores(WD, "CanFitInZone")]
        public static bool WorkerData_CanFitInZone(WorkerData self, ID_Instance a_instance, ItemActorType a_item, bool a_checkDepositMakers) {
            using (WorkerData.__f_s_CanFitInZone().Auto()) {
                ID_StorageC backpack = ID_StorageC.Components.Get(self.ActorId);
                if (!backpack.CanAdd(a_item, out _, true)) return false;
                if (!a_item.HasModule(out ItemSizeModule sizeModule)) return false;
                Vector3Int size = ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize;
                int carried = a_instance.GetWorkerQuantity(a_item, -1);
                if (self.HasCapacity(a_item, size, self.CanDepositStorage, carried)) return true;
                if (!a_checkDepositMakers) return false;
                return self.HasCapacity(a_item, size, self.DepositMakers, carried);
            }
        }

        [Restores(WD, "CanFitInDepositMaker")]
        public static bool WorkerData_CanFitInDepositMaker(WorkerData self, ID_Instance a_instance, ItemActorType a_item) {
            using (WorkerData.__f_s_CanFitInMaker().Auto()) {
                ID_StorageC backpack = ID_StorageC.Components.Get(self.ActorId);
                if (!backpack.CanAdd(a_item, out _, true)) return false;
                if (!a_item.HasModule(out ItemSizeModule sizeModule)) return false;
                Vector3Int size = ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize;
                int carried = a_instance.GetWorkerQuantity(a_item, -1);
                return self.HasCapacity(a_item, size, self.DepositMakers, carried);
            }
        }

        [Restores(WD, "CanFitInStorage")]
        public static bool WorkerData_CanFitInStorage(WorkerData self, ID_Instance a_instance, ItemActorType a_item) {
            using (WorkerData.__f_s_CanFitInStorage().Auto()) {
                ID_StorageC backpack = ID_StorageC.Components.Get(self.ActorId);
                if (!backpack.CanAdd(a_item, out _, true)) return false;
                if (!a_item.HasModule(out ItemSizeModule sizeModule)) return false;
                Vector3Int size = ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize;
                int carried = a_instance.GetWorkerQuantity(a_item, -1);
                return self.HasCapacity(a_item, size, self.CanDepositStorage, carried);
            }
        }

        // One entry per carried item (not per type), most wanted first.
        [Restores(WD, "GetBackpackContentsByDemand")]
        public static void WorkerData_GetBackpackContentsByDemand(WorkerData self, ID_Instance a_instance, ref List<ItemActorType> a_items) {
            ID_StorageC backpack = ID_StorageC.Components.Get(self.ActorId);
            foreach (int itemId in backpack.StoredItems.Values) {
                if (Actors.GetActorType(itemId) is ItemActorType itemType) a_items.Add(itemType);
            }
            a_items.Sort(a_instance.SortByDemand);
        }

        // Unreachable from where the worker stands, or an action on it failed a moment ago.
        [Restores(WD, "ShouldIgnore")]
        public static bool WorkerData_ShouldIgnore(WorkerData self, int a_actorId, ref ID_ScheduleC a_scheduleC, CalendarTime a_time) {
            ID_PosC agentPos = ID_PosC.Components.Get(self.ActorId);
            ID_PosC targetPos = ID_PosC.Components.Get(a_actorId);
            ID_LevelPosition from = ID_PosC.__f_m_levelPosition(ref agentPos);
            ID_LevelPosition to = ID_PosC.__f_m_levelPosition(ref targetPos);
            if (!SingletonManager<GridManager>.Instance.CanPathTo(ref from, ref to, 1, 1, out int _)) return true;
            return a_scheduleC.HasRecentlyFailed(a_actorId, a_time);
        }

        [Restores(WD, "GetValidMakers")]
        public static void WorkerData_GetValidMakers(WorkerData self, bool a_deposit, Recipe a_recipe, ref List<int> a_validMakers, bool a_sorted, bool a_ignoreDisabled) {
            if (!a_recipe) return;
            InputOutputData data = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            if (!data.RecipeList.TryGetValue(a_recipe, out HashSet<int> makers)) return;
            self.GetValidMakers(a_deposit, makers, ref a_validMakers, a_sorted, a_ignoreDisabled);
        }

        [Restores(WD, "GetValidMakers")]
        public static void WorkerData_GetValidMakers(WorkerData self, bool a_deposit, HashSet<int> a_value, ref List<int> a_validMakers, bool a_sorted, bool a_ignoreDisabled) {
            Dictionary<int, MakerModule.Ref> reachable = a_deposit ? self.DepositMakers : self.WithdrawMakers;
            foreach (int makerId in a_value) {
                if (a_ignoreDisabled && ManagedOutputModule.Component.Components.TryGet(makerId, out ManagedOutputModule.Component managedC) && managedC.IsDisabled) continue;
                if (!reachable.ContainsKey(makerId)) continue;
                a_validMakers.Add(makerId);
            }
            if (a_sorted) ActorUtils.SortByDistance(self.ActorId, ref a_validMakers);
        }

        // ================================================================ IndustryWorkComponent

        [Restores(IWC, "Add")]
        public static void Component_Add(ref IndustryWorkComponent self, int a_actorId, bool a_replaceIfExists) =>
            IndustryWorkComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(IWC, "Commit")]
        public static void Component_Commit(ref IndustryWorkComponent self, bool a_triggerChangeEvent) => IndustryWorkComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(IWC, "TryGetInChildren")]
        public static bool Component_TryGetInChildren(ref IndustryWorkComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = IndustryWorkComponent.Components.TryGetInChildren(a_parentId, out IndustryWorkComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(IWC, "Dispose")]
        public static void Component_Dispose(ref IndustryWorkComponent self) => self.Commit(true);

        [Restores(IWC, "Serialize")]
        public static void Component_Serialize(ref IndustryWorkComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(IWC, "SerializeChild")]
        public static void Component_SerializeChild(ref IndustryWorkComponent self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.CurrentTask, ID_ETask.Idle);
            a_serializer.AddSO(14, ref self.TargetRecipe, null);
            a_serializer.AddSO(14, ref self.TargetItem, null);
        }

        [Restores(IWC, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref IndustryWorkComponent self) { }

        [Restores(IWC, "get_IsCollectAction")]
        public static bool Component_get_IsCollectAction(ref IndustryWorkComponent self) {
            switch (self.CurrentTask) {
                case ID_ETask.CollectMakerOutputs:
                case ID_ETask.CollectMakerInputs:
                case ID_ETask.PickUpFromGround:
                case ID_ETask.Forage:
                case ID_ETask.Harvest:
                case ID_ETask.GroundClean:
                    return true;
                default:
                    return false;
            }
        }

        static IndustryWorkComponent GetOrAddWork(int a_actorId) {
            if (!IndustryWorkComponent.Components.Has(a_actorId)) IndustryWorkComponent.Components.Add(a_actorId, default, false, false);
            return IndustryWorkComponent.Components.Get(a_actorId);
        }

        [Restores(IWC, "SetTarget")]
        public static void Component_SetTarget(int a_actorId, ID_ETask a_task, Recipe a_recipe, ItemActorType a_item) {
            IndustryWorkComponent workC = GetOrAddWork(a_actorId);
            workC.CurrentTask = a_task;
            workC.TargetRecipe = a_recipe;
            workC.TargetItem = a_item;
            IndustryWorkComponent.Components.Commit(workC, true);
        }

        // The item of the previous target is kept.
        [Restores(IWC, "SetTarget")]
        public static void Component_SetTarget(int a_actorId, ID_ETask a_task, Recipe a_recipe) {
            IndustryWorkComponent workC = GetOrAddWork(a_actorId);
            workC.CurrentTask = a_task;
            workC.TargetRecipe = a_recipe;
            IndustryWorkComponent.Components.Commit(workC, true);
        }

        // The recipe of the previous target is kept.
        [Restores(IWC, "SetTarget")]
        public static void Component_SetTarget(int a_actorId, ID_ETask a_task, ItemActorType a_item) {
            IndustryWorkComponent workC = GetOrAddWork(a_actorId);
            workC.CurrentTask = a_task;
            workC.TargetItem = a_item;
            IndustryWorkComponent.Components.Commit(workC, true);
        }

        [Restores(IWC, "SetTarget")]
        public static void Component_SetTarget(int a_actorId, ID_ETask a_task) {
            IndustryWorkComponent workC = GetOrAddWork(a_actorId);
            workC.CurrentTask = a_task;
            workC.TargetRecipe = null;
            workC.TargetItem = null;
            IndustryWorkComponent.Components.Commit(workC, true);
        }

        // ================================================================ IndustryWorkExtensions

        [Restores(IWE, "TryExecuteArchetype")]
        public static bool Extensions_TryExecuteArchetype(IScheduleManagerInstance a_source, ActionArchetype a_archetype, int a_actorId, int a_ownerId, CalendarTime a_time,
            ref ID_ScheduleC a_scheduleC, ref ID_MapC a_actionMapC) {
            if (!IndustryWorkExtensions.CanPerform(a_source, a_actorId, a_targetId: a_ownerId, a_archetype)) return false;
            return a_archetype.TryExecute(a_actorId, a_ownerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true);
        }

        // False when another worker of the same manager is already running the same archetype on the target and the
        // target cannot serve both: any archetype other than Idle / PickUp / ItemPlace is exclusive, a loose item can be
        // picked up by one worker only, and storages are shared as long as stock / room lasts (the tally adds up over the
        // other workers).
        [Restores(IWE, "CanPerform")]
        public static bool Extensions_CanPerform(IScheduleManagerInstance a_source, int a_actorId, int a_targetId, ActionArchetype a_archetype) {
            if (!SimSystem<ScheduleSystem.IData>.__f_m_instanceData(ScheduleSystem.Instance).ManagedActors.TryGetValue(a_source, out HashSet<int> workers)) return true;
            int tally = 0;
            foreach (int workerId in workers) {
                if (workerId == a_actorId) continue;
                if (!ID_ScheduleC.Components.TryGet(workerId, out ID_ScheduleC scheduleC)) continue;
                if (scheduleC.ActiveLogicId <= 0) continue;
                if (scheduleC.LastActiveAction.OwnerId != a_targetId) continue;
                if (scheduleC.LastActiveAction.Archetype != a_archetype) continue;
                if (GlobalVars_Actions.Instance.Archetype_Idle == a_archetype) continue;
                if (GlobalVars_Actions.Instance.Archetype_PickUp == a_archetype) {
                    if (Actors.m_actors.TryGetValue(a_targetId, out Actor target) && Actor.__f_m_actorType(target) is ItemActorType && Actor.__f_m_parentId(target) <= 0) return false;
                    if (!IndustryWorkExtensions.CanStillPickUp(a_targetId, workerId, a_actorId, ref tally)) return false;
                    continue;
                }
                if (GlobalVars_Actions.Instance.Archetype_ItemPlace != a_archetype) return false;
                if (!IndustryWorkExtensions.CanStillPlace(a_targetId, workerId, a_actorId, ref tally)) return false;
            }
            return true;
        }

        // a_prevAgent is already on its way to put its a_newAgent.TargetItem stock into a_owner: is there room left for
        // more after that (a_tally = what the earlier workers will bring)?
        [Restores(IWE, "CanStillPlace")]
        public static bool Extensions_CanStillPlace(int a_owner, int a_prevAgent, int a_newAgent, ref int a_tally) {
            if (!IndustryWorkComponent.Components.TryGet(a_prevAgent, out IndustryWorkComponent prevWork)) return true;
            if (!IndustryWorkComponent.Components.TryGet(a_newAgent, out IndustryWorkComponent newWork)) return true;
            if (!newWork.TargetItem) return true;
            if (prevWork.TargetItem != newWork.TargetItem) return true;
            int bringing = ID_StorageC.GetStoredQuantity(a_prevAgent, newWork.TargetItem);
            ItemSizeModule sizeModule = newWork.TargetItem.GetModule<ItemSizeModule>();
            Core.Items.ItemSize itemSize = ItemSizeModule.__f_m_itemSize(sizeModule);
            a_tally += bringing;
            if (!ID_StorageC.Components.TryGet(a_owner, out ID_StorageC storageC)) {
                if (!InventoryModuleHelper.HasInventory(a_owner)) return false;
                int inputId = InventoryModuleHelper.GetInputStorage(a_owner);
                if (!ID_StorageC.Components.TryGet(inputId, out storageC)) return false;
            }
            int canFit = storageC.StoredItems.GetCanFitCount(itemSize.m_itemSize);
            if (canFit == 0) return false;
            return canFit - a_tally > 0;
        }

        // a_prevAgent is already on its way to take a_newAgent.TargetItem out of a_owner: does a_owner hold more of it
        // than the earlier workers can carry away (a_tally)?
        [Restores(IWE, "CanStillPickUp")]
        public static bool Extensions_CanStillPickUp(int a_owner, int a_prevAgent, int a_newAgent, ref int a_tally) {
            if (!IndustryWorkComponent.Components.TryGet(a_prevAgent, out IndustryWorkComponent prevWork)) return true;
            if (!IndustryWorkComponent.Components.TryGet(a_newAgent, out IndustryWorkComponent newWork)) return true;
            if (!newWork.TargetItem) return true;
            if (prevWork.TargetItem != newWork.TargetItem) return true;
            ItemSizeModule sizeModule = newWork.TargetItem.GetModule<ItemSizeModule>();
            Core.Items.ItemSize itemSize = ItemSizeModule.__f_m_itemSize(sizeModule);
            if (!ID_StorageC.Components.TryGet(a_owner, out ID_StorageC storageC)) {
                if (!InventoryModuleHelper.HasInventory(a_owner)) return false;
                int outputId = InventoryModuleHelper.GetOutputStorage(a_owner);
                if (!ID_StorageC.Components.TryGet(outputId, out storageC)) return false;
            }
            int available = storageC.StoredItems.GetQuantity(newWork.TargetItem);
            if (available == 0) return false;
            if (!ID_StorageC.Components.TryGet(a_prevAgent, out ID_StorageC prevBackpack)) return true;
            a_tally += prevBackpack.StoredItems.GetCanFitCount(itemSize.m_itemSize);
            return available > a_tally;
        }

        // ================================================================ ScheduleSystemUtils

        [Restores(SSU, ".cctor")]
        public static void Utils_Cctor() => ScheduleSystemUtils.__f_s_tryGetPotentialActionsMarker() = new ProfilerMarker("TryGetPotentialActions");

        // Runs the first logic of a_action the actor can start right now. Native passes a_actorId as the OWNER of
        // ActionsHelper.IsActionValid (conditions / permissions / path are checked against the actor itself); the
        // PotentialAction that is executed has the real a_ownerId.
        [Restores(SSU, "TryExecuteFirstAction")]
        public static bool Utils_TryExecuteFirstAction(int a_actorId, int a_ownerId, ID_ActionDefinition a_action, CalendarTime a_time, ref ID_ScheduleC a_scheduleC,
            ref ID_MapC a_actionMapC, bool a_checkSuccessCooldown, bool a_checkFailureCooldown) {
            if (a_scheduleC.IsOnCooldown(a_ownerId, a_action, a_time, a_checkSuccessCooldown, a_checkFailureCooldown)) return false;
            CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data;
            if (a_action.ScheduleCondition && !a_action.ScheduleCondition.Evaluate(a_actorId, a_ownerId, a_time, calendar)) return false;
            switch (a_action.Mode) {
                case ID_ActionDefinition.EMode.Action: {
                    ID_ActionLogic[] logics = a_action.Action.Logic;
                    for (int i = 0; i < logics.Length; i++) {
                        ID_ActionLogic logic = logics[i];
                        if (!logic.ContainsMap(ID_MapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map)) continue;
                        if (logic.ScheduleCondition && !logic.ScheduleCondition.Evaluate(a_actorId, a_ownerId, a_time, calendar)) continue;
                        if (Trait_IgnoreActions.IsActionIgnored(a_actorId, a_ownerId, a_action, logic)) continue;
                        if (!ActionsHelper.IsActionValid(a_action.GUID, a_actorId, a_actorId, logic, ID_MapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map)) continue;
                        // PotentialAction.Create, inlined natively (Pool.Get, fields, Init(null)).
                        PotentialAction.Create(a_action.GUID, a_actorId, a_ownerId, logic, a_action, null, null, out PotentialAction potential);
                        if (ScheduleSystem.TryExecuteSchedule(a_actorId, potential, a_time, ref a_scheduleC, false, true)) return true;
                        PotentialAction.Pool.Release(potential);
                    }
                    return false;
                }
                case ID_ActionDefinition.EMode.VariableGroup: {
                    if (Trait_IgnoreActions.IsActionIgnored(a_actorId, a_ownerId, a_action)) return false;
                    PotentialAction.CreateInline(a_action.GUID, a_actorId, a_ownerId, a_action, null, out PotentialAction potential);
                    if (ScheduleSystem.TryExecuteSchedule(a_actorId, potential, a_time, ref a_scheduleC, false, true)) return true;
                    PotentialAction.Pool.Release(potential);
                    return false;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Adds one PotentialAction per logic of a_action that matches a_map and passes its schedule condition. Owners that
        // are gone, being destroyed, disabled, or items / treasures held by someone give nothing.
        [Restores(SSU, "TryGetPotentialActions")]
        public static void Utils_TryGetPotentialActions(int a_actorId, int a_ownerId, ActionMap a_map, ID_ActionDefinition a_action, CalendarTime a_time,
            ref ID_Collection a_potentialActions) {
            using (ScheduleSystemUtils.__f_s_tryGetPotentialActionsMarker().Auto()) {
                if (!Actors.m_actors.TryGetValue(a_ownerId, out Actor owner)) return;
                if (Actors.IsAwaitingDestruction(a_ownerId)) return;
                ActorType ownerType = Actor.__f_m_actorType(owner);
                if ((ownerType is ItemActorType || ownerType is TreasureActorType) && Actor.__f_m_parentId(owner) > 0) return;
                if (!DisabledActors.CanProcessActions(a_ownerId, false)) return;
                CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data;
                if (a_action.ScheduleCondition && !a_action.ScheduleCondition.Evaluate(a_actorId, a_ownerId, a_time, calendar)) return;
                switch (a_action.Mode) {
                    case ID_ActionDefinition.EMode.Action: {
                        ID_ActionLogic[] logics = a_action.Action.Logic;
                        for (int i = 0; i < logics.Length; i++) {
                            ID_ActionLogic logic = logics[i];
                            if (!logic.ContainsMap(a_map)) continue;
                            if (logic.ScheduleCondition && !logic.ScheduleCondition.Evaluate(a_actorId, a_ownerId, a_time, calendar)) continue;
                            if (Trait_IgnoreActions.IsActionIgnored(a_actorId, a_ownerId, a_action, logic)) continue;
                            // PotentialAction.Create and Collection.Add, both inlined natively.
                            PotentialAction.Create(a_action.GUID, a_actorId, a_ownerId, logic, a_action, null, null, out PotentialAction potential);
                            a_potentialActions.Add(potential);
                        }
                        return;
                    }
                    case ID_ActionDefinition.EMode.VariableGroup: {
                        if (Trait_IgnoreActions.IsActionIgnored(a_actorId, a_ownerId, a_action)) return;
                        PotentialAction.CreateInline(a_action.GUID, a_actorId, a_ownerId, a_action, null, out PotentialAction potential);
                        a_potentialActions.Add(potential);
                        return;
                    }
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }

        // ================================================================ IndustryWorkScheduleManager (the asset)

        [Restores(IWSM, ".ctor")]
        public static void Manager_Ctor(IndustryWorkScheduleManager self) {
            self.m_actionRefreshTimer = 5;
            self.m_zoneResourceMultiplier = 2f;
        }

        [Restores(IWSM, "GetManagerInstance")]
        public static IScheduleManagerInstance Manager_GetManagerInstance(IndustryWorkScheduleManager self) => self.CreateInstance();

        // ================================================================ Tiny leaves outside the area (no owner in this pass)
        // The schedule-condition checks above return false for every action that has a ScheduleCondition while these
        // two are placeholders.

        [Restores("Core.Conditions.ConditionSO", "Evaluate")]
        public static bool ConditionSO_Evaluate(Core.Conditions.ConditionSO self, int a_agentId, int a_ownerId, CalendarTime a_time, CalendarData a_data) {
            using (Core.Conditions.ConditionSO.s_evaluateMarker.Auto()) return self.Condition.Group.Evaluate(a_agentId, a_ownerId, a_time, a_data);
        }

        [Restores("Core.Conditions.ConditionElement", "Evaluate")]
        public static bool ConditionElement_Evaluate(Core.Conditions.ConditionElement self, int a_agent, int a_owner, CalendarTime a_time, CalendarData a_data) {
            using (UnityEngine.Pool.GenericPool<Core.Conditions.ConditionElement.StateData>.Get(out Core.Conditions.ConditionElement.StateData state)) {
                // StateData.Set(agent, owner, time, data), inlined natively.
                state.Agent = a_agent;
                state.Owner = a_owner;
                state.Time = a_time;
                state.Data = a_data;
                bool result = self.EvaluateInternal(state);
                return self.Invert ? !result : result;
            }
        }

        [Restores("Core.Actors.ActorManager", "IsAwaitingDestruction")]
        public static bool ActorManager_IsAwaitingDestruction(ActorManager self, int a_actorId) => self.m_actorsToDestroy.Contains(a_actorId);

        [Restores("Core.Actors.ActorUtils", "SortByDistance")]
        public static float ActorUtils_SortByDistance(int a_agent, ref List<int> a_actors) {
            if (!ID_PosC.Components.TryGet(a_agent, out ID_PosC posC)) return 0f;
            return ActorUtils.SortByDistance(ID_PosC.__f_m_levelPosition(ref posC), ref a_actors);
        }
    }
}
