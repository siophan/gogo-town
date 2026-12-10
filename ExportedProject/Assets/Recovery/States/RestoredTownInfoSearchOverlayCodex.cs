using System;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.UI.Visuals.Buttons;
using Core.UISelection;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoSearchOverlayCodex
    {
        private const string Type = "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoSearch";

        [Restores(Type, "EVENT_OnFilter")]
        public static void Filter(UIV_TownInfoSearch self)
        {
            if (self.m_filterButton.Active)
                self.ToggleOverlay(UIV_TownInfoSearch.EMode.FilterAndSort);
        }

        [Restores(Type, "ToggleOverlay")]
        public static void Toggle(UIV_TownInfoSearch self, UIV_TownInfoSearch.EMode mode)
        {
            if (self.m_mode == mode)
                self.CloseOverlay(true);
            else if ((uint)self.m_mode == 0)
                self.OpenOverlay(mode);
        }

        [Restores(Type, "OpenOverlay")]
        public static void Open(UIV_TownInfoSearch self, UIV_TownInfoSearch.EMode mode)
        {
            self.OnOpen?.Invoke();
            self.m_overlayContainer.SetActive(true);
            self.m_mode = mode;
            self.Populate();
            self.m_closeButton.Button.OnSubmitted.AddListener(self.EVENT_Close);
        }

        [Restores(Type, "Populate")]
        public static void Populate(UIV_TownInfoSearch self)
        {
            self.m_parent.ReturnAllChildren(self.m_toggleButtonPrefab, ref self.m_activeButtons);
            self.m_sortButtons.Clear();
            self.m_filterButtons.Clear();
            switch (self.m_mode)
            {
                case UIV_TownInfoSearch.EMode.Closed:
                    return;
                case UIV_TownInfoSearch.EMode.FilterAndSort:
                    self.PopulateFiltersAndSort();
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Type, "PopulateFiltersAndSort")]
        public static void PopulateGroups(UIV_TownInfoSearch self)
        {
            if (self.m_viewer.FilterRules.Count > 0)
            {
                self.m_filterLabel.SetActive(true);
                self.PopulateFilters();
            }
            else
            {
                self.m_filterLabel.SetActive(false);
            }
            if (self.m_viewer.SortRules.Count > 1)
            {
                self.m_sortLabel.SetActive(true);
                self.PopulateSort();
            }
            else
            {
                self.m_sortLabel.SetActive(false);
            }
            self.m_toggleContainerBG.SetActive(false);
            UILayoutHelper.AlignVertically(self.m_toggleButtonContainer, 5f, 0f, false, true);
            self.m_toggleContainerBG.SetActive(true);
            var selected = UINavigationHelper.VerticalNavigation(self.m_toggleButtonContainer, true);
            SelectionManager.Instance.Get(self.OwnerPlayerId).SetSelectedObject(selected, true);
        }

        [Restores(Type, "PopulateFilters")]
        public static void PopulateFilters(UIV_TownInfoSearch self)
        {
            int siblingIndex = self.m_sortLabel.transform.GetSiblingIndex();
            for (int i = 0; i < self.m_viewer.FilterRules.Count; i++)
            {
                var rule = self.m_viewer.FilterRules[i];
                var button = self.m_parent.CreatePooledChild(self.m_toggleButtonPrefab, self.m_toggleButtonContainer);
                self.m_activeButtons.Add(button);
                button.transform.SetSiblingIndex(siblingIndex);
                self.m_filterButtons.Add(button);
                button.SetLabel(rule.Label);
                button.SetToggle(self.m_viewer.ActiveFilters.Contains(rule), true);
                button.OnToggleChanged.AddListener(self.EVENT_OnFilterSubmit);
            }
        }

        [Restores(Type, "EVENT_OnFilterSubmit")]
        public static void SubmitFilter(UIV_TownInfoSearch self, UIV_ToggleButton button)
        {
            int index = self.m_filterButtons.IndexOf(button);
            var rule = self.m_viewer.FilterRules[index];
            if (self.m_viewer.SetFilter(rule, button.m_isOn))
                self.m_viewer.FilterAndSort(true, true);
        }

        [Restores(Type, "PopulateSort")]
        public static void PopulateSort(UIV_TownInfoSearch self)
        {
            int siblingIndex = self.m_spaceTransform.transform.GetSiblingIndex();
            for (int i = 0; i < self.m_viewer.SortRules.Count; i++)
            {
                var rule = self.m_viewer.SortRules[i];
                var button = self.m_parent.CreatePooledChild(self.m_toggleButtonPrefab, self.m_toggleButtonContainer);
                self.m_activeButtons.Add(button);
                self.m_sortButtons.Add(button);
                button.transform.SetSiblingIndex(siblingIndex);
                button.SetLabel(rule.Label);
                button.SetToggle(self.m_viewer.ActiveSort == rule, true);
                button.OnSubmitted.AddListener(self.EVENT_OnSortSubmit);
            }
        }

        [Restores(Type, "EVENT_OnSortSubmit")]
        public static void SubmitSort(UIV_TownInfoSearch self, UIV_ButtonWrapper submitted)
        {
            var button = submitted.GetComponent<UIV_ToggleButton>();
            int index = self.m_sortButtons.IndexOf(button);
            int previous = self.m_viewer.SortRules.IndexOf(self.m_viewer.ActiveSort);
            if (index == previous)
            {
                button.SetToggle(!button.m_isOn, false);
                return;
            }
            self.m_sortButtons[previous].GetComponent<UIV_ToggleButton>().SetToggle(false, true);
            var rule = self.m_viewer.SortRules[index];
            if (self.m_viewer.SetSort(rule))
                self.m_viewer.FilterAndSort(true, true);
        }
    }
}
