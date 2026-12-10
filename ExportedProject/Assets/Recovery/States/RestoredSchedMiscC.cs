using System;
using System.Collections.Generic;
using System.Diagnostics;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Calendar;
using Core.Data;
using Core.Feelings;
using Core.Managers.Common;
using Core.RuntimeData;
using Core.Sim.Systems;
using Core.Stats;
using Core.Utils;
using UnityEngine;
using SMc_Collection = Core.Actors.Actions.PotentialAction.Collection;
using SMc_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using SMc_StatC = Core.Actors.Modules.StatModule.Component;

namespace GGT.Recovery.States {
    // TouristSorter + TouristTaskCache: the time-sliced tourist action choice used by TouristScheduleManager.
    //
    //   TouristTaskCache.Set(tourist, time)    reset counters, remaining desires (ExitScore.GetRemainingDesires)
    //   Begin(actions)                         clear the tourist's normalised stats, queue every owner id of a_actions
    //   ProcessActions (per frame)             pop owners while the frame budget (Source.MSPerIteration ms) lasts and
    //                                          let the manager FilterAvailableActions them into PotentialActions
    //   BeginChoice                            goals, distance relevance (Rest stat raw / raw cap, 0 during the initial
    //                                          cooldown), TouristSorter.Sort -> m_choiceSortOrder
    //   ProcessChoice (per frame)              walk the sort order within the budget; first valid action that
    //                                          ScheduleSystem.TryExecuteSchedule accepts wins
    //   TouristSorter.Sort: desire stat weights of the tourist, their caps, List.Sort(SortPotentialActions) (HIGH sort
    //   mode first, then valid distance, then blended weight), then GenerateSortOrder shuffles runs of equal weight.
    public static class RestoredSchedMiscC {
        const string TS = "Core.Actors.Actions.Scheduling.TouristSorter";
        const string TTC = "Core.Actors.Actions.Scheduling.TouristTaskCache";

        // ================================================================ TouristSorter

        [Restores(TS, ".ctor")]
        public static void TouristSorter_Ctor(TouristSorter self) {
            TouristSorter.__f_m_statWeights(self) = new Dictionary<StatType, float>();
            TouristSorter.__f_m_statCaps(self) = new Dictionary<StatType, float>();
        }

        [Restores(TS, "Clear")]
        public static void TouristSorter_Clear(TouristSorter self) {
            TouristSorter.__f_m_actorId(self) = -1;
            TouristSorter.__f_m_statWeights(self)?.Clear();
            TouristSorter.__f_m_statCaps(self)?.Clear();
        }

        [Restores(TS, "Sort")]
        public static void TouristSorter_Sort(TouristSorter self, int a_targetId, float a_distanceRelevance, ref SMc_Collection a_actions, ref List<int> a_sortOrder) {
            self.Clear();
            TouristSorter.__f_m_distanceBlend(self) = a_distanceRelevance;
            TouristSorter.__f_m_actorId(self) = a_targetId;
            TouristSorter.GetNormalizedStatWeights(a_targetId, ref TouristSorter.__f_m_statWeights(self));
            self.CollateStatCaps();
            SMc_Collection.__f_m_list(a_actions).Sort(new Comparison<PotentialAction>(self.SortPotentialActions));
            self.GenerateSortOrder(ref a_actions, ref a_sortOrder);
        }

        [Restores(TS, "CollateStatCaps")]
        public static void TouristSorter_CollateStatCaps(TouristSorter self) {
            SMc_StatC statC = SMc_StatC.Components.Get(TouristSorter.__f_m_actorId(self));
            TouristSorter.__f_m_statCaps(self).Clear();
            foreach (KeyValuePair<StatType, float> pair in TouristSorter.__f_m_statWeights(self)) {
                TouristSorter.__f_m_statCaps(self)[pair.Key] = statC.GetCap(pair.Key, false); // inlined natively
            }
        }

        // Indices of a_actions (already sorted) appended to a_sortOrder; each run of (approximately) equal blended
        // weight is shuffled.
        [Restores(TS, "GenerateSortOrder")]
        public static void TouristSorter_GenerateSortOrder(TouristSorter self, ref SMc_Collection a_actions, ref List<int> a_sortOrder) {
            if (SMc_Collection.__f_m_list(a_actions).Count == 0) return;
            int runStart = -1;
            float runWeight = 0f;
            using (ThreadSafeListPool<int>.Get(out List<int> run)) {
                for (int i = 0; ; i++) {
                    if (i >= SMc_Collection.__f_m_list(a_actions).Count) {
                        run.Clear();
                        for (; runStart < SMc_Collection.__f_m_list(a_actions).Count; runStart++) run.Add(runStart);
                        BaseExtensions.Shuffle(run, 0); // inlined natively
                        a_sortOrder.AddRange(run);
                        return;
                    }
                    PotentialAction action = a_actions[i];
                    float blend = Mathf.Clamp01(TouristSorter.__f_m_distanceBlend(self));
                    float weight = (action.Weight - action.WeightNoDistance) * blend + action.WeightNoDistance;
                    if (runStart == -1) {
                        runWeight = weight;
                        runStart = i;
                    } else if (!Mathf.Approximately(runWeight, weight)) {
                        run.Clear();
                        for (; runStart < i; runStart++) run.Add(runStart);
                        BaseExtensions.Shuffle(run, 0); // inlined natively
                        a_sortOrder.AddRange(run);
                        runWeight = weight;
                        runStart = i;
                    }
                }
            }
        }

        // HIGH sort mode first (priority order among HIGH), then valid distance first, then higher blended weight.
        [Restores(TS, "SortPotentialActions")]
        public static int TouristSorter_SortPotentialActions(TouristSorter self, PotentialAction a_A, PotentialAction a_B) {
            int priorityB = a_B.Priority;
            int priorityA = a_A.Priority;
            int priorityOrder = priorityB < priorityA ? -1 : (priorityA < priorityB ? 1 : 0);
            if (a_A.SortMode == PotentialAction.PrioritySortMode.HIGH || a_B.SortMode == PotentialAction.PrioritySortMode.HIGH) {
                if (a_A.SortMode == a_B.SortMode) return priorityOrder;
                return a_A.SortMode != PotentialAction.PrioritySortMode.HIGH ? 1 : -1;
            }
            bool validA = PotentialAction.__f_m_isValidDistance(a_A);
            if (validA != PotentialAction.__f_m_isValidDistance(a_B)) return validA ? -1 : 1;
            float blendA = Mathf.Clamp01(TouristSorter.__f_m_distanceBlend(self));
            float weightA = (a_A.Weight - a_A.WeightNoDistance) * blendA + a_A.WeightNoDistance;
            float blendB = Mathf.Clamp01(TouristSorter.__f_m_distanceBlend(self));
            float weightB = (a_B.Weight - a_B.WeightNoDistance) * blendB + a_B.WeightNoDistance;
            return weightB.CompareTo(weightA);
        }

        [Restores(TS, "CalculateDistanceFalloff")]
        public static float TouristSorter_CalculateDistanceFalloff(float a_distance, float a_multiplier, float a_exponent) {
            float multiplier = a_multiplier;
            if (0f > multiplier) multiplier = 0f;
            else if (multiplier > 1f) multiplier = 1f;
            if (a_exponent == 0f) return 1f;
            return 1f / (Mathf.Pow((1f - multiplier) * a_distance, a_exponent) + 1f);
        }

        // Per desire stat of the actor: clamp(floor(weight * value), 0, cap) / cap.
        [Restores(TS, "GetNormalizedStatWeights")]
        public static void TouristSorter_GetNormalizedStatWeights(int a_actorId, ref Dictionary<StatType, float> a_statWeights) {
            if (!SMc_StatC.Components.TryGet(a_actorId, out SMc_StatC statC)) {
                Core.Debugging.Log.Error(string.Format("Unable to find stat module on {0}", a_actorId));
                return;
            }
            StatType[] desires = GlobalVars_Stats.GetDesireStats(a_actorId);
            for (int i = 0; i < desires.Length; i++) {
                StatType stat = desires[i];
                int value = statC.GetStatValue(stat, false);
                int cap = statC.GetCap(stat, false); // inlined natively
                float weight = statC.GetStatWeight(stat);
                int weighted = (int)Math.Floor(weight * value);
                if (weighted < 0) weighted = 0;
                else if (cap < weighted) weighted = cap;
                a_statWeights[stat] = (float)weighted / (float)cap;
            }
        }

        [Restores(TS, "GetNormalizedStat")]
        public static float TouristSorter_GetNormalizedStat(ref SMc_StatC a_statC, StatType a_statType) {
            int value = a_statC.GetStatValue(a_statType, false);
            int cap = a_statC.GetCap(a_statType, false);
            float weight = a_statC.GetStatWeight(a_statType);
            int weighted = Mathf.FloorToInt(weight * value);
            if (weighted < 0) weighted = 0;
            else if (weighted > cap) weighted = cap;
            return (float)weighted / (float)cap;
        }

        [Restores(TS, "GetNormalizedStat")]
        public static float TouristSorter_GetNormalizedStatValues(int a_value, int a_cap, float a_weight) {
            int weighted = Mathf.FloorToInt(a_value * a_weight);
            if (weighted < 0) weighted = 0;
            else if (weighted > a_cap) weighted = a_cap;
            return (float)weighted / (float)a_cap;
        }

        // Every desire stat: value (cap 100 when present, else value 0 / cap 0) times weight (default 1), normalised.
        [Restores(TS, "Normalize")]
        public static void TouristSorter_Normalize(TouristSorter self, Dictionary<StatType, int> a_statValues, Dictionary<StatType, float> a_statWeights,
            ref Dictionary<StatType, float> a_normalizedWeights) {
            StatType[] desires = GlobalVars_Stats.GetDesireStats(-1);
            for (int i = 0; i < desires.Length; i++) {
                StatType stat = desires[i];
                int value = 0;
                float weight = 1f;
                bool hasValue = a_statValues.TryGetValue(stat, out int found);
                if (hasValue) value = found;
                int cap = hasValue ? 100 : 0;
                if (a_statWeights.TryGetValue(stat, out float foundWeight)) weight = foundWeight;
                int weighted = Mathf.FloorToInt(value * weight);
                if (weighted < 0) weighted = 0;
                else if (cap < weighted) weighted = cap;
                a_normalizedWeights[stat] = (float)weighted / (float)cap;
            }
        }

        // Hoare partition on a_values[stat], pivot = the left element.
        [Restores(TS, "QuickSort")]
        public static List<StatType> TouristSorter_QuickSort(TouristSorter self, List<StatType> a_statTypes, ref Dictionary<StatType, float> a_values, int a_leftIndex, int a_rightIndex) {
            float pivot = a_values[a_statTypes[a_leftIndex]];
            int i = a_leftIndex;
            int j = a_rightIndex;
            while (i <= j) {
                while (a_values[a_statTypes[i]] < pivot) i++;
                while (a_values[a_statTypes[j]] > pivot) j--;
                if (j < i) break;
                StatType atJ = a_statTypes[j];
                StatType atI = a_statTypes[i];
                a_statTypes[i] = atJ;
                a_statTypes[j] = atI;
                i++;
                j--;
            }
            if (a_leftIndex < j) self.QuickSort(a_statTypes, ref a_values, a_leftIndex, j);
            if (i < a_rightIndex) self.QuickSort(a_statTypes, ref a_values, i, a_rightIndex);
            return a_statTypes;
        }

        // ================================================================ TouristTaskCache

        [Restores(TTC, ".ctor")]
        public static void TouristTaskCache_Ctor(TouristTaskCache self) {
            TouristTaskCache.__f_m_actorsToCheck(self) = new Stack<int>();
            TouristTaskCache.__f_m_stopWatch(self) = new Stopwatch();
            TouristTaskCache.__f_m_remainingDesires(self) = new List<StatType>();
            TouristTaskCache.__f_m_choiceIndex(self) = -1;
            TouristTaskCache.__f_m_choiceSortOrder(self) = new List<int>();
            self.PotentialActions = SMc_Collection.Get();
        }

        [Restores(TTC, "get_CurrentElapsed")]
        public static double TouristTaskCache_get_CurrentElapsed(TouristTaskCache self) => TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;

        [Restores(TTC, "Dispose")]
        public static void TouristTaskCache_Dispose(TouristTaskCache self) {
            if (self.PotentialActions == null) return;
            self.PotentialActions.Return();
            self.PotentialActions = null;
        }

        // [Conditional("LOG_TOURIST_CACHE")]: empty in the shipped build.
        [Restores(TTC, "Log")]
        public static void TouristTaskCache_Log(TouristTaskCache self, string a_text, bool a_isError) { }

        [Restores(TTC, "Set")]
        public static void TouristTaskCache_Set(TouristTaskCache self, int a_touristId, CalendarTime a_time) {
            self.TouristId = a_touristId;
            TouristTaskCache.__f_m_state(self) = TouristTaskCache.EState.Start;
            TouristTaskCache.__f_m_stopWatch(self).Reset();
            TouristTaskCache.__f_m_totalTime(self) = 0.0;
            TouristTaskCache.__f_m_timeInFilter(self) = 0.0;
            TouristTaskCache.__f_m_timeInChoose(self) = 0.0;
            TouristTaskCache.__f_m_numFilter(self) = 0;
            TouristTaskCache.__f_m_indexChosen(self) = 0;
            TouristTaskCache.__f_m_totalChoices(self) = 0;
            TouristTaskCache.__f_m_frameCount(self) = 0;
            TouristTaskCache.__f_m_remainingDesires(self).Clear();
            ExitScore.GetRemainingDesires(a_touristId, a_time, ref TouristTaskCache.__f_m_remainingDesires(self), out TouristTaskCache.__f_m_allDesiresMet(self));
        }

        [Restores(TTC, "Begin")]
        public static void TouristTaskCache_Begin(TouristTaskCache self, Dictionary<int, List<ActionsModule.ActionDefinition>> a_actions) {
            StatModuleRuntimeData.Instance.GetOrCreate(self.TouristId, out bool _).NormalizedStats.Clear();
            TouristTaskCache.__f_m_frameCount(self)++;
            TouristTaskCache.__f_m_actorsToCheck(self).Clear();
            foreach (int owner in a_actions.Keys) TouristTaskCache.__f_m_actorsToCheck(self).Push(owner);
        }

        // Returns true once every queued owner has been filtered.
        [Restores(TTC, "ProcessActions")]
        public static bool TouristTaskCache_ProcessActions(TouristTaskCache self, TouristScheduleManager.Instance a_manager, TimeManager.LocalTimeTicker a_time,
            ref SMc_ScheduleC a_scheduleC, ActionMap a_activeActionMap) {
            TouristTaskCache.__f_m_frameCount(self)++;
            Stopwatch stopWatch = TouristTaskCache.__f_m_stopWatch(self);
            stopWatch.Reset();
            stopWatch.Start();
            Stack<int> actors = TouristTaskCache.__f_m_actorsToCheck(self);
            while (actors.Count > 0) {
                if (a_manager.Source.MSPerIteration <= TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds) break;
                int owner = actors.Pop();
                a_manager.FilterAvailableActions(owner, a_activeActionMap, TouristTaskCache.__f_m_remainingDesires(self), a_time, ref self.PotentialActions, ref a_scheduleC);
            }
            TouristTaskCache.__f_m_totalTime(self) += TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;
            TouristTaskCache.__f_m_timeInFilter(self) += TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;
            TouristTaskCache.__f_m_totalChoices(self) = SMc_Collection.__f_m_list(self.PotentialActions).Count;
            TouristTaskCache.__f_m_stopWatch(self).Stop();
            return TouristTaskCache.__f_m_actorsToCheck(self).Count == 0;
        }

        [Restores(TTC, "BeginChoice")]
        public static void TouristTaskCache_BeginChoice(TouristTaskCache self, TouristScheduleManager.Instance a_manager, TouristSorter a_sorter, TimeManager.LocalTimeTicker a_time) {
            ActorSchedule.Component scheduleC = ActorSchedule.Component.Components.Get(self.TouristId);
            TouristTaskCache.__f_m_goalsMatch(self) = default;
            scheduleC.GetValidGoals(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref TouristTaskCache.__f_m_goalsMatch(self));
            float distanceRelevance;
            if (a_manager.IsInInitialCooldownPeriod(self.TouristId, a_time)) {
                distanceRelevance = 0f;
            } else {
                GlobalVariableManager.TryGet<GlobalVars_Stats>(out GlobalVars_Stats stats);
                SMc_StatC statC = SMc_StatC.Components.Get(self.TouristId);
                StatType rest = stats.Rest;
                int raw = statC.GetRawStatValue(rest, false);
                int rawCap = statC.GetCap(rest, true); // inlined natively
                distanceRelevance = (float)raw / (float)rawCap;
            }
            TouristTaskCache.__f_m_choiceSortOrder(self).Clear();
            a_sorter.Sort(self.TouristId, distanceRelevance, ref self.PotentialActions, ref TouristTaskCache.__f_m_choiceSortOrder(self));
            TouristTaskCache.__f_m_choiceIndex(self) = -1;
        }

        // Walks m_choiceSortOrder within the frame budget; true when an action was handed to the schedule.
        [Restores(TTC, "ProcessChoice")]
        public static bool TouristTaskCache_ProcessChoice(TouristTaskCache self, TouristScheduleManager.Instance a_manager, ref SMc_ScheduleC a_scheduleC, out bool a_isComplete) {
            TouristTaskCache.__f_m_frameCount(self)++;
            a_isComplete = false;
            TouristTaskCache.__f_m_stopWatch(self).Reset();
            TouristTaskCache.__f_m_stopWatch(self).Start();
            List<int> order = TouristTaskCache.__f_m_choiceSortOrder(self);
            while (TouristTaskCache.__f_m_choiceIndex(self) < order.Count - 1) {
                double elapsed = TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;
                if (a_manager.Source.MSPerIteration <= elapsed) break;
                TouristTaskCache.__f_m_choiceIndex(self)++;
                int index = order[TouristTaskCache.__f_m_choiceIndex(self)];
                if (index < 0 || index >= self.PotentialActions.Count) {
                    Core.Debugging.Log.Error(string.Format("Index {0} was out of PotentialActions Bounds {1}", index, self.PotentialActions.Count));
                    UnityEngine.Debug.LogException(new Exception("PotentialActions Index Out of Bounds"));
                    continue;
                }
                PotentialAction action = self.PotentialActions[index];
                if (!ActionsHelper.IsActionValid(action)) continue;
                if (ScheduleSystem.TryExecuteSchedule(self.TouristId, action, TouristTaskCache.__f_m_goalsMatch(self), ref a_scheduleC, false, false)) {
                    a_isComplete = true;
                    return true;
                }
            }
            a_isComplete = TouristTaskCache.__f_m_choiceIndex(self) >= order.Count - 1;
            TouristTaskCache.__f_m_totalTime(self) += TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;
            TouristTaskCache.__f_m_indexChosen(self) = TouristTaskCache.__f_m_choiceIndex(self);
            TouristTaskCache.__f_m_timeInChoose(self) += TouristTaskCache.__f_m_stopWatch(self).Elapsed.TotalMilliseconds;
            TouristTaskCache.__f_m_totalChoices(self) = TouristTaskCache.__f_m_choiceSortOrder(self).Count;
            TouristTaskCache.__f_m_stopWatch(self).Stop();
            return false;
        }
    }
}
