using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Data;
using Core.Debugging;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.Sim.Systems;
using Core.Stats;
using Core.Tools.Extensions;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // ScheduleSystem: the sim system that makes NPCs pick something to do.
    //
    // Every sim tick (SimThread: CanRunOnThread is true) TickInternal runs
    //   TickManagers  -> IScheduleManagerInstance.Tick for every live manager instance (shared ones keyed by the
    //                    IScheduleManager asset, per-owner ones keyed by the owner actor id; instances of dead owners
    //                    are disposed),
    //   TickDays      -> ActorSchedule.Component.NewDay when the calendar day moved on,
    //   TickSchedules -> for every actor with an ActorSchedule.Component: TryFinishActiveTask (true when the actor has
    //                    no running logic and is not queued yet) -> IData.AddActorToQueue; then ONE actor is taken from
    //                    the normal queue and ONE from the tourist queue (ProcessQueue) and TryFindSchedule is run.
    // TryFindSchedule refreshes the active schedule slots and hands over to the schedule managers of the actor's
    // schedules (TryUseScheduleManager -> ProcessScheduleManager -> IScheduleManagerInstance.TryGetAction). The managers
    // (other file) come back into the static half of this class: CanPerformAction (ActionLink -> PotentialAction) and
    // TryExecuteSchedule / TryExecuteVR (PotentialAction / VariableGroup -> LogicSystem.TrySetupLogic + Execute, and the
    // bookkeeping on ScheduleModule.Component: ActiveLogicId, OnCompleteStats, ActiveGoalMatch, LastActiveAction).
    //
    // ScheduleSystem has no CreateData override: SimSystem<IData>.CreateData (restored elsewhere) makes the IData, whose
    // .ctor is restored here. The static Instance is assigned in OnGameStartInternal, which nothing called because
    // SimManager.OnGameStart was a placeholder: that one (and the tiny SimSystem.OnGameStart) are restored at the end
    // of this file, together with two leaves the chain needs (Actor.HasChild<T>, ListExtensions.AddAll(HashSet, List)).
    public static class RestoredScheduleSystem {
        const string SS = "Core.Sim.Systems.ScheduleSystem";
        const string ID = "Core.Sim.Systems.ScheduleSystem/IData";

        // [this+0x40]: SimSystem<IData>.m_instanceData (what native reads wherever it does not go through the virtual Data).
        static ScheduleSystem.IData Inst(ScheduleSystem self) => SimSystem<ScheduleSystem.IData>.__f_m_instanceData(self);

        static Dictionary<int, Actor> Actors => SingletonManager<ActorManager>.Instance.m_actors;

        // ================================================================ construction / statics

        [Restores(SS, ".cctor")]
        public static void ScheduleSystem_Cctor() {
            ScheduleSystem.__f_s_updateManagerMarker() = new ProfilerMarker("ScheduleSystem: UpdateManager");
            ScheduleSystem.__f_s_processManagerMarker() = new ProfilerMarker("ScheduleSystem: ProcessManager");
            ScheduleSystem.__f_s_getValidActionsMarker() = new ProfilerMarker("ScheduleSystem: GetValidActions");
            ScheduleSystem.__f_s_getValidActionMapMarker() = new ProfilerMarker("ScheduleSystem: GetValidActions - Maps");
            ScheduleSystem.__f_s_processMapMarker() = new ProfilerMarker("ScheduleSystem: Process - Maps");
            ScheduleSystem.__f_s_trySetupMarker() = new ProfilerMarker("ScheduleSystem: Try Setup");
            ScheduleSystem.__f_s_sortResultsMarker() = new ProfilerMarker("ScheduleSystem: Sort Results");
            ScheduleSystem.__f_s_shuffleResultsMarker() = new ProfilerMarker("ScheduleSystem: Shuffle Results");
            ScheduleSystem.__f_s_processValidActionsMarker() = new ProfilerMarker("ScheduleSystem: ProcessValidActions");
            ScheduleSystem.__f_s_getValidGoals() = new ProfilerMarker("ScheduleSystem: GetValidGoals");
            ScheduleSystem.__f_s_processActionLinkMarker() = new ProfilerMarker("ScheduleSystem: ProcessActionLink");
            ScheduleSystem.__f_p() = new ProfilerMarker("interacting with");
            ScheduleSystem.__f_s_canPerform_1() = new ProfilerMarker("CanPerformAction 1");
            ScheduleSystem.__f_s_canPerform_2() = new ProfilerMarker("CanPerformAction 2");
            ScheduleSystem.__f_s_canPerform_3() = new ProfilerMarker("CanPerformAction 3");
            ScheduleSystem.__f_s_canPerform_4() = new ProfilerMarker("CanPerformAction 4");
            ScheduleSystem.__f_s_canPerform_5() = new ProfilerMarker("CanPerformAction 5");
            ScheduleSystem.__f_s_canPerform_6() = new ProfilerMarker("CanPerformAction 6");
            ScheduleSystem.__f_s_canPerform_7() = new ProfilerMarker("CanPerformAction 7");
            ScheduleSystem.__f_s_canPerform_8() = new ProfilerMarker("CanPerformAction 8");
        }

        // Field initialisers + base("Schedule"). The instance comes from the SimConfig asset ([SerializeReference]), so
        // Unity overwrites the serialized fields afterwards (DisableLogicExecution is 0 there, IgnoredActorTypes is []).
        [Restores(SS, ".ctor")]
        public static void ScheduleSystem_Ctor(ScheduleSystem self) {
            self.WatchedActors = new List<int>();
            self.DisableLogicExecution = true;
            ScheduleSystem.__f_m_slotCache(self) = new List<ActorSchedule.SlotRef>();
            // base("Schedule"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Schedule";
            self.ProfileMarker = new ProfilerMarker("Schedule System");
        }

        [Restores(SS, "get_SystemScheduleData")]
        public static ScheduleSystem.IData ScheduleSystem_get_SystemScheduleData(ScheduleSystem self) => Inst(self);

        [Restores(SS, "get_DistanceDiff")]
        public static float ScheduleSystem_get_DistanceDiff(ScheduleSystem self) =>
            DataSourceValue<float>.GetOrElse(self.m_distanceDiff, 5f);

        [Restores(SS, "OnGameStartInternal")]
        public static void ScheduleSystem_OnGameStartInternal(ScheduleSystem self, bool a_isNewGame) {
            ScheduleSystem.Instance = self;
        }

        // ================================================================ IData

        [Restores(ID, ".ctor")]
        public static void IData_Ctor(ScheduleSystem.IData self) {
            self.ProcessQueue = new List<int>();
            self.TouristProcessQueue = new List<int>();
            self.ManagedActors = new Dictionary<IScheduleManagerInstance, HashSet<int>>();
            self.ScheduleManagerData = new Dictionary<IScheduleManager, IScheduleManagerInstance>();
            self.OwnerScheduleManagerData = new Dictionary<int, IScheduleManagerInstance>();
        }

        // Tourists (ActorType tag) have their own queue so they cannot starve the townies (one actor per queue per tick).
        [Restores(ID, "AddActorToQueue")]
        public static void IData_AddActorToQueue(ScheduleSystem.IData self, int a_actorId) {
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (actor.ScheduleSystemQueued) return;
            actor.ScheduleSystemQueued = true;
            EActorTag[] tags = Actor.__f_m_actorType(actor).m_tags; // ActorType.HasTag(EActorTag.Tourist), inlined natively
            for (int i = 0; i < tags.Length; i++) {
                if (tags[i] == EActorTag.Tourist) {
                    self.TouristProcessQueue.Add(a_actorId);
                    return;
                }
            }
            self.ProcessQueue.Add(a_actorId);
        }

        [Restores(ID, "ResetInternal")]
        public static void IData_ResetInternal(ScheduleSystem.IData self) {
            foreach (int actorId in self.ProcessQueue) {
                if (Actors.TryGetValue(actorId, out Actor actor)) actor.ScheduleSystemQueued = false;
            }
            foreach (int actorId in self.TouristProcessQueue) {
                if (Actors.TryGetValue(actorId, out Actor actor)) actor.ScheduleSystemQueued = false;
            }
            self.ProcessQueue.Clear();
            self.TouristProcessQueue.Clear();
            using (ThreadSafeHashSetPool<IScheduleManagerInstance>.Get(out HashSet<IScheduleManagerInstance> instances)) {
                foreach (IScheduleManagerInstance instance in self.ScheduleManagerData.Values) instances.Add(instance);
                foreach (IScheduleManagerInstance instance in self.OwnerScheduleManagerData.Values) instances.Add(instance);
                foreach (IScheduleManagerInstance instance in instances) instance.Dispose();
                self.OwnerScheduleManagerData.Clear();
                self.ScheduleManagerData.Clear();
                self.ManagedActors.Clear();
            }
        }

        [Restores(ID, "ClearManagedActor")]
        public static void IData_ClearManagedActor(ScheduleSystem.IData self, int a_actorId) {
            foreach (HashSet<int> actors in self.ManagedActors.Values) actors.Remove(a_actorId);
        }

        [Restores(ID, "SetManagedActor")]
        public static void IData_SetManagedActor(ScheduleSystem.IData self, IScheduleManagerInstance a_manager, int a_actorId) {
            self.ManagedActors.TryAdd(a_manager, new HashSet<int>());
            self.ManagedActors[a_manager].Add(a_actorId);
        }

        // ================================================================ tick

        [Restores(SS, "TickInternal")]
        public static void ScheduleSystem_TickInternal(ScheduleSystem self) {
            self.TickManagers();
            self.TickDays();
            self.TickSchedules();
        }

        [Restores(SS, "TickManagers")]
        public static void ScheduleSystem_TickManagers(ScheduleSystem self) {
            using (ScheduleSystem.__f_s_updateManagerMarker().Auto()) {
                foreach (IScheduleManagerInstance instance in Inst(self).ScheduleManagerData.Values) {
                    instance.Tick(Inst(self).LocalTime);
                }
                using (ThreadSafeListPool<int>.Get(out List<int> deadOwners)) {
                    foreach (KeyValuePair<int, IScheduleManagerInstance> entry in Inst(self).OwnerScheduleManagerData) {
                        if (SingletonManager<ActorManager>.Instance.HasActor(entry.Key, true)) {
                            entry.Value.Tick(Inst(self).LocalTime);
                        } else {
                            deadOwners.Add(entry.Key);
                        }
                    }
                    foreach (int ownerId in deadOwners) {
                        if (!Inst(self).OwnerScheduleManagerData.TryGetValue(ownerId, out IScheduleManagerInstance instance)) continue;
                        instance.Dispose();
                        Inst(self).OwnerScheduleManagerData.Remove(ownerId);
                    }
                }
            }
        }

        [Restores(SS, "TickDays")]
        public static void ScheduleSystem_TickDays(ScheduleSystem self) {
            self.Data.ActorCache.Clear();
            ActorSchedule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                ActorSchedule.Component actorScheduleC = ActorSchedule.Component.Components.Get(actorId);
                if (actorScheduleC.Day >= self.Data.LocalTime.TimeNow().DayCount) continue;
                actorScheduleC.NewDay(self.Data.LocalTime.TimeNow().DayCount);
                ActorSchedule.Component.Components.Commit(actorScheduleC, true);
            }
            self.Data.ActorCache.Clear();
        }

        // LocalTimeTicker.CalendarTime (returns the m_calendarTime struct; the getter is inlined everywhere natively).
        static CalendarTime TimeNow(this TimeManager.LocalTimeTicker a_ticker) =>
            TimeManager.LocalTimeTicker.__f_m_calendarTime(a_ticker);

        [Restores(SS, "TickSchedules")]
        public static void ScheduleSystem_TickSchedules(ScheduleSystem self) {
            ActorSchedule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                // ActorSchedule.Component.NeedsUniqueSchedulesRefresh (m_uniqueSchedules == null), inlined natively
                if (ActorSchedule.Component.Components.TryGet(actorId, out ActorSchedule.Component actorScheduleC)
                    && ActorSchedule.Component.__f_m_uniqueSchedules(ref actorScheduleC) == null) {
                    actorScheduleC.RefreshUniqueSchedules();
                    actorScheduleC.Commit(true);
                }
                if (self.TryFinishActiveTask(actorId)) Inst(self).AddActorToQueue(actorId);
            }
            self.ProcessQueue(ref Inst(self).ProcessQueue);
            self.ProcessQueue(ref Inst(self).TouristProcessQueue);
        }

        // One actor per call: front of the queue. An actor that found nothing goes to the back (and stays flagged as
        // queued); one that asked to continue next frame goes back to the front; one that found something leaves the
        // queue with ScheduleSystemQueued false, so TickSchedules can queue it again once its logic has finished.
        [Restores(SS, "ProcessQueue")]
        public static void ScheduleSystem_ProcessQueue(ScheduleSystem self, ref List<int> a_queue) {
            if (a_queue.Count == 0) return;
            int actorId = a_queue[0];
            a_queue.RemoveAt(0);
            Inst(self).ClearManagedActor(actorId);
            if (!Actors.TryGetValue(actorId, out Actor actor)) return;
            actor.ScheduleSystemQueued = false;
            bool found = self.TryFindSchedule(actorId, out bool continueNextFrame);
            if (continueNextFrame) {
                a_queue.Insert(0, actorId);
            } else {
                if (found) return;
                a_queue.Add(actorId);
            }
            actor.ScheduleSystemQueued = true;
        }

        [Restores(SS, "RefreshEnterExit")]
        public static bool ScheduleSystem_RefreshEnterExit(ScheduleSystem self, int a_actorId, ref ActorSchedule.Component actorScheduleC) {
            bool changed = false;
            ScheduleSystem.__f_m_slotCache(self).Clear();
            actorScheduleC.GetActiveSlots(self.Data.LocalTime.TimeNow(), actorScheduleC, ref ScheduleSystem.__f_m_slotCache(self));
            actorScheduleC.SetActiveSlots(ScheduleSystem.__f_m_slotCache(self), ref changed);
            if (changed) ActorSchedule.Component.Components.Commit(actorScheduleC, true);
            return changed;
        }

        [Restores(SS, "IsActorValid")]
        public static bool ScheduleSystem_IsActorValid(ActionLink a_link) =>
            SingletonManager<ActorManager>.Instance.HasActor(a_link.OwnerId, true);

        [Restores(SS, "IsTaskOnCooldown")]
        public static bool ScheduleSystem_IsTaskOnCooldown(ActionLink a_link, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC) {
            if (a_scheduleC.TaskHistory == null) return false;
            if (a_link.ActionGUID == 0) return false;
            return a_scheduleC.IsOnCooldown(a_link, a_time);
        }

        // True when the actor is ready to be queued for a new schedule: schedule enabled, no logic running (a logic id
        // whose logic actor is gone is cleared here, and the actor queued straight away), not queued already.
        [Restores(SS, "TryFinishActiveTask")]
        public static bool ScheduleSystem_TryFinishActiveTask(ScheduleSystem self, int a_actorId) {
            Actor actor = null;
            if (self.IgnoredActorTypes.Count > 0) {
                if (!Actors.TryGetValue(a_actorId, out actor)) return false;
                if (self.IgnoredActorTypes.Contains(Actor.__f_m_actorType(actor))) return false;
            }
            ScheduleModule.Component scheduleC = ScheduleModule.Component.Components.Get(a_actorId);
            if (scheduleC.Disabled) return false;
            if (scheduleC.ActiveLogicId > 0 && !Actors.TryGetValue(scheduleC.ActiveLogicId, out Actor _)) {
                scheduleC.ActiveLogicId = -1;
                ScheduleModule.Component.Components.Commit(scheduleC, true);
                return true;
            }
            if (actor == null && !Actors.TryGetValue(a_actorId, out actor)) return false;
            if (scheduleC.ActiveLogicId > 0) return false;
            return !actor.ScheduleSystemQueued;
        }

        [Restores(SS, "TryFindSchedule")]
        public static bool ScheduleSystem_TryFindSchedule(ScheduleSystem self, int a_actorId, out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (Actor.HasChild<LogicActorType>(a_actorId, out Actor _)) return false;
            using (ScheduleSystem.__f_p().Auto()) {
                if (LogicSystem.IsAnythingInteractingWith(a_actorId)) return false;
            }
            if (DialogueModule.Component.Components.TryGet(a_actorId, out DialogueModule.Component dialogueC) && dialogueC.OwnerId > 0) return false;
            if (!ActorSchedule.Component.Components.TryGet(a_actorId, out ActorSchedule.Component actorScheduleC)) return false;
            if (!DisabledActors.CanProcessActions(a_actorId, false)) return false;
            ScheduleModule.Component scheduleC = ScheduleModule.Component.Components.Get(a_actorId);
            ActionMapModule.Component actionMapC = ActionMapModule.Component.Components.Get(a_actorId);
            bool changed = false;
            ScheduleSystem.__f_m_slotCache(self).Clear();
            actorScheduleC.GetActiveSlots(self.Data.LocalTime.TimeNow(), actorScheduleC, ref ScheduleSystem.__f_m_slotCache(self));
            actorScheduleC.SetActiveSlots(ScheduleSystem.__f_m_slotCache(self), ref changed);
            if (changed) ActorSchedule.Component.Components.Commit(actorScheduleC, true);
            if (scheduleC.Disabled) return false;
            if (!self.TryUseScheduleManager(a_actorId, ref actorScheduleC, ref scheduleC, ref actionMapC, out a_continueNextFrame)) return false;
            ScheduleModule.Component.Components.Commit(scheduleC, true);
            return true;
        }

        // The manager of the actor's dominant owner (the place it works for) goes first, then the managers of every
        // schedule the actor has, by IScheduleManager.SortOrder. The first one that starts an action wins.
        [Restores(SS, "TryUseScheduleManager")]
        public static bool ScheduleSystem_TryUseScheduleManager(ScheduleSystem self, int a_actorId, ref ActorSchedule.Component a_actorScheduleC,
            ref ScheduleModule.Component a_scheduleC, ref ActionMapModule.Component a_actionMapC, out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            using (ScheduleSystem.__f_s_processManagerMarker().Auto()) {
                int ownerId = ActionKnowledgeSystem.Instance.GetDominantOwner(a_actorId);
                if (ownerId > 0) {
                    OwnerModule.Component ownerC = OwnerModule.Component.Components.Get(ownerId);
                    if (ownerC.Source.ScheduleManager != null && ownerC.Source.ScheduleManager is IScheduleManager ownerManager) {
                        if (self.ProcessScheduleManager(ownerId, ownerManager, a_actorId, ref a_scheduleC, ref a_actionMapC, out a_continueNextFrame)) return true;
                    }
                }
                using (ThreadSafeListPool<IScheduleManager>.Get(out List<IScheduleManager> managers)) {
                    // ActorSchedule.Component.UniqueSchedules (lazy refresh on the caller's copy), inlined natively
                    if (ActorSchedule.Component.__f_m_uniqueSchedules(ref a_actorScheduleC) == null) a_actorScheduleC.RefreshUniqueSchedules();
                    foreach (ActorSchedule schedule in ActorSchedule.Component.__f_m_uniqueSchedules(ref a_actorScheduleC)) {
                        if (schedule.ScheduleManager != null && schedule.ScheduleManager is IScheduleManager manager) managers.Add(manager);
                    }
                    managers.Sort(new Comparison<IScheduleManager>(IScheduleManager.Sort));
                    foreach (IScheduleManager manager in managers) {
                        if (self.ProcessScheduleManager(manager, a_actorId, ref a_scheduleC, ref a_actionMapC, out a_continueNextFrame)) return true;
                    }
                    return false;
                }
            }
        }

        // Per-owner manager instance (created on first use, named after the manager asset, owner id = the owner actor).
        [Restores(SS, "ProcessScheduleManager")]
        public static bool ScheduleSystem_ProcessScheduleManager_Owner(ScheduleSystem self, int a_ownerActorId, IScheduleManager a_manager, int a_actorId,
            ref ScheduleModule.Component a_scheduleC, ref ActionMapModule.Component a_actionMapC, out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (a_manager == null) return false;
            if (!Inst(self).OwnerScheduleManagerData.ContainsKey(a_ownerActorId)) {
                IScheduleManagerInstance created = a_manager.GetManagerInstance();
                created.SetOwnerId(a_manager.Name, a_ownerActorId);
                Inst(self).OwnerScheduleManagerData[a_ownerActorId] = created;
            }
            IScheduleManagerInstance instance = Inst(self).OwnerScheduleManagerData[a_ownerActorId];
            bool result = instance.TryGetAction(a_actorId, Inst(self).LocalTime, ref a_scheduleC, ref a_actionMapC, out a_continueNextFrame);
            if (result) Inst(self).SetManagedActor(instance, a_actorId);
            return result;
        }

        // Shared manager instance (one per IScheduleManager asset, owner id -1).
        [Restores(SS, "ProcessScheduleManager")]
        public static bool ScheduleSystem_ProcessScheduleManager(ScheduleSystem self, IScheduleManager a_manager, int a_actorId,
            ref ScheduleModule.Component a_scheduleC, ref ActionMapModule.Component a_actionMapC, out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (a_manager == null) return false;
            if (!Inst(self).ScheduleManagerData.ContainsKey(a_manager)) {
                IScheduleManagerInstance created = a_manager.GetManagerInstance();
                created.SetOwnerId(a_manager.Name, -1);
                Inst(self).ScheduleManagerData[a_manager] = created;
            }
            IScheduleManagerInstance instance = Inst(self).ScheduleManagerData[a_manager];
            bool result = instance.TryGetAction(a_actorId, Inst(self).LocalTime, ref a_scheduleC, ref a_actionMapC, out a_continueNextFrame);
            if (result) Inst(self).SetManagedActor(instance, a_actorId);
            return result;
        }

        [Restores(SS, "TryGetScheduleManager")]
        public static bool ScheduleSystem_TryGetScheduleManager<T>(ScheduleSystem self, out T a_instance) where T : IScheduleManagerInstance {
            foreach (KeyValuePair<IScheduleManager, IScheduleManagerInstance> entry in Inst(self).ScheduleManagerData) {
                if (entry.Value is T match) {
                    a_instance = match;
                    return true;
                }
            }
            a_instance = default;
            return false;
        }

        [Restores(SS, "GetOrCreateScheduleManagerForOwner")]
        public static bool ScheduleSystem_GetOrCreateScheduleManagerForOwner<T>(ScheduleSystem self, int a_ownerId, out T a_instance) where T : IScheduleManagerInstance {
            if (self.TryGetScheduleManagerForOwner<T>(a_ownerId, out a_instance)) return true;
            if (!OwnerModule.Component.Components.TryGet(a_ownerId, out OwnerModule.Component ownerC)) return false;
            if (!(ownerC.Source.ScheduleManager is IScheduleManager manager)) return false;
            IScheduleManagerInstance created = manager.GetManagerInstance();
            if (!(created is T)) {
                Debug.LogError(string.Format("Incorrect Manager Type: Expected {0} got {1}", typeof(T), created.GetType()));
                return false;
            }
            T typed = (T)created;
            created.SetOwnerId(manager.Name, a_ownerId);
            Inst(self).OwnerScheduleManagerData[a_ownerId] = created;
            a_instance = typed;
            return true;
        }

        [Restores(SS, "TryGetScheduleManagerForOwner")]
        public static bool ScheduleSystem_TryGetScheduleManagerForOwner<T>(ScheduleSystem self, int a_ownerId, out T a_instance) where T : IScheduleManagerInstance {
            if (Inst(self).OwnerScheduleManagerData.TryGetValue(a_ownerId, out IScheduleManagerInstance instance) && instance is T) {
                a_instance = (T)instance;
                return true;
            }
            a_instance = default;
            return false;
        }

        // ================================================================ execution (static: called by the managers)

        // Runs a bare VariableGroup (no ActionDefinition) as the actor's scheduled logic.
        [Restores(SS, "TryExecuteVR")]
        public static bool ScheduleSystem_TryExecuteVR(int a_actorId, int a_ownerId, LogicGroup.VariableGroup a_group, ref ScheduleModule.Component a_scheduleC,
            ActionArchetype a_archetype, bool a_canRepeat) {
            if (!LogicSystem.TrySetupLogic(-1, a_ownerId, a_actorId, a_group, out LogicComponent logicC)) {
                if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
                return false;
            }
            int logicId = LogicSystem.Execute(a_ownerId, a_actorId, logicC);
            a_scheduleC.ActiveLogicId = logicId;
            a_scheduleC.OnCompleteId = logicId;
            if (a_scheduleC.OnCompleteStats == null) a_scheduleC.OnCompleteStats = new List<StatValueCollection.ApplyValue>();
            a_scheduleC.OnCompleteStats.Clear();
            a_scheduleC.LastActiveAction = SerializedAction.Create(logicC, a_archetype);
            a_scheduleC.LastActiveAction.CanRepeat = a_canRepeat;
            return true;
        }

        [Restores(SS, "TryExecuteSchedule")]
        public static bool ScheduleSystem_TryExecuteSchedule_Time(int a_actorId, PotentialAction a_task, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC,
            bool a_disableExecution, bool a_returnTask) {
            ActorSchedule.Component actorScheduleC = ActorSchedule.Component.Components.Get(a_actorId);
            ActorSchedule.GoalMatch goals = default;
            actorScheduleC.GetValidGoals(a_time, ref goals);
            return ScheduleSystem.TryExecuteSchedule(a_actorId, a_task, goals, ref a_scheduleC, a_disableExecution, a_returnTask);
        }

        // Sets the action's logic up and starts it. The caller's ScheduleModule.Component copy gets the logic id, the
        // stats to apply on completion, the goals this action satisfies and the serialized form of the action; the
        // caller (TryFindSchedule, through the manager) commits it.
        [Restores(SS, "TryExecuteSchedule")]
        public static bool ScheduleSystem_TryExecuteSchedule(int a_actorId, PotentialAction a_task, ActorSchedule.GoalMatch a_match, ref ScheduleModule.Component a_scheduleC,
            bool a_disableExecution, bool a_returnTask) {
            int sourceGUID = a_task.SourceGUID;
            int ownerId = a_task.OwnerId;
            LogicGroup.VariableGroup group = a_task.GetVariableGroup(true);
            if (!LogicSystem.TrySetupLogic(sourceGUID, ownerId, a_actorId, group, out LogicComponent logicC) || a_disableExecution) {
                if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
                return false;
            }
            int logicId = LogicSystem.Execute(a_task.OwnerId, a_actorId, logicC);
            a_scheduleC.ActiveLogicId = logicId;
            a_scheduleC.OnCompleteId = logicId;
            if (a_scheduleC.OnCompleteStats == null) a_scheduleC.OnCompleteStats = new List<StatValueCollection.ApplyValue>();
            a_scheduleC.OnCompleteStats.Clear();
            a_scheduleC.OnCompleteStats.AddRange(PotentialAction.__f_m_onCompleteStats(a_task));
            // Native then walks a_task.m_onCompleteStats once more with an empty body (a stripped log of each stat).
            ScheduleSystem.CalculateGoalMatch(a_actorId, a_task, a_match, ref a_scheduleC.ActiveGoalMatch);
            a_scheduleC.LastActiveAction = SerializedAction.Create(logicC, a_task.Archetype);
            a_scheduleC.LastActiveAction.CanRepeat = a_task.CanRepeat(); // inlined natively (ActionLogic.NPCRepeat / ActionDefinition.NPCRepeat override)
            if (a_returnTask) PotentialAction.Pool.Release(a_task);
            return true;
        }

        // a_matchOut = the part of a_match (the actor's currently valid goals per schedule slot) that the action's
        // matched goals cover. UniqueGoalsMatched is rebuilt; SlotsMatched is only added to (native does not clear it).
        [Restores(SS, "CalculateGoalMatch")]
        public static void ScheduleSystem_CalculateGoalMatch(int a_actorId, PotentialAction a_task, ActorSchedule.GoalMatch a_match, ref ActorSchedule.GoalMatch a_matchOut) {
            if (a_matchOut.SlotsMatched == null) a_matchOut.SlotsMatched = new Dictionary<ActorSchedule.SlotRef, HashSet<ScheduleGoal>>();
            if (a_matchOut.UniqueGoalsMatched == null) a_matchOut.UniqueGoalsMatched = new HashSet<ScheduleGoal>();
            a_matchOut.UniqueGoalsMatched.Clear();
            a_matchOut.UniqueGoalsMatched.AddAll(PotentialAction.__f_m_matchedGoals(a_task));
            if (a_match.SlotsMatched == null) return;
            foreach (KeyValuePair<ActorSchedule.SlotRef, HashSet<ScheduleGoal>> slot in a_match.SlotsMatched) {
                foreach (ScheduleGoal goal in PotentialAction.__f_m_matchedGoals(a_task)) {
                    if (!slot.Value.Contains(goal)) continue;
                    a_matchOut.SlotsMatched.TryAdd(slot.Key, new HashSet<ScheduleGoal>());
                    a_matchOut.SlotsMatched[slot.Key].Add(goal);
                }
            }
        }

        // ActionLink -> PotentialAction, when the link's owner exists, the action is enabled and usable by this actor,
        // its schedule condition holds and its goals match one of the actor's currently valid goals.
        [Restores(SS, "CanPerformAction")]
        public static bool ScheduleSystem_CanPerformAction(int a_actorId, ActionLink a_task, ActorSchedule.GoalMatch a_goals, out PotentialAction a_potentialAction) {
            a_potentialAction = null;
            ActionsModule.ActionDefinition action;
            using (ScheduleSystem.__f_s_canPerform_1().Auto()) {
                if (!Actors.TryGetValue(a_task.OwnerId, out Actor owner)) return false;
                if (!a_task.GetAction(out action)) return false;
                // Items and treasure that are carried / stored (have a parent) offer nothing.
                ActorType ownerType = Actor.__f_m_actorType(owner);
                if ((ownerType is ItemActorType || ownerType is TreasureActorType || ownerType is TreasureProxyActorType)
                    && Actor.__f_m_parentId(owner) > 0) return false;
                if (action.Disabled) return false;
                if (action.IgnoreIfHasParent && Actor.ActorHasParent(a_actorId)) return false;
                if (!DisabledActors.CanProcessActions(a_task.OwnerId, false)) return false;
                if (action.ScheduleCondition != null) {
                    // ConditionSO.Evaluate(agent, owner) without its profiler scope, inlined natively
                    if (!action.ScheduleCondition.Condition.Group.Evaluate(a_actorId, a_task.OwnerId)) return false;
                }
            }
            switch (a_task.LinkType) {
                case ActionLink.ELinkType.Inline: {
                    using (ThreadSafeListPool<ScheduleGoal>.Get(out List<ScheduleGoal> matchedGoals)) {
                        using (ScheduleSystem.__f_s_canPerform_3().Auto()) {
                            if (!action.AcceptAnyGoals && !ScheduleGoal.Matches(a_goals, action.VariableGroupGoals, ref matchedGoals)) return false;
                        }
                        using (ScheduleSystem.__f_s_canPerform_4().Auto()) {
                            PotentialAction.CreateInline(action.GUID, a_actorId, a_task.OwnerId, action, matchedGoals, out a_potentialAction);
                        }
                    }
                    return true;
                }
                case ActionLink.ELinkType.Action: {
                    ActionDef.ActionLogic logic = action.Action.Logic[a_task.ActionIndex];
                    using (ThreadSafeListPool<ScheduleGoal>.Get(out List<ScheduleGoal> matchedGoals)) {
                        using (ScheduleSystem.__f_s_canPerform_6().Auto()) {
                            if (!logic.AcceptAnyGoal && !ScheduleGoal.Matches(a_goals, logic.Goals, ref matchedGoals)) return false;
                        }
                        using (ScheduleSystem.__f_s_canPerform_7().Auto()) {
                            if (!logic.CheckScheduleConditions(a_actorId, a_task.OwnerId)) return false;
                        }
                        using (ScheduleSystem.__f_s_canPerform_8().Auto()) {
                            PotentialAction.Create(action.GUID, a_actorId, a_task.OwnerId, logic, action, matchedGoals, null, out a_potentialAction);
                        }
                    }
                    return true;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Same priority, same stat value (within Mathf.Epsilon) and a distance within DistanceDiff of the given one.
        [Restores(SS, "IsEssentiallySamePriority")]
        public static bool ScheduleSystem_IsEssentiallySamePriority(ScheduleSystem self, int a_priority, float a_statValues, float a_distance, PotentialAction a_action) {
            if (!PotentialAction.__f_m_isValidDistance(a_action)) return false;
            // PotentialAction.Priority, inlined natively
            int priority = PotentialAction.__f_m_overridePriority(a_action).GetOrElse(PotentialAction.__f_m_calculatedPriority(a_action));
            if (a_priority != priority) return false;
            if (!(Mathf.Epsilon > Math.Abs(a_statValues - PotentialAction.__f_m_statValues(a_action)))) return false;
            return self.DistanceDiff > Math.Abs(a_distance - (float)PotentialAction.__f_m_distance(a_action));
        }

        // ================================================================ ScheduleHelper

        // True when one of the workers hired into the owner's managed slots has the global "work" goal active right
        // now. Also true when the actor has no owner at all.
        [Restores("Core.Actors.Schedules.ScheduleHelper", "HasActiveWorker")]
        public static bool ScheduleHelper_HasActiveWorker(int a_actorId) {
            if (!OwnerModule.Component.Components.TryGetInParents(a_actorId, out OwnerModule.Component ownerC, out int _)) return true;
            GlobalVariableManager.TryGet(out GlobalVars_Schedules vars);
            foreach (KeyValuePair<int, int> slot in OwnerModule.Component.__f_m_managedSlots(ref ownerC)) {
                if (slot.Value <= 0) continue;
                ActorSchedule.Component actorScheduleC = ActorSchedule.Component.Components.Get(slot.Value);
                if (actorScheduleC.IsGoalActive(vars.WorkGoal)) return true;
            }
            return false;
        }

        // ================================================================ what makes the system reachable (leaves)

        // SimManager.OnGameStart: forwards to every enabled system. It was a placeholder, so no system's
        // OnGameStartInternal ever ran and ScheduleSystem.Instance (assigned there) stayed null.
        [Restores("Core.Sim.SimManager", "OnGameStart")]
        public static void SimManager_OnGameStart(SimManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            self.m_timings.Clear();
            foreach (SimSystem system in SimManager.__bf_Systems(self)) {
                if (system.m_enabled) system.OnGameStartInternal(a_isNewGame); // SimSystem.OnGameStart, inlined natively
            }
        }

        [Restores("Core.Sim.Systems.SimSystem", "OnGameStart")]
        public static void SimSystem_OnGameStart(SimSystem self, bool a_isNewGame) {
            if (self.m_enabled) self.OnGameStartInternal(a_isNewGame);
        }

        // First direct child whose ActorType is a T.
        [Restores("Core.Actors.Actor", "HasChild")]
        public static bool Actor_HasChild<T>(int a_actorId, out Actor a_actor) where T : ActorType {
            if (Actors.TryGetValue(a_actorId, out Actor actor)) {
                foreach (int childId in Actor.__f_m_children(actor)) {
                    if (!Actors.TryGetValue(childId, out Actor child)) continue;
                    if (!(Actor.__f_m_actorType(child) is T)) continue;
                    a_actor = child;
                    return true;
                }
            } else {
                Log.Error(string.Format("Unable to find actor with id {0}", a_actorId));
            }
            a_actor = null;
            return false;
        }

        [Restores("Core.Tools.Extensions.ListExtensions", "AddAll")]
        public static void ListExtensions_AddAll_List<T>(HashSet<T> a_hashSet, List<T> a_value) {
            if (a_value == null) return;
            foreach (T value in a_value) a_hashSet.Add(value);
        }
    }
}
