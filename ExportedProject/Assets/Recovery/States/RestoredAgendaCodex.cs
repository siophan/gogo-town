using System;
using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Story;
using Core.Utils;
using Core.Sim.Systems.Agenda;
using AQ = Core.Calendar.Agenda.AgendaQueueSO.AgendaQueue;
using QD = Core.Calendar.Agenda.AgendaQueueSO.AgendaQueueData;
using Active = Core.Calendar.Agenda.AgendaQueueSO.ActiveAgendaQueues;
using ER = Core.Calendar.Agenda.AgendaSO.EventRule;
using CR = Core.Calendar.Agenda.AgendaSO.CategoryRule;

namespace GGT.Recovery.States {
    // Native bodies: Recovery/native-analysis/IsilDump/DWC.Core/Core/Calendar/Agenda/*.txt.
    // No event execution, actor spawning, weather, production, schedules or logic is restored here.
    // Save serialization, chance/history-weighted event selection and condition evaluation remain separate.
    public static class RestoredAgendaCodex {
        const string Item = "Core.Calendar.Agenda.AgendaItem";
        const string Source = "Core.Calendar.Agenda.AgendaQueueSO";
        const string Queue = Source + "/AgendaQueue";
        const string Data = Source + "/AgendaQueueData";
        const string ActiveQueues = Source + "/ActiveAgendaQueues";
        const string Trigger = Source + "/TriggerEvent";
        const string Empty = Source + "/Empty";
        const string Rule = "Core.Calendar.Agenda.AgendaSO/EventRule";
        const string Category = "Core.Calendar.Agenda.AgendaSO/CategoryRule";

        [Restores(Queue, "get_ID")]
        public static UID Queue_GetID(AQ self) => AQ.__f_m_id(self);
        [Restores(Queue, "set_ID")]
        public static void Queue_SetID(AQ self, UID value) => AQ.__f_m_id(self) = value;
        [Restores(Queue, "get_DebugName")]
        public static string Queue_DebugName(AQ self) => AQ.__f_m_description(self);
        [Restores(Queue, "Contains")]
        public static bool Queue_Contains(AQ self, AgendaEventSO value) {
            foreach (var day in self.DailySequence)
                if (day != null && day.Contains(value)) return true;
            return false;
        }
        [Restores(Trigger, "GetEvent")]
        public static AgendaEventSO Trigger_GetEvent(AgendaQueueSO.TriggerEvent self, AgendaQueueSO source) => self.Event;
        [Restores(Trigger, "Contains")]
        public static bool Trigger_Contains(AgendaQueueSO.TriggerEvent self, AgendaEventSO value) => self.Event == value;
        // These two defaults are the actual native Empty implementations (XOR EAX,EAX / RET),
        // and make an intentional empty day distinct from a queue which could not be scheduled.
        [Restores(Empty, "GetEvent")]
        public static AgendaEventSO Empty_GetEvent(AgendaQueueSO.Empty self, AgendaQueueSO source) => null;
        [Restores(Empty, "Contains")]
        public static bool Empty_Contains(AgendaQueueSO.Empty self, AgendaEventSO value) => false;

        [Restores(Source, "Contains")]
        public static bool Source_Contains(AgendaQueueSO self, AgendaEventSO value) {
            foreach (var queue in self.m_values)
                if (Queue_Contains(queue, value)) return true;
            return false;
        }
        [Restores(Source, "ContainsValue")]
        public static bool Source_ContainsValue(AgendaQueueSO self, UID uid) {
            foreach (var queue in self.m_values)
                if (AQ.__f_m_id(queue) == uid) return true;
            return false;
        }
        [Restores(Source, "CanSchedule")]
        public static bool Source_CanSchedule(AgendaQueueSO self) {
            // Native skips flag checks when no live StoryManager exists.
            if (StoryManager.Instance) {
                foreach (var flag in self.RequiredGameFlags)
                    if (!StoryManager.Instance.IsFlagActive(flag)) return false;
            }
            return true;
        }
        [Restores(Source, "TryGetEventForDay")]
        public static bool Source_TryGetEventForDay(AgendaQueueSO self, Active active, int day, out AgendaEventSO value) {
            value = null;
            return Source_CanSchedule(self) && Data_GetEventForDay(Active_GetOrCreateData(active, self, day), active, day, out value);
        }
        [Restores(Source, "RollQueue")]
        public static AQ Source_RollQueue(AgendaQueueSO self, Active active) {
            // Native rents a scratch List<AQ>; a local list keeps identical choice/history semantics
            // without relying on the unrecovered generic collection pool.
            var candidates = new List<AQ>();
            foreach (var queue in self.m_values)
                if (!active.History.Contains(AQ.__f_m_id(queue))) candidates.Add(queue);
            if (candidates.Count == 0) {
                foreach (var queue in self.m_values) {
                    // List.Remove removes one occurrence, matching the native IndexOf/RemoveAt pair.
                    active.History.Remove(AQ.__f_m_id(queue));
                    candidates.Add(queue);
                }
            }
            if (candidates.Count > 1) candidates.Remove(Active_FindLast(active, self));
            if (candidates.Count == 0) return null;
            AQ result = candidates[Rando.transitory.Next(0, candidates.Count)];
            active.History.Add(AQ.__f_m_id(result));
            return result;
        }

        [Restores(Data, "get_AgendaQueue")]
        public static AQ Data_AgendaQueue(QD self) => QD.__f_m_activeQueue(self);
        [Restores(Data, "get_PreviousScheduledDay")]
        public static int Data_PreviousScheduledDay(QD self) => QD.__f_m_previousScheduledDay(self);
        [Restores(Data, "get_FinalQueueDay")]
        public static int Data_FinalQueueDay(QD self) => QD.__f_m_activeQueue(self) == null ? -1 : QD.__f_m_startingDay(self) - 1 + QD.__f_m_activeQueue(self).DailySequence.Length;
        [Restores(Data, "get_DayIndex")]
        public static int Data_DayIndex(QD self) => QD.__f_m_activeQueue(self) == null ? -1 : QD.__f_m_previousScheduledDay(self) - QD.__f_m_startingDay(self);
        [Restores(Data, "get_DebugString")]
        public static string Data_DebugString(QD self) => string.Format("[{0}/{1} Day {2} ({3} -> {4})]", self.Source.name,
            QD.__f_m_activeQueue(self) == null ? "No Queue" : AQ.__f_m_description(QD.__f_m_activeQueue(self)),
            Data_DayIndex(self), QD.__f_m_startingDay(self), Data_FinalQueueDay(self));
        [Restores(Data, "Init")]
        public static void Data_Init(QD self, AgendaQueueSO source, int day) {
            self.Source = source;
            QD.__f_m_startingDay(self) = day;
        }
        [Restores(Data, "CanClean")]
        public static bool Data_CanClean(QD self, int day) {
            if (!self.Source || QD.__f_m_activeQueue(self) == null) return true;
            int start = QD.__f_m_startingDay(self);
            int count = QD.__f_m_activeQueue(self).DailySequence.Length;
            return start + count == 0 || start - 1 + count < day;
        }
        [Restores(Data, "ResolveQueue")]
        public static void Data_ResolveQueue(QD self) {
            if (!self.Source || !QD.__f_m_agendaQueueId(self).IsValid()) return;
            // UIDCollectionBase<T>.TryGetValue is still a stub. Inline its native indexed
            // GetItemAt/UID comparison search here; do not add a competing generic binding.
            AQ result = null;
            for (int i = 0; i < self.Source.NumItems; ++i) {
                AQ queue = (AQ)self.Source.GetItemAt(i);
                if (AQ.__f_m_id(queue) == QD.__f_m_agendaQueueId(self)) { result = queue; break; }
            }
            QD.__f_m_activeQueue(self) = result;
        }
        [Restores(Data, "GetEventForDay")]
        public static bool Data_GetEventForDay(QD self, Active active, int day, out AgendaEventSO value) {
            value = null;
            if (QD.__f_m_previousScheduledDay(self) > day) return false;
            if (QD.__f_m_activeQueue(self) == null) QD.__f_m_activeQueue(self) = Source_RollQueue(self.Source, active);
            QD.__f_m_previousScheduledDay(self) = day;
            int index = day - QD.__f_m_startingDay(self);
            if (index < 0 || index >= QD.__f_m_activeQueue(self).DailySequence.Length)
                throw new Exception(string.Format("Day Index {0} is out of bounds ({1}) {2}", index, index, self.Source.name));
            var entry = QD.__f_m_activeQueue(self).DailySequence[index];
            if (entry != null) value = entry.GetEvent(self.Source);
            // A null entry / Empty day is a successfully handled day, with a null event.
            return true;
        }
        [Restores(Data, "IsValidForDay")]
        public static bool Data_IsValidForDay(QD self, int day) => QD.__f_m_activeQueue(self) != null && day >= QD.__f_m_startingDay(self) && day <= Data_FinalQueueDay(self);

        [Restores(ActiveQueues, ".ctor")]
        public static void Active_Ctor(Active self) {
            self.ActiveQueues = new List<QD>();
            self.History = new List<UID>();
        }
        [Restores(ActiveQueues, "HasQueueData")]
        public static bool Active_HasQueueData(Active self, AgendaQueueSO source) {
            foreach (var data in self.ActiveQueues)
                if (data.Source == source) return true;
            return false;
        }
        [Restores(ActiveQueues, "GetOrCreateData")]
        public static QD Active_GetOrCreateData(Active self, AgendaQueueSO source, int day) {
            foreach (var data in self.ActiveQueues)
                if (data.Source == source && Data_IsValidForDay(data, day)) return data;
            var result = new QD();
            Data_Init(result, source, day);
            self.ActiveQueues.Add(result);
            return result;
        }
        [Restores(ActiveQueues, "FindLast")]
        public static AQ Active_FindLast(Active self, AgendaQueueSO source) {
            AQ result = null;
            int latest = -1;
            for (int i = self.ActiveQueues.Count - 1; i >= 0; --i) {
                QD data = self.ActiveQueues[i];
                if (data.Source == source && QD.__f_m_previousScheduledDay(data) > latest) {
                    result = QD.__f_m_activeQueue(data);
                    latest = QD.__f_m_previousScheduledDay(data);
                }
            }
            return result;
        }
        [Restores(ActiveQueues, "Clean")]
        public static void Active_Clean(Active self, int day) {
            // Native keeps the final expired queue for a source until a nonexpired successor
            // exists, so FindLast can avoid immediately repeating it on the next roll.
            var liveSources = new HashSet<AgendaQueueSO>();
            for (int i = self.ActiveQueues.Count - 1; i >= 0; --i)
                if (!Data_CanClean(self.ActiveQueues[i], day)) liveSources.Add(self.ActiveQueues[i].Source);
            for (int i = self.ActiveQueues.Count - 1; i >= 0; --i) {
                var data = self.ActiveQueues[i];
                if (liveSources.Contains(data.Source) && Data_CanClean(data, day)) self.ActiveQueues.RemoveAt(i);
            }
        }
        [Restores(ActiveQueues, "Clear")]
        public static void Active_Clear(Active self, AgendaQueueSO source) {
            for (int i = self.ActiveQueues.Count - 1; i >= 0; --i) {
                var data = self.ActiveQueues[i];
                if (data.Source != source) continue;
                Active_ClearHistory(self, data);
                self.ActiveQueues.RemoveAt(i);
            }
        }
        [Restores(ActiveQueues, "ClearHistory")]
        public static void Active_ClearHistory(Active self, QD data) {
            for (int i = self.History.Count - 1; i >= 0; --i)
                if (Source_ContainsValue(data.Source, self.History[i])) self.History.RemoveAt(i);
        }

        [Restores(Rule, "get_ID")]
        public static UID Rule_GetID(ref ER self) => ER.__f_m_id(ref self);
        [Restores(Rule, "set_ID")]
        public static void Rule_SetID(ref ER self, UID value) => ER.__f_m_id(ref self) = value;
        [Restores(Category, "get_ID")]
        public static UID Category_GetID(ref CR self) => CR.__f_m_id(ref self);
        [Restores(Category, "set_ID")]
        public static void Category_SetID(ref CR self, UID value) => CR.__f_m_id(ref self) = value;
        [Restores("Core.Calendar.Agenda.AgendaSO", "GetEventRuleWithID")]
        public static ER? Agenda_GetEventRuleWithID(AgendaSO self, UID uid) {
            foreach (var rule in self.EventRules) {
                ER value = rule;
                if (ER.__f_m_id(ref value) == uid) return value;
            }
            return null;
        }

        [Restores(Item, "get_Event")]
        public static AgendaEventSO Item_Event(ref AgendaItem self) {
            AgendaEventSO value = AgendaItem.__f_m_event(ref self);
            if (value) return value;
            if (AgendaSystem_Host.TryGetEvent(self.EventRuleID, out value)) return value;
            throw new Exception("Agenda Item Has No Event...Oh Dear");
        }
        [Restores(Item, "get_EndTime")]
        public static CalendarTime Item_EndTime(ref AgendaItem self) {
            var value = Item_Event(ref self);
            var data = CalendarManager.Instance.m_data;
            var result = CalendarTime.FromCalendarTime(data, self.StartTime);
            if (value.Duration > 0) result.AddMinutes(data, value.Duration);
            else result.SetToEndOfDay(data);
            return result;
        }
        [Restores(Item, ".ctor")]
        public static void Item_CtorRule(ref AgendaItem self, ER rule, CalendarTime start) {
            self.EventRuleID = ER.__f_m_id(ref rule);
            AgendaItem.__f_m_event(ref self) = rule.Event;
            if (!rule.Event) throw new Exception("EVENT IS NULL");
            self.StartTime = start;
            self.ActiveLogicID = 0;
        }
        [Restores(Item, ".ctor")]
        public static void Item_CtorEvent(ref AgendaItem self, AgendaEventSO value, CalendarTime start) {
            self.EventRuleID = UID.Invalid;
            AgendaItem.__f_m_event(ref self) = value;
            if (!value) throw new Exception("EVENT IS NULL");
            self.StartTime = start;
            self.ActiveLogicID = 0;
        }
        [Restores(Item, "Equals")]
        public static bool Item_Equals(ref AgendaItem self, AgendaItem other) =>
            object.Equals(AgendaItem.__f_m_event(ref self), AgendaItem.__f_m_event(ref other)) && self.StartTime.Equals(other.StartTime) && self.EventRuleID.Equals(other.EventRuleID);
        [Restores(Item, "Equals")]
        public static bool Item_EqualsObject(ref AgendaItem self, object other) => other is AgendaItem value && Item_Equals(ref self, value);
        [Restores(Item, "GetHashCode")]
        public static int Item_GetHashCode(ref AgendaItem self) => HashCode.Combine(AgendaItem.__f_m_event(ref self), self.StartTime, self.EventRuleID);
    }
}
