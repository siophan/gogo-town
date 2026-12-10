using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Attributes;
using Core.Calendar;
using Core.Common.Data;
using Core.Managers;
using Core.Serialization;
using Core.Stats;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // StatModule.Component: the per-actor stat block (desires, needs ...).
    //  - StatData holds the per-actor overrides of a stat's Starting / Cap / Tick / Provides / Cooldown / MaxApplyPercent
    //    (StatMod.Runtime: a DecimalInt raw value + a "modified" flag); a stat without a modified override falls back
    //    to the StatType asset.
    //  - Values are stored raw (DecimalInt, x1000) in m_statValues; "raw" getters return that, the others floor(raw / 1000).
    //  - StatProviders remembers, per source actor, how much of a stat that actor applied and when (cooldowns / caps).
    public static class RestoredStatModule {
        const string SM = "Core.Actors.Modules.StatModule";
        const string C = "Core.Actors.Modules.StatModule/Component";

        const float DecimalPlaces = 1000f; // DecimalInt.DecimalPlaces, as the float constant native multiplies / divides by

        // ---- inlined field reads (StatMod.Runtime.m_value.m_rawValue / m_modified) ----
        static int Raw(ref StatMod.Runtime a_runtime) => DecimalInt.__f_m_rawValue(ref StatMod.Runtime.__f_m_value(ref a_runtime));
        static bool Modified(ref StatMod.Runtime a_runtime) => StatMod.Runtime.__f_m_modified(ref a_runtime);

        static class TableField<T> where T : new() {
            internal static readonly FieldInfo Data = typeof(Table<T>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        // approx: Table<T>.Data (return m_data) is a stub in DWC.Core.Attributes.dll, which is not publicized; read the field
        internal static T[] TableData<T>(Table<T> a_table) where T : new() {
            if (a_table == null) throw new NullReferenceException();
            return (T[])TableField<T>.Data.GetValue(a_table);
        }

        // ================================================================ StatModule

        // The remaining desire with the highest fill percentage (null when nothing is above 0).
        [Restores(SM, "GetHighestStat")]
        public static StatType GetHighestStat(int a_actorId, List<StatType> a_remainingDesires, bool a_unmetReportersOnly) {
            if (a_remainingDesires.Count == 0) return null;
            if (!StatModule.Components.TryGet(a_actorId, out StatModule.Component stats)) return null;
            float highest = 0f;
            StatType result = null;
            foreach (StatType stat in a_remainingDesires) {
                if (a_unmetReportersOnly && stat is StatType_Desire desire && !desire.InformPlayerOfUnmet) continue;
                float fill = stats.GetFillPercent(stat);
                if (fill > highest) {
                    highest = fill;
                    result = stat;
                }
            }
            return result;
        }

        // ================================================================ StatModule.Component: setup

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref StatModule.Component self) { }

        [Restores(C, "AddKnownStat")]
        public static void AddKnownStat(ref StatModule.Component self, StatType a_stat) {
            if (StatModule.Component.__f_m_knownStats(ref self).Add(a_stat))
                StatModule.Component.__f_m_knownStatsList(ref self).Add(a_stat);
        }

        [Restores(C, "IncreaseStatTally")]
        public static void IncreaseStatTally(ref StatModule.Component self, StatType a_statType) {
            if (self.StatTally == null) self.StatTally = new Dictionary<StatType, int>();
            self.StatTally.TryAdd(a_statType, 0);
            Dictionary<StatType, int> tally = self.StatTally;
            tally[a_statType] = tally[a_statType] + 1;
        }

        [Restores(C, "AddNoTickStat")]
        public static void AddNoTickStat(ref StatModule.Component self, StatType a_stat) {
            if (StatModule.Component.__f_m_noTickStats(ref self) == null)
                StatModule.Component.__f_m_noTickStats(ref self) = new HashSet<StatType>();
            StatModule.Component.__f_m_noTickStats(ref self).Add(a_stat);
        }

        // Creates the containers (m_noTickStats and StatTally stay null until first used), builds the runtime data of
        // every stat the module's mod table mentions and gives each of them its starting value.
        [Restores(C, "InitStats")]
        public static void InitStats(ref StatModule.Component self) {
            StatModule.Component.__f_m_knownStats(ref self) = new HashSet<StatType>();
            StatModule.Component.__f_m_knownStatsList(ref self) = new List<StatType>();
            StatModule.Component.__f_m_statValues(ref self) = new Dictionary<StatType, int>();
            StatModule.Component.__f_m_prevStatValues(ref self) = new Dictionary<StatType, int>();
            StatModule.Component.__f_m_statConsumption(ref self) = new Dictionary<StatType, int>();
            self.StatProviders = new Dictionary<int, StatProviderDetails>();
            self.StatData = new Dictionary<StatType, ActorStatDataSO.RuntimeStatData>();
            if (StatModule.__f_m_statMods(self.Source).Data != null) {
                ActorStatDataSO.StatModData[] mods = TableData(StatModule.__f_m_statMods(self.Source).Data);
                for (int i = 0; i < mods.Length; i++) {
                    ActorStatDataSO.StatModData mod = mods[i];
                    if (!self.StatData.TryGetValue(mod.Stat, out ActorStatDataSO.RuntimeStatData data))
                        data = StatHelpers.CreateStatData(mod.Stat, StatModule.__f_m_statMods(self.Source));
                    self.StatData[mod.Stat] = data;
                }
            }
            foreach (StatType stat in self.StatData.Keys) {
                StatModule.Component.__f_m_statValues(ref self)[stat] = self.GetStart(stat, true); // GetStart, inlined
                self.AddKnownStat(stat);
            }
        }

        [Restores(C, "ApplyMod")]
        public static void ApplyMod(ref StatModule.Component self, ActorStatDataSO.StatModData a_mod) {
            if (!self.StatData.TryGetValue(a_mod.Stat, out ActorStatDataSO.RuntimeStatData data))
                data = StatHelpers.CreateStatData(a_mod.Stat, StatModule.__f_m_statMods(self.Source));
            a_mod.Apply(ref data);
            self.StatData[a_mod.Stat] = data;
            self.AddKnownStat(a_mod.Stat);
            if (Modified(ref data.Starting)) self.ResetStat(data.Stat);
        }

        // The stat module of the tool this actor is holding, if that tool has one; otherwise this component's module.
        [Restores(C, "GetSource")]
        public static StatModule GetSource(ref StatModule.Component self) {
            if (self.ActorId > 0
                && ToolInteractorModule.Component.Components.TryGet(self.ActorId, out ToolInteractorModule.Component tool)
                && tool.ToolActorId > 0
                && StatModule.Component.Components.TryGet(tool.ToolActorId, out StatModule.Component toolStats))
                return toolStats.Source;
            return self.Source;
        }

        // ================================================================ StatModule.Component: values

        [Restores(C, "GetStatValue")]
        public static int GetStatValue(ref StatModule.Component self, StatType a_stat, bool a_create) {
            using (StatModule.Component.__f_s_getStatValue().Auto()) {
                if (StatModule.Component.__f_m_statValues(ref self).TryGetValue(a_stat, out int raw))
                    return Mathf.FloorToInt(raw / DecimalPlaces);
                if (!a_create) return 0;
                int start = self.GetStart(a_stat, true);
                StatModule.Component.__f_m_statValues(ref self)[a_stat] = start;
                self.AddKnownStat(a_stat);
                return start; // the raw starting value, exactly as native returns it on this path
            }
        }

        [Restores(C, "GetRawStatValue")]
        public static int GetRawStatValue(ref StatModule.Component self, StatType a_stat, bool a_create) {
            using (StatModule.Component.__f_s_getRawStatValue().Auto()) {
                if (!a_stat) return 0;
                if (StatModule.Component.__f_m_statValues(ref self).TryGetValue(a_stat, out int raw)) return raw;
                if (!a_create) return 0;
                int start = self.GetStart(a_stat, true);
                StatModule.Component.__f_m_statValues(ref self)[a_stat] = start;
                self.AddKnownStat(a_stat);
                return start;
            }
        }

        [Restores(C, "GetPrevRawStatValue")]
        public static int GetPrevRawStatValue(ref StatModule.Component self, StatType a_stat) {
            if (StatModule.Component.__f_m_prevStatValues(ref self).TryGetValue(a_stat, out int previous)) return previous;
            return self.GetRawStatValue(a_stat, false);
        }

        [Restores(C, "GetStatProgress")]
        public static float GetStatProgress(ref StatModule.Component self, StatType a_stat) {
            float raw = self.GetRawStatValue(a_stat, false);
            return raw / self.GetCap(a_stat, true);
        }

        [Restores(C, "GetFillPercent")]
        public static float GetFillPercent(ref StatModule.Component self, StatType a_stat) {
            float raw = self.GetRawStatValue(a_stat, false);
            return raw / self.GetCap(a_stat, true);
        }

        [Restores(C, "GetStatDiff")]
        public static int GetStatDiff(ref StatModule.Component self, StatType a_statType) {
            int current = self.GetRawStatValue(a_statType, false);
            return current - self.GetPrevRawStatValue(a_statType);
        }

        [Restores(C, "IsIncreasing")]
        public static bool IsIncreasing(ref StatModule.Component self, StatType a_statType) => self.GetStatDiff(a_statType) > 0;

        [Restores(C, "IsDecreasing")]
        public static bool IsDecreasing(ref StatModule.Component self, StatType a_statType) => self.GetStatDiff(a_statType) < 0;

        [Restores(C, "AddValue")]
        public static void AddValue(ref StatModule.Component self, StatType a_statType, float a_value) {
            int current = self.GetRawStatValue(a_statType, false);
            int rawValue = Mathf.FloorToInt(a_value * DecimalPlaces);
            // AddRawValue, inlined: only a gain is clamped
            self.SetRawStatValue(a_statType, self.GetRawStatValue(a_statType, true) + rawValue, current < rawValue + current);
        }

        [Restores(C, "AddRawValue")]
        public static void AddRawValue(ref StatModule.Component self, StatType a_statType, int a_rawValue, bool a_clamp) {
            self.SetRawStatValue(a_statType, self.GetRawStatValue(a_statType, true) + a_rawValue, a_clamp);
        }

        // Sets a stat on behalf of a source actor (-1 = nobody): the change is limited by what that provider may still
        // apply and then booked on the provider. Returns whether the value changed.
        [Restores(C, "SetRawStatValue")]
        public static bool SetRawStatValue(ref StatModule.Component self, int a_sourceId, CalendarTime a_time, StatType a_stat, int a_value,
            out int a_change, bool a_clamp) {
            using (StatModule.Component.__f_p_SetRawStatValue().Auto()) {
                if (a_sourceId == -1) {
                    a_change = self.SetRawStatValue(a_stat, a_value, a_clamp);
                } else {
                    if (!self.StatProviders.ContainsKey(a_sourceId))
                        self.StatProviders[a_sourceId] = new StatProviderDetails(a_sourceId);
                    int current = StatModule.Component.__f_m_statValues(ref self)[a_stat];
                    int clamped = self.Provider_Clamp(a_sourceId, a_stat, a_value - current);
                    a_change = self.SetRawStatValue(a_stat, clamped + current, a_clamp);
                    self.Provider_RegisterApply(a_sourceId, a_stat, a_change, a_time);
                }
                return a_change != 0;
            }
        }

        // Returns the change. Never stores a negative value, even unclamped.
        [Restores(C, "SetRawStatValue")]
        public static int SetRawStatValue(ref StatModule.Component self, StatType a_stat, int a_value, bool a_clamp) {
            int cap = self.GetCap(a_stat, true);
            if (a_clamp) a_value = Mathf.Clamp(a_value, 0, cap);
            int value = a_value < 0 ? 0 : a_value;
            int previous = StatModule.Component.__f_m_statValues(ref self)[a_stat];
            StatModule.Component.__f_m_prevStatValues(ref self)[a_stat] = previous;
            StatModule.Component.__f_m_statValues(ref self)[a_stat] = value;
            self.AddKnownStat(a_stat);
            return value - previous;
        }

        [Restores(C, "ClearStat")]
        public static void ClearStat(ref StatModule.Component self, StatType a_stat) {
            if (StatModule.Component.__f_m_statValues(ref self) == null) return;
            if (StatModule.Component.__f_m_statValues(ref self).TryGetValue(a_stat, out int current)) {
                if (StatModule.Component.__f_m_prevStatValues(ref self) == null)
                    StatModule.Component.__f_m_prevStatValues(ref self) = new Dictionary<StatType, int>();
                StatModule.Component.__f_m_prevStatValues(ref self)[a_stat] = current;
            }
            StatModule.Component.__f_m_statValues(ref self)[a_stat] = 0;
        }

        [Restores(C, "ResetStat")]
        public static void ResetStat(ref StatModule.Component self, StatType a_stat) {
            if (StatModule.Component.__f_m_statValues(ref self).TryGetValue(a_stat, out int current)) {
                if (StatModule.Component.__f_m_prevStatValues(ref self) == null)
                    StatModule.Component.__f_m_prevStatValues(ref self) = new Dictionary<StatType, int>();
                StatModule.Component.__f_m_prevStatValues(ref self)[a_stat] = current;
            }
            Dictionary<StatType, int> values = StatModule.Component.__f_m_statValues(ref self);
            values[a_stat] = self.GetStart(a_stat, true);
            self.AddKnownStat(a_stat);
        }

        // ================================================================ StatModule.Component: consumption

        [Restores(C, "AddRawConsumption")]
        public static void AddRawConsumption(ref StatModule.Component self, StatType a_statType, int a_value) {
            int amount = a_value < 0 ? -a_value : a_value; // Math.Abs, inlined without its overflow check
            StatModule.Component.__f_m_statConsumption(ref self).TryGetValue(a_statType, out int consumed);
            StatModule.Component.__f_m_statConsumption(ref self)[a_statType] = consumed + amount;
        }

        [Restores(C, "GetRawProjectedConsumption")]
        public static int GetRawProjectedConsumption(ref StatModule.Component self, StatType a_statType) {
            if (!StatModule.Component.__f_m_statConsumption(ref self).TryGetValue(a_statType, out int consumed)) return 0;
            if (!StatModule.Component.__f_m_statValues(ref self).TryGetValue(a_statType, out int value)) return 0;
            return value + consumed;
        }

        [Restores(C, "TryGetStatConsumption")]
        public static bool TryGetStatConsumption(ref StatModule.Component self, StatType a_stat, bool a_raw, out int result) {
            if (!StatModule.Component.__f_m_statConsumption(ref self).TryGetValue(a_stat, out int consumed)) {
                result = 0;
                return false;
            }
            result = a_raw ? consumed : Mathf.FloorToInt(consumed / DecimalPlaces);
            return true;
        }

        // ================================================================ StatModule.Component: providers

        [Restores(C, "CanApply")]
        public static bool CanApply(ref StatModule.Component self, int a_targetActor, StatType a_statType) {
            if (self.GetProvides(a_statType, false) == 0) return false;
            if (self.GetMaxApply(a_statType) >= 1f) return true;
            return self.Provider_CanApply(a_targetActor, a_statType);
        }

        // Raises a_rawValue to the total that providers still on cooldown have applied; true when there is such a provider.
        [Restores(C, "SubtractActiveProviders")]
        public static bool SubtractActiveProviders(ref StatModule.Component self, ref int a_rawValue, StatType a_stat, CalendarTime a_time) {
            using (StatModule.Component.__f_p_SubtractActiveProviders().Auto()) {
                if (self.StatProviders.Count == 0) return false;
                bool any = false;
                int total = 0;
                CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data; // Data getter, inlined
                double now = a_time.TotalTimeInSeconds;
                foreach (StatProviderDetails provider in self.StatProviders.Values) {
                    if (!provider.LastTimeApplied.TryGetValue(a_stat, out double lastTime)) continue;
                    int minutes = calendar.TimeInMinutes(now - lastTime);
                    StatModule.Component source = StatModule.Components.Get(provider.SourceActorId);
                    if (minutes > source.GetCooldown(a_stat)) continue;
                    total += provider.AmountApplied[a_stat].RawValue;
                    any = true;
                }
                if (a_rawValue < total) a_rawValue = total;
                return any;
            }
        }

        // Source actor id of the first provider that has applied this stat (-1: none).
        [Restores(C, "GetActiveProviders")]
        public static int GetActiveProviders(ref StatModule.Component self, StatType a_statType) {
            if (self.StatProviders == null) return 0;
            foreach (KeyValuePair<int, StatProviderDetails> provider in self.StatProviders) {
                if (provider.Value.AmountApplied.ContainsKey(a_statType)) return provider.Key;
            }
            return -1;
        }

        [Restores(C, "ClearExpiredProviders")]
        public static void ClearExpiredProviders(ref StatModule.Component self, CalendarTime a_time, ref bool a_changed) {
            StatModule.Component.__f_s_toRemove().Clear();
            foreach (StatProviderDetails entry in self.StatProviders.Values) {
                StatProviderDetails provider = entry;
                a_changed |= provider.ClearExpiredStats(a_time);
                if (provider.AmountApplied.Count == 0) StatModule.Component.__f_s_toRemove().Add(provider.SourceActorId);
            }
            foreach (int sourceId in StatModule.Component.__f_s_toRemove()) {
                self.StatProviders.Remove(sourceId);
                a_changed = true;
            }
        }

        [Restores(C, "Provider_Clamp")]
        public static int Provider_Clamp(ref StatModule.Component self, int a_sourceId, StatType a_stat, int a_rawTotal) {
            if (!self.StatProviders.TryGetValue(a_sourceId, out StatProviderDetails provider)) return a_rawTotal;
            return provider.Clamp(self.ActorId, a_stat, a_rawTotal);
        }

        [Restores(C, "Provider_RegisterApply")]
        public static void Provider_RegisterApply(ref StatModule.Component self, int a_sourceId, StatType a_statType, int a_rawChange,
            CalendarTime a_time) {
            if (a_sourceId == -1) return;
            if (!self.StatProviders.TryGetValue(a_sourceId, out StatProviderDetails provider))
                throw new Exception(string.Format("No stat provider for {0}:{1}", a_sourceId, a_statType));
            provider.RegisterApply(a_statType, a_rawChange, a_time);
        }

        [Restores(C, "Provider_CanApply")]
        public static bool Provider_CanApply(ref StatModule.Component self, int a_sourceId, StatType a_statType) {
            if (!self.StatProviders.TryGetValue(a_sourceId, out StatProviderDetails provider)) return true;
            return provider.CanApply(self.ActorId, a_statType);
        }

        // ================================================================ StatModule.Component: per-stat settings

        [Restores(C, "GetCap", IsStatic = true)]
        public static int GetCap(int a_actorId, StatType a_statType, bool a_raw) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats))
                return a_raw ? Mathf.FloorToInt(a_statType.Cap * DecimalPlaces) : a_statType.Cap;
            return stats.GetCap(a_statType, a_raw);
        }

        [Restores(C, "GetCap", IsStatic = false)]
        public static int GetCap(ref StatModule.Component self, ref ActorStatDataSO.RuntimeStatData a_data, StatType a_statType, bool a_raw) {
            if (!Modified(ref a_data.Cap)) return a_raw ? Mathf.FloorToInt(a_statType.Cap * DecimalPlaces) : a_statType.Cap;
            int raw = Raw(ref a_data.Cap);
            return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
        }

        [Restores(C, "GetCap", IsStatic = false)]
        public static int GetCap(ref StatModule.Component self, StatType a_statType, bool a_raw) {
            if (self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data) && Modified(ref data.Cap)) {
                int raw = Raw(ref data.Cap);
                return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
            }
            return a_raw ? Mathf.FloorToInt(a_statType.Cap * DecimalPlaces) : a_statType.Cap;
        }

        [Restores(C, "GetStart", IsStatic = true)]
        public static int GetStart(int a_actorId, StatType a_statType, bool a_raw) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)) {
                int cap = a_raw ? Mathf.FloorToInt(a_statType.Cap * DecimalPlaces) : a_statType.Cap;
                return Mathf.FloorToInt(cap * a_statType.Starting);
            }
            return stats.GetStart(a_statType, a_raw);
        }

        // The override (a value) or the asset's Starting (a fraction of the cap), clamped to [0, cap].
        [Restores(C, "GetStart", IsStatic = false)]
        public static int GetStart(ref StatModule.Component self, StatType a_statType, bool a_raw) {
            int cap = self.GetCap(a_statType, a_raw);
            float start;
            if (self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data) && Modified(ref data.Starting)) {
                start = Raw(ref data.Starting);
                if (!a_raw) start = Mathf.FloorToInt(start / DecimalPlaces);
            } else {
                start = cap * a_statType.Starting;
            }
            return Mathf.Clamp(Mathf.FloorToInt(start), 0, cap);
        }

        [Restores(C, "GetTick", IsStatic = true)]
        public static int GetTick(int a_actorId, StatType a_statType, bool a_raw) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats))
                return a_raw ? Mathf.FloorToInt(a_statType.Tick * DecimalPlaces) : a_statType.Tick;
            return stats.GetTick(a_statType, a_raw);
        }

        [Restores(C, "GetTick", IsStatic = false)]
        public static int GetTick(ref StatModule.Component self, ref ActorStatDataSO.RuntimeStatData a_data, StatType a_statType, bool a_raw) {
            HashSet<StatType> noTick = StatModule.Component.__f_m_noTickStats(ref self);
            if (noTick != null && noTick.Contains(a_statType)) return 0;
            if (!Modified(ref a_data.Tick)) return a_raw ? Mathf.FloorToInt(a_statType.Tick * DecimalPlaces) : a_statType.Tick;
            int raw = Raw(ref a_data.Tick);
            return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
        }

        [Restores(C, "GetTick", IsStatic = false)]
        public static int GetTick(ref StatModule.Component self, StatType a_statType, bool a_raw) {
            using (StatModule.Component.__f_p_GetTick().Auto()) {
                HashSet<StatType> noTick = StatModule.Component.__f_m_noTickStats(ref self);
                if (noTick != null && noTick.Contains(a_statType)) return 0;
                if (self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data) && Modified(ref data.Tick)) {
                    int raw = Raw(ref data.Tick);
                    return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
                }
                return a_raw ? Mathf.FloorToInt(a_statType.Tick * DecimalPlaces) : a_statType.Tick;
            }
        }

        // A held tool that provides the stat wins over the actor's own value.
        [Restores(C, "GetProvides", IsStatic = true)]
        public static int GetProvides(int a_actorId, StatType a_statType, bool a_raw) {
            if (Actor.HasChild<ToolActorType>(a_actorId, out Actor tool)
                && StatModule.Component.Components.TryGet(tool.Id, out StatModule.Component toolStats)) {
                int provides = toolStats.GetProvides(a_statType, a_raw);
                if (provides > 0) return provides;
            }
            if (StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)
                && stats.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data) && Modified(ref data.Provides)) {
                int raw = Raw(ref data.Provides);
                return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
            }
            return a_raw ? Mathf.FloorToInt(a_statType.Provides * DecimalPlaces) : a_statType.Provides;
        }

        [Restores(C, "GetProvides", IsStatic = false)]
        public static int GetProvides(ref StatModule.Component self, StatType a_statType, bool a_raw) {
            if (Actor.HasChild<ToolActorType>(self.ActorId, out Actor tool)
                && StatModule.Component.Components.TryGet(tool.Id, out StatModule.Component toolStats)) {
                int provides = toolStats.GetProvides(a_statType, a_raw);
                if (provides > 0) return provides;
            }
            if (self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data) && Modified(ref data.Provides)) {
                int raw = Raw(ref data.Provides);
                return a_raw ? raw : Mathf.FloorToInt(raw / DecimalPlaces);
            }
            return a_raw ? Mathf.FloorToInt(a_statType.Provides * DecimalPlaces) : a_statType.Provides;
        }

        [Restores(C, "GetCooldown", IsStatic = true)]
        public static int GetCooldown(int a_actorId, StatType a_statType) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)) return a_statType.Cooldown;
            return stats.GetCooldown(a_statType);
        }

        [Restores(C, "GetCooldown", IsStatic = false)]
        public static int GetCooldown(ref StatModule.Component self, StatType a_statType) {
            if (self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data)
                && ITypeStatMod<int>.Runtime.__f_m_modified(ref data.Cooldown))
                return ITypeStatMod<int>.Runtime.__f_m_value(ref data.Cooldown);
            return a_statType.Cooldown;
        }

        [Restores(C, "GetMaxApply", IsStatic = true)]
        public static float GetMaxApply(int a_actorId, StatType a_statType) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)) return a_statType.MaxApplyPercent;
            return stats.GetMaxApply(a_statType);
        }

        [Restores(C, "GetMaxApply", IsStatic = false)]
        public static float GetMaxApply(ref StatModule.Component self, StatType a_statType) {
            if (self.StatData != null && self.StatData.TryGetValue(a_statType, out ActorStatDataSO.RuntimeStatData data)
                && ITypeStatMod<float>.Runtime.__f_m_modified(ref data.MaxApplyPercent))
                return ITypeStatMod<float>.Runtime.__f_m_value(ref data.MaxApplyPercent);
            return a_statType.MaxApplyPercent;
        }

        // ================================================================ StatModule.Component: misc

        // IActorComponent debug-console hook: this component answers no command.
        [Restores(C, "GetValue")]
        public static T GetValue<T>(ref StatModule.Component self, string a_command, T a_default) => a_default;

        [Restores(C, "GetDebugInfo")]
        public static void GetDebugInfo(ref StatModule.Component self, ref StringBuilder a_builder) {
            foreach (KeyValuePair<StatType, int> stat in StatModule.Component.__f_m_statValues(ref self)) {
                StringBuilder builder = a_builder;
                builder.Append(string.Format("{0} - {1}", stat.Key, stat.Value));
                builder.Append(Environment.NewLine);
            }
        }

        // Save / network layout: values first (the only part sent over the network), then previous values, consumption,
        // two retired tally dictionaries (versions 14..52), the providers, the tally and the no-tick set (version 102).
        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref StatModule.Component self, Serializer a_serializer) {
            a_serializer.AddTallyDictionary(14, ref StatModule.Component.__f_m_statValues(ref self), new Dictionary<StatType, int>());
            if (a_serializer.IsNetworking) return;
            a_serializer.AddTallyDictionary(14, ref StatModule.Component.__f_m_prevStatValues(ref self),
                a_serializer.IsReading ? new Dictionary<StatType, int>() : null);
            a_serializer.AddTallyDictionary(14, ref StatModule.Component.__f_m_statConsumption(ref self),
                a_serializer.IsReading ? new Dictionary<StatType, int>() : null);
            a_serializer.RemoveTallyDictionary<StatType>(14, 52);
            a_serializer.RemoveTallyDictionary<StatType>(14, 52);
            a_serializer.AddDictionary(14, ref self.StatProviders,
                a_serializer.IsReading ? new Dictionary<int, StatProviderDetails>() : null,
                (ref int a_key, ref StatProviderDetails a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(14, ref a_key, 0);
                    a_dictSerializer.AddChildSerialize(14, ref a_value);
                });
            a_serializer.AddTallyDictionary(14, ref self.StatTally, a_serializer.IsReading ? new Dictionary<StatType, int>() : null);
            a_serializer.AddHashSetSO(102, ref StatModule.Component.__f_m_noTickStats(ref self),
                a_serializer.IsReading ? new HashSet<StatType>() : null);
        }
    }

    // Core.Stats.StatHelpers: building a stat's runtime data from a mod table, and rolling per-actor stat weights.
    public static class RestoredStatModuleHelpers {
        const string SH = "Core.Stats.StatHelpers";

        [Restores(SH, ".cctor")]
        public static void Cctor() => StatHelpers.__f_s_weightTable() = new RNG.WeightedOptionTable<int>();

        // Fresh runtime data for a stat with every entry of the mod table that targets this stat applied.
        [Restores(SH, "CreateStatData")]
        public static ActorStatDataSO.RuntimeStatData CreateStatData(StatType a_type, ActorStatDataSO.StatModCollection a_baseStats) {
            ActorStatDataSO.RuntimeStatData data = new ActorStatDataSO.RuntimeStatData(a_type);
            ActorStatDataSO.StatModData[] mods = RestoredStatModule.TableData(a_baseStats.Data);
            for (int i = 0; i < mods.Length; i++) {
                ActorStatDataSO.StatModData mod = mods[i];
                if (mod.Stat == a_type) mod.Apply(ref data);
            }
            return data;
        }

        [Restores(SH, "GetProvides")]
        public static int GetProvides(int a_actorId, StatType a_statType, bool a_raw) {
            if (StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)) return stats.GetProvides(a_statType, a_raw);
            return 0;
        }

        // Rolls a weight in [min, max] in steps of 0.1: step i gets the chance floor(distribution(i / steps) * steps),
        // and the roll is seeded by the seed (the actor id) plus the stat's hash, so it is stable per actor and stat.
        [Restores(SH, "CalculateStatWeight")]
        public static float CalculateStatWeight(StatType a_type, float a_min, float a_max, AnimationCurve a_distribution, int a_seed) {
            if (a_min >= a_max) return a_min;
            StatHelpers.__f_s_weightTable().Clear();
            int steps = Mathf.CeilToInt((a_max - a_min) * 10f);
            for (int i = 0; i <= steps; i++) {
                float chance = a_distribution.Evaluate((float)i / steps) * steps;
                StatHelpers.__f_s_weightTable().AddOption(i, Mathf.FloorToInt(chance));
            }
            System.Random random = new System.Random(a_seed + a_type.GetHashCode());
            if (!StatHelpers.__f_s_weightTable().TryRoll(random, out int step)) return 0f;
            return step / 10f + a_min;
        }

        [Restores(SH, "CalculateStatWeight")]
        public static float CalculateStatWeight(ActorStatDataSO.StatWeightData a_data, int a_seed) {
            float max = DataSourceValue<float>.GetOrElse(a_data.WeightMax, 1f);
            float min = DataSourceValue<float>.GetOrElse(a_data.WeightMin, 1f);
            return StatHelpers.CalculateStatWeight(a_data.StatType, min, max, a_data.Distribution, a_seed);
        }

        // False (and the stat's DefaultWeight) when the collection has no entry for the stat.
        [Restores(SH, "GetStatWeight")]
        public static bool GetStatWeight(ActorStatDataSO.StatWeightCollection a_collection, StatType a_statType, int a_seed, out float a_value) {
            if (a_collection.Data != null) {
                ActorStatDataSO.StatWeightData[] weights = RestoredStatModule.TableData(a_collection.Data);
                if (weights != null) {
                    for (int i = 0; i < weights.Length; i++) {
                        if (weights[i].StatType == a_statType) {
                            a_value = StatHelpers.CalculateStatWeight(weights[i], a_seed);
                            return true;
                        }
                    }
                }
            }
            a_value = a_statType.DefaultWeight;
            return false;
        }
    }
}
