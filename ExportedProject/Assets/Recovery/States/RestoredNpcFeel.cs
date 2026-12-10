using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Bags;
using Core.Calendar;
using Core.Common.Data;
using Core.Data;
using Core.Feelings;
using Core.Feelings.ExitChecks;
using Core.Level;
using Core.Managers;
using Core.NPC;
using Core.Serialization;
using Core.Spawning;
using Core.Stats;
using Core.Types;
using UnityEngine;
using FeelingRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;
using FeelingsC = Core.Feelings.FeelingsModule.Component;
using NpcDefC = Core.Actors.Modules.NPCDefinitionModule.Component;
using PermC = Core.Actors.Modules.PermissionsModule.Component;
using StatC = Core.Actors.Modules.StatModule.Component;
using WalletC = Core.Actors.Modules.WalletModule.Component;
using BagC = Core.Bags.BagModule.Component;

namespace GGT.Recovery.States {
    // Core.NPC.NPCUtils (ISIL NPCUtils.txt): townie counting and "has this NPC joined the town" queries.
    // A townie is an actor with an NPC definition that is not a tourist, was not spawned by a spawner
    // (no SpawnedActorComponent) and whose permissions module allows both the home and the work category.
    public static class RestoredNpcFeelUtils {
        const string NU = "Core.NPC.NPCUtils";

        [Restores(NU, "HasJoinedTown", IsStatic = true)]
        public static bool HasJoinedTown(NPCDefSO a_def, out int a_actorId) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                foreach (int id in actors) {
                    NpcDefC npcC = NpcDefC.Components.Get(id);
                    if (npcC.m_npcDef == a_def && NPCUtils.HasJoinedTown(id)) {
                        a_actorId = id;
                        return true;
                    }
                }
                a_actorId = -1;
                return false;
            }
        }

        [Restores(NU, "HasJoinedTown", IsStatic = true)]
        public static bool HasJoinedTown(int a_actorId) {
            if (!NpcDefC.Components.TryGet(a_actorId, out NpcDefC _)) return false;
            return !SpawnedActorComponent.Components.Has(a_actorId);
        }

        [Restores(NU, "DoesUniqueNPCExist")]
        public static bool DoesUniqueNPCExist(NPCDefSO a_npc, out int a_uniqueId) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                a_uniqueId = -1;
                foreach (int id in actors) {
                    NpcDefC npcC = NpcDefC.Components.Get(id);
                    if (npcC.m_npcDef == a_npc) {
                        if (a_uniqueId != -1) return false;
                        a_uniqueId = id;
                    }
                }
                return a_uniqueId != -1;
            }
        }

        [Restores(NU, "GetCurrentPendingTownieCount")]
        public static int GetCurrentPendingTownieCount(NPCSpawnData.SpawnGroup_InWorld[] a_ignoreList) {
            int count = 0;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                foreach (int id in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (Actor.__f_m_actorType(actor).Is(EActorTag.Tourist)) continue;
                    if (SpawnedActorComponent.Components.Has(id)) continue;
                    NpcDefC npcC = NpcDefC.Components.Get(id);
                    if (NPCUtils.ContainsNPC(a_ignoreList, npcC.m_npcDef)) continue;
                    count++;
                }
            }
            return count;
        }

        [Restores(NU, "GetCurrentTownieCount", IsStatic = true)]
        public static int GetCurrentTownieCount(PermissionsDef a_permission, PropActorType[] a_sources) {
            int count = 0;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                GlobalVars_Permissions vars = GlobalVars.Get<GlobalVars_Permissions>();
                foreach (int id in actors) {
                    if (!IsTownie(id, vars, out PermC permC)) continue;
                    if (!NPCUtils.CheckSources(id, ref permC, a_permission, a_sources)) continue;
                    count++;
                }
            }
            return count;
        }

        [Restores(NU, "CheckSources")]
        public static bool CheckSources(int a_id, ref PermC a_permissionsC, PermissionsDef a_permission, PropActorType[] a_sources) {
            if (a_permissionsC.AssignedPermissions == null) return false;
            if (!a_permissionsC.AssignedPermissions.TryGetValue(a_permission, out HashSet<int> owners)) return false;
            if (a_sources == null || a_sources.Length == 0) return true;
            foreach (int ownerId in owners) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(ownerId, out Actor owner)) continue;
                if (System.Linq.Enumerable.Contains<ActorType>(a_sources, Actor.__f_m_actorType(owner))) return true;
            }
            return false;
        }

        [Restores(NU, "GetCurrentTownieCount", IsStatic = true)]
        public static int GetCurrentTownieCount(bool a_requireHouse, bool a_requireJob) {
            int count = 0;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                GlobalVars_Permissions vars = GlobalVars.Get<GlobalVars_Permissions>();
                foreach (int id in actors) {
                    if (!IsTownie(id, vars, out PermC permC)) continue;
                    if (a_requireHouse && !permC.HasPermission(vars.HomeCategory)) continue;
                    if (a_requireJob && !permC.HasPermission(vars.WorkCategory)) continue;
                    count++;
                }
            }
            return count;
        }

        [Restores(NU, "GetCurrentTownieCount", IsStatic = true)]
        public static int GetCurrentTownieCount() {
            int count = 0;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                NpcDefC.Components.GetActors(actors);
                GlobalVars_Permissions vars = GlobalVars.Get<GlobalVars_Permissions>();
                foreach (int id in actors) {
                    if (!IsTownie(id, vars, out PermC _)) continue;
                    count++;
                }
            }
            return count;
        }

        // The filter the three GetCurrentTownieCount overloads repeat inline, in native order.
        static bool IsTownie(int a_id, GlobalVars_Permissions a_vars, out PermC a_permC) {
            a_permC = default;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out Actor actor)) return false;
            if (Actor.__f_m_actorType(actor).Is(EActorTag.Tourist)) return false;
            if (SpawnedActorComponent.Components.Has(a_id)) return false;
            if (!PermC.Components.TryGet(a_id, out a_permC)) return false;
            if (!System.Linq.Enumerable.Contains(a_permC.Source.AllowedPermissionCategories, a_vars.HomeCategory)) return false;
            if (!System.Linq.Enumerable.Contains(a_permC.Source.AllowedPermissionCategories, a_vars.WorkCategory)) return false;
            return true;
        }

        [Restores(NU, "ContainsNPC")]
        public static bool ContainsNPC(NPCSpawnData.SpawnGroup_InWorld[] a_groups, NPCDefSO a_npcDef) {
            for (int i = 0; i < a_groups.Length; i++) {
                if (System.Linq.Enumerable.Contains(a_groups[i].NPCDefs, a_npcDef)) return true;
            }
            return false;
        }
    }

    // Core.Feelings.GameData_Feelings (ISIL GameData_Feelings.txt, GameData_Feelings_NestedType___c.txt):
    // per-save feelings history of lodged NPCs (kept for one day after the last entry) and the daily stats.
    public static class RestoredNpcFeelData {
        const string GF = "Core.Feelings.GameData_Feelings";
        const double LodgeTimeHistory = 86400.0; // 0x1848082F0 (f64) = LODGE_TIME_HISTORY

        [Restores(GF, "OnNewGame")]
        public static void OnNewGame(GameData_Feelings self, WorldData a_data) { }

        [Restores(GF, "SerializeChild")]
        public static void SerializeChild(GameData_Feelings self, Serializer a_serializer) {
            self.UID.AddSerialize(a_serializer, 14);
            a_serializer.AddDictionary<int, double>(14, ref GameData_Feelings.__f_m_lodgeTime(self), new Dictionary<int, double>(),
                (Serializer.ActionRefT<int, double>)((ref int a_key, ref double a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(14, ref a_key, 0);
                    a_dictSerializer.AddDouble(14, ref a_value, 0.0);
                }));
            a_serializer.AddDictionary<int, List<FeelingHistory>>(14, ref GameData_Feelings.__f_m_feelingHistory(self), new Dictionary<int, List<FeelingHistory>>(),
                (Serializer.ActionRefT<int, List<FeelingHistory>>)((ref int a_key, ref List<FeelingHistory> a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(14, ref a_key, 0);
                    a_dictSerializer.AddChildList<FeelingHistory>(14, ref a_value, new List<FeelingHistory>());
                }));
            a_serializer.AddDictionary<int, DailyStats>(14, ref GameData_Feelings.__f_m_dailyStats(self), new Dictionary<int, DailyStats>(),
                (Serializer.ActionRefT<int, DailyStats>)((ref int a_key, ref DailyStats a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(14, ref a_key, 0);
                    SerializationExtensions.AddChildSerialize<DailyStats>(a_dictSerializer, 14, ref a_value);
                }));
        }

        [Restores(GF, "get_FeelingHistory")]
        public static Dictionary<int, List<FeelingHistory>> get_FeelingHistory(GameData_Feelings self) => GameData_Feelings.__f_m_feelingHistory(self);

        [Restores(GF, "get_DailyStats")]
        public static Dictionary<int, DailyStats> get_DailyStats(GameData_Feelings self) => GameData_Feelings.__f_m_dailyStats(self);

        [Restores(GF, "OnNewDay")]
        public static void OnNewDay(GameData_Feelings self) {
            self.CleanStats();
        }

        [Restores(GF, "CleanStats")]
        public static void CleanStats(GameData_Feelings self) {
            using (ThreadSafeListPool<int>.Get(out List<int> remove)) {
                double now = SingletonManager<CalendarManager>.Instance.m_time.TotalTimeInSeconds;
                foreach (KeyValuePair<int, double> lodge in GameData_Feelings.__f_m_lodgeTime(self)) {
                    if (now - lodge.Value > LodgeTimeHistory) remove.Add(lodge.Key);
                }
                foreach (int actorId in remove) {
                    GameData_Feelings.__f_m_lodgeTime(self).Remove(actorId);
                    GameData_Feelings.__f_m_feelingHistory(self).Remove(actorId);
                }
                foreach (List<FeelingHistory> history in GameData_Feelings.__f_m_feelingHistory(self).Values) {
                    for (int i = history.Count - 1; i >= 0; i--) {
                        if (now - history[i].Time > LodgeTimeHistory) history.RemoveAt(i);
                    }
                }
                remove.Clear();
                int day = SingletonManager<CalendarManager>.Instance.m_time.DayCount;
                foreach (KeyValuePair<int, DailyStats> stats in GameData_Feelings.__f_m_dailyStats(self)) {
                    if (day - stats.Key > GameData_Feelings.LODGE_DAY_HISTORY) remove.Add(stats.Key);
                }
                foreach (int dayIndex in remove) GameData_Feelings.__f_m_dailyStats(self).Remove(dayIndex);
            }
        }

        [Restores(GF, "AddCurrentToHistory")]
        public static void AddCurrentToHistory(GameData_Feelings self, int a_actorId, CalendarTime a_time) {
            if (!FeelingsC.Components.TryGet(a_actorId, out FeelingsC feelingsC)) return;
            GameData_Feelings.__f_m_lodgeTime(self)[a_actorId] = a_time.TotalTimeInSeconds;
            if (!GameData_Feelings.__f_m_feelingHistory(self).ContainsKey(a_actorId))
                GameData_Feelings.__f_m_feelingHistory(self).Add(a_actorId, new List<FeelingHistory>());
            GameData_Feelings.__f_m_feelingHistory(self)[a_actorId].AddRange(FeelingsC.__f_m_currentFeelings(ref feelingsC));
        }

        [Restores(GF, "AddToHistory")]
        public static void AddToHistory(GameData_Feelings self, int a_actorId, CalendarTime a_time, ref FeelingHistory a_history) {
            GameData_Feelings.__f_m_lodgeTime(self)[a_actorId] = a_time.TotalTimeInSeconds;
            if (!GameData_Feelings.__f_m_feelingHistory(self).ContainsKey(a_actorId))
                GameData_Feelings.__f_m_feelingHistory(self).Add(a_actorId, new List<FeelingHistory>());
            GameData_Feelings.__f_m_feelingHistory(self)[a_actorId].Add(a_history);
            if (self.OnFeelingsUpdated != null) self.OnFeelingsUpdated.Invoke(a_actorId, a_time.DayCount, a_history);
        }

        [Restores(GF, "HasFeltAnythingRecently")]
        public static bool HasFeltAnythingRecently(GameData_Feelings self, int a_agentId, double a_totalTimeInSeconds, double a_time, out double a_timeSince) {
            a_timeSince = -1.0;
            if (!GameData_Feelings.__f_m_feelingHistory(self).TryGetValue(a_agentId, out List<FeelingHistory> history)) return false;
            if (history.Count == 0) return false;
            double since = a_totalTimeInSeconds - history[history.Count - 1].Time;
            if (since > a_time) return false;
            a_timeSince = since;
            return true;
        }

        [Restores(GF, "HasFelt")]
        public static bool HasFelt(GameData_Feelings self, int a_agentId, double a_totalTimeInSeconds, FeelingRef a_feeling, out double a_timeSince) {
            a_timeSince = -1.0;
            if (!GameData_Feelings.__f_m_feelingHistory(self).TryGetValue(a_agentId, out List<FeelingHistory> history)) return false;
            for (int i = history.Count - 1; i >= 0; i--) {
                FeelingHistory entry = history[i];
                double since = a_totalTimeInSeconds - entry.Time;
                if (entry.Source.Equals(a_feeling)) {
                    a_timeSince = since;
                    return true;
                }
            }
            return false;
        }

        [Restores(GF, "GetHistory")]
        public static void GetHistory(GameData_Feelings self, int a_actorId, FeelingRef a_feeling, int a_sourceActorId, out int a_actorCount, out int a_totalCount) {
            a_actorCount = 0;
            a_totalCount = 0;
            if (!GameData_Feelings.__f_m_feelingHistory(self).TryGetValue(a_actorId, out List<FeelingHistory> history)) return;
            foreach (FeelingHistory entry in history) {
                if (!entry.Processed) continue;
                if (!a_feeling.Equals(entry.Source)) continue;
                if (entry.SourceActorId == a_sourceActorId) a_actorCount++;
                a_totalCount++;
            }
        }

        [Restores(GF, "GetHistory")]
        public static List<FeelingHistory> GetHistory(GameData_Feelings self, int a_actorId) {
            return GameData_Feelings.__f_m_feelingHistory(self).TryGetValue(a_actorId, out List<FeelingHistory> history) ? history : null;
        }

        [Restores(GF, "GetExitScore")]
        public static bool GetExitScore(GameData_Feelings self, int a_actorId, CalendarTime a_time, out ExitScore a_score) {
            a_score = default;
            if (!FeelingsC.Components.TryGet(a_actorId, out FeelingsC feelingsC)) return false;
            float mood = FeelingsC.__f_m_mood(ref feelingsC);
            a_score.Mood = mood;
            a_score.MoodRange = feelingsC.GetMoodRange();
            FloatRange range = feelingsC.GetMoodRange();
            a_score.MoodCapReached = range.Min >= mood || mood >= range.Max;
            a_score.UnmetDesires = FeelingsC.__f_m_unmetDesires(ref feelingsC);
            a_score.CustomDesires = GlobalVars_Stats.GetDesireStats(a_actorId);
            if (SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawnedC)) {
                CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data;
                double now = Math.Floor(a_time.TotalTimeInSeconds / (double)calendar.SecondsPerMinute);
                double arrival = Math.Floor(spawnedC.ArrivalTime.TotalTimeInSeconds / (double)calendar.SecondsPerMinute);
                a_score.MinutesSpentInTown = (int)now - (int)arrival;
                if (spawnedC.SourceSpawnable is NPCArchetypeSO archetype) a_score.Archetype = archetype;
            }
            if (GameData_Feelings.__f_m_feelingHistory(self).TryGetValue(a_actorId, out List<FeelingHistory> history)) {
                foreach (FeelingHistory entry in history) {
                    if (!entry.Processed) continue;
                    a_score.Tally++;
                    FeelingsDataSource.Feeling feeling = DataSourceValue<FeelingsDataSource.Feeling>.GetOrElse(entry.Source, null);
                    int value = 0;
                    if (feeling != null) {
                        value = (int)feeling.m_defaultFeeling;
                        switch (feeling.m_defaultFeeling) {
                            case FeelingsDataSource.EFeeling.Negative: a_score.NegTally++; break;
                            case FeelingsDataSource.EFeeling.Neutral: a_score.NeutralTally++; break;
                            case FeelingsDataSource.EFeeling.Positive: a_score.PositiveTally++; break;
                            default: throw new ArgumentOutOfRangeException();
                        }
                    } else {
                        a_score.NeutralTally++;
                    }
                    a_score.Score += (float)value;
                }
                a_score.OverallFeeling = (FeelingsDataSource.EFeeling)(int)Mathf.Clamp(a_score.Score / (float)a_score.Tally, -1f, 1f);
            }
            if (StatC.Components.TryGet(a_actorId, out StatC statC)) a_score.StatTally = statC.StatTally;
            if (WalletC.Components.TryGet(a_actorId, out WalletC walletC)) {
                int spent = WalletC.__f_m_spent(ref walletC);
                int cap = WalletC.__f_m_cap(ref walletC);
                float total = cap != 0 ? (float)cap : (float)(spent + WalletC.__f_m_count(ref walletC));
                a_score.MoneySpent = Mathf.Clamp01((float)spent / total);
            }
            if (BagC.Components.TryGet(a_actorId, out BagC bagC)) a_score.BagFillPercent = bagC.BagFillPercent;
            return true;
        }

        [Restores(GF, "TryGetDailyStats")]
        public static bool TryGetDailyStats(GameData_Feelings self, int a_dayIndex, out DailyStats a_stats) {
            return GameData_Feelings.__f_m_dailyStats(self).TryGetValue(a_dayIndex, out a_stats);
        }

        [Restores(GF, "TriggerDailyStatUpdate")]
        public static void TriggerDailyStatUpdate(GameData_Feelings self, int a_day) {
            if (self.OnDailyStatsChanged != null) self.OnDailyStatsChanged.Invoke(a_day);
        }
    }

    // Core.Feelings.ExitChecks.* (ISIL ExitCheck*.txt): per-desire checks deciding whether a leaving NPC's desire counts as met.
    public static class RestoredNpcFeelExitChecks {
        const string NS = "Core.Feelings.ExitChecks.";

        [Restores(NS + "ExitCheckDefault", "PassesExitCheck")]
        public static bool Default_PassesExitCheck(ExitCheckDefault self, StatType a_statType, ref ExitScore a_score) {
            if (a_score.UnmetDesires == null || a_score.StatTally == null) return false;
            // 0x184808274 = 5f
            float allowedUnmet = (float)a_score.MinutesSpentInTown / 5f * ExitCheckDefault.__f_m_threshold(self);
            a_score.StatTally.TryGetValue(a_statType, out int tally);
            a_score.UnmetDesires.TryGetValue(a_statType, out int unmet);
            int minTally = ExitCheckDefault.__f_m_minTallyCount(self);
            if (minTally > 0 && tally < minTally) return false;
            return allowedUnmet > (float)unmet;
        }

        [Restores(NS + "ExitCheckHunger", "PassesExitCheck")]
        public static bool Hunger_PassesExitCheck(ExitCheckHunger self, StatType a_statType, ref ExitScore a_score) {
            if (ExitCheckHunger.__f_m_moneySpentThreshold(self) > a_score.MoneySpent) return false;
            if (a_score.StatTally == null) return false;
            if (!a_score.StatTally.TryGetValue(a_statType, out int tally)) return false;
            return tally > ExitCheckHunger.__f_m_minStatTally(self);
        }

        [Restores(NS + "ExitCheckMinCount", "PassesExitCheck")]
        public static bool MinCount_PassesExitCheck(ExitCheckMinCount self, StatType a_statType, ref ExitScore a_score) {
            if (a_score.StatTally == null) return false;
            a_score.StatTally.TryGetValue(a_statType, out int tally);
            return tally >= ExitCheckMinCount.__f_m_minCount(self);
        }

        // The three constructors below are empty in native code (no field initialisers).
        [Restores(NS + "ExitCheckMinCount", ".ctor")]
        public static void MinCount_Ctor(ExitCheckMinCount self) { }

        [Restores(NS + "ExitCheckNone", ".ctor")]
        public static void None_Ctor(ExitCheckNone self) { }

        [Restores(NS + "ExitCheckOverride", ".ctor")]
        public static void Override_Ctor(ExitCheckOverride self) { }

        [Restores(NS + "ExitCheckNone", "PassesExitCheck")]
        public static bool None_PassesExitCheck(ExitCheckNone self, StatType a_statType, ref ExitScore a_score) => true;

        [Restores(NS + "ExitCheckShop", "PassesExitCheck")]
        public static bool Shop_PassesExitCheck(ExitCheckShop self, StatType a_statType, ref ExitScore a_score) {
            return a_score.BagFillPercent >= ExitCheckShop.__f_m_minBagFillPercent(self);
        }

        [Restores(NS + "ExitCheckOverride", "IsMet")]
        public static bool Override_IsMet(ExitCheckOverride self, StatType a_stat, ref ExitScore a_score) {
            IExitCheck[] checks = self.ExitChecks;
            for (int i = 0; i < checks.Length; i++) {
                if (!checks[i].PassesExitCheck(a_stat, ref a_score)) return false;
            }
            return true;
        }

        [Restores(NS + "ExitCheckOverride", "get_UnmetFeeling")]
        public static FeelingRef Override_get_UnmetFeeling(ExitCheckOverride self) => default;

        [Restores(NS + "ExitCheckOverride", "TryGetUnmetFeeling")]
        public static bool Override_TryGetUnmetFeeling(ExitCheckOverride self, StatType a_statType, out FeelingRef a_feeling) {
            if (a_statType is IExitValue exitValue) return exitValue.TryGetUnmetFeeling(a_statType, out a_feeling);
            a_feeling = default;
            return false;
        }
    }
}
