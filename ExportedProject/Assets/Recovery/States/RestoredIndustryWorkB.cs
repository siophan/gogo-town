using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.GameData;
using Core.Grids;
using Core.InputOutput;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Produce;
using Core.Sim.Systems;
using Core.ToolActions;
using Core.Tools.Extensions;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using IW_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using IW_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using IW_Instance = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance;
using IW_PosC = Core.Actors.Modules.PositionModule.Component;
using IW_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using IW_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // IndustryWorkScheduleManager.Instance, second half: the per-zone caches (which actors of the linked zones are
    // makers / storages / tool docks / producers / ground items / action owners), the demand tables built from
    // InputOutputData, the periodic Tick that hands idle workers new item work, and the item tasks themselves
    // (pick up from ground, auto forager, producer output, forage with / without a tool).
    //
    //   Tick (every schedule tick)  -> accumulates calendar minutes; after Source.m_actionRefreshTimer minutes DoTick
    //   DoTick                      -> only when something was flagged (m_possiblePendingUpdates): rebuild resources
    //                                  and demand, then give the first idle worker (CurrentActions value -1) item work
    //   CacheAllZoneData            -> linked zones of the owner -> every actor in them -> TryAddNewActor
    //   CacheIndustryResources      -> which item types this industry can obtain (makers, harvest actions, auto
    //                                  foragers, producers, ground items, producer output storage)
    //   GetPriorityResources        -> demand per item (InputOutputData.GetCurrentDemand), sorted by demand; items
    //                                  nobody demands but that have locked storage become "excess"
    //
    // approx (whole file): profiler markers are created with `new ProfilerMarker(name)` (native:
    // ProfilerUnsafeUtility.CreateMarker(name, category 1, flags 0, 0), which is what that constructor does).
    // approx (whole file): component collections are read through the component's own static `Components` field
    // where native goes through the module-level getter: same object.
    public static class RestoredIndustryWorkB {
        const string I = "Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager/Instance";

        static InputOutputData IOData() =>
            InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

        // ================================================================ construction

        [Restores(I, ".cctor")]
        public static void Instance_Cctor() {
            IW_Instance.__f_s_canStore() = new Dictionary<ItemActorType, bool>();
            IW_Instance.__f_s_cacheAllZoneData() = new ProfilerMarker("CacheAllZoneData");
            IW_Instance.__f_s_cacheIndustryResources() = new ProfilerMarker("IndustryWorkScheduleManager.CacheIndustryResources");
            IW_Instance.__f_s_getPriorityResources() = new ProfilerMarker("IndustryWorkScheduleManager.GetPriorityResources");
            IW_Instance.__f_s_getPriorityResources_Locked() = new ProfilerMarker("IndustryWorkScheduleManager.s_getPriorityResources_Locked");
        }

        // Field initialisers (the four module lists are created by CreateModules).
        [Restores(I, ".ctor")]
        public static void Instance_Ctor(IW_Instance self) {
            IW_Instance.__f_m_producerOutputStorage(self) = new HashSet<int>();
            self.m_canDepositStorage = new HashSet<int>();
            self.m_canWithdrawStorage = new HashSet<int>();
            self.ToolDocks = new HashSet<int>();
            self.m_makers = new Dictionary<int, MakerModule.Ref>();
            self.AutoForagers = new List<int>();
            IW_Instance.__f_m_producers(self) = new List<int>();
            IW_Instance.__f_m_actions(self) = new HashSet<int>();
            self.ActionsByMap = new Dictionary<ActionMap, HashSet<int>>();
            self.ActionsByArchetype = new Dictionary<ActionArchetype, HashSet<int>>();
            IW_Instance.__f_m_groundItems(self) = new HashSet<int>();
            IW_Instance.__f_m_groundItemsByType(self) = new Dictionary<ItemActorType, HashSet<int>>();
            self.AllZoneActors = new HashSet<int>();
            IW_Instance.__f_m_linkedZones(self) = new HashSet<int>();
            IW_Instance.__f_m_harvestableResources(self) = new HashSet<ItemActorType>();
            IW_Instance.__f_m_groundResources(self) = new HashSet<ItemActorType>();
            IW_Instance.__f_m_makerResources(self) = new HashSet<ItemActorType>();
            IW_Instance.__f_m_allResources(self) = new HashSet<ItemActorType>();
            IW_Instance.__f_m_resourceDemand(self) = new Dictionary<ItemActorType, int>();
            IW_Instance.__f_m_resourceDemandMet(self) = new Dictionary<ItemActorType, float>();
            IW_Instance.__f_m_sortedHighPriorityDemand(self) = new List<ItemActorType>();
            IW_Instance.__f_m_excessItems(self) = new List<ItemActorType>();
            self.RuntimeWorkerData = new Dictionary<int, WorkerData>();
            self.CurrentActions = new Dictionary<int, int>();
        }

        // ================================================================ tick

        [Restores(I, "FlagPotentialUpdate")]
        public static void FlagPotentialUpdate(IW_Instance self) => IW_Instance.__f_m_possiblePendingUpdates(self) = true;

        [Restores(I, "Tick")]
        public static void Tick(IW_Instance self, TimeManager.LocalTimeTicker a_time) {
            IndustryWorkScheduleManager source = self.Source;
            if (source.Disabled) return;
            float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes;
            if (!(0f < delta)) delta = 0f;
            float elapsed = delta + IW_Instance.__f_m_timeSinceUpdate(self);
            IW_Instance.__f_m_timeSinceUpdate(self) = elapsed;
            if (elapsed > (float)self.Source.m_actionRefreshTimer) {
                self.DoTick(a_time);
                IW_Instance.__f_m_timeSinceUpdate(self) = 0f;
            }
        }

        // Runs only after something flagged a possible update. Rebuilds the resource and demand tables and, when
        // there is any demand, gives the first worker that is still idle (CurrentActions value -1) item work.
        // Workers that no longer belong to the owner are dropped from CurrentActions / RuntimeWorkerData.
        [Restores(I, "DoTick")]
        public static void DoTick(IW_Instance self, TimeManager.LocalTimeTicker a_time) {
            if (!IW_Instance.__f_m_possiblePendingUpdates(self)) return;
            self.CacheIndustryResources();
            self.GetPriorityResources(-1);
            if (IW_Instance.__f_m_resourceDemand(self).Count == 0) return;

            using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                foreach (KeyValuePair<int, int> pair in self.CurrentActions) {
                    int actorId = pair.Key;
                    if (!self.IsStillWorker(actorId)) {
                        removed.Add(actorId);
                        continue;
                    }
                    if (pair.Value != -1) continue;
                    if (!self.RuntimeWorkerData.ContainsKey(actorId)) self.RuntimeWorkerData[actorId] = new WorkerData(actorId);

                    IW_ScheduleC scheduleC = IW_ScheduleC.Components.Get(actorId);
                    if (scheduleC.Disabled) continue;
                    if (!self.TryTerminateIdle(actorId, ref scheduleC)) continue;

                    IW_ActionMapC actionMapC = IW_ActionMapC.Components.Get(actorId);
                    if (self.TryGetItemWork(actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref scheduleC, ref actionMapC)) {
                        self.CurrentActions[actorId] = scheduleC.ActiveLogicId;
                        IW_ScheduleC.Components.Commit(scheduleC, true);
                        IW_Instance.__f_m_possiblePendingUpdates(self) = false;
                    }
                    // One worker per tick (the dictionary was just written, so the enumeration ends here either way).
                    break;
                }

                foreach (int actorId in removed) {
                    self.CurrentActions.Remove(actorId);
                    self.RuntimeWorkerData.Remove(actorId);
                }
            }
        }

        // Only a worker whose industry task is Idle gets interrupted.
        [Restores(I, "TryTerminateIdle")]
        public static bool TryTerminateIdle(IW_Instance self, int a_actorId, ref IW_ScheduleC a_scheduleC) {
            IndustryWorkComponent workC = IndustryWorkComponent.Components.Get(a_actorId);
            if (workC.CurrentTask != IW_ETask.Idle) return false;
            LogicSystem.TerminateAll(a_actorId, true, true);
            return true;
        }

        // The actor exists and still fills one of the owner's managed slots.
        [Restores(I, "IsStillWorker")]
        public static bool IsStillWorker(IW_Instance self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return false;
            if (!OwnerModule.Component.Components.TryGet(self.OwnerId, out OwnerModule.Component ownerC)) return false;
            Dictionary<int, int> slots = OwnerModule.Component.__f_m_managedSlots(ref ownerC);
            if (slots == null) return false;
            foreach (KeyValuePair<int, int> slot in slots) {
                if (slot.Value == a_actorId) return true;
            }
            return false;
        }

        // Forage quantity limited to what the worker's industry can still store.
        [Restores(I, "ClampQuantity")]
        public static void ClampQuantity(ref IndustryWorkComponent a_outComponent, ref int a_quantity) {
            if (a_outComponent.CurrentTask != IW_ETask.Forage) return;
            int ownerId = ActionKnowledgeSystem.Instance.GetDominantOwner(a_outComponent.ActorId);
            if (ownerId <= 0) return;
            if (!ScheduleSystem.Instance.GetOrCreateScheduleManagerForOwner<IW_Instance>(ownerId, out IW_Instance instance)) return;
            if (!instance.TryGetOrCreateWorkerData(a_outComponent.ActorId, out WorkerData workerData)) return;
            ItemActorType item = a_outComponent.TargetItem;
            bool desiredForMaker = instance.IsDesiredForMaker(item);
            workerData.ClampCanFit(instance, item, ref a_quantity, desiredForMaker);
        }

        // ================================================================ zone cache

        [Restores(I, "CacheAllZoneData")]
        public static void CacheAllZoneData(IW_Instance self) {
            using (IW_Instance.__f_s_cacheAllZoneData().Auto()) {
                IW_Instance.__f_m_linkedZones(self).Clear();
                ZonedPropActorType.GetZones(self.OwnerId, true, ref IW_Instance.__f_m_linkedZones(self));
                self.GetAllActorsInZone();
            }
        }

        [Restores(I, "FindLinkedZones")]
        public static void FindLinkedZones(IW_Instance self) {
            IW_Instance.__f_m_linkedZones(self).Clear();
            ZonedPropActorType.GetZones(self.OwnerId, true, ref IW_Instance.__f_m_linkedZones(self));
        }

        [Restores(I, "GetAllActorsInZone")]
        public static void GetAllActorsInZone(IW_Instance self) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                foreach (int zoneId in IW_Instance.__f_m_linkedZones(self)) ZonedPropActorType.GetAllActorsInZone(zoneId, ref actors);
                self.ClearBaseData();
                // native also takes a pooled HashSet<ActionMap> here and never uses it
                using (ThreadSafeHashSetPool<ActionMap>.Get(out HashSet<ActionMap> _)) {
                    foreach (int actorId in actors) self.TryAddNewActor(actorId);
                }
            }
        }

        [Restores(I, "TryAddNewActor")]
        public static void TryAddNewActorById(IW_Instance self, int a_actorId) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) self.TryAddNewActor(actor);
        }

        [Restores(I, "ShouldTrackActor")]
        public static bool ShouldTrackActor(IW_Instance self, ActorType a_type) =>
            a_type is PropActorType || a_type is ItemActorType || a_type is ModuleActorType || a_type is AgentActorType;

        // Sorts one actor of the linked zones into the caches. Anything that ends up in at least one cache is
        // remembered in AllZoneActors and flags a possible update.
        [Restores(I, "TryAddNewActor")]
        public static void TryAddNewActor(IW_Instance self, Actor a_actor) {
            int actorId = Actor.__f_m_id(a_actor);
            if (self.AllZoneActors.Contains(actorId)) return;

            HashSet<int> linkedZones = IW_Instance.__f_m_linkedZones(self);
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(false);
            if (!linkedZones.ContainsAny(Actor.__f_m_zones(a_actor))) return;

            ActorType type = Actor.__f_m_actorType(a_actor);
            if (GhostingModule.Component.Components.Has(Actor.__f_m_id(a_actor))) return;
            if (!self.ShouldTrackActor(type)) return;

            bool added = false;
            if (type is AgentActorType) {
                if (Actor.__f_m_actorType(a_actor).HasModule<ProducerModule>(out ProducerModule _)) {
                    IW_Instance.__f_m_producers(self).Add(Actor.__f_m_id(a_actor));
                    added = true;
                }
            }

            bool track;
            if (type is ItemActorType itemType && Actor.__f_m_parentId(a_actor) <= 0) {
                self.AddGroundItem(Actor.__f_m_id(a_actor), itemType);
                track = true;
            } else if (type is PropActorType || type is ModuleActorType) {
                if (type.HasModule(typeof(MakerModule))) {
                    int makerId = Actor.__f_m_id(a_actor);
                    int inputId = InventoryModuleHelper.GetInputStorage(makerId);
                    int outputId = InventoryModuleHelper.GetOutputStorage(Actor.__f_m_id(a_actor));
                    self.m_makers.Add(makerId, new MakerModule.Ref { MakerId = makerId, InputId = inputId, OutputId = outputId });
                    added = true;
                }
                if (type.HasModule(typeof(AutoForagerModule))) {
                    self.AutoForagers.Add(Actor.__f_m_id(a_actor));
                    added = true;
                }
                if (type.HasModule(typeof(ToolStationModule))) {
                    self.ToolDocks.Add(actorId);
                    added = true;
                }

                if (IW_StorageC.Components.TryGet(actorId, out IW_StorageC storageC) && !ActorUtils.RootHasModule<MakerModule>(actorId)) {
                    if (StorageModule.__f_m_allowedToDeposit(storageC.Source) != null && StorageModule.__f_m_allowedToDeposit(storageC.Source).CheckPermissions(self.Source.m_workerPermission)) {
                        self.m_canDepositStorage.Add(actorId);
                        added = true;
                    }
                    if (StorageModule.__f_m_allowedToWithdraw(storageC.Source) != null && StorageModule.__f_m_allowedToWithdraw(storageC.Source).CheckPermissions(self.Source.m_workerPermission)) {
                        self.m_canWithdrawStorage.Add(actorId);
                        if (type.HasModule(typeof(ProducerOutputModule))) IW_Instance.__f_m_producerOutputStorage(self).Add(actorId);
                        added = true;
                    }
                }

                if (ActionsModule.Component.Components.Has(actorId)) {
                    using (ThreadSafeHashSetPool<ActionMap>.Get(out HashSet<ActionMap> maps))
                    using (ThreadSafeHashSetPool<ActionArchetype>.Get(out HashSet<ActionArchetype> archetypes)) {
                        if (ActionKnowledgeSystem.Instance.HasPermission(actorId, self.Source.m_workerPermission, ref maps, ref archetypes)) {
                            foreach (ActionMap map in maps) {
                                self.ActionsByMap.TryAdd(map, new HashSet<int>());
                                self.ActionsByMap[map].Add(actorId);
                            }
                            foreach (ActionArchetype archetype in archetypes) {
                                self.ActionsByArchetype.TryAdd(archetype, new HashSet<int>());
                                self.ActionsByArchetype[archetype].Add(actorId);
                            }
                            IW_Instance.__f_m_actions(self).Add(actorId);
                            added = true;
                        }
                    }
                }

                if (type.HasModule<TransitionModule>(out TransitionModule transition) && transition.LinkableZones != null) {
                    self.RefreshZoneTransitions();
                    track = true;
                } else {
                    track = added;
                }
            } else {
                track = added;
            }

            if (!track) return;
            self.AllZoneActors.Add(actorId);
            IW_Instance.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(I, "TryRemoveActor")]
        public static void TryRemoveActor(IW_Instance self, int a_actorId) {
            self.RemoveGroundItem(a_actorId);
            if (!self.AllZoneActors.Contains(a_actorId)) return;
            self.AllZoneActors.Remove(a_actorId);
            IW_Instance.__f_m_producers(self).Remove(a_actorId);
            IW_Instance.__f_m_groundItems(self).Remove(a_actorId);
            self.m_makers.Remove(a_actorId);
            self.AutoForagers.Remove(a_actorId);
            self.ToolDocks.Remove(a_actorId);
            self.m_canDepositStorage.Remove(a_actorId);
            self.m_canWithdrawStorage.Remove(a_actorId);
            IW_Instance.__f_m_producerOutputStorage(self).Remove(a_actorId);
            IW_Instance.__f_m_actions(self).Remove(a_actorId);
            foreach (KeyValuePair<ItemActorType, HashSet<int>> pair in IW_Instance.__f_m_groundItemsByType(self)) pair.Value.Remove(a_actorId);
            foreach (KeyValuePair<ActionMap, HashSet<int>> pair in self.ActionsByMap) pair.Value.Remove(a_actorId);
            foreach (KeyValuePair<ActionArchetype, HashSet<int>> pair in self.ActionsByArchetype) pair.Value.Remove(a_actorId);
            IW_Instance.__f_m_possiblePendingUpdates(self) = true;
        }

        // ================================================================ resources and demand

        // Which item types this industry can get hold of: outputs of its makers, outputs of the other actions it
        // may use, auto forager targets (or what already sits in their output storage), producer animals' produce,
        // items on the ground, and whatever is stored in producer output storage.
        [Restores(I, "CacheIndustryResources")]
        public static void CacheIndustryResources(IW_Instance self) {
            IW_Instance.__f_m_allResources(self).Clear();
            IW_Instance.__f_m_makerResources(self).Clear();
            IW_Instance.__f_m_harvestableResources(self).Clear();

            using (IW_Instance.__f_s_cacheIndustryResources().Auto()) {
                InputOutputData io = IOData();

                foreach (MakerModule.Ref maker in self.m_makers.Values) {
                    if (io.Summaries.TryGetValue(maker.MakerId, out IOSummary summary))
                        self.AddHarvestableItems(ref IW_Instance.__f_m_makerResources(self), summary.OutputPotential);
                }

                foreach (int actionOwner in IW_Instance.__f_m_actions(self)) {
                    if (self.m_makers.ContainsKey(actionOwner)) continue;
                    if (io.Summaries.TryGetValue(actionOwner, out IOSummary summary))
                        self.AddHarvestableItems(ref IW_Instance.__f_m_harvestableResources(self), summary.OutputPotential);
                }

                foreach (int foragerId in self.AutoForagers) {
                    if (!SingletonManager<ActorManager>.Instance.HasActor(foragerId, true)) continue;
                    if (ForageModule.Component.Components.Has(foragerId)) continue;

                    if (AutoForagerModule.Component.Components.TryGet(foragerId, out AutoForagerModule.Component foragerC)) {
                        if (foragerC.State == AutoForagerModule.Component.EState.NoForageTarget) continue;
                        if (foragerC.CurrentForageTarget > 0) {
                            if (io.Summaries.TryGetValue(foragerC.CurrentForageTarget, out IOSummary summary))
                                self.AddHarvestableItems(ref IW_Instance.__f_m_harvestableResources(self), summary.OutputPotential);
                            continue;
                        }

                        Actor storageActor = foragerC.Source.StorageOut.GetActor(foragerC.ActorId);
                        if (storageActor == null) continue;
                        if (!IW_StorageC.Components.TryGet(Actor.__f_m_id(storageActor), out IW_StorageC storageC)) continue;
                        if (storageC.StoredItems == null) continue;
                        foreach (int itemId in storageC.StoredItems.Values) {
                            ItemActorType itemType = SingletonManager<ActorManager>.Instance.GetActorType(itemId) as ItemActorType;
                            if (self.CanHarvest(itemType)) IW_Instance.__f_m_harvestableResources(self).Add(itemType);
                        }
                    } else {
                        Exception exception;
                        if (!SingletonManager<ActorManager>.Instance.TryGetActor(foragerId, out Actor foragerActor))
                            exception = new Exception(string.Format("AutoForager without a component -> {0}", foragerId));
                        else
                            exception = new Exception(string.Format("AutoForager without a component -> {0}, {1}", Actor.__f_m_id(foragerActor),
                                Actor.__f_m_actorType(foragerActor)));
                        Debug.LogException(exception);
                    }
                }

                foreach (int producerId in IW_Instance.__f_m_producers(self)) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(producerId, out Actor producer)) continue;
                    if (!Actor.__f_m_actorType(producer).HasModule<ProducerModule>(out ProducerModule producerModule)) continue;
                    using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs)) {
                        if (ProducerModule.__f_m_produce(producerModule) == null) {
                            Debug.LogException(new Exception(string.Format("no produce on {0}", Actor.__f_m_actorType(producer))));
                        } else {
                            ProducerModule.__f_m_produce(producerModule).GetAllPotentialOutputs(-1, ref outputs);
                            foreach (IProduce output in outputs) {
                                if (output is ItemActorType itemType && self.CanHarvest(itemType)) IW_Instance.__f_m_harvestableResources(self).Add(itemType);
                            }
                        }
                    }
                }

                IW_Instance.__f_m_groundResources(self).Clear();
                foreach (int itemId in IW_Instance.__f_m_groundItems(self)) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor item)) continue;
                    if (Actor.__f_m_actorType(item) is ItemActorType itemType && self.CanHarvest(itemType)) IW_Instance.__f_m_groundResources(self).Add(itemType);
                }

                foreach (int storageId in IW_Instance.__f_m_producerOutputStorage(self)) {
                    if (!IW_StorageC.Components.TryGet(storageId, out IW_StorageC storageC)) continue;
                    using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> storedTypes)) {
                        storageC.StoredItems.GetStoredTypes(ref storedTypes);
                        IW_Instance.__f_m_allResources(self).AddAll(storedTypes);
                    }
                }

                IW_Instance.__f_m_allResources(self).AddAll(IW_Instance.__f_m_makerResources(self));
                IW_Instance.__f_m_allResources(self).AddAll(IW_Instance.__f_m_groundResources(self));
                IW_Instance.__f_m_allResources(self).AddAll(IW_Instance.__f_m_harvestableResources(self));
            }
        }

        [Restores(I, "AddHarvestableItems")]
        public static void AddHarvestableItems(IW_Instance self, ref HashSet<ItemActorType> a_collection, Dictionary<ItemActorType, int> a_itemList) {
            foreach (ItemActorType item in a_itemList.Keys) {
                if (self.CanHarvest(item)) a_collection.Add(item);
            }
        }

        [Restores(I, "CanHarvest")]
        public static bool CanHarvest(IW_Instance self, ItemActorType a_item) {
            ItemActorType[] ignored = self.Source.m_ignoredItems;
            if (ignored == null) return true;
            return !ignored.Contains(a_item);
        }

        [Restores(I, "IsDesiredForMaker")]
        public static bool IsDesiredForMaker(IW_Instance self, ItemActorType a_type) {
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> recursiveChecked)) {
                return self.IsDesiredForMaker(a_type, ref recursiveChecked);
            }
        }

        // Something that is made from a_type (directly or further down the chain) is in demand here.
        // (native never adds to a_recursiveChecked: the list only stops the recursion when a caller filled it)
        [Restores(I, "IsDesiredForMaker")]
        public static bool IsDesiredForMakerRecursive(IW_Instance self, ItemActorType a_type, ref List<ItemActorType> a_recursiveChecked) {
            if (a_recursiveChecked.Contains(a_type)) return false;
            if (!IOData().Desires.TryGetValue(a_type, out Dictionary<ItemActorType, int> desires)) return false;
            foreach (KeyValuePair<ItemActorType, int> desire in desires) {
                if (desire.Value <= 0) continue;
                if (IW_Instance.__f_m_resourceDemand(self).TryGetValue(desire.Key, out int demand) && demand > 0) return true;
                if (!desires.ContainsKey(desire.Key)) continue;
                if (self.IsDesiredForMaker(desire.Key, ref a_recursiveChecked)) return true;
            }
            return false;
        }

        [Restores(I, "BuildActiveStorageList")]
        public static void BuildActiveStorageList(IW_Instance self, ref HashSet<int> a_storageList) {
            a_storageList.AddAll(self.m_canDepositStorage);
            a_storageList.AddAll(self.m_canWithdrawStorage);
            a_storageList.AddAllKeys(self.CurrentActions);
            a_storageList.RemoveAll(IW_Instance.__f_m_producerOutputStorage(self));
        }

        // Demand per obtainable item against the industry's own storage (and the workers' backpacks), sorted by
        // demand. With an actor: items without demand that have a locked storage slot become the excess list.
        [Restores(I, "GetPriorityResources")]
        public static void GetPriorityResources(IW_Instance self, int a_actorId) {
            using (IW_Instance.__f_s_getPriorityResources().Auto()) {
                InputOutputData io = IOData();
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> storages)) {
                    // (BuildActiveStorageList, inlined by the compiler)
                    storages.AddAll(self.m_canDepositStorage);
                    storages.AddAll(self.m_canWithdrawStorage);
                    storages.AddAllKeys(self.CurrentActions);
                    storages.RemoveAll(IW_Instance.__f_m_producerOutputStorage(self));

                    IW_Instance.__f_m_resourceDemandMet(self).Clear();
                    IW_Instance.__f_m_resourceDemand(self).Clear();
                    IW_Instance.__f_m_excessItems(self).Clear();

                    foreach (ItemActorType item in IW_Instance.__f_m_allResources(self)) {
                        int demand = InputOutputData.GetCurrentDemand(item, storages);
                        if (!(0f < (float)demand)) continue;
                        int stored = io.Stored.GetValueOrDefault(item, 0);
                        float met = 0f;
                        if (demand > 0) {
                            met = (float)stored / (float)demand;
                            if (io.ModifierTotals.TryGetValue(item, out float modifier)) met /= modifier;
                        }
                        IW_Instance.__f_m_resourceDemand(self).Add(item, demand);
                        IW_Instance.__f_m_resourceDemandMet(self).Add(item, met);
                    }

                    Sorting.BubbleSort(IW_Instance.__f_m_resourceDemand(self), ref IW_Instance.__f_m_sortedHighPriorityDemand(self), true);
                    if (a_actorId == -1) return;

                    using (IW_Instance.__f_s_getPriorityResources_Locked().Auto()) {
                        foreach (ItemActorType item in IW_Instance.__f_m_allResources(self)) {
                            if (IW_Instance.__f_m_sortedHighPriorityDemand(self).Contains(item)) continue;
                            if (StorageUtils.HasLockedStorageForItem(item, a_actorId, self.m_canDepositStorage)) IW_Instance.__f_m_excessItems(self).Add(item);
                        }
                    }
                    IW_Instance.__f_m_excessItems(self).Sort(self.SortExcess);
                }
            }
        }

        // Fuller locked storage first.
        [Restores(I, "SortExcess")]
        public static int SortExcess(IW_Instance self, ItemActorType a_x, ItemActorType a_y) {
            (int, int, bool) capacityX = StorageUtils.GetTotalLockedCapacity(a_x, self.m_canDepositStorage);
            (int, int, bool) capacityY = StorageUtils.GetTotalLockedCapacity(a_y, self.m_canDepositStorage);
            float x = (float)capacityX.Item1 / (float)capacityX.Item2;
            float y = (float)capacityY.Item1 / (float)capacityY.Item2;
            return x.CompareTo(y);
        }

        // How much of a_item the owner's other workers carry, plus one for each worker currently fetching it.
        [Restores(I, "GetWorkerQuantity")]
        public static int GetWorkerQuantity(IW_Instance self, ItemActorType a_item, int a_ignoreActor) {
            if (!OwnerModule.Component.Components.TryGet(self.OwnerId, out OwnerModule.Component ownerC)) return 0;
            int quantity = 0;
            foreach (KeyValuePair<int, int> slot in OwnerModule.Component.__f_m_managedSlots(ref ownerC)) {
                if (slot.Value <= 0) continue;
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(slot.Value, out Actor worker)) continue;
                int workerId = Actor.__f_m_id(worker);
                if (workerId == a_ignoreActor) continue;

                IW_StorageC storageC = IW_StorageC.Components.Get(workerId);
                quantity += storageC.StoredItems.GetQuantity(a_item);

                if (!IndustryWorkComponent.Components.TryGet(workerId, out IndustryWorkComponent workC)) continue;
                if (!(self.CurrentActions.TryGetValue(workerId, out int logicId) && logicId > 0)) continue;
                IW_ETask task = workC.CurrentTask;
                bool collecting = task == IW_ETask.CollectMakerOutputs || task == IW_ETask.CollectMakerInputs || task == IW_ETask.Forage ||
                                  task == IW_ETask.Harvest || task == IW_ETask.GroundClean || task == IW_ETask.PickUpFromGround;
                if (!collecting) continue;
                if (workC.TargetItem == a_item) quantity++;
            }
            return quantity;
        }

        [Restores(I, "AnyOtherWorkerPerforming")]
        public static bool AnyOtherWorkerPerforming(IW_Instance self, int a_actorToIgnore, IW_ETask[] a_tasks) {
            if (self.RuntimeWorkerData == null) return false;
            if (!SimSystem<ScheduleSystem.IData>.__f_m_instanceData(ScheduleSystem.Instance).ManagedActors.TryGetValue(self, out HashSet<int> actors)) return false;
            foreach (int actorId in actors) {
                if (actorId == a_actorToIgnore) continue;
                if (!IndustryWorkComponent.Components.TryGet(actorId, out IndustryWorkComponent workC)) continue;
                if (a_tasks.Contains(workC.CurrentTask)) return true;
            }
            return false;
        }

        // ================================================================ item tasks

        // Nearest loose item of the type that the worker may pick up, provided the industry can store it.
        [Restores(I, "TryPickUpFromGround")]
        public static bool TryPickUpFromGround(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            if (!IW_Instance.__f_m_groundItemsByType(self).TryGetValue(a_item, out HashSet<int> groundItems)) return false;
            if (!workerData.CanFitInStorage(self, a_item)) return false;

            using (ThreadSafeListPool<int>.Get(out List<int> sorted)) {
                sorted.AddRange(groundItems);
                ActorUtils.SortByDistance(a_actorId, ref sorted);
                foreach (int itemId in sorted) {
                    IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.PickUpFromGround, a_item);
                    ActionArchetype pickUp = GlobalVars_Actions.Instance.Archetype_PickUp;
                    if (!self.CanPerform(a_actorId, itemId, pickUp)) continue;
                    if (pickUp.TryExecute(a_actorId, itemId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                }
                return false;
            }
        }

        // Auto foragers of the zone that output the item: empty a full one (harvest / take, or "use" when it is
        // in the Activated state), otherwise start an idle one that needs manual activation.
        [Restores(I, "TryAutoForage")]
        public static bool TryAutoForage(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            if (!IW_Instance.__f_m_harvestableResources(self).Contains(a_item)) return false;
            InputOutputData io = IOData();

            using (ThreadSafeListPool<IOSummary>.Get(out List<IOSummary> summaries)) {
                io.GetSummariesWithOutput(a_item, ref summaries, out int _);
                using (ThreadSafeListPool<int>.Get(out List<int> foragers)) {
                    foreach (IOSummary summary in summaries) {
                        if (!self.AllZoneActors.Contains(summary.Actor)) continue;
                        if (!AutoForagerModule.Component.Components.TryGet(summary.Actor, out AutoForagerModule.Component candidateC)) continue;
                        if (candidateC.State == AutoForagerModule.Component.EState.Processing) continue;
                        foragers.Add(summary.Actor);
                    }
                    ActorUtils.SortByDistance(a_actorId, ref foragers);

                    foreach (int foragerId in foragers) {
                        AutoForagerModule.Component foragerC = AutoForagerModule.Component.Components.Get(foragerId);
                        if (foragerC.State != AutoForagerModule.Component.EState.Full) continue;
                        if (!ActorStateModule.Component.Components.TryGet(foragerId, out ActorStateModule.Component stateC)) continue;
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Forage, a_item);

                        if (stateC.States.Contains(ActorStateModule.EState.Activated)) {
                            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.UseAutoForager, a_item);
                            ActionArchetype use = GlobalVars_Actions.Instance.Archetype_Use;
                            if (!self.CanPerform(a_actorId, foragerId, use)) continue;
                            if (use.TryExecute(a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                            continue;
                        }

                        Actor storageActor = foragerC.Source.StorageOut.GetActor(foragerC.ActorId);
                        if (storageActor == null) continue;
                        if (!IW_StorageC.Components.TryGet(Actor.__f_m_id(storageActor), out IW_StorageC storageC)) continue;
                        if (storageC.StoredItems.GetQuantity(a_item) <= 0) continue;
                        if (!self.RuntimeWorkerData[a_actorId].CanFitInZone(self, a_item, false)) continue;

                        ActionArchetype harvest = GlobalVars_Actions.Instance.Archetype_Harvest;
                        if (self.CanPerform(a_actorId, foragerId, harvest) &&
                            harvest.TryExecute(a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;

                        ActionArchetype take = GlobalVars_Actions.Instance.Archetype_ItemTake;
                        if (!self.CanPerform(a_actorId, foragerId, take)) continue;
                        if (take.TryExecute(a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }

                    foreach (int foragerId in foragers) {
                        AutoForagerModule.Component foragerC = AutoForagerModule.Component.Components.Get(foragerId);
                        if (foragerC.State != AutoForagerModule.Component.EState.Idle) continue;
                        if (!foragerC.Source.ManualActivationRequired) continue;
                        if (foragerC.ManualActivationRequested) continue;
                        ActionArchetype use = GlobalVars_Actions.Instance.Archetype_Use;
                        if (!self.CanPerform(a_actorId, foragerId, use)) continue;
                        if (use.TryExecute(a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                    return false;
                }
            }
        }

        // Take the item out of the nearest producer output storage (animal pens etc.) that holds it.
        [Restores(I, "TryProducerOutput")]
        public static bool TryProducerOutput(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC backpackC = IW_StorageC.Components.Get(a_actorId);
            if (!backpackC.CanAdd(a_item, out IW_StorageC.EAddStatus _, true)) return false;
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            if (!workerData.CanFitInStorage(self, a_item)) return false;
            StorageInfoData storageInfo = InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

            using (ThreadSafeListPool<int>.Get(out List<int> storages)) {
                foreach (int storageId in IW_Instance.__f_m_producerOutputStorage(self)) {
                    if (!workerData.CanWithdrawStorage.Contains(storageId)) continue;
                    if (!storageInfo.StorageToItemCache.TryGetValue(storageId, out HashSet<ItemActorType> storedTypes)) continue;
                    if (!storedTypes.Contains(a_item)) continue;
                    storages.Add(storageId);
                }
                ActorUtils.SortByDistance(a_actorId, ref storages);

                foreach (int storageId in storages) {
                    IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectFromProducerOutput, a_item);
                    ActionArchetype take = GlobalVars_Actions.Instance.Archetype_ItemTake;
                    if (!self.CanPerform(a_actorId, storageId, take)) continue;
                    if (take.TryExecute(a_actorId, storageId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                }
                return false;
            }
        }

        // Forage sources of the item in the zone (forage modules that still have stock, plus loose items).
        //   holding a tool:   pick loose items up; for the rest use the tool's own action map (harvest, or fish
        //                     with a fishing rod) on whatever that map can act on
        //   no tool in hand:  when a docked tool's activated map covers the target, fetch that tool first
        //                     (the map's activation logic); otherwise pick up / forage by hand
        [Restores(I, "TryForage")]
        public static bool TryForage(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC backpackC = IW_StorageC.Components.Get(a_actorId);
            if (!backpackC.CanAdd(a_item, out IW_StorageC.EAddStatus _, true)) return false;
            if (!IW_Instance.__f_m_harvestableResources(self).Contains(a_item)) return false;
            InputOutputData io = IOData();
            RoutingSystem.Component.Components.TryGet(a_actorId, out RoutingSystem.Component _); // native reads it and never uses it

            using (ThreadSafeListPool<IOSummary>.Get(out List<IOSummary> summaries)) {
                io.GetSummariesWithOutput(a_item, ref summaries, out int _);
                using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                    foreach (IOSummary summary in summaries) {
                        if (!self.AllZoneActors.Contains(summary.Actor)) continue;
                        if (!ForageModule.Component.Components.TryGet(summary.Actor, out ForageModule.Component forageC)) continue;
                        if (AutoForagerModule.Component.Components.Has(summary.Actor)) continue;
                        if (!(forageC.Count < forageC.Total) && forageC.Total != 0) continue;
                        targets.Add(summary.Actor);
                    }
                    if (IW_Instance.__f_m_groundItemsByType(self).TryGetValue(a_item, out HashSet<int> groundItems)) targets.AddRange(groundItems);

                    bool hasTool = self.HasTool(a_actorId, out int toolId, null);
                    bool toolAvailable = self.IsToolAvailable(a_actorId, out int bestTool, null);

                    if (hasTool && ActionMapProviderModule.Component.Components.TryGet(toolId, out ActionMapProviderModule.Component heldProviderC)) {
                        ActorUtils.SortByDistance(a_actorId, ref targets);
                        foreach (int targetId in targets) {
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(targetId, out Actor target)) continue;
                            if (Actor.__f_m_actorType(target) is ItemActorType) {
                                IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Forage, a_item);
                                ActionArchetype pickUp = GlobalVars_Actions.Instance.Archetype_PickUp;
                                if (self.CanPerform(a_actorId, targetId, pickUp) &&
                                    pickUp.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                            }

                            if (!self.ActionsByMap.TryGetValue(heldProviderC.Source.ActionMap, out HashSet<int> heldMapActors)) continue;
                            if (!heldMapActors.Contains(targetId)) continue;
                            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Forage, a_item);
                            ToolModule.Component heldToolC = ToolModule.Component.Components.Get(toolId);
                            ActionArchetype toolArchetype = GlobalVars_Actions.Instance.Archetype_Harvest;
                            if (heldToolC.Source.Tool is ToolActionFishingRod) toolArchetype = GlobalVars_Actions.Instance.Archetype_Fish;
                            if (!self.CanPerform(a_actorId, targetId, toolArchetype)) continue;
                            if (toolArchetype.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                        }
                        return false;
                    }

                    ActionMap_Activated toolMap = null;
                    HashSet<int> toolMapActors = null;
                    if (ActionMapProviderModule.Component.Components.TryGet(bestTool, out ActionMapProviderModule.Component dockedProviderC)) {
                        ActionMap provided = dockedProviderC.Source.ActionMap;
                        toolMap = provided as ActionMap_Activated;
                        toolMapActors = self.ActionsByMap.GetValueOrDefault(provided, null);
                    }

                    if (!toolAvailable) ActorUtils.SortByDistance(a_actorId, ref targets);
                    else ActorUtils.SortByDistance(a_actorId, bestTool, toolMapActors, ref targets);

                    foreach (int targetId in targets) {
                        if (toolMap != null && toolMapActors != null && toolMapActors.Contains(targetId)) {
                            ToolModule.Component toolC = ToolModule.Component.Components.Get(bestTool);
                            ActionArchetype toolArchetype = GlobalVars_Actions.Instance.Archetype_Harvest;
                            if (toolC.Source.Tool is ToolActionFishingRod) toolArchetype = GlobalVars_Actions.Instance.Archetype_Fish;
                            if (!self.CanPerform(a_actorId, targetId, toolArchetype)) continue;
                            if (!toolArchetype.CanPerformWithMap(a_actorId, targetId, toolMap)) continue;
                            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Forage, a_item);
                            if (!self.CanPerform(a_actorId, bestTool, GlobalVars_Actions.Instance.Archetype_Use)) continue;
                            ActionsModule.ActionDefinition activation = toolMap.m_activationLogic;
                            if (activation.TryExecute(a_actorId, bestTool, GlobalVars_Actions.Instance.Archetype_Use, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                            continue;
                        }

                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(targetId, out Actor target)) continue;
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Forage, a_item);
                        if (Actor.__f_m_actorType(target) is ItemActorType) {
                            ActionArchetype pickUp = GlobalVars_Actions.Instance.Archetype_PickUp;
                            if (self.CanPerform(a_actorId, targetId, pickUp) &&
                                pickUp.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                        }
                        ActionArchetype forage = GlobalVars_Actions.Instance.Archetype_Forage;
                        if (!self.CanPerform(a_actorId, targetId, forage)) continue;
                        if (forage.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                    return false;
                }
            }
        }

        // A job that needs a specific tool (a_actionArchetype on the actors of the tool's activated action map):
        // do it when the worker already holds the tool, otherwise go and fetch the nearest free one.
        [Restores(I, "TryGetToolAction")]
        public static bool TryGetToolAction(IW_Instance self, ToolActorType a_tool, ActionArchetype a_actionArchetype, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC,
            ref IW_ActionMapC a_actionMapC) {
            ActionMapProviderModule provider = a_tool.GetModule<ActionMapProviderModule>();
            if (provider == null) return false;
            ActionMap_Activated toolMap = provider.ActionMap as ActionMap_Activated;
            if (!self.ActionsByMap.TryGetValue(toolMap, out HashSet<int> mapActors)) return false;

            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                bool hasTool = self.HasTool(a_actorId, out int _, a_tool);
                bool toolAvailable = self.IsToolAvailable(a_actorId, out int bestTool, a_tool);

                foreach (int targetId in mapActors) {
                    if (a_actionArchetype.CanPerformWithMap(a_actorId, targetId, toolMap)) targets.Add(targetId);
                }

                if (hasTool) {
                    ActorUtils.SortByDistance(a_actorId, ref targets);
                    foreach (int targetId in targets) {
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.ToolUse);
                        if (a_actionArchetype.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }

                if (toolAvailable && targets.Count > 0) {
                    IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.ToolUse);
                    if (self.CanPerform(a_actorId, bestTool, GlobalVars_Actions.Instance.Archetype_Use)) {
                        ActionsModule.ActionDefinition activation = toolMap.m_activationLogic;
                        if (activation.TryExecute(a_actorId, bestTool, GlobalVars_Actions.Instance.Archetype_Use, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    }
                }
                return false;
            }
        }

        // ================================================================ tools

        [Restores(I, "IsSpecificTool")]
        public static bool IsSpecificTool(IW_Instance self, int a_toolId, ToolActorType a_specificToolType) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_toolId, out Actor tool)) return false;
            return Actor.__f_m_actorType(tool) == a_specificToolType;
        }

        [Restores(I, "HasTool")]
        public static bool HasTool(IW_Instance self, int a_actorId, out int a_toolId, ToolActorType a_specificToolType) {
            a_toolId = 0;
            if (!ToolInteractorModule.Component.Components.TryGet(a_actorId, out ToolInteractorModule.Component toolC)) return false;
            if (a_specificToolType != null && !self.IsSpecificTool(toolC.ToolActorId, a_specificToolType)) return false;
            a_toolId = toolC.ToolActorId;
            return a_toolId > 0;
        }

        // Nearest usable tool on the industry's tool docks: the tool docked right now, or the dock's last docked
        // tool when it is free again.
        [Restores(I, "IsToolAvailable")]
        public static bool IsToolAvailable(IW_Instance self, int a_actorId, out int a_bestTool, ToolActorType a_specificToolType) {
            a_bestTool = -1;
            float best = float.MaxValue;
            if (!IW_PosC.Components.TryGet(a_actorId, out IW_PosC actorPosC)) return false;
            IW_PosC.LevelPosition actorPosition = IW_PosC.__f_m_levelPosition(ref actorPosC);

            foreach (int dockId in self.ToolDocks) {
                ToolStationModule.Component stationC = ToolStationModule.Component.Components.Get(dockId);
                int dockedTool = stationC.ToolId;
                if (dockedTool > 0) {
                    if (a_specificToolType != null && !self.IsSpecificTool(dockedTool, a_specificToolType)) continue;
                    if (!IW_PosC.Components.TryGet(dockedTool, out IW_PosC toolPosC)) continue;
                    if (!GridHelper.TryGetDistance(IW_PosC.__f_m_levelPosition(ref toolPosC), actorPosition, out int distance)) continue;
                    if (best > (float)distance) {
                        best = (float)distance;
                        a_bestTool = dockedTool;
                    }
                }

                if (!ToolUtils.TryFindLastDockedTool(dockId, out int lastTool, true)) continue;
                if (!ToolUtils.IsToolFree(lastTool)) continue;
                if (a_specificToolType != null && !self.IsSpecificTool(lastTool, a_specificToolType)) continue;
                if (!IW_PosC.Components.TryGet(lastTool, out IW_PosC lastPosC)) continue;
                if (!GridHelper.TryGetDistance(IW_PosC.__f_m_levelPosition(ref lastPosC), actorPosition, out int lastDistance)) continue;
                if (best > (float)lastDistance) {
                    best = (float)lastDistance;
                    a_bestTool = lastTool;
                }
            }
            return a_bestTool >= 0;
        }
    }
}
