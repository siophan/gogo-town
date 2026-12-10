using System;
using System.Collections.Generic;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Feelings;
using Core.GameData;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.TouristTracker;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Data = Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerElement.Data;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_TouristTracker.txt (objdis 0x1806ce310 EVENT_OnScrollChanged, SetCurrentDay, BuildFeed,
    // 0x1806cef20 Align). Fields: m_heading +232, m_trackerTable +240, m_scrollSelectorPrefab +248,
    // m_scrollSelectorTransform +256, m_scrollRect +264, m_scrollToSelection +272, m_currentActiveSelector +280,
    // m_selectors +288, m_data +296, m_dataList +304, m_pool +312, m_startDay +320, m_negativeOnly +324.
    // TryBack is already restored (RestoredPhoneBackNavigationCodex).
    public static class R9PhoneRootBTourist
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TouristTracker";

        [Restores(T, ".cctor")]
        public static void Cctor()
        {
            UIMenu_PhoneApp_TouristTracker.s_scrollPositions = new Dictionary<int, float>();
        }

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_TouristTracker self)
        {
            self.m_selectors = new Dictionary<int, UIV_ButtonWrapper>();
            self.m_data = new Dictionary<int, List<Data>>();
            self.m_dataList = new List<Data>();
            self.m_pool = new Stack<Data>();
        }

        [Restores(T, "get_Data")]
        public static GameData_Feelings get_Data(UIMenu_PhoneApp_TouristTracker self) =>
            SingletonManager<GameDataManager>.Instance.GetData<GameData_Feelings>();

        [Restores(T, "get_EndDay")]
        public static int get_EndDay(UIMenu_PhoneApp_TouristTracker self) =>
            SingletonManager<CalendarManager>.Instance.m_time.DayCount;

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_TouristTracker self)
        {
            self.__base_RegisterEventsInternal();
            self.Data.OnFeelingsUpdated.AddListener(new Action<int, int, FeelingHistory>(self.EVENT_OnFeelingsUpdated));
            self.m_scrollRect.onValueChanged.AddListener(new UnityAction<Vector2>(self.EVENT_OnScrollChanged));
            InputAction toggle = DWC_Input.__f_m_UI_Phone_FeelingsToggle(self.OwnerPlayer.m_actions.InputActions); // UI_Phone.FeelingsToggle inlined
            self.OwnerPlayer.m_actions.AddEventListener(toggle, new PlayerInputActions.InputDelegate(self.INPUT_OnToggle),
                (PlayerInputActions.EEventType)4, true);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_TouristTracker self)
        {
            self.__base_DeregisterEventsInternal();
            self.Data.OnFeelingsUpdated.RemoveListener(new Action<int, int, FeelingHistory>(self.EVENT_OnFeelingsUpdated)); // inlined natively
            self.m_scrollRect.onValueChanged.RemoveListener(new UnityAction<Vector2>(self.EVENT_OnScrollChanged));
            InputAction toggle = DWC_Input.__f_m_UI_Phone_FeelingsToggle(self.OwnerPlayer.m_actions.InputActions); // UI_Phone.FeelingsToggle inlined
            self.OwnerPlayer.m_actions.RemoveEventListener(toggle, new PlayerInputActions.InputDelegate(self.INPUT_OnToggle),
                (PlayerInputActions.EEventType)4, true);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_TouristTracker self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_heading.SetNegativeOnly(self.m_negativeOnly);
            self.BuildFeed();
            self.SetCurrentDay(SingletonManager<CalendarManager>.Instance.m_time.DayCount);
        }

        [Restores(T, "INPUT_OnToggle")]
        public static bool INPUT_OnToggle(UIMenu_PhoneApp_TouristTracker self, InputAction.CallbackContext a_context)
        {
            if (a_context.phase != InputActionPhase.Performed) return false; // inlined natively (performed)
            self.m_negativeOnly = !self.m_negativeOnly;
            self.m_heading.SetNegativeOnly(self.m_negativeOnly);
            self.BuildFeed();
            return true;
        }

        [Restores(T, "Clean")]
        public static void Clean(UIMenu_PhoneApp_TouristTracker self)
        {
            self.m_currentActiveSelector = null;
            foreach (UIV_ButtonWrapper selector in self.m_selectors.Values)
                self.ReturnPooledChild(self.m_scrollSelectorPrefab, selector);
            self.m_selectors.Clear();
            foreach (Data data in self.m_dataList)
                self.m_pool.Push(data);
            self.m_data.Clear();
            self.m_dataList.Clear();
        }

        [Restores(T, "EVENT_OnFeelingsUpdated")]
        public static void EVENT_OnFeelingsUpdated(UIMenu_PhoneApp_TouristTracker self, int a_actorId, int a_day, FeelingHistory a_feelingInfo) { }

        [Restores(T, "EVENT_OnScrollSelect")]
        public static void EVENT_OnScrollSelect(UIMenu_PhoneApp_TouristTracker self, UIV_ButtonWrapper a_obj)
        {
            foreach (KeyValuePair<int, UIV_ButtonWrapper> pair in self.m_selectors)
            {
                if (pair.Value != a_obj) continue;
                if (!self.m_data.TryGetValue(pair.Key, out List<Data> list)) continue;
                int index = self.m_dataList.IndexOf(list[0]);
                if (index != -1)
                    self.m_trackerTable.ScrollToIndex(index);
                return;
            }
        }

        [Restores(T, "EVENT_OnScrollChanged")]
        public static void EVENT_OnScrollChanged(UIMenu_PhoneApp_TouristTracker self, Vector2 a_pos)
        {
            float y = self.m_scrollRect.content.anchoredPosition.y;
            int day = SingletonManager<CalendarManager>.Instance.m_time.DayCount;
            for (int i = SingletonManager<CalendarManager>.Instance.m_time.DayCount; i >= self.m_startDay; i--)
            {
                if (!UIMenu_PhoneApp_TouristTracker.s_scrollPositions.TryGetValue(i, out float position)) continue;
                if (position >= y) break;
                day = i;
            }
            self.SetCurrentDay(day);
        }

        [Restores(T, "SetCurrentDay")]
        public static void SetCurrentDay(UIMenu_PhoneApp_TouristTracker self, int a_day)
        {
            // inlined UIV_TrackerHeading.SetDay
            if (self.m_heading.m_dayIndex != a_day)
            {
                self.m_heading.m_dayIndex = a_day;
                self.m_heading.Refresh();
            }
            if (!self.m_selectors.TryGetValue(a_day, out UIV_ButtonWrapper selector)) return;
            if (selector == self.m_currentActiveSelector) return;
            if (self.m_currentActiveSelector)
            {
                self.m_currentActiveSelector.m_toggled = false;
                self.m_currentActiveSelector.RefreshToggleState();
            }
            self.m_currentActiveSelector = selector;
            self.m_currentActiveSelector.m_toggled = true;
            self.m_currentActiveSelector.RefreshToggleState();
        }

        [Restores(T, "BuildFeed")]
        public static void BuildFeed(UIMenu_PhoneApp_TouristTracker self)
        {
            self.Clean();
            self.m_trackerTable.Clear(false);
            Dictionary<int, List<FeelingHistory>> history = GameData_Feelings.__f_m_feelingHistory(self.Data); // FeelingHistory getter inlined
            int start = SingletonManager<CalendarManager>.Instance.m_time.DayCount - 2;
            self.m_startDay = start >= 0 ? start : 0;
            foreach (KeyValuePair<int, List<FeelingHistory>> pair in history)
            {
                foreach (FeelingHistory feeling in pair.Value)
                {
                    // inlined CalendarTime.SecondsToCalendarTime
                    CalendarTime time = default;
                    time.TotalTimeInSeconds = feeling.Time;
                    time.Refresh(SingletonManager<CalendarManager>.Instance.m_data);
                    int day = time.DayCount;
                    if (day < self.m_startDay) continue;
                    if (time.DayCount > self.EndDay) continue;
                    if (self.m_negativeOnly)
                    {
                        FeelingsDataSource.Feeling resolved = DataSourceValue<FeelingsDataSource.Feeling>.GetOrElse(feeling.Source, null);
                        if (resolved != null && resolved.m_defaultFeeling == FeelingsDataSource.EFeeling.Positive) continue;
                    }
                    self.AddFeeling(day, feeling, false);
                }
            }
            self.Align();
            self.m_trackerTable.SetData(self.m_dataList);
        }

        [Restores(T, "Align")]
        public static void Align(UIMenu_PhoneApp_TouristTracker self)
        {
            UIMenu_PhoneApp_TouristTracker.s_scrollPositions.Clear();
            using (ThreadSafeListPool<int>.Get(out List<int> unusedDays))
            {
                unusedDays.AddRange(self.m_selectors.Keys);
                float position = 0f;
                for (int day = SingletonManager<CalendarManager>.Instance.m_time.DayCount; day >= self.m_startDay; day--)
                {
                    if (!self.m_data.TryGetValue(day, out List<Data> list)) continue;
                    self.m_dataList.AddRange(list);
                    unusedDays.Remove(day);
                    if (!self.m_selectors.TryGetValue(day, out UIV_ButtonWrapper selector))
                    {
                        selector = self.CreatePooledChild(self.m_scrollSelectorPrefab, self.m_scrollSelectorTransform);
                        selector.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnScrollSelect));
                        self.m_selectors.Add(day, selector);
                    }
                    UIMenu_PhoneApp_TouristTracker.s_scrollPositions[day] = Mathf.Abs(position);
                    position -= list.Count * self.m_trackerTable.ItemTransform.rect.height;
                }
                position = Mathf.Abs(position);
                foreach (int day in unusedDays)
                {
                    self.ReturnPooledChild(self.m_scrollSelectorPrefab, self.m_selectors[day]);
                    self.m_selectors.Remove(day);
                }
                foreach (KeyValuePair<int, UIV_ButtonWrapper> pair in self.m_selectors)
                {
                    Vector2 anchored = pair.Value.RectTransform.anchoredPosition;
                    Rect container = self.m_scrollSelectorTransform.rect;
                    float y = 0f - UIMenu_PhoneApp_TouristTracker.s_scrollPositions[pair.Key] / position * container.height;
                    pair.Value.RectTransform.anchoredPosition = new Vector2(anchored.x, y);
                }
            }
        }

        [Restores(T, "TryGetDay")]
        public static bool TryGetDay(UIMenu_PhoneApp_TouristTracker self, int a_dayIndex, out Data a_data)
        {
            if (!self.m_data.TryGetValue(a_dayIndex, out List<Data> list))
            {
                a_data = null;
                return false;
            }
            a_data = list[0];
            return true;
        }

        [Restores(T, "TryIncreaseFeeling")]
        public static bool TryIncreaseFeeling(UIMenu_PhoneApp_TouristTracker self, int a_dayIndex, FeelingHistory a_feelingHistory,
            FeelingsDataSource.Feeling a_feeling, bool a_ping)
        {
            if (!self.m_data.TryGetValue(a_dayIndex, out List<Data> list)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                Data data = list[i];
                // inlined Data.Is
                if (data.Mode == UIV_TrackerElement.EVisualMode.Separator) continue;
                if (a_feelingHistory.LocationActorId != data.FeelingHistory.LocationActorId) continue;
                if (a_feeling != data.Feeling) continue;
                data.Count++; // inlined Data.IncreaseCount
                list.Remove(data);
                list.Insert(1, data);
                return true;
            }
            return false;
        }

        [Restores(T, "AddFeeling")]
        public static void AddFeeling(UIMenu_PhoneApp_TouristTracker self, int a_day, FeelingHistory a_feeling, bool a_tween)
        {
            if (!a_feeling.Source.TryResolve(out DataSourceValue<FeelingsDataSource.Feeling>.Data source, true)) return;
            if (!self.TryGetDay(a_day, out Data _)) // inlined natively
                self.CreateDay(a_day);
            FeelingsDataSource.Feeling feeling = source.Value;
            if (self.TryIncreaseFeeling(a_day, a_feeling, feeling, false)) return; // inlined natively
            self.CreateFeeling(a_day, a_feeling, source.Value);
        }

        [Restores(T, "CreateDay")]
        public static Data CreateDay(UIMenu_PhoneApp_TouristTracker self, int a_day)
        {
            if (self.m_data.ContainsKey(a_day))
                throw new Exception(string.Format("Already have an entry for {0}", a_day));
            Data data = self.GetData();
            // inlined Data.Set(int)
            data.Mode = UIV_TrackerElement.EVisualMode.Separator;
            data.Day = a_day;
            data.Count = -1;
            self.m_data.TryAdd(a_day, new List<Data>());
            self.m_data[a_day].Add(data);
            return data;
        }

        [Restores(T, "CreateFeeling")]
        public static Data CreateFeeling(UIMenu_PhoneApp_TouristTracker self, int a_day, FeelingHistory a_feelingHistory,
            FeelingsDataSource.Feeling a_feeling)
        {
            if (!self.m_data.TryGetValue(a_day, out List<Data> list))
                throw new Exception(string.Format("Unable to find day {0}", a_day));
            Data data = self.GetData();
            // inlined Data.Set(FeelingHistory, Feeling)
            data.Mode = UIV_TrackerElement.EVisualMode.Content;
            data.Day = -1;
            data.FeelingHistory = a_feelingHistory;
            data.Feeling = a_feeling;
            data.Count = 1;
            list.Add(data);
            return data;
        }

        [Restores(T, "GetData")]
        public static Data GetData(UIMenu_PhoneApp_TouristTracker self)
        {
            if (!self.m_pool.TryPop(out Data data))
                data = new Data();
            return data;
        }
    }
}
