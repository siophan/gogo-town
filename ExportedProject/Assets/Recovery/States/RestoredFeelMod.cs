using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Feelings;
using Core.Feelings.ExitChecks;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.NPC.Traits;
using Core.Options;
using Core.Serialization;
using Core.Stats;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using UnityEngine;
using EFeeling = Core.Feelings.FeelingsDataSource.EFeeling;
using Feeling = Core.Feelings.FeelingsDataSource.Feeling;
using FeelingRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;
using FeelingsC = Core.Feelings.FeelingsModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using Mood = Core.Feelings.FeelingsDataSource.Mood;

namespace GGT.Recovery.States {
    // Core.Feelings.FeelingsModule+Component (ISIL FeelingsModule_NestedType_Component.txt): the per-NPC feelings state.
    // Pending feelings wait in m_currentFeelings until ProcessFeelings moves them into GameData_Feelings' history and
    // folds them into the mood. get_ActorId / set_ActorId are auto-property accessors (already working).
    public static class RestoredFeelModComponent {
        const string FC = "Core.Feelings.FeelingsModule/Component";

        [Restores(FC, "SerializeChild")]
        public static void SerializeChild(ref FeelingsC self, Serializer a_serializer) {
            a_serializer.AddChildList<FeelingHistory>(14, ref FeelingsC.__f_m_currentFeelings(ref self), new List<FeelingHistory>());
            a_serializer.AddEnum<EFeeling>(14, ref FeelingsC.__f_m_lastFeeling(ref self), EFeeling.Neutral);
            a_serializer.AddBool(14, ref FeelingsC.__f_m_almostDead(ref self), false);
            a_serializer.AddFloat(14, ref FeelingsC.__f_m_mood(ref self), 0f);
            a_serializer.AddFloat(14, ref self.LeaveTimer, 0f);
            a_serializer.AddChildSerialize<CalendarTime>(14, ref FeelingsC.__f_m_lastPositiveFeeling(ref self));
            a_serializer.AddTallyDictionary<StatType>(14, ref FeelingsC.__f_m_unmetDesires(ref self), new Dictionary<StatType, int>());
        }

        [Restores(FC, "SetDefaultValues")]
        public static void SetDefaultValues(ref FeelingsC self) { }

        [Restores(FC, "get_HasPendingFeelings")]
        public static bool get_HasPendingFeelings(ref FeelingsC self) {
            List<FeelingHistory> current = FeelingsC.__f_m_currentFeelings(ref self);
            return current != null && current.Count > 0;
        }

        [Restores(FC, "get_LastPositiveFeeling")]
        public static CalendarTime get_LastPositiveFeeling(ref FeelingsC self) => FeelingsC.__f_m_lastPositiveFeeling(ref self);

        [Restores(FC, "get_UnmetDesires")]
        public static Dictionary<StatType, int> get_UnmetDesires(ref FeelingsC self) => FeelingsC.__f_m_unmetDesires(ref self);

        [Restores(FC, "get_LastFeeling")]
        public static EFeeling get_LastFeeling(ref FeelingsC self) => FeelingsC.__f_m_lastFeeling(ref self);

        [Restores(FC, "GetLastFeeling")]
        public static EFeeling GetLastFeeling(ref FeelingsC self) => FeelingsC.__f_m_lastFeeling(ref self);

        // Spawned visitors take the mood range of their archetype when it overrides it (OverrideValue.GetOrElse inlined).
        [Restores(FC, "GetMoodRange")]
        public static FloatRange GetMoodRange(ref FeelingsC self) {
            if (SpawnedActorComponent.Components.TryGet(self.ActorId, out SpawnedActorComponent spawnedC)
                && spawnedC.SourceSpawnable is NPCArchetypeSO archetype) {
                return OrElse(ref archetype.CustomMoodRange, FeelingsC.__f_DEFAULT_MOOD_RANGE());
            }
            return FeelingsC.__f_DEFAULT_MOOD_RANGE();
        }

        [Restores(FC, "MoodCapReached")]
        public static bool MoodCapReached(ref FeelingsC self) {
            FloatRange range = self.GetMoodRange();
            if (range.Min >= FeelingsC.__f_m_mood(ref self)) return true;
            return FeelingsC.__f_m_mood(ref self) >= range.Max;
        }

        // Registers the desire in the unmet tally (starting at 0) and counts one more miss when a_isUnmet.
        // Returns whether the component changed.
        [Restores(FC, "DesireIsUnmet")]
        public static bool DesireIsUnmet(ref FeelingsC self, StatType a_statType, bool a_isUnmet) {
            bool changed = false;
            if (FeelingsC.__f_m_unmetDesires(ref self) == null) {
                FeelingsC.__f_m_unmetDesires(ref self) = new Dictionary<StatType, int>();
                changed = true;
            }
            if (FeelingsC.__f_m_unmetDesires(ref self).TryAdd(a_statType, 0)) changed = true;
            if (a_isUnmet) {
                Dictionary<StatType, int> unmet = FeelingsC.__f_m_unmetDesires(ref self);
                unmet[a_statType] = unmet[a_statType] + 1;
                changed = true;
            }
            return changed;
        }

        // The first time the mood would drop below the range the NPC is only "almost dead": it is parked just above the
        // minimum (0x184807D90 = 0.01f); any positive change clears the flag again.
        [Restores(FC, "AddMood")]
        public static void AddMood(ref FeelingsC self, float a_value) {
            FloatRange range = self.GetMoodRange();
            float mood = a_value + FeelingsC.__f_m_mood(ref self);
            if (range.Min > mood && !FeelingsC.__f_m_almostDead(ref self)) {
                mood = range.Min;
                FeelingsC.__f_m_almostDead(ref self) = true;
                mood += 0.01f;
            }
            if (a_value > 0f && FeelingsC.__f_m_almostDead(ref self)) FeelingsC.__f_m_almostDead(ref self) = false;
            FeelingsC.__f_m_mood(ref self) = Math.Clamp(mood, range.Min, range.Max); // FloatRange.Clamp inlined
        }

        [Restores(FC, "SetAsLeaving")]
        public static void SetAsLeaving(ref FeelingsC self) {
            FeelingsC.__f_m_isLeaving(ref self) = true;
        }

        // Native inlines GameData_Feelings.HasFeltAnythingRecently after the two guards.
        [Restores(FC, "HasFeltAnythingRecently")]
        public static bool HasFeltAnythingRecently(int a_agentId, double a_totalTimeInSeconds, double a_time, out double a_timeSince) {
            a_timeSince = -1.0;
            if (!FeelingsC.Components.TryGet(a_agentId, out FeelingsC _)) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Feelings data)) return false;
            return data.HasFeltAnythingRecently(a_agentId, a_totalTimeInSeconds, a_time, out a_timeSince);
        }

        // Native inlines GameData_Feelings.HasFelt after the two guards.
        [Restores(FC, "HasFelt")]
        public static bool HasFelt(int a_agentId, double a_totalTimeInSeconds, FeelingRef a_feeling, out double a_timeSince) {
            a_timeSince = -1.0;
            if (!FeelingsC.Components.TryGet(a_agentId, out FeelingsC _)) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Feelings data)) return false;
            return data.HasFelt(a_agentId, a_totalTimeInSeconds, a_feeling, out a_timeSince);
        }

        [Restores(FC, "AddFeeling")]
        public static void AddFeeling(int a_agentId, int a_sourceId, CalendarTime a_time, FeelingRef a_feeling) {
            if (!FeelingsC.Components.TryGet(a_agentId, out FeelingsC feelingsC)) return;
            if (Trait_IgnoreFeeling.IgnoreFeeling(a_agentId, a_feeling)) return;
            if (FeelingsC.__f_m_currentFeelings(ref feelingsC) == null)
                FeelingsC.__f_m_currentFeelings(ref feelingsC) = new List<FeelingHistory>();
            List<FeelingHistory> current = FeelingsC.__f_m_currentFeelings(ref feelingsC);
            current.Add(FeelingHistory.New(a_feeling, a_agentId, a_sourceId, a_time.TotalTimeInSeconds));
            feelingsC.Commit(true);
        }

        // Drains the pending feelings of the agent: each one is checked against its limits, applied (stats, EGO, mood),
        // logged in the history and removed. The result is the rounded average of the processed feelings.
        // Native inlines HasPendingFeelings, FeelingHistory.CanProcess, Feeling.ApplyStats, FeelingHistory.FeelingValue,
        // FeelingsDataSource.DataSource / ShouldDisplayExpression, GameEvent_UID.Trigger and
        // EGOWalletModule.Component.SpendEgo; the calls below are those methods.
        [Restores(FC, "ProcessFeelings")]
        public static bool ProcessFeelings(int a_agentId, int a_ownerId, CalendarTime a_time, out EFeeling a_result, out FeelingRef a_dominantFeeling) {
            a_result = EFeeling.Neutral;
            a_dominantFeeling = default;
            if (!FeelingsC.Components.TryGet(a_agentId, out FeelingsC feelingsC)) return false;
            if (!feelingsC.HasPendingFeelings) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Feelings data)) return false;
            int total = 0;
            int count = 0;
            int ego = 0;
            bool hasEgoValue = FeelingsDataSource.DataSource.EGOPerPositiveFeeling.TryResolve(out DataSourceValue<int>.Data egoValue, true);
            List<FeelingHistory> current = FeelingsC.__f_m_currentFeelings(ref feelingsC);
            while (current.Count > 0) {
                FeelingHistory history = current[0];
                if (history.CanProcess(out Feeling feeling, ref feelingsC)) {
                    total += (int)feeling.m_defaultFeeling;
                    count++;
                    history.Processed = true;
                    feeling.ApplyStats(a_agentId);
                    a_dominantFeeling = history.Source;
                    if (history.FeelingValue == EFeeling.Positive && hasEgoValue) ego += egoValue.Value;
                    if (feeling.m_defaultFeeling == EFeeling.Negative && FeelingsC.IsPlayer(history.SourceActorId))
                        Singleton<AchievementStats>.Instance.AddValue(-1, AchievementStatUnlock.ECode.NEGATIVE_FEELING, a_ownerId, 1);
                } else {
                    history.Processed = false;
                }
                data.AddToHistory(a_agentId, a_time, ref history);
                float mood = history.GetMood(ref feelingsC);
                feelingsC.AddMood(mood);
                if (history.FeelingValue == EFeeling.Positive) FeelingsC.__f_m_lastPositiveFeeling(ref feelingsC) = a_time;
                current.RemoveAt(0);
            }
            Feeling dominant = DataSourceValue<Feeling>.GetOrElse(a_dominantFeeling, null);
            if (dominant != null && FeelingsDataSource.DataSource.ShouldDisplayExpression(dominant))
                GameEvent_UID.Trigger(GameEventTypes.GGT_GameEvents_UID.FEELINGS, a_dominantFeeling.ItemId, a_agentId);
            if (count == 0) return false;
            if (ego > 0 && EGOWalletModule.Component.SpendEgo(a_agentId, ego) > 0) {
                GameData_EGO.AddEgo(ego);
                GameEvent_ActorAction.Trigger("EGO", a_agentId, a_agentId, a_agentId, ego);
            }
            int average = Mathf.RoundToInt((float)total / (float)count);
            if (average < -1) average = -1;
            else if (average > 1) average = 1;
            FeelingsC.__f_m_lastFeeling(ref feelingsC) = (EFeeling)average;
            a_result = (EFeeling)average;
            feelingsC.Commit(true);
            return true;
        }

        // A player, a vehicle driven by a player, or a tool held by a player (player actor ids are 1..4).
        [Restores(FC, "IsPlayer")]
        public static bool IsPlayer(int a_actorId) {
            if (a_actorId >= 1 && a_actorId <= 4) return true;
            if (VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicleC)) {
                int driver = vehicleC.DriverActorId;
                if (driver >= 1 && driver <= 4) return true;
            }
            if (ToolModule.Component.Components.TryGet(a_actorId, out ToolModule.Component toolC)) {
                int interactor = toolC.InteractorId;
                if (interactor >= 1 && interactor <= 4) return true;
            }
            return false;
        }

        // OverrideValue<T>.GetOrElse / get_Value as native inlines them.
        internal static T OrElse<T>(ref OverrideValue<T> a_value, T a_default) =>
            a_value.Override ? OverrideValue<T>.__f_m_value(ref a_value) : a_default;

        internal static T Value<T>(ref OverrideValue<T> a_value) => OverrideValue<T>.__f_m_value(ref a_value);
    }

    // Core.Feelings.FeelingHistory (ISIL FeelingHistory.txt): one felt feeling (what, when, caused by whom, where).
    public static class RestoredFeelModHistory {
        const string FH = "Core.Feelings.FeelingHistory";

        [Restores(FH, "Serialize")]
        public static void Serialize(ref FeelingHistory self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FH, "SerializeChild")]
        public static void SerializeChild(ref FeelingHistory self, Serializer a_serializer) {
            a_serializer.AddChildSerialize<FeelingRef>(14, ref self.Source);
            a_serializer.AddDouble(14, ref self.Time, 0.0);
            a_serializer.AddInt(14, ref self.SourceActorId, 0);
            a_serializer.AddInt(14, ref self.LocationActorId, 0);
            a_serializer.AddChildSerialize<LevelPosition>(14, ref self.Coordinates);
            a_serializer.AddBool(14, ref self.Processed, false);
        }

        [Restores(FH, "SetDefaultValues")]
        public static void SetDefaultValues(ref FeelingHistory self) { }

        [Restores(FH, "get_FeelingValue")]
        public static EFeeling get_FeelingValue(ref FeelingHistory self) {
            Feeling feeling = DataSourceValue<Feeling>.GetOrElse(self.Source, null);
            return feeling != null ? feeling.m_defaultFeeling : EFeeling.Neutral;
        }

        // The feeling may be swapped by a trait or by the archetype's personalised feelings (native inlines
        // FeelingsLogic.GetFeelingForActor here); the entry is located at a nearby point of interest when there is one,
        // else at the agent.
        [Restores(FH, "New")]
        public static FeelingHistory New(FeelingRef a_feeling, int a_agentId, int a_sourceId, double a_time) {
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_agentId);
            LevelPosition agentPosition = PositionModule.Component.__f_m_levelPosition(ref positionC);
            LevelPosition coordinates = agentPosition;
            FeelingRef feeling;
            if (!Trait_ModifyFeeling.TryModifyFeeling(a_agentId, a_sourceId, a_feeling, out feeling)) {
                bool modified = false;
                if (NPCArchetypeSO.TryGetArchetype(a_agentId, out NPCArchetypeSO archetype) && archetype.CustomFeelings != null) {
                    PersonalisedFeeling[] custom = archetype.CustomFeelings;
                    for (int i = 0; i < custom.Length; i++) {
                        PersonalisedFeeling entry = custom[i];
                        if (entry.TryModifyFeeling(a_agentId, a_sourceId, a_feeling, out feeling)) {
                            modified = true;
                            break;
                        }
                    }
                }
                if (!modified) feeling = a_feeling;
            }
            if (ActorUtils.TryGetNearbyPointOfInterest(a_agentId, a_sourceId, agentPosition, 3, out int locationId, out LevelPosition poiPosition))
                coordinates = poiPosition;
            FeelingHistory history = default;
            history.Source = feeling;
            history.Time = a_time;
            history.SourceActorId = a_sourceId;
            history.LocationActorId = locationId;
            history.Coordinates = coordinates;
            return history;
        }

        // A feeling stops counting once the agent has processed it TotalLimit times, or LimitPerOwner times for the
        // same source actor (limits <= 0 are off).
        [Restores(FH, "CanProcess")]
        public static bool CanProcess(ref FeelingHistory self, out Feeling a_feeling, ref FeelingsC a_component) {
            a_feeling = DataSourceValue<Feeling>.GetOrElse(self.Source, null);
            if (a_feeling == null) return false;
            if (a_feeling.TotalLimit > 0 || a_feeling.LimitPerOwner > 0) {
                GameData_Feelings.Data.GetHistory(a_component.ActorId, self.Source, self.SourceActorId, out int actorCount, out int totalCount);
                if (a_feeling.TotalLimit > 0 && totalCount >= a_feeling.TotalLimit) return false;
                if (a_feeling.LimitPerOwner > 0 && actorCount >= a_feeling.LimitPerOwner) return false;
            }
            return true;
        }

        // Mood change of this feeling: the data source's default for the feeling type, with the feeling's own custom
        // mood overriding each part (FeelingsDataSource.TryGetDefaultMood and the OverrideValue getters are inlined).
        [Restores(FH, "GetMood")]
        public static float GetMood(ref FeelingHistory self, ref FeelingsC a_component) {
            Feeling feeling = DataSourceValue<Feeling>.GetOrElse(self.Source, null);
            if (feeling == null) return 0f;
            if (!FeelingsDataSource.DataSource.TryGetDefaultMood(feeling.m_defaultFeeling, out Mood defaultMood)) return 0f;
            if (!feeling.CustomMoodValue.Override) {
                return self.GetMood(ref a_component, RestoredFeelModComponent.Value(ref defaultMood.Value),
                    RestoredFeelModComponent.Value(ref defaultMood.InteractionCount), RestoredFeelModComponent.Value(ref defaultMood.Falloff));
            }
            Mood custom = RestoredFeelModComponent.Value(ref feeling.CustomMoodValue);
            float value = RestoredFeelModComponent.OrElse(ref custom.Value, RestoredFeelModComponent.Value(ref defaultMood.Value));
            int interactionCount = RestoredFeelModComponent.OrElse(ref custom.InteractionCount, RestoredFeelModComponent.Value(ref defaultMood.InteractionCount));
            AnimationCurve falloff = RestoredFeelModComponent.OrElse(ref custom.Falloff, RestoredFeelModComponent.Value(ref defaultMood.Falloff));
            return self.GetMood(ref a_component, value, interactionCount, falloff);
        }

        // The value fades along a_falloff with the number of times this source actor already caused the feeling, and is
        // 0 past a_interactionCount repeats (a negative count turns the falloff off).
        [Restores(FH, "GetMood")]
        public static float GetMood(ref FeelingHistory self, ref FeelingsC a_component, float a_value, int a_interactionCount, AnimationCurve a_falloff) {
            GameData_Feelings.Data.GetHistory(a_component.ActorId, self.Source, self.SourceActorId, out int actorCount, out int totalCount);
            if (a_interactionCount < 0) return a_value;
            if (actorCount > a_interactionCount) return 0f;
            if (actorCount < 0) actorCount = 0;
            return a_falloff.Evaluate((float)actorCount / (float)a_interactionCount) * a_value;
        }
    }

    // Core.Feelings.DailyStats (ISIL DailyStats.txt): per-day tallies kept in GameData_Feelings.
    public static class RestoredFeelModDailyStats {
        const string DS = "Core.Feelings.DailyStats";

        [Restores(DS, ".ctor")]
        public static void Ctor(DailyStats self) { }

        [Restores(DS, "Serialize")]
        public static void Serialize(DailyStats self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(DS, "SerializeChild")]
        public static void SerializeChild(DailyStats self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ThumbsUpTally, 0);
            a_serializer.AddInt(14, ref self.MoneyTally, 0);
            a_serializer.AddInt(14, ref self.EGOTally, 0);
            a_serializer.AddInt(14, ref self.TouristTally, 0);
            a_serializer.AddInt(14, ref self.NegativeInteractionCount, 0);
            a_serializer.AddInt(14, ref self.NeutralInteractionCount, 0);
            a_serializer.AddInt(14, ref self.PositiveInteractionCount, 0);
        }

        [Restores(DS, "SetDefaultValues")]
        public static void SetDefaultValues(DailyStats self) { }

        [Restores(DS, "GetOrCreateStats")]
        public static DailyStats GetOrCreateStats(int a_day) {
            GameData_Feelings data = GameData_Feelings.Data;
            if (GameData_Feelings.__f_m_dailyStats(data).TryGetValue(a_day, out DailyStats stats)) return stats;
            stats = new DailyStats();
            GameData_Feelings.__f_m_dailyStats(data)[a_day] = stats;
            return stats;
        }

        // The five Add* methods and OnExitScore inline GameData_Feelings.TriggerDailyStatUpdate.
        [Restores(DS, "AddThumbsUp")]
        public static void AddThumbsUp(int a_day, bool a_triggerEvent) {
            DailyStats.GetOrCreateStats(a_day).ThumbsUpTally++;
            if (a_triggerEvent) GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }

        [Restores(DS, "AddMoney")]
        public static void AddMoney(int a_day, int a_amount, bool a_triggerEvent) {
            DailyStats.GetOrCreateStats(a_day).MoneyTally += a_amount;
            if (a_triggerEvent) GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }

        [Restores(DS, "AddEGO")]
        public static void AddEGO(int a_day, int a_amount, bool a_triggerEvent) {
            DailyStats.GetOrCreateStats(a_day).EGOTally += a_amount;
            if (a_triggerEvent) GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }

        [Restores(DS, "AddTourist")]
        public static void AddTourist(int a_day, bool a_triggerEvent) {
            DailyStats.GetOrCreateStats(a_day).TouristTally++;
            if (a_triggerEvent) GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }

        [Restores(DS, "AddInteraction")]
        public static void AddInteraction(int a_day, EFeeling a_feeling, bool a_triggerEvent) {
            DailyStats stats = DailyStats.GetOrCreateStats(a_day);
            switch (a_feeling) {
                case EFeeling.Negative: stats.NegativeInteractionCount++; break;
                case EFeeling.Neutral: stats.NeutralInteractionCount++; break;
                case EFeeling.Positive: stats.PositiveInteractionCount++; break;
                default: throw new ArgumentOutOfRangeException("a_feeling", a_feeling, null);
            }
            if (a_triggerEvent) GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }

        // A leaving visitor: one more tourist, a thumbs up when the exit score passes, and the EGO earned.
        [Restores(DS, "OnExitScore")]
        public static void OnExitScore(int a_day, ExitScore a_exitScore, int a_egoValue) {
            DailyStats stats = DailyStats.GetOrCreateStats(a_day);
            stats.TouristTally++;
            if (a_exitScore.IsPass) stats.ThumbsUpTally++;
            stats.EGOTally += a_egoValue;
            GameData_Feelings.Data.TriggerDailyStatUpdate(a_day);
        }
    }

    // Core.Feelings.FeelingsDataSource (+Feeling) and FeelingsProviderModule (ISIL FeelingsDataSource.txt,
    // FeelingsDataSource_NestedType_Feeling.txt, FeelingsProviderModule.txt): the feelings table with per-type details
    // (sprite, emotes, event, default mood) and the thought-bubble throttling.
    public static class RestoredFeelModDataSource {
        const string FD = "Core.Feelings.FeelingsDataSource";
        const string FF = "Core.Feelings.FeelingsDataSource/Feeling";
        const string FP = "Core.Feelings.FeelingsProviderModule";

        [Restores(FD, ".ctor")]
        public static void Ctor(FeelingsDataSource self) {
            self.m_expressionRepeatTime = 8f;
            self.m_expressionMinTime = 1.5f;
            self.m_feelingExpressionTracker = new Dictionary<Feeling, float>();
        }

        [Restores(FD, "get_DataSource")]
        public static FeelingsDataSource get_DataSource() => GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>();

        [Restores(FD, "TryGetDefaultMood")]
        public static bool TryGetDefaultMood(FeelingsDataSource self, EFeeling a_feeling, out Mood a_mood) {
            FeelingsDataSource.Detail[] details = self.Details;
            for (int i = 0; i < details.Length; i++) {
                if (details[i].FeelingType == a_feeling) {
                    a_mood = details[i].DefaultMoodValue;
                    return true;
                }
            }
            a_mood = default;
            return false;
        }

        [Restores(FD, "TryGetEmote")]
        public static bool TryGetEmote(FeelingsDataSource self, EFeeling a_result, out NPCEmoteSO a_emote) {
            FeelingsDataSource.Detail[] details = self.Details;
            for (int i = 0; i < details.Length; i++) {
                if (details[i].FeelingType == a_result && details[i].Emotes.Length != 0) {
                    a_emote = ArrayExtensions.Random(details[i].Emotes);
                    return true;
                }
            }
            a_emote = null;
            return false;
        }

        [Restores(FD, "TryGetEvent")]
        public static bool TryGetEvent(FeelingsDataSource self, EFeeling a_result, out ActorEventSO a_event) {
            FeelingsDataSource.Detail[] details = self.Details;
            for (int i = 0; i < details.Length; i++) {
                FeelingsDataSource.Detail detail = details[i];
                if (detail.FeelingType == a_result && detail.ActorEvent) {
                    a_event = detail.ActorEvent;
                    return true;
                }
            }
            a_event = null;
            return false;
        }

        // A random generic thought line for the feeling type (anything but negative / positive reads the neutral list).
        [Restores(FD, "GetDefaultExpress")]
        public static LocalizedString GetDefaultExpress(FeelingsDataSource self, EFeeling a_defaultFeeling) {
            LocalizedString result = default;
            LocalizedString[] lines;
            switch (a_defaultFeeling) {
                case EFeeling.Negative: lines = FeelingsDataSource.DataSource.m_defaultFeelingExpress_Negative; break;
                case EFeeling.Positive: lines = FeelingsDataSource.DataSource.m_defaultFeelingExpress_Positive; break;
                default: lines = FeelingsDataSource.DataSource.m_defaultFeelingExpress_Neutral; break;
            }
            Rando.global.TryGetRandomElement(lines, out result);
            return result;
        }

        // The "thought bubbles" option: 0 = none, 1 = negative only, 2 = positive only, else all. Then the feeling's own
        // expression mode (NEVER / ALWAYS / roll the repeat throttle).
        [Restores(FD, "ShouldDisplayExpression")]
        public static bool ShouldDisplayExpression(FeelingsDataSource self, Feeling a_feeling) {
            int option = GameOptions.Options.GetOption(EOptionsKeys.thoughtbubbles, 3);
            if (option == 0) return false;
            if (option == 1) {
                if (a_feeling.m_defaultFeeling != EFeeling.Negative) return false;
            } else if (option == 2) {
                if (a_feeling.m_defaultFeeling != EFeeling.Positive) return false;
            }
            bool display;
            switch (Feeling.__f_m_expressionMode(a_feeling)) {
                case FeelingsDataSource.EExpressionMode.NEVER:
                    return false;
                case FeelingsDataSource.EExpressionMode.ALWAYS:
                    display = true;
                    break;
                default:
                    display = FeelingsDataSource.DataSource.RollExpressionChance(a_feeling);
                    if (!display) return false;
                    break;
            }
            self.m_lastExpressionTime = SingletonManager<TimeManager>.Instance.AppTime_Last;
            return display;
        }

        // A feeling is expressed again only m_expressionRepeatTime after its last bubble and m_expressionMinTime after
        // any bubble; neutral feelings without their own lines are never expressed.
        [Restores(FD, "RollExpressionChance")]
        public static bool RollExpressionChance(FeelingsDataSource self, Feeling a_feeling) {
            LocalizedString[] express = Feeling.__f_m_expressString(a_feeling);
            if ((express == null || express.Length == 0) && a_feeling.m_defaultFeeling == EFeeling.Neutral) return false;
            if (self.m_feelingExpressionTracker.ContainsKey(a_feeling)) {
                float now = SingletonManager<TimeManager>.Instance.AppTime_Last;
                float last = self.m_feelingExpressionTracker[a_feeling];
                if (self.m_expressionRepeatTime > now - last) return false;
                if (self.m_expressionMinTime > now - self.m_lastExpressionTime) return false;
                self.m_feelingExpressionTracker[a_feeling] = now;
            } else {
                Dictionary<Feeling, float> tracker = self.m_feelingExpressionTracker;
                tracker.Add(a_feeling, SingletonManager<TimeManager>.Instance.AppTime_Last);
            }
            return true;
        }

        [Restores(FD, "TryGetSprite")]
        public static bool TryGetSprite(FeelingsDataSource self, EFeeling a_result, out Sprite a_sprite) {
            FeelingsDataSource.Detail[] details = self.Details;
            for (int i = 0; i < details.Length; i++) {
                if (details[i].FeelingType == a_result) {
                    a_sprite = details[i].Sprite;
                    return true;
                }
            }
            a_sprite = null;
            return false;
        }

        [Restores(FD, "TryGetExitSprite")]
        public static bool TryGetExitSprite(FeelingsDataSource self, EFeeling a_value, out Sprite a_sprite) {
            switch (a_value) {
                case EFeeling.Negative: a_sprite = self.ExitSprite_ThumbsDown; break;
                case EFeeling.Neutral:
                case EFeeling.Positive: a_sprite = self.ExitSprite_ThumbsUp; break;
                default: throw new ArgumentOutOfRangeException("a_value", a_value, null);
            }
            return a_sprite;
        }

        // On exit: every desire that has an exit value which is not met and names an "unmet" feeling logs that feeling
        // (already processed) in the agent's history.
        [Restores(FD, "ProcessUnmetDesires")]
        public static void ProcessUnmetDesires(FeelingsDataSource self, int a_agentId, CalendarTime a_time, ref ExitScore a_score) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Feelings data)) return;
            if (a_score.UnmetDesires == null) return;
            foreach (KeyValuePair<StatType, int> desire in a_score.UnmetDesires) {
                StatType stat = desire.Key;
                if (!a_score.CheckExitValue(stat, false, out IExitValue exitValue)) continue;
                if (exitValue.IsMet(stat, ref a_score)) continue;
                if (!exitValue.TryGetUnmetFeeling(stat, out FeelingRef feeling)) continue;
                FeelingHistory history = FeelingHistory.New(feeling, a_agentId, a_agentId, a_time.TotalTimeInSeconds);
                history.Processed = true;
                data.AddToHistory(a_agentId, a_time, ref history);
            }
        }

        // ---- FeelingsDataSource.Feeling ----
        [Restores(FF, ".ctor")]
        public static void Feeling_Ctor(Feeling self) {
            self.TotalLimit = -1;
            self.LimitPerOwner = -1;
        }

        [Restores(FF, "ApplyStats")]
        public static void Feeling_ApplyStats(Feeling self, int a_actorId) {
            StatValueCollection.Apply(a_actorId, self.ApplyOnFeeling, true);
        }

        // ---- FeelingsProviderModule ----
        [Restores(FP, ".ctor")]
        public static void Provider_Ctor(FeelingsProviderModule self) {
            self.Name = "Feelings Provider";
        }

        // Native returns true on both paths: with no entry for a_type the feeling is the empty Ref.
        [Restores(FP, "TryGetFeeling")]
        public static bool Provider_TryGetFeeling(FeelingsProviderModule self, FeelingsProviderModule.EEventType a_type, out FeelingRef a_feeling) {
            FeelingsProviderModule.Info[] infos = FeelingsProviderModule.__f_m_feelingInfo(self);
            for (int i = 0; i < infos.Length; i++) {
                if (infos[i].EventType == a_type) {
                    a_feeling = infos[i].Feelings;
                    return true;
                }
            }
            a_feeling = default;
            return true;
        }
    }
}
