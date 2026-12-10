using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Attributes;
using Core.Calendar.Agenda.Events;
using Core.Commands;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Progression;
using Core.TechTree.Package;
using Core.Todo;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.Leaderboards;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Style;
using Core.UI.Visuals;
using Core.UI.Visuals.Todo;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using LB = Core.Progression.LeaderboardSO;
using Inst = Core.Progression.LeaderboardSO.Instance;

namespace GGT.Recovery.Menus {
    // Phone leaderboard app visuals (ISIL UIV_Leaderboard*.txt): bracket tabs + progress bars, the bracket ranking list,
    // the challenge todo panel and the rewards panel.
    public static class R9PhoneSocialLeaderboards {
        const string NS = "Core.UI.Menus.Phone.AppMenus.Leaderboards.";
        const string TAB = NS + "UIV_LeaderboardTab";
        const string PROG = NS + "UIV_LeaderboardTabProgress";
        const string CHK = NS + "UIV_LeaderboardCheckpointElement";
        const string ELEM = NS + "UIV_LeaderboardElement";
        const string BRK = NS + "UIV_LeaderboardBracketPanel";
        const string INFO = NS + "UIV_LeaderboardInfoPanel";
        const string REW = NS + "UIV_LeaderboardRewardsPanel";
        const string NAV = NS + "UIV_LeaderboardNavigation";
        const string TODO = NS + "UIV_LeaderboardTodoPanel";

        static readonly FieldInfo s_bracketTableData =
            typeof(Table<LB.Bracket>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        // approx: Table<T>.Data (return m_data) is a stub in DWC.Core.Attributes.dll, which is not publicized; read the field
        static LB.Bracket[] Brackets(LB a_source) {
            if (a_source == null || a_source.Brackets == null) throw new NullReferenceException();
            LB.Bracket[] data = (LB.Bracket[])s_bracketTableData.GetValue(a_source.Brackets);
            if (data == null) throw new NullReferenceException();
            return data;
        }

        static int CurrentBracket(Inst a_leaderboard) => Inst.__f_m_currentBracket(a_leaderboard);

        // inlined everywhere natively: castclass of GameDataManager.m_leaderboard with a type-specific exception
        static Inst RequireInstance(string a_message) {
            Inst leaderboard = SingletonManager<GameDataManager>.Instance.m_leaderboard as Inst;
            if (leaderboard == null) throw new Exception(a_message);
            return leaderboard;
        }

        // ================================================================ UIV_LeaderboardTab

        [Restores(TAB, ".ctor")]
        public static void Tab_Ctor(UIV_LeaderboardTab self) { }

        // BracketIndex / IsSelected are auto-properties (working in the baseline): not restored.

        [Restores(TAB, "Set")]
        public static void Tab_Set(UIV_LeaderboardTab self, Inst a_leaderboard, int a_bracketIndex) {
            self.m_selectedGraphic.CrossFadeAlpha(0f, 0f, true);
            UIV_LeaderboardTab.__bf_BracketIndex(self) = a_bracketIndex;
            self.m_label.text = (a_bracketIndex + 1).ToString();
            self.Refresh(a_leaderboard);
        }

        [Restores(TAB, "SelectTab")]
        public static void Tab_SelectTab(UIV_LeaderboardTab self, bool a_isSelected) {
            UIV_LeaderboardTab.__bf_IsSelected(self) = a_isSelected;
            self.m_selectedGraphic.CrossFadeAlpha(a_isSelected ? 1f : 0f, 0.1f, true);
        }

        // Active marker on the current bracket, trophy on finished ones, button colours by past / current / future.
        [Restores(TAB, "Refresh")]
        public static void Tab_Refresh(UIV_LeaderboardTab self, Inst a_leaderboard) {
            int index = UIV_LeaderboardTab.__bf_BracketIndex(self);
            GameObject activeIcon = self.m_activeIcon.gameObject;
            if (a_leaderboard == null) throw new NullReferenceException();
            activeIcon.SetActive(index == CurrentBracket(a_leaderboard));
            self.m_trophyIcon.gameObject.SetActive(index < CurrentBracket(a_leaderboard));
            UIStyleProperty<UIStyleProperty_Button.Style>.Ref style = self.m_defaultStyle;
            if (index > CurrentBracket(a_leaderboard)) style = self.m_futureStyle;
            else if (index < CurrentBracket(a_leaderboard)) style = self.m_completedStyle;
            var button = self.Button;
            if (style.TryGetValue(out UIStyleProperty_Button.Style value))
                button.colors = value.Colours;
        }

        // ================================================================ UIV_LeaderboardTabProgress

        [Restores(PROG, ".ctor")]
        public static void Prog_Ctor(UIV_LeaderboardTabProgress self) { }

        // Width of the foreground bar = a_progress of the background bar's width.
        [Restores(PROG, "SetProgress")]
        public static void Prog_SetProgress(UIV_LeaderboardTabProgress self, float a_progress) {
            Rect bgRect = self.m_bgImage.rectTransform.rect;
            // native: sizeDelta = (bgWidth * a_progress - GetParentSize().x * (anchorMax.x - anchorMin.x), sizeDelta.y)
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors (GetParentSize is private)
            self.m_fgImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, bgRect.width * a_progress);
        }

        [Restores(PROG, "Refresh")]
        public static void Prog_Refresh(UIV_LeaderboardTabProgress self, Inst a_leaderboard) {
            if (a_leaderboard == null) throw new NullReferenceException();
            int current = CurrentBracket(a_leaderboard);
            if (self.m_bracketIndex == current) self.SetProgress(a_leaderboard.GetBracketProgress().Item2 / 100f);
            else if (self.m_bracketIndex < current) self.SetProgress(1f);
            else self.SetProgress(0f);
        }

        [Restores(PROG, "Set")]
        public static void Prog_Set(UIV_LeaderboardTabProgress self, Inst a_leaderboard, int a_bracketIndex) {
            self.m_bracketIndex = a_bracketIndex;
            if (a_leaderboard == null) throw new NullReferenceException();
            int current = CurrentBracket(a_leaderboard);
            if (a_bracketIndex == current) self.SetProgress(a_leaderboard.GetBracketProgress().Item2 / 100f);
            else if (a_bracketIndex < current) self.SetProgress(1f);
            else self.SetProgress(0f);
        }

        // ================================================================ UIV_LeaderboardCheckpointElement

        const string CHK_MSG = "UIV_LeaderboardCheckpointElement requires LeaderboardSO.Instance";

        [Restores(CHK, ".ctor")]
        public static void Chk_Ctor(UIV_LeaderboardCheckpointElement self) { }

        // Colour is an auto-property (working in the baseline): not restored.

        [Restores(CHK, "SetChallengeText")]
        public static void Chk_SetChallengeText(UIV_LeaderboardCheckpointElement self, LocalizedString a_text) {
            self.m_label.Set(a_text); // inlined natively
        }

        [Restores(CHK, "SetStarCount")]
        public static void Chk_SetStarCount(UIV_LeaderboardCheckpointElement self, int a_bracket) {
            self.m_bracket = a_bracket;
            Inst leaderboard = RequireInstance(CHK_MSG);
            LeaderboardChallenge challenge = Brackets(leaderboard.Source)[self.m_bracket].Challenge;
            LocalizedString text = challenge ? challenge.DisplayName : LocalizedString.Empty;
            self.m_label.Set(text); // inlined SetChallengeText
            self.Refresh();
        }

        [Restores(CHK, "Refresh")]
        public static void Chk_Refresh(UIV_LeaderboardCheckpointElement self) {
            Inst leaderboard = RequireInstance(CHK_MSG);
            int current = CurrentBracket(leaderboard);
            int bracket = self.m_bracket;
            bool locked = bracket >= current;
            bool isActive = false;
            if (!leaderboard.IsLeaderboardComplete) isActive = self.m_bracket == CurrentBracket(leaderboard);
            self.m_lockedIcon.SetActive(locked);
            Color colour;
            if (isActive) colour = self.m_activeColour;
            else if (bracket < current) colour = self.m_completedColour;
            else colour = self.m_lockedColour;
            UIV_LeaderboardCheckpointElement.__bf_Colour(self) = colour;
            self.m_tintBG.color = colour;
        }

        [Restores(CHK, "SetFocus")]
        public static void Chk_SetFocus(UIV_LeaderboardCheckpointElement self, bool a_isFocused) {
            self.Group.DOFade(a_isFocused ? 1f : 0.25f, 0.3f);
        }

        // ================================================================ UIV_LeaderboardElement

        const string ELEM_MSG = "UIV_LeaderboardElement requires LeaderboardSO.Instance";

        [Restores(ELEM, ".ctor")]
        public static void Elem_Ctor(UIV_LeaderboardElement self) { }

        [Restores(ELEM, "get_PLAYER_TOWN_NAME")]
        public static LocalizedString Elem_get_PLAYER_TOWN_NAME() => new LocalizedString("Data/PlayerTownName");

        [Restores(ELEM, "get_Index")]
        public static int Elem_get_Index(UIV_LeaderboardElement self) {
            Inst leaderboard = RequireInstance(ELEM_MSG);
            return leaderboard.Source.TownsPerBracket * self.m_bracketIndex + self.m_entryIndex;
        }

        // Position counted from the top town: total towns - Index.
        [Restores(ELEM, "get_ReversedIndex")]
        public static int Elem_get_ReversedIndex(UIV_LeaderboardElement self) {
            Inst leaderboard = RequireInstance(ELEM_MSG);
            LB source = leaderboard.Source;
            int total = Brackets(source).Length * source.TownsPerBracket; // inlined TotalTowns
            Inst leaderboard2 = RequireInstance(ELEM_MSG);                // inlined Index
            return total - leaderboard2.Source.TownsPerBracket * self.m_bracketIndex - self.m_entryIndex;
        }

        [Restores(ELEM, "Set")]
        public static void Elem_Set(UIV_LeaderboardElement self, int a_bracketIndex, int a_entryIndex) {
            self.m_bracketIndex = a_bracketIndex;
            self.m_isPlayer = false;
            self.m_entryIndex = a_entryIndex;
            self.Refresh();
        }

        [Restores(ELEM, "TryGetRankImage")]
        public static Sprite Elem_TryGetRankImage(UIV_LeaderboardElement self, int a_entryIndex) {
            if (a_entryIndex < self.m_rankImages.Length) return self.m_rankImages[a_entryIndex];
            return null;
        }

        [Restores(ELEM, "SetPlayer")]
        public static void Elem_SetPlayer(UIV_LeaderboardElement self) {
            self.m_isPlayer = true;
            self.m_bracketIndex = -1;
            self.m_entryIndex = -1;
            self.Refresh();
        }

        [Restores(ELEM, "Refresh")]
        public static void Elem_Refresh(UIV_LeaderboardElement self) {
            self.m_scoreLabel.text = LocalizationUtils.FormatNumber(self.GetScore());
            self.m_townNameLabel.Set(self.GetTownName()); // inlined natively
            self.m_bgElement.SetActive(self.m_isPlayer);
            self.m_playerContainer.SetActive(self.m_isPlayer);
        }

        [Restores(ELEM, "SetRank")]
        public static void Elem_SetRank(UIV_LeaderboardElement self, int a_index, int a_numPerBracket) {
            Sprite sprite = a_index < self.m_rankImages.Length ? self.m_rankImages[a_index] : null; // inlined TryGetRankImage
            self.m_rankImage.sprite = sprite;
            self.m_rankImage.gameObject.SetActive(self.m_rankImage.sprite);
            bool separator = false;
            if (!self.m_isPlayer) separator = a_index < a_numPerBracket - 1;
            self.m_separatorElement.SetActive(separator);
        }

        [Restores(ELEM, "GetRank")]
        public static int Elem_GetRank(UIV_LeaderboardElement self) {
            ILeaderboardInstance leaderboard = SingletonManager<GameDataManager>.Instance.m_leaderboard;
            if (!self.m_isPlayer) {
                int reversed = self.ReversedIndex;
                if (reversed > leaderboard.Rank) return self.ReversedIndex + 1;
                return self.ReversedIndex;
            }
            return leaderboard.Rank + 1;
        }

        // Rival towns: thumbs-up needed to pass this entry (running total); player: own total, clamped to the bracket maximum.
        [Restores(ELEM, "GetScore")]
        public static int Elem_GetScore(UIV_LeaderboardElement self) {
            Inst leaderboard = RequireInstance(ELEM_MSG);
            if (!self.m_isPlayer) {
                LB source = leaderboard.Source;
                int bracketIndex = self.m_bracketIndex;
                int entryIndex = self.m_entryIndex;
                if (source == null) throw new NullReferenceException();
                // inlined LeaderboardSO.GetRankRequiredToPass
                int total = 0;
                for (int bracket = 0; bracket < Brackets(source).Length; bracket++) {
                    for (int entry = 0; entry < source.TownsPerBracket; entry++) {
                        total += source.GetBracketData(bracket, entry).ThumbsUpRequired;
                        if (bracket == bracketIndex && entry == entryIndex) return total;
                    }
                }
                return total;
            }
            int score = leaderboard.GetTotalScore(out int bracketMin, out int bracketMax);
            if (score < 0) return 0;
            if (score > bracketMax) return bracketMax;
            return score;
        }

        [Restores(ELEM, "GetTownName")]
        public static LocalizedString Elem_GetTownName(UIV_LeaderboardElement self) {
            if (self.m_isPlayer) return new LocalizedString("Data/PlayerTownName");
            Inst leaderboard = RequireInstance(ELEM_MSG);
            int reversed = self.ReversedIndex;
            return new LocalizedString(string.Format("{0}{1}", leaderboard.Source.TownKey, reversed - 1));
        }

        [Restores(ELEM, "SetFocus")]
        public static void Elem_SetFocus(UIV_LeaderboardElement self, bool a_isFocused) {
            self.Group.DOFade(a_isFocused ? 1f : 0.25f, 0.3f);
        }

        // ================================================================ UIV_LeaderboardBracketPanel

        [Restores(BRK, ".ctor")]
        public static void Brk_Ctor(UIV_LeaderboardBracketPanel self) {
            self.m_activeElements = new List<UIV_LeaderboardElement>();
        }

        [Restores(BRK, "OnDeactivateInternal")]
        public static void Brk_OnDeactivateInternal(UIV_LeaderboardBracketPanel self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            self.m_leaderboardInstance = null;
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_activeElements);
        }

        [Restores(BRK, "RegisterEventsInternal")]
        public static void Brk_RegisterEventsInternal(UIV_LeaderboardBracketPanel self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.Event_OnRankChanged));
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_POSITION_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnPositionChanged));
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.Event_OnBracketChanged));
        }

        [Restores(BRK, "DeregisterEventsInternal")]
        public static void Brk_DeregisterEventsInternal(UIV_LeaderboardBracketPanel self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.Event_OnRankChanged));
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_POSITION_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnPositionChanged));
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.Event_OnBracketChanged));
        }

        // Title + "bracket N" label, one element per rival town of the bracket (top town first) and the player's own row.
        [Restores(BRK, "Set")]
        public static void Brk_Set(UIV_LeaderboardBracketPanel self, Inst a_leaderboard, int a_currentBracketIndex) {
            self.m_currentBracket = a_currentBracketIndex;
            self.m_leaderboardInstance = a_leaderboard;
            if (self.m_playerElement) {
                self.m_playerElement.Refresh();
            } else {
                self.m_playerElement = self.m_parent.CreatePooledChild(self.m_elementPrefab, (Transform)self.m_elementContainer); // inlined GetElement
                self.m_playerElement.SetPlayer(); // inlined
                self.m_playerElement.Deactivate(true);
            }
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_activeElements); // inlined ReturnActiveElements
            if (a_leaderboard == null) throw new NullReferenceException();
            LeaderboardChallenge challenge = Brackets(a_leaderboard.Source)[a_currentBracketIndex].Challenge;
            if (challenge == null) throw new NullReferenceException();
            self.m_bracketTitleLabel.Set(challenge.DisplayName); // inlined
            self.m_currentBracketString.SetParameter("VALUE", a_currentBracketIndex + 1);
            self.m_currentBracketLabel.Set(self.m_currentBracketString); // inlined
            for (int i = a_leaderboard.Source.TownsPerBracket - 1; i >= 0; i--) {
                UIV_LeaderboardElement element = self.m_parent.CreatePooledChild(self.m_elementPrefab, (Transform)self.m_elementContainer);
                element.Set(a_currentBracketIndex, i); // inlined
                self.m_activeElements.Add(element);
            }
            self.Sort();
        }

        [Restores(BRK, "ReturnActiveElements")]
        public static void Brk_ReturnActiveElements(UIV_LeaderboardBracketPanel self) {
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_activeElements);
        }

        [Restores(BRK, "GetElement")]
        public static UIV_LeaderboardElement Brk_GetElement(UIV_LeaderboardBracketPanel self) {
            return self.m_parent.CreatePooledChild(self.m_elementPrefab, (Transform)self.m_elementContainer);
        }

        // Ranks the rows; the player's row is shown (and slotted in at its position) only from its own bracket upwards.
        [Restores(BRK, "Sort")]
        public static void Brk_Sort(UIV_LeaderboardBracketPanel self) {
            Inst leaderboard = self.m_leaderboardInstance;
            if (leaderboard == null) throw new NullReferenceException();
            int playerBracket;
            int position;
            if (!leaderboard.IsLeaderboardComplete) {
                int perBracket = leaderboard.Source.TownsPerBracket;
                playerBracket = CurrentBracket(leaderboard);
                position = leaderboard.GetPositionInBracket(Inst.__f_m_scoreInBracket(leaderboard), playerBracket,
                    perBracket * playerBracket, perBracket - 1 + perBracket * playerBracket);
            } else {
                playerBracket = CurrentBracket(leaderboard) - 1;
                position = leaderboard.Source.TownsPerBracket;
            }
            int playerIndex = self.m_leaderboardInstance.Source.TownsPerBracket - position;
            int numPerBracket = self.m_leaderboardInstance.Source.TownsPerBracket;
            if (playerBracket < self.m_currentBracket) {
                self.m_playerElement.Deactivate(true);
                for (int i = 0; i < self.m_activeElements.Count; i++)
                    self.m_activeElements[i].SetRank(i, numPerBracket);
                return;
            }
            self.m_playerElement.Activate(true);
            if (playerBracket != self.m_currentBracket) playerIndex = 0;
            self.m_playerElement.transform.SetSiblingIndex(playerIndex);
            self.m_playerElement.SetRank(playerIndex, numPerBracket + 1);
            int rank = 0;
            for (int i = 0; i < self.m_activeElements.Count; i++) {
                int index = rank == playerIndex ? rank + 1 : rank;
                self.m_activeElements[i].SetRank(index, numPerBracket + 1);
                rank = index + 1;
            }
        }

        [Restores(BRK, "Event_OnBracketChanged")]
        public static void Brk_Event_OnBracketChanged(UIV_LeaderboardBracketPanel self, UID a_eventId, GameEvent_Trigger a_data) { }

        [Restores(BRK, "EVENT_OnPositionChanged")]
        public static void Brk_EVENT_OnPositionChanged(UIV_LeaderboardBracketPanel self, UID a_eventId, GameEvent_Trigger a_data) => self.Sort();

        [Restores(BRK, "Event_OnRankChanged")]
        public static void Brk_Event_OnRankChanged(UIV_LeaderboardBracketPanel self, UID a_eventId, GameEvent_Trigger a_data) {
            self.m_playerElement.Refresh();
        }

        // ================================================================ UIV_LeaderboardInfoPanel

        [Restores(INFO, ".ctor")]
        public static void Info_Ctor(UIV_LeaderboardInfoPanel self) { }

        [Restores(INFO, "Set")]
        public static void Info_Set(UIV_LeaderboardInfoPanel self, int a_currentBracket) {
            self.m_currentBracket = a_currentBracket;
            Inst leaderboard = RequireInstance("UIV_LeaderboardInfoPanel requires LeaderboardSO.Instance");
            LeaderboardChallenge challenge = Brackets(leaderboard.Source)[self.m_currentBracket].Challenge;
            if (!challenge) return;
            self.m_bracketPanel.Set(leaderboard, self.m_currentBracket);
            self.m_todoPanel.Set(leaderboard, self.m_currentBracket, challenge);
            using (ThreadSafeListPool<PackageContents>.Get(out List<PackageContents> rewards)) {
                if (self.m_currentBracket < Brackets(leaderboard.Source).Length - 1)
                    rewards.Add(leaderboard.GetTierUnlockReward(self.m_currentBracket + 1));
                rewards.AddRange(challenge.Rewards);
                self.m_rewardsPanel.Set(self.m_currentBracket, challenge, rewards);
            }
        }

        // ================================================================ UIV_LeaderboardRewardsPanel

        [Restores(REW, ".ctor")]
        public static void Rew_Ctor(UIV_LeaderboardRewardsPanel self) {
            self.m_activeItems = new List<UIV_PackageContentsItem>();
        }

        [Restores(REW, "OnDeactivateInternal")]
        public static void Rew_OnDeactivateInternal(UIV_LeaderboardRewardsPanel self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            self.m_parent.ReturnAllChildren(self.m_packageContentsItemPrefab, ref self.m_activeItems);
        }

        [Restores(REW, "Set")]
        public static void Rew_Set(UIV_LeaderboardRewardsPanel self, int a_currentBracket, LeaderboardChallenge a_bracketChallenge,
            List<PackageContents> a_challengeRewards) {
            if (a_bracketChallenge == null) throw new NullReferenceException();
            self.m_rewardsDescription.Set(a_bracketChallenge.VisibleDisplayDescription); // inlined
            self.m_parent.ReturnAllChildren(self.m_packageContentsItemPrefab, ref self.m_activeItems);
            bool claimed = false;
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is Inst leaderboard)
                claimed = a_currentBracket < CurrentBracket(leaderboard);
            foreach (PackageContents contents in a_challengeRewards) {
                UIV_PackageContentsItem item = self.m_parent.CreatePooledChild(self.m_packageContentsItemPrefab, (Transform)self.m_container);
                item.Set(contents, claimed);
                self.m_activeItems.Add(item);
            }
        }

        // ================================================================ UIV_LeaderboardNavigation

        [Restores(NAV, ".ctor")]
        public static void Nav_Ctor(UIV_LeaderboardNavigation self) {
            self.m_tabVisuals = new List<UIV_LeaderboardTab>();
            self.m_progressVisuals = new List<UIV_LeaderboardTabProgress>();
            self.OnTabSubmitted = new Callback<int>();
        }

        [Restores(NAV, "set_CurrentTab")]
        public static void Nav_set_CurrentTab(UIV_LeaderboardNavigation self, UIV_LeaderboardTab value) {
            if (self.m_currentTab) self.m_currentTab.SelectTab(false); // inlined
            self.m_currentTab = value;
            if (self.m_currentTab) {
                self.m_currentTab.SelectTab(true); // inlined
                self.m_currentTabIndex = self.m_tabVisuals.IndexOf(self.m_currentTab);
                self.OnTabSubmitted?.Invoke(self.m_currentTab.BracketIndex);
            } else {
                self.m_currentTabIndex = -1;
            }
        }

        [Restores(NAV, "set_CurrentTabIndex")]
        public static void Nav_set_CurrentTabIndex(UIV_LeaderboardNavigation self, int value) {
            int index = Mathf.Clamp(value, 0, self.m_tabVisuals.Count - 1);
            self.CurrentTab = self.m_tabVisuals[index];
        }

        [Restores(NAV, "RegisterEventsInternal")]
        public static void Nav_RegisterEventsInternal(UIV_LeaderboardNavigation self) {
            self.m_leftPrompt.OnTriggered.AddListener(self.EVENT_OnLeft);
            self.m_rightPrompt.OnTriggered.AddListener(self.EVENT_OnRight);
        }

        [Restores(NAV, "DeregisterEventsInternal")]
        public static void Nav_DeregisterEventsInternal(UIV_LeaderboardNavigation self) {
            self.m_leftPrompt.OnTriggered.RemoveListener(self.EVENT_OnLeft);
            self.m_rightPrompt.OnTriggered.RemoveListener(self.EVENT_OnRight);
        }

        [Restores(NAV, "EVENT_OnRight")]
        public static void Nav_EVENT_OnRight(UIV_LeaderboardNavigation self, UIV_ContextPrompt a_obj) {
            self.CurrentTabIndex = self.m_currentTabIndex + 1;
        }

        [Restores(NAV, "EVENT_OnLeft")]
        public static void Nav_EVENT_OnLeft(UIV_LeaderboardNavigation self, UIV_ContextPrompt a_obj) {
            self.CurrentTabIndex = self.m_currentTabIndex - 1;
        }

        // One progress bar + one tab per bracket.
        [Restores(NAV, "Initialize")]
        public static void Nav_Initialize(UIV_LeaderboardNavigation self, Inst a_leaderboard) {
            self.m_initialized = true;
            if (a_leaderboard == null) throw new NullReferenceException();
            for (int i = 0; i < Brackets(a_leaderboard.Source).Length; i++) {
                UIV_LeaderboardTabProgress progress = self.m_parent.CreatePooledChild(self.m_progressPrefab, (Transform)self.m_container);
                progress.Set(a_leaderboard, i); // inlined
                self.m_progressVisuals.Add(progress);
                UIV_LeaderboardTab tab = self.m_parent.CreatePooledChild(self.m_tabPrefab, (Transform)self.m_container);
                tab.Set(a_leaderboard, i); // inlined
                self.m_tabVisuals.Add(tab);
                tab.OnSubmitted.AddListener(self.EVENT_OnTabSubmitted);
            }
        }

        [Restores(NAV, "Set")]
        public static void Nav_Set(UIV_LeaderboardNavigation self, Inst a_leaderboard) {
            if (!self.m_initialized) self.Initialize(a_leaderboard);
            foreach (UIV_LeaderboardTabProgress progress in self.m_progressVisuals)
                progress.Refresh(a_leaderboard); // inlined
            self.CurrentTab = null;
            for (int i = 0; i < self.m_tabVisuals.Count; i++) {
                UIV_LeaderboardTab tab = self.m_tabVisuals[i];
                tab.Refresh(a_leaderboard);
                tab.SelectTab(false); // inlined
            }
            if (a_leaderboard == null) throw new NullReferenceException();
            self.CurrentTabIndex = CurrentBracket(a_leaderboard);
        }

        [Restores(NAV, "EVENT_OnTabSubmitted")]
        public static void Nav_EVENT_OnTabSubmitted(UIV_LeaderboardNavigation self, UIVisualButton a_obj) {
            if (a_obj is UIV_LeaderboardTab tab) self.CurrentTab = tab;
        }

        // ================================================================ UIV_LeaderboardTodoPanel

        [Restores(TODO, ".ctor")]
        public static void Todo_Ctor(UIV_LeaderboardTodoPanel self) {
            self.m_padding = 60f;
        }

        [Restores(TODO, "get_CanPin")]
        public static bool Todo_get_CanPin(UIV_LeaderboardTodoPanel self) => self.OwnerPlayerId == ELocalPlayerId.Primary;

        [Restores(TODO, "OnDeactivateInternal")]
        public static void Todo_OnDeactivateInternal(UIV_LeaderboardTodoPanel self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            self.m_activeTodoList = null;
        }

        [Restores(TODO, "RegisterEventsInternal")]
        public static void Todo_RegisterEventsInternal(UIV_LeaderboardTodoPanel self) {
            if (self.OwnerPlayerId == ELocalPlayerId.Primary) // inlined CanPin
                self.m_contextPromptButton.OnSubmitted.AddListener(self.EVENT_OnHideToggle);
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.AddEventListener<TodoPinModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnTodoChanged));
        }

        [Restores(TODO, "DeregisterEventsInternal")]
        public static void Todo_DeregisterEventsInternal(UIV_LeaderboardTodoPanel self) {
            self.m_list.Clear();
            if (self.OwnerPlayerId == ELocalPlayerId.Primary) // inlined CanPin
                self.m_contextPromptButton.OnSubmitted.RemoveListener(self.EVENT_OnHideToggle);
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<TodoPinModule.Component>(self.OwnerActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnTodoChanged));
        }

        [Restores(TODO, "EVENT_OnHideToggle")]
        public static void Todo_EVENT_OnHideToggle(UIV_LeaderboardTodoPanel self) {
            if (self.m_activeTodoList == null) return;
            if (!self.m_contextPromptButton.IsActive()) return;
            CMD_SetTodoVisibleState.Run(self.OwnerActorId, self.m_activeTodoList.Source);
        }

        [Restores(TODO, "EVENT_OnTodoChanged")]
        public static void Todo_EVENT_OnTodoChanged(UIV_LeaderboardTodoPanel self, int a_id) {
            if (self.m_activeTodoList == null) return;
            if (!self.m_contextPromptButton.IsActive()) return;
            bool hidden = TodoPinModule.Component.IsHidden(self.OwnerActorId, self.m_activeTodoList.Source);
            self.m_contextPromptButton.ImageButton.m_image.sprite = hidden ? self.m_hideSprite : self.m_showSprite;
        }

        // Past bracket: "done" container; future bracket: "locked" text; current bracket: the challenge todo list with its
        // show / hide pin button, or the "waiting" text while no challenge todo is running.
        [Restores(TODO, "Set")]
        public static void Todo_Set(UIV_LeaderboardTodoPanel self, Inst a_leaderboard, int a_currentBracket, LeaderboardChallenge a_bracketChallenge) {
            self.m_list.Clear();
            self.m_activeTodoList = null;
            if (a_leaderboard == null) throw new NullReferenceException();
            if (a_currentBracket != CurrentBracket(a_leaderboard)) {
                self.m_activeContainer.SetActive(false);
                self.m_promptContainer.SetActive(false);
                self.m_contextPromptButton.Deactivate(false);
                if (a_currentBracket < CurrentBracket(a_leaderboard)) {
                    self.m_pastContainer.SetActive(true);
                    self.m_futureContainer.SetActive(false);
                    return;
                }
                self.m_pastContainer.SetActive(false);
                self.m_futureContainer.SetActive(true);
                self.m_futureLabel.Set(self.m_futureText); // inlined
                return;
            }
            if (!a_leaderboard.TryGetCurrentActiveTodo(out TodoList.Instance todo)) {
                self.m_promptContainer.SetActive(false);
                self.m_contextPromptButton.Deactivate(false);
                self.m_activeContainer.SetActive(false);
                self.m_pastContainer.SetActive(false);
                self.m_futureContainer.SetActive(true);
                LocalizedString text = a_currentBracket == CurrentBracket(a_leaderboard) ? self.m_waitingForBossText : self.m_futureText;
                self.m_futureLabel.Set(text); // inlined
                return;
            }
            self.m_activeTodoList = todo;
            if (todo != null) { // inlined BuildChallengeTodoList
                self.m_list.Bind(self, todo);
                float position = 0f;
                self.m_list.SetPosition(ref position, false);
            }
            self.m_contextPromptButton.Activate(false);
            self.m_promptContainer.SetActive(self.OwnerPlayerId == ELocalPlayerId.Primary); // inlined CanPin
            int owner = self.OwnerActorId;
            bool hidden = TodoPinModule.Component.IsHidden(owner, todo.Source);
            self.m_contextPromptButton.ImageButton.m_image.sprite = hidden ? self.m_hideSprite : self.m_showSprite;
            self.m_activeContainer.SetActive(true);
            self.m_pastContainer.SetActive(false);
            self.m_futureContainer.SetActive(false);
        }

        [Restores(TODO, "BuildChallengeTodoList")]
        public static void Todo_BuildChallengeTodoList(UIV_LeaderboardTodoPanel self, TodoList.Instance a_todoList) {
            if (a_todoList == null) return;
            self.m_list.Bind(self, a_todoList);
            float position = 0f;
            self.m_list.SetPosition(ref position, false);
        }

        [Restores(TODO, "GetGroup")]
        public static UIV_TodoList Todo_GetGroup(UIV_LeaderboardTodoPanel self, RectTransform a_container) =>
            self.m_parent.CreatePooledChild(self.m_todoGroupPrefab, (Transform)a_container);

        [Restores(TODO, "ReturnGroup")]
        public static void Todo_ReturnGroup(UIV_LeaderboardTodoPanel self, UIV_TodoList a_list) =>
            self.m_parent.ReturnPooledChild(self.m_todoGroupPrefab, a_list);

        [Restores(TODO, "GetItem")]
        public static UIV_TodoListItem Todo_GetItem(UIV_LeaderboardTodoPanel self, RectTransform a_container) =>
            self.m_parent.CreatePooledChild(self.m_todoListItemPrefab, (Transform)a_container);

        [Restores(TODO, "ReturnItem")]
        public static void Todo_ReturnItem(UIV_LeaderboardTodoPanel self, UIV_TodoListItem a_list) =>
            self.m_parent.ReturnPooledChild(self.m_todoListItemPrefab, a_list);
    }
}
