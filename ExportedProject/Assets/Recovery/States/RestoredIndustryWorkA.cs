using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Actions.Scheduling.Modules;
using Core.Actors.Makers;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Alerts;
using Core.Calendar;
using Core.Common;
using Core.Events;
using Core.Feelings;
using Core.GameData;
using Core.Grids;
using Core.InputOutput;
using Core.Localization;
using Core.Lookups;
using Core.Managers.Common;
using Core.Recipes;
using Core.ToolActions;
using Core.Tools.Extensions;
using Core.Transitions;
using Core.Utils;
using UnityEngine;
using IW_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using IW_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using IW_Instance = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance;
using IW_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using IW_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using IW_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using IW_Task = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Task;

namespace GGT.Recovery.States {
    // IndustryWorkScheduleManager.Instance, first half: lifetime, event listeners, zone tracking and the action search
    // that ScheduleSystem.TryUseScheduleManager reaches through IScheduleManagerInstance.TryGetAction.
    //
    //   TryGetAction (SimThread, one worker per call)
    //     1. pending outfit change            -> Archetype_ChangeClothes on the worker itself
    //     2. CacheIndustryResources / GetPriorityResources (second half of the type), WorkerData.Populate
    //     3. TryGetItemWork
    //          repeat modules, then continue the task stored in IndustryWorkComponent (collect outputs -> store,
    //          collect inputs -> deliver, auto forager), then priority modules / tasks, item work for the items in
    //          demand (TryItemTasks) and in excess (TryProcessExcess), cleanup modules / tasks, store what is held,
    //          low priority modules / tasks, return the tool, dump the backpack
    //     4. nothing found                    -> Archetype_Idle on the worker itself, task = Idle
    //
    // The other half of the type (TryPickUpFromGround .. TryRemoveActor, .ctor, .cctor) is restored by
    // RestoredIndustryWorkB; everything here calls those through the game methods.
    // Also here: the explicit IScheduleManagerInstance.SetOwnerId of the instance and
    // IndustryWorkScheduleManager.Task.IsValidTarget (TryProcessTask needs it).
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (StorageModule.Components, PositionModule.Components, ...): same
    // object, the module-level getters are placeholders.
    public static class RestoredIndustryWorkA {
        const string IWSM_I = "Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager/Instance";
        const string IWSM_TASK = "Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager/Task";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";

        // Actor.Zones / Actor.GetZonesNoEvent, as the native code inlines them.
        static HashSet<int> ActorZones(Actor a_actor, bool a_triggerEvent) {
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(a_triggerEvent);
            return Actor.__f_m_zones(a_actor);
        }

        // ================================================================ lifetime

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself: Name, OwnerId, InitInternal).
        [Restores(IWSM_I, ISMI_SETOWNER)]
        public static void SetOwnerId(IW_Instance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        [Restores(IWSM_I, "InitInternal")]
        public static void InitInternal(IW_Instance self) {
            if (self.OwnerId == -1)
                throw new Exception("No owner found for Industry Schedule: " + self.Source.name + ".  Required for Industry Work Managers");
            IScheduleManagerInstance.CreateModules(self.Source.m_priorityModules, out IW_Instance.__f_m_priorityModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_resourceModules, out IW_Instance.__f_m_resourceModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_cleanupModules, out IW_Instance.__f_m_cleanupModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_lowPriorityModules, out IW_Instance.__f_m_lowPriorityModules(self));
            self.CacheAllZoneData();
            self.CacheIndustryResources();
            self.GetPriorityResources(-1);
            self.RegisterEventListeners();
        }

        [Restores(IWSM_I, "OnCreatedInternal")]
        public static void OnCreatedInternal(IW_Instance self) { }

        [Restores(IWSM_I, "OnDisposeInternal")]
        public static void OnDisposeInternal(IW_Instance self) {
            self.DeregisterEventListeners();
            self.ClearBaseData();
            IW_Instance.__f_m_linkedZones(self).Clear();
        }

        [Restores(IWSM_I, "CreateModules")]
        public static void CreateModules(IW_Instance self) {
            IScheduleManagerInstance.CreateModules(self.Source.m_priorityModules, out IW_Instance.__f_m_priorityModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_resourceModules, out IW_Instance.__f_m_resourceModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_cleanupModules, out IW_Instance.__f_m_cleanupModules(self));
            IScheduleManagerInstance.CreateModules(self.Source.m_lowPriorityModules, out IW_Instance.__f_m_lowPriorityModules(self));
        }

        // Gives every module list (priority, resource, cleanup, low priority) the chance to repeat its last action.
        [Restores(IWSM_I, "TryRepeatModule")]
        public static bool TryRepeatModule(IW_Instance self, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_schedule, ref IW_ActionMapC a_mapC) {
            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_priorityModules(self), self, true, a_actorId, a_time, ref a_schedule, ref a_mapC)) return true;
            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_resourceModules(self), self, true, a_actorId, a_time, ref a_schedule, ref a_mapC)) return true;
            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_cleanupModules(self), self, true, a_actorId, a_time, ref a_schedule, ref a_mapC)) return true;
            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_lowPriorityModules(self), self, true, a_actorId, a_time, ref a_schedule, ref a_mapC)) return true;
            return false;
        }

        // ================================================================ event listeners

        [Restores(IWSM_I, "RegisterEventListeners")]
        public static void RegisterEventListeners(IW_Instance self) {
            ActorManager.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            ActorManager.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnPropZonesChanged.AddListener(new Action<int, HashSet<int>, HashSet<int>>(self.EVENT_OnPropZonesChanged));
            GlobalEvents.OnPropMoved.AddListener(new Action<int, IW_LevelPosition>(self.EVENT_OnPropMoved));
            GlobalEvents.OnZoneCellModified.AddListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
            GlobalEvents.OnZoneTransitionUpdated.AddListener(new Action<int, int, bool>(self.EVENT_OnZoneTransitionUpdated));
            GlobalEvents.OnItemEnterStorage.AddListener(new Action<int, int>(self.EVENT_OnItemEnterStorage));
            GlobalEvents.OnItemDropped.AddListener(new Action<int, int>(self.EVENT_OnItemDropped));
            InputOutputData.OnDesiresUpdated.AddListener(new Action<InputOutputData>(self.EVENT_OnDesiresUpdated));
        }

        [Restores(IWSM_I, "DeregisterEventListeners")]
        public static void DeregisterEventListeners(IW_Instance self) {
            ActorManager.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            ActorManager.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnPropZonesChanged.RemoveListener(new Action<int, HashSet<int>, HashSet<int>>(self.EVENT_OnPropZonesChanged));
            GlobalEvents.OnPropMoved.RemoveListener(new Action<int, IW_LevelPosition>(self.EVENT_OnPropMoved));
            GlobalEvents.OnZoneCellModified.RemoveListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
            GlobalEvents.OnZoneTransitionUpdated.RemoveListener(new Action<int, int, bool>(self.EVENT_OnZoneTransitionUpdated));
            GlobalEvents.OnItemEnterStorage.RemoveListener(new Action<int, int>(self.EVENT_OnItemEnterStorage));
            GlobalEvents.OnItemDropped.RemoveListener(new Action<int, int>(self.EVENT_OnItemDropped));
            InputOutputData.OnDesiresUpdated.RemoveListener(new Action<InputOutputData>(self.EVENT_OnDesiresUpdated));
        }

        // The owner moving re-evaluates the linked zones; any other prop is added or removed by its new zones.
        [Restores(IWSM_I, "EVENT_OnPropMoved")]
        public static void EVENT_OnPropMoved(IW_Instance self, int a_id, IW_LevelPosition a_new) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_id, out Actor actor)) return;
            if (a_id == self.OwnerId) {
                self.OnOwnerMoved();
                return;
            }
            self.OnZoneChange(a_id, ActorZones(actor, false));
        }

        [Restores(IWSM_I, "OnZoneChange")]
        public static void OnZoneChange(IW_Instance self, int a_id, HashSet<int> a_newZones) {
            bool inZone = a_newZones.ContainsAny(IW_Instance.__f_m_linkedZones(self));
            bool tracked = self.AllZoneActors.Contains(a_id);
            if (inZone && tracked) return;
            if (tracked) {
                self.TryRemoveActor(a_id);
                return;
            }
            if (inZone) self.TryAddNewActor(a_id);
        }

        [Restores(IWSM_I, "OnOwnerMoved")]
        public static void OnOwnerMoved(IW_Instance self) {
            if (!ActorManager.Instance.m_actors.TryGetValue(self.OwnerId, out Actor owner)) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                ZonedPropActorType.GetZones(self.OwnerId, true, ref zones);
                if (IW_Instance.__f_m_linkedZones(self).GetChanges(zones, out int added, out int removed)) self.CacheAllZoneData();
            }
        }

        [Restores(IWSM_I, "EVENT_OnPropZonesChanged")]
        public static void EVENT_OnPropZonesChanged(IW_Instance self, int a_id, HashSet<int> a_oldZones, HashSet<int> a_newZones) => self.OnZoneChange(a_id, a_newZones);

        [Restores(IWSM_I, "EVENT_OnItemEnterStorage")]
        public static void EVENT_OnItemEnterStorage(IW_Instance self, int a_id, int a_storageId) => self.RemoveGroundItem(a_id);

        [Restores(IWSM_I, "EVENT_OnItemDropped")]
        public static void EVENT_OnItemDropped(IW_Instance self, int a_id, int a_storageId) {
            if (!ZonedPropActorType.IsInZone(a_id, IW_Instance.__f_m_linkedZones(self))) return;
            if (ActorManager.Instance.GetActorType(a_id) is ItemActorType item) self.AddGroundItem(a_id, item);
        }

        [Restores(IWSM_I, "AddGroundItem")]
        public static void AddGroundItem(IW_Instance self, int a_actorId, ItemActorType a_type) {
            IW_Instance.__f_m_groundItems(self).Add(a_actorId);
            IW_Instance.__f_m_groundItemsByType(self).TryAdd(a_type, new HashSet<int>());
            IW_Instance.__f_m_groundItemsByType(self)[a_type].Add(a_actorId);
            IW_Instance.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(IWSM_I, "RemoveGroundItem")]
        public static void RemoveGroundItem(IW_Instance self, int a_actorId) {
            if (!IW_Instance.__f_m_groundItems(self).Remove(a_actorId)) return;
            foreach (KeyValuePair<ItemActorType, HashSet<int>> pair in IW_Instance.__f_m_groundItemsByType(self)) pair.Value.Remove(a_actorId);
            IW_Instance.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(IWSM_I, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(IW_Instance self, Actor a_obj) {
            if (!self.ShouldTrackActor(Actor.__f_m_actorType(a_obj))) return;
            HashSet<int> linkedZones = IW_Instance.__f_m_linkedZones(self);
            if (linkedZones.ContainsAny(ActorZones(a_obj, true))) self.TryAddNewActor(a_obj);
        }

        [Restores(IWSM_I, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(IW_Instance self, int a_obj) => self.TryRemoveActor(a_obj);

        [Restores(IWSM_I, "EVENT_OnDesiresUpdated")]
        public static void EVENT_OnDesiresUpdated(IW_Instance self, InputOutputData a_data) => IW_Instance.__f_m_possiblePendingUpdates(self) = true;

        // ================================================================ zones

        [Restores(IWSM_I, "EVENT_OnZoneFootprintModified")]
        public static void EVENT_OnZoneFootprintModified(IW_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) {
            if (a_isAdd) self.EVENT_OnZoneFootprintAdded(a_zoneId, a_grid, a_cellIndex);
            else self.EVENT_OnZoneFootprintRemoved(a_zoneId, a_grid, a_cellIndex);
        }

        // A cell joined one of the linked zones: start tracking the actors standing on it.
        [Restores(IWSM_I, "EVENT_OnZoneFootprintAdded")]
        public static void EVENT_OnZoneFootprintAdded(IW_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!IW_Instance.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (self.AllZoneActors.Contains(actorId)) continue;
                self.TryAddNewActor(actorId);
            }
        }

        [Restores(IWSM_I, "EVENT_OnZoneFootprintRemoved")]
        public static void EVENT_OnZoneFootprintRemoved(IW_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!IW_Instance.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (!self.AllZoneActors.Contains(actorId)) continue;
                self.TryRemoveActor(actorId);
            }
        }

        [Restores(IWSM_I, "EVENT_OnZoneTransitionUpdated")]
        public static void EVENT_OnZoneTransitionUpdated(IW_Instance self, int a_transitionId, int a_zoneId, bool a_isAdd) {
            if (IW_Instance.__f_m_linkedZones(self).Contains(a_zoneId)) self.RefreshZoneTransitions();
        }

        // Compares the zones linked to the owner now (through transitions) with the cached set and connects /
        // disconnects the difference.
        [Restores(IWSM_I, "RefreshZoneTransitions")]
        public static void RefreshZoneTransitions(IW_Instance self) {
            if (!RuntimeDataManager.Instance.TryGetModule(out TransitionManager transitions)) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                ZonedPropActorType.GetZones(self.OwnerId, true, ref zones);
                using (ThreadSafeListPool<int>.Get(out List<int> added))
                using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                    IW_Instance.__f_m_linkedZones(self).GetChanges(zones, ref added, ref removed);
                    foreach (int zoneId in added) self.ConnectZone(zoneId);
                    foreach (int zoneId in removed) self.DisconnectZone(zoneId);
                }
            }
        }

        // Links a zone and offers every actor on the zone's level to TryAddNewActor.
        [Restores(IWSM_I, "ConnectZone")]
        public static void ConnectZone(IW_Instance self, int a_zoneId) {
            if (IW_Instance.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            if (!PositionModule.Component.Components.TryGet(a_zoneId, out PositionModule.Component positionC)) return;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[(int)IW_LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC))];
            if (grid == null) return;
            IW_Instance.__f_m_linkedZones(self).Add(a_zoneId);
            foreach (int actorId in grid.Actors) self.TryAddNewActor(actorId);
        }

        // Unlinks a zone and drops every tracked actor that stands in it.
        [Restores(IWSM_I, "DisconnectZone")]
        public static void DisconnectZone(IW_Instance self, int a_zoneId) {
            if (!IW_Instance.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            IW_Instance.__f_m_linkedZones(self).Remove(a_zoneId);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> toRemove)) {
                foreach (int actorId in self.AllZoneActors) {
                    if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (!ActorZones(actor, false).Contains(a_zoneId)) continue;
                    toRemove.Add(Actor.__f_m_id(actor));
                }
                foreach (int actorId in toRemove) self.TryRemoveActor(actorId);
            }
        }

        [Restores(IWSM_I, "ClearBaseData")]
        public static void ClearBaseData(IW_Instance self) {
            self.AllZoneActors.Clear();
            IW_Instance.__f_m_groundItems(self).Clear();
            IW_Instance.__f_m_groundItemsByType(self).Clear();
            self.m_makers.Clear();
            self.m_canDepositStorage.Clear();
            self.m_canWithdrawStorage.Clear();
            IW_Instance.__f_m_producerOutputStorage(self).Clear();
            self.ActionsByMap.Clear();
            self.ActionsByArchetype.Clear();
            IW_Instance.__f_m_actions(self).Clear();
            self.ToolDocks.Clear();
            self.RuntimeWorkerData.Clear();
        }

        // ================================================================ action search

        [Restores(IWSM_I, "TryGetOrCreateWorkerData")]
        public static bool TryGetOrCreateWorkerData(IW_Instance self, int a_actorId, out WorkerData a_data) {
            a_data = null;
            if (!self.IsStillWorker(a_actorId)) return false;
            if (!self.RuntimeWorkerData.TryGetValue(a_actorId, out a_data)) {
                a_data = new WorkerData(a_actorId);
                self.RuntimeWorkerData[a_actorId] = a_data;
            }
            if (a_data.IsPopulated) return true;
            if (!IW_ScheduleC.Components.TryGet(a_actorId, out IW_ScheduleC scheduleC)) return false;
            a_data.Populate(CalendarManager.Instance.m_time, ref scheduleC, self);
            return true;
        }

        [Restores(IWSM_I, "TryGetAction")]
        public static bool TryGetAction(IW_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC,
            out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (self.Source.Disabled) return false;
            IW_Instance.__f_m_possiblePendingUpdates(self) = false;
            if (!self.RuntimeWorkerData.ContainsKey(a_actorId)) self.RuntimeWorkerData[a_actorId] = new WorkerData(a_actorId);
            self.CurrentActions[a_actorId] = -1;
            if (!IndustryWorkComponent.Components.Has(a_actorId)) IndustryWorkComponent.Components.Add(a_actorId, default(IndustryWorkComponent), false, false);

            // A worker with a pending outfit change (work clothes on / off) changes first.
            if (NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npcDefC)) {
                List<Core.NPC.NPCVisualDefinition_Outfit_BaseSO> pendingAdd = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPending(ref npcDefC);
                List<Core.NPC.NPCVisualDefinition_Outfit_BaseSO> pendingRemove = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref npcDefC);
                if ((pendingAdd != null && pendingAdd.Count > 0) || (pendingRemove != null && pendingRemove.Count > 0)) {
                    ActionArchetype changeClothes = GlobalVars_Actions.Instance.Archetype_ChangeClothes;
                    CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
                    if (self.CanPerform(a_actorId, a_actorId, changeClothes) &&
                        changeClothes.TryExecute(a_actorId, a_actorId, time, ref a_scheduleC, ref a_actionMapC, false, true)) {
                        self.CurrentActions[a_actorId] = a_scheduleC.ActiveLogicId;
                        return true;
                    }
                }
            }

            // native: reads the last TaskHistory entry here (State == 2, then CalendarManager's data); the value it
            // computed from them is not used any more, only the reads are left (an empty, non-null history throws
            // there as well).
            if (a_scheduleC.TaskHistory != null) {
                IW_ScheduleC.HistoryInfo lastTask = a_scheduleC.TaskHistory[a_scheduleC.TaskHistory.Count - 1];
            }
            self.CacheIndustryResources();
            self.GetPriorityResources(a_actorId);
            self.RuntimeWorkerData[a_actorId].Populate(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, self);
            if (self.TryGetItemWork(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) {
                self.CurrentActions[a_actorId] = a_scheduleC.ActiveLogicId;
                return true;
            }

            // Nothing to do: idle. Reported as handled either way so the default manager does not step in.
            ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
            CalendarTime idleTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (self.CanPerform(a_actorId, a_actorId, idle)) idle.TryExecute(a_actorId, a_actorId, idleTime, ref a_scheduleC, ref a_actionMapC, false, true);
            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Idle);
            return true;
        }

        [Restores(IWSM_I, "TryGetItemWork")]
        public static bool TryGetItemWork(IW_Instance self, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            IndustryWorkComponent workC = IndustryWorkComponent.Components.Get(a_actorId);

            if (self.TryRepeatModule(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;

            // Carry on with the multi-step task of the previous action.
            switch (workC.CurrentTask) {
                case IW_ETask.CollectMakerOutputs:
                    if (self.TryCollectFromMakers(workC.TargetItem, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    if (self.TryStoreHeldItems(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    break;
                case IW_ETask.StoreHeldItems:
                    if (self.TryStoreHeldItems(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    break;
                case IW_ETask.CollectMakerInputs:
                    if (self.TryCollectMakerIngredients(a_actorId, workC.TargetRecipe, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    if (self.TryDeliverMakerIngredients(a_actorId, workC.TargetRecipe, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    break;
                case IW_ETask.DeliverMakerInputs:
                    if (self.TryDeliverMakerIngredients(a_actorId, workC.TargetRecipe, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    break;
                case IW_ETask.UseAutoForager:
                    if (self.TryAutoForage(workC.TargetItem, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    break;
            }

            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.Idle);

            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_priorityModules(self), self, false, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryProcessTasks(self.Source.m_priorityTasks, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;

            if (!storageC.IsFull) {
                if (self.TryItemTasks(IW_Instance.__f_m_sortedHighPriorityDemand(self), a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryProcessExcess(IW_Instance.__f_m_excessItems(self), a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }

            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_cleanupModules(self), self, false, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryProcessTasks(self.Source.m_cleanupTasks, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryStoreHeldItems(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            if (IScheduleManagerInstance.TryExecuteModules(IW_Instance.__f_m_lowPriorityModules(self), self, false, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryProcessTasks(self.Source.m_lowPriorityTasks, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;

            if (self.HasTool(a_actorId, out int toolId, null) &&
                IW_Instance.TryReturnTool(self, a_actorId, toolId, self.ToolDocks, a_time, ref a_scheduleC, ref a_actionMapC)) return true;

            return self.TryDumpStorage(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC);
        }

        // s_canStore[item] = can the worker put the item somewhere in the zone (deposit makers count when a maker
        // of the zone wants the item).
        static void CacheCanStore(IW_Instance self, List<ItemActorType> a_items, int a_actorId) {
            IW_Instance.__f_s_canStore().Clear();
            foreach (ItemActorType item in a_items) {
                Dictionary<ItemActorType, bool> canStore = IW_Instance.__f_s_canStore();
                WorkerData workerData = self.RuntimeWorkerData[a_actorId];
                bool desiredForMaker = self.IsDesiredForMaker(item);
                canStore[item] = workerData.CanFitInZone(self, item, desiredForMaker);
            }
        }

        // An item without an entry counts as storable.
        static bool CannotStore(ItemActorType a_item) => IW_Instance.__f_s_canStore().TryGetValue(a_item, out bool canStore) && !canStore;

        // Work for the items in demand, most wanted first; one pass over the list per kind of work.
        [Restores(IWSM_I, "TryItemTasks")]
        public static bool TryItemTasks(IW_Instance self, List<ItemActorType> a_items, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            CacheCanStore(self, a_items, a_actorId);

            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                foreach (ScheduleManagerModule module in IW_Instance.__f_m_resourceModules(self)) {
                    if (module.TryGetActionForItem(self, item, a_actorId, a_time, false, ref a_scheduleC, ref a_actionMapC)) return true;
                }
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryCollectFromMakers(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryCollectMakerIngredients(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryPickUpFromGround(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryProducerOutput(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryAutoForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        // Work for the items the zone has too much of.
        [Restores(IWSM_I, "TryProcessExcess")]
        public static bool TryProcessExcess(IW_Instance self, List<ItemActorType> a_items, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            CacheCanStore(self, a_items, a_actorId);

            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                foreach (ScheduleManagerModule module in IW_Instance.__f_m_resourceModules(self)) {
                    if (module.TryGetActionForItem(self, item, a_actorId, a_time, false, ref a_scheduleC, ref a_actionMapC)) return true;
                }
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryPickUpFromGround(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            foreach (ItemActorType item in a_items) {
                if (CannotStore(item)) continue;
                if (self.TryCollectFromMakers(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryCollectMakerIngredients(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryProducerOutput(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                if (self.TryAutoForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        [Restores(IWSM_I, "TryProcessTasks")]
        public static bool TryProcessTasks(IW_Instance self, IW_Task[] a_tasks, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            if (a_tasks == null) return false;
            for (int i = 0; i < a_tasks.Length; i++) {
                if (self.TryProcessTask(a_tasks[i], a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        // A task = archetypes x optional tools. Tool actions come first; without a tool in hand the zone's actions
        // of each archetype are collected (valid targets only), sorted by distance and tried nearest first.
        [Restores(IWSM_I, "TryProcessTask")]
        public static bool TryProcessTask(IW_Instance self, IW_Task a_task, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                ActionArchetype[] archetypes = a_task.Archetypes;
                for (int i = 0; i < archetypes.Length; i++) {
                    ActionArchetype archetype = archetypes[i];
                    ToolActorType[] tools = a_task.OptionalTools;
                    for (int j = 0; j < tools.Length; j++) {
                        if (self.TryGetToolAction(tools[j], archetype, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    }
                    if (ToolInteractorModule.Component.Components.TryGet(a_actorId, out ToolInteractorModule.Component toolC) && toolC.ToolActorId > 0) continue;
                    if (!self.ActionsByArchetype.TryGetValue(archetype, out HashSet<int> actions)) continue;
                    foreach (int actionActor in actions) {
                        if (!a_task.IsValidTarget(actionActor)) continue;
                        targets.AddUnique(actionActor);
                    }
                }

                ActorUtils.SortByDistance(a_actorId, ref targets);
                foreach (int target in targets) {
                    ActionArchetype[] taskArchetypes = a_task.Archetypes;
                    for (int i = 0; i < taskArchetypes.Length; i++) {
                        ActionArchetype archetype = taskArchetypes[i];
                        if (!self.ActionsByArchetype.TryGetValue(archetype, out HashSet<int> actions)) continue;
                        if (!actions.Contains(target)) continue;
                        if (archetype.TryExecute(a_actorId, target, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                return false;
            }
        }
        // ================================================================ maker inputs

        // Any recipe that outputs a_item: fetch what its makers are missing.
        [Restores(IWSM_I, "TryCollectMakerIngredients")]
        public static bool TryCollectMakerIngredients(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            if (!IW_Instance.__f_m_makerResources(self).Contains(a_item)) return false;
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            if (storageC.IsFull) return false;
            DataLookup_Recipe lookup = DataLookupManager.Instance.Get<DataLookup_Recipe>();
            if (!lookup.RecipesWithOutput.TryGetValue(a_item, out List<Recipe> recipes)) return false;
            foreach (Recipe recipe in recipes) {
                if (self.TryCollectMakerIngredients(a_actorId, recipe, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        // For every maker the worker may deposit to (nearest first): the ingredients of a_recipe that the maker's
        // input storage plus the worker's backpack do not cover yet are fetched from storage / the ground, through
        // the resource modules, or produced (producer output, forage, auto forager).
        [Restores(IWSM_I, "TryCollectMakerIngredients")]
        public static bool TryCollectMakerIngredients(IW_Instance self, int a_actorId, Recipe a_recipe, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            if (a_recipe == null) return false;
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            using (ThreadSafeListPool<int>.Get(out List<int> makerIds)) {
                workerData.GetValidMakers(true, a_recipe, ref makerIds, true, true);
                IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
                using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> missing))
                using (ThreadSafeListPool<int>.Get(out List<int> sources)) {
                    foreach (int makerId in makerIds) {
                        if (!self.m_makers.TryGetValue(makerId, out MakerModule.Ref makerRef)) continue;
                        if (!IW_StorageC.Components.TryGet(makerRef.InputId, out IW_StorageC inputC)) continue;

                        missing.Clear();
                        Recipe.Ingredient[] inputs = a_recipe.m_inputs;
                        for (int i = 0; i < inputs.Length; i++) {
                            Recipe.Ingredient ingredient = inputs[i];
                            int inMaker = inputC.StoredItems.GetQuantity(ingredient.Item);
                            int held = storageC.StoredItems.GetQuantity(ingredient.Item);
                            if (held + inMaker < ingredient.Quantity) missing.Add(ingredient.Item);
                        }
                        if (missing.Count <= 0) continue;

                        foreach (ItemActorType item in missing) {
                            if (!storageC.CanAdd(item, out IW_StorageC.EAddStatus addStatus, true)) continue;
                            if (!workerData.CanFitInDepositMaker(self, item)) continue;

                            sources.Clear();
                            StorageUtils.GetEasyItemSources(item, a_actorId, self.RuntimeWorkerData[a_actorId].CanWithdrawStorage, IW_Instance.__f_m_groundItemsByType(self), ref sources);
                            foreach (int source in sources) {
                                // Ground items are picked up, everything else is taken out of its storage.
                                bool onGround = IW_Instance.__f_m_groundItems(self).Contains(source);
                                IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectMakerInputs, a_recipe, item);
                                ActionArchetype archetype = onGround ? GlobalVars_Actions.Instance.Archetype_PickUp : GlobalVars_Actions.Instance.Archetype_ItemTake;
                                if (!self.CanPerform(a_actorId, source, archetype)) continue;
                                if (archetype.TryExecute(a_actorId, source, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                            }

                            foreach (ScheduleManagerModule module in IW_Instance.__f_m_resourceModules(self)) {
                                if (!module.TryGetActionForItem(self, item, a_actorId, a_time, true, ref a_scheduleC, ref a_actionMapC)) continue;
                                IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectMakerInputs, a_recipe, item);
                                return true;
                            }

                            if (self.TryProducerOutput(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC) ||
                                self.TryForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC) ||
                                self.TryAutoForage(item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) {
                                IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectMakerInputs, a_recipe, item);
                                return true;
                            }
                        }
                    }
                    return false;
                }
            }
        }

        // Puts what the worker carries (most wanted first) into the input storage of a maker that can run a_recipe.
        [Restores(IWSM_I, "TryDeliverMakerIngredients")]
        public static bool TryDeliverMakerIngredients(IW_Instance self, int a_actorId, Recipe a_recipe, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            if (a_recipe == null) return false;
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            if (storageC.IsEmpty) return false;
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            using (ThreadSafeListPool<int>.Get(out List<int> makerIds)) {
                workerData.GetValidMakers(true, a_recipe, ref makerIds, false, true);
                using (ThreadSafeListPool<int>.Get(out List<int> inputStorages)) {
                    foreach (int makerId in makerIds) {
                        if (!self.m_makers.TryGetValue(makerId, out MakerModule.Ref makerRef)) continue;
                        inputStorages.Add(makerRef.InputId);
                    }
                    using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> heldItems)) {
                        workerData.GetBackpackContentsByDemand(self, ref heldItems);
                        using (ThreadSafeListPool<int>.Get(out List<int> sortedStorages)) {
                            foreach (ItemActorType item in heldItems) {
                                sortedStorages.Clear();
                                StorageUtils.FindBestStorageForItem(item, a_actorId, inputStorages, ref sortedStorages);
                                foreach (int storageId in sortedStorages) {
                                    IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.DeliverMakerInputs, a_recipe, item);
                                    if (!InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(storageId, out InventoryModuleBase<Recipe>.Component inventoryC)) continue;
                                    ActionArchetype place = GlobalVars_Actions.Instance.Archetype_ItemPlace;
                                    int makerActor = inventoryC.ActorId;
                                    if (!self.CanPerform(a_actorId, makerActor, place)) continue;
                                    if (place.TryExecute(a_actorId, makerActor, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                                }
                            }
                            return false;
                        }
                    }
                }
            }
        }

        // ================================================================ storing

        // Every carried item type (most wanted first) goes, in this order of preference, to: a maker that turns it
        // into something the zone needs, a maker that turns it into one of the excess items' recipes (backfill),
        // plain storage.
        [Restores(IWSM_I, "TryStoreHeldItems")]
        public static bool TryStoreHeldItems(IW_Instance self, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            if (storageC.IsEmpty) return false;
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            InputOutputData ioData = InputOutputSO.Instance.__f_m_inputOutputData(GameDataManager.Instance.m_inputOutput);
            using (ThreadSafeListPool<int>.Get(out List<int> makerStorages))
            using (ThreadSafeListPool<int>.Get(out List<int> sortedStorages))
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> heldItems)) {
                workerData.GetBackpackContentsByDemand(self, ref heldItems);
                foreach (ItemActorType item in heldItems) {
                    if (ioData.Desires.TryGetValue(item, out Dictionary<ItemActorType, int> desires)) {
                        sortedStorages.Clear();
                        makerStorages.Clear();
                        self.GetDesiredMakerInputStorage(a_actorId, item, desires, ref makerStorages);
                        StorageUtils.FindBestStorageForItem(item, a_actorId, makerStorages, ref sortedStorages);
                        foreach (int storageId in sortedStorages) {
                            IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.StoreHeldItems, item);
                            if (!InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(storageId, out InventoryModuleBase<Recipe>.Component inventoryC)) continue;
                            ActionArchetype place = GlobalVars_Actions.Instance.Archetype_ItemPlace;
                            int makerActor = inventoryC.ActorId;
                            if (!self.CanPerform(a_actorId, makerActor, place)) continue;
                            if (place.TryExecute(a_actorId, makerActor, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                        }
                    }

                    sortedStorages.Clear();
                    makerStorages.Clear();
                    self.GetBackfillMakerInputStorage(a_actorId, item, ref makerStorages);
                    StorageUtils.FilterStorageByCanAdd(item, a_actorId, makerStorages, ref sortedStorages);
                    foreach (int storageId in sortedStorages) {
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.StoreHeldItems, item);
                        if (!InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(storageId, out InventoryModuleBase<Recipe>.Component inventoryC)) continue;
                        ActionArchetype place = GlobalVars_Actions.Instance.Archetype_ItemPlace;
                        int makerActor = inventoryC.ActorId;
                        if (!self.CanPerform(a_actorId, makerActor, place)) continue;
                        if (place.TryExecute(a_actorId, makerActor, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }

                    sortedStorages.Clear();
                    StorageUtils.FindBestStorageForItem(item, a_actorId, workerData.CanDepositStorage, ref sortedStorages);
                    foreach (int storageId in sortedStorages) {
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.StoreHeldItems, item);
                        ActionArchetype place = GlobalVars_Actions.Instance.Archetype_ItemPlace;
                        if (!self.CanPerform(a_actorId, storageId, place)) continue;
                        if (place.TryExecute(a_actorId, storageId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                return false;
            }
        }

        // Last resort: nothing could take what the worker carries. One "storage failed" alert per carried item type,
        // then everything is dropped on the ground.
        [Restores(IWSM_I, "TryDumpStorage")]
        public static bool TryDumpStorage(IW_Instance self, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            if (storageC.IsEmpty) return false;
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> types)) {
                storageC.StoredItems.GetStoredTypes(ref types);
                foreach (ItemActorType type in types) {
                    LocalizedString text = new LocalizedString("Alerts/Event/StorageFail");
                    text.SetParameter("VALUE", type.m_displayName);
                    AlertManager.Instance.AddAlertEvent(a_actorId, text, (FeelingsDataSource.EFeeling)(-1));
                }
                IW_StorageC.DropAll(a_actorId, true);
                return true;
            }
        }

        // Highest demand first.
        [Restores(IWSM_I, "SortByDemand")]
        public static int SortByDemand(IW_Instance self, ItemActorType a_A, ItemActorType a_B) {
            int demandA = IW_Instance.__f_m_resourceDemand(self).GetValueOrDefault(a_A);
            int demandB = IW_Instance.__f_m_resourceDemand(self).GetValueOrDefault(a_B);
            if (demandB < demandA) return -1;
            return demandB > demandA ? 1 : 0;
        }

        // Docks the tool at the nearest dock that takes it; with no dock the tool is dropped.
        [Restores(IWSM_I, "TryReturnTool")]
        public static bool TryReturnTool(IScheduleManagerInstance a_manager, int a_agentId, int a_toolId, HashSet<int> a_toolDocks, CalendarTime a_time, ref IW_ScheduleC a_scheduleC,
            ref IW_ActionMapC a_actionMapC) {
            using (ThreadSafeListPool<int>.Get(out List<int> docks)) {
                if (ToolUtils.TryFindDockForTool(a_agentId, a_toolId, a_toolDocks, ref docks)) {
                    foreach (int dock in docks) {
                        ActionArchetype dockTool = GlobalVars_Actions.Instance.Archetype_DockTool;
                        if (!a_manager.CanPerform(a_agentId, dock, dockTool)) continue;
                        if (dockTool.TryExecute(a_agentId, dock, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                ActionArchetype dropTool = GlobalVars_Actions.Instance.Archetype_DropTool;
                if (!a_manager.CanPerform(a_agentId, a_toolId, dropTool)) return false;
                return dropTool.TryExecute(a_agentId, a_toolId, a_time, ref a_scheduleC, ref a_actionMapC, false, true);
            }
        }

        // Input storages of the (enabled) deposit makers that want a_item and can output one of the excess items;
        // one distance-sorted block per excess item.
        [Restores(IWSM_I, "GetBackfillMakerInputStorage")]
        public static void GetBackfillMakerInputStorage(IW_Instance self, int a_actor, ItemActorType a_item, ref List<int> a_makerIds) {
            InputOutputData ioData = InputOutputSO.Instance.__f_m_inputOutputData(GameDataManager.Instance.m_inputOutput);
            WorkerData workerData = self.RuntimeWorkerData[a_actor];
            using (ThreadSafeListPool<int>.Get(out List<int> storages)) {
                foreach (ItemActorType excessItem in IW_Instance.__f_m_excessItems(self)) {
                    storages.Clear();
                    foreach (MakerModule.Ref makerRef in workerData.DepositMakers.Values) {
                        if (ManagedOutputModule.Component.Components.TryGet(makerRef.MakerId, out ManagedOutputModule.Component managedC) && managedC.IsDisabled) continue;
                        if (!ioData.Summaries.TryGetValue(makerRef.MakerId, out IOSummary summary)) continue;
                        if (!summary.DesiredInputQuantities.ContainsKey(a_item)) continue;
                        if (!summary.OutputPotential.ContainsKey(excessItem)) continue;
                        storages.Add(makerRef.InputId);
                    }
                    ActorUtils.SortByDistance(a_actor, ref storages);
                    a_makerIds.AddRange(storages);
                }
            }
        }

        // Input storages of the (enabled) deposit makers that want a_item and can output something that a_item is
        // desired for (a_desires) and that the zone still has demand for.
        [Restores(IWSM_I, "GetDesiredMakerInputStorage")]
        public static void GetDesiredMakerInputStorage(IW_Instance self, int a_actor, ItemActorType a_item, Dictionary<ItemActorType, int> a_desires, ref List<int> a_makerIds) {
            InputOutputData ioData = InputOutputSO.Instance.__f_m_inputOutputData(GameDataManager.Instance.m_inputOutput);
            WorkerData workerData = self.RuntimeWorkerData[a_actor];
            if (!IW_Instance.__f_m_makerResources(self).ContainsAny(a_desires.Keys)) return;
            foreach (KeyValuePair<ItemActorType, int> desire in a_desires) {
                if (!IW_Instance.__f_m_resourceDemand(self).TryGetValue(desire.Key, out int demand) || demand <= 0) continue;
                foreach (MakerModule.Ref makerRef in workerData.DepositMakers.Values) {
                    if (ManagedOutputModule.Component.Components.TryGet(makerRef.MakerId, out ManagedOutputModule.Component managedC) && managedC.IsDisabled) continue;
                    if (!ioData.Summaries.TryGetValue(makerRef.MakerId, out IOSummary summary)) continue;
                    if (!summary.DesiredInputQuantities.ContainsKey(a_item)) continue;
                    if (!summary.OutputPotential.ContainsKey(desire.Key)) continue;
                    a_makerIds.Add(makerRef.InputId);
                }
            }
        }

        // ================================================================ maker outputs

        // Takes a_item out of the nearest maker output storage that holds it.
        [Restores(IWSM_I, "TryCollectFromMakers")]
        public static bool TryCollectFromMakers(IW_Instance self, ItemActorType a_item, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            if (!storageC.CanAdd(a_item, out IW_StorageC.EAddStatus addStatus, true)) return false;
            StorageInfoData storageInfo = InputOutputSO.Instance.__f_m_storageData(GameDataManager.Instance.m_inputOutput);
            if (!storageInfo.ItemToStorageCache.TryGetValue(a_item, out HashSet<int> locations)) return false;
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            if (!workerData.CanFitInZone(self, a_item, false)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> sources)) {
                foreach (MakerModule.Ref makerRef in workerData.WithdrawMakers.Values) {
                    if (!locations.Contains(makerRef.OutputId)) continue;
                    sources.AddUnique(makerRef.OutputId);
                }
                ActorUtils.SortByDistance(a_actorId, ref sources);
                IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectMakerOutputs, a_item);
                foreach (int source in sources) {
                    int target = source;
                    if (!ActorManager.Instance.m_actors.TryGetValue(source, out Actor sourceActor)) continue;
                    // The take action lives on the maker, not on its output storage.
                    if (self.IsMakerStorage(source, out MakerModule.Ref ownerRef)) target = ownerRef.MakerId;
                    ActionArchetype take = GlobalVars_Actions.Instance.Archetype_ItemTake;
                    if (!self.CanPerform(a_actorId, target, take)) continue;
                    if (take.TryExecute(a_actorId, target, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                }
                return false;
            }
        }

        [Restores(IWSM_I, "IsMakerStorage")]
        public static bool IsMakerStorage(IW_Instance self, int a_id) {
            foreach (KeyValuePair<int, MakerModule.Ref> pair in self.m_makers) {
                MakerModule.Ref makerRef = pair.Value;
                if (makerRef.MakerId == a_id || makerRef.InputId == a_id || makerRef.OutputId == a_id) return true;
            }
            return false;
        }

        [Restores(IWSM_I, "IsMakerStorage")]
        public static bool IsMakerStorage(IW_Instance self, int a_id, out MakerModule.Ref a_makerRef) {
            foreach (KeyValuePair<int, MakerModule.Ref> pair in self.m_makers) {
                MakerModule.Ref makerRef = pair.Value;
                if (makerRef.MakerId == a_id || makerRef.InputId == a_id || makerRef.OutputId == a_id) {
                    a_makerRef = makerRef;
                    return true;
                }
            }
            a_makerRef = default;
            return false;
        }

        // Empties maker outputs regardless of demand: nearest maker whose output storage holds something the worker
        // can carry and the zone can store.
        [Restores(IWSM_I, "TryCollectMakerExcess")]
        public static bool TryCollectMakerExcess(IW_Instance self, int a_actorId, CalendarTime a_time, ref IW_ScheduleC a_scheduleC, ref IW_ActionMapC a_actionMapC) {
            IW_StorageC.EAddStatus addStatus = IW_StorageC.EAddStatus.Success;
            IW_StorageC storageC = IW_StorageC.Components.Get(a_actorId);
            WorkerData workerData = self.RuntimeWorkerData[a_actorId];
            using (ThreadSafeListPool<int>.Get(out List<int> makerIds)) {
                foreach (MakerModule.Ref makerRef in workerData.WithdrawMakers.Values) {
                    if (!IW_StorageC.Components.TryGet(makerRef.OutputId, out IW_StorageC outputC)) continue;
                    if (outputC.IsEmpty) continue;
                    if (!storageC.CanTransferAny(outputC, out addStatus)) continue;
                    makerIds.Add(makerRef.MakerId);
                }
                ActorUtils.SortByDistance(a_actorId, ref makerIds);
                foreach (int makerId in makerIds) {
                    if (!self.m_makers.TryGetValue(makerId, out MakerModule.Ref makerRef)) continue;
                    IW_StorageC outputC = IW_StorageC.Components.Get(makerRef.OutputId);
                    foreach (int itemId in outputC.StoredItems.Values) {
                        if (!ActorManager.Instance.m_actors.TryGetValue(itemId, out Actor itemActor)) continue;
                        if (!(Actor.__f_m_actorType(itemActor) is ItemActorType itemType)) continue;
                        if (!workerData.CanFitInZone(self, itemType, false)) continue;
                        // inlined StorageModule.Component.CanAdd(Actor, out EAddStatus)
                        addStatus = IW_StorageC.EAddStatus.NoItem;
                        if (!(Actor.__f_m_actorType(itemActor) is ItemActorType addType)) continue;
                        if (!storageC.CanAdd(addType, out addStatus, true)) continue;
                        IndustryWorkComponent.SetTarget(a_actorId, IW_ETask.CollectMakerOutputs, Actor.__f_m_actorType(itemActor) as ItemActorType);
                        ActionArchetype take = GlobalVars_Actions.Instance.Archetype_ItemTake;
                        if (!self.CanPerform(a_actorId, makerId, take)) continue;
                        if (take.TryExecute(a_actorId, makerId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                return false;
            }
        }

        // ================================================================ IndustryWorkScheduleManager.Task

        // No SpecificTypes = everything is a valid target; otherwise the actor's type must derive from one of them.
        [Restores(IWSM_TASK, "IsValidTarget")]
        public static bool Task_IsValidTarget(ref IW_Task self, int a_actor) {
            if (self.SpecificTypes.Length == 0) return true;
            ActorType type = ActorManager.Instance.GetActorType(a_actor);
            ActorType[] specificTypes = self.SpecificTypes;
            for (int i = 0; i < specificTypes.Length; i++) {
                if (type.GetType().InheritsFrom(specificTypes[i].GetType())) return true;
            }
            return false;
        }
    }
}
