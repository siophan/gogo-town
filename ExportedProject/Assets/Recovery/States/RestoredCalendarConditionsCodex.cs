using System;
using System.Collections.Generic;
using System.Text;
using Core.Calendar;
using Core.Common;
using Core.Conditions;
using Date = Core.Conditions.Calendar.Condition_SpecificDate;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States {
    // Evidence: IsilDump/DWC.Core/Core/Conditions/{ConditionElement,ConditionGroup,
    // ConditionElement_NestedType_StateData,CalendarConditionElement}.txt and
    // Calendar/Condition_SpecificDate*.txt. Only the calendar entry overload is restored.
    public static class RestoredCalendarConditionsCodex {
        const string Element = "Core.Conditions.ConditionElement";
        const string Group = "Core.Conditions.ConditionGroup";
        const string Calendar = "Core.Conditions.CalendarConditionElement";
        const string Specific = "Core.Conditions.Calendar.Condition_SpecificDate";

        [Restores(Element + "/StateData", "Set")]
        public static void State_SetCalendar(State self, CalendarTime time, CalendarData data) {
            self.Agent = 0;
            self.Owner = 0;
            self.Time = time;
            self.Data = data;
        }
        [Restores(Element, "Evaluate")]
        public static bool Element_EvaluateCalendar(ConditionElement self, CalendarTime time, CalendarData data) {
            // Native GenericPool.Get(out state) returns a PooledObject disposed on both paths.
            // Set resets pooled Agent/Owner fields before the calendar-only evaluation.
            using (UnityEngine.Pool.GenericPool<State>.Get(out var state)) {
                State_SetCalendar(state, time, data);
                return Element_EvaluateState(self, state);
            }
        }
        [Restores(Element, "Evaluate")]
        public static bool Element_EvaluateState(ConditionElement self, State state) {
            bool result = self.EvaluateInternal(state);
            return self.Invert ? !result : result;
        }
        [Restores(Calendar, "EvaluateInternal")]
        public static bool Calendar_EvaluateState(CalendarConditionElement self, State state) =>
            state.Time.HasValue && self.EvaluateInternal(state.Time.Value, state.Data);
        [Restores(Calendar, "GetSuffix")]
        public static string Calendar_GetSuffix(int value) {
            switch (value) {
                case 0: return "";
                case 1: return "st";
                case 2: return "nd";
                case 3: return "rd";
                default: return "th";
            }
        }

        [Restores(Group, ".ctor")]
        public static void Group_Ctor(ConditionGroup self) => ConditionGroup.__f_m_elements(self) = new List<ConditionElement>();
        [Restores(Group, "get_Elements")]
        public static List<ConditionElement> Group_Elements(ConditionGroup self) => ConditionGroup.__f_m_elements(self);
        [Restores(Group, "get_ElementType")]
        public static Type Group_ElementType(ConditionGroup self) => typeof(ConditionElement);
        [Restores(Group, "EvaluateInternal")]
        public static bool Group_EvaluateInternal(ConditionGroup self, State state) => Group_EvaluateElements(state, ConditionGroup.__f_m_elements(self));
        [Restores(Group, "FindEndOfGroup")]
        public static int Group_FindEndOfGroup<T>(int index, List<T> elements) where T : ConditionElement {
            for (int i = index + 1; i < elements.Count; ++i)
                if (elements[i].Operation == ConditionElement.EOperation.Or) return i - 1;
            return elements.Count - 1;
        }
        [Restores(Group, "EvaluateElements")]
        public static bool Group_EvaluateElements<T>(State state, List<T> elements) where T : ConditionElement {
            // Native ProfilerMarker.Auto instrumentation is omitted; boolean evaluation is unchanged.
            if (elements == null || elements.Count == 0) return true;
            int index = 0;
            while (index < elements.Count) {
                int end = Group_FindEndOfGroup(index, elements);
                bool result = true;
                // Native AND groups deliberately evaluate EVERY member (AND r14b,al).
                // Only the OR between groups short-circuits after a successful group.
                for (int i = index; i <= end; ++i) result &= Element_EvaluateState(elements[i], state);
                if (result) return true;
                index = end + 1;
            }
            return false;
        }

        static bool Compare(Date.ECondition condition, int index, int value) {
            int target = value - 1; // Serialized editor value is one-based; calendar indices are zero-based.
            switch (condition) {
                case Date.ECondition.Is: return index == target;
                case Date.ECondition.IsBefore: return index < target;
                case Date.ECondition.IsAfter: return index > target;
                default: throw new ArgumentOutOfRangeException("a_condition", condition, null);
            }
        }
        [Restores(Specific + "/Day", "Evaluate")]
        public static bool Day_Evaluate(ref Date.Day self, Date.ECondition condition, CalendarTime time, CalendarData data) {
            int index;
            switch (self.Scope) {
                case Date.Day.EScope.OfWeek: index = time.GetDayOfTheWeek(data); break;
                case Date.Day.EScope.OfMonth: index = time.GetDayOfTheMonth(data); break;
                case Date.Day.EScope.OfYear: index = time.GetDayOfTheYear(data); break;
                case Date.Day.EScope.OfSeason: index = time.GetDayOfTheSeason(data); break;
                default: throw new ArgumentOutOfRangeException();
            }
            return Compare(condition, index, self.Value);
        }
        [Restores(Specific + "/Week", "Evaluate")]
        public static bool Week_Evaluate(ref Date.Week self, Date.ECondition condition, CalendarTime time, CalendarData data) {
            int index;
            switch (self.Scope) {
                case Date.Week.EScope.OfMonth: index = time.GetWeekOfTheMonth(data); break;
                case Date.Week.EScope.OfSeason: index = time.GetWeekOfTheSeason(data); break;
                case Date.Week.EScope.OfYear: index = time.GetWeekOfTheYear(data); break;
                default: throw new ArgumentOutOfRangeException();
            }
            return Compare(condition, index, self.Value);
        }
        [Restores(Specific + "/Month", "Evaluate")]
        public static bool Month_Evaluate(ref Date.Month self, Date.ECondition condition, CalendarTime time, CalendarData data) {
            int index;
            switch (self.Scope) {
                case Date.Month.EScope.OfSeason: index = time.GetMonthOfTheSeason(data); break;
                case Date.Month.EScope.OfYear: index = time.CalendarMonth; break;
                default: throw new ArgumentOutOfRangeException();
            }
            return Compare(condition, index, self.Value);
        }
        [Restores(Specific + "/Season", "Evaluate")]
        public static bool Season_Evaluate(ref Date.Season self, Date.ECondition condition, CalendarTime time, CalendarData data) =>
            Compare(condition, time.CalendarSeasonIndex, self.Value); // Native does not inspect Season.Scope.
        [Restores(Specific + "/Year", "Evaluate")]
        public static bool Year_Evaluate(ref Date.Year self, Date.ECondition condition, CalendarTime time, CalendarData data) =>
            Compare(condition, time.CalendarYear, self.Value);

        [Restores(Specific, "EvaluateInternal")]
        public static bool Specific_Evaluate(Date self, CalendarTime time, CalendarData data) {
            Date.ECondition condition = Date.__f_m_condition(self);
            ref var year = ref Date.__f_m_year(self);
            if (year.Override && !Year_Evaluate(ref OverrideValue<Date.Year>.__f_m_value(ref year), condition, time, data)) return false;
            ref var season = ref Date.__f_m_season(self);
            if (season.Override && !Season_Evaluate(ref OverrideValue<Date.Season>.__f_m_value(ref season), condition, time, data)) return false;
            ref var month = ref Date.__f_m_month(self);
            if (month.Override && !Month_Evaluate(ref OverrideValue<Date.Month>.__f_m_value(ref month), condition, time, data)) return false;
            ref var week = ref Date.__f_m_week(self);
            if (week.Override && !Week_Evaluate(ref OverrideValue<Date.Week>.__f_m_value(ref week), condition, time, data)) return false;
            ref var day = ref Date.__f_m_day(self);
            return !day.Override || Day_Evaluate(ref OverrideValue<Date.Day>.__f_m_value(ref day), condition, time, data);
        }
        [Restores(Specific, "get_GUI_Description")]
        public static string Specific_Description(Date self) => Specific_GetTitle(self);
        [Restores(Specific, "GetTitle")]
        public static string Specific_GetTitle(Date self) {
            var text = new StringBuilder();
            ref var day = ref Date.__f_m_day(self);
            if (day.Override) { var value = OverrideValue<Date.Day>.__f_m_value(ref day); Specific_Append(self, ref text, "Day", value.Value, value.Scope); }
            ref var week = ref Date.__f_m_week(self);
            if (week.Override) { var value = OverrideValue<Date.Week>.__f_m_value(ref week); Specific_Append(self, ref text, "Week", value.Value, value.Scope); }
            ref var month = ref Date.__f_m_month(self);
            if (month.Override) { var value = OverrideValue<Date.Month>.__f_m_value(ref month); Specific_Append(self, ref text, "Month", value.Value, value.Scope); }
            ref var season = ref Date.__f_m_season(self);
            if (season.Override) { var value = OverrideValue<Date.Season>.__f_m_value(ref season); Specific_Append(self, ref text, "Season", value.Value, value.Scope); }
            ref var year = ref Date.__f_m_year(self);
            if (year.Override) Specific_Append(self, ref text, "Year", OverrideValue<Date.Year>.__f_m_value(ref year).Value, null);
            return string.Format("{0} {1}", Date.__f_m_condition(self), text);
        }
        [Restores(Specific, "Append")]
        public static void Specific_Append(Date self, ref StringBuilder text, string type, int value, Enum scope) {
            if (value == 0) return;
            if (text.Length > 0) text.Append(", in the ");
            text.Append(value).Append(Calendar_GetSuffix(value)).Append(" " + type + " ");
            if (scope != null) text.Append(Specific_GetNicerName(self, scope.ToString()));
        }
        [Restores(Specific, "GetNicerName")]
        public static string Specific_GetNicerName(Date self, string name) {
            switch (name) {
                case "OfDay": return "of the day";
                case "OfWeek": return "of the week";
                case "OfMonth": return "of the month";
                case "OfSeason": return "of the season";
                case "OfYear": return "of the year";
                default: return string.Empty;
            }
        }
    }
}
