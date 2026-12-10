using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Calendar;
using Core.Common.Data;
using Core.Feelings;
using Core.GameData;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.TouristTracker;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: UIV_TrackerElement.txt, UIV_TrackerElement_NestedType_Data.txt, UIV_TrackerHeading.txt,
    // UIV_TrackerSeparator.txt, UIV_TrackerTable.txt (objdis 0x1806ed6e0.. / 0x1806eebb0).
    public static class R9PhoneInfoTracker
    {
        const string EL = "Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerElement";
        const string DATA = "Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerElement/Data";
        const string HEAD = "Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerHeading";
        const string SEP = "Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerSeparator";
        const string TABLE = "Core.UI.Menus.Phone.AppMenus.TouristTracker.UIV_TrackerTable";

        // Inlined LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None).
        static void SetText(LocalizedTextComponent a_label, LocalizedString a_text)
        {
            a_label.m_ownerIdentifier = ELocalPlayerId.None;
            a_label.m_text.Set(a_text);
            a_label.RefreshText();
        }

        // ---------------------------------------------------------------- UIV_TrackerElement.Data

        [Restores(DATA, "Is")]
        public static bool Data_Is(UIV_TrackerElement.Data self, FeelingHistory a_feelingHistory, FeelingsDataSource.Feeling a_feeling)
        {
            if (self.Mode == UIV_TrackerElement.EVisualMode.Separator) return false;
            if (a_feelingHistory.LocationActorId != self.FeelingHistory.LocationActorId) return false;
            return a_feeling == self.Feeling;
        }

        [Restores(DATA, "IncreaseCount")]
        public static void Data_IncreaseCount(UIV_TrackerElement.Data self)
        {
            self.Count++;
        }

        [Restores(DATA, "Set")]
        public static void Data_Set(UIV_TrackerElement.Data self, int a_day)
        {
            self.Mode = UIV_TrackerElement.EVisualMode.Separator;
            self.Day = a_day;
            self.Count = -1;
        }

        [Restores(DATA, "Set")]
        public static void Data_Set(UIV_TrackerElement.Data self, FeelingHistory a_feelingHistory, FeelingsDataSource.Feeling a_feeling)
        {
            self.Mode = UIV_TrackerElement.EVisualMode.Content;
            self.Day = -1;
            self.FeelingHistory = a_feelingHistory;
            self.Feeling = a_feeling;
            self.Count = 1;
        }

        [Restores(DATA, ".ctor")]
        public static void Data_Ctor(UIV_TrackerElement.Data self)
        {
        }

        // ---------------------------------------------------------------- UIV_TrackerElement

        [Restores(EL, "OnReturnToPoolInternal")]
        public static void El_OnReturnToPoolInternal(UIV_TrackerElement self)
        {
            self.m_desiredActiveState = UIBehaviour.EState.None; // inlined UIVisualBase.OnReturnToPoolInternal
            self.m_data = null;
        }

        [Restores(EL, "Set")]
        public static void El_Set(UIV_TrackerElement self, UIV_TrackerElement.Data a_data)
        {
            self.m_data = a_data;
            if (a_data.Mode != UIV_TrackerElement.EVisualMode.Separator)
            {
                self.Set(a_data.FeelingHistory, a_data.Feeling);
                return;
            }
            self.Set(a_data.Day); // inlined natively
        }

        [Restores(EL, "Set")]
        public static void El_Set(UIV_TrackerElement self, int a_day)
        {
            self.SetMode(UIV_TrackerElement.EVisualMode.Separator);
            UIV_TrackerSeparator separator = self.m_separator;
            self.Day = a_day;
            separator.m_dayIndex = a_day; // inlined UIV_TrackerSeparator.Set(int)
            separator.Refresh();
        }

        [Restores(EL, "SetMode")]
        public static void El_SetMode(UIV_TrackerElement self, UIV_TrackerElement.EVisualMode a_mode)
        {
            self.m_visualMode = a_mode;
            self.Feeling = null;
            self.Day = -1;
            self.m_separatorContainer.SetActive(self.m_visualMode == UIV_TrackerElement.EVisualMode.Separator);
            self.m_contentContainer.SetActive(self.m_visualMode == UIV_TrackerElement.EVisualMode.Content);
        }

        [Restores(EL, "Set")]
        public static void El_Set(UIV_TrackerElement self, FeelingHistory a_feelingHistory, FeelingsDataSource.Feeling a_feeling)
        {
            self.SetMode(UIV_TrackerElement.EVisualMode.Content);
            self.Feeling = a_feeling;
            self.LocationActorId = a_feelingHistory.LocationActorId;

            SetText(self.m_label, a_feeling.Description);

            LocalizedTextComponent subLabel;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.LocationActorId, out Actor actor))
            {
                subLabel = self.m_subLabel;
                subLabel.Clear();
            }
            else
            {
                subLabel = self.m_subLabel;
                ActorComponent actorC = ActorComponent.Components.Get(Actor.__f_m_id(actor));
                SetText(subLabel, actorC.DisplayName);
            }

            GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>().TryGetSprite(a_feeling.m_defaultFeeling, out Sprite sprite);

            UIV_TrackerElement.TrackerStyle style;
            switch (a_feeling.m_defaultFeeling)
            {
                case FeelingsDataSource.EFeeling.Negative: style = self.m_negativeStyle; break;
                case FeelingsDataSource.EFeeling.Neutral: style = self.m_neutralStyle; break;
                case FeelingsDataSource.EFeeling.Positive: style = self.m_positiveStyle; break;
                default: throw new ArgumentOutOfRangeException();
            }

            self.m_icon.sprite = sprite; // inlined SetStyle
            self.m_bg.color = style.Colour;

            TextMeshProUGUI tally = self.m_tallyLabel; // inlined Refresh
            tally.text = LocalizationUtils.FormatNumber(self.m_data.Count);
        }

        [Restores(EL, "Refresh")]
        public static void El_Refresh(UIV_TrackerElement self)
        {
            TextMeshProUGUI tally = self.m_tallyLabel;
            tally.text = LocalizationUtils.FormatNumber(self.m_data.Count);
        }

        [Restores(EL, "SetStyle")]
        public static void El_SetStyle(UIV_TrackerElement self, Sprite a_sprite, UIV_TrackerElement.TrackerStyle a_negativeStyle)
        {
            self.m_icon.sprite = a_sprite;
            self.m_bg.color = a_negativeStyle.Colour;
        }

        [Restores(EL, "Is")]
        public static bool El_Is(UIV_TrackerElement self, FeelingHistory a_feelingHistory, FeelingsDataSource.Feeling a_feeling)
        {
            if (a_feelingHistory.LocationActorId != self.LocationActorId) return false;
            return a_feeling == self.Feeling;
        }

        [Restores(EL, ".ctor")]
        public static void El_Ctor(UIV_TrackerElement self)
        {
        }

        // ---------------------------------------------------------------- UIV_TrackerTable

        [Restores(TABLE, "PopulateItem")]
        public static void Table_PopulateItem(UIV_TrackerTable self, UIV_TrackerElement a_visual, UIV_TrackerElement.Data a_data)
        {
            a_visual.Set(a_data); // inlined natively
        }

        [Restores(TABLE, "RefreshVisual")]
        public static void Table_RefreshVisual(UIV_TrackerTable self, UIV_TrackerElement a_visual)
        {
        }

        [Restores(TABLE, ".ctor")]
        public static void Table_Ctor(UIV_TrackerTable self)
        {
        }

        // ---------------------------------------------------------------- UIV_TrackerHeading

        [Restores(HEAD, "get_Data")]
        public static GameData_Feelings Head_get_Data(UIV_TrackerHeading self)
        {
            return SingletonManager<GameDataManager>.Instance.GetData<GameData_Feelings>();
        }

        [Restores(HEAD, "OnActivateInternal")]
        public static void Head_OnActivateInternal(UIV_TrackerHeading self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True; // inlined base
            self.Refresh();
        }

        [Restores(HEAD, "RegisterEventsInternal")]
        public static void Head_RegisterEventsInternal(UIV_TrackerHeading self)
        {
            self.Data.OnDailyStatsChanged.AddListener(new Action<int>(self.EVENT_OnDailyStatsChanged));
        }

        [Restores(HEAD, "DeregisterEventsInternal")]
        public static void Head_DeregisterEventsInternal(UIV_TrackerHeading self)
        {
            self.Data.OnDailyStatsChanged.RemoveListener(new Action<int>(self.EVENT_OnDailyStatsChanged));
        }

        [Restores(HEAD, "SetDay")]
        public static void Head_SetDay(UIV_TrackerHeading self, int a_index)
        {
            if (self.m_dayIndex == a_index) return;
            self.m_dayIndex = a_index;
            self.Refresh();
        }

        [Restores(HEAD, "EVENT_OnDailyStatsChanged")]
        public static void Head_EVENT_OnDailyStatsChanged(UIV_TrackerHeading self, int a_obj)
        {
            if (a_obj == self.m_dayIndex) self.Refresh();
        }

        [Restores(HEAD, "Refresh")]
        public static void Head_Refresh(UIV_TrackerHeading self)
        {
            GameData_Feelings data = self.Data;
            int day = self.m_dayIndex;
            if (!GameData_Feelings.__f_m_dailyStats(data).TryGetValue(day, out DailyStats stats))
            {
                self.m_egoTally.Set(0); // inlined Clear
                self.m_moneyTally.Set(0);
                self.m_totalTally.Set(0, 0);
                self.m_unhappyTally.Set(0);
                self.m_neutralTally.Set(0);
                self.m_happyTally.Set(0);
            }
            else
            {
                self.m_egoTally.Set(stats.EGOTally); // inlined Refresh(DailyStats)
                self.m_moneyTally.Set(stats.MoneyTally);
                self.m_totalTally.Set(stats.ThumbsUpTally, stats.TouristTally);
                self.m_unhappyTally.Set(stats.NegativeInteractionCount);
                self.m_neutralTally.Set(stats.NeutralInteractionCount);
                self.m_happyTally.Set(stats.PositiveInteractionCount);
            }
            UIV_TrackerSeparator separator = self.m_separator;
            separator.m_dayIndex = self.m_dayIndex; // inlined UIV_TrackerSeparator.Set(int)
            separator.Refresh();
        }

        [Restores(HEAD, "Clear")]
        public static void Head_Clear(UIV_TrackerHeading self)
        {
            self.m_egoTally.Set(0);
            self.m_moneyTally.Set(0);
            self.m_totalTally.Set(0, 0);
            self.m_unhappyTally.Set(0);
            self.m_neutralTally.Set(0);
            self.m_happyTally.Set(0);
        }

        [Restores(HEAD, "Refresh")]
        public static void Head_Refresh(UIV_TrackerHeading self, DailyStats a_stats)
        {
            self.m_egoTally.Set(a_stats.EGOTally);
            self.m_moneyTally.Set(a_stats.MoneyTally);
            self.m_totalTally.Set(a_stats.ThumbsUpTally, a_stats.TouristTally);
            self.m_unhappyTally.Set(a_stats.NegativeInteractionCount);
            self.m_neutralTally.Set(a_stats.NeutralInteractionCount);
            self.m_happyTally.Set(a_stats.PositiveInteractionCount);
        }

        [Restores(HEAD, "SetNegativeOnly")]
        public static void Head_SetNegativeOnly(UIV_TrackerHeading self, bool a_negativeOnly)
        {
            self.m_unhappyTally.Alpha = 1f;
            self.m_neutralTally.Alpha = 1f;
            self.m_happyTally.Alpha = a_negativeOnly ? 0.25f : 1f;
        }

        [Restores(HEAD, ".ctor")]
        public static void Head_Ctor(UIV_TrackerHeading self)
        {
            self.m_dayIndex = -1;
        }

        // ---------------------------------------------------------------- UIV_TrackerSeparator

        [Restores(SEP, "RegisterEventsInternal")]
        public static void Sep_RegisterEventsInternal(UIV_TrackerSeparator self)
        {
            SingletonManager<CalendarManager>.Instance.OnNewDay.AddListener(new Action(self.EVENT_OnNewDay));
        }

        [Restores(SEP, "DeregisterEventsInternal")]
        public static void Sep_DeregisterEventsInternal(UIV_TrackerSeparator self)
        {
            SingletonManager<CalendarManager>.Instance.OnNewDay.RemoveListener(new Action(self.EVENT_OnNewDay));
        }

        [Restores(SEP, "EVENT_OnNewDay")]
        public static void Sep_EVENT_OnNewDay(UIV_TrackerSeparator self)
        {
            self.Refresh();
        }

        static LocalizedString DayLabel(int a_index)
        {
            int today = SingletonManager<CalendarManager>.Instance.m_time.DayCount;
            if (a_index == today) return new LocalizedString("UI/Date/Today");
            if (a_index == today - 1) return new LocalizedString("UI/Date/Yesterday");
            LocalizedString label = new LocalizedString("UI/Date/XDays");
            int days = today - a_index;
            label.AddParameter("VALUE", days.ToString());
            return label;
        }

        [Restores(SEP, "Refresh")]
        public static void Sep_Refresh(UIV_TrackerSeparator self)
        {
            LocalizedString label = DayLabel(self.m_dayIndex); // inlined GetLabel
            SetText(self.m_label, label); // inlined Set(LocalizedString)
            self.Resize();
        }

        [Restores(SEP, "Set")]
        public static void Sep_Set(UIV_TrackerSeparator self, int a_dayIndex)
        {
            self.m_dayIndex = a_dayIndex;
            self.Refresh();
        }

        [Restores(SEP, "Set")]
        public static void Sep_Set(UIV_TrackerSeparator self, LocalizedString a_title)
        {
            SetText(self.m_label, a_title);
            self.Resize();
        }

        [Restores(SEP, "GetLabel")]
        public static LocalizedString Sep_GetLabel(UIV_TrackerSeparator self, int a_index)
        {
            return DayLabel(a_index);
        }

        [Restores(SEP, "Resize")]
        public static void Sep_Resize(UIV_TrackerSeparator self)
        {
            TextMeshProUGUI text = self.m_label.GetComponent<TextMeshProUGUI>();
            float width = text.GetPreferredValues().x; // approx: inlined TMP_Text.GetPreferredValues (same statements: dirty flags, GetPreferredWidth, GetPreferredHeight, dirty flags)

            RectTransform labelRect = self.m_label.transform as RectTransform;
            labelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width); // approx: inlined RectTransform.SetSizeWithCurrentAnchors (GetParentSize is private)
            labelRect.anchoredPosition = new Vector2(self.m_labelPadding, labelRect.anchoredPosition.y);

            RectTransform bg = self.m_labelBG;
            bg.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_labelPadding + self.m_labelPadding + width); // approx: inlined RectTransform.SetSizeWithCurrentAnchors (GetParentSize is private)

            Vector2 offsetMin = self.m_lineRectTransform.offsetMin;
            Rect bgRect = self.m_labelBG.rect;
            self.m_lineRectTransform.offsetMin = new Vector2(bgRect.width + self.m_linePadding, offsetMin.y);
        }

        [Restores(SEP, ".ctor")]
        public static void Sep_Ctor(UIV_TrackerSeparator self)
        {
            self.m_labelPadding = 10f;
            self.m_linePadding = 10f;
        }
    }
}
