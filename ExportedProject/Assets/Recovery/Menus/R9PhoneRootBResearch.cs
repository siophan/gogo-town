using System;
using System.Collections.Generic;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.ResearchTree;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Research;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Research.txt. Fields: m_streamItemPrefab +232, m_streamListContainer +240,
    // m_researchEntryItemPrefab +248, m_entryListContainer +256, m_currentStream +264, m_streamItems +272,
    // m_entryItems +280, m_streamSelection +288. TryBack is already restored (RestoredPhoneBackNavigationCodex).
    public static class R9PhoneRootBResearch
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Research";

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Research self)
        {
            self.m_streamItems = new List<UIS_ResearchStreamItem>();
            self.m_entryItems = new List<UIS_ResearchEntryItem>();
        }

        [Restores(T, "get_Tree")]
        public static ResearchTreeSO.Instance get_Tree(UIMenu_PhoneApp_Research self) =>
            SingletonManager<GameDataManager>.Instance.ResearchTree;

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Research self)
        {
            self.__base_CreateInternal();
            // the delegate is the cached <>c.<CreateInternal>b__11_0 natively
            self.m_streamSelection = new UISelectionGroup<UIS_ResearchStreamItem, ResearchTreeSO.ResearchStream>(
                self.OwnerPlayerId, self.m_streamListContainer,
                new UISelectionGroup<UIS_ResearchStreamItem, ResearchTreeSO.ResearchStream>.GetDataDelegate(p => p.Stream),
                false, null);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Research self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.BuildStreamList();
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Research self)
        {
            self.__base_RegisterEventsInternal();
            self.m_streamSelection.RegisterEvents(true);
            self.Tree.OnPackageUnlocked.AddListener(new Action<UID>(self.EVENT_OnPackageUnlocked));
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                ego.OnChanged.AddListener(new Action<int, int>(self.EVENT_OnEGOChanged));
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Research self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_streamSelection.DeregisterEvents();
            self.Tree.OnPackageUnlocked.RemoveListener(new Action<UID>(self.EVENT_OnPackageUnlocked)); // inlined natively
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                ego.OnChanged.RemoveListener(new Action<int, int>(self.EVENT_OnEGOChanged)); // inlined natively
            self.ReturnAllChildren(self.m_streamItemPrefab, ref self.m_streamItems);
            self.ReturnAllChildren(self.m_researchEntryItemPrefab, ref self.m_entryItems);
            self.m_currentStream = null;
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Research self)
        {
            self.m_streamSelection.ResumeSelection();
        }

        [Restores(T, "BuildStreamList")]
        public static void BuildStreamList(UIMenu_PhoneApp_Research self)
        {
            self.ReturnAllChildren(self.m_streamItemPrefab, ref self.m_streamItems);
            ResearchTreeSO.Instance tree = self.Tree;
            foreach (ResearchTreeSO.ResearchStream stream in tree.Source.Tree)
            {
                if (stream.StreamStartsLocked &&
                    !ResearchTreeSO.Instance.__f_m_availableStreams(tree).Contains(ResearchTreeSO.ResearchStream.__f_m_id(stream)))
                    continue;
                UIS_ResearchStreamItem item = self.CreatePooledChild(self.m_streamItemPrefab, self.m_streamListContainer);
                item.Set(stream);
                self.m_streamItems.Add(item);
                item.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnItemSubmitted));
            }
        }

        [Restores(T, "EVENT_OnItemSubmitted")]
        public static void EVENT_OnItemSubmitted(UIMenu_PhoneApp_Research self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj is UIS_ResearchStreamItem item)
                self.BuildEntryList(item.Stream);
        }

        [Restores(T, "BuildEntryList")]
        public static void BuildEntryList(UIMenu_PhoneApp_Research self, ResearchTreeSO.ResearchStream a_stream)
        {
            if (self.m_currentStream == a_stream) return;
            self.m_currentStream = a_stream;
            self.ReturnAllChildren(self.m_researchEntryItemPrefab, ref self.m_entryItems);
            foreach (ResearchTreeSO.TreeEntry entry in a_stream.Entries)
            {
                UIS_ResearchEntryItem item = self.CreatePooledChild(self.m_researchEntryItemPrefab, self.m_entryListContainer);
                item.Set(self.Tree, a_stream, entry);
                self.m_entryItems.Add(item);
                item.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnEntrySubmitted));
            }
        }

        [Restores(T, "EVENT_OnEntrySubmitted")]
        public static void EVENT_OnEntrySubmitted(UIMenu_PhoneApp_Research self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj is UIS_ResearchEntryItem item)
                self.Tree.TryPurchaseEntry(ResearchTreeSO.TreeEntry.__f_m_id(item.m_entry)); // Entry.ID inlined
        }

        [Restores(T, "RefreshAllEntries")]
        public static void RefreshAllEntries(UIMenu_PhoneApp_Research self)
        {
            foreach (UIS_ResearchEntryItem item in self.m_entryItems)
                item.RefreshState();
        }

        [Restores(T, "EVENT_OnPackageUnlocked")]
        public static void EVENT_OnPackageUnlocked(UIMenu_PhoneApp_Research self, UID a_obj) => self.RefreshAllEntries();

        [Restores(T, "EVENT_OnEGOChanged")]
        public static void EVENT_OnEGOChanged(UIMenu_PhoneApp_Research self, int a_arg1, int a_arg2) => self.RefreshAllEntries();
    }
}
