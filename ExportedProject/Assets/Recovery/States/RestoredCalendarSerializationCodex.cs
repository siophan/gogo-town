using Core.Calendar;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Native: Core/Calendar/CalendarTime.txt 0x180CCA4D0/0x180CCA5B0,
    // TimeCounter.txt 0x180CCC520/0x180CCC600. Struct wrappers use SerializeStruct.
    public static class RestoredCalendarSerializationCodex {
        [Restores("Core.Calendar.CalendarTime", "Serialize")]
        public static void Time_Serialize(ref CalendarTime self, Serializer serializer) => serializer.SerializeStruct(ref self);
        [Restores("Core.Calendar.CalendarTime", "SerializeChild")]
        public static void Time_SerializeChild(ref CalendarTime self, Serializer serializer) {
            serializer.AddDouble(14, ref self.TotalTimeInSeconds, 0);
            serializer.AddFloat(14, ref self.LastDeltaSeconds, 0);
            if (serializer.IsReading) self.Refresh(CalendarManager.Instance.m_data);
        }
        [Restores("Core.Calendar.TimeCounter", "Serialize")]
        public static void Counter_Serialize(ref TimeCounter self, Serializer serializer) => serializer.SerializeStruct(ref self);
        [Restores("Core.Calendar.TimeCounter", "SerializeChild")]
        public static void Counter_SerializeChild(ref TimeCounter self, Serializer serializer) {
            if (!serializer.IsNetworking) serializer.AddInt(14, ref TimeCounter.__f_LastTick(ref self), 0);
            serializer.AddInt(14, ref TimeCounter.__f_TargetTime(ref self), 0);
            serializer.AddInt(67, ref TimeCounter.__f_StartTime(ref self), 0);
            serializer.AddFloat(68, ref TimeCounter.__f_LockedPercent(ref self), 0);
        }
    }
}
