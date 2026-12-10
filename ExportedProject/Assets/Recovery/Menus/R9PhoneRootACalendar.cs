using System;
using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Managers;
using Core.UI;
using Core.UI.Groups;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Calendar;
using Core.UI.Visuals.Buttons;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Calendar.txt (objdis 0x1806b3c70..0x1806b6700).
    public static class R9PhoneRootACalendar
    {
        const string CA = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Calendar";

        [Restores(CA, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Calendar self)
        {
            self.m_tabs = new List<UIV_CalendarTab>();
            self.m_timeLabels = new List<UIV_TimeLabel>();
            self.m_agendaItems = new List<UIV_AgendaItem>();
            self.m_toggleGroup = new UI_ToggleGroup();
            self.m_agendaDisplay = new Dictionary<int, AgendaUtils.AgendaDisplay>();
        }

        // inlined everywhere natively: a CalendarTime at 00:00 of the given day index
        static CalendarTime DayTime(CalendarData a_data, int a_dayIndex)
        {
            CalendarTime time = default;
            time.TotalTimeInSeconds = a_dayIndex * a_data.SecondsPerMinute * a_data.MinutesPerHour * a_data.HoursPerDay;
            time.Refresh(a_data);
            return time;
        }

        [Restores(CA, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_Calendar self)
        {
            // inlined UIV_SchedulePanel.TryBack
            UIV_SchedulePanel panel = self.m_schedulePanel;
            if (!panel.m_isMaximised) return true;
            switch (panel.m_mode)
            {
                case UIV_SchedulePanel.EMode.Schedule:
                    panel.EnterList();
                    return false;
                case UIV_SchedulePanel.EMode.List:
                    panel.m_scrollRect.gameObject.SetActive(false);
                    panel.OnEndSchedule?.Invoke(false);
                    return false;
                default:
                    return true;
            }
        }

        [Restores(CA, "get_CurrentDisplayTime")]
        public static CalendarTime get_CurrentDisplayTime(UIMenu_PhoneApp_Calendar self)
        {
            return self.m_tabs[self.m_toggleGroup.m_currentIndex].Time;
        }

        [Restores(CA, "get_CurrentDisplayDay")]
        public static int get_CurrentDisplayDay(UIMenu_PhoneApp_Calendar self)
        {
            return self.m_tabs[self.m_toggleGroup.m_currentIndex].DayCount;
        }

        [Restores(CA, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Calendar self)
        {
            self.__base_CreateInternal();
            self.m_tabContainer.GetComponentsInChildren(false, self.m_tabs);
            UILayoutHelper.AlignHorizontally(self.m_tabContainer, 0f, 0f, true, false);
            self.m_toggleGroup.Set(self.m_tabs);
            float perHour = self.m_timeLabelContainer.rect.height / 24f;
            for (int i = 0; i < 25; i++)
            {
                UIV_TimeLabel label = self.CreatePooledChild(self.m_timeLabelPrefab, self.m_timeLabelContainer);
                self.m_timeLabels.Add(label);
                label.m_label.text = string.Format("{0:00}:00", i); // inlined UIV_TimeLabel.Set
                label.RectTransform.anchoredPosition = new Vector2(0f, -(i * perHour));
            }
        }

        [Restores(CA, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Calendar self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            // inlined UIV_HeadingPanel.Maximise(true)
            self.m_headingPanel.RectTransform.anchoredPosition = new Vector2(0f, 0f);
            // inlined UIV_SchedulePanel.Minimise(true)
            UIV_SchedulePanel panel = self.m_schedulePanel;
            panel.m_isMaximised = false;
            panel.RectTransform.anchoredPosition = new Vector2(0f, -100f);
            _ = panel.PhoneApp.CurrentDisplayDay;
            panel.SetMode(UIV_SchedulePanel.EMode.Off);
            self.Refresh();
            self.GenerateAgendaForDay(self.m_tabs[0].DayCount);
        }

        [Restores(CA, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Calendar self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_agendaDisplay.Clear();
        }

        [Restores(CA, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Calendar self)
        {
            self.__base_RegisterEventsInternal();
            self.m_toggleGroup.OnChanged.AddListener(self.EVENT_OnTabChanged);
            self.m_schedulePanel.OnBeginSchedule.AddListener(self.EVENT_OnBeginSchedule);
            self.m_schedulePanel.OnEndSchedule.AddListener(self.EVENT_OnEndSchedule);
            self.m_leftButton.OnSubmitted.AddListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.AddListener(self.EVENT_OnRight);
        }

        [Restores(CA, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Calendar self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_toggleGroup.OnChanged.RemoveListener(self.EVENT_OnTabChanged);
            self.m_schedulePanel.OnBeginSchedule.RemoveListener(self.EVENT_OnBeginSchedule);
            self.m_schedulePanel.OnEndSchedule.RemoveListener(self.EVENT_OnEndSchedule);
            self.m_leftButton.OnSubmitted.RemoveListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.RemoveListener(self.EVENT_OnRight);
        }

        [Restores(CA, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIMenu_PhoneApp_Calendar self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            float perMinute = self.m_timeLabelContainer.rect.height / (data.MinutesPerHour * data.HoursPerDay);
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            CalendarData d = SingletonManager<CalendarManager>.Instance.m_data;
            // inlined CalendarTime.GetDayProgressInMinutes
            double dayStart = time.DayCount * d.SecondsPerMinute * d.MinutesPerHour * d.HoursPerDay;
            int minutes = Mathf.FloorToInt((float)(time.TotalTimeInSeconds - dayStart) / d.SecondsPerMinute);
            self.m_timeMarker.anchoredPosition = new Vector2(0f, -(minutes * perMinute));
        }

        [Restores(CA, "EVENT_OnTabChanged")]
        public static void EVENT_OnTabChanged(UIMenu_PhoneApp_Calendar self, int a_index)
        {
            self.GenerateAgendaForDay(self.m_tabs[a_index].DayCount);
        }

        [Restores(CA, "EVENT_OnLeft")]
        public static void EVENT_OnLeft(UIMenu_PhoneApp_Calendar self)
        {
            self.TryChangeDay(self.CurrentDisplayDay - 1);
        }

        [Restores(CA, "EVENT_OnRight")]
        public static void EVENT_OnRight(UIMenu_PhoneApp_Calendar self)
        {
            self.TryChangeDay(self.CurrentDisplayDay + 1);
        }

        [Restores(CA, "TryChangeDay")]
        public static void TryChangeDay(UIMenu_PhoneApp_Calendar self, int a_day)
        {
            int min = self.m_tabs[0].DayCount - 1;
            UIV_CalendarTab last = self.m_tabs[self.m_tabs.Count - 1];
            if (a_day < min) a_day = min;
            else
            {
                int max = last.DayCount + 1;
                if (a_day > max) a_day = max;
            }
            if (a_day != self.CurrentDisplayDay) self.GenerateAgendaForDay(a_day);
        }

        [Restores(CA, "Refresh")]
        public static void Refresh(UIMenu_PhoneApp_Calendar self)
        {
            CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            int today = now.DayCount;
            for (int i = 0; i < self.m_tabs.Count; i++)
            {
                CalendarTime time = DayTime(data, today + i);
                // inlined AgendaUtils.GetPrintableAgenda(time, false)
                AgendaUtils.AgendaDisplay display = new AgendaUtils.AgendaDisplay(SingletonManager<CalendarManager>.Instance.m_data, time, false);
                self.m_agendaDisplay[today + i] = display;
                self.m_tabs[i].SetDay(self, today + i);
            }
        }

        [Restores(CA, "GenerateAgendaForDay")]
        public static void GenerateAgendaForDay(UIMenu_PhoneApp_Calendar self, int a_dayIndex)
        {
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            self.ReturnAllChildren(self.m_agendaItemPrefab, ref self.m_agendaItems);
            CalendarTime time = DayTime(data, a_dayIndex);
            if (!self.m_agendaDisplay.TryGetValue(a_dayIndex, out AgendaUtils.AgendaDisplay display))
            {
                display = new AgendaUtils.AgendaDisplay(SingletonManager<CalendarManager>.Instance.m_data, time, false);
                self.m_agendaDisplay[a_dayIndex] = display;
            }
            Rect rect = self.m_agendaItemContainer.rect;
            float sizePerMinute = rect.height / (data.MinutesPerHour * data.HoursPerDay);
            float columnWidth = rect.width / display.Columns.Count;
            for (int c = 0; c < display.Columns.Count; c++)
            {
                AgendaUtils.AgendaDisplayColumn column = display.Columns[c];
                for (int i = 0; i < column.Items.Count; i++)
                {
                    AgendaUtils.AgendaDisplayItem item = column.Items[i];
                    (float, float) size = item.GetSize(data, sizePerMinute);
                    UIV_AgendaItem visual = self.CreatePooledChild(self.m_agendaItemPrefab, self.m_agendaItemContainer);
                    visual.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.Item2 - size.Item1); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
                    visual.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, columnWidth);
                    visual.RectTransform.anchoredPosition = new Vector2(c * columnWidth, -size.Item1);
                    visual.Set(item);
                    self.m_agendaItems.Add(visual);
                }
            }
            self.m_timeMarker.gameObject.SetActive(time.DayCount == SingletonManager<CalendarManager>.Instance.m_time.DayCount);
            self.m_schedulePanel.SetMode(UIV_SchedulePanel.EMode.Off);
            // inlined GetIndex(time.DayCount)
            int day = time.DayCount;
            int index = -1;
            for (int i = 0; i < self.m_tabs.Count; i++)
            {
                if (self.m_tabs[i].DayCount == day) { index = i; break; }
            }
            if (index > 0) self.m_leftButton.Activate(true);
            else self.m_leftButton.Deactivate(true);
            if (index < self.m_tabs.Count - 1) self.m_rightButton.Activate(true);
            else self.m_rightButton.Deactivate(true);
            // inlined UI_ToggleGroup.Select(index, false)
            UI_ToggleGroup group = self.m_toggleGroup;
            if (index != group.m_currentIndex)
            {
                if (group.m_currentIndex >= 0 && group.m_currentIndex < group.m_buttonList.Count)
                {
                    UIV_ButtonWrapper old = group.m_buttonList[group.m_currentIndex];
                    old.m_toggled = false;
                    old.RefreshToggleState();
                }
                group.m_currentIndex = index;
                UIV_ButtonWrapper current = group.m_buttonList[index];
                current.m_toggled = true;
                current.RefreshToggleState();
            }
        }

        [Restores(CA, "GetIndex")]
        public static int GetIndex(UIMenu_PhoneApp_Calendar self, int a_dayCount)
        {
            for (int i = 0; i < self.m_tabs.Count; i++)
            {
                if (self.m_tabs[i].DayCount == a_dayCount) return i;
            }
            return -1;
        }

        [Restores(CA, "EVENT_OnBeginSchedule")]
        public static void EVENT_OnBeginSchedule(UIMenu_PhoneApp_Calendar self)
        {
            // inlined UIV_HeadingPanel.Minimise(false)
            self.m_headingPanel.RectTransform.DOAnchorPosY(80f, 0.3f, false);
            // inlined UIV_SchedulePanel.Maximise(false)
            UIV_SchedulePanel panel = self.m_schedulePanel;
            panel.m_isMaximised = true;
            panel.RectTransform.DOAnchorPosY(0f, 0.3f, false).OnComplete(panel.EnterList); // approx: inlined TweenSettingsExtensions.OnComplete
            panel.EnterList();
        }

        [Restores(CA, "EVENT_OnEndSchedule")]
        public static void EVENT_OnEndSchedule(UIMenu_PhoneApp_Calendar self, bool a_agendaChanged)
        {
            // inlined UIV_HeadingPanel.Maximise(false)
            self.m_headingPanel.RectTransform.DOAnchorPosY(0f, 0.3f, false);
            // inlined UIV_SchedulePanel.Minimise(false)
            UIV_SchedulePanel panel = self.m_schedulePanel;
            panel.m_isMaximised = false;
            panel.RectTransform.DOAnchorPosY(-100f, 0.3f, false);
            _ = panel.PhoneApp.CurrentDisplayDay;
            panel.SetMode(UIV_SchedulePanel.EMode.Off);
            if (!a_agendaChanged) return;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            UIV_CalendarTab tab = self.m_tabs[self.m_toggleGroup.m_currentIndex];
            CalendarTime time = DayTime(data, tab.DayCount);
            AgendaUtils.AgendaDisplay display = new AgendaUtils.AgendaDisplay(SingletonManager<CalendarManager>.Instance.m_data, time, false);
            self.m_agendaDisplay[tab.DayCount] = display;
            self.GenerateAgendaForDay(tab.DayCount);
            tab.BuildItems();
            self.RefreshScheduleState();
        }

        [Restores(CA, "RefreshScheduleState")]
        public static void RefreshScheduleState(UIMenu_PhoneApp_Calendar self)
        {
            foreach (UIV_CalendarTab tab in self.m_tabs) tab.Refresh();
        }
    }
}
