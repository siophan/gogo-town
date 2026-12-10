using System;
using System.Collections.Generic;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Sim.Systems.Agenda;
using Core.UI;
using Core.UI.Components;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Calendar;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: UIV_AgendaItem.txt, UIV_CalendarTab.txt, UIV_CalendarTabItem.txt, UIV_HeadingPanel.txt,
    // UIV_SchedulePanel.txt, UIV_TimeLabel.txt (objdis 0x18070bf30 .. 0x18070e8b0).
    public static class R9PhoneInfoCalendar
    {
        const string NS = "Core.UI.Menus.Phone.AppMenus.Calendar.";
        const string AGENDA = NS + "UIV_AgendaItem";
        const string TAB = NS + "UIV_CalendarTab";
        const string TABITEM = NS + "UIV_CalendarTabItem";
        const string HEADING = NS + "UIV_HeadingPanel";
        const string SCHED = NS + "UIV_SchedulePanel";
        const string TIMELABEL = NS + "UIV_TimeLabel";

        // Inlined LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None).
        static void SetText(LocalizedTextComponent a_label, LocalizedString a_text)
        {
            a_label.m_ownerIdentifier = ELocalPlayerId.None;
            a_label.m_text.Set(a_text);
            a_label.RefreshText();
        }

        // ---------------------------------------------------------------- UIV_AgendaItem

        [Restores(AGENDA, "Set")]
        public static void Agenda_Set(UIV_AgendaItem self, AgendaUtils.AgendaDisplayItem a_item)
        {
            AgendaEventSO agendaEvent = a_item.Item.Event;
            self.m_bg.color = agendaEvent.Category.Colour;
            self.m_timeLabel.text = a_item.ClampedStart.ShortTODString + " - " + a_item.ClampedEnd.ShortTODString;
            SetText(self.m_titleLabel, agendaEvent.VisibleDisplayName);
            SetText(self.m_descriptionLabel, agendaEvent.VisibleDisplayDescription);

            TextMeshProUGUI label = self.m_descriptionLabel.Label;
            float preferredHeight = label.GetPreferredValues().y; // approx: inlined TMP_Text.GetPreferredValues (same statements: dirty flags, GetPreferredWidth, GetPreferredHeight, dirty flags)
            RectTransform rectTransform = self.m_descriptionLabel.transform as RectTransform;
            GameObject descriptionObject = self.m_descriptionLabel.gameObject;
            descriptionObject.SetActive(rectTransform.rect.height >= preferredHeight);
        }

        [Restores(AGENDA, ".ctor")]
        public static void Agenda_Ctor(UIV_AgendaItem self)
        {
        }

        // ---------------------------------------------------------------- UIV_CalendarTabItem / UIV_TimeLabel

        [Restores(TABITEM, "Set")]
        public static void TabItem_Set(UIV_CalendarTabItem self, AgendaCategorySO a_category, int a_quantity)
        {
            self.m_image.color = a_category.Colour;
        }

        [Restores(TABITEM, ".ctor")]
        public static void TabItem_Ctor(UIV_CalendarTabItem self)
        {
        }

        [Restores(TIMELABEL, "Set")]
        public static void TimeLabel_Set(UIV_TimeLabel self, string a_time)
        {
            self.m_label.text = a_time;
        }

        [Restores(TIMELABEL, ".ctor")]
        public static void TimeLabel_Ctor(UIV_TimeLabel self)
        {
        }

        // ---------------------------------------------------------------- UIV_HeadingPanel

        [Restores(HEADING, "Minimise")]
        public static void Heading_Minimise(UIV_HeadingPanel self, bool a_snap)
        {
            if (!a_snap)
            {
                self.RectTransform.DOAnchorPosY(80f, 0.3f, false);
                return;
            }
            self.RectTransform.anchoredPosition = new Vector2(0f, 80f);
        }

        [Restores(HEADING, "Maximise")]
        public static void Heading_Maximise(UIV_HeadingPanel self, bool a_snap)
        {
            if (!a_snap)
            {
                self.RectTransform.DOAnchorPosY(0f, 0.3f, false);
                return;
            }
            self.RectTransform.anchoredPosition = new Vector2(0f, 0f);
        }

        [Restores(HEADING, ".ctor")]
        public static void Heading_Ctor(UIV_HeadingPanel self)
        {
        }

        // ---------------------------------------------------------------- UIV_CalendarTab

        [Restores(TAB, "CreateInternal")]
        public static void Tab_CreateInternal(UIV_CalendarTab self)
        {
            // Native calls UIVisualBase.CreateInternal directly; UIV_ButtonWrapper does not override slot 30, so the
            // generated base call resolves to that same (restored) method.
            self.__base_CreateInternal();
            if (self.m_weatherImagesSetUp) return;
            self.m_pooledWeatherImages.Push(self.m_weatherImage);
            self.m_weatherImage.enabled = false;
        }

        [Restores(TAB, "SetDay")]
        public static void Tab_SetDay(UIV_CalendarTab self, UIMenu_PhoneApp_Calendar a_app, int a_dayCount)
        {
            self.App = a_app;
            self.DayCount = a_dayCount;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            CalendarTime time = default;
            time.TotalTimeInSeconds = data.SecondsPerMinute * data.MinutesPerHour * data.HoursPerDay * a_dayCount;
            time.Refresh(data);
            self.Time = time;
            self.m_label.text = LocalizationUtils.FormatDay(self.Time.DayCount);
            self.BuildItems();
            self.Refresh();
        }

        [Restores(TAB, "Refresh")]
        public static void Tab_Refresh(UIV_CalendarTab self)
        {
            self.ReturnWeatherImages();
            IAgendaSystem agenda = IAgendaSystem.Get;
            self.m_today.SetActive(self.DayCount == SingletonManager<CalendarManager>.Instance.m_time.DayCount);
            using (ThreadSafeListPool<AgendaEvent_Weather>.Get(out List<AgendaEvent_Weather> events))
            {
                if (agenda.GetEventsOfTypeOnDay(self.Time, ref events))
                {
                    foreach (AgendaEvent_Weather weatherEvent in events)
                        self.GetWeatherImage().Load(weatherEvent.IconSprite);
                }
                else
                {
                    self.GetWeatherImage().SetImage(self.m_defaultWeatherSprite, true);
                }
            }
        }

        [Restores(TAB, "RefreshToggleState")]
        public static void Tab_RefreshToggleState(UIV_CalendarTab self)
        {
            self.__base_RefreshToggleState();
            if (!self.m_toggled)
            {
                self.m_shadows.SetActive(false);
                return;
            }
            self.transform.SetAsLastSibling();
            self.m_shadows.SetActive(true);
        }

        [Restores(TAB, "BuildItems")]
        public static void Tab_BuildItems(UIV_CalendarTab self)
        {
            self.m_parent.ReturnAllChildren(self.m_tabItemPrefab, ref self.m_tabItems);
            AgendaUtils.AgendaDisplay display = self.App.m_agendaDisplay[self.DayCount];
            foreach (KeyValuePair<AgendaCategorySO, int> pair in display.CategoryTally)
            {
                UIV_CalendarTabItem item = self.m_parent.CreatePooledChild(self.m_tabItemPrefab, self.m_tabItemContainer);
                item.m_image.color = pair.Key.Colour; // inlined UIV_CalendarTabItem.Set
                self.m_tabItems.Add(item);
            }
            UILayoutHelper.AlignVertically(self.m_tabItemContainer, 0f, 0f, false, true);
        }

        [Restores(TAB, "ReturnWeatherImages")]
        public static void Tab_ReturnWeatherImages(UIV_CalendarTab self)
        {
            foreach (UIC_AddressableImage image in self.m_weatherImages)
            {
                self.m_pooledWeatherImages.Push(image);
                image.enabled = false;
            }
            self.m_weatherImages.Clear();
        }

        [Restores(TAB, "GetWeatherImage")]
        public static UIC_AddressableImage Tab_GetWeatherImage(UIV_CalendarTab self)
        {
            UIC_AddressableImage image;
            if (self.m_pooledWeatherImages.Count > 0)
            {
                image = self.m_pooledWeatherImages.Pop();
            }
            else
            {
                UIC_AddressableImage prefab = self.m_weatherImage;
                image = UnityEngine.Object.Instantiate(prefab, prefab.transform.parent);
            }
            image.enabled = true;
            self.m_weatherImages.Add(image);
            return image;
        }

        [Restores(TAB, ".ctor")]
        public static void Tab_Ctor(UIV_CalendarTab self)
        {
            self.m_tabItems = new List<UIV_CalendarTabItem>();
            self.m_pooledWeatherImages = new Stack<UIC_AddressableImage>();
            self.m_weatherImages = new List<UIC_AddressableImage>();
        }

        // ---------------------------------------------------------------- UIV_SchedulePanel

        [Restores(SCHED, "get_PhoneApp")]
        public static UIMenu_PhoneApp_Calendar Sched_get_PhoneApp(UIV_SchedulePanel self)
        {
            return self.m_parent as UIMenu_PhoneApp_Calendar;
        }

        [Restores(SCHED, "OnDeactivateInternal")]
        public static void Sched_OnDeactivateInternal(UIV_SchedulePanel self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None) // inlined base
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.m_prompt.SetActive(false);
        }

        [Restores(SCHED, "RegisterEventsInternal")]
        public static void Sched_RegisterEventsInternal(UIV_SchedulePanel self)
        {
            self.m_rightButton.OnSubmitted.AddListener(new Action(self.EVENT_OnRightButton));
        }

        [Restores(SCHED, "DeregisterEventsInternal")]
        public static void Sched_DeregisterEventsInternal(UIV_SchedulePanel self)
        {
            self.m_rightButton.OnSubmitted.RemoveListener(new Action(self.EVENT_OnRightButton));
        }

        [Restores(SCHED, "SetMode")]
        public static void Sched_SetMode(UIV_SchedulePanel self, UIV_SchedulePanel.EMode a_mode)
        {
            UIV_SchedulePanel.EMode previous = self.m_mode;
            self.m_mode = a_mode;
            if (a_mode == UIV_SchedulePanel.EMode.Idle) self.m_rightButton.Activate(true);
            else self.m_rightButton.Deactivate(true);
            self.m_prompt.SetActive(self.m_rightButton.m_active == UIBehaviour.ETransitioningState.True);
            switch (previous)
            {
                case UIV_SchedulePanel.EMode.Off:
                case UIV_SchedulePanel.EMode.Idle:
                case UIV_SchedulePanel.EMode.Schedule:
                    break;
                case UIV_SchedulePanel.EMode.List:
                    self.m_scrollRect.gameObject.SetActive(false); // inlined ExitList
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(SCHED, "RefreshButtonState")]
        public static void Sched_RefreshButtonState(UIV_SchedulePanel self, int a_day)
        {
            self.SetMode(UIV_SchedulePanel.EMode.Off);
        }

        [Restores(SCHED, "GetChallengeLabel")]
        public static LocalizedString Sched_GetChallengeLabel(UIV_SchedulePanel self, int a_day)
        {
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            if (a_day == calendar.m_time.DayCount) return new LocalizedString("UI/Date/Today");
            if (a_day == calendar.m_time.DayCount + 1) return new LocalizedString("UI/Date/Tomorrow");
            int days = a_day - calendar.m_time.DayCount;
            LocalizedString label = new LocalizedString("UI/Date/InXDays");
            label.ClearParameters();
            label.SetParameter("VALUE", days.ToString());
            return label;
        }

        [Restores(SCHED, "TryBack")]
        public static bool Sched_TryBack(UIV_SchedulePanel self)
        {
            if (!self.m_isMaximised) return false;
            switch (self.m_mode)
            {
                case UIV_SchedulePanel.EMode.Schedule:
                    self.EnterList(); // inlined ExitSchedule
                    return true;
                case UIV_SchedulePanel.EMode.List:
                    self.m_scrollRect.gameObject.SetActive(false); // inlined ExitList
                    self.OnEndSchedule?.Invoke(false);
                    return true;
                default:
                    return false;
            }
        }

        [Restores(SCHED, "Minimise")]
        public static void Sched_Minimise(UIV_SchedulePanel self, bool a_snap)
        {
            self.m_isMaximised = false;
            if (!a_snap) self.RectTransform.DOAnchorPosY(-100f, 0.3f, false);
            else self.RectTransform.anchoredPosition = new Vector2(0f, -100f);
            self.RefreshButtonState(self.PhoneApp.CurrentDisplayDay); // inlined natively
        }

        [Restores(SCHED, "Maximise")]
        public static void Sched_Maximise(UIV_SchedulePanel self, bool a_snap)
        {
            self.m_isMaximised = true;
            RectTransform rectTransform = self.RectTransform;
            if (!a_snap)
            {
                rectTransform.DOAnchorPosY(0f, 0.3f, false).OnComplete(new TweenCallback(self.EnterList));
            }
            else
            {
                rectTransform.anchoredPosition = new Vector2(0f, 0f);
                self.EnterList();
            }
            self.EnterList(); // native calls it again on both paths
        }

        [Restores(SCHED, "EVENT_OnRightButton")]
        public static void Sched_EVENT_OnRightButton(UIV_SchedulePanel self)
        {
            if (self.m_mode == UIV_SchedulePanel.EMode.Off) return;
            self.AutoScheduleFirst();
        }

        [Restores(SCHED, "ClearList")]
        public static void Sched_ClearList(UIV_SchedulePanel self)
        {
            self.PhoneApp.Phone.m_stylePrefabManager.Return(ref self.m_listItems);
        }

        [Restores(SCHED, "EnterList")]
        public static void Sched_EnterList(UIV_SchedulePanel self)
        {
            self.SetMode(UIV_SchedulePanel.EMode.List);
            self.m_scrollRect.gameObject.SetActive(true);
            self.PhoneApp.Phone.m_stylePrefabManager.Return(ref self.m_listItems); // inlined ClearList
            self.m_events.Clear();
            if (!(IAgendaSystem.Get is AgendaSystem_Host)) return;
            // Native (0x18070e227..0x18070e36c): List.Clear on [this+0xC8], the AgendaSystem_Host type check, then
            // GetEnumerator on the same [this+0xC8]; no call receives the list in between, and no method of the type
            // adds to it (only Clear, enumerate, get_Item and the ctor touch +0xC8).
            foreach (AgendaEventSO agendaEvent in self.m_events)
            {
                UIMenu_PhoneApp_Calendar app = (UIMenu_PhoneApp_Calendar)self.m_parent; // inlined PhoneApp
                UIV_LabelButton button = app.Phone.m_stylePrefabManager.Get<UIV_LabelButton>(self.m_scrollRect.content);
                button.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnButtonSubmitted));
                self.m_listItems.Add(button);
                button.SetLabel(agendaEvent.VisibleDisplayName);
            }
        }

        [Restores(SCHED, "AutoScheduleFirst")]
        public static void Sched_AutoScheduleFirst(UIV_SchedulePanel self)
        {
            AgendaSystem_Host host = IAgendaSystem.Get as AgendaSystem_Host;
            if (host == null) return;
            self.m_events.Clear();
            // Native: Clear on [this+0xC8] is immediately followed by GetEnumerator on the same field (see EnterList).
            foreach (AgendaEventSO agendaEvent in self.m_events)
            {
                if (!host.AddEventAtTime(agendaEvent, self.PhoneApp.CurrentDisplayTime)) continue;
                self.OnEndSchedule?.Invoke(true);
                break;
            }
        }

        [Restores(SCHED, "EVENT_OnButtonSubmitted")]
        public static void Sched_EVENT_OnButtonSubmitted(UIV_SchedulePanel self, UIV_ButtonWrapper a_obj)
        {
            for (int i = 0; i < self.m_listItems.Count; i++)
            {
                if (self.m_listItems[i] != a_obj) continue;
                self.EnterSchedule(self.m_events[i]);
                return;
            }
        }

        [Restores(SCHED, "ExitList")]
        public static void Sched_ExitList(UIV_SchedulePanel self)
        {
            self.m_scrollRect.gameObject.SetActive(false);
        }

        [Restores(SCHED, "EnterSchedule")]
        public static void Sched_EnterSchedule(UIV_SchedulePanel self, AgendaEventSO a_event)
        {
            self.m_scrollRect.gameObject.SetActive(false); // inlined ExitList
            if (IAgendaSystem.Get is AgendaSystem_Host host)
            {
                UIMenu_PhoneApp_Calendar app = (UIMenu_PhoneApp_Calendar)self.m_parent; // inlined PhoneApp
                if (host.AddEventAtTime(a_event, app.CurrentDisplayTime))
                {
                    self.OnEndSchedule?.Invoke(true);
                    return;
                }
            }
            self.EnterList();
        }

        [Restores(SCHED, "ExitSchedule")]
        public static void Sched_ExitSchedule(UIV_SchedulePanel self)
        {
            self.EnterList();
        }

        [Restores(SCHED, ".ctor")]
        public static void Sched_Ctor(UIV_SchedulePanel self)
        {
            self.OnBeginSchedule = new Callback();
            self.OnEndSchedule = new Callback<bool>();
            self.m_listItems = new List<UIV_LabelButton>();
            self.m_events = new List<AgendaEventSO>();
        }
    }
}
