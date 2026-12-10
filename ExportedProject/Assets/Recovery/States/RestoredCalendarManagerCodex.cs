using Core.Calendar;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States {
    // Native Calendar/CalendarManager.txt. Paused DoUpdate intentionally accumulates raw seconds
    // without refreshing date caches; unpause reconstructs from that frozen date, discarding elapsed pause time.
    public static class RestoredCalendarManagerCodex {
        const string T = "Core.Calendar.CalendarManager";
        [Restores(T, "get_SerializationId")]
        public static UID SerializationId(CalendarManager self) => self.m_serializationGUID;
        [Restores(T, "Serialize")]
        public static void Serialize(CalendarManager self, Serializer serializer) => serializer.AddChildSerialize(14, ref self.m_time);
        [Restores(T, "OnTimeOfDayPauseChange")]
        public static void PauseChanged(CalendarManager self, bool paused) {
            if (paused) return;
            var time = self.m_time;
            self.m_time = CalendarTime.FromDate(self.m_data, time.CalendarDay, time.CalendarMonth,
                time.CalendarYear, time.Hour, time.Minute, time.Second);
        }
        [Restores(T, "OnGameExitInternal")]
        public static void Exit(CalendarManager self) {
            self.m_time = default;
            self.m_pauseTimeOfDay.Clear();
        }
    }
}
