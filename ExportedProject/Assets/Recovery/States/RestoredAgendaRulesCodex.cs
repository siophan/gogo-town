using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Story;
using CR = Core.Calendar.Agenda.AgendaSO.CategoryRule;
using ER = Core.Calendar.Agenda.AgendaSO.EventRule;

namespace GGT.Recovery.States {
    // Native evidence: Core/Calendar/Agenda/AgendaSO{,_NestedType_CategoryRule,
    // _NestedType_EventRule}.txt and AgendaEventSO.txt. Event execution and random selection excluded.
    public static class RestoredAgendaRulesCodex {
        const string Agenda = "Core.Calendar.Agenda.AgendaSO";
        [Restores(Agenda + "/CategoryRule", "IsValid")]
        public static bool Category_IsValid(ref CR self, CalendarTime time, CalendarData data) {
            if (StoryManager.Instance)
                foreach (var flag in CR.__f_m_gameFlags(ref self))
                    if (!StoryManager.Instance.IsFlagActive(flag)) return false;
            foreach (var condition in self.Conditions)
                if (!condition.Group.Evaluate(time, data)) return false;
            return true;
        }
        [Restores(Agenda + "/EventRule", "IsValid")]
        public static bool Event_IsValid(ref ER self, CalendarTime time, CalendarData data) {
            if (StoryManager.Instance)
                foreach (var flag in ER.__f_m_gameFlags(ref self))
                    if (!StoryManager.Instance.IsFlagActive(flag)) return false;
            if (!self.Event || !self.Event.CanSchedule()) return false;
            foreach (var condition in self.Conditions)
                if (!condition.Group.Evaluate(time, data)) return false;
            return true;
        }
        [Restores(Agenda + "/EventRule", "CalculateCost")]
        public static int Event_CalculateCost(ref ER self, CalendarTime time, CalendarData data) {
            int cost = 0;
            // Native TEST AL,AL / JNE skips addition when the condition is true.
            foreach (var metric in self.CostMetrics)
                if (!metric.Condition.Group.Evaluate(time, data)) cost = unchecked(cost + metric.Cost);
            return cost;
        }
        [Restores("Core.Calendar.Agenda.AgendaEventSO", "CanSchedule")]
        public static bool Event_CanSchedule(AgendaEventSO self) => true; // Native MOV AL,1 / RET.
        [Restores(Agenda, "GetValidCategoryRules")]
        public static void GetValidCategoryRules(AgendaSO self, CalendarTime time, CalendarData data, ref List<CR> categories) {
            foreach (var value in self.CategoryRules) {
                var rule = value;
                if (rule.IsValid(time, data)) categories.Add(rule);
            }
        }
        [Restores(Agenda, "IsValidCategory")]
        public static bool IsValidCategory(AgendaSO self, AgendaCategorySO category, CalendarTime time, CalendarData data) {
            bool found = false;
            foreach (var value in self.CategoryRules) {
                var rule = value;
                if (rule.Category != category) continue;
                found = true;
                if (rule.IsValid(time, data)) return true;
            }
            // Missing categories are unrestricted, but configured categories must pass at least one rule.
            return !found;
        }
        [Restores(Agenda, "GetValidEvents")]
        public static void GetValidEvents(AgendaSO self, CalendarTime time, CalendarData data, List<CR> categories, ref List<ER> events) =>
            GetValidEventsFromRules(self.EventRules, time, data, categories, ref events);
        [Restores(Agenda, "GetValidEvents")]
        public static void GetValidEventsFromRules(ER[] rules, CalendarTime time, CalendarData data, List<CR> categories, ref List<ER> events) {
            foreach (var value in rules) {
                var rule = value;
                // Native dereferences Event.Category before checking CanAutoSchedule.
                if (AgendaSO.IsCategoryValid(categories, rule.Event.Category) && rule.CanAutoSchedule && rule.IsValid(time, data))
                    events.Add(rule);
            }
        }
        [Restores(Agenda, "IsCategoryValid")]
        public static bool IsCategoryValid(List<CR> categories, AgendaCategorySO category) {
            foreach (var rule in categories) if (rule.Category == category) return true;
            return false;
        }
    }
}
