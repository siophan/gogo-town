using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Managers;
using Core.Serialization;
using Core.Stats;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // StatProviderDetails: what one stat provider (SourceActorId) has given to a target so far. Per stat it keeps the raw
    // amount applied and the time of the last application; an entry expires once the provider's cooldown (game minutes)
    // has passed, and the amount is limited to cap * MaxApplyPercent of the provider.
    public static class RestoredStatTypesProvider {
        const string SPD = "Core.Stats.StatProviderDetails";

        // <>c.<SerializeChild>b__5_0 / b__5_1 (cached delegates natively).
        static readonly Serializer.ActionRefT<StatType, double> s_serializeLastTime =
            (ref StatType a_key, ref double a_value, Serializer a_dictSerializer) => {
                a_dictSerializer.AddSO(14, ref a_key, null);
                a_dictSerializer.AddDouble(14, ref a_value, 0.0);
            };

        static readonly Serializer.ActionRefT<StatType, DecimalInt> s_serializeAmount =
            (ref StatType a_key, ref DecimalInt a_value, Serializer a_dictSerializer) => {
                a_dictSerializer.AddSO(14, ref a_key, null);
                a_dictSerializer.AddChildSerialize(14, ref a_value);
            };

        [Restores(SPD, ".cctor")]
        public static void Cctor() => StatProviderDetails.__f_s_providerStatTypes() = new List<StatType>();

        [Restores(SPD, ".ctor")]
        public static void Ctor(ref StatProviderDetails self, int a_sourceActorId) {
            self.SourceActorId = a_sourceActorId;
            self.AmountApplied = new Dictionary<StatType, DecimalInt>();
            self.LastTimeApplied = new Dictionary<StatType, double>();
        }

        [Restores(SPD, "Serialize")]
        public static void Serialize(ref StatProviderDetails self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(SPD, "SerializeChild")]
        public static void SerializeChild(ref StatProviderDetails self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.SourceActorId, 0);
            Dictionary<StatType, double> defaultTimes = Serializer.__f_m_isReading(a_serializer) ? new Dictionary<StatType, double>() : null;
            a_serializer.AddDictionary(14, ref self.LastTimeApplied, defaultTimes, s_serializeLastTime);
            Dictionary<StatType, DecimalInt> defaultAmounts = Serializer.__f_m_isReading(a_serializer) ? new Dictionary<StatType, DecimalInt>() : null;
            a_serializer.AddDictionary(14, ref self.AmountApplied, defaultAmounts, s_serializeAmount);
        }

        [Restores(SPD, "SetDefaultValues")]
        public static void SetDefaultValues(ref StatProviderDetails self) { }

        // Limits a raw change so that the total applied stays within cap(target) * MaxApplyPercent(provider).
        [Restores(SPD, "Clamp")]
        public static int Clamp(ref StatProviderDetails self, int a_targetActorId, StatType a_stat, int a_rawChange) {
            if (!StatModule.Component.Components.TryGet(self.SourceActorId, out StatModule.Component source)) return a_rawChange;
            float maxApply = source.GetMaxApply(a_stat); // inlined natively
            if (maxApply <= 0f) return a_rawChange;
            self.AmountApplied.TryGetValue(a_stat, out DecimalInt applied);
            StatModule.Component target = StatModule.Components.Get(a_targetActorId);
            int rawCap = target.GetCap(a_stat, true); // inlined natively
            int max = Mathf.FloorToInt(rawCap * maxApply) - DecimalInt.__f_m_rawValue(ref applied);
            int min = -max;
            if (a_rawChange < min) return min;
            if (a_rawChange > max) return max;
            return a_rawChange;
        }

        [Restores(SPD, "RegisterApply")]
        public static void RegisterApply(ref StatProviderDetails self, StatType a_stat, int a_rawChange, CalendarTime a_time) {
            self.AmountApplied.TryGetValue(a_stat, out DecimalInt applied);
            DecimalInt total = default;
            DecimalInt.__f_m_rawValue(ref total) = DecimalInt.__f_m_rawValue(ref applied) + a_rawChange;
            self.AmountApplied[a_stat] = total;
            self.LastTimeApplied[a_stat] = a_time.TotalTimeInSeconds;
        }

        [Restores(SPD, "CanApply")]
        public static bool CanApply(ref StatProviderDetails self, int a_targetActorId, StatType a_stat) {
            StatModule.Component source = StatModule.Component.Components.Get(self.SourceActorId);
            float maxApply = source.GetMaxApply(a_stat); // inlined natively
            if (maxApply <= 0f) return false;
            if (!self.AmountApplied.TryGetValue(a_stat, out DecimalInt applied)) return true;
            StatModule.Component target = StatModule.Components.Get(a_targetActorId);
            int rawCap = target.GetCap(a_stat, true); // inlined natively
            return DecimalInt.__f_m_rawValue(ref applied) < Mathf.FloorToInt(rawCap * maxApply);
        }

        [Restores(SPD, "IsExpired")]
        public static bool IsExpired(ref StatProviderDetails self, StatType a_stat, CalendarTime a_time) {
            if (!self.LastTimeApplied.TryGetValue(a_stat, out double lastTime)) return true;
            int minutes = SingletonManager<CalendarManager>.Instance.m_data.TimeInMinutes(a_time.TotalTimeInSeconds - lastTime);
            if (!StatModule.Components.TryGet(self.SourceActorId, out StatModule.Component source)) return true;
            return minutes >= source.GetCooldown(a_stat); // inlined natively
        }

        [Restores(SPD, "GetExpiredStats")]
        public static void GetExpiredStats(ref StatProviderDetails self, ref List<StatType> a_providerStatTypes, CalendarTime a_time) {
            foreach (StatType stat in self.LastTimeApplied.Keys)
                if (self.IsExpired(stat, a_time)) a_providerStatTypes.Add(stat);
        }

        // Drops every expired stat entry; true when at least one was dropped.
        [Restores(SPD, "ClearExpiredStats")]
        public static bool ClearExpiredStats(ref StatProviderDetails self, CalendarTime a_time) {
            StatProviderDetails.__f_s_providerStatTypes().Clear();
            self.GetExpiredStats(ref StatProviderDetails.__f_s_providerStatTypes(), a_time);
            foreach (StatType stat in StatProviderDetails.__f_s_providerStatTypes()) {
                self.LastTimeApplied.Remove(stat);
                self.AmountApplied.Remove(stat);
            }
            return StatProviderDetails.__f_s_providerStatTypes().Count > 0;
        }
    }
}
