using System;
using System.Collections.Generic;
using Core.Common;
using Core.GameData;
using Core.Managers;
using Core.ResearchTree;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.ResearchTree;
using Core.UI.Selectables;
using Core.UI.Visuals.TabGroup;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_ResearchTree.txt (objdis 0x1806ca600 OnCategorySelected, 0x1806cac50 BuildNavigation).
    // Fields: m_visibilityContainer +232, m_researchCategoryTabGroup +240, m_researchStreamPrefab +248, m_streamContainer +256,
    // m_spaceBetweenStreams +264, m_hoverInfo +272, m_scrollRect +280, m_categoryMap +288, m_currentCategory +296,
    // m_streamVisuals +304. TryBack / get_HoverInfo are already restored (Codex).
    public static class R9PhoneRootBResearchTree
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_ResearchTree";

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_ResearchTree self)
        {
            self.m_spaceBetweenStreams = 50f;
            self.m_categoryMap = new Dictionary<ResearchStreamCategories.Category, List<ResearchTreeSO.ResearchStream>>();
            self.m_streamVisuals = new List<UIV_ResearchStream>();
        }

        [Restores(T, "get_Tree")]
        public static ResearchTreeSO.Instance get_Tree(UIMenu_PhoneApp_ResearchTree self) =>
            SingletonManager<GameDataManager>.Instance.ResearchTree;

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_ResearchTree self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.BuildTabs();
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_ResearchTree self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_currentCategory = null;
            self.ReturnAllChildren(self.m_researchStreamPrefab, ref self.m_streamVisuals);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_ResearchTree self)
        {
            self.__base_RegisterEventsInternal();
            self.m_researchCategoryTabGroup.OnTabSelected.AddListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected));
            self.Tree.OnPackageUnlocked.AddListener(new Action<UID>(self.EVENT_OnPackageUnlocked));
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_ResearchTree self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_researchCategoryTabGroup.OnTabSelected.RemoveListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected));
            self.Tree.OnPackageUnlocked.RemoveListener(new Action<UID>(self.EVENT_OnPackageUnlocked));
        }

        [Restores(T, "EVENT_OnPackageUnlocked")]
        public static void EVENT_OnPackageUnlocked(UIMenu_PhoneApp_ResearchTree self, UID a_obj)
        {
            foreach (UIV_ResearchStream stream in self.m_streamVisuals)
                stream.Refresh();
        }

        [Restores(T, "EVENT_OnTabSelected")]
        public static void EVENT_OnTabSelected(UIMenu_PhoneApp_ResearchTree self, int a_arg1, UIV_Tab.IBaseData a_arg2)
        {
            if (a_arg2 is ResearchStreamCategories.Category category)
                self.OnCategorySelected(category);
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_ResearchTree self)
        {
            self.m_researchCategoryTabGroup.SetTab(0);
        }

        [Restores(T, "BuildTabs")]
        public static void BuildTabs(UIMenu_PhoneApp_ResearchTree self)
        {
            self.m_researchCategoryTabGroup.ClearTabs(false); // inlined natively
            self.m_categoryMap.Clear();
            ResearchTreeSO.Instance tree = self.Tree;
            foreach (ResearchTreeSO.ResearchStream stream in tree.Source.Tree)
            {
                // inlined Instance.IsStreamUnlocked
                if (stream.StreamStartsLocked &&
                    !ResearchTreeSO.Instance.__f_m_availableStreams(tree).Contains(ResearchTreeSO.ResearchStream.__f_m_id(stream)))
                    continue;
                if (!stream.Category.TryResolve(out ResearchStreamCategories.Category category)) continue;
                if (!self.m_categoryMap.ContainsKey(category))
                {
                    self.m_researchCategoryTabGroup.AddTab(category);
                    self.m_categoryMap[category] = new List<ResearchTreeSO.ResearchStream>();
                }
                self.m_categoryMap[category].Add(stream);
            }
        }

        // Native never stores m_currentCategory here (it is only cleared in OnDeactivateInternal).
        [Restores(T, "OnCategorySelected")]
        public static void OnCategorySelected(UIMenu_PhoneApp_ResearchTree self, ResearchStreamCategories.Category a_category)
        {
            if (self.m_currentCategory == a_category) return;
            if (!self.m_categoryMap.TryGetValue(a_category, out List<ResearchTreeSO.ResearchStream> streams)) return;
            self.ReturnAllChildren(self.m_researchStreamPrefab, ref self.m_streamVisuals);
            float step = self.m_researchStreamPrefab.RectTransform.rect.height + self.m_spaceBetweenStreams;
            Rect visibleRect = self.m_visibilityContainer.rect;
            float total = streams.Count * step;
            if (streams.Count > 1) total -= self.m_spaceBetweenStreams;
            float startY = 0f - visibleRect.height * 0.5f + total * 0.5f;
            float maxWidth = 0f;
            for (int i = 0; i < streams.Count; i++)
            {
                ResearchTreeSO.ResearchStream stream = streams[i];
                UIV_ResearchStream visual = self.CreatePooledChild(self.m_researchStreamPrefab, self.m_streamContainer);
                visual.Set(self, SingletonManager<GameDataManager>.Instance.ResearchTree, stream);
                if (!(maxWidth > visual.Width)) maxWidth = visual.Width;
                self.m_streamVisuals.Add(visual);
                visual.RectTransform.anchoredPosition = new Vector2(0f, startY - i * step);
            }
            // inlined natively (sizeDelta / GetParentSize / anchorMax / anchorMin)
            self.m_streamContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maxWidth);
            self.m_scrollRect.normalizedPosition = Vector2.zero; // inlined natively: SetNormalizedPosition(0, 0) and (0, 1)
            self.BuildNavigation();
        }

        [Restores(T, "BuildNavigation")]
        public static void BuildNavigation(UIMenu_PhoneApp_ResearchTree self)
        {
            int maxCount = 0;
            foreach (UIV_ResearchStream stream in self.m_streamVisuals)
            {
                stream.BuildHorizontalNavigation(); // inlined natively
                if (maxCount <= stream.m_entryVisuals.Count) maxCount = stream.m_entryVisuals.Count;
            }
            using (ThreadSafeListPool<UIS_Button>.Get(out List<UIS_Button> column))
            {
                for (int index = 0; index < maxCount; index++)
                {
                    column.Clear();
                    foreach (UIV_ResearchStream stream in self.m_streamVisuals)
                    {
                        if (stream.TryGetVisualAtIndex(index, out UIV_ResearchStreamItem item))
                            column.Add(item.Button);
                    }
                    // inlined UINavigationHelper.VerticalNavigation<UIS_Button>(column, 1, false)
                    int count = column.Count;
                    for (int i = 0; i < count; i++)
                    {
                        Navigation navigation = column[i].navigation;
                        navigation.mode = Navigation.Mode.Explicit;
                        if (i >= 1) navigation.selectOnUp = column[i - 1];
                        if (i + 1 < count) navigation.selectOnDown = column[i + 1];
                        column[i].navigation = navigation;
                    }
                }
                self.m_streamVisuals[0].m_entryVisuals[0].Select(true);
            }
        }
    }
}
