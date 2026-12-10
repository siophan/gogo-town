using System;
using System.Collections.Generic;
using Core.Input;
using Core.Managers;
using Core.TownInfo;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.UI.Visuals.TabGroup;
using Core.UISelection;
using DG.Tweening;
using Thunderlib.Pooling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_TownInfo.txt (objdis 0x1806d0d00..0x1806d3170). UIMenu_PhoneApp overrides none of the
    // virtuals used here, so every __base_ call reaches UIMenuController as the native direct calls do.
    // UIV_TownInfoSearch.IsOpen / IsSearching / IsBlockingInput / TryBack are inlined natively (m_mode / m_searchField reads).
    public static class R7StockMenuTownInfo
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo";

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_TownInfo self)
        {
            self.__base_CreateInternal();
            self.m_savedTab = 0;
            var pool = new TrackedPrefabPool<UIV_TownInfoItem>(self.m_townInfoItemPrefab, self.m_contentContainer);
            pool.DisableOnReturn = false;
            self.m_itemPool = pool;
            UIMenu_PhoneApp_TownInfo.InfoDisplayData[] displayData = self.m_displayData;
            for (int i = 0; i < displayData.Length; i++)
                self.m_tabGroup.AddTab(displayData[i]);
            // approx: native binds the delegate to the compiler method <CreateInternal>b__21_0 (same body, restored below)
            self.m_tabGroup.IgnoreInputFunc = new UIV_TabGroup.BoolDelegate(() => self.m_searchBar.IsSearching);
        }

        [Restores(T, "<CreateInternal>b__21_0")]
        public static bool CreateInternal_b__21_0(UIMenu_PhoneApp_TownInfo self) => self.m_searchBar.IsSearching;

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_TownInfo self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_currentIndex = -1;
            self.m_townInfoDataViewer = TownInfoRuntimeData.GetDataViewer();
            self.m_townInfoDataViewer.OnFiltersChanged.AddListener(new Action<bool>(self.EVENT_OnFiltersChanged));
            self.SetSection(self.m_savedTab);
            self.m_tabGroup.SetTab(self.m_savedTab);
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_TownInfo self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            if (self.m_searchBar.m_mode > 0) self.m_searchBar.CloseOverlay(false);
            TownInfoRuntimeData.ReturnDataViewer(self.m_townInfoDataViewer); // inlined natively
            self.m_townInfoDataViewer.OnFiltersChanged.RemoveListener(new Action<bool>(self.EVENT_OnFiltersChanged));
            self.m_townInfoDataViewer = null;
            self.ClearList();
        }

        // Back is consumed while the search overlay is open or the search field is being edited.
        [Restores(T, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_TownInfo self) => !self.m_searchBar.TryBack();

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_TownInfo self)
        {
            self.__base_RegisterEventsInternal();
            InputControlList<InputControl> controls = InputSystem.FindControls("<Gamepad>/rightStick/*");
            InputManager.ClearBindingOverrides(self.m_inputNavigation.action, controls, ref self.m_removedBindings);
            controls.Dispose();
            self.m_scrollRect.onValueChanged.AddListener(self.EVENT_OnScroll);
            self.m_tabGroup.OnTabSelected.AddListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected));
            self.m_searchBar.OnOpen.AddListener(new Action(self.EVENT_OnSearchOpen));
            self.m_searchBar.OnClose.AddListener(new Action(self.EVENT_OnSearchClose));
            self.m_searchBar.OnSearchComplete.AddListener(new Action(self.EVENT_OnSearchComplete));
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_TownInfo self)
        {
            self.__base_DeregisterEventsInternal();
            InputControlList<InputControl> controls = InputSystem.FindControls("<Gamepad>/rightStick/*");
            InputManager.RemoveBindingOverride(self.m_inputNavigation.action, controls, self.m_removedBindings);
            controls.Dispose();
            self.m_scrollRect.onValueChanged.RemoveListener(self.EVENT_OnScroll);
            self.m_tabGroup.OnTabSelected.RemoveListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected));
            self.m_searchBar.OnOpen.RemoveListener(new Action(self.EVENT_OnSearchOpen));
            self.m_searchBar.OnClose.RemoveListener(new Action(self.EVENT_OnSearchClose));
            self.m_searchBar.OnSearchComplete.RemoveListener(new Action(self.EVENT_OnSearchComplete));
        }

        [Restores(T, "EVENT_OnScroll")]
        public static void EVENT_OnScroll(UIMenu_PhoneApp_TownInfo self, Vector2 a_arg0) => self.RefreshItems();

        // Once per frame: refresh item visibility after scrolling.
        [Restores(T, "RefreshItems")]
        public static void RefreshItems(UIMenu_PhoneApp_TownInfo self)
        {
            if (self.m_lastScrollFrame == Time.frameCount) return;
            self.m_lastScrollFrame = Time.frameCount;
            foreach (UIV_TownInfoItem item in self.m_itemList) item.RefreshVisibility();
        }

        [Restores(T, "EVENT_OnTabSelected")]
        public static void EVENT_OnTabSelected(UIMenu_PhoneApp_TownInfo self, int a_index, UIV_Tab.IBaseData a_data)
        {
            if (self.m_searchBar.m_mode > 0) self.m_searchBar.CloseOverlay(false);
            self.SetSection(a_index);
        }

        [Restores(T, "EVENT_OnFiltersChanged")]
        public static void EVENT_OnFiltersChanged(UIMenu_PhoneApp_TownInfo self, bool a_resumeSelection)
        {
            self.ClearList();
            self.PopulateList(self.m_displayData[self.m_currentIndex], a_resumeSelection);
        }

        [Restores(T, "EVENT_OnSearchOpen")]
        public static void EVENT_OnSearchOpen(UIMenu_PhoneApp_TownInfo self) { }

        [Restores(T, "EVENT_OnSearchClose")]
        public static void EVENT_OnSearchClose(UIMenu_PhoneApp_TownInfo self) { }

        [Restores(T, "EVENT_OnSearchComplete")]
        public static void EVENT_OnSearchComplete(UIMenu_PhoneApp_TownInfo self) => self.ResumeSelection();

        [Restores(T, "CreateSection")]
        public static void CreateSection(UIMenu_PhoneApp_TownInfo self, UIMenu_PhoneApp_TownInfo.InfoDisplayData a_data) =>
            self.m_tabGroup.AddTab(a_data);

        [Restores(T, "SetSection")]
        public static void SetSection(UIMenu_PhoneApp_TownInfo self, int a_index)
        {
            if (self.m_currentIndex == a_index) return;
            self.m_currentIndex = a_index;
            self.m_savedTab = a_index;
            self.ClearList();
            self.PopulateList(self.m_displayData[a_index], true);
        }

        [Restores(T, "ClearList")]
        public static void ClearList(UIMenu_PhoneApp_TownInfo self)
        {
            self.ReturnAllChildren(self.m_itemPool);
            self.m_itemList.Clear();
        }

        [Restores(T, "PopulateList")]
        public static void PopulateList(UIMenu_PhoneApp_TownInfo self, UIMenu_PhoneApp_TownInfo.InfoDisplayData a_data, bool a_resumeSelection)
        {
            self.m_townInfoDataViewer.PopulateList(a_data.Section);
            self.m_searchBar.SetSection(self.m_townInfoDataViewer, a_data.Section);
            int count = DataViewer.__f_m_visibleList(self.m_townInfoDataViewer).Count;
            for (int i = 0; i < count; i++)
            {
                UIV_TownInfoItem item = self.CreatePooledChild(self.m_itemPool); // inlined natively
                self.m_itemList.Add(item);
                item.Bind(self, a_data.Section, i, DataViewer.__f_m_visibleList(self.m_townInfoDataViewer)[i]);
            }
            self.RefreshLayout(false);
            self.RefreshItems();
            self.m_scrollRect.content.anchoredPosition = Vector2.zero;
            self.RefreshSelection(a_resumeSelection);
        }

        // Selects the previously viewed entry when it is still listed, else the first one.
        [Restores(T, "RefreshSelection")]
        public static void RefreshSelection(UIMenu_PhoneApp_TownInfo self, bool a_resumeSelection)
        {
            if (self.m_itemList.Count == 0)
            {
                self.TrySelect(null, a_resumeSelection);
                return;
            }
            UINavigationHelper.VerticalNavigation(self.m_itemList, t => t.Button, 1, true);
            GameObject target = self.m_itemList[0].gameObject;
            if (self.m_townInfoDataViewer.TryGetPreviousData(self.m_displayData[self.m_currentIndex].Section,
                    out TownInfoRuntimeData.SectionData previous)
                && self.FindItemWithData(previous, out UIV_TownInfoItem item))
                target = item.gameObject;
            self.TrySelect(target, a_resumeSelection);
        }

        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(UIMenu_PhoneApp_TownInfo self)
        {
            if (self.m_pendingSelection == null && self.m_itemList.Count != 0)
                self.m_pendingSelection = self.m_itemList[0].gameObject;
            SelectionManager manager = SingletonManager<SelectionManager>.Instance;
            manager.Get(self.OwnerPlayerId).SetSelectedObject(self.m_pendingSelection, true);
            self.m_pendingSelection = null;
        }

        [Restores(T, "TrySelect")]
        public static void TrySelect(UIMenu_PhoneApp_TownInfo self, GameObject a_object, bool a_resumeSelection)
        {
            if (a_resumeSelection && !self.m_searchBar.IsBlockingInput)
            {
                SelectionManager manager = SingletonManager<SelectionManager>.Instance;
                manager.Get(self.OwnerPlayerId).SetSelectedObject(a_object, true);
                return;
            }
            self.m_pendingSelection = a_object;
        }

        [Restores(T, "FindItemWithData")]
        public static bool FindItemWithData(UIMenu_PhoneApp_TownInfo self, TownInfoRuntimeData.SectionData a_data, out UIV_TownInfoItem a_item)
        {
            foreach (UIV_TownInfoItem item in self.m_itemList)
            {
                if (item.m_data.DataEquals(a_data))
                {
                    a_item = item;
                    return true;
                }
            }
            a_item = null;
            return false;
        }

        // Stacks the items top-down, then sizes the content to their total height.
        [Restores(T, "RefreshLayout")]
        public static void RefreshLayout(UIMenu_PhoneApp_TownInfo self, bool a_tween)
        {
            Vector2 position = default;
            for (int i = 0; i < self.m_itemList.Count; i++)
            {
                UIV_TownInfoItem item = self.m_itemList[i];
                RectTransform rect = item.RectTransform;
                if (a_tween) rect.DOAnchorPos(position, 0.3f, false);
                else rect.anchoredPosition = position;
                position.y -= item.Height;
            }
            RectTransform content = self.m_contentContainer;
            Vector2 size = content.sizeDelta;
            // approx: RectTransform.GetParentSize is internal to UnityEngine; this is its body (parent rect size or zero)
            RectTransform parentRect = content.parent as RectTransform;
            Vector2 parentSize = parentRect ? parentRect.rect.size : Vector2.zero;
            Vector2 anchorMax = content.anchorMax;
            Vector2 anchorMin = content.anchorMin;
            content.sizeDelta = new Vector2(size.x, Mathf.Abs(position.y) - (anchorMax.y - anchorMin.y) * parentSize.y);
        }

        [Restores(T, "OnOpenClose")]
        public static void OnOpenClose(UIMenu_PhoneApp_TownInfo self) => self.RefreshLayout(true);

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_TownInfo self)
        {
            self.m_removedBindings = new Dictionary<string, int>();
            self.m_currentIndex = -1;
            self.m_itemList = new List<UIV_TownInfoItem>();
        }

        [Restores(T + "/InfoDisplayData", ".ctor")]
        public static void InfoDisplayData_Ctor(UIMenu_PhoneApp_TownInfo.InfoDisplayData self) { }
    }
}
