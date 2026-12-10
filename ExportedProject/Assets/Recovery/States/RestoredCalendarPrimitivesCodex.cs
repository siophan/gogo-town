using System;
using Core.Calendar;
using UnityEngine;

namespace GGT.Recovery.States {
    // Native evidence: Recovery/native-analysis/IsilDump/DWC.Core/Core/Calendar/{CalendarTime,
    // CalendarData,TimeCounter,TimeDefinition}.txt; field layout verified with typeinfo.sh.
    // Existing Refresh, GetTotalTimeInMinutes, GetNormalisedTimeOfDay and TimeWindow bodies
    // remain owned by their original recovery files. Serialization and base-only constructors
    // are deliberately outside this batch. Integer products retain native 32-bit overflow.
    public static class RestoredCalendarPrimitivesCodex {
        const string CT = "Core.Calendar.CalendarTime";
        const string CD = "Core.Calendar.CalendarData";
        const string TC = "Core.Calendar.TimeCounter";
        const string TD = "Core.Calendar.TimeDefinition";

        [Restores(CD, "get_DaysPerWeek")]
        public static int Data_DaysPerWeek(CalendarData self) => self.DaysOfTheWeek.Length;
        [Restores(CD, "get_SecondsToMinutes")]
        public static int Data_SecondsToMinutes(CalendarData self) => self.SecondsPerMinute;
        [Restores(CD, "get_SecondsToHours")]
        public static int Data_SecondsToHours(CalendarData self) => self.SecondsPerMinute * self.MinutesPerHour;
        [Restores(CD, "get_SecondsToDays")]
        public static int Data_SecondsToDays(CalendarData self) => self.SecondsPerMinute * self.MinutesPerHour * self.HoursPerDay;
        [Restores(CD, "get_SecondsToMonths")]
        public static int Data_SecondsToMonths(CalendarData self) => self.DaysOfTheWeek.Length * self.SecondsPerMinute * self.MinutesPerHour * self.HoursPerDay * self.WeeksPerMonth;
        [Restores(CD, "get_SecondsToYears")]
        public static int Data_SecondsToYears(CalendarData self) => self.DaysOfTheWeek.Length * self.SeasonsPerYear.Length * self.SecondsPerMinute * self.MinutesPerHour * self.HoursPerDay * self.WeeksPerMonth * self.MonthsPerSeason;
        [Restores(CD, "get_DaysPerYear")]
        public static int Data_DaysPerYear(CalendarData self) => self.DaysOfTheWeek.Length * self.WeeksPerMonth * self.SeasonsPerYear.Length * self.MonthsPerSeason;
        [Restores(CD, "get_DaysPerSeason")]
        public static int Data_DaysPerSeason(CalendarData self) => self.DaysOfTheWeek.Length * self.WeeksPerMonth * self.MonthsPerSeason;
        [Restores(CD, "get_DaysPerMonth")]
        public static int Data_DaysPerMonth(CalendarData self) => self.DaysOfTheWeek.Length * self.WeeksPerMonth;

        [Restores(CD, "SecondsToTime")]
        public static void Data_SecondsToTime(CalendarData self, float total, out int hours, out int minutes, out int seconds) =>
            Data_SecondsToTimeUnits(total, Data_SecondsToHours(self), self.SecondsPerMinute, out hours, out minutes, out seconds);
        [Restores(CD, "SecondsToTime")]
        public static void Data_SecondsToTimeDays(CalendarData self, float total, out int days, out int hours, out int minutes, out int seconds) =>
            Data_SecondsToTimeDayUnits(total, Data_SecondsToDays(self), Data_SecondsToHours(self), self.SecondsPerMinute, out days, out hours, out minutes, out seconds);
        [Restores(CD, "SecondsToTime")]
        public static void Data_SecondsToTimeUnits(float total, int secondsToHours, int secondsToMinutes, out int hours, out int minutes, out int seconds) {
            hours = Mathf.FloorToInt(total / secondsToHours);
            total -= hours * secondsToHours;
            minutes = Mathf.FloorToInt(total / secondsToMinutes);
            total -= minutes * secondsToMinutes;
            seconds = Mathf.FloorToInt(total);
        }
        [Restores(CD, "SecondsToTime")]
        public static void Data_SecondsToTimeDayUnits(float total, int secondsToDays, int secondsToHours, int secondsToMinutes, out int days, out int hours, out int minutes, out int seconds) {
            days = Mathf.FloorToInt(total / secondsToDays);
            total -= days * secondsToDays;
            Data_SecondsToTimeUnits(total, secondsToHours, secondsToMinutes, out hours, out minutes, out seconds);
        }
        [Restores(CD, "TimeToSeconds")]
        public static int Data_TimeToSeconds(CalendarData self, int hours, int minutes, int seconds) =>
            (hours * self.MinutesPerHour + minutes) * self.SecondsPerMinute + seconds;
        [Restores(CD, "TimeToSeconds")]
        public static int Data_TimeToSecondsDays(CalendarData self, int days, int hours, int minutes, int seconds) =>
            ((days * self.HoursPerDay + hours) * self.MinutesPerHour + minutes) * self.SecondsPerMinute + seconds;
        [Restores(CD, "TimeInMinutes")]
        public static int Data_TimeInMinutes(CalendarData self, CalendarTime time) => Data_TimeInMinutesSeconds(self, time.TotalTimeInSeconds);
        [Restores(CD, "TimeInMinutes")]
        public static int Data_TimeInMinutesSeconds(CalendarData self, double total) => (int)Math.Floor(total / self.SecondsPerMinute);
        // Typed binder preserves the existing ScriptableObject base constructor.
        [Restores(CD, ".ctor")]
        public static void Data_Ctor(CalendarData self) {
            self.MonthsPerSeason = 3;
            self.WeeksPerMonth = 4;
            self.HoursPerDay = 24;
            self.MinutesPerHour = self.SecondsPerMinute = 60;
            self.GameTimePerSeconds = 60f;
        }

        [Restores(TD, ".ctor")]
        public static void Definition_Ctor(ref TimeDefinition self, int hour, int minute, int second) {
            self.Hour = hour;
            self.Minute = minute;
            self.Second = second;
            self.SpecificCalendarTime = false;
            self.CalendarYear = self.CalendarSeason = self.CalendarMonth = self.CalendarDay = -1;
        }
        [Restores(TD, "ToString")]
        public static string Definition_ToString(ref TimeDefinition self) => string.Format("{0:00}:{1:00}:{2:00}", self.Hour, self.Minute, self.Second);
        [Restores(TD, "ToMinutes")]
        public static int Definition_ToMinutes(ref TimeDefinition self, CalendarData data) => Mathf.FloorToInt((float)Definition_ToSeconds(ref self, data) / data.SecondsPerMinute);
        [Restores(TD, "ToSeconds")]
        public static int Definition_ToSeconds(ref TimeDefinition self, CalendarData data) => (self.Hour * data.MinutesPerHour + self.Minute) * data.SecondsPerMinute + self.Second;

        // Native stores only 8 bytes at +0 and 4 at +8: derived fields and LastDeltaMinutes survive.
        [Restores(CT, "SetDefaultValues")]
        public static void Time_SetDefaultValues(ref CalendarTime self) {
            self.TotalTimeInSeconds = 0;
            self.LastDeltaSeconds = 0;
        }
        [Restores(CT, "get_TODString")]
        public static string Time_TODString(ref CalendarTime self) => string.Format("{0:00}:{1:00}:{2:00}", self.Hour, self.Minute, self.Second);
        [Restores(CT, "get_ShortTODString")]
        public static string Time_ShortTODString(ref CalendarTime self) => string.Format("{0:00}:{1:00}", self.Hour, self.Minute);
        [Restores(CT, "DebugPrint")]
        public static string Time_DebugPrint(ref CalendarTime self) => string.Format("Day: {0} - {1}", self.DayCount, Time_TODString(ref self));
        [Restores(CT, "DebugPrintDate")]
        public static string Time_DebugPrintDate(ref CalendarTime self) => string.Format("{0:00}/{1:00}/{2:00}", self.CalendarDay + 1, self.CalendarMonth + 1, self.CalendarYear + 1);
        [Restores(CT, "op_LessThan")]
        public static bool Time_LessThan(CalendarTime a, CalendarTime b) => a.TotalTimeInSeconds < b.TotalTimeInSeconds;
        [Restores(CT, "op_LessThanOrEqual")]
        public static bool Time_LessThanOrEqual(CalendarTime a, CalendarTime b) => a.TotalTimeInSeconds <= b.TotalTimeInSeconds;
        [Restores(CT, "op_GreaterThan")]
        public static bool Time_GreaterThan(CalendarTime a, CalendarTime b) => a.TotalTimeInSeconds > b.TotalTimeInSeconds;
        [Restores(CT, "op_GreaterThanOrEqual")]
        public static bool Time_GreaterThanOrEqual(CalendarTime a, CalendarTime b) => a.TotalTimeInSeconds >= b.TotalTimeInSeconds;
        [Restores(CT, "MinutesToCalendarTime")]
        public static CalendarTime Time_FromMinutes(CalendarData data, int minutes) => Time_FromSeconds(data, minutes * data.SecondsPerMinute);
        [Restores(CT, "SecondsToCalendarTime")]
        public static CalendarTime Time_FromSeconds(CalendarData data, double time) {
            CalendarTime result = default;
            result.TotalTimeInSeconds = time;
            result.Refresh(data);
            return result;
        }
        [Restores(CT, "FromCalendarTime")]
        public static CalendarTime Time_FromCalendarTime(CalendarData data, CalendarTime time) => Time_FromSeconds(data, time.TotalTimeInSeconds);
        [Restores(CT, "FromDate")]
        public static CalendarTime Time_FromDate(CalendarData data, int day, int month, int year, int hour, int minute, int second) {
            int days = (data.DaysOfTheWeek.Length * data.SeasonsPerYear.Length * data.MonthsPerSeason * year + month * data.DaysOfTheWeek.Length) * data.WeeksPerMonth + day;
            return Time_FromSeconds(data, ((days * data.HoursPerDay + hour) * data.MinutesPerHour + minute) * data.SecondsPerMinute + second);
        }
        [Restores(CT, "FromDayIndex")]
        public static CalendarTime Time_FromDayIndex(CalendarData data, int dayIndex) => Time_FromSeconds(data, Data_SecondsToDays(data) * dayIndex);
        [Restores(CT, "AddMinutes")]
        public static void Time_AddMinutes(ref CalendarTime self, CalendarData data, int minutes) {
            self.TotalTimeInSeconds += minutes * data.SecondsPerMinute;
            self.Refresh(data);
        }
        [Restores(CT, "GetTotalTimeInMinutesD")]
        public static double Time_GetTotalTimeInMinutesD(ref CalendarTime self, CalendarData data) => self.TotalTimeInSeconds / data.SecondsPerMinute;
        [Restores(CT, "GetTotalTimeInHours")]
        public static int Time_GetTotalTimeInHours(ref CalendarTime self, CalendarData data) => (int)Math.Floor(self.TotalTimeInSeconds / Data_SecondsToHours(data));
        [Restores(CT, "SetTimeInSeconds")]
        public static void Time_SetTimeInSeconds(ref CalendarTime self, CalendarData data, double time) {
            self.TotalTimeInSeconds = time;
            self.Refresh(data);
        }
        [Restores(CT, "AddDelta")]
        public static void Time_AddDelta(ref CalendarTime self, CalendarData data, float delta, bool pauseTimeOfDay) {
            Time_SetDeltaCalendarSeconds(ref self, data, delta * data.GameTimePerSeconds, true);
            if (!pauseTimeOfDay) self.Refresh(data);
        }
        [Restores(CT, "AddDeltaSeconds")]
        public static void Time_AddDeltaSeconds(ref CalendarTime self, CalendarData data, float delta) {
            Time_SetDeltaCalendarSeconds(ref self, data, delta, true);
            self.Refresh(data);
        }
        // Native end of day is the start of its LAST MINUTE, not its last second.
        [Restores(CT, "SetToEndOfDay")]
        public static void Time_SetToEndOfDay(ref CalendarTime self, CalendarData data) {
            int days = (data.DaysOfTheWeek.Length * data.SeasonsPerYear.Length * self.CalendarYear * data.MonthsPerSeason + data.DaysOfTheWeek.Length * self.CalendarMonth) * data.WeeksPerMonth + self.CalendarDay + 1;
            self = Time_FromSeconds(data, (days * data.MinutesPerHour * data.HoursPerDay - 1) * data.SecondsPerMinute);
        }
        [Restores(CT, "SetDeltaCalendarSeconds")]
        public static void Time_SetDeltaCalendarSeconds(ref CalendarTime self, CalendarData data, float delta, bool updateTotalTime) {
            self.LastDeltaSeconds = delta;
            self.LastDeltaMinutes = delta / data.SecondsPerMinute;
            if (updateTotalTime) self.TotalTimeInSeconds += delta;
        }
        [Restores(CT, "SetDeltaAppTime")]
        public static void Time_SetDeltaAppTime(ref CalendarTime self, CalendarData data, float delta, bool updateTotalTime) =>
            Time_SetDeltaCalendarSeconds(ref self, data, delta * data.GameTimePerSeconds, updateTotalTime);
        [Restores(CT, "SetTotalTimeInSeconds")]
        public static void Time_SetTotalTimeInSeconds(ref CalendarTime self, CalendarData data, double total) {
            double previous = self.TotalTimeInSeconds;
            self.TotalTimeInSeconds = total;
            if (previous == 0) {
                self.LastDeltaSeconds = 0;
                self.LastDeltaMinutes = 0;
            } else {
                self.LastDeltaSeconds = (float)(total - previous);
                self.LastDeltaMinutes = self.LastDeltaSeconds / data.SecondsPerMinute;
            }
            self.Refresh(data);
        }
        // Unity destroyed-object null semantics are present in the native date-index queries.
        [Restores(CT, "GetDayOfTheWeek")]
        public static int Time_GetDayOfTheWeek(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetXOfY(self.DayCount, data.DaysOfTheWeek.Length);
        [Restores(CT, "GetDayOfTheMonth")]
        public static int Time_GetDayOfTheMonth(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetXOfY(self.DayCount, Data_DaysPerMonth(data));
        [Restores(CT, "GetDayOfTheSeason")]
        public static int Time_GetDayOfTheSeason(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetXOfY(self.DayCount, Data_DaysPerSeason(data));
        [Restores(CT, "GetDayOfTheYear")]
        public static int Time_GetDayOfTheYear(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetXOfY(self.DayCount, Data_DaysPerYear(data));
        [Restores(CT, "GetWeekOfTheMonth")]
        public static int Time_GetWeekOfTheMonth(ref CalendarTime self, CalendarData data) => data == null ? 0 : self.CalendarDay / data.DaysOfTheWeek.Length;
        [Restores(CT, "GetWeekOfTheYear")]
        public static int Time_GetWeekOfTheYear(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetDayOfTheYear(ref self, data) / data.DaysOfTheWeek.Length;
        [Restores(CT, "GetWeekOfTheSeason")]
        public static int Time_GetWeekOfTheSeason(ref CalendarTime self, CalendarData data) => data == null ? 0 : Time_GetDayOfTheSeason(ref self, data) / data.DaysOfTheWeek.Length;
        // Native IDIV returns EAX (quotient); deliberately do not replace this with month % monthsPerSeason.
        [Restores(CT, "GetMonthOfTheSeason")]
        public static int Time_GetMonthOfTheSeason(ref CalendarTime self, CalendarData data) => data == null ? 0 : self.CalendarMonth / data.MonthsPerSeason;
        [Restores(CT, "GetXOfY")]
        public static int Time_GetXOfY(int x, int y) => x - Mathf.FloorToInt((float)x / y) * y;
        [Restores(CT, "GetDayProgressInMinutes")]
        public static float Time_GetDayProgressInMinutes(CalendarTime time, CalendarData data) => Mathf.FloorToInt((float)(time.TotalTimeInSeconds - time.DayCount * data.SecondsPerMinute * data.MinutesPerHour * data.HoursPerDay) / data.SecondsPerMinute);
        [Restores(CT, "DiffInSeconds")]
        public static double Time_DiffInSeconds(ref CalendarTime self, CalendarTime time) => self.TotalTimeInSeconds - time.TotalTimeInSeconds;
        [Restores(CT, "DiffInMinutes")]
        public static int Time_DiffInMinutes(ref CalendarTime self, CalendarTime time) {
            CalendarData data = CalendarManager.Instance.m_data;
            return Data_TimeInMinutes(data, self) - Data_TimeInMinutes(data, time);
        }
        [Restores(CT, "IsInTimeWindow")]
        public static bool Time_IsInTimeWindow(ref CalendarTime self, CalendarData data, TimeWindow window) => window.IsInTimeWindow(data, self);
        [Restores(CT, "IsInTimeWindow")]
        public static bool Time_IsInTimeWindowOffset(ref CalendarTime self, CalendarData data, TimeWindow window, float offset) => window.IsInTimeWindow(data, offset, self);
        [Restores(CT, "MinutesUntilHour")]
        public static int Time_MinutesUntilHour(ref CalendarTime self, CalendarData data, int hour) => data.MinutesPerHour * hour - Data_TimeInMinutes(data, self);
        // Native subtraction is current - future despite the method's name.
        [Restores(CT, "MinutesUntil")]
        public static int Time_MinutesUntil(CalendarData data, CalendarTime current, CalendarTime future) => Data_TimeInMinutes(data, current) - Data_TimeInMinutes(data, future);
        [Restores(CT, "Equals")]
        public static bool Time_Equals(ref CalendarTime self, CalendarTime other) => self.TotalTimeInSeconds.Equals(other.TotalTimeInSeconds);
        [Restores(CT, "Equals")]
        public static bool Time_EqualsObject(ref CalendarTime self, object other) => other is CalendarTime time && self.TotalTimeInSeconds.Equals(time.TotalTimeInSeconds);
        [Restores(CT, "GetHashCode")]
        public static int Time_GetHashCode(ref CalendarTime self) {
            // Native normalizes signed zero and every NaN before folding the double's two words.
            ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(self.TotalTimeInSeconds));
            if (((bits - 1) & 0x7fffffffffffffffUL) >= 0x7ff0000000000000UL) bits &= 0x7ff0000000000000UL;
            return unchecked((int)(bits ^ (bits >> 32)));
        }

        [Restores(TC, "SetDefaultValues")]
        public static void Counter_SetDefaultValues(ref TimeCounter self) => Counter_Clear(ref self);
        [Restores(TC, "get_Duration")]
        public static int Counter_Duration(ref TimeCounter self) => TimeCounter.__f_TargetTime(ref self) - TimeCounter.__f_StartTime(ref self);
        [Restores(TC, "SetLockedPercent")]
        public static void Counter_SetLockedPercent(ref TimeCounter self, float percent) => TimeCounter.__f_LockedPercent(ref self) = percent;
        [Restores(TC, "Clear")]
        public static void Counter_Clear(ref TimeCounter self) {
            TimeCounter.__f_StartTime(ref self) = 0;
            TimeCounter.__f_TargetTime(ref self) = 0;
            TimeCounter.__f_LastTick(ref self) = 0;
            TimeCounter.__f_LockedPercent(ref self) = -1;
        }
        [Restores(TC, "IsComplete")]
        public static bool Counter_IsComplete(ref TimeCounter self, CalendarTime time) {
            float locked = TimeCounter.__f_LockedPercent(ref self);
            if (locked >= 0) return locked >= 1;
            // Fetching manager/data precedes the native target<=0 branch.
            int secondsPerMinute = CalendarManager.Instance.m_data.SecondsPerMinute;
            int target = TimeCounter.__f_TargetTime(ref self);
            return target <= 0 || (int)Math.Floor(time.TotalTimeInSeconds / secondsPerMinute) >= target;
        }
        [Restores(TC, "SetTargetTime")]
        public static void Counter_SetTargetTime(ref TimeCounter self, int target) {
            int start = Data_TimeInMinutes(CalendarManager.Instance.m_data, CalendarManager.Instance.m_time);
            TimeCounter.__f_StartTime(ref self) = start;
            TimeCounter.__f_LastTick(ref self) = start;
            TimeCounter.__f_TargetTime(ref self) = target;
            TimeCounter.__f_LockedPercent(ref self) = -1;
        }
        [Restores(TC, "SetTimeRemaining")]
        public static void Counter_SetTimeRemaining(ref TimeCounter self, int offset) {
            int start = Data_TimeInMinutes(CalendarManager.Instance.m_data, CalendarManager.Instance.m_time);
            TimeCounter.__f_StartTime(ref self) = start;
            TimeCounter.__f_LastTick(ref self) = start;
            TimeCounter.__f_TargetTime(ref self) = start + offset;
            TimeCounter.__f_LockedPercent(ref self) = -1;
        }
        [Restores(TC, "FromDuration")]
        public static TimeCounter Counter_FromDuration(int offset) {
            TimeCounter result = default;
            Counter_SetTimeRemaining(ref result, offset);
            return result;
        }
        [Restores(TC, "ToString")]
        public static string Counter_ToString(ref TimeCounter self) => string.Format("StartTime: {0} | TargetTime: {1} {2}", TimeCounter.__f_StartTime(ref self), TimeCounter.__f_TargetTime(ref self),
            TimeCounter.__f_LockedPercent(ref self) >= 0 ? string.Format(" | LockedPercent: {0}", TimeCounter.__f_LockedPercent(ref self)) : "");
        [Restores(TC, "TryTick")]
        public static bool Counter_TryTick(ref TimeCounter self, CalendarTime time) {
            if (Counter_IsComplete(ref self, time)) return true;
            int tick = Data_TimeInMinutes(CalendarManager.Instance.m_data, time);
            TimeCounter.__f_LastTick(ref self) = tick;
            return tick >= TimeCounter.__f_TargetTime(ref self);
        }
        // The locked branch returns the raw lock value even in the time-remaining method.
        [Restores(TC, "GetTimeRemainingFloatingPoint")]
        public static float Counter_GetTimeRemainingFloatingPoint(ref TimeCounter self, CalendarTime time) {
            float locked = TimeCounter.__f_LockedPercent(ref self);
            if (locked >= 0) return locked;
            if (Counter_IsComplete(ref self, time)) return 0;
            return (float)(TimeCounter.__f_TargetTime(ref self) - time.TotalTimeInSeconds / CalendarManager.Instance.m_data.SecondsPerMinute);
        }
        [Restores(TC, "GetPercentComplete")]
        public static float Counter_GetPercentComplete(ref TimeCounter self, CalendarTime time) {
            float locked = TimeCounter.__f_LockedPercent(ref self);
            if (locked >= 0) return locked;
            int duration = Counter_Duration(ref self);
            if (duration == 0) return 0;
            float percent = (float)((time.TotalTimeInSeconds / CalendarManager.Instance.m_data.SecondsPerMinute - TimeCounter.__f_StartTime(ref self)) / duration);
            return Mathf.Clamp01(percent);
        }
        [Restores(TC, "TryGetLockedPercent")]
        public static bool Counter_TryGetLockedPercent(ref TimeCounter self, out float percent) {
            percent = TimeCounter.__f_LockedPercent(ref self);
            return percent >= 0;
        }
    }
}
