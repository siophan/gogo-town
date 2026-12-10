using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Managers.Common;
using Core.Stats;
using Core.Utils;
using Core.Data;
using Core.Actors.Schedules;
using Core.Sim.Systems;
using UnityEngine;
using TS_Instance = Core.Actors.Actions.Scheduling.TouristScheduleManager.Instance;
using TS_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using TS_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using TS_ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;

namespace GGT.Recovery.States {
    // TouristScheduleManager.Instance, third part: gathering potential actions (self actions, the tracked tourist
    // targets filtered by desire and cooldown) and the held item consume chain.
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (ActionsModule.Components, PositionModule.Components): same object.
    public static class RestoredTouristSchedC {
        const string TSM_I = "Core.Actors.Actions.Scheduling.TouristScheduleManager/Instance";

        static ActionMap ActiveMap(ref TS_ActionMapC a_actionMapC) => TS_ActionMapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map;

        static bool IsOnCooldown(TS_Instance self, ref TS_ScheduleC a_scheduleC, int a_ownerId, TS_ActionDefinition a_def, CalendarTime a_time) {
            TouristScheduleManager source = self.Source;
            if (!source.OverrideCooldowns) return a_scheduleC.IsOnCooldown(a_ownerId, a_def, a_time, true, true);
            return a_scheduleC.IsOnCooldown(a_ownerId, a_def, a_time, source.SuccessCooldownOverride, source.FailureCooldownOverride, true, true);
        }

        // ================================================================ gathering actions

        // The tourist's own (Self permission) actions that are off cooldown.
        [Restores(TSM_I, "GetSelfActions")]
        public static void GetSelfActions(TS_Instance self, ActionMap a_activeActionMap, List<StatType> a_desireList, TimeManager.LocalTimeTicker a_time,
            ref PotentialAction.Collection a_collection, ref TS_ScheduleC a_scheduleC) {
            using (TS_Instance.__f_s_getSelfActions().Auto()) {
                int actorId = a_scheduleC.ActorId;
                ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(actorId);
                TS_ActionDefinition[] actions = ActionsModule.__f_m_actions(actionsC.Source);
                CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
                for (int i = 0; i < actions.Length; i++) {
                    TS_ActionDefinition def = actions[i];
                    if (IsOnCooldown(self, ref a_scheduleC, a_scheduleC.ActorId, def, time)) continue;
                    if (def.ActorPermissions != TS_ActionDefinition.EActionPermissions.Self) continue;
                    ScheduleSystemUtils.TryGetPotentialActions(actorId, actorId, a_activeActionMap, def, time, ref a_collection);
                }
            }
        }

        // Adds every tracked target that has a desired action off cooldown (other than the one just done).
        // Native times this with the GetAvailableActions marker.
        [Restores(TSM_I, "GetDesiredActions")]
        public static void GetDesiredActions(TS_Instance self, ref List<int> a_actors, List<StatType> a_desireList, TimeManager.LocalTimeTicker a_time, ref TS_ScheduleC a_scheduleC) {
            using (TS_Instance.__f_s_getAvailableActions().Auto()) {
                foreach (KeyValuePair<int, List<TS_ActionDefinition>> pair in TS_Instance.__f_m_touristActions(self)) {
                    int ownerId = pair.Key;
                    foreach (TS_ActionDefinition def in pair.Value) {
                        if (IsOnCooldown(self, ref a_scheduleC, ownerId, def, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time))) continue;
                        if (a_scheduleC.LastActiveAction.OwnerId == ownerId && a_scheduleC.LastActiveAction.SourceGUID == def.GUID) continue;
                        if (!def.OnCompleteDesire.IsDesired(ownerId, a_desireList)) continue;
                        a_actors.Add(ownerId);
                        break;
                    }
                }
            }
        }

        // The desired, off-cooldown actions of one tracked target (not the action just done) as potential actions.
        [Restores(TSM_I, "FilterAvailableActions")]
        public static void FilterAvailableActions(TS_Instance self, int a_actorId, ActionMap a_activeActionMap, List<StatType> a_desireList, TimeManager.LocalTimeTicker a_time,
            ref PotentialAction.Collection a_collection, ref TS_ScheduleC a_scheduleC) {
            using (TS_Instance.__f_s_filterAvailableActions().Auto()) {
                if (!TS_Instance.__f_m_touristActions(self).TryGetValue(a_actorId, out List<TS_ActionDefinition> actions)) return;
                foreach (TS_ActionDefinition def in actions) {
                    if (!def.OnCompleteDesire.IsDesired(a_actorId, a_desireList)) continue;
                    bool onCooldown;
                    using (TS_Instance.__f_s_isOnCooldown().Auto()) {
                        onCooldown = IsOnCooldown(self, ref a_scheduleC, a_actorId, def, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time));
                    }
                    if (onCooldown) continue;
                    if (a_scheduleC.LastActiveAction.OwnerId == a_actorId && a_scheduleC.LastActiveAction.SourceGUID == def.GUID) continue;
                    ScheduleSystemUtils.TryGetPotentialActions(a_scheduleC.ActorId, a_actorId, a_activeActionMap, def, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time),
                        ref a_collection);
                }
            }
        }

        [Restores(TSM_I, "GetAvailableActions")]
        public static void GetAvailableActions(TS_Instance self, ActionMap a_activeActionMap, List<StatType> a_desireList, TimeManager.LocalTimeTicker a_time,
            ref PotentialAction.Collection a_collection, ref TS_ScheduleC a_scheduleC) {
            using (TS_Instance.__f_s_getAvailableActions().Auto()) {
                foreach (KeyValuePair<int, List<TS_ActionDefinition>> pair in TS_Instance.__f_m_touristActions(self))
                    self.FilterAvailableActions(pair.Key, a_activeActionMap, a_desireList, a_time, ref a_collection, ref a_scheduleC);
            }
        }

        // ================================================================ held item

        // A held (non garbage) item is consumed at the place it came from, else at a consume spot nearby, else with the
        // idle wander consume action; failing all of that the item is dropped and destroyed.
        [Restores(TSM_I, "TryConsumeHeldItem")]
        public static bool TryConsumeHeldItem(TS_Instance self, int a_actorId, CalendarTime a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC,
            ref PotentialAction.Collection a_collection) {
            if (!HoldModule.Component.Components.TryGetInChildren(a_actorId, out HoldModule.Component holdC, out int _)) return false;
            if (holdC.HeldActorId <= 0) return false;
            if (!ActorManager.Instance.m_actors.TryGetValue(holdC.HeldActorId, out Actor held)) return false;
            ActorType heldType = Actor.__f_m_actorType(held);
            if (!(heldType is ItemActorType item)) return false;
            if (heldType is GarbageItemActorType) return false;

            if (self.TryConsumeHeldItem(a_actorId, a_scheduleC.LastActiveAction.OwnerId, item, a_time, ref a_scheduleC, ref a_actionMapC, ref a_collection)) {
                if (self.ChooseItem(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, a_collection)) return true;
                a_collection.Clear();
            }
            if (self.TryConsumeHeldItemAtLocation(a_actorId, item, a_time, ref a_scheduleC, ref a_actionMapC, ref a_collection)) {
                if (self.ChooseItem(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, a_collection)) return true;
                a_collection.Clear();
            }
            if (self.Source.m_idleWanderConsume != null) {
                ActionMap map = ActiveMap(ref a_actionMapC);
                ScheduleSystemUtils.TryGetPotentialActions(a_actorId, a_actorId, map, self.Source.m_idleWanderConsume.Logic, a_time, ref a_collection);
                if (self.ChooseItem(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, a_collection)) return true;
                a_collection.Clear();
            }
            HoldModule.Component.ClearHeldActor(a_actorId, false, false);
            if (ActorManager.Instance.HasActor(Actor.__f_m_id(held), true))
                ActorManager.Instance.DestroyActor(Actor.__f_m_id(held), false);
            return false;
        }

        // The idle wander consume action for the item.
        [Restores(TSM_I, "TryConsumeHeldItem")]
        public static bool TryConsumeHeldItemWander(TS_Instance self, int a_actorId, ItemActorType a_item, CalendarTime a_time, ref TS_ScheduleC a_scheduleC,
            ref TS_ActionMapC a_actionMapC, ref PotentialAction.Collection a_collection) {
            if (self.Source.m_idleWanderConsume == null) return false;
            ActionMap map = ActiveMap(ref a_actionMapC);
            ScheduleSystemUtils.TryGetPotentialActions(a_actorId, a_actorId, map, self.Source.m_idleWanderConsume.Logic, a_time, ref a_collection);
            return true;
        }

        // Consume actions of the owner's (and its children's) consume modules.
        [Restores(TSM_I, "TryConsumeHeldItem")]
        public static bool TryConsumeHeldItemAtOwner(TS_Instance self, int a_actorId, int a_ownerId, ItemActorType a_heldItem, CalendarTime a_time, ref TS_ScheduleC a_scheduleC,
            ref TS_ActionMapC a_actionMapC, ref PotentialAction.Collection a_collection) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_ownerId, out Actor _)) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> consumers)) {
                Actor.GetActorsWithModule<ConsumeModule>(a_ownerId, true, ref consumers);
                if (consumers.Count == 0) return false;
                foreach (int consumerId in consumers) {
                    ActorType type = ActorManager.Instance.GetActorType(consumerId);
                    if (type == null) continue;
                    TS_Instance.GetConsumeActions(a_actorId, a_heldItem, a_time, a_actionMapC, ref a_collection, type, consumerId);
                }
                return PotentialAction.Collection.__f_m_list(a_collection).Count > 0;
            }
        }

        // Consume actions of the props within 4 cells of the tourist.
        [Restores(TSM_I, "TryConsumeHeldItemAtLocation")]
        public static bool TryConsumeHeldItemAtLocation(TS_Instance self, int a_actorId, ItemActorType a_item, CalendarTime a_time, ref TS_ScheduleC a_scheduleC,
            ref TS_ActionMapC a_actionMapC, ref PotentialAction.Collection a_collection) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> props)) {
                ActorManager.Instance.GetActorsOfTypeSpatial<PropActorType>(PositionModule.Component.__f_m_levelPosition(ref posC), 4, ref props, false);
                foreach (Actor prop in props)
                    TS_Instance.GetConsumeActions(a_actorId, a_item, a_time, a_actionMapC, ref a_collection, Actor.__f_m_actorType(prop), Actor.__f_m_id(prop));
                return PotentialAction.Collection.__f_m_list(a_collection).Count > 0;
            }
        }

        // The action a consume module resolves for the held item, as potential actions on the item owner.
        [Restores(TSM_I, "GetConsumeActions")]
        public static bool GetConsumeActions(int a_actorId, ItemActorType a_heldItem, CalendarTime a_time, TS_ActionMapC a_actionMapC, ref PotentialAction.Collection a_collection,
            ActorType a_actorType, int a_itemId) {
            if (a_actorType == null) return false;
            // native inlines ActorType.HasModule<ConsumeModule>(out ...)
            ConsumeModule consume = a_actorType.GetModule<ConsumeModule>();
            if (consume == null) return false;
            if (!consume.CanConsume(a_heldItem)) return false;
            if (!ActionsModule.Component.Components.TryGet(a_itemId, out ActionsModule.Component actionsC)) {
                Debug.LogException(new Exception(string.Format("Consume action with no ActionsModule {0}", a_actorType)));
                return false;
            }
            if (actionsC.Disabled) return false;
            if (!consume.TryResolveAction(actionsC.Source, out TS_ActionDefinition action)) return false;
            ScheduleSystemUtils.TryGetPotentialActions(a_actorId, a_itemId, ActiveMap(ref a_actionMapC), action, a_time, ref a_collection);
            return true;
        }
        // ================================================================ choosing

        // Sorts the pool (distance counts for less while the tourist is rested, not at all just after arrival) and
        // executes the first valid action; the choice is kept in the schedule history (last 20).
        [Restores(TSM_I, "ChooseItem")]
        public static bool ChooseItem(TS_Instance self, int a_actorId, CalendarTime a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC, PotentialAction.Collection pool) {
            if (PotentialAction.Collection.__f_m_list(pool).Count == 0) return false;
            ActorSchedule.Component actorScheduleC = ActorSchedule.Component.Components.Get(a_actorId);
            ActorSchedule.GoalMatch goals = default;
            actorScheduleC.GetValidGoals(a_time, ref goals);
            CalendarData data = CalendarManager.Instance.m_data;
            int minutes = (int)Math.Floor(a_time.TotalTimeInSeconds / data.SecondsPerMinute);
            float distanceBlend;
            if (self.IsInInitialCooldownPeriod(a_actorId, minutes)) {
                distanceBlend = 0f;
            } else {
                GlobalVariableManager.TryGet(out GlobalVars_Stats statVars);
                StatModule.Component statC = StatModule.Component.Components.Get(a_actorId);
                StatType rest = statVars.Rest;
                int raw = statC.GetRawStatValue(rest, false);
                int cap = statC.GetCap(rest, true); // inlined natively
                distanceBlend = (float)raw / (float)cap;
            }
            int chosen = -1;
            using (TS_Instance.__f_s_chooseAction().Auto()) {
                using (ThreadSafeListPool<int>.Get(out List<int> order)) {
                    TS_Instance.__f_m_sorter(self).Sort(a_actorId, distanceBlend, ref pool, ref order);
                    for (int i = 0; i < order.Count; i++) {
                        int index = order[i];
                        PotentialAction action = pool[index];
                        if (!ActionsHelper.IsActionValid(action)) continue;
                        if (!ScheduleSystem.TryExecuteSchedule(a_actorId, action, goals, ref a_scheduleC, false, false)) continue;
                        Stack<string> history = TS_Instance.__f_m_scheduleHistory(self);
                        history.Push(string.Format("{0} ({1}/{2})", action, index, pool.Count));
                        while (TS_Instance.__f_m_scheduleHistory(self).Count > 20) TS_Instance.__f_m_scheduleHistory(self).Pop();
                        chosen = index;
                        break;
                    }
                }
            }
            if (self.Source.WriteDebugData) TS_Instance.Write(a_actorId, chosen, distanceBlend, pool);
            return chosen >= 0;
        }
        // ================================================================ leaves outside the pass areas (ConsumeModule)

        // The item is listed directly, or its item category is one of the module's categories.
        [Restores("Core.Actors.Modules.ConsumeModule", "CanConsume")]
        public static bool ConsumeModule_CanConsume(ConsumeModule self, ItemActorType a_type) {
            for (int i = 0; i < self.Items.Length; i++) {
                if (self.Items[i] == a_type) return true;
            }
            for (int i = 0; i < self.Categories.Length; i++) {
                if (self.Categories[i].Equals(a_type.ItemCategory)) return true;
            }
            return false;
        }

        // The module action whose GUID is ActionRef.
        [Restores("Core.Actors.Modules.ConsumeModule", "TryResolveAction")]
        public static bool ConsumeModule_TryResolveAction(ConsumeModule self, ActionsModule a_module, out TS_ActionDefinition a_action) {
            TS_ActionDefinition[] actions = ActionsModule.__f_m_actions(a_module);
            for (int i = 0; i < actions.Length; i++) {
                if (actions[i].GUID == self.ActionRef) {
                    a_action = actions[i];
                    return true;
                }
            }
            a_action = null;
            return false;
        }
    }
}
