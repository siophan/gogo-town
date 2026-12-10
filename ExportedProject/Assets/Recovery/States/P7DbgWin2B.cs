using System;
using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Debugging;
using Core.Managers;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin2: AgendaDebugDraw (columns, category counts, day / timetable drawing).
    public static class P7DbgWin2B
    {
        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "AddToColumn")]
        public static void AgendaDebugDraw_AddToColumn(CalendarData a_data, AgendaSO a_agenda, AgendaItem a_item)
        {
            for (int i = 0; i < AgendaDebugDraw.__f_s_agendaColumns().Count; i++)
            {
                AgendaDebugDraw.AgendaColumn column = AgendaDebugDraw.__f_s_agendaColumns()[i];
                // approx: inlined AgendaColumn.CanFit (restored by dbgwin)
                if (column.CanFit(a_data, a_agenda, a_item))
                {
                    AgendaDebugDraw.__f_s_agendaColumns()[i].Items.Add(a_item);
                    return;
                }
            }
            // approx: inlined AgendaColumn(a_item) constructor (restored by dbgwin)
            AgendaDebugDraw.AgendaColumn newColumn = new AgendaDebugDraw.AgendaColumn(a_item);
            AgendaDebugDraw.__f_s_agendaColumns().Add(newColumn);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "GetCategoryCount")]
        public static int AgendaDebugDraw_GetCategoryCount(List<AgendaItem> a_agendaItemScratch, AgendaSO.CategoryRule a_category)
        {
            // approx: inlined accessors of the active world's agenda (GameModeData.Instance.m_activeWorldData.m_agenda)
            AgendaSO agenda = global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_worldInstanceData).m_agenda;
            int count = 0;
            foreach (AgendaItem item in a_agendaItemScratch)
            {
                // approx: inlined AgendaSO.GetEventRuleWithID (restored)
                AgendaSO.EventRule? rule = agenda.GetEventRuleWithID(item.EventRuleID);
                if (!rule.HasValue)
                    continue;
                if (rule.Value.Event.Category == a_category.Category)
                    count++;
            }
            return count;
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawDay")]
        public static void AgendaDebugDraw_DrawDay(Rect a_rect, AgendaSO a_agenda, CalendarData a_data, int a_day, int a_month, int a_year, ref int a_selectedDay)
        {
            // approx: inlined CalendarTime.FromDate(a_data, a_day, a_month, a_year) (restored)
            CalendarTime time = CalendarTime.FromDate(a_data, a_day, a_month, a_year);
            if (a_selectedDay == time.DayCount)
                global::Core.Utils.GUIHelper.ColouredBox(a_rect, AgendaDebugDraw.__f_SEL_COLOR());

            float indent = AgendaDebugDraw.__f_DAY_INDENT();
            a_rect.x += indent;
            a_rect.y += indent;
            a_rect.width -= indent + indent;
            a_rect.height -= indent + indent;
            global::Core.Utils.GUIHelper.ColouredBox(a_rect, AgendaDebugDraw.__f_DAY_COLOR());

            float size = Mathf.Max(a_rect.height * 0.1f, 15f);
            float x = a_rect.x;
            float y = a_rect.y;
            GUI.Label(a_rect, time.DebugPrintDate(), AgendaDebugDraw.__f_DAY_LABEL());

            AgendaDebugDraw.__f_s_categoryRuleScratch().Clear();
            a_agenda.GetValidCategoryRules(time, a_data, ref AgendaDebugDraw.__f_s_categoryRuleScratch());
            AgendaDebugDraw.__f_s_agendaItemScratch().Clear();
            if (Application.isPlaying && SingletonManager<global::Core.Managers.Common.RuntimeManager>.Instance != null
                && SingletonManager<global::Core.Managers.Common.RuntimeManager>.Instance.RuntimeState == global::Core.Managers.Common.RuntimeManager.ERuntimeState.Ready)
            {
                SingletonManager<global::Core.Sim.SimManager>.Instance.GetSystem<global::Core.Sim.Systems.Agenda.AgendaSystem_Host>()
                    .GetEventsForDay(time, ref AgendaDebugDraw.__f_s_agendaItemScratch());
            }

            foreach (AgendaSO.CategoryRule rule in AgendaDebugDraw.__f_s_categoryRuleScratch())
            {
                if (Application.isPlaying && (bool)SingletonManager<global::Core.Managers.Common.RuntimeManager>.Instance
                    && SingletonManager<global::Core.Managers.Common.RuntimeManager>.Instance.RuntimeState == global::Core.Managers.Common.RuntimeManager.ERuntimeState.Ready)
                {
                    int count = AgendaDebugDraw.GetCategoryCount(AgendaDebugDraw.__f_s_agendaItemScratch(), rule);
                    Color colour;
                    if (count > 0)
                    {
                        colour = rule.Category.Colour;
                    }
                    else
                    {
                        Color categoryColour = rule.Category.Colour;
                        colour = new Color(categoryColour.r, categoryColour.g, categoryColour.b, 0.25f);
                    }
                    global::Core.Utils.GUIHelper.ColouredBox(new Rect(x, y, size, size), colour);
                    global::Core.Utils.GUIHelper.CentreLabel(new Rect(x, y, size, size), count.ToString());
                }
                else
                {
                    global::Core.Utils.GUIHelper.ColouredBox(new Rect(x, y, size, size), rule.Category.Colour);
                }
                x = size + x;
                if (size + x > a_rect.x + a_rect.width)
                {
                    x = a_rect.x;
                    y = size + y;
                }
            }

            if (Event.current.type == EventType.MouseDown && Application.isPlaying)
            {
                Vector2 mouse = Event.current.mousePosition;
                if (a_rect.Contains(mouse))
                    a_selectedDay = time.DayCount;
            }
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawDailyTimetable")]
        public static void AgendaDebugDraw_DrawDailyTimetable(Rect a_rect, AgendaDebugDraw.AgendaDrawPrefs a_prefs, AgendaSO a_agendaSo, CalendarData a_data, int a_selectedDay)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            // approx: inlined CalendarTime.FromDayIndex(a_data, a_selectedDay) (restored)
            CalendarTime time = CalendarTime.FromDayIndex(a_data, a_selectedDay);
            GUI.BeginGroup(a_rect);
            float width = a_rect.width;
            float height = a_rect.height;
            global::Core.Utils.GUIHelper.ColouredBox(new Rect(0f, 0f, width, height), AgendaDebugDraw.__f_BG_COLOR());
            float hourHeight = height / (float)a_data.HoursPerDay;
            float minuteHeight = height / (float)(a_data.MinutesPerHour * a_data.HoursPerDay);
            for (int hour = 1; hour < a_data.HoursPerDay; hour++)
            {
                global::Core.Utils.GUIHelper.DrawHorizontalLine(new Rect(0f, (float)hour * hourHeight, width, 2f), new Color(1f, 1f, 1f, 0.25f));
                GUI.Label(new Rect(0f, (float)hour * hourHeight, width, hourHeight), string.Format("{0:00}:00", hour), AgendaDebugDraw.__f_DAY_LABEL());
            }

            global::Core.Sim.Systems.Agenda.IAgendaSystem agendaSystem = global::Core.Sim.Systems.Agenda.IAgendaSystem.Get;
            AgendaDebugDraw.__f_s_agendaItemScratch().Clear();
            agendaSystem.GetEventsForDay(time, ref AgendaDebugDraw.__f_s_agendaItemScratch());
            // approx: inlined CalendarTime.FromDate(...) and CalendarTime.AddMinutes(-1) (both restored)
            CalendarTime endTime = CalendarTime.FromDate(a_data, time.CalendarDay + 1, time.CalendarMonth, time.CalendarYear);
            endTime.AddMinutes(a_data, -1);
            AgendaDebugDraw.__f_s_agendaColumns().Clear();
            foreach (AgendaItem item in AgendaDebugDraw.__f_s_agendaItemScratch())
                AgendaDebugDraw.AddToColumn(a_data, a_agendaSo, item);

            float columnWidth = a_rect.width / (float)AgendaDebugDraw.__f_s_agendaColumns().Count;
            int secondsPerDay = a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay;
            for (int column = 0; column < AgendaDebugDraw.__f_s_agendaColumns().Count; column++)
            {
                float x = (float)column * columnWidth;
                for (int i = 0; i < AgendaDebugDraw.__f_s_agendaColumns()[column].Items.Count; i++)
                {
                    AgendaItem item = AgendaDebugDraw.__f_s_agendaColumns()[column].Items[i];
                    AgendaEventSO agendaEvent = item.Event;
                    CalendarTime itemEnd = item.EndTime;
                    // approx: inlined AgendaDebugDraw.ClampTime (restored)
                    CalendarTime start = AgendaDebugDraw.ClampTime(item.StartTime, time, endTime);
                    CalendarTime end = AgendaDebugDraw.ClampTime(itemEnd, time, endTime);
                    float y = (float)Mathf.FloorToInt((float)(start.TotalTimeInSeconds - (double)(start.DayCount * secondsPerDay)) / (float)a_data.SecondsPerMinute) * minuteHeight;
                    float boxHeight = (float)Mathf.FloorToInt((float)(end.TotalTimeInSeconds - (double)(end.DayCount * secondsPerDay)) / (float)a_data.SecondsPerMinute) * minuteHeight - y;
                    if (AgendaDebugDraw.IsActive(agendaSystem, item))
                    {
                        Rect selection = new Rect(x, y, columnWidth, boxHeight);
                        selection.xMin -= 2f;
                        selection.xMax += 2f;
                        selection.yMin -= 2f;
                        selection.yMax += 2f;
                        global::Core.Utils.GUIHelper.ColouredBox(selection, AgendaDebugDraw.__f_SEL_COLOR());
                    }
                    global::Core.Utils.GUIHelper.ColouredBox(new Rect(x, y, columnWidth, boxHeight), agendaEvent.Category.Colour);
                    GUI.Label(new Rect(x, y, columnWidth, 15f), agendaEvent.DebugName ?? "", AgendaDebugDraw.__f_DAY_LABEL());
                    GUI.Label(new Rect(x, y + 15f, columnWidth, 15f), start.ShortTODString + " - " + end.ShortTODString, AgendaDebugDraw.__f_DAY_LABEL());
                }
            }

            for (int hour = 1; hour < a_data.HoursPerDay; hour++)
                global::Core.Utils.GUIHelper.DrawHorizontalLine(new Rect(0f, (float)hour * hourHeight, width, 2f), new Color(1f, 1f, 1f, 0.1f));

            global::Core.Calendar.CalendarManager calendar = SingletonManager<global::Core.Calendar.CalendarManager>.Instance;
            if (calendar.m_time.DayCount == time.DayCount)
            {
                CalendarTime now = SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_time;
                CalendarData data = SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_data;
                float nowY = (float)Mathf.FloorToInt((float)(now.TotalTimeInSeconds - (double)(now.DayCount * data.SecondsPerMinute * data.MinutesPerHour * data.HoursPerDay)) / (float)data.SecondsPerMinute) * minuteHeight;
                global::Core.Utils.GUIHelper.DrawHorizontalLine(new Rect(0f, nowY, width, 2f), AgendaDebugDraw.__f_SEL_COLOR());
            }
            GUI.EndGroup();
        }
    }
}
