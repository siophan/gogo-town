using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Sim.Systems.Agenda;
using Column = Core.Calendar.Agenda.AgendaUtils.AgendaDisplayColumn;
using Display = Core.Calendar.Agenda.AgendaUtils.AgendaDisplay;

namespace GGT.Recovery.States {
    // Agenda display (ISIL AgendaUtils_NestedType_AgendaDisplay.txt, AgendaUtils_NestedType_AgendaDisplayColumn.txt; the float /
    // struct moves of the constructor were read from objdis). The rest of AgendaUtils was restored by earlier passes.
    public static class R10GameDataAgenda {
        const string UTILS = "Core.Calendar.Agenda.AgendaUtils";

        // DayEnd = start of the day after a_time's calendar day, minus one minute. IAgendaSystem interface slot 5 =
        // GetEventsForDay: the AgendaSystem_Host vtable lists the interface methods at slots 21..26 (get_CurrentTime,
        // get_AgendaList, IsActive, GetEventsOfTypeOnDay, GetFirstEventOfType, GetEventsForDay) and the call site passes
        // (CalendarTime copy, ref List<AgendaItem>).
        [Restores(UTILS + "/AgendaDisplay", ".ctor")]
        public static void Display_Ctor(ref Display self, CalendarData a_data, CalendarTime a_time, bool a_showAll) {
            IAgendaSystem system = IAgendaSystem.Get;
            self.CategoryTally = new Dictionary<AgendaCategorySO, int>();
            self.Time = a_time;
            int daysPerWeek = a_data.DaysOfTheWeek.Length;
            int days = a_time.CalendarDay + 1
                + daysPerWeek * a_data.WeeksPerMonth * a_time.CalendarMonth
                + daysPerWeek * a_data.SeasonsPerYear.Length * a_data.WeeksPerMonth * a_data.MonthsPerSeason * a_time.CalendarYear;
            CalendarTime dayEnd = default;
            dayEnd.LastDeltaSeconds = a_time.LastDeltaSeconds; // native keeps the upper half of a_time's first 16 bytes
            dayEnd.LastDeltaMinutes = a_time.LastDeltaMinutes;
            dayEnd.TotalTimeInSeconds = days * a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay;
            dayEnd.Refresh(a_data);
            self.DayEnd = dayEnd;
            self.DayEnd.TotalTimeInSeconds += -a_data.SecondsPerMinute;
            self.DayEnd.Refresh(a_data);
            self.Columns = new List<Column>();
            using (ThreadSafeListPool<AgendaItem>.Get(out List<AgendaItem> items)) {
                system.GetEventsForDay(a_time, ref items);
                foreach (AgendaItem item in items) {
                    if (!a_showAll && !self.IsVisibleToPlayer(a_data, a_time, item.Event)) continue;
                    self.AddToColumn(a_data, IAgendaSystem.Agenda, item);
                }
            }
        }

        // The fitting column is used as a copy of the list element (two list references), as native does.
        [Restores(UTILS + "/AgendaDisplay", "AddToColumn")]
        public static void Display_AddToColumn(ref Display self, CalendarData a_data, AgendaSO a_agenda, AgendaItem a_item) {
            for (int i = 0; i < self.Columns.Count; i++) {
                Column column = self.Columns[i];
                if (!column.CanFit(a_data, a_agenda, a_item)) continue;
                Column target = self.Columns[i];
                target.AddItem(a_item, ref self);
                return;
            }
            Column created = default;
            created.AddItem(a_item, ref self);
            self.Columns.Add(created);
            self.CategoryTally.TryAdd(a_item.Event.Category, 0);
            Dictionary<AgendaCategorySO, int> tally = self.CategoryTally;
            AgendaCategorySO category = a_item.Event.Category;
            tally[category] = tally[category] + 1;
        }

        [Restores(UTILS + "/AgendaDisplayColumn", "CanFit")]
        public static bool Column_CanFit(ref Column self, CalendarData a_data, AgendaSO a_agenda, AgendaItem a_item) {
            return AgendaSystem_Host.IsFreeTime(null, a_data, a_agenda, a_item.StartTime, a_item.EndTime, self.SourceItemList, null);
        }
    }
}
