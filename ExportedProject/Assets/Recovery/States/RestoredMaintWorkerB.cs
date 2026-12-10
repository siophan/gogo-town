using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Calendar;
using Core.Events;
using Core.Managers;
using Core.Managers.Common;
using Core.Level;
using Core.Grids;
using MWB_Instance = Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager.Instance;
using MWB_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using MWB_PosC = Core.Actors.Modules.PositionModule.Component;
using MWB_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MWB_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using MWB_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using MWB_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using MWB_BinC = Core.Actors.Modules.GarbageBinModule.Component;

namespace GGT.Recovery.States {
    // MaintWorkerScheduleManager (+Instance), second half: constructors, InitInternal / SetOwnerId, event listener
    // registration, BuildAll / AddGarbageBin and the action search that ScheduleSystem reaches through
    // IScheduleManagerInstance.TryGetAction:
    //
    //   TryGetAction (one maintenance worker per call)
    //     1. pending outfit change -> Archetype_ChangeClothes on the worker itself
    //     2. continue the task stored in IndustryWorkComponent (clean makers / deliver garbage / collect + deliver items)
    //     3. bubble gun (dirt), full makers, floor + stored garbage pick up, makers, garbage, items
    //     4. nothing found -> Archetype_Idle at the owner, else on the worker itself
    //
    // The first half (tracking, zone checks, maker / storage queries) is RestoredMaintWorker; it is called through the
    // game methods.
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (StorageModule.Components, PositionModule.Components, ...): same object.
    public static class RestoredMaintWorkerB {
        const string MWSM = "Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager";
        const string MW = "Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager/Instance";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";

        // ================================================================ manager

        [Restores(MWSM, ".ctor")]
        public static void Manager_Ctor(MaintWorkerScheduleManager self) {
            self.m_nearbyGarbageRadius = 3;
        }

        [Restores(MWSM, "GetManagerInstance")]
        public static IScheduleManagerInstance GetManagerInstance(MaintWorkerScheduleManager self) => self.CreateInstance();

        // ================================================================ instance lifetime

        [Restores(MW, ".ctor")]
        public static void Instance_Ctor(MWB_Instance self) {
            MWB_Instance.__f_m_managedActors(self) = new HashSet<int>();
            MWB_Instance.__f_m_availableToolDocks(self) = new HashSet<int>();
            MWB_Instance.__f_m_availableTools(self) = new HashSet<int>();
            MWB_Instance.__f_m_floorGarbage(self) = new HashSet<int>();
            MWB_Instance.__f_m_floorItems(self) = new HashSet<int>();
            MWB_Instance.__f_m_storedGarbage(self) = new HashSet<int>();
            MWB_Instance.__f_m_garbageBins(self) = new HashSet<int>();
            MWB_Instance.__f_m_bloodMoonStorage(self) = new HashSet<int>();
            MWB_Instance.__f_m_makers(self) = new Dictionary<int, MakerModule.Ref>();
            MWB_Instance.__f_m_makerOverflowStorage(self) = new Dictionary<int, int>();
        }

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself: Name, OwnerId, InitInternal).
        [Restores(MW, ISMI_SETOWNER)]
        public static void SetOwnerId(MWB_Instance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        // The owner's level decides which actors the instance tracks.
        [Restores(MW, "InitInternal")]
        public static void InitInternal(MWB_Instance self) {
            if (self.OwnerId == -1)
                throw new Exception("No owner found for Industry Schedule: " + self.Source.name + ".  Required for Maint Work Managers");
            MWB_PosC posC = MWB_PosC.Components.Get(self.OwnerId);
            MWB_Instance.__f_m_ownerLevel(self) = MWB_LevelPosition.__f_m_level(ref MWB_PosC.__f_m_levelPosition(ref posC));
            self.BuildAll();
        }

        // Native body is empty.
        [Restores(MW, "Tick")]
        public static void Tick(MWB_Instance self, TimeManager.LocalTimeTicker a_time) { }

        // ================================================================ event listeners

        [Restores(MW, "RegisterEventListeners")]
        public static void RegisterEventListeners(MWB_Instance self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnPropMoved.AddListener(new Action<int, MWB_LevelPosition>(self.EVENT_OnPropMoved));
            SingletonManager<ActorManager>.Instance.OnParentChanged.AddListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
        }

        [Restores(MW, "DeregisterEventListeners")]
        public static void DeregisterEventListeners(MWB_Instance self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnPropMoved.RemoveListener(new Action<int, MWB_LevelPosition>(self.EVENT_OnPropMoved));
            SingletonManager<ActorManager>.Instance.OnParentChanged.RemoveListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
        }

        // ================================================================ tracking

        // Bins in the owner's level are tracked; recycling bins also count as makers (their input / output storages),
        // and the first other storage child of the bin's parent becomes the bin's overflow storage.
        [Restores(MW, "AddGarbageBin")]
        public static void AddGarbageBin(MWB_Instance self, int a_id, GarbageBinModule a_source) {
            if (!self.IsValidZone(a_id)) return;
            MWB_Instance.__f_m_garbageBins(self).Add(a_id);
            MWB_Instance.__f_m_managedActors(self).Add(a_id);
            if (a_source.Storage != GarbageBinModule.StorageMethod.RECYCLE) return;
            MakerModule.Ref makerRef = default;
            makerRef.MakerId = a_id;
            makerRef.InputId = InventoryModuleHelper.GetInputStorage(a_id);
            makerRef.OutputId = InventoryModuleHelper.GetOutputStorage(a_id);
            MWB_Instance.__f_m_makers(self).Add(a_id, makerRef);
            int parent = Actor.GetParentActor(a_id);
            if (parent == a_id || parent <= 0) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(parent, out Actor parentActor)) return;
            foreach (int child in Actor.__f_m_children(parentActor)) {
                if (child == a_id) continue;
                if (!MWB_StorageC.Components.TryGet(child, out MWB_StorageC _)) continue;
                MWB_Instance.__f_m_makerOverflowStorage(self).Add(a_id, child);
                MWB_Instance.__f_m_managedActors(self).Add(child);
                break;
            }
        }

        // Rebuilds every bucket: charge stations of the cleaner type in the owner's level, cleaner tools (any level), garbage
        // bins (AddGarbageBin checks the level), items in the level (garbage on the floor / stored, loose items outside
        // every zone) and blood moon storage (any level).
        [Restores(MW, "BuildAll")]
        public static void BuildAll(MWB_Instance self) {
            self.Clear();
            foreach (KeyValuePair<int, ToolStationModule.Component> station in ToolStationModule.Component.Components.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(station.Key, out Actor actor)) continue;
                if (!self.IsValidZone(actor, out MWB_PosC _)) continue;
                if (Actor.__f_m_actorType(actor) != self.Source.m_cleanerChargeStation) continue;
                MWB_Instance.__f_m_availableToolDocks(self).Add(Actor.__f_m_id(actor));
                MWB_Instance.__f_m_managedActors(self).Add(Actor.__f_m_id(actor));
            }
            foreach (KeyValuePair<int, ToolModule.Component> tool in ToolModule.Component.Components.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(tool.Key, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) != self.Source.m_cleanerActorType) continue;
                MWB_Instance.__f_m_availableTools(self).Add(Actor.__f_m_id(actor));
                MWB_Instance.__f_m_managedActors(self).Add(Actor.__f_m_id(actor));
            }
            foreach (KeyValuePair<int, MWB_BinC> bin in MWB_BinC.Components.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(bin.Key, out Actor actor)) continue;
                self.AddGarbageBin(Actor.__f_m_id(actor), bin.Value.Source);
            }
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType<ItemActorType>(ref actors);
                foreach (Actor item in actors) {
                    if (!self.IsValidZone(item, out MWB_PosC posC)) continue;
                    int id = Actor.__f_m_id(item);
                    if (Actor.__f_m_actorType(item) is GarbageItemActorType) {
                        if (Actor.__f_m_parentId(item) < 1) MWB_Instance.__f_m_floorGarbage(self).Add(id);
                        else MWB_Instance.__f_m_storedGarbage(self).Add(id);
                    } else {
                        if (Actor.__f_m_parentId(item) >= 1) continue;
                        if (!self.IsOutsideZone(ref posC)) continue;
                        MWB_Instance.__f_m_floorItems(self).Add(id);
                    }
                    MWB_Instance.__f_m_managedActors(self).Add(id);
                }
                actors.Clear();
                SingletonManager<ActorManager>.Instance.GetActorsOfType(self.Source.m_bloodMoonStorage, ref actors, false);
                foreach (Actor storage in actors) {
                    MWB_Instance.__f_m_bloodMoonStorage(self).Add(Actor.__f_m_id(storage));
                    MWB_Instance.__f_m_managedActors(self).Add(Actor.__f_m_id(storage));
                }
            }
        }

        // ================================================================ queries

        // Destroying bins are garbage locations, recycling bins are makers; both sorted by distance to the worker.
        [Restores(MW, "GetGarbageStorageOptions")]
        public static bool GetGarbageStorageOptions(MWB_Instance self, int a_actorId, ref List<int> a_sortedMakers, ref List<int> a_sortedLocations) {
            foreach (int binId in MWB_Instance.__f_m_garbageBins(self)) {
                MWB_BinC binC = MWB_BinC.Components.Get(binId);
                if (binC.Source.Storage == GarbageBinModule.StorageMethod.RECYCLE) a_sortedMakers.Add(binId);
                else if (binC.Source.Storage == GarbageBinModule.StorageMethod.DESTROY) a_sortedLocations.Add(binId);
            }
            ActorUtils.SortByDistance(a_actorId, ref a_sortedMakers);
            ActorUtils.SortByDistance(a_actorId, ref a_sortedLocations);
            if (a_sortedLocations.Count > 0) return true;
            return a_sortedMakers.Count > 0;
        }

        // Garbage on the floor plus every storing bin that holds anything, sorted by distance to the worker.
        [Restores(MW, "GetGarbageSources")]
        public static bool GetGarbageSources(MWB_Instance self, int a_actorId, ref List<int> a_sortedItems) {
            foreach (int garbageId in MWB_Instance.__f_m_floorGarbage(self)) a_sortedItems.Add(garbageId);
            foreach (int binId in MWB_Instance.__f_m_garbageBins(self)) {
                MWB_BinC binC = MWB_BinC.Components.Get(binId);
                if (binC.Source.Storage != GarbageBinModule.StorageMethod.STORAGE) continue;
                MWB_StorageC storageC = MWB_StorageC.Components.Get(binId);
                if (storageC.StoredItems.Count == 0) continue;
                a_sortedItems.Add(binId);
            }
            ActorUtils.SortByDistance(a_actorId, ref a_sortedItems);
            return a_sortedItems.Count > 0;
        }

        // Dirty cells (per level, filtered for this worker by the maintenance system) the worker can reach: count and
        // closest grid distance (float.MaxValue when none).
        [Restores(MW, "AnyDirt")]
        public static bool AnyDirt(MWB_Instance self, int a_actorId, out float a_closest, out int a_numDirt) {
            Core.Sim.Systems.MaintenanceSystem.InstData data = Core.Sim.Systems.MaintenanceSystem.Instance.Data as Core.Sim.Systems.MaintenanceSystem.InstData;
            a_numDirt = 0;
            a_closest = float.MaxValue;
            if (!MWB_PosC.Components.TryGet(a_actorId, out MWB_PosC posC)) return false;
            if (data == null) return false;
            bool any = false;
            MWB_LevelPosition agentPos = MWB_PosC.__f_m_levelPosition(ref posC);
            foreach (KeyValuePair<LevelData.Level, HashSet<int>> levelCells in Core.Sim.Systems.MaintenanceSystem.InstData.__f_m_dirtyCells(data)) {
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> cells)) {
                    LevelData.Level level = levelCells.Key;
                    data.FilteredDirtyCells(a_actorId, level, ref cells);
                    GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
                    if (grid == null) continue;
                    foreach (int cellIndex in cells) {
                        Core.Grids.GridCell cell = Core.Grids.Grid2D<Core.Grids.GridCell>.__f_m_cells(grid)[cellIndex];
                        MWB_LevelPosition cellPos = new MWB_LevelPosition(cell.WorldPosition, level);
                        if (!Core.Grids.GridHelper.TryGetDistance(cellPos, agentPos, out int distance)) continue;
                        if (a_closest > distance) a_closest = distance;
                        a_numDirt++;
                        any = true;
                    }
                }
            }
            return any;
        }

        // ================================================================ action search

        // Dirt and garbage near the worker. Without dirt: pick up nearby floor garbage, else return a held tool. With
        // dirt and no tool: take a free cleaner tool (closest first) while fewer tools are in use than there is dirt.
        // With a tool: clean, unless floor garbage is closer than the closest dirt (then pick that up).
        [Restores(MW, "TryBubbleGun")]
        public static bool TryBubbleGun(MWB_Instance self, int a_actorId, CalendarTime a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC) {
            MWB_StorageC storageC = MWB_StorageC.Components.Get(a_actorId);
            bool anyDirt = self.AnyDirt(a_actorId, out float closestDirt, out int numDirt);
            using (ThreadSafeListPool<int>.Get(out List<int> tools)) {
                bool canGetTool = Core.ToolActions.ToolUtils.IfHasToolOrToolAvailable(a_actorId, MWB_Instance.__f_m_availableTools(self), out int toolId, ref tools);
                using (ThreadSafeListPool<int>.Get(out List<int> garbage)) {
                    float closestGarbage = 0f;
                    bool nearbyGarbage = false;
                    if (!storageC.IsFull)
                        nearbyGarbage = self.GetNearbyGarbageOnFloor(a_actorId, self.Source.m_nearbyGarbageRadius, ref garbage, out closestGarbage);

                    if (!anyDirt) {
                        if (nearbyGarbage &&
                            GlobalVars_Actions.Instance.Archetype_PickUp.TryExecute(a_actorId, garbage[0], a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                        if (toolId > 0 &&
                            IndustryWorkScheduleManager.Instance.TryReturnTool(self, a_actorId, toolId, MWB_Instance.__f_m_availableToolDocks(self), a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    } else if (toolId < 1) {
                        if (canGetTool && Core.ToolActions.ToolUtils.GetActiveAndPendingToolUseCount(MWB_Instance.__f_m_availableTools(self)) < numDirt) {
                            ActorUtils.SortByDistance(a_actorId, ref tools);
                            foreach (int tool in tools) {
                                ActionMapProviderModule.Component providerC = ActionMapProviderModule.Component.Components.Get(tool);
                                if (!(providerC.Source.ActionMap is ActionMap_Activated activated)) continue;
                                IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.ToolUse);
                                ActionsModule.ActionDefinition activation = activated.m_activationLogic;
                                if (activation.TryExecute(a_actorId, tool, GlobalVars_Actions.Instance.Archetype_Use, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                            }
                        }
                    } else if (!nearbyGarbage || closestDirt <= closestGarbage) {
                        if (GlobalVars_Actions.Instance.Archetype_Clean.TryExecute(a_actorId, toolId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    } else {
                        if (GlobalVars_Actions.Instance.Archetype_PickUp.TryExecute(a_actorId, garbage[0], a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
            }
            return false;
        }

        // Loose items are picked up (closest first) while any blood moon storage has room.
        [Restores(MW, "TryCollect_Items")]
        public static bool TryCollect_Items(MWB_Instance self, int a_actorId, CalendarTime a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC) {
            MWB_StorageC storageC = MWB_StorageC.Components.Get(a_actorId);
            if (storageC.IsFull) return false;
            if (MWB_Instance.__f_m_floorItems(self).Count == 0) return false;
            using (UnityEngine.Pool.ListPool<int>.Get(out List<int> storages)) {
                storages.AddRange(MWB_Instance.__f_m_bloodMoonStorage(self));
                ActorUtils.SortByDistance(a_actorId, ref storages);
                if (storages.Count > 0) {
                    foreach (int storageId in storages) {
                        if (!MWB_StorageC.Components.TryGet(storageId, out MWB_StorageC targetC)) continue;
                        if (targetC.IsFull) continue;
                        using (UnityEngine.Pool.ListPool<int>.Get(out List<int> items)) {
                            items.AddRange(MWB_Instance.__f_m_floorItems(self));
                            ActorUtils.SortByDistance(a_actorId, ref items);
                            foreach (int itemId in items) {
                                ActionArchetype pickUp = GlobalVars_Actions.Instance.Archetype_PickUp;
                                if (!self.CanPerform(a_actorId, itemId, pickUp)) continue;
                                if (!pickUp.TryExecute(a_actorId, itemId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) continue;
                                IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.Maint_CollectItem);
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        // Items the worker carries go into the closest blood moon storage that can take any of them.
        [Restores(MW, "TryDeliver_Items")]
        public static bool TryDeliver_Items(MWB_Instance self, int a_actorId, CalendarTime a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC) {
            MWB_StorageC storageC = MWB_StorageC.Components.Get(a_actorId);
            if (storageC.StoredItems.Count == 0) return false;
            using (UnityEngine.Pool.ListPool<int>.Get(out List<int> storages)) {
                storages.AddRange(MWB_Instance.__f_m_bloodMoonStorage(self));
                ActorUtils.SortByDistance(a_actorId, ref storages);
                if (storages.Count > 0) {
                    foreach (int storageId in storages) {
                        if (!MWB_StorageC.Components.TryGet(storageId, out MWB_StorageC targetC)) continue;
                        if (!targetC.CanTransferAny(storageC, out _)) continue;
                        IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.Maint_DeliverItem);
                        if (GlobalVars_Actions.Instance.Archetype_ItemPlace.TryExecute(a_actorId, storageId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
            }
            return false;
        }

        // Garbage the worker carries goes into a recycling bin whose input storage can take any of it, else into the
        // closest destroying bin.
        [Restores(MW, "TryDeliver_Garbage")]
        public static bool TryDeliver_Garbage(MWB_Instance self, int a_actorId, CalendarTime a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC) {
            MWB_StorageC storageC = MWB_StorageC.Components.Get(a_actorId);
            if (storageC.StoredItems.Count == 0) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> makers)) {
                using (ThreadSafeListPool<int>.Get(out List<int> locations)) {
                    if (!self.GetGarbageStorageOptions(a_actorId, ref makers, ref locations)) return false;
                    IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.DeliverMakerInputs);
                    foreach (int makerId in makers) {
                        MakerModule.Ref makerRef = MWB_Instance.__f_m_makers(self)[makerId];
                        if (!MWB_StorageC.Components.TryGet(makerRef.InputId, out MWB_StorageC inputC)) continue;
                        if (!inputC.CanTransferAny(storageC, out _)) continue;
                        if (GlobalVars_Actions.Instance.Archetype_ItemPlace.TryExecute(a_actorId, makerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                    foreach (int locationId in locations) {
                        if (GlobalVars_Actions.Instance.Archetype_ItemPlace.TryExecute(a_actorId, locationId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
            }
            return false;
        }

        // Recycling bins with an overflow storage: first take maker output the worker and the overflow storage can hold
        // (from the bin itself), else put held maker output into the overflow storage.
        [Restores(MW, "TryCleanMakers")]
        public static bool TryCleanMakers(MWB_Instance self, int a_actorId, CalendarTime a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC) {
            MWB_StorageC workerC = MWB_StorageC.Components.Get(a_actorId);
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> items)) {
                foreach (KeyValuePair<int, int> overflow in MWB_Instance.__f_m_makerOverflowStorage(self)) {
                    if (!MWB_StorageC.Components.TryGet(overflow.Value, out MWB_StorageC overflowC)) continue;
                    if (overflowC.IsFull) continue;
                    if (!MWB_Instance.__f_m_makers(self).TryGetValue(overflow.Key, out MakerModule.Ref makerRef)) continue;
                    if (!MWB_StorageC.Components.TryGet(makerRef.OutputId, out MWB_StorageC outputC)) continue;
                    if (outputC.StoredItems.Count == 0) continue;
                    if (!InventoryModuleBase<Core.Recipes.Recipe>.Components.TryGet(overflow.Key, out InventoryModuleBase<Core.Recipes.Recipe>.Component makerC)) continue;
                    items.Clear();
                    self.TryGetMakerOutput(ref makerC, ref outputC, ref items);
                    foreach (ItemActorType item in items) {
                        if (!workerC.CanAdd(item, out _, true)) continue;
                        if (!overflowC.CanAdd(item, out _, true)) continue;
                        if (!overflowC.CanTransferAny(outputC, out _)) continue;
                        int held = workerC.StoredItems.GetQuantity(item);
                        ItemSizeModule sizeModule = item.GetModule<ItemSizeModule>();
                        if (held + 1 > overflowC.StoredItems.GetCanFitCount(ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize)) continue;
                        IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.CollectMakerOutputs);
                        if (GlobalVars_Actions.Instance.Archetype_ItemTake.TryExecute(a_actorId, makerRef.MakerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                foreach (KeyValuePair<int, int> overflow in MWB_Instance.__f_m_makerOverflowStorage(self)) {
                    int overflowId = overflow.Value;
                    if (!MWB_StorageC.Components.TryGet(overflowId, out MWB_StorageC overflowC)) continue;
                    if (overflowC.IsFull) continue;
                    if (!InventoryModuleBase<Core.Recipes.Recipe>.Components.TryGet(overflow.Key, out InventoryModuleBase<Core.Recipes.Recipe>.Component makerC)) continue;
                    if (!MWB_StorageC.Components.TryGet(overflowId, out MWB_StorageC targetC)) continue;
                    if (!self.HasOutputInStorage(makerC, workerC, out ItemActorType heldItem)) continue;
                    if (!targetC.CanTransferAny(workerC, out _)) continue;
                    IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.StoreHeldItems, heldItem);
                    if (GlobalVars_Actions.Instance.Archetype_ItemPlace.TryExecute(a_actorId, overflowId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                }
            }
            return false;
        }

        [Restores(MW, "TryGetAction")]
        public static bool TryGetAction(MWB_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref MWB_ScheduleC a_scheduleC, ref MWB_ActionMapC a_actionMapC,
            out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (!IndustryWorkComponent.Components.Has(a_actorId)) IndustryWorkComponent.Components.Add(a_actorId, default(IndustryWorkComponent), false, false);

            // A worker with a pending outfit change changes first.
            if (NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npcDefC)) {
                List<Core.NPC.NPCVisualDefinition_Outfit_BaseSO> pendingAdd = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPending(ref npcDefC);
                List<Core.NPC.NPCVisualDefinition_Outfit_BaseSO> pendingRemove = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref npcDefC);
                if ((pendingAdd != null && pendingAdd.Count > 0) || (pendingRemove != null && pendingRemove.Count > 0)) {
                    ActionArchetype changeClothes = GlobalVars_Actions.Instance.Archetype_ChangeClothes;
                    CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
                    if (self.CanPerform(a_actorId, a_actorId, changeClothes) &&
                        changeClothes.TryExecute(a_actorId, a_actorId, time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                }
            }

            // Carry on with the task of the previous action.
            IndustryWorkComponent workC = IndustryWorkComponent.Components.Get(a_actorId);
            bool found = false;
            switch (workC.CurrentTask) {
                case MWB_ETask.CollectMakerOutputs:
                case MWB_ETask.StoreHeldItems:
                    found = self.TryCleanMakers(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC);
                    break;
                case MWB_ETask.DeliverMakerInputs:
                    if (self.TryDeliver_Garbage(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
                    found = self.TryCleanMakers(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC);
                    break;
                case MWB_ETask.Maint_DeliverItem:
                    found = self.TryDeliver_Items(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC);
                    break;
                case MWB_ETask.Maint_CollectItem:
                    if (self.TryCollect_Items(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
                    found = self.TryDeliver_Items(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC);
                    break;
            }
            if (found) return true;

            IndustryWorkComponent.SetTarget(a_actorId, MWB_ETask.Idle);
            if (self.TryBubbleGun(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.AnyMakersAreFull() &&
                self.TryCleanMakers(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;

            // Garbage to pick up: floor garbage is picked up, garbage in a storing bin is taken out of it.
            MWB_StorageC storageC = MWB_StorageC.Components.Get(a_actorId);
            if (!storageC.IsFull) {
                using (ThreadSafeListPool<int>.Get(out List<int> sources)) {
                    if (self.GetGarbageSources(a_actorId, ref sources)) {
                        foreach (int sourceId in sources) {
                            ActionArchetype archetype = GlobalVars_Actions.Instance.Archetype_PickUp;
                            if (!MWB_Instance.__f_m_floorGarbage(self).Contains(sourceId)) archetype = GlobalVars_Actions.Instance.Archetype_ItemTake;
                            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
                            if (self.CanPerform(a_actorId, sourceId, archetype) &&
                                archetype.TryExecute(a_actorId, sourceId, time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                        }
                    }
                }
            }

            if (self.TryCleanMakers(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryDeliver_Garbage(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryCollect_Items(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryDeliver_Items(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;

            // Nothing to do: idle at the owner, else on the spot. Reported as handled either way.
            ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
            int ownerId = self.OwnerId;
            CalendarTime idleTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (self.CanPerform(a_actorId, ownerId, idle) &&
                idle.TryExecute(a_actorId, ownerId, idleTime, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
            idle = GlobalVars_Actions.Instance.Archetype_Idle;
            idleTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (!self.CanPerform(a_actorId, a_actorId, idle)) return true;
            idle.TryExecute(a_actorId, a_actorId, idleTime, ref a_scheduleC, ref a_actionMapC, false, true);
            return true;
        }
    }
}
