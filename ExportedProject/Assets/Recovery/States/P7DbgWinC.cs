using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin: IMGUI Draw methods of the debug windows (small and medium ones).
    public static class P7DbgWinC
    {
        // ================================================================ EnviroDebugWindow

        [Restores("Core.Actors.Debugging.EnviroDebugWindow", "Draw")]
        public static void EnviroDebugWindow_Draw(EnviroDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            EnviroDebugWindow.__f_m_listScrollPosition(self) = GUILayout.BeginScrollView(EnviroDebugWindow.__f_m_listScrollPosition(self), Array.Empty<GUILayoutOption>());

            if (SingletonManager<TimeOfDayManager>.Instance != null)
            {
                GUILayout.Label("Haze scaler:", Array.Empty<GUILayoutOption>());
                float oldValue = SingletonManager<TimeOfDayManager>.Instance.m_debugHazeMul;
                float newValue = GUILayout.HorizontalSlider(oldValue, 0.001f, 10f, Array.Empty<GUILayoutOption>());
                if (!Mathf.Approximately(oldValue, newValue))
                    SingletonManager<TimeOfDayManager>.Instance.m_debugHazeMul = newValue;
                GUILayout.Space(32f);
            }
            else
            {
                GUILayout.Label("NO REGISTERED TIME OF DAY MANAGER.", Array.Empty<GUILayoutOption>());
            }

            GUILayout.Label("Vis Blocking:", Array.Empty<GUILayoutOption>());
            bool hideAll = global::Core.Sim.Systems.VisBlockerSystem.__f_m_debugDrawAllVisBlock();
            if (GUILayout.Button("Force VisBlock Hide All:" + (hideAll ? "\nACTIVE" : "\nDISABLED"), Array.Empty<GUILayoutOption>()))
                global::Core.Sim.Systems.VisBlockerSystem.__f_m_debugDrawAllVisBlock() = !hideAll;
            GUILayout.Space(32f);

            if (SingletonManager<EnviroManager>.Instance != null)
            {
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                global::Core.Enviro.WeatherDataSO[] allWeather = SingletonManager<EnviroManager>.Instance.m_allWeatherSO;
                GUIStyle headerStyle = "SubHeader";
                GUILayout.Box("Weather Controls:", headerStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                if (allWeather != null && allWeather.Length != 0)
                {
                    for (int i = 0; i < allWeather.Length; i++)
                    {
                        global::Core.Enviro.WeatherDataSO weather = allWeather[i];
                        GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                        GUIStyle rowStyle = "SubHeader";
                        GUILayout.Box(weather.name, rowStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                        if (GUILayout.Button("►", new GUILayoutOption[] { GUILayout.MaxWidth(64f), GUILayout.ExpandWidth(false) }))
                            SingletonManager<EnviroManager>.Instance.BeginWeather(weather, false);
                        GUILayout.EndHorizontal();
                    }
                }
                else
                {
                    GUILayout.Box("NO WEATHER DATA FOUND!", headerStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                }
                GUILayout.EndVertical();

                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>()); // approx: inlined as BeginVertical(GUIContent.none, style, options)
                List<EnviroManager.WeatherState> stack = SingletonManager<EnviroManager>.Instance.m_weatherStack;
                GUIStyle stackHeaderStyle = "SubHeader";
                GUILayout.Box("Active Weather States:", stackHeaderStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                if (stack != null && stack.Count != 0)
                {
                    for (int i = 0; i < stack.Count; i++)
                    {
                        EnviroManager.WeatherState state = stack[i];
                        GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                        GUIStyle rowStyle = "SubHeader";
                        GUILayout.Box(state.m_boundWeatherDataSO.name, rowStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                        GUILayout.Box(string.Format("{0:0.00}", state.timer), rowStyle, new GUILayoutOption[] { GUILayout.MinWidth(128f), GUILayout.ExpandWidth(false) });
                        if (GUILayout.Button("X", new GUILayoutOption[] { GUILayout.MaxWidth(64f), GUILayout.ExpandWidth(false) }))
                            state.TransitionOut();
                        GUILayout.EndHorizontal();
                    }
                }
                else
                {
                    GUILayout.Box("NONE", stackHeaderStyle, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false) });
                }
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.Label("NO REGISTERED ENVIRO MANAGER.", Array.Empty<GUILayoutOption>());
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        // ================================================================ UIDebugWindow

        [Restores("Core.UI.Debugging.UIDebugWindow", "Draw")]
        public static void UIDebugWindow_Draw(global::Core.UI.Debugging.UIDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (SingletonManager<global::Core.UI.UIManager>.Instance == null)
                return;
            GUILayout.BeginArea(new Rect(0f, 0f, 150f, a_windowHeight));
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            GUILayout.Label("Spawn Menus", Array.Empty<GUILayoutOption>());
            foreach (Type menuType in SingletonManager<global::Core.UI.UIManager>.Instance.m_registry.m_menus)
            {
                if (GUILayout.Button(menuType.Name ?? "", Array.Empty<GUILayoutOption>()))
                    SingletonManager<global::Core.UI.UIManager>.Instance.Open(menuType, null, global::Core.Input.Wrapper.ELocalPlayerId.None);
            }
            // native order: EndArea before the vertical group is closed
            GUILayout.EndArea();
            GUILayout.EndVertical();
        }

        // ================================================================ AgendaDebugDraw (drawing)

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawAgendaPrefs")]
        public static void AgendaDebugDraw_DrawAgendaPrefs(ref global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.AgendaDrawPrefs a_prefs, global::Core.Calendar.Agenda.AgendaSO a_agenda, global::Core.Calendar.CalendarData a_calendarData)
        {
            GUILayout.Label("Preferences", Array.Empty<GUILayoutOption>());
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            global::Core.Debugging.PlayerPrefInt pref = a_prefs.NumPerRow;
            GUIStyle button = global::Core.Utils.GUIStyleHelper.GetStyle("Button");
            pref.Draw(1, 12, 1, button, global::Core.Utils.GUIStyleHelper.GetStyle("Label"));
            pref = a_prefs.MonthsToDisplay;
            button = global::Core.Utils.GUIStyleHelper.GetStyle("Button");
            pref.Draw(0, 12, 1, button, global::Core.Utils.GUIStyleHelper.GetStyle("Label"));
            a_prefs.SpecificStartTime.Draw_Toggle(null, false);
            // approx: inlined PlayerPrefBool.Value (read of m_value)
            if (global::Core.Debugging.PlayerPrefSerializedValue<bool, int>.__f_m_value(a_prefs.SpecificStartTime))
            {
                GUILayout.BeginHorizontal("box", Array.Empty<GUILayoutOption>());
                pref = a_prefs.SpecificMonth;
                button = global::Core.Utils.GUIStyleHelper.GetStyle("Button");
                pref.Draw(1, 12, 1, button, global::Core.Utils.GUIStyleHelper.GetStyle("Label"));
                GUILayout.Label("/", Array.Empty<GUILayoutOption>());
                pref = a_prefs.SpecificYear;
                button = global::Core.Utils.GUIStyleHelper.GetStyle("Button");
                pref.Draw(1, 999, 1, button, global::Core.Utils.GUIStyleHelper.GetStyle("Label"));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawMonth")]
        public static void AgendaDebugDraw_DrawMonth(Rect a_rect, global::Core.Calendar.Agenda.AgendaSO a_agenda, global::Core.Calendar.CalendarData a_data, int a_year, int a_month, ref int a_selectedDay)
        {
            float indent = global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_INDENT();
            a_rect.x += indent;
            a_rect.y += indent;
            a_rect.width -= indent + indent;
            a_rect.height -= indent + indent;
            global::Core.Utils.GUIHelper.ColouredBox(a_rect, global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_BG_COLOR());
            float headerSize = global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_HEADER_SIZE();
            string title = string.Format("{0:00} / {1:00}", a_month + 1, a_year + 1);
            global::Core.Utils.GUIHelper.CentreLabel(new Rect(a_rect.x, a_rect.y, a_rect.width, headerSize), title);
            a_rect.y += global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_HEADER_SIZE();
            a_rect.height -= global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_HEADER_SIZE();
            int numRows = a_data.WeeksPerMonth;
            float daySize = a_rect.width / (float)a_data.DaysOfTheWeek.Length;
            float x = a_rect.x;
            for (int row = 0; row < numRows; row++)
            {
                for (int column = 0; column < a_data.DaysOfTheWeek.Length; column++)
                {
                    int perRow = a_data.DaysOfTheWeek.Length;
                    Rect dayRect = new Rect((float)column * daySize + x, (float)row * daySize + a_rect.y, daySize, daySize);
                    global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.DrawDay(dayRect, a_agenda, a_data, column + perRow * row, a_month, a_year, ref a_selectedDay);
                }
            }
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawAgenda")]
        public static void AgendaDebugDraw_DrawAgendaFull(Rect a_rect, global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.AgendaDrawPrefs a_prefs, global::Core.Calendar.Agenda.AgendaSO a_agenda, global::Core.Calendar.CalendarData a_data, global::Core.Calendar.CalendarTime a_time, ref int a_selectedDay)
        {
            EventType eventType = Event.current.type;
            if (eventType != EventType.Repaint && eventType != EventType.MouseDown)
                return;
            if (global::Core.Debugging.PlayerPrefSerializedValue<bool, int>.__f_m_value(a_prefs.SpecificStartTime))
            {
                // approx: PlayerPrefValue<int> implicit conversions are inlined natively as reads of m_value
                int month = global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.SpecificMonth);
                int year = global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.SpecificYear);
                int days = (year - 1) * a_data.DaysOfTheWeek.Length * a_data.SeasonsPerYear.Length * a_data.MonthsPerSeason
                    + (month - 1) * a_data.DaysOfTheWeek.Length;
                days = days * a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay * a_data.WeeksPerMonth;
                global::Core.Calendar.CalendarTime time = default(global::Core.Calendar.CalendarTime);
                time.TotalTimeInSeconds = (double)days;
                time.Refresh(a_data);
                a_time = time;
            }
            float monthWidth = a_rect.width / (float)global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow);
            int monthsToDisplay = global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.MonthsToDisplay);
            if (monthsToDisplay <= 0)
                monthsToDisplay = a_data.SeasonsPerYear.Length * a_data.MonthsPerSeason;
            int rows = Mathf.CeilToInt((float)monthsToDisplay / (float)global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow));
            float indent = global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_INDENT();
            float daySize = (monthWidth - (indent + indent)) / (float)a_data.DaysOfTheWeek.Length;
            float monthHeight = (float)a_data.WeeksPerMonth * daySize + (indent + indent) + global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.__f_MONTH_HEADER_SIZE();
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow); column++)
                {
                    int index = row * global::Core.Debugging.PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow) + column;
                    if (index >= monthsToDisplay)
                        continue;
                    int monthIndex = index + a_time.CalendarMonth;
                    int drawMonth = monthIndex < 12 ? monthIndex : monthIndex - 12;
                    int drawYear = monthIndex < 12 ? a_time.CalendarYear : a_time.CalendarYear + 1;
                    Rect monthRect = new Rect((float)column * monthWidth + a_rect.x, (float)row * monthHeight + a_rect.y, monthWidth, monthHeight);
                    global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.DrawMonth(monthRect, a_agenda, a_data, drawYear, drawMonth, ref a_selectedDay);
                }
            }
        }

        // ================================================================ AgendaDebugWindow

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugWindow", "Draw")]
        public static void AgendaDebugWindow_Draw(global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            // approx: inlined accessors of the active world's agenda (GameModeData.Instance.m_activeWorldData.m_agenda)
            global::Core.Calendar.Agenda.AgendaSO agenda = global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_worldInstanceData).m_agenda;
            global::Core.Calendar.CalendarData data = SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_data;
            GUILayout.BeginVertical("box", new GUILayoutOption[] { GUILayout.Width(400f) });
            if (GUILayout.Button("Blat and Reload", Array.Empty<GUILayoutOption>()) || global::Core.Debugging.UI.DebugGUILayout.TryLayoutHit())
            {
                global::Core.Sim.Systems.Agenda.AgendaSystem_Host host = global::Core.Sim.Systems.Agenda.IAgendaSystem.Get as global::Core.Sim.Systems.Agenda.AgendaSystem_Host;
                if (host != null)
                    host.Regenerate(true);
            }
            if (GUILayout.Button("Jump To Today", Array.Empty<GUILayoutOption>()) || global::Core.Debugging.UI.DebugGUILayout.TryLayoutHit())
                global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_selectedDay(self) = SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_time.DayCount;
            if (global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self) == null)
                global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self) = new global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.AgendaDrawPrefs("AgendaDebugDraw.Runtime.");
            global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.DrawAgendaPrefs(ref global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self), agenda, data);
            GUILayout.EndVertical();
            float height = global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.GetAgendaHeight((float)Screen.width, global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self), data);
            Rect rect = GUILayoutUtility.GetRect(a_windowWidth, a_windowWidth, height, height); // approx: inlined (DoGetRect with GUIStyle.none)
            float timetableWidth = a_windowWidth * 0.25f;
            float agendaWidth = a_windowWidth * 0.75f;
            Rect agendaRect = new Rect(rect.x, rect.y, agendaWidth, rect.height);
            global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.DrawAgenda(agendaRect, global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self), agenda, data,
                SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_time, ref global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_selectedDay(self));
            Rect timetableRect = new Rect(a_windowWidth * 0.75f + rect.x, rect.y, timetableWidth, a_windowHeight - rect.y);
            global::Core.Calendar.Agenda.Debugging.AgendaDebugDraw.DrawDailyTimetable(timetableRect, global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_prefs(self), agenda, data,
                global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow.__f_m_selectedDay(self));
        }

        // ================================================================ AgendaEventsDebugWindow

        [Restores("Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow", "Draw")]
        public static void AgendaEventsDebugWindow_Draw(global::Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            // approx: inlined accessors of the active world's agenda (GameModeData.Instance.m_activeWorldData.m_agenda)
            global::Core.GameData.GameDataManager gdm = SingletonManager<global::Core.GameData.GameDataManager>.Instance;
            global::Core.Level.WorldData world = global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(gdm.m_worldInstanceData);
            if (!(world.m_agenda != null))
                return;
            global::Core.Calendar.Agenda.AgendaSO agenda = world.m_agenda;
            global::Core.Sim.Systems.Agenda.AgendaSystem_Host host = global::Core.Sim.Systems.Agenda.IAgendaSystem.Get as global::Core.Sim.Systems.Agenda.AgendaSystem_Host;
            if (host == null)
                return;
            GUILayout.BeginVertical(new GUILayoutOption[] { GUILayout.Width(global::Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow.__f_m_columnWidth(self)) });
            global::Core.Calendar.Agenda.AgendaSO.EventRule[] rules = agenda.EventRules;
            for (int i = 0; i < rules.Length; i++)
            {
                global::Core.Calendar.Agenda.AgendaSO.EventRule rule = rules[i];
                global::Core.Calendar.Agenda.AgendaItem? active = host.GetActiveItemForRule(rule);
                bool isActive = active.HasValue;
                string text = (isActive ? "Stop" : "Start") + " " + rule.Event.name;
                if (GUILayout.Button(text, Array.Empty<GUILayoutOption>()) || global::Core.Debugging.UI.DebugGUILayout.TryLayoutHit())
                {
                    if (isActive)
                    {
                        global::Core.Calendar.Agenda.AgendaItem item = active.GetValueOrDefault();
                        host.EndEvent(ref item);
                    }
                    else
                    {
                        host.AddEvent(rule, SingletonManager<global::Core.Calendar.CalendarManager>.Instance.m_time);
                    }
                }
            }
            GUILayout.EndVertical();
        }
    }
}
