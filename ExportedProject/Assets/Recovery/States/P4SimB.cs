using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Stats;
using Core.Types;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.StatSystem (Recovery/isil-annotated/StatSystem.txt + objdis 0x180c5b0a0..0x180c5c2e7).
    // Raw stat values are thousandths: StatType.Tick / Cap are ints scaled by 1000 unless the actor's runtime
    // stat data carries a modified value (StatMod.Runtime).
    public static class P4SimB {
        const string ST = "Core.Sim.Systems.StatSystem";

        static CalendarTime LocalNow(StatSystem self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);

        static int Raw(ref StatMod.Runtime a_runtime) => DecimalInt.__f_m_rawValue(ref StatMod.Runtime.__f_m_value(ref a_runtime));

        [Restores(ST, ".cctor")]
        public static void StatSystem_Cctor() {
            StatSystem.__f_p_getStats() = new ProfilerMarker("StatSystem.TickStatReductions");
            StatSystem.__f_p_getStats1() = new ProfilerMarker("StatSystem.TickStatReductions1");
            StatSystem.__f_p_getStats2() = new ProfilerMarker("StatSystem.TickStatReductions2");
            StatSystem.__f_p_ProcessStat() = new ProfilerMarker("StatSystem.ProcessStat");
            StatSystem.__f_p_ShouldTick() = new ProfilerMarker("StatSystem.ShouldTick");
        }

        [Restores(ST, "TickInternal")]
        public static void StatSystem_TickInternal(StatSystem self) {
            self.Data.ActorCache.Clear();
            self.Data.ActorCache.Clear(); // native clears the cache twice
            StatModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                StatModule.Component statC = StatModule.Component.Components.Get(actorId);
                if (statC.Source.EmitOnlyModule) continue;
                bool changed = false;
                self.ClearCompletedProviders(ref statC, ref changed);
                if (!statC.Source.IgnoreReduction) self.TickStatReductions(ref statC, ref changed);
                if (changed) StatModule.Component.Components.Commit(statC, true);
            }
        }

        [Restores(ST, "TickStatReductions")]
        public static void StatSystem_TickStatReductions(StatSystem self, ref StatModule.Component a_statComponent, ref bool a_changed) {
            using (StatSystem.__f_p_getStats().Auto())
            using (StatSystem.__f_p_getStats2().Auto()) {
                List<StatType> known = StatModule.Component.__f_m_knownStatsList(ref a_statComponent);
                for (int i = 0; i < known.Count; i++) self.ProcessStat(ref a_statComponent, ref a_changed, known[i]);
            }
        }

        [Restores(ST, "ProcessStat")]
        public static void StatSystem_ProcessStat(StatSystem self, ref StatModule.Component a_statComponent, ref bool a_changed, StatType a_statType) {
            using (StatSystem.__f_p_ProcessStat().Auto()) {
                bool hasData = a_statComponent.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data);
                int tick;
                if (hasData) {
                    // Inlined Component.GetTick(ref data, a_statType, raw: true).
                    HashSet<StatType> noTick = StatModule.Component.__f_m_noTickStats(ref a_statComponent);
                    if (noTick != null && noTick.Contains(a_statType)) tick = 0;
                    else if (!StatMod.Runtime.__f_m_modified(ref data.Tick)) tick = Mathf.FloorToInt((float)a_statType.Tick * 1000f);
                    else tick = Raw(ref data.Tick);
                } else {
                    tick = Mathf.FloorToInt((float)a_statType.Tick * 1000f);
                }
                if (tick == 0) return;
                int current = a_statComponent.GetRawStatValue(a_statType, false);
                bool shouldTick;
                if (hasData) {
                    // Inlined ShouldTick(ref data, tick, current, ref a_statComponent, a_statType).
                    if (tick < 0 && current <= 0) {
                        shouldTick = false;
                    } else {
                        int cap = !StatMod.Runtime.__f_m_modified(ref data.Cap) ? Mathf.FloorToInt((float)a_statType.Cap * 1000f) : Raw(ref data.Cap);
                        shouldTick = !(tick > 0 && current >= cap);
                    }
                } else {
                    shouldTick = StatSystem.ShouldTick(tick, current, a_statType);
                }
                if (!shouldTick) return;
                int newValue = current + Mathf.FloorToInt((float)tick * LocalNow(self).LastDeltaMinutes);
                if (a_statComponent.SubtractActiveProviders(ref newValue, a_statType, LocalNow(self)) && newValue == current) return;
                bool changedBefore = a_changed;
                a_changed = a_statComponent.SetRawStatValue(-1, LocalNow(self), a_statType, newValue, out int change, false) | changedBefore;
                a_statComponent.AddRawConsumption(a_statType, change);
            }
        }

        [Restores(ST, "ClearCompletedProviders")]
        public static void StatSystem_ClearCompletedProviders(StatSystem self, ref StatModule.Component a_statComponent, ref bool a_changed) =>
            a_statComponent.ClearExpiredProviders(LocalNow(self), ref a_changed);

        [Restores(ST, "ShouldTick")]
        public static bool StatSystem_ShouldTick(ref ActorStatDataSO.RuntimeStatData a_data, int a_tick, int a_currentValue, ref StatModule.Component a_statComponent, StatType a_statType) {
            if (a_tick == 0) return false;
            if (a_tick < 0 && a_currentValue <= 0) return false;
            // Inlined Component.GetCap(ref a_data, a_statType, raw: true).
            int cap = !StatMod.Runtime.__f_m_modified(ref a_data.Cap) ? Mathf.FloorToInt((float)a_statType.Cap * 1000f) : Raw(ref a_data.Cap);
            if (a_tick > 0 && a_currentValue >= cap) return false;
            return true;
        }

        [Restores(ST, "ShouldTick")]
        public static bool StatSystem_ShouldTick(int a_tick, int a_currentValue, StatType a_statType) {
            using (StatSystem.__f_p_ShouldTick().Auto()) {
                if (a_tick == 0) return false;
                if (a_tick < 0 && a_currentValue <= 0) return false;
                int cap = Mathf.FloorToInt((float)a_statType.Cap * 1000f);
                if (a_tick > 0 && a_currentValue >= cap) return false;
                return true;
            }
        }
    }
}
