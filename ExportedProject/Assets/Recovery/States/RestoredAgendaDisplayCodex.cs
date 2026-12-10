using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Display = Core.Calendar.Agenda.AgendaUtils.AgendaDisplay;
using Item = Core.Calendar.Agenda.AgendaUtils.AgendaDisplayItem;
using Column = Core.Calendar.Agenda.AgendaUtils.AgendaDisplayColumn;

namespace GGT.Recovery.States {
    // Native AgendaUtils.txt and AgendaUtils_NestedType_Agenda{Display,DisplayItem,DisplayColumn}.txt.
    // Display ctor, column fitting and host scheduling are deliberately outside this pure display batch.
    public static class RestoredAgendaDisplayCodex {
        const string Utils = "Core.Calendar.Agenda.AgendaUtils";
        [Restores(Utils, "ClampTime")]
        public static CalendarTime ClampTime(CalendarTime time, CalendarTime min, CalendarTime max) {
            if (min.TotalTimeInSeconds > time.TotalTimeInSeconds) return min;
            if (time.TotalTimeInSeconds > max.TotalTimeInSeconds) return max;
            return time;
        }
        [Restores(Utils + "/AgendaDisplayItem", ".ctor")]
        public static void Item_Ctor(ref Item self, AgendaItem item, ref Display display) {
            self.Item = item;
            CalendarTime end = item.EndTime;
            self.ClampedStart = AgendaUtils.ClampTime(item.StartTime, display.Time, display.DayEnd);
            self.ClampedEnd = AgendaUtils.ClampTime(end, display.Time, display.DayEnd);
        }
        [Restores(Utils + "/AgendaDisplayItem", "GetSize")]
        public static (float, float) Item_GetSize(ref Item self, CalendarData data, float sizePerMinute) =>
            (CalendarTime.GetDayProgressInMinutes(self.ClampedStart, data) * sizePerMinute,
             CalendarTime.GetDayProgressInMinutes(self.ClampedEnd, data) * sizePerMinute);
        [Restores(Utils + "/AgendaDisplayColumn", "AddItem")]
        public static void Column_AddItem(ref Column self, AgendaItem item, ref Display display) {
            if (self.Items == null) self.Items = new List<Item>();
            if (self.SourceItemList == null) self.SourceItemList = new List<AgendaItem>();
            self.Items.Add(new Item(item, ref display));
            self.SourceItemList.Add(item);
        }
        [Restores(Utils + "/AgendaDisplay", "IsVisibleToPlayer")]
        public static bool Display_IsVisible(ref Display self, CalendarData data, CalendarTime time, AgendaEventSO value) {
            if (!value.VisibleToPlayer) return false;
            if (value.VisibleTimeBeforeStart <= 0) return true;
            // Native compares floor(now/minute) - floor(argument/minute), not the reverse.
            return unchecked(CalendarManager.Instance.m_time.GetTotalTimeInMinutes(data) - time.GetTotalTimeInMinutes(data)) <= value.VisibleTimeBeforeStart;
        }
    }
}
