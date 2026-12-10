using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Commands;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Progression;
using Core.TechTree;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.History;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Style;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using Conversation = Core.GameData.Data.GameData_ConversationHistory.Conversation;
using LBInstance = Core.Progression.LeaderboardSO.Instance;

namespace GGT.Recovery.Menus
{
    // Phone app root menus, small types. Native: UIC_AppColour.txt, UIC_PhoneApp_Common.txt, UIMenu_PhoneApp_Goals.txt,
    // UIMenu_PhoneApp_Widgets.txt, UIMenu_PhoneApp_Collections_NestedType_*.txt, UIMenu_PhoneApp_Leaderboard.txt,
    // UIMenu_PhoneApp_History.txt (objdis 0x1806c1590..0x1806c2530).
    public static class R9PhoneRootAMisc
    {
        const string NS = "Core.UI.Menus.Phone.AppMenus.";
        const string LB = NS + "UIMenu_PhoneApp_Leaderboard";
        const string HI = NS + "UIMenu_PhoneApp_History";
        const string COL = NS + "UIMenu_PhoneApp_Collections";

        // ---- constructors ------------------------------------------------------------------------------------------

        // native: inlined UIComponentBase..ctor (word [this+72] = 0x0101), nothing else
        [Restores(NS + "UIC_AppColour", ".ctor")]
        public static void AppColour_Ctor(UIC_AppColour self)
        {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        [Restores(NS + "UIC_PhoneApp_Common", ".ctor")]
        public static void Common_Ctor(UIC_PhoneApp_Common self)
        {
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        // native: only the UIMenu_PhoneApp..ctor call (done by the placeholder's base chain)
        [Restores(NS + "UIMenu_PhoneApp_Goals", ".ctor")]
        public static void Goals_Ctor(UIMenu_PhoneApp_Goals self) { }

        [Restores(NS + "UIMenu_PhoneApp_Widgets", ".ctor")]
        public static void Widgets_Ctor(UIMenu_PhoneApp_Widgets self) { }

        [Restores(LB, ".ctor")]
        public static void Leaderboard_Ctor(UIMenu_PhoneApp_Leaderboard self) { }

        // native: empty bodies
        [Restores(COL + "/BespokeCollection", ".ctor")]
        public static void BespokeCollection_Ctor(UIMenu_PhoneApp_Collections.BespokeCollection self) { }

        [Restores(COL + "/Collection", ".ctor")]
        public static void Collection_Ctor(UIMenu_PhoneApp_Collections.Collection self) { }

        [Restores(COL + "/BespokeCollection/Category", "get_m_shouldSort")]
        public static bool BespokeCategory_get_m_shouldSort(UIMenu_PhoneApp_Collections.BespokeCollection.Category self) => false;

        // ---- UIMenu_PhoneApp_Leaderboard ---------------------------------------------------------------------------

        static FieldInfo s_bracketTableData;

        // LeaderboardSO.Brackets.Data.Length (Table<T>.Data is a stub in DWC.Core.Attributes.dll: read m_data)
        static int BracketCount(LeaderboardSO a_source)
        {
            object table = a_source.Brackets;
            if (table == null) throw new NullReferenceException();
            if (s_bracketTableData == null)
                s_bracketTableData = table.GetType().GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return ((Array)s_bracketTableData.GetValue(table)).Length;
        }

        [Restores(LB, "OnActivateInternal")]
        public static void Leaderboard_OnActivateInternal(UIMenu_PhoneApp_Leaderboard self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if (!(SingletonManager<GameDataManager>.Instance.m_leaderboard is LBInstance leaderboard))
                throw new Exception("UIMenu_PhoneApp_Leaderboard requires LeaderboardSO.Instance");
            self.m_leaderboardNavigation.Set(leaderboard);
            int bracket = LBInstance.__f_m_currentBracket(leaderboard);
            if (leaderboard.IsLeaderboardComplete)
                bracket = BracketCount(leaderboard.Source) - 1; // approx: Table<T>.Data read by reflection
            self.m_infoPanel.Set(bracket);
        }

        [Restores(LB, "RegisterEventsInternal")]
        public static void Leaderboard_RegisterEventsInternal(UIMenu_PhoneApp_Leaderboard self)
        {
            self.__base_RegisterEventsInternal();
            self.m_leaderboardNavigation.OnTabSubmitted.AddListener(self.EVENT_OnBracketSelected);
        }

        [Restores(LB, "DeregisterEventsInternal")]
        public static void Leaderboard_DeregisterEventsInternal(UIMenu_PhoneApp_Leaderboard self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_leaderboardNavigation.OnTabSubmitted.RemoveListener(self.EVENT_OnBracketSelected);
        }

        [Restores(LB, "EVENT_OnBracketSelected")]
        public static void Leaderboard_EVENT_OnBracketSelected(UIMenu_PhoneApp_Leaderboard self, int a_bracket)
        {
            self.m_infoPanel.Set(a_bracket);
        }

        // ---- UIMenu_PhoneApp_History -------------------------------------------------------------------------------

        [Restores(HI, ".ctor")]
        public static void History_Ctor(UIMenu_PhoneApp_History self)
        {
            self.m_groups = new List<UIV_MessageGroup>();
            self.m_items = new List<UIV_MessageItem>();
        }

        [Restores(HI, "OnActivateInternal")]
        public static void History_OnActivateInternal(UIMenu_PhoneApp_History self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshGroups();
        }

        [Restores(HI, "OnDeactivateInternal")]
        public static void History_OnDeactivateInternal(UIMenu_PhoneApp_History self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
        }

        [Restores(HI, "DoUpdateInternal")]
        public static void History_DoUpdateInternal(UIMenu_PhoneApp_History self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
        }

        [Restores(HI, "RefreshGroups")]
        public static void History_RefreshGroups(UIMenu_PhoneApp_History self)
        {
            self.ReturnAllChildren(self.m_groupPrefab, ref self.m_groups);
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ConversationHistory history);
            float padding = SingletonManager<UIStyleManager>.Instance.m_style.GetFloat("VerticalPadding", 0f); // approx: inlined UIStyleDef.GetFloat
            Vector3 position = Vector3.zero;
            float x = position.x;
            float y = position.y;
            foreach (Conversation conversation in GameData_ConversationHistory.__f_m_seenConversations(history))
            {
                UIV_MessageGroup group = self.CreatePooledChild(self.m_groupPrefab, self.m_groupContainer);
                // approx: IBindable<Conversation>.Bind (default interface body) expanded: set BindTarget, OnBindInternal
                group.BindTarget = conversation;
                group.OnBindInternal();
                group.RectTransform.anchoredPosition = new Vector2(x, y);
                group.OnSubmitted.AddListener(self.OnGroupSubmitted);
                y -= group.RectTransform.rect.height + padding;
                self.m_groups.Add(group);
            }
            self.m_itemVisual.Deactivate(true);
            self.m_groupVisual.Activate(true);
        }

        [Restores(HI, "OnGroupSubmitted")]
        public static void History_OnGroupSubmitted(UIMenu_PhoneApp_History self, UIVisualButton a_obj)
        {
            if (a_obj is UIV_MessageGroup group)
                self.SelectConversation(group.BindTarget);
        }

        [Restores(HI, "SelectConversation")]
        public static void History_SelectConversation(UIMenu_PhoneApp_History self, Conversation a_conversation)
        {
            self.ReturnAllChildren(self.m_itemPrefab, ref self.m_items);
            float padding = SingletonManager<UIStyleManager>.Instance.m_style.GetFloat("VerticalPadding", 0f); // approx: inlined UIStyleDef.GetFloat
            Vector3 position = Vector3.zero;
            float x = position.x;
            float y = position.y;
            LocalizedString[] strings = a_conversation.Dialog.GetStrings();
            for (int i = 0; i < strings.Length; i++)
            {
                LocalizedString text = strings[i];
                UIV_MessageItem item = self.CreatePooledChild(self.m_itemPrefab, self.m_itemContainer);
                item.Set(text);
                item.RectTransform.anchoredPosition = new Vector2(x, y);
                y -= item.RectTransform.rect.height + padding;
                self.m_items.Add(item);
            }
            self.m_itemContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Abs(y) - padding); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            self.m_itemVisual.Activate(true);
            self.m_groupVisual.Deactivate(true);
        }
    }

    // Native: UIMenu_PhoneApp_Tech.txt (objdis 0x1806cb790..0x1806cd3a0).
    public static class R9PhoneRootATech
    {
        const string TE = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Tech";

        [Restores(TE, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Tech self) { }

        [Restores(TE, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Tech self)
        {
            self.__base_CreateInternal();
            // inlined UIV_TechMode.InitializeMode(this)
            self.m_packageMode.TechMenu = self;
            self.m_rebuyMode.TechMenu = self;
        }

        [Restores(TE, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Tech self)
        {
            self.__base_RegisterEventsInternal();
            self.m_packageButton.OnSubmitted.AddListener(self.EVENT_OnPackageSubmit);
            self.m_rebuyButton.OnSubmitted.AddListener(self.EVENT_OnRebuySubmit);
            self.m_packagePrompt.OnTriggered.AddListener(self.EVENT_OnPackagePrompt);
            self.m_rebuyPrompt.OnTriggered.AddListener(self.EVENT_OnRebuyPrompt);
            SingletonManager<GameDataManager>.Instance.TechTree.OnPackageUnlocked.AddListener(self.EVENT_OnPackageUnlocked);
            self.m_rebuyMode.m_categories.OnRefresh.AddListener(self.EVENT_OnCategoryRefresh);
        }

        [Restores(TE, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Tech self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_packageButton.OnSubmitted.RemoveListener(self.EVENT_OnPackageSubmit);
            self.m_rebuyButton.OnSubmitted.RemoveListener(self.EVENT_OnRebuySubmit);
            self.m_packagePrompt.OnTriggered.RemoveListener(self.EVENT_OnPackagePrompt);
            self.m_rebuyPrompt.OnTriggered.RemoveListener(self.EVENT_OnRebuyPrompt);
            SingletonManager<GameDataManager>.Instance.TechTree.OnPackageUnlocked.RemoveListener(self.EVENT_OnPackageUnlocked);
            self.m_rebuyMode.m_categories.OnRefresh.RemoveListener(self.EVENT_OnCategoryRefresh);
        }

        [Restores(TE, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Tech self)
        {
            if (!self.m_activeMode) return;
            self.m_activeMode.OnModeFocused();
            if (self.m_activeMode == self.m_packageMode)
            {
                self.m_packagePrompt.Deactivate(true);
                self.m_rebuyPrompt.Activate(true);
            }
            else
            {
                self.m_packagePrompt.Activate(true);
                self.m_rebuyPrompt.Deactivate(true);
            }
        }

        [Restores(TE, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Tech self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.SetMode(self.m_packageMode);
            RefreshNotify(self);
            self.m_rebuyNotificationCallout.alpha = 0f;
        }

        [Restores(TE, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Tech self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            if (self.m_activeMode) self.m_activeMode.Deactivate(false);
            self.m_activeMode = null;
            if (self.m_rebuySequence != null && self.m_rebuySequence.active) self.m_rebuySequence.Kill(false);
            CMD_MarkAsSeen.SendPendingSeen(self.OwnerActorId);
        }

        [Restores(TE, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_Tech self)
        {
            if (self.m_activeMode) return self.m_activeMode.TryBack();
            return true;
        }

        [Restores(TE, "GetModeInfo")]
        public static void GetModeInfo(UIMenu_PhoneApp_Tech self, UIV_TechMode a_mode, out UIV_ButtonWrapper a_wrapper, out UIV_ContextPrompt a_prompt)
        {
            if (a_mode == self.m_packageMode)
            {
                a_prompt = self.m_packagePrompt;
                a_wrapper = self.m_packageButton;
                return;
            }
            if (a_mode == self.m_rebuyMode)
            {
                a_prompt = self.m_rebuyPrompt;
                a_wrapper = self.m_rebuyButton;
                return;
            }
            throw new Exception("Unknown mode type");
        }

        [Restores(TE, "SetMode")]
        public static void SetMode(UIMenu_PhoneApp_Tech self, UIV_TechMode a_mode)
        {
            if (self.m_activeMode == a_mode) return;
            if (self.m_activeMode)
            {
                self.m_activeMode.Deactivate(false);
                self.GetModeInfo(self.m_activeMode, out UIV_ButtonWrapper oldWrapper, out UIV_ContextPrompt oldPrompt);
                // inlined UIV_ButtonWrapper.Toggle(false)
                oldWrapper.m_toggled = false;
                oldWrapper.RefreshToggleState();
                oldPrompt.Activate(true);
            }
            self.m_activeMode = a_mode;
            self.m_activeMode.Activate(false);
            self.GetModeInfo(a_mode, out UIV_ButtonWrapper wrapper, out UIV_ContextPrompt prompt);
            wrapper.m_toggled = true;
            wrapper.RefreshToggleState();
            prompt.Deactivate(true);
            self.m_tintImage.color = self.m_activeMode.m_colour;
            if (self.m_focus == Core.UI.UIBehaviour.EState.True)
                self.m_activeMode.OnModeFocused();
        }

        [Restores(TE, "EVENT_OnPackageSubmit")]
        public static void EVENT_OnPackageSubmit(UIMenu_PhoneApp_Tech self, UIV_ButtonWrapper a_wrapper) => self.SetMode(self.m_packageMode);

        [Restores(TE, "EVENT_OnRebuySubmit")]
        public static void EVENT_OnRebuySubmit(UIMenu_PhoneApp_Tech self, UIV_ButtonWrapper a_wrapper) => self.SetMode(self.m_rebuyMode);

        [Restores(TE, "EVENT_OnPackagePrompt")]
        public static void EVENT_OnPackagePrompt(UIMenu_PhoneApp_Tech self, UIV_ContextPrompt a_obj) => self.SetMode(self.m_packageMode);

        [Restores(TE, "EVENT_OnRebuyPrompt")]
        public static void EVENT_OnRebuyPrompt(UIMenu_PhoneApp_Tech self, UIV_ContextPrompt a_obj) => self.SetMode(self.m_rebuyMode);

        [Restores(TE, "EVENT_OnPackageUnlocked")]
        public static void EVENT_OnPackageUnlocked(UIMenu_PhoneApp_Tech self, UID a_obj)
        {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.TechTree;
            int playerId = self.OwnerActorId;
            if (techTree.HasUnseenRebuyItems(playerId, a_obj, out int count))
            {
                LocalizedString text = new LocalizedString("UI/TechTree/RebuyAvailable");
                text.SetParameter("VALUE", count);
                self.m_rebuyNotificationLabel.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
                self.m_rebuyNotificationCallout.alpha = 0f;
                RectTransform rect = self.m_rebuyNotificationCallout.transform as RectTransform;
                rect.anchoredPosition = new Vector2(0f, 15f);
                if (self.m_rebuySequence != null && self.m_rebuySequence.active) self.m_rebuySequence.Kill(false);
                self.m_rebuySequence = DOTween.Sequence();
                self.m_rebuySequence.Insert(0f, self.m_rebuyNotificationCallout.DOFade(1f, 0.3f)); // approx: inlined TweenSettingsExtensions.Insert
                self.m_rebuySequence.Insert(0f, rect.DOAnchorPosY(0f, 0.5f, false).SetEase(Ease.OutBounce)); // approx: inlined TweenSettingsExtensions.SetEase / Insert
                self.m_rebuySequence.Insert(3f, self.m_rebuyNotificationCallout.DOFade(0f, 0.3f)); // approx: inlined TweenSettingsExtensions.Insert
                self.m_rebuySequence.onComplete = self.EVENT_OnRebuySequenceComplete;
                self.m_rebuySequence.Play();
            }
            RefreshNotify(self);
        }

        [Restores(TE, "EVENT_OnRebuySequenceComplete")]
        public static void EVENT_OnRebuySequenceComplete(UIMenu_PhoneApp_Tech self) { }

        [Restores(TE, "EVENT_OnCategoryRefresh")]
        public static void EVENT_OnCategoryRefresh(UIMenu_PhoneApp_Tech self) => RefreshNotify(self);

        [Restores(TE, "RefreshRebuyNotification")]
        public static void RefreshRebuyNotification(UIMenu_PhoneApp_Tech self) => RefreshNotify(self);

        // shared native body (EVENT_OnCategoryRefresh and RefreshRebuyNotification are one folded function)
        static void RefreshNotify(UIMenu_PhoneApp_Tech self)
        {
            if (self.m_rebuyMode.m_categories.HasUnseenItems()) self.m_rebuyNotify.Activate(true);
            else self.m_rebuyNotify.Deactivate(true);
        }
    }
}
