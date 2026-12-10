using Core.Calendar;
using Core.Managers.Common;
using Core.Sim.Systems;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.CalendarTimeSystem`1 (Recovery/isil-annotated/CalendarTimeSystem`1.txt, objdump 0x181baa490).
    // Base of Agenda/Pest/Stink/Spawning/ImportExport systems: steps the previous calendar time towards the
    // system's local time one second at a time and fires the OnNew*Internal hooks whenever a counter changes.
    public static class RestoredCalendarTimeSystem {
        const string T = "Core.Sim.Systems.CalendarTimeSystem`1";

        static CalendarTime LocalCalendarTime(SimSystem.InstanceData data) =>
            TimeManager.LocalTimeTicker.__f_m_calendarTime(data.LocalTime);

        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal<TData>(CalendarTimeSystem<TData> self, bool a_isNewGame) where TData : CalendarTimeSystemData, new() {
            var data = SimSystem<TData>.__f_m_instanceData(self);
            var time = LocalCalendarTime(data);
            if (time.TotalTimeInSeconds == 0.0) time = CalendarManager.Instance.m_time;
            data.PrevTime = time;
        }

        [Restores(T, "CanPerformCalendarTick")]
        public static bool CanPerformCalendarTick<TData>(CalendarTimeSystem<TData> self) where TData : CalendarTimeSystemData, new() => true;

        [Restores(T, "TickInternal")]
        public static void TickInternal<TData>(CalendarTimeSystem<TData> self) where TData : CalendarTimeSystemData, new() {
            if (!self.CanPerformCalendarTick()) {
                SimSystem<TData>.__f_m_instanceData(self).PrevTime = LocalCalendarTime(SimSystem<TData>.__f_m_instanceData(self));
                return;
            }
            var data = SimSystem<TData>.__f_m_instanceData(self);
            var cur = new CalendarTime { TotalTimeInSeconds = data.PrevTime.TotalTimeInSeconds };
            cur.Refresh(CalendarManager.Instance.m_data);
            double remaining = LocalCalendarTime(data).TotalTimeInSeconds - cur.TotalTimeInSeconds;
            // Native: comisd chain, NaN exits too.
            while (remaining >= 1.0) {
                cur.TotalTimeInSeconds += 1.0;
                cur.Refresh(CalendarManager.Instance.m_data);
                remaining -= 1.0;
                data = SimSystem<TData>.__f_m_instanceData(self);
                // Native passes the previous time (not the new one) as a_newTime and never fires the week hook.
                if (cur.MinuteCount != data.PrevTime.MinuteCount || !data.FirstTickComplete)
                    self.OnNewMinuteInternal(data.PrevTime.MinuteCount, cur.MinuteCount, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                if (cur.HourCount != data.PrevTime.HourCount || !data.FirstTickComplete)
                    self.OnNewHourInternal(data.PrevTime.HourCount, cur.HourCount, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                if (cur.DayCount != data.PrevTime.DayCount || !data.FirstTickComplete)
                    self.OnNewDayInternal(data.PrevTime.DayCount, cur.DayCount, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                if (cur.MonthCount != data.PrevTime.MonthCount || !data.FirstTickComplete)
                    self.OnNewMonthInternal(data.PrevTime.MonthCount, cur.MonthCount, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                if (cur.YearCount != data.PrevTime.YearCount || !data.FirstTickComplete)
                    self.OnNewYearInternal(data.PrevTime.YearCount, cur.YearCount, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                if (data.PrevTime.CalendarSeason != cur.CalendarSeason || !data.FirstTickComplete)
                    self.OnNewSeasonInternal(data.PrevTime.CalendarSeason, cur.CalendarSeason, data.PrevTime);
                data = SimSystem<TData>.__f_m_instanceData(self);
                data.PrevTime = cur;
                data.FirstTickComplete = true;
            }
        }

        [Restores(T, "OnNewMinute")]
        public static void OnNewMinute<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewMinuteInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewHour")]
        public static void OnNewHour<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewHourInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewDay")]
        public static void OnNewDay<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewDayInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewWeek")]
        public static void OnNewWeek<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewWeekInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewMonth")]
        public static void OnNewMonth<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewMonthInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewSeason")]
        public static void OnNewSeason<TData>(CalendarTimeSystem<TData> self, SeasonData a_old, SeasonData a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewSeasonInternal(a_old, a_new, a_newTime);
        [Restores(T, "OnNewYear")]
        public static void OnNewYear<TData>(CalendarTimeSystem<TData> self, int a_old, int a_new, CalendarTime a_newTime) where TData : CalendarTimeSystemData, new() => self.OnNewYearInternal(a_old, a_new, a_newTime);

        [Restores("Core.Sim.Systems.CalendarTimeSystemData", "ResetInternal")]
        public static void DataResetInternal(CalendarTimeSystemData self) => self.PrevTime = default;
    }
}
