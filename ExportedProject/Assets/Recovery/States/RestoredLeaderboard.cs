using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Attributes;
using Core.Audio;
using Core.Calendar.Agenda.Events;
using Core.Events;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.Progression;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Story;
using Core.TechTree.Package;
using Core.Todo;
using Core.Types;
using Core.Utils;
using UnityEngine;
using LB = Core.Progression.LeaderboardSO;
using Inst = Core.Progression.LeaderboardSO.Instance;
using BData = Core.Progression.LeaderboardSO.Bracket.Data;

namespace GGT.Recovery.States {
    // Town leaderboard (ISIL LeaderboardSO.txt, LeaderboardSO_NestedType_Bracket*.txt, LeaderboardSO_NestedType_Instance.txt):
    // the bracket table of the asset and the shared (host + client) instance: score / rank queries, caps, challenge rewards.
    public static class RestoredLeaderboard {
        const string SO = "Core.Progression.LeaderboardSO";
        const string BR = SO + "/Bracket";
        const string BD = SO + "/Bracket/Data";
        const string IN = SO + "/Instance";

        static readonly FieldInfo s_bracketTableData =
            typeof(Table<LB.Bracket>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        // approx: Table<T>.Data (return m_data) is a stub in DWC.Core.Attributes.dll, which is not publicized; read the field
        internal static LB.Bracket[] Brackets(LB a_source) {
            if (a_source == null || a_source.Brackets == null) throw new NullReferenceException();
            return (LB.Bracket[])s_bracketTableData.GetValue(a_source.Brackets);
        }

        internal static ref int Score(Inst a_self) => ref Inst.__f_m_scoreInBracket(a_self);
        internal static ref int Bracket(Inst a_self) => ref Inst.__f_m_currentBracket(a_self);
        internal static ref Inst.EChallengeState State(Inst a_self) => ref Inst.__f_m_currentChallengeState(a_self);

        // ================================================================ LeaderboardSO

        [Restores(SO, ".ctor")]
        public static void SO_Ctor(LB self) {
            self.TownKey = "Progression/TownRankings/Town_Name_";
            self.ThumbsUpCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            self.EGOCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            self.TouristCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            self.CoinCapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            self.EGOCapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        [Restores(SO, "CreateLeaderboardInstance")]
        public static ILeaderboardInstance SO_CreateLeaderboardInstance(LB self) {
            ILeaderboardInstance instance = self.CreateInstance();
            if (instance == null) throw new Exception("Leaderboard instances must derive from ILeaderboardInstance");
            return instance;
        }

        // True for the sandbox leaderboard; for the town leaderboard only while its feature flag is set.
        [Restores(SO, "get_IsActive")]
        public static bool SO_get_IsActive() {
            if (SingletonManager<GameDataManager>.Instance.Leaderboard == null) return false;
            if (SingletonManager<GameDataManager>.Instance.Leaderboard is SandboxLeaderboardSO.Instance) return true;
            if (!(SingletonManager<GameDataManager>.Instance.Leaderboard is Inst leaderboard)) return false;
            if (!SingletonManager<StoryManager>.Instance) return true;
            return SingletonManager<StoryManager>.Instance.IsFlagActive(leaderboard.Source.FeatureFlag);
        }

        [Restores(SO, "get_RANK_EVENT")]
        public static string SO_get_RANK_EVENT() => GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED.ToString();

        [Restores(SO, "get_POSITION_EVENT")]
        public static string SO_get_POSITION_EVENT() => GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_POSITION_CHANGED.ToString();

        [Restores(SO, "get_BRACKET_EVENT")]
        public static string SO_get_BRACKET_EVENT() => GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED.ToString();

        [Restores(SO, "get_TotalTowns")]
        public static int SO_get_TotalTowns(LB self) => Brackets(self).Length * self.TownsPerBracket;

        [Restores(SO, "GetBracketData")]
        public static BData SO_GetBracketData(LB self, int a_bracket, int a_index) {
            if (a_bracket < 0) throw new IndexOutOfRangeException(string.Format("Bracket index out of range {0}", a_bracket));
            if (a_index < 0) throw new IndexOutOfRangeException(string.Format("Index out of range: {0}", a_index));
            a_bracket = Mathf.Min(a_bracket, Brackets(self).Length - 1);
            a_index = Mathf.Min(a_index, self.TownsPerBracket - 1);
            return Bracket_GetData(ref Brackets(self)[a_bracket], a_index, self);
        }

        // Sum of the thumbs-up needed for every entry up to and including (a_bracketIndex, a_entryIndex).
        [Restores(SO, "GetRankRequiredToPass")]
        public static int SO_GetRankRequiredToPass(LB self, int a_bracketIndex, int a_entryIndex) {
            int total = 0;
            for (int bracket = 0; bracket < Brackets(self).Length; bracket++) {
                for (int entry = 0; entry < self.TownsPerBracket; entry++) {
                    total += SO_GetBracketData(self, bracket, entry).ThumbsUpRequired;
                    if (bracket == a_bracketIndex && entry == a_entryIndex) return total;
                }
            }
            return total;
        }

        [Restores(SO, "OnBeforeSerializeInternal")]
        public static void SO_OnBeforeSerializeInternal(LB self, bool a_isNewOrDupe) { }

        // ================================================================ Bracket / Bracket.Data

        [Restores(BR, "GetData")]
        public static BData Bracket_GetData(ref LB.Bracket self, int a_index, LB a_source) {
            BData data = default;
            data.ThumbsUpRequired = self.ThumbsUpRequired.Evaluate(a_index, a_source.TownsPerBracket);
            data.MaxEGOPerTourist = self.MaxEGOPerTourist.Evaluate(a_index, a_source.TownsPerBracket);
            data.TouristsPerSpawn = self.TouristsPerSpawn.Evaluate(a_index, a_source.TownsPerBracket);
            return data;
        }

        [Restores(BD, "Add")]
        public static void Data_Add(ref BData self, BData a_itemData) {
            self.ThumbsUpRequired += a_itemData.ThumbsUpRequired;
            self.MaxEGOPerTourist += a_itemData.MaxEGOPerTourist;
            self.TouristsPerSpawn += a_itemData.TouristsPerSpawn;
        }

        // ================================================================ Instance: construction / save

        [Restores(IN, ".ctor")]
        public static void Instance_Ctor(Inst self) {
            self.OnChallengeStateChanged = new Callback<Inst.EChallengeState>();
        }

        [Restores(IN, ".cctor")]
        public static void Instance_Cctor() {
            Inst.__f_s_updateMsg() = new NetworkMessage_LeaderboardUpdate();
        }

        [Restores(IN, "Serialize")]
        public static void Instance_Serialize(Inst self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(IN, "SerializeChild")]
        public static void Instance_SerializeChild(Inst self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref Score(self), 0);
            a_serializer.AddInt(14, ref Bracket(self), 0);
            // inlined SerializationExtensions.RemoveUID(14, 83, ref UID.Invalid)
            if (!a_serializer.IsNetworking) UID.Invalid.RemoveSerialize(a_serializer, 14, 83);
            a_serializer.AddEnum(83, ref State(self), Inst.EChallengeState.None);
        }

        [Restores(IN, "SetDefaultValues")]
        public static void Instance_SetDefaultValues(Inst self) { }

        [Restores(IN, "PostSerialize")]
        public static void Instance_PostSerialize(Inst self) {
            Instance_SetCaps(self);
            self.PostSerializeInternal();
            Instance_ApplyAllChallengeRewards(self);
        }

        [Restores(IN, "PostSerializeInternal")]
        public static void Instance_PostSerializeInternal(Inst self) { }

        // ================================================================ Instance: events

        [Restores(IN, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(Inst self) {
            GlobalEvents.OnChallengeCompleted.AddListener(self.EVENT_OnChallengeComplete);
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnLeaderboardBracketChange));
        }

        [Restores(IN, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(Inst self) {
            GlobalEvents.OnChallengeCompleted.RemoveListener(self.EVENT_OnChallengeComplete);
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED,
                new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnLeaderboardBracketChange));
        }

        [Restores(IN, "OnLeaderboardBracketChange")]
        public static void Instance_OnLeaderboardBracketChange(Inst self, UID a_eventId, GameEvent_Trigger a_data) => Instance_SetCaps(self);

        // Rewards of the finished challenge, then the celebration particles at the local player and the jingle.
        [Restores(IN, "EVENT_OnChallengeComplete")]
        public static void Instance_EVENT_OnChallengeComplete(Inst self, int a_bracket, LeaderboardChallenge a_challenge) {
            Instance_ApplyChallengeRewards(self, a_challenge, false);
            if (self.Source.OnCompleteFX != null) {
                Actor player = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer;
                PositionModule.Component positionC = PositionModule.Component.Components.Get(player.Id);
                GenericPooling.GetParticleObjectFromPool(self.Source.OnCompleteFX, positionC.UnityWorldPosition, Quaternion.identity, true, 1);
            }
            if (self.Source.OnCompleteSoundData != null)
                SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.Source.OnCompleteSoundData, true, false);
        }

        // ================================================================ Instance: state

        [Restores(IN, "get_CumulativeData")]
        public static List<BData> Instance_get_CumulativeData(Inst self) {
            Instance_TryCache(self);
            return Inst.__f_m_cumulativeData(self);
        }

        // Running totals of every (bracket, town) entry, in order: index = bracket * TownsPerBracket + town.
        [Restores(IN, "TryCache")]
        public static void Instance_TryCache(Inst self) {
            if (Inst.__f_m_cumulativeData(self) != null) return;
            Inst.__f_m_cumulativeData(self) = new List<BData>();
            BData total = default;
            for (int bracket = 0; bracket < Brackets(self.Source).Length; bracket++) {
                for (int town = 0; town < self.Source.TownsPerBracket; town++) {
                    BData data = Bracket_GetData(ref Brackets(self.Source)[bracket], town, self.Source);
                    total.TouristsPerSpawn += data.TouristsPerSpawn;
                    total.MaxEGOPerTourist += data.MaxEGOPerTourist;
                    total.ThumbsUpRequired += data.ThumbsUpRequired;
                    Inst.__f_m_cumulativeData(self).Add(total);
                }
            }
        }

        [Restores(IN, "get_IsLeaderboardComplete")]
        public static bool Instance_get_IsLeaderboardComplete(Inst self) => Bracket(self) >= Brackets(self.Source).Length;

        [Restores(IN, "get_CurrentBracketChallenge")]
        public static LeaderboardChallenge Instance_get_CurrentBracketChallenge(Inst self) {
            if (Instance_get_IsLeaderboardComplete(self) || State(self) == Inst.EChallengeState.EndGame) return null;
            return Brackets(self.Source)[Bracket(self)].Challenge;
        }

        [Restores(IN, "GetPositionInCurrentBracket")]
        public static int Instance_GetPositionInCurrentBracket(Inst self) {
            int start = self.Source.TownsPerBracket * Bracket(self);
            return Instance_GetPositionInBracket(self, Score(self), Bracket(self), start, self.Source.TownsPerBracket - 1 + start);
        }

        [Restores(IN, "GetPlayerPosition")]
        public static void Instance_GetPlayerPosition(Inst self, out int a_bracketIndex, out int a_positionIndex) {
            if (!Instance_get_IsLeaderboardComplete(self)) {
                a_bracketIndex = Bracket(self);
                a_positionIndex = Instance_GetPositionInCurrentBracket(self);
            } else {
                a_bracketIndex = Bracket(self) - 1;
                a_positionIndex = self.Source.TownsPerBracket;
            }
        }

        // Cumulative thumbs-up of everything before a_bracket.
        [Restores(IN, "GetBracketStartValue")]
        public static int Instance_GetBracketStartValue(Inst self, int a_bracket) {
            int index = a_bracket * self.Source.TownsPerBracket - 1;
            if (index < 0) return 0;
            return Instance_get_CumulativeData(self)[index].ThumbsUpRequired;
        }

        // How many towns of [a_startIndex, a_endIndex] the score has passed (TownsPerBracket when it passed them all).
        [Restores(IN, "GetPositionInBracket")]
        public static int Instance_GetPositionInBracket(Inst self, int a_rankInBracket, int a_bracket, int a_startIndex, int a_endIndex) {
            int total = Instance_GetBracketStartValue(self, a_bracket) + a_rankInBracket;
            for (int i = a_startIndex; i <= a_endIndex; i++) {
                if (total < Instance_get_CumulativeData(self)[i].ThumbsUpRequired) return i - a_startIndex;
            }
            return self.Source.TownsPerBracket;
        }

        [Restores(IN, "GetTotalScore")]
        public static int Instance_GetTotalScore(Inst self, out int a_bracketMin, out int a_bracketMax) {
            int end = self.Source.TownsPerBracket - 1 + self.Source.TownsPerBracket * Bracket(self);
            int start = self.Source.TownsPerBracket * Bracket(self) - 1;
            start = Mathf.Clamp(start, 0, Instance_get_CumulativeData(self).Count - 1);
            end = Mathf.Clamp(end, 0, Instance_get_CumulativeData(self).Count - 1);
            a_bracketMax = Instance_get_CumulativeData(self)[end].ThumbsUpRequired;
            if (start < 0) {
                a_bracketMin = 0;
                return Score(self);
            }
            a_bracketMin = Instance_get_CumulativeData(self)[start].ThumbsUpRequired;
            return Mathf.Clamp(a_bracketMin + Score(self), 0, a_bracketMax);
        }

        [Restores(IN, "get_GlobalScore")]
        public static int Instance_get_GlobalScore(Inst self) {
            int total = Instance_GetTotalScore(self, out int _, out int bracketMax);
            return Mathf.Clamp(total, 0, bracketMax);
        }

        // Counts down: the last town of the last bracket is rank 0... the first town is the highest number.
        [Restores(IN, "get_Rank")]
        public static int Instance_get_Rank(Inst self) {
            if (Instance_get_IsLeaderboardComplete(self)) return 0;
            Instance_GetPlayerPosition(self, out int bracket, out int position);
            return (Brackets(self.Source).Length - bracket) * self.Source.TownsPerBracket - position;
        }

        [Restores(IN, "get_IsAtEndOfBracket")]
        public static bool Instance_get_IsAtEndOfBracket(Inst self) {
            Instance_GetPlayerPosition(self, out int _, out int position);
            return position >= self.Source.TownsPerBracket;
        }

        [Restores(IN, "get_IsAtMaxScoreForBracket")]
        public static bool Instance_get_IsAtMaxScoreForBracket(Inst self) =>
            Instance_GetPositionInCurrentBracket(self) >= self.Source.TownsPerBracket;

        // (towns left in the current bracket, percent of the bracket's score range reached).
        [Restores(IN, "GetBracketProgress")]
        public static (int, int) Instance_GetBracketProgress(Inst self) {
            Instance_GetPlayerPosition(self, out int _, out int position);
            Instance_GetTotalScore(self, out int bracketMin, out int bracketMax);
            int percent = Mathf.FloorToInt((float)Score(self) / (float)(bracketMax - bracketMin) * 100f);
            percent = Mathf.Clamp(percent, 0, 100);
            return (self.Source.TownsPerBracket - position, percent);
        }

        [Restores(IN, "SetBracketValues")]
        public static void Instance_SetBracketValues(Inst self, int a_scoreInBracket, int a_currentBracket) {
            int oldBracket = Bracket(self);
            Bracket(self) = a_currentBracket;
            Score(self) = a_scoreInBracket;
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Host) {
                Inst.__f_s_updateMsg().ScoreInBracket = a_scoreInBracket;
                Inst.__f_s_updateMsg().CurrentBracket = a_currentBracket;
                NetworkMessage.SendMessage(NetworkMessage.MessageType.LEADERBOARD_UPDATE, ((INetworkMessage)Inst.__f_s_updateMsg()).Serialize(), false);
            }
            if (NetworkState.IsHostMachine && oldBracket != Bracket(self) && self.Source.Achievement != null)
                Singleton<AchievementStats>.Instance.SetValue(-1, self.Source.Achievement, 1, Bracket(self), false);
        }

        [Restores(IN, "SetChallengeState")]
        public static void Instance_SetChallengeState(Inst self, Inst.EChallengeState a_state) {
            State(self) = a_state;
            self.OnChallengeStateChanged?.Invoke(a_state);
        }

        [Restores(IN, "HasClaimedRewardsForBracket")]
        public static bool Instance_HasClaimedRewardsForBracket(Inst self, int a_bracket) => a_bracket < Bracket(self);

        // ================================================================ Instance: tourists / EGO

        [Restores(IN, "GetTouristsPerSpawn")]
        public static int Instance_GetTouristsPerSpawn(Inst self) {
            Instance_GetPlayerPosition(self, out int bracket, out int position);
            return SO_GetBracketData(self.Source, bracket, position).TouristsPerSpawn;
        }

        [Restores(IN, "GetMaxEGO")]
        public static int Instance_GetMaxEGO(Inst self) {
            Instance_GetPlayerPosition(self, out int bracket, out int position);
            return SO_GetBracketData(self.Source, bracket, position).MaxEGOPerTourist;
        }

        [Restores(IN, "GetEGO")]
        public static int Instance_GetEGO(Inst self, float a_range) {
            Instance_GetPlayerPosition(self, out int bracket, out int position);
            float max = SO_GetBracketData(self.Source, bracket, position).MaxEGOPerTourist;
            return Mathf.CeilToInt(Mathf.Lerp(0f, max, a_range));
        }

        // ================================================================ Instance: todo / entries / caps / rewards

        [Restores(IN, "TryGetCurrentActiveTodo")]
        public static bool Instance_TryGetCurrentActiveTodo(Inst self, out TodoList.Instance a_todo) {
            a_todo = null;
            LeaderboardChallenge challenge = Brackets(self.Source)[Bracket(self)].Challenge;
            if (challenge == null) return false;
            a_todo = SingletonManager<TodoManager>.Instance.GetListInstance(challenge.ChallengeTodoList, 1, 1);
            return a_todo != null;
        }

        [Restores(IN, "GetEntry")]
        public static LocalizedString Instance_GetEntry(Inst self, int a_rank) =>
            new LocalizedString(string.Format("{0}{1}", self.Source.TownKey, a_rank - 1));

        // Coin / EGO caps of the current bracket (0 = no cap once the leaderboard is complete).
        [Restores(IN, "SetCaps")]
        public static void Instance_SetCaps(Inst self) {
            int egoCap = 0;
            int coinCap = 0;
            if (Bracket(self) < Brackets(self.Source).Length) {
                LB.Bracket bracket = Brackets(self.Source)[Bracket(self)];
                coinCap = bracket.CoinCap;
                egoCap = bracket.EGOCap;
            }
            // inlined GameData_Coins.SetCoinCap / GameData_EGO.SetEGOCap
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) coins.SetCap(coinCap);
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego)) ego.SetCap(egoCap);
        }

        // After a load: re-apply the rewards of every passed bracket and the begin rewards of a running challenge.
        [Restores(IN, "ApplyAllChallengeRewards")]
        public static void Instance_ApplyAllChallengeRewards(Inst self) {
            for (int i = 0; i < Brackets(self.Source).Length; i++) {
                LeaderboardChallenge challenge = Brackets(self.Source)[i].Challenge;
                if (challenge == null) continue;
                if (i < Bracket(self)) {
                    Instance_ApplyChallengeRewards(self, challenge, true);
                    Instance_ApplyChallengeBeginRewards(self, challenge, true);
                } else if (i == Bracket(self)) {
                    if (State(self) == Inst.EChallengeState.ChallengeListComplete || State(self) == Inst.EChallengeState.ChallengeListActive)
                        Instance_ApplyChallengeBeginRewards(self, challenge, true);
                }
            }
        }

        [Restores(IN, "ApplyChallengeRewards")]
        public static void Instance_ApplyChallengeRewards(Inst self, LeaderboardChallenge a_challenge, bool a_isLoad) {
            if (!NetworkState.IsHostMachine && !a_isLoad) return;
            foreach (PackageContents reward in a_challenge.Rewards) reward.Apply(0, true);
            if (a_challenge.SetFlagsOnComplete == null) return;
            for (int i = 0; i < a_challenge.SetFlagsOnComplete.Length; i++)
                SingletonManager<StoryManager>.Instance.ApplyFlag(a_challenge.SetFlagsOnComplete[i]);
        }

        [Restores(IN, "ApplyChallengeBeginRewards")]
        public static void Instance_ApplyChallengeBeginRewards(Inst self, LeaderboardChallenge a_challenge, bool a_isLoad) {
            if (!NetworkState.IsHostMachine && !a_isLoad) return;
            foreach (PackageContents reward in a_challenge.BeginRewards) reward.Apply(0, false);
        }

        [Restores(IN, "GetTierUnlockReward")]
        public static PackageContents_Runtime Instance_GetTierUnlockReward(Inst self, int a_tier) {
            LocalizedString name = self.Source.TierUnlockRewardName;
            name.SetParameter("VALUE", a_tier);
            LocalizedString description = self.Source.TierUnlockRewardDescription;
            description.SetParameter("VALUE", a_tier);
            var reward = new PackageContents_Runtime(name, description, self.Source.TierUnlockRewardIcon);
            // the constructor is inlined in native: it only stores its three arguments
            PackageContents_Runtime.__f_m_name(reward) = name;
            PackageContents_Runtime.__f_m_description(reward) = description;
            PackageContents_Runtime.__f_m_sprite(reward) = self.Source.TierUnlockRewardIcon;
            return reward;
        }
    }
}
