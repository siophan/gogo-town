using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Wander;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Conditions;
using Core.GameData;
using Core.Managers;
using Core.Managers.Common;
using Core.Progression;
using Core.Spawning;
using Core.Story;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Native: SpawnPool`1.txt (0x181eb53d0..), SpawnPool`1_NestedType_Info.txt (0x1817e3720..), SpawnLimit.txt.
    // SpawnPool<T> layout: m_values +0x30, DisableSpawnPool +0x38, m_checkFlag +0x39, m_flag +0x40, SpawnEvents +0x58,
    // UseLeaderboardCap +0x60, LimitPerSpawn +0x68, TotalLimit +0x80, DefaultValue +0x88, CanSpawnDuplicates +0x90,
    // Schedule +0x98, IdleNearSpawner +0xa0, IdleWanderDistance +0xa4.
    // Info layout: m_debugName +0, m_id +8, Spawnable +0x10, Chance +0x18, LimitPerSpawn +0x20, TotalLimit +0x38,
    // CanSpawnDuplicates +0x3c, AdditionalSpawnEvents +0x40, IgnoreSpawnEvents +0x50, OverrideSpawnEvents +0x60,
    // SpawnConditionSO +0x70.
    public static class RestoredSpawnBase
    {
        const string Pool = "Core.Spawning.SpawnPool`1";
        const string Info = "Core.Spawning.SpawnPool`1/Info";

        // ---------------------------------------------------------------- SpawnPool<T>.Info

        [Restores(Info, "get_ID")]
        public static UID Info_get_ID<T>(ref SpawnPool<T>.Info self) where T : ISpawnable =>
            SpawnPool<T>.Info.__f_m_id(ref self);

        [Restores(Info, "set_ID")]
        public static void Info_set_ID<T>(ref SpawnPool<T>.Info self, UID value) where T : ISpawnable =>
            SpawnPool<T>.Info.__f_m_id(ref self) = value;

        [Restores(Info, "get_DebugName")]
        public static string Info_get_DebugName<T>(ref SpawnPool<T>.Info self) where T : ISpawnable =>
            SpawnPool<T>.Info.__f_m_debugName(ref self);

        // Returns true when this info decides by itself whether the spawn event applies (a_overrideValue = the decision).
        [Restores(Info, "OverrideSpawnEventConditions")]
        public static bool Info_OverrideSpawnEventConditions<T>(ref SpawnPool<T>.Info self, AgendaEvent_Spawn a_spawnEvent, out bool a_overrideValue)
            where T : ISpawnable
        {
            if (self.OverrideSpawnEvents.Override)
            {
                a_overrideValue = OverrideValue<AgendaEvent_Spawn[]>.__f_m_value(ref self.OverrideSpawnEvents).Contains(a_spawnEvent);
                return true;
            }
            if (self.IgnoreSpawnEvents.Override
                && OverrideValue<AgendaEvent_Spawn[]>.__f_m_value(ref self.IgnoreSpawnEvents).Contains(a_spawnEvent))
            {
                a_overrideValue = false;
                return true;
            }
            if (self.AdditionalSpawnEvents.Override
                && !OverrideValue<AgendaEvent_Spawn[]>.__f_m_value(ref self.AdditionalSpawnEvents).Contains(a_spawnEvent))
            {
                a_overrideValue = false;
                return true;
            }
            a_overrideValue = false;
            return false;
        }

        [Restores(Info, "HasValidSpawnables")]
        public static bool Info_HasValidSpawnables<T>(ref SpawnPool<T>.Info self, SpawnPool<T> a_parent, bool a_canSpawnDuplicates)
            where T : ISpawnable
        {
            for (int i = 0; i < self.Spawnable.Length; i++)
            {
                T spawnable = self.Spawnable[i];
                if (self.CanSpawnDuplicates.Override)
                    a_canSpawnDuplicates = OverrideValue<bool>.__f_m_value(ref self.CanSpawnDuplicates);
                if (a_canSpawnDuplicates) return true;
                if (!a_parent.HasSpawned(a_parent.GUID, SpawnPool<T>.Info.__f_m_id(ref self), spawnable.SpawnableSourceSO.GUID, null))
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- SpawnPool<T>

        [Restores(Pool, ".ctor")]
        public static void Pool_Ctor<T>(SpawnPool<T> self) where T : ISpawnable => self.IdleWanderDistance = -1;

        [Restores(Pool, "IsValid")]
        public static bool Pool_IsValid<T>(SpawnPool<T> self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time) where T : ISpawnable
        {
            if (self.DisableSpawnPool) return false;
            if (self.m_checkFlag && !StoryManager.Instance.IsFlagActive(self.m_flag)) return false;
            if (SpawnedActorComponent.GetActiveCountFromPool(self.GUID, null) >= self.TotalLimit) return false;
            bool poolHasEvent = self.SpawnEvents.Contains(a_spawnEvent);
            foreach (SpawnPool<T>.Info current in self.m_values)
            {
                SpawnPool<T>.Info info = current;
                // inlined Info.OverrideSpawnEventConditions
                if (Info_OverrideSpawnEventConditions(ref info, a_spawnEvent, out bool overrideValue))
                {
                    if (!overrideValue) continue;
                }
                else if (!poolHasEvent) continue;
                if (info.HasValidSpawnables(self, self.CanSpawnDuplicates)) return true;
            }
            return self.m_values.Count == 0 ? poolHasEvent : false;
        }

        [Restores(Pool, "HasSpawned")]
        public static bool Pool_HasSpawned<T>(SpawnPool<T> self, UID a_parentID, UID a_id, UID a_guid, List<ChosenSpawnable> a_list)
            where T : ISpawnable => SpawnedActorComponent.HasSpawned(a_parentID, a_id, a_guid, a_list);

        // How many candidates this spawn wave gets: leaderboard cap or the pool's own limit, scaled, capped by what
        // the pool may still have alive in total.
        [Restores(Pool, "GetCandidates")]
        public static void Pool_GetCandidates<T>(SpawnPool<T> self, ref List<ChosenSpawnable> a_chosen, float a_spawnRateScale, AgendaEvent_Spawn a_event, CalendarTime a_time)
            where T : ISpawnable
        {
            int count;
            ILeaderboardInstance leaderboard;
            if (self.UseLeaderboardCap && (leaderboard = GameDataManager.Instance.m_leaderboard) != null)
                count = leaderboard.GetTouristsPerSpawn();
            else
                count = self.LimitPerSpawn.GetRandom(Rando.transitory, 20);
            count = Mathf.CeilToInt(count * a_spawnRateScale);
            int active = SpawnedActorComponent.GetActiveCountFromPool(self.GUID, null);
            if (self.TotalLimit > 0)
            {
                if (active >= self.TotalLimit) return;
                count = Mathf.Clamp(count, 0, self.TotalLimit - active);
            }
            for (int i = 0; i < count; i++)
                self.GetCandidate(ref a_chosen, a_event, a_time);
        }

        // Walks the infos in random order and adds the first one that rolls its chance, passes its condition, has a
        // spawnable left and is under its per-spawn / total limits; falls back to DefaultValue.
        [Restores(Pool, "GetCandidate")]
        public static void Pool_GetCandidate<T>(SpawnPool<T> self, ref List<ChosenSpawnable> a_chosen, AgendaEvent_Spawn a_event, CalendarTime a_time)
            where T : ISpawnable
        {
            using (ThreadSafeListPool<int>.Get(out List<int> order))
            {
                Rando rng = Rando.transitory;
                int infoCount = self.m_values.Count;
                // inlined shuffled index list
                for (int i = 0; i < infoCount; i++) order.Add(i);
                for (int i = infoCount - 1; i >= 0; i--)
                {
                    int j = rng.Next(0, i + 1);
                    int a = order[j];
                    int b = order[i];
                    order[i] = a;
                    order[j] = b;
                }
                for (int n = 0; n < order.Count; n++)
                {
                    SpawnPool<T>.Info info = self.m_values[order[n]];
                    if (!info.Chance.GetTransitoryChance()) continue;
                    if (info.SpawnConditionSO.Override)
                    {
                        CalendarData data = CalendarManager.Instance.Data;
                        // inlined ConditionSO.Evaluate(CalendarTime, CalendarData)
                        if (!OverrideValue<ConditionSO>.__f_m_value(ref info.SpawnConditionSO).Condition.Group.Evaluate(a_time, data))
                            continue;
                    }
                    if (!self.GetRandomSpawnable(info, a_chosen, out T value, out bool canSpawnDuplicates)) continue;
                    UID infoId = SpawnPool<T>.Info.__f_m_id(ref info);
                    ChosenSpawnable chosen = new ChosenSpawnable(self.GUID, infoId, value);
                    int tally = SpawnPool<T>.Tally(a_chosen, chosen);
                    int amount = 1;
                    if (info.LimitPerSpawn.SpawnCountLimits != SpawnLimit.ELimitType.NONE)
                    {
                        switch (info.LimitPerSpawn.SpawnCountLimits)
                        {
                            case SpawnLimit.ELimitType.MIN:
                                amount = info.LimitPerSpawn.Min - tally;
                                break;
                            case SpawnLimit.ELimitType.MAX:
                                amount = tally < info.LimitPerSpawn.Max ? 1 : 0;
                                break;
                            case SpawnLimit.ELimitType.MIN_MAX:
                                amount = tally >= info.LimitPerSpawn.Max ? 0 : info.LimitPerSpawn.Min - tally;
                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                        if (amount <= 0) continue;
                    }
                    int activeFromInfo = SpawnedActorComponent.GetActiveCountFromInfo(self.GUID, infoId, a_chosen);
                    if (info.TotalLimit > 0)
                    {
                        if (activeFromInfo >= info.TotalLimit) continue;
                        if (amount > info.TotalLimit) amount = info.TotalLimit;
                    }
                    if (!canSpawnDuplicates) amount = Mathf.Clamp(amount, 0, 1);
                    a_chosen.AddMultiple(chosen, amount);
                    return;
                }
                if ((object)self.DefaultValue != null)
                    a_chosen.Add(new ChosenSpawnable(self.GUID, UID.Invalid, self.DefaultValue));
            }
        }

        // First spawnable of the info (from a random start) that may still be spawned.
        [Restores(Pool, "GetRandomSpawnable")]
        public static bool Pool_GetRandomSpawnable<T>(SpawnPool<T> self, SpawnPool<T>.Info a_info, List<ChosenSpawnable> a_chosen, out T a_value, out bool a_canSpawnDuplicates)
            where T : ISpawnable
        {
            int start = Rando.transitory.Next(a_info.Spawnable.Length);
            for (int i = 0; i < a_info.Spawnable.Length; i++)
            {
                T spawnable = a_info.Spawnable[(i + start) % a_info.Spawnable.Length];
                bool canSpawnDuplicates = self.CanSpawnDuplicates;
                if (a_info.CanSpawnDuplicates.Override)
                    canSpawnDuplicates = OverrideValue<bool>.__f_m_value(ref a_info.CanSpawnDuplicates);
                if (!canSpawnDuplicates
                    && self.HasSpawned(self.GUID, SpawnPool<T>.Info.__f_m_id(ref a_info), spawnable.SpawnableSourceSO.GUID, a_chosen))
                    continue;
                a_canSpawnDuplicates = canSpawnDuplicates;
                a_value = spawnable;
                return true;
            }
            a_canSpawnDuplicates = false;
            a_value = default;
            return false;
        }

        [Restores(Pool, "InitSpawnedActor")]
        public static void Pool_InitSpawnedActor<T>(SpawnPool<T> self, int a_spawnHubActorId, ChosenSpawnable a_spawnable, Actor a_actor)
            where T : ISpawnable
        {
            if (self.Schedule != null)
            {
                if (!ActorSchedule.Component.Components.Has(a_actor.Id))
                    self.Schedule.AddScheduleComponent(a_actor);
                ActorSchedule.Component.InjectSchedule(a_actor.Id, self.Schedule, true);
            }
            if (self.IdleNearSpawner && a_spawnHubActorId > 0)
                WanderModule.Component.AddWanderTarget(a_actor.Id, a_spawnHubActorId, self.IdleWanderDistance);
        }

        [Restores(Pool, "Tally")]
        public static int Pool_Tally<T>(List<ChosenSpawnable> a_chosenList, ChosenSpawnable a_chosenSpawnableValue) where T : ISpawnable
        {
            int count = 0;
            foreach (ChosenSpawnable chosen in a_chosenList)
                if (a_chosenSpawnableValue.Matches(chosen))
                    count++;
            return count;
        }

        // ---------------------------------------------------------------- SpawnLimit (leaf: every pool count goes through it)

        [Restores("Core.Spawning.SpawnLimit", "GetRandom")]
        public static int SpawnLimit_GetRandom(ref SpawnLimit self, Rando a_transitory, int a_safetyMax)
        {
            switch (self.SpawnCountLimits)
            {
                case SpawnLimit.ELimitType.NONE:
                    return a_safetyMax;
                case SpawnLimit.ELimitType.MIN:
                    return a_transitory.Next(self.Min, a_safetyMax + 1);
                case SpawnLimit.ELimitType.MAX:
                    return a_transitory.Next(self.Max, a_safetyMax + 1);
                case SpawnLimit.ELimitType.MIN_MAX:
                    return a_transitory.Next(self.Min, self.Max + 1);
                case SpawnLimit.ELimitType.MIN_MAX_EQUATION:
                {
                    float max = self.Max + 1;
                    float min = self.Min;
                    float t = Mathf.Clamp01(SpawnLimit.__f_m_equation(ref self).Evaluate());
                    return Mathf.FloorToInt((max - min) * t + min);
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
