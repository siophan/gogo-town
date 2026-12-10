using System;
using System.Collections.Generic;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.TownInfo;
using Core.Utils;

namespace GGT.Recovery.States {
    // Core.TownInfo.DataViewer: one per open Town Info app. Holds the full list of a section's entries, the filtered /
    // searched / sorted list the UI shows, and which entries are being watched for alert changes. Preferences (filters,
    // sort, search, last selection) are stored per player in DataViewer.RuntimeData; the player id is always 1 natively.
    // Translated from isil-annotated/DataViewer.txt.
    public static class RestoredTownInfoDataViewer {
        const string DV = "Core.TownInfo.DataViewer";

        [Restores(DV, ".ctor")]
        public static void DV_Ctor(DataViewer self, TownInfoRuntimeData a_data) {
            DataViewer.__f_m_activeFilters(self) = new List<TownInfoFilters.ISectionFilter>();
            DataViewer.__f_m_fullList(self) = new List<TownInfoRuntimeData.SectionData>();
            DataViewer.__f_m_visibleList(self) = new List<TownInfoRuntimeData.SectionData>();
            DataViewer.__f_m_watchedList(self) = new HashSet<TownInfoRuntimeData.SectionData>();
            self.OnFiltersChanged = new Callback<bool>();
            DataViewer.__f_m_data(self) = a_data;
        }

        [Restores(DV, "get_Count")]
        public static int DV_get_Count(DataViewer self) => DataViewer.__f_m_visibleList(self).Count;

        [Restores(DV, "GetData")]
        public static TownInfoRuntimeData.SectionData DV_GetData(DataViewer self, int a_index) => DataViewer.__f_m_visibleList(self)[a_index];

        [Restores(DV, "StartWatching")]
        public static void DV_StartWatching(DataViewer self, TownInfoRuntimeData.SectionData a_data) {
            if (DataViewer.__f_m_watchedList(self).Add(a_data)) a_data.StartWatching(1);
        }

        [Restores(DV, "StopWatching")]
        public static void DV_StopWatching(DataViewer self, TownInfoRuntimeData.SectionData a_data) {
            if (DataViewer.__f_m_watchedList(self).Remove(a_data)) a_data.StopWatching(1);
        }

        [Restores(DV, "StopWatchingAll")]
        public static void DV_StopWatchingAll(DataViewer self) {
            foreach (TownInfoRuntimeData.SectionData data in DataViewer.__f_m_watchedList(self)) data.StopWatching(1);
            DataViewer.__f_m_watchedList(self).Clear();
        }

        [Restores(DV, "PopulateList")]
        public static void DV_PopulateList(DataViewer self, TownInfoRuntimeData.ESection a_section) {
            DataViewer.__f_m_section(self) = a_section;
            self.StopWatchingAll();
            DataViewer.__f_m_fullList(self).Clear();
            DataViewer.__f_m_data(self).Refresh(a_section);
            DataViewer.__f_m_data(self).PopulateViewer(a_section, ref DataViewer.__f_m_fullList(self));
            // TownInfoFilters.GetRules / TownInfoSorting.GetRules, inlined natively
            DataViewer.__f_m_filterRules(self) = TownInfoFilters.__f_s_rules().GetValueOrDefault(a_section, TownInfoFilters.__f_s_defaultRules());
            DataViewer.__f_m_sortRules(self) = TownInfoSorting.__f_s_rules().GetValueOrDefault(a_section, TownInfoSorting.__f_s_defaultRules());
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out DataViewer.RuntimeData preferences)) return;
            preferences.LoadSavedFilters(1, a_section, DataViewer.__f_m_filterRules(self), ref DataViewer.__f_m_activeFilters(self));
            preferences.LoadSavedSort(1, a_section, DataViewer.__f_m_sortRules(self), ref DataViewer.__f_m_activeSort(self));
            preferences.LoadSavedSearch(1, a_section, ref DataViewer.__f_m_searchValue(self));
            self.FilterAndSort(false, true);
        }

        [Restores(DV, "Refresh")]
        public static void DV_Refresh(DataViewer self, bool a_resumeSelection) => self.FilterAndSort(true, a_resumeSelection);

        [Restores(DV, "FilterAndSort")]
        public static void DV_FilterAndSort(DataViewer self, bool a_fireChangeEvent, bool a_resumeSelection) {
            List<TownInfoRuntimeData.SectionData> visible = DataViewer.__f_m_visibleList(self);
            visible.Clear();
            if (DataViewer.__f_m_activeFilters(self).Count != 0) {
                foreach (TownInfoRuntimeData.SectionData data in DataViewer.__f_m_fullList(self))
                    if (self.PassesFilter(data)) visible.Add(data);
            } else visible.AddRange(DataViewer.__f_m_fullList(self));

            if (!string.IsNullOrEmpty(DataViewer.__f_m_searchValue(self))) {
                for (int i = visible.Count - 1; i >= 0; i--) {
                    LocalizedString name = visible[i].DisplayName;
                    if (!self.PassesSearch(name.GetTranslation())) visible.RemoveAt(i);
                }
            }
            visible.Sort(DataViewer.__f_m_activeSort(self));
            if (a_fireChangeEvent) self.OnFiltersChanged?.Invoke(a_resumeSelection);
        }

        [Restores(DV, "PassesFilter")]
        public static bool DV_PassesFilter(DataViewer self, TownInfoRuntimeData.SectionData a_data) {
            foreach (TownInfoFilters.ISectionFilter filter in DataViewer.__f_m_activeFilters(self))
                if (!filter.ShouldShow(a_data)) return false;
            return true;
        }

        [Restores(DV, "PassesSearch")]
        public static bool DV_PassesSearch(DataViewer self, string a_text) =>
            a_text.IndexOf(DataViewer.__f_m_searchValue(self), StringComparison.CurrentCultureIgnoreCase) >= 0;

        [Restores(DV, "SavePreferences")]
        public static void DV_SavePreferences(DataViewer self) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out DataViewer.RuntimeData preferences)) return;
            preferences.SaveActiveFilters(1, DataViewer.__f_m_section(self), DataViewer.__f_m_filterRules(self), DataViewer.__f_m_activeFilters(self));
            preferences.SaveActiveSort(1, DataViewer.__f_m_section(self), DataViewer.__f_m_sortRules(self), DataViewer.__f_m_activeSort(self));
            preferences.SaveActiveSearch(1, DataViewer.__f_m_section(self), DataViewer.__f_m_searchValue(self));
        }

        [Restores(DV, "SetFilter")]
        public static bool DV_SetFilter(DataViewer self, TownInfoFilters.ISectionFilter a_filter, bool a_enable) {
            if (a_enable) {
                if (DataViewer.__f_m_activeFilters(self).Contains(a_filter)) return false;
                DataViewer.__f_m_activeFilters(self).Add(a_filter);
            } else {
                if (!DataViewer.__f_m_activeFilters(self).Contains(a_filter)) return false;
                DataViewer.__f_m_activeFilters(self).Remove(a_filter);
            }
            self.SavePreferences();
            return true;
        }

        [Restores(DV, "SetSort")]
        public static bool DV_SetSort(DataViewer self, TownInfoSorting.ISectionSort a_sort) {
            if (DataViewer.__f_m_activeSort(self) == a_sort) return false;
            DataViewer.__f_m_activeSort(self) = a_sort;
            self.SavePreferences();
            return true;
        }

        [Restores(DV, "SetSearch")]
        public static bool DV_SetSearch(DataViewer self, string a_searchValue) {
            if (DataViewer.__f_m_searchValue(self) == a_searchValue) return false;
            DataViewer.__f_m_searchValue(self) = a_searchValue;
            self.SavePreferences();
            return true;
        }

        [Restores(DV, "TryGetPreviousData")]
        public static bool DV_TryGetPreviousData(DataViewer self, TownInfoRuntimeData.ESection a_section, out TownInfoRuntimeData.SectionData a_data) {
            a_data = null;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out DataViewer.RuntimeData preferences)) return false;
            a_data = preferences.LoadSectionData(1, a_section);
            return a_data != null;
        }

        [Restores(DV, "SaveSelection")]
        public static void DV_SaveSelection(DataViewer self, TownInfoRuntimeData.ESection a_section, TownInfoRuntimeData.SectionData a_data) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out DataViewer.RuntimeData preferences)) return;
            preferences.SaveSectionData(1, a_section, a_data);
        }
    }
}
