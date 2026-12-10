using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Progression;
using Core.Progression.UI;
using Core.Story;
using Core.Utils;

namespace GGT.Recovery.States {
    // HUD rank widget (ISIL UIV_LeaderboardRank.txt): "#rank" and the global score, visible while the leaderboard is active.
    public static class RestoredLeaderboardRankView {
        const string RV = "Core.Progression.UI.UIV_LeaderboardRank";

        [Restores(RV, ".ctor")]
        public static void Ctor(UIV_LeaderboardRank self) { }

        [Restores(RV, "get_DesiredActiveState")]
        public static bool get_DesiredActiveState(UIV_LeaderboardRank self) => LeaderboardSO.IsActive;

        [Restores(RV, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_LeaderboardRank self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            Refresh(self);
        }

        [Restores(RV, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_LeaderboardRank self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                LeaderboardSO.RANK_EVENT, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnRankChanged));
            SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.AddListener(self.EVENT_OnFlagChanged);
        }

        [Restores(RV, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_LeaderboardRank self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                LeaderboardSO.RANK_EVENT, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnRankChanged));
            SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.RemoveListener(self.EVENT_OnFlagChanged);
        }

        [Restores(RV, "EVENT_OnFlagChanged")]
        public static void EVENT_OnFlagChanged(UIV_LeaderboardRank self, UID a_flagID, bool a_isSet) {
            if (LeaderboardSO.IsActive) self.Activate(true);
            else self.Deactivate(true);
        }

        [Restores(RV, "OnRankChanged")]
        public static void OnRankChanged(UIV_LeaderboardRank self, UID a_eventid, GameEvent_Trigger a_data) => Refresh(self);

        [Restores(RV, "Refresh")]
        public static void Refresh(UIV_LeaderboardRank self) {
            ILeaderboardInstance leaderboard = SingletonManager<GameDataManager>.Instance.Leaderboard;
            if (leaderboard == null) {
                self.m_rankLabel.text = "";
                self.m_label.text = "";
                return;
            }
            self.m_label.text = LocalizationUtils.FormatNumber(leaderboard.GlobalScore);
            self.m_rankLabel.text = string.Format("#{0}", leaderboard.Rank + 1);
        }
    }
}
