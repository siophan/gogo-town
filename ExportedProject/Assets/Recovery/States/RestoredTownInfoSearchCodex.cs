using Core.TownInfo;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.UI.Selectables;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoSearchCodex
    {
        private const string Target = "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoSearch";

        [Restores(Target, "get_IsSearching")]
        public static bool IsSearching(UIV_TownInfoSearch search) => search.m_searchField.IsEditing;

        [Restores(Target, "get_IsBlockingInput")]
        public static bool IsBlockingInput(UIV_TownInfoSearch search)
            => search.m_mode != UIV_TownInfoSearch.EMode.Closed || search.m_searchField.IsEditing;

        [Restores(Target, "CreateInternal")]
        public static void Create(UIV_TownInfoSearch search)
        {
            search.__base_CreateInternal();
            search.m_overlayContainer.SetActive(false);
            search.m_filtersActiveOverlay.SetActive(false);
        }

        [Restores(Target, "INPUT_OnSearch")]
        public static bool BeginSearch(UIV_TownInfoSearch search, InputAction.CallbackContext context)
        {
            if (search.m_mode != UIV_TownInfoSearch.EMode.Closed || !search.m_searchField.DoActivate()) return false;
            search.OnOpen?.Invoke();
            return true;
        }

        [Restores(Target, "TryApplySearch")]
        public static void Apply(UIV_TownInfoSearch search, bool resumeSelection)
        {
            if (search.m_viewer.SetSearch(search.m_searchField.m_inputField.text))
                search.m_viewer.FilterAndSort(true, resumeSelection);
        }

        [Restores(Target, "EVENT_OnSearchChanged")]
        public static void Changed(UIV_TownInfoSearch search, string text) => search.TryApplySearch(false);

        [Restores(Target, "EVENT_OnSearchComplete")]
        public static void Complete(UIV_TownInfoSearch search, bool submitted)
        {
            search.TryApplySearch(true);
            search.OnSearchComplete?.Invoke();
            search.OnClose?.Invoke();
        }

        [Restores(Target, "TryBack")]
        public static bool Back(UIV_TownInfoSearch search)
        {
            if (search.m_mode != UIV_TownInfoSearch.EMode.Closed)
            {
                search.CloseOverlay(true);
                return true;
            }
            if (!search.IsSearching) return false;
            search.m_searchField.OnEndEdit(false);
            return true;
        }

        [Restores(Target, "CloseOverlay")]
        public static void CloseOverlay(UIV_TownInfoSearch search, bool dispatchCloseEvent)
        {
            search.m_overlayContainer.SetActive(false);
            search.m_mode = UIV_TownInfoSearch.EMode.Closed;
            if (dispatchCloseEvent) search.OnClose?.Invoke();
            search.m_closeButton.Button.OnSubmitted.RemoveListener(search.EVENT_Close);
        }

        [Restores(Target, "Close")]
        public static void Close(UIV_TownInfoSearch search) => search.CloseOverlay(false);

        [Restores(Target, "EVENT_Close")]
        public static void CloseFromButton(UIV_TownInfoSearch search, UIS_Button button) => search.CloseOverlay(true);

        [Restores(Target, "RefreshFilterOverlay")]
        public static void RefreshFilterOverlay(UIV_TownInfoSearch search)
            => search.m_filtersActiveOverlay.SetActive(search.m_viewer.ActiveFilters.Count > 0);

        [Restores(Target, "SetSection")]
        public static void SelectSection(UIV_TownInfoSearch search, DataViewer viewer, TownInfoRuntimeData.ESection section)
        {
            search.m_viewer = viewer;
            if (viewer.FilterRules.Count > 0 || viewer.SortRules.Count > 1)
                search.m_filterButton.Activate(true);
            else
                search.m_filterButton.Deactivate(true);
            search.m_searchField.m_inputField.text = viewer.SearchValue;
            search.RefreshFilterOverlay();
        }
    }
}
