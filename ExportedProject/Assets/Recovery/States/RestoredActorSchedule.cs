using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.Data;
using Core.GameLogic;
using Core.Managers;
using Core.Networking;
using Core.NPC;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Stats;
using Core.Tools.Extensions;
using AS_Component = Core.Actors.Schedules.ActorSchedule.Component;
using AS_GoalMatch = Core.Actors.Schedules.ActorSchedule.GoalMatch;
using AS_Slot = Core.Actors.Schedules.ActorSchedule.Slot;
using AS_SlotRef = Core.Actors.Schedules.ActorSchedule.SlotRef;
using SM_Component = Core.Actors.Modules.ScheduleModule.Component;
using SM_History = Core.Actors.Modules.ScheduleModule.Component.HistoryInfo;
using SM_State = Core.Actors.Components.LogicComponent.ECompleteState;

namespace GGT.Recovery.States {
    // Schedule data of an actor.
    //
    //   ScheduleModule.InitInternal (RestoredModulesAgents.cs, matches native) adds ScheduleModule.Component and, when the
    //   module has a schedule SO, calls ActorSchedule.AddScheduleComponent: that is the ONLY native code that adds an
    //   ActorSchedule.Component (Source = the SO). It was a placeholder, which is why the collection had 0 actors.
    //
    //   ScheduleSystem.TryFindSchedule: Component.GetActiveSlots (every slot of every unique schedule that passes
    //   IsSlotActive: MaxPerDay tally, every TimeWindow of the slot, the slot condition) -> Component.SetActiveSlots
    //   (exit slots that are gone, enter new ones, remember them in m_prevActiveSlots).
    //   ScheduleSystem.TryExecuteSchedule / the managers: Component.GetValidGoals -> GoalMatch (slot -> goals, unique
    //   goals); ScheduleGoal.Matches picks the goals an action serves.
    //   LogicSystem.OnLogicComplete: ScheduleModule.Component.OnTaskComplete -> TaskHistory (kept 60 minutes), the
    //   on-complete stats and the goal / slot tallies. The cooldown checks read TaskHistory.
    //
    // Everything here runs on the SimThread except AddScheduleComponent (actor creation, main thread).
    public static class RestoredActorSchedule {
        const string AS = "Core.Actors.Schedules.ActorSchedule";
        const string ASC = "Core.Actors.Schedules.ActorSchedule/Component";
        const string ASS = "Core.Actors.Schedules.ActorSchedule/Slot";
        const string ASR = "Core.Actors.Schedules.ActorSchedule/SlotRef";
        const string ASG = "Core.Actors.Schedules.ActorSchedule/GoalMatch";
        const string SG = "Core.Actors.Schedules.ScheduleGoal";
        const string SGG = "Core.Actors.Schedules.ScheduleGoalGroup";
        const string SMC = "Core.Actors.Modules.ScheduleModule/Component";
        const string TW = "Core.Calendar.TimeWindow";

        static AS_SlotRef MakeSlotRef(ActorSchedule a_schedule, Core.Utils.UID a_slotId) {
            AS_SlotRef slotRef = default;
            slotRef.Schedule = a_schedule;
            slotRef.SlotId = a_slotId;
            return slotRef;
        }

        // ================================================================ ActorSchedule

        [Restores(AS, "get_Components")]
        public static ComponentCollection<AS_Component> ActorSchedule_get_Components() => AS_Component.Components;

        [Restores(AS, "get_Slots")]
        public static AS_Slot[] ActorSchedule_get_Slots(ActorSchedule self) => self.m_scheduleSlots;

        [Restores(AS, "GetSlot")]
        public static AS_Slot ActorSchedule_GetSlot(ActorSchedule self, Core.Utils.UID a_id) {
            AS_Slot[] slots = self.m_scheduleSlots;
            for (int i = 0; i < slots.Length; i++) {
                AS_Slot slot = slots[i];
                if (slot.ID == a_id) return slot;
            }
            throw new Exception(string.Format("Unable to find slot with id {0} on {1}", a_id, self.name));
        }

        // The component that puts an actor under ScheduleSystem control. Called from ScheduleModule.InitInternal.
        [Restores(AS, "AddScheduleComponent")]
        public static void ActorSchedule_AddScheduleComponent(ActorSchedule self, Actor a_actor) {
            AS_Component component = default;
            component.Source = self;
            AS_Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores(AS, "IsSlotActive")]
        public static bool ActorSchedule_IsSlotActive(ActorSchedule a_schedule, AS_Slot a_slot, CalendarTime a_time, AS_Component a_component) {
            if (a_slot.MaxPerDay > 0 && a_component.GetTally(MakeSlotRef(a_schedule, a_slot.ID)) >= a_slot.MaxPerDay) return false;
            if (!a_slot.CheckTime(a_time)) return false;
            return a_slot.CheckConditions(a_component.ActorId);
        }

        [Restores(AS, "IsSlotActive")]
        public static bool ActorSchedule_IsSlotActive_Ref(AS_SlotRef a_slot, CalendarTime a_time, AS_Component a_component) {
            AS_Slot slot = a_slot.Slot;
            if (slot.MaxPerDay > 0 && a_component.GetTally(a_slot) >= slot.MaxPerDay) return false;
            if (!slot.CheckTime(a_time)) return false;
            return slot.CheckConditions(a_component.ActorId);
        }

        [Restores(AS, "GetActiveSlots")]
        public static void ActorSchedule_GetActiveSlots(ActorSchedule self, CalendarTime a_time, AS_Component a_component, ref List<AS_SlotRef> a_activeSlotList) {
            for (int i = 0; i < self.m_scheduleSlots.Length; i++) {
                AS_Slot slot = self.m_scheduleSlots[i];
                if (ActorSchedule.IsSlotActive(self, slot, a_time, a_component)) a_activeSlotList.Add(MakeSlotRef(self, slot.ID));
            }
        }

        // The int of each entry is the index of the slot in the schedule.
        [Restores(AS, "GetValidGoals")]
        public static void ActorSchedule_GetValidGoals_List(ActorSchedule self, CalendarTime a_time, AS_Component a_component, ref List<(ScheduleGoal, int)> a_goals) {
            for (int i = 0; i < self.m_scheduleSlots.Length; i++) {
                AS_Slot slot = self.m_scheduleSlots[i];
                if (ActorSchedule.IsSlotActive(self, slot, a_time, a_component)) a_goals.Add((slot.Goal, i));
            }
        }

        [Restores(AS, "GetValidGoals")]
        public static void ActorSchedule_GetValidGoals(ActorSchedule self, CalendarTime a_time, AS_Component a_component, ref AS_GoalMatch a_goals) {
            for (int i = 0; i < self.m_scheduleSlots.Length; i++) {
                AS_Slot slot = self.m_scheduleSlots[i];
                if (!ActorSchedule.IsSlotActive(self, slot, a_time, a_component)) continue;
                if (a_goals.UniqueGoalsMatched == null) a_goals.UniqueGoalsMatched = new HashSet<ScheduleGoal>();
                if (a_goals.SlotsMatched == null) a_goals.SlotsMatched = new Dictionary<AS_SlotRef, HashSet<ScheduleGoal>>();
                a_goals.UniqueGoalsMatched.Add(slot.Goal);
                AS_SlotRef slotRef = MakeSlotRef(self, slot.ID);
                if (!a_goals.SlotsMatched.ContainsKey(slotRef)) a_goals.SlotsMatched[slotRef] = new HashSet<ScheduleGoal>();
                a_goals.SlotsMatched[slotRef].Add(slot.Goal);
            }
        }

        // ================================================================ ActorSchedule.Slot

        [Restores(ASS, "CheckConditions")]
        public static bool Slot_CheckConditions(ref AS_Slot self, int a_actorId) {
            if (self.Condition != null) return self.Condition.Condition.Group.Evaluate(a_actorId, a_actorId);
            return true;
        }

        // Every time window of the slot has to contain the time (TimeWindow.IsInTimeWindow(CalendarData, CalendarTime)
        // is inlined natively).
        [Restores(ASS, "CheckTime")]
        public static bool Slot_CheckTime(ref AS_Slot self, CalendarTime a_time) {
            TimeWindow[] times = self.Times;
            for (int i = 0; i < times.Length; i++) {
                TimeWindow window = times[i];
                if (!window.IsInTimeWindow(SingletonManager<CalendarManager>.Instance.m_data, a_time)) return false;
            }
            return true;
        }

        [Restores(ASS, "ToString")]
        public static string Slot_ToString(ref AS_Slot self) {
            string goal = string.Empty;
            if (self.Goal != null) goal = self.Goal.name.Replace("ScheduleGoal_", "");
            string max = self.MaxPerDay > 0 ? string.Format(" Max:{0}", self.MaxPerDay) : "";
            return string.Format("{0}:{1}{2}", self.ID, goal, max);
        }

        // ================================================================ ActorSchedule.SlotRef

        [Restores(ASR, ".ctor")]
        public static void SlotRef_Ctor(ref AS_SlotRef self, ActorSchedule a_schedule, Core.Utils.UID a_slotId) {
            self.Schedule = a_schedule;
            self.SlotId = a_slotId;
        }

        // ActorSchedule.GetSlot inlined natively (a null Schedule is a NullReferenceException there too).
        [Restores(ASR, "get_Slot")]
        public static AS_Slot SlotRef_get_Slot(ref AS_SlotRef self) {
            AS_Slot[] slots = self.Schedule.m_scheduleSlots;
            for (int i = 0; i < slots.Length; i++) {
                AS_Slot slot = slots[i];
                if (slot.ID == self.SlotId) return slot;
            }
            throw new Exception(string.Format("Unable to find slot with id {0} on {1}", self.SlotId, self.Schedule.name));
        }

        [Restores(ASR, "Equals")]
        public static bool SlotRef_Equals(ref AS_SlotRef self, AS_SlotRef x) => object.Equals(x.Schedule, self.Schedule) && x.SlotId.Equals(self.SlotId);

        [Restores(ASR, "Equals")]
        public static bool SlotRef_EqualsObj(ref AS_SlotRef self, object obj) =>
            obj is AS_SlotRef other && object.Equals(other.Schedule, self.Schedule) && other.SlotId.Equals(self.SlotId);

        [Restores(ASR, "GetHashCode")]
        public static int SlotRef_GetHashCode(ref AS_SlotRef self) => HashCode.Combine(self.Schedule, self.SlotId);

        [Restores(ASR, "ToString")]
        public static string SlotRef_ToString(ref AS_SlotRef self) => string.Format("{0} : {1}", self.Schedule.name, self.SlotId);

        [Restores(ASR, "Serialize")]
        public static void SlotRef_Serialize(ref AS_SlotRef self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================================================================ ActorSchedule.GoalMatch

        // Copies the slots of a_source whose goal set contains a_match (the goal sets are shared, not cloned).
        [Restores(ASG, "CopySlots")]
        public static void GoalMatch_CopySlots(ref AS_GoalMatch self, AS_GoalMatch a_source, ScheduleGoal a_match) {
            if (a_source.SlotsMatched == null) return;
            if (self.SlotsMatched == null) self.SlotsMatched = new Dictionary<AS_SlotRef, HashSet<ScheduleGoal>>();
            foreach (KeyValuePair<AS_SlotRef, HashSet<ScheduleGoal>> entry in a_source.SlotsMatched) {
                if (entry.Value.Contains(a_match)) self.SlotsMatched[entry.Key] = entry.Value;
            }
        }

        [Restores(ASG, "Serialize")]
        public static void GoalMatch_Serialize(ref AS_GoalMatch self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // ================================================================ ActorSchedule.Component: collection plumbing

        [Restores(ASC, ".cctor")]
        public static void Component_Cctor() {
            var collection = new ComponentCollection<AS_Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            AS_Component.Components = collection;
        }

        [Restores(ASC, "get_SystemType")]
        public static Type Component_get_SystemType(ref AS_Component self) => typeof(AS_Component);

        [Restores(ASC, "TryGet")]
        public static bool Component_TryGet(ref AS_Component self, int a_actorId) => AS_Component.Components.TryGet(a_actorId, out self);

        [Restores(ASC, "Remove")]
        public static void Component_Remove(ref AS_Component self, int a_actorId) => AS_Component.Components.Remove(a_actorId);

        [Restores(ASC, "Add")]
        public static void Component_Add(ref AS_Component self, int a_actorId, bool a_replaceIfExists) =>
            AS_Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(ASC, "Commit")]
        public static void Component_Commit(ref AS_Component self, bool a_triggerChangeEvent) => AS_Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores(ASC, "TryGetInChildren")]
        public static bool Component_TryGetInChildren(ref AS_Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = AS_Component.Components.TryGetInChildren(a_parentId, out AS_Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(ASC, "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Component_GetComponentsCopy(ref AS_Component self) =>
            ComponentCollection<AS_Component>.GetComponentsCopy(AS_Component.Components);

        [Restores(ASC, "WriteComponents")]
        public static void Component_WriteComponents(ref AS_Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<AS_Component>.WriteComponents(AS_Component.Components, a_serializer, a_version);

        [Restores(ASC, "SetComponents")]
        public static void Component_SetComponents(ref AS_Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<AS_Component>.SetComponents(AS_Component.Components, a_components);

        [Restores(ASC, "ClearComponents")]
        public static void Component_ClearComponents(ref AS_Component self) => AS_Component.Components.ClearComponents();

        [Restores(ASC, "Dispose")]
        public static void Component_Dispose(ref AS_Component self) => self.Commit(true);

        [Restores(ASC, "Serialize")]
        public static void Component_Serialize(ref AS_Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // native has no override: IActorComponent's default body returns true (the compat stub returned false)
        [Restores(ASC, "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool Component_IsValidComponent(ref AS_Component self) => true;

        // ================================================================ ActorSchedule.Component: getters and tallies

        [Restores(ASC, "get_PartialPathMaxDistance")]
        public static int Component_get_PartialPathMaxDistance(ref AS_Component self) {
            if (!AS_Component.__f_m_generatedPartialMaxPath(ref self)) {
                int distance = RoutingSystem.GetPartialPathMaxDistance(self.ActorId);
                AS_Component.__f_m_partialPathMaxDistance(ref self) = distance;
                AS_Component.__f_m_generatedPartialMaxPath(ref self) = true;
                return distance;
            }
            return AS_Component.__f_m_partialPathMaxDistance(ref self);
        }

        [Restores(ASC, "get_UniqueSchedules")]
        public static HashSet<ActorSchedule> Component_get_UniqueSchedules(ref AS_Component self) {
            if (AS_Component.__f_m_uniqueSchedules(ref self) == null) self.RefreshUniqueSchedules();
            return AS_Component.__f_m_uniqueSchedules(ref self);
        }

        [Restores(ASC, "get_PrevActiveSlots")]
        public static List<AS_SlotRef> Component_get_PrevActiveSlots(ref AS_Component self) => AS_Component.__f_m_prevActiveSlots(ref self);

        [Restores(ASC, "get_NeedsUniqueSchedulesRefresh")]
        public static bool Component_get_NeedsUniqueSchedulesRefresh(ref AS_Component self) => AS_Component.__f_m_uniqueSchedules(ref self) == null;

        [Restores(ASC, "GoalTally")]
        public static int Component_GoalTally(ref AS_Component self, ScheduleGoal a_goal) {
            Dictionary<ScheduleGoal, int> tally = AS_Component.__f_m_goalTally(ref self);
            if (tally != null) return tally.GetValueOrDefault(a_goal, 0);
            return 0;
        }

        static bool TallyMet<TKey>(Dictionary<TKey, int> a_results, TKey a_key) =>
            a_results != null && a_results.TryGetValue(a_key, out int count) && count > 0;

        [Restores(ASC, "GoalMetToday")]
        public static bool Component_GoalMetToday(ref AS_Component self, ScheduleGoal a_goal) => TallyMet(AS_Component.__f_m_goalTally(ref self), a_goal);

        [Restores(ASC, "GoalMetYesterday")]
        public static bool Component_GoalMetYesterday(ref AS_Component self, ScheduleGoal a_goal) =>
            TallyMet(AS_Component.__f_m_previousGoalTally(ref self), a_goal);

        [Restores(ASC, "GoalMet")]
        public static bool Component_GoalMet(ref AS_Component self, ScheduleGoal a_goal, Dictionary<ScheduleGoal, int> a_results) => TallyMet(a_results, a_goal);

        [Restores(ASC, "SlotMetToday")]
        public static bool Component_SlotMetToday(ref AS_Component self, AS_SlotRef a_guid) => TallyMet(AS_Component.__f_m_slotTally(ref self), a_guid);

        [Restores(ASC, "SlotMetYesterday")]
        public static bool Component_SlotMetYesterday(ref AS_Component self, AS_SlotRef a_guid) =>
            TallyMet(AS_Component.__f_m_previousSlotTally(ref self), a_guid);

        [Restores(ASC, "SlotMet")]
        public static bool Component_SlotMet(ref AS_Component self, AS_SlotRef a_slot, Dictionary<AS_SlotRef, int> a_results) => TallyMet(a_results, a_slot);

        [Restores(ASC, "GetTally")]
        public static int Component_GetTally(ref AS_Component self, AS_SlotRef a_slotRef) {
            Dictionary<AS_SlotRef, int> tally = AS_Component.__f_m_slotTally(ref self);
            if (tally != null && tally.TryGetValue(a_slotRef, out int count)) return count;
            return 0;
        }

        [Restores(ASC, "IncreaseTally")]
        public static void Component_IncreaseTally(ref AS_Component self, AS_GoalMatch a_goalsMatch) {
            if (AS_Component.__f_m_goalTally(ref self) == null) AS_Component.__f_m_goalTally(ref self) = new Dictionary<ScheduleGoal, int>();
            if (AS_Component.__f_m_slotTally(ref self) == null) AS_Component.__f_m_slotTally(ref self) = new Dictionary<AS_SlotRef, int>();
            if (a_goalsMatch.UniqueGoalsMatched != null) {
                foreach (ScheduleGoal goal in a_goalsMatch.UniqueGoalsMatched) AS_Component.__f_m_goalTally(ref self).AddTally(goal, 1);
            }
            if (a_goalsMatch.SlotsMatched != null) {
                foreach (KeyValuePair<AS_SlotRef, HashSet<ScheduleGoal>> entry in a_goalsMatch.SlotsMatched)
                    AS_Component.__f_m_slotTally(ref self).AddTally(entry.Key, 1);
            }
        }

        [Restores(ASC, "IncreaseSlotTally")]
        public static void Component_IncreaseSlotTally(ref AS_Component self, AS_SlotRef a_slot) {
            if (AS_Component.__f_m_slotTally(ref self) == null) AS_Component.__f_m_slotTally(ref self) = new Dictionary<AS_SlotRef, int>();
            AS_Component.__f_m_slotTally(ref self).AddTally(a_slot, 1);
        }

        // Today's tallies become yesterday's, the entered slots are forgotten (so they are entered again by the next
        // SetActiveSlots) and every timed schedule loses one day.
        [Restores(ASC, "NewDay")]
        public static void Component_NewDay(ref AS_Component self, int a_newDay) {
            Dictionary<ScheduleGoal, int> goalTally = AS_Component.__f_m_goalTally(ref self);
            if (goalTally != null) {
                AS_Component.__f_m_previousGoalTally(ref self) = goalTally.Clone(null);
                AS_Component.__f_m_goalTally(ref self).Clear();
            }
            Dictionary<AS_SlotRef, int> slotTally = AS_Component.__f_m_slotTally(ref self);
            if (slotTally != null) {
                AS_Component.__f_m_previousSlotTally(ref self) = slotTally.Clone(null);
                AS_Component.__f_m_slotTally(ref self).Clear();
            }
            if (AS_Component.__f_m_prevActiveSlots(ref self) != null) AS_Component.__f_m_prevActiveSlots(ref self).Clear();
            StatModule.Component.SetWeightsDirty(self.ActorId);
            if (self.TimedSchedules != null) {
                bool removed = false;
                foreach (ActorSchedule schedule in self.TimedSchedules.Keys.ToList()) {
                    self.TimedSchedules[schedule] = self.TimedSchedules[schedule] - 1;
                    if (self.TimedSchedules[schedule] <= 0) removed |= self.TimedSchedules.Remove(schedule);
                }
                if (removed) self.RefreshUniqueSchedules();
            }
            self.Day = a_newDay;
        }

        // ================================================================ ActorSchedule.Component: slots and goals

        [Restores(ASC, "GetValidGoals")]
        public static void Component_GetValidGoals(ref AS_Component self, CalendarTime a_time, ref AS_GoalMatch a_goals) {
            if (AS_Component.__f_m_uniqueSchedules(ref self) == null) self.RefreshUniqueSchedules();
            foreach (ActorSchedule schedule in AS_Component.__f_m_uniqueSchedules(ref self)) schedule.GetValidGoals(a_time, self, ref a_goals);
        }

        // a_component is only read (tallies, actor id); the unique schedules come from `self`.
        [Restores(ASC, "GetActiveSlots")]
        public static void Component_GetActiveSlots(ref AS_Component self, CalendarTime a_time, AS_Component a_component, ref List<AS_SlotRef> a_out) {
            if (AS_Component.__f_m_uniqueSchedules(ref self) == null) self.RefreshUniqueSchedules();
            foreach (ActorSchedule schedule in AS_Component.__f_m_uniqueSchedules(ref self)) {
                for (int i = 0; i < schedule.m_scheduleSlots.Length; i++) {
                    AS_Slot slot = schedule.m_scheduleSlots[i];
                    if (ActorSchedule.IsSlotActive(schedule, slot, a_time, a_component)) a_out.Add(MakeSlotRef(schedule, slot.ID));
                }
            }
        }

        // Diffs the active slots against the ones entered before: slots that are gone are exited, new ones entered.
        // a_changed is only ever set, never cleared. The caller commits the component.
        [Restores(ASC, "SetActiveSlots")]
        public static void Component_SetActiveSlots(ref AS_Component self, List<AS_SlotRef> a_slotCache, ref bool a_changed) {
            if (AS_Component.__f_m_prevActiveSlots(ref self) == null) AS_Component.__f_m_prevActiveSlots(ref self) = new List<AS_SlotRef>();
            for (int i = AS_Component.__f_m_prevActiveSlots(ref self).Count - 1; i >= 0; i--) {
                if (!a_slotCache.Contains(AS_Component.__f_m_prevActiveSlots(ref self)[i])) {
                    self.TryExitSlot(AS_Component.__f_m_prevActiveSlots(ref self)[i]);
                    AS_Component.__f_m_prevActiveSlots(ref self).RemoveAt(i);
                    a_changed = true;
                }
            }
            for (int i = 0; i < a_slotCache.Count; i++) {
                if (!AS_Component.__f_m_prevActiveSlots(ref self).Contains(a_slotCache[i])) {
                    self.TryEnterSlot(a_slotCache[i]);
                    AS_Component.__f_m_prevActiveSlots(ref self).Add(a_slotCache[i]);
                    a_changed = true;
                }
            }
            if (a_changed) StatModule.Component.SetWeightsDirty(self.ActorId);
        }

        // Leaving a slot: its exit logic, its tool permissions and its outfit / animation definitions are taken back.
        [Restores(ASC, "TryExitSlot")]
        public static void Component_TryExitSlot(ref AS_Component self, AS_SlotRef a_slotRef) {
            AS_Slot slot = a_slotRef.Slot;
            if (slot.OnExitSlot != null) LogicSystem.Execute(0, self.ActorId, self.ActorId, slot.OnExitSlot.VariableGroup);
            if (ToolInteractorModule.Component.Components.TryGet(self.ActorId, out ToolInteractorModule.Component toolC) && slot.ValidToolTypes != null) {
                for (int i = 0; i < slot.ValidToolTypes.Length; i++) {
                    ToolActorType tool = slot.ValidToolTypes[i];
                    if (toolC.ToolPermissions != null) toolC.ToolPermissions.Remove(tool);
                }
                ToolInteractorModule.Component.Components.Commit(toolC, true);
            }
            NPCVisualDefinition_Outfit_BaseSO[] visuals = slot.ScheduleVisualDef;
            NPCAnimationDefinitionSO[] anims = slot.ScheduleAnimDef;
            if ((visuals == null || visuals.Length <= 0) && (anims == null || anims.Length <= 0)) return;
            if (!NPCDefinitionModule.Component.Components.TryGet(self.ActorId, out NPCDefinitionModule.Component npcC)) return;
            bool changed = false;
            if (visuals != null) {
                for (int i = 0; i < visuals.Length; i++) {
                    NPCVisualDefinition_Outfit_BaseSO visual = visuals[i];
                    if (visual != null) {
                        // PushRemovePendingVisualDefinitionToStack, inlined natively
                        NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref npcC).Add(visual);
                        changed = true;
                    }
                }
            }
            if (anims != null) {
                for (int i = 0; i < anims.Length; i++) {
                    NPCAnimationDefinitionSO anim = anims[i];
                    if (anim != null) {
                        // RemoveAnimationDefinitionFromStack, inlined natively
                        npcC.m_animDefinitionStack.Remove(anim);
                        changed = true;
                    }
                }
            }
            if (changed) NPCDefinitionModule.Component.Components.Commit(npcC, false);
        }

        // Entering a slot: its enter logic, its tool permissions and its outfit / animation definitions are applied.
        [Restores(ASC, "TryEnterSlot")]
        public static void Component_TryEnterSlot(ref AS_Component self, AS_SlotRef a_slotRef) {
            AS_Slot slot = a_slotRef.Slot;
            if (slot.OnEnterSlot != null) LogicSystem.Execute(0, self.ActorId, self.ActorId, slot.OnEnterSlot.VariableGroup);
            if (ToolInteractorModule.Component.Components.TryGet(self.ActorId, out ToolInteractorModule.Component toolC) && slot.ValidToolTypes != null) {
                for (int i = 0; i < slot.ValidToolTypes.Length; i++) toolC.AddToolPermission(slot.ValidToolTypes[i]);
                ToolInteractorModule.Component.Components.Commit(toolC, true);
            }
            NPCVisualDefinition_Outfit_BaseSO[] visuals = slot.ScheduleVisualDef;
            NPCAnimationDefinitionSO[] anims = slot.ScheduleAnimDef;
            if ((visuals == null || visuals.Length <= 0) && (anims == null || anims.Length <= 0)) return;
            if (!NPCDefinitionModule.Component.Components.TryGet(self.ActorId, out NPCDefinitionModule.Component npcC)) return;
            bool changed = false;
            if (visuals != null) {
                for (int i = 0; i < visuals.Length; i++) {
                    NPCVisualDefinition_Outfit_BaseSO visual = visuals[i];
                    if (visual != null) {
                        npcC.PushAddPendingVisualDefinitionToStack(visual);
                        changed = true;
                    }
                }
            }
            if (anims != null) {
                for (int i = 0; i < anims.Length; i++) {
                    NPCAnimationDefinitionSO anim = anims[i];
                    if (anim != null) {
                        npcC.AddAnimationDefinitionToStack(anim);
                        changed = true;
                    }
                }
            }
            if (changed) NPCDefinitionModule.Component.Components.Commit(npcC, false);
        }

        // True when one of the slots the actor is in right now has a goal that matches a_goal.
        [Restores(ASC, "IsGoalActive")]
        public static bool Component_IsGoalActive(ref AS_Component self, ScheduleGoal a_goal) {
            List<AS_SlotRef> active = AS_Component.__f_m_prevActiveSlots(ref self);
            if (active == null) return false;
            foreach (AS_SlotRef slotRef in active) {
                if (slotRef.Slot.Goal.Matches(a_goal)) return true;
            }
            return false;
        }

        // ================================================================ ActorSchedule.Component: injected / timed schedules

        // Returns true when the schedule was not in the dictionary before (or had a tally of 0).
        [Restores(ASC, "AddToTallyDictionary")]
        public static bool Component_AddToTallyDictionary(ref Dictionary<ActorSchedule, int> a_dict, ActorSchedule a_schedule, int a_value) {
            if (!a_dict.TryGetValue(a_schedule, out int previous)) {
                previous = 0;
                a_dict[a_schedule] = 0;
            }
            a_dict[a_schedule] = a_dict[a_schedule] + a_value;
            return previous == 0;
        }

        // Returns true when the schedule was removed from the dictionary.
        [Restores(ASC, "TryRemoveFromTallyDictionary")]
        public static bool Component_TryRemoveFromTallyDictionary(ref Dictionary<ActorSchedule, int> a_dict, ActorSchedule a_schedule, int a_value) {
            if (!a_dict.TryGetValue(a_schedule, out int current)) return false;
            int left = current - a_value;
            if (left > 0) {
                a_dict[a_schedule] = left;
                return false;
            }
            a_dict.Remove(a_schedule);
            return true;
        }

        [Restores(ASC, "ClearInjectedSchedules")]
        public static void Component_ClearInjectedSchedules(int a_actor, bool a_removeInjectedScheduleLock) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            component.InjectedSchedules = null;
            if (a_removeInjectedScheduleLock) component.OnlyUseInjectedSchedules = false;
            AS_Component.Components.Commit(component, true);
        }

        [Restores(ASC, "HasSchedule")]
        public static bool Component_HasSchedule(int a_actorId, ActorSchedule a_schedule) {
            if (!AS_Component.Components.TryGet(a_actorId, out AS_Component component)) return false;
            return TallyMet(component.TimedSchedules, a_schedule) || TallyMet(component.InjectedSchedules, a_schedule);
        }

        // a_minNumDays is not read by the native code.
        [Restores(ASC, "HasTimedSchedule")]
        public static bool Component_HasTimedSchedule(int a_actor, ActorSchedule a_schedule, int a_minNumDays) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return false;
            return TallyMet(component.TimedSchedules, a_schedule);
        }

        [Restores(ASC, "AddTimedSchedule")]
        public static void Component_AddTimedSchedule(int a_actor, ActorSchedule a_schedule, int a_numDays) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            if (component.TimedSchedules == null) component.TimedSchedules = new Dictionary<ActorSchedule, int>();
            if (AS_Component.AddToTallyDictionary(ref component.TimedSchedules, a_schedule, a_numDays)) component.RefreshUniqueSchedules();
            AS_Component.Components.Commit(component, true);
        }

        [Restores(ASC, "RemoveSchedule")]
        public static void Component_RemoveSchedule(int a_actor, ActorSchedule a_schedule) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            bool removed = false;
            if (component.TimedSchedules != null) removed = AS_Component.TryRemoveFromTallyDictionary(ref component.TimedSchedules, a_schedule, 1);
            if (component.InjectedSchedules != null) removed |= AS_Component.TryRemoveFromTallyDictionary(ref component.InjectedSchedules, a_schedule, 1);
            if (!removed) return;
            component.RefreshUniqueSchedules();
            AS_Component.Components.Commit(component, true);
        }

        [Restores(ASC, "RemoveTimedSchedule")]
        public static void Component_RemoveTimedSchedule(int a_actor, ActorSchedule a_schedule) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            if (component.TimedSchedules == null) return;
            if (AS_Component.TryRemoveFromTallyDictionary(ref component.TimedSchedules, a_schedule, 1)) component.RefreshUniqueSchedules();
            AS_Component.Components.Commit(component, true);
        }

        [Restores(ASC, "InjectSchedule")]
        public static void Component_InjectSchedule(int a_actor, ActorSchedule a_injectedSchedule, bool a_onlyUseInjected) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            if (component.InjectedSchedules == null) component.InjectedSchedules = new Dictionary<ActorSchedule, int>();
            if (AS_Component.AddToTallyDictionary(ref component.InjectedSchedules, a_injectedSchedule, 1)) component.RefreshUniqueSchedules();
            if (a_onlyUseInjected) component.OnlyUseInjectedSchedules = true;
            AS_Component.Components.Commit(component, true);
        }

        [Restores(ASC, "RemoveInjectedSchedule")]
        public static void Component_RemoveInjectedSchedule(int a_actor, ActorSchedule a_injectedSchedule) {
            if (!AS_Component.Components.TryGet(a_actor, out AS_Component component)) return;
            if (component.InjectedSchedules == null) return;
            if (AS_Component.TryRemoveFromTallyDictionary(ref component.InjectedSchedules, a_injectedSchedule, 1)) component.RefreshUniqueSchedules();
            AS_Component.Components.Commit(component, true);
        }

        // ================================================================ ScheduleGoal / ScheduleGoalGroup

        // A plain goal is in the list when the list holds it; groups in the list are searched instead of compared.
        [Restores(SG, "IsIn")]
        public static bool ScheduleGoal_IsIn(ScheduleGoal self, IEnumerable<ScheduleGoal> a_goals) {
            if (a_goals == null) return false;
            foreach (ScheduleGoal goal in a_goals) {
                if (goal is ScheduleGoalGroup group) {
                    if (self.IsIn(group.Goals)) return true;
                }
                else if (goal == self) return true;
            }
            return false;
        }

        [Restores(SG, "Matches")]
        public static bool ScheduleGoal_Matches(ScheduleGoal self, ScheduleGoal a_goal) => self == a_goal;

        [Restores(SG, "Matches")]
        public static bool ScheduleGoal_Matches_Array(ScheduleGoal self, ScheduleGoal[] a_goalList) {
            for (int i = 0; i < a_goalList.Length; i++) {
                if (self.Matches(a_goalList[i])) return true;
            }
            return false;
        }

        // Collects every goal the schedule currently offers that matches one of the action's goals. Nothing wanted and
        // nothing offered counts as a match.
        [Restores(SG, "Matches")]
        public static bool ScheduleGoal_Matches_Potential(AS_GoalMatch a_potentialGoals, ScheduleGoal[] a_goals, ref List<ScheduleGoal> a_matchedGoals) {
            bool noGoals = a_goals == null || a_goals.Length == 0;
            bool noPotential = a_potentialGoals.UniqueGoalsMatched == null || a_potentialGoals.UniqueGoalsMatched.Count == 0;
            if (noGoals && noPotential) return true;
            if (noGoals || noPotential) return false;
            foreach (ScheduleGoal goal in a_potentialGoals.UniqueGoalsMatched) {
                for (int i = 0; i < a_goals.Length; i++) {
                    if (goal.Matches(a_goals[i])) {
                        a_matchedGoals.Add(goal);
                        break;
                    }
                }
            }
            return a_matchedGoals.Count > 0;
        }

        // A group matches itself and whatever one of its members matches.
        [Restores(SGG, "Matches")]
        public static bool ScheduleGoalGroup_Matches(ScheduleGoalGroup self, ScheduleGoal a_goal) {
            if (self == a_goal) return true;
            ScheduleGoal[] goals = self.Goals;
            for (int i = 0; i < goals.Length; i++) {
                if (goals[i].Matches(a_goal)) return true;
            }
            return false;
        }

        [Restores(SGG, "GetIndex")]
        public static int ScheduleGoalGroup_GetIndex(ScheduleGoalGroup self, ScheduleGoal a_goal) {
            for (int i = 0; i < self.Goals.Length; i++) {
                if (self.Goals[i] == a_goal) return i;
            }
            return -1;
        }

        // Earlier members of the group weigh more.
        [Restores(SGG, "GetWeight")]
        public static int ScheduleGoalGroup_GetWeight(ScheduleGoalGroup self, ScheduleGoal[] a_goals) {
            int weight = 0;
            for (int i = 0; i < a_goals.Length; i++) {
                int index = ScheduleGoalGroup_GetIndex(self, a_goals[i]);
                if (index != -1) weight += (self.Goals.Length - index) * self.Goals.Length;
            }
            return weight;
        }

        // ================================================================ TimeWindow

        [Restores(TW, "get_Type")]
        public static TimeWindow.EType TimeWindow_get_Type(TimeWindow self) => self.m_type;

        [Restores(TW, "get_From")]
        public static TimeDefinition TimeWindow_get_From(TimeWindow self) => self.m_from;

        [Restores(TW, "get_To")]
        public static TimeDefinition TimeWindow_get_To(TimeWindow self) => self.m_to;

        // TimeDefinition.ToSeconds, inlined natively in both callers
        static int ToSeconds(TimeDefinition a_time, CalendarData a_data) =>
            (a_time.Hour * a_data.MinutesPerHour + a_time.Minute) * a_data.SecondsPerMinute + a_time.Second;

        [Restores(TW, "IsInTimeWindow")]
        public static bool TimeWindow_IsInTimeWindow(TimeWindow self, CalendarData a_data, CalendarTime a_time) {
            float toTime = ToSeconds(self.m_to, a_data);
            float fromTime = ToSeconds(self.m_from, a_data);
            return TimeWindow_IsInTimeWindow_Range(self, fromTime, toTime, a_time);
        }

        [Restores(TW, "IsInTimeWindow")]
        public static bool TimeWindow_IsInTimeWindow_Offset(TimeWindow self, CalendarData a_data, float a_secondsOffset, CalendarTime a_time) {
            float fromTime = ToSeconds(self.m_from, a_data) + a_secondsOffset;
            float toTime = ToSeconds(self.m_to, a_data) + a_secondsOffset;
            return TimeWindow_IsInTimeWindow_Range(self, fromTime, toTime, a_time);
        }

        // From_To: from <= time of day <= to. Before_After: time of day < to, or time of day > from.
        [Restores(TW, "IsInTimeWindow")]
        public static bool TimeWindow_IsInTimeWindow_Range(TimeWindow self, float fromTime, float toTime, CalendarTime a_time) {
            switch (self.m_type) {
                case TimeWindow.EType.From_To:
                    if (!(a_time.TimeOfDayInSeconds >= fromTime)) return false;
                    return toTime >= a_time.TimeOfDayInSeconds;
                case TimeWindow.EType.Before_After:
                    if (toTime > a_time.TimeOfDayInSeconds) return true;
                    return a_time.TimeOfDayInSeconds > fromTime;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(TW, "ToString")]
        public static string TimeWindow_ToString(TimeWindow self) {
            switch (self.m_type) {
                case TimeWindow.EType.From_To: return string.Format("From {0} to {1}", self.m_from, self.m_to);
                case TimeWindow.EType.Before_After: return string.Format("Before {0} or After {1}", self.m_to, self.m_from);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ ScheduleModule.Component

        [Restores(SMC, "get_IgnoreDistance")]
        public static bool SM_get_IgnoreDistance(ref SM_Component self) => ScheduleModule.__f_m_ignoreDistance(self.Source);

        [Restores(SMC, "get_RandomiseNormalPriorityTasks")]
        public static bool SM_get_RandomiseNormalPriorityTasks(ref SM_Component self) => ScheduleModule.__f_m_randomiseNormalPriorityTasks(self.Source);

        [Restores(SMC, "get_HasActiveTask")]
        public static bool SM_get_HasActiveTask(ref SM_Component self) => self.ActiveLogicId > 0;

        // Latest history entry of an action (owner actor + action guid).
        [Restores(SMC, "TryGetHistory")]
        public static bool SM_TryGetHistory(ref SM_Component self, int a_ownerId, int a_sourceGuid, out SM_History a_history) {
            a_history = default;
            if (self.TaskHistory == null) return false;
            for (int i = self.TaskHistory.Count - 1; i >= 0; i--) {
                SM_History history = self.TaskHistory[i];
                if (history.Action.OwnerId == a_ownerId && history.Action.SourceGUID == a_sourceGuid) {
                    a_history = history;
                    return true;
                }
            }
            return false;
        }

        [Restores(SMC, "TryGetLastInteractTime")]
        public static bool SM_TryGetLastInteractTime(ref SM_Component self, int a_ownerId, out int a_time) {
            a_time = 0;
            if (self.TaskHistory == null) return false;
            for (int i = self.TaskHistory.Count - 1; i >= 0; i--) {
                SM_History history = self.TaskHistory[i];
                if (history.Action.OwnerId == a_ownerId) a_time = Math.Max(a_time, history.CompletionTimeInMinutes);
            }
            return a_time > 0;
        }

        [Restores(SMC + "/HistoryInfo", ".ctor")]
        public static void SM_History_Ctor(ref SM_History self, LogicComponent a_logic, SM_State a_state, int a_currentTimeInMinutes) {
            self.Action = SerializedAction.Create(a_logic, null);
            self.State = a_state;
            self.CompletionTimeInMinutes = a_currentTimeInMinutes;
        }

        [Restores(SMC + "/HistoryInfo", "Serialize")]
        public static void SM_History_Serialize(ref SM_History self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Called by LogicSystem when the actor's logic ends. The caller commits the component.
        [Restores(SMC, "OnTaskComplete")]
        public static void SM_OnTaskComplete(ref SM_Component self, LogicComponent a_logic, SM_State a_state, int a_currentTimeInMinutes) {
            if (self.TaskHistory == null) self.TaskHistory = new List<SM_History>();
            SM_History history = default; // HistoryInfo..ctor, inlined natively
            history.Action = SerializedAction.Create(a_logic, null);
            history.State = a_state;
            history.CompletionTimeInMinutes = a_currentTimeInMinutes;
            self.TaskHistory.Add(history);
            self.CleanHistory(a_currentTimeInMinutes);
            self.OnCompleteOperations(a_logic, a_state);
        }

        // History entries older than 60 minutes are dropped.
        [Restores(SMC, "CleanHistory")]
        public static void SM_CleanHistory(ref SM_Component self, int a_currentTimeInMinutes) {
            for (int i = self.TaskHistory.Count - 1; i >= 0; i--) {
                if (self.TaskHistory[i].CompletionTimeInMinutes < a_currentTimeInMinutes - 60) self.TaskHistory.RemoveAt(i);
            }
        }

        // Only for the logic the schedule started (OnCompleteId) and only on success: the action's stats are applied
        // and the goals / slots the action was started for are tallied on the actor's ActorSchedule.Component.
        [Restores(SMC, "OnCompleteOperations")]
        public static void SM_OnCompleteOperations(ref SM_Component self, LogicComponent a_logicC, SM_State a_state) {
            if (a_logicC.ActorId != self.OnCompleteId || a_state != SM_State.Success) return;
            StatValueCollection.Apply(self.ActorId, self.OnCompleteStats, true);
            AS_Component scheduleC = AS_Component.Components.Get(self.ActorId);
            scheduleC.IncreaseTally(self.ActiveGoalMatch);
            AS_Component.Components.Commit(scheduleC, true);
        }

        [Restores(SMC, "IsOnCooldown")]
        public static bool SM_IsOnCooldown_Link(ref SM_Component self, ActionLink a_link, CalendarTime a_time) {
            if (!a_link.GetAction(out ActionsModule.ActionDefinition action)) return false;
            if (!self.TryGetHistory(a_link.OwnerId, a_link.ActionGUID, out SM_History history)) return false;
            return SM_Component.IsOnCooldown(self.ActorId, a_time, ref history, action, true, true);
        }

        // Variant with explicit cooldown lengths: the action's own cooldown only decides whether there is one at all
        // (-1 and 0 mean none), the override is the length that is compared.
        [Restores(SMC, "IsOnCooldown")]
        public static bool SM_IsOnCooldown_Override(ref SM_Component self, int a_ownerId, ActionsModule.ActionDefinition a_action, CalendarTime a_time,
            int a_successOverride, int a_failureOverride, bool a_checkSuccess, bool a_checkFailure) {
            if (!self.TryGetHistory(a_ownerId, a_action.GUID, out SM_History history)) return false;
            if (!SM_GetCooldownAmount(a_ownerId, ref history, a_action, a_checkSuccess, a_checkFailure, out int cooldown) || cooldown == 0) return false;
            int length = history.State == SM_State.Success ? a_successOverride : a_failureOverride;
            return a_time.GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data) < history.CompletionTimeInMinutes + length;
        }

        [Restores(SMC, "IsOnCooldown")]
        public static bool SM_IsOnCooldown_Action(ref SM_Component self, int a_ownerId, ActionsModule.ActionDefinition a_action, CalendarTime a_time,
            bool a_checkSuccess, bool a_checkFailure) {
            if (!self.TryGetHistory(a_ownerId, a_action.GUID, out SM_History history)) return false;
            return SM_Component.IsOnCooldown(self.ActorId, a_time, ref history, a_action, a_checkSuccess, a_checkFailure);
        }

        [Restores(SMC, "IsOnCooldown")]
        public static bool SM_IsOnCooldown_History(int a_actorId, CalendarTime a_time, ref SM_History a_history, ActionsModule.ActionDefinition a_action,
            bool a_checkSuccess, bool a_checkFailure) {
            if (!SM_GetCooldownAmount(a_actorId, ref a_history, a_action, a_checkSuccess, a_checkFailure, out int cooldown)) return false;
            return a_time.GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data) < a_history.CompletionTimeInMinutes + cooldown;
        }

        // Cooldown in minutes after the recorded outcome: a trait can override it, otherwise the action's
        // CooldownOnSuccess (default none) or CooldownOnFailure (default 5). False when there is none (-1).
        [Restores(SMC, "GetCooldownAmount")]
        public static bool SM_GetCooldownAmount(int a_actorId, ref SM_History a_history, ActionsModule.ActionDefinition a_action, bool a_checkSuccess,
            bool a_checkFailure, out int cooldownAmount) {
            cooldownAmount = -1;
            // approx: native passes cooldownAmount itself as the out argument (native TryGetCooldown starts by writing -1
            // to it). Trait_Cooldowns.TryGetCooldown is a placeholder that zeroes its out argument and returns false,
            // which would turn "no cooldown" (-1) into 0 for the Unknown / Cancelled states: a local keeps the -1.
            if (Trait_Cooldowns.TryGetCooldown(a_actorId, ref a_history, a_history.State, out int traitCooldown)) {
                cooldownAmount = traitCooldown;
            }
            else {
                switch (a_history.State) {
                    case SM_State.Unknown:
                    case SM_State.Cancelled:
                        break;
                    case SM_State.Success:
                        if (!a_checkSuccess) return false;
                        cooldownAmount = DataSourceValue<int>.GetOrElse(a_action.CooldownOnSuccess, -1);
                        break;
                    case SM_State.Fail:
                        if (!a_checkFailure) return false;
                        cooldownAmount = DataSourceValue<int>.GetOrElse(a_action.CooldownOnFailure, 5);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            return cooldownAmount != -1;
        }

        // The newest history entry of that owner at or after a_time decides; older entries end the search.
        [Restores(SMC, "HasRecentlyExecuted")]
        public static bool SM_HasRecentlyExecuted(ref SM_Component self, int a_owner, int a_time) {
            if (self.TaskHistory == null) return false;
            for (int i = self.TaskHistory.Count - 1; i >= 0; i--) {
                SM_History history = self.TaskHistory[i];
                if (history.CompletionTimeInMinutes < a_time) return false;
                if (history.Action.OwnerId == a_owner) return history.State == SM_State.Success;
            }
            return false;
        }

        // Same search limited to the last 5 minutes, true when that entry failed.
        [Restores(SMC, "HasRecentlyFailed")]
        public static bool SM_HasRecentlyFailed(ref SM_Component self, int a_ownerId, CalendarTime a_time) {
            if (self.TaskHistory == null) return false;
            int now = a_time.GetTotalTimeInMinutes(SingletonManager<CalendarManager>.Instance.m_data);
            for (int i = self.TaskHistory.Count - 1; i >= 0; i--) {
                SM_History history = self.TaskHistory[i];
                if (now > history.CompletionTimeInMinutes + 5) return false;
                if (history.Action.OwnerId == a_ownerId) return history.State == SM_State.Fail;
            }
            return false;
        }

        // ================================================================ leaves outside the seven areas

        [Restores("Core.Calendar.CalendarTime", "GetTotalTimeInMinutes")]
        public static int CalendarTime_GetTotalTimeInMinutes(ref CalendarTime self, CalendarData a_data) =>
            (int)Math.Floor(self.TotalTimeInSeconds / (double)a_data.SecondsPerMinute);

        [Restores("Core.Tools.Extensions.DictionaryExtensions", "AddTally")]
        public static void DictionaryExtensions_AddTally<TKey>(Dictionary<TKey, int> a_dictionary, TKey a_key, int a_quantity) {
            a_dictionary.TryAdd(a_key, 0);
            a_dictionary[a_key] = a_dictionary[a_key] + a_quantity;
        }

        // The value behind a data-source reference, or a_else when the reference is empty or cannot be resolved.
        [Restores("Core.Common.Data.DataSourceValue`1", "GetOrElse")]
        public static TType DataSourceValue_GetOrElse<TType>(DataSource<DataSourceValue<TType>.Data>.Ref a_ref, TType a_else) {
            if (a_ref.CollectionId.IsValid() && a_ref.ItemId.IsValid() && a_ref.TryResolve(out DataSourceValue<TType>.Data data, true)) return data.Value;
            return a_else;
        }
    }
}
