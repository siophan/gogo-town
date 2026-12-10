using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Attributes;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Conditions;
using Core.Data;
using Core.Debugging;
using Core.Feelings;
using Core.Feelings.ExitChecks;
using Core.GameLogic.Logic.Conditions;
using Core.Nesting;
using Core.Serialization;
using Core.Stats;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Stats data types: stat definitions (StatType, StatType_Desire), per-actor stat modifiers (StatMod / IntStatMod /
    // FloatStatMod and their Runtime values), the stat weight cache, StatCalculator (raw stat arithmetic; raw = value * 1000),
    // StatValueCollection (apply "stat += amount" values), GlobalVars_Stats and the StatConditionSO condition tree.
    // StatProviderDetails lives in RestoredStatTypesProvider.cs.
    public static class RestoredStatTypes {
        const string ASD = "Core.Stats.ActorStatDataSO";
        const string GVS = "Core.Stats.GlobalVars_Stats";
        const string CALC = "Core.Stats.StatCalculator";
        const string SCSO = "Core.Stats.StatConditionSO";
        const string SCG = "Core.Stats.StatConditionSO/StatConditionGroup";
        const string DESIRE = "Core.Stats.StatType_Desire";
        const string SVC = "Core.Stats.StatValueCollection";
        const string TYPE_RT = "Core.Stats.ITypeStatMod`1/Runtime";

        // approx: Table<T>.m_data (+0x10) is private in DWC.Core.Attributes.dll (not publicized) and its Data getter is a stub
        // there, so the array native reads directly is read by reflection.
        static class TableData<T> where T : new() {
            static readonly FieldInfo s_field = typeof(Table<T>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

            public static T[] Get(Table<T> a_table) {
                if (a_table == null) throw new NullReferenceException();
                return (T[])s_field.GetValue(a_table);
            }
        }

        static void SetRuntimeRaw(ref StatMod.Runtime a_runtime, int a_raw) {
            DecimalInt.__f_m_rawValue(ref StatMod.Runtime.__f_m_value(ref a_runtime)) = a_raw;
            StatMod.Runtime.__f_m_modified(ref a_runtime) = true;
        }

        // ================================================================ StatType / collections (constructors)

        [Restores("Core.Stats.StatType", ".ctor")]
        public static void StatType_Ctor(StatType self) {
            self.Cap = 100;
            self.Tick = 1;
            self.MaxApplyPercent = 1f;
            self.DefaultWeight = 1f;
        }

        [Restores("Core.Stats.StatTypeCollection", ".ctor")]
        public static void StatTypeCollection_Ctor(StatTypeCollection self) { }

        [Restores("Core.Stats.StatWeightValueCollection", ".ctor")]
        public static void StatWeightValueCollection_Ctor(StatWeightValueCollection self) { }

        [Restores(SVC, ".ctor")]
        public static void StatValueCollection_Ctor(StatValueCollection self) { }

        [Restores(ASD, ".ctor")]
        public static void ActorStatDataSO_Ctor(ActorStatDataSO self) { }

        [Restores(GVS, ".ctor")]
        public static void GlobalVars_Stats_Ctor(GlobalVars_Stats self) { }

        // ================================================================ StatType.StatApply

        // Adds ceil(cap * PercentOfCapToApply) to the actor's stat.
        [Restores("Core.Stats.StatType/StatApply", "Apply")]
        public static void StatApply_Apply(ref StatType.StatApply self, int a_actorId) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component stats)) return;
            int cap = stats.GetCap(self.Stat, false);
            stats.AddValue(self.Stat, Mathf.CeilToInt(cap * self.PercentOfCapToApply));
            StatModule.Components.Commit(stats, true);
        }

        // ================================================================ StatMod / IntStatMod / FloatStatMod

        [Restores("Core.Stats.StatMod/Runtime", "SetRawValue")]
        public static void StatModRuntime_SetRawValue(ref StatMod.Runtime self, int a_rawValue) => SetRuntimeRaw(ref self, a_rawValue);

        [Restores("Core.Stats.StatMod/Runtime", "SetValue")]
        public static void StatModRuntime_SetValue(ref StatMod.Runtime self, float a_value) =>
            SetRuntimeRaw(ref self, Mathf.FloorToInt(a_value * 1000f));

        [Restores(TYPE_RT, "get_Modified")]
        public static bool TypeRuntime_get_Modified<T>(ref ITypeStatMod<T>.Runtime self) => ITypeStatMod<T>.Runtime.__f_m_modified(ref self);

        [Restores(TYPE_RT, "get_Value")]
        public static T TypeRuntime_get_Value<T>(ref ITypeStatMod<T>.Runtime self) => ITypeStatMod<T>.Runtime.__f_m_value(ref self);

        [Restores(TYPE_RT, "SetValue")]
        public static void TypeRuntime_SetValue<T>(ref ITypeStatMod<T>.Runtime self, T a_value) {
            ITypeStatMod<T>.Runtime.__f_m_value(ref self) = a_value;
            ITypeStatMod<T>.Runtime.__f_m_modified(ref self) = true;
        }

        // Def leaves the runtime value untouched; Mul scales the starting value; Set replaces it.
        [Restores("Core.Stats.StatMod", "Apply")]
        public static void StatMod_Apply(ref StatMod self, int a_startingValue, ref StatMod.Runtime a_runtime) {
            float value;
            switch (self.Mode) {
                case StatMod.EMode.Def: return;
                case StatMod.EMode.Mul: value = a_startingValue * self.Value; break;
                case StatMod.EMode.Set: value = self.Value; break;
                default: throw new ArgumentOutOfRangeException();
            }
            SetRuntimeRaw(ref a_runtime, Mathf.FloorToInt(value * 1000f));
        }

        [Restores("Core.Stats.IntStatMod", "Apply")]
        public static void IntStatMod_Apply(ref IntStatMod self, int a_startingValue, ref ITypeStatMod<int>.Runtime a_runtime) {
            int value;
            switch (self.Mode) {
                case StatMod.EMode.Def: return;
                case StatMod.EMode.Mul: value = a_startingValue * self.Value; break;
                case StatMod.EMode.Set: value = self.Value; break;
                default: throw new ArgumentOutOfRangeException();
            }
            ITypeStatMod<int>.Runtime.__f_m_value(ref a_runtime) = value;
            ITypeStatMod<int>.Runtime.__f_m_modified(ref a_runtime) = true;
        }

        [Restores("Core.Stats.FloatStatMod", "Apply")]
        public static void FloatStatMod_Apply(ref FloatStatMod self, float a_startingValue, ref ITypeStatMod<float>.Runtime a_runtime) {
            float value;
            switch (self.Mode) {
                case StatMod.EMode.Def: return;
                case StatMod.EMode.Mul: value = a_startingValue * self.Value; break;
                case StatMod.EMode.Set: value = self.Value; break;
                default: throw new ArgumentOutOfRangeException();
            }
            ITypeStatMod<float>.Runtime.__f_m_value(ref a_runtime) = value;
            ITypeStatMod<float>.Runtime.__f_m_modified(ref a_runtime) = true;
        }

        // ================================================================ ActorStatDataSO nested data

        [Restores(ASD + "/RuntimeStatData", ".ctor")]
        public static void RuntimeStatData_Ctor(ref ActorStatDataSO.RuntimeStatData self, StatType a_type) {
            self.Stat = a_type;
            self.Starting = default;
            self.Cap = default;
            self.Tick = default;
            self.Provides = default;
            self.Cooldown = default;
            self.MaxApplyPercent = default;
        }

        // Applies one row of stat modifiers. The starting value is a fraction of the (possibly just modified) cap, so it is
        // always written: Def/Mul scale the stat's own start, Set scales the cap.
        [Restores(ASD + "/StatModData", "Apply")]
        public static void StatModData_Apply(ref ActorStatDataSO.StatModData self, ref ActorStatDataSO.RuntimeStatData a_currentData) {
            self.Cap.Apply(self.Stat.Cap, ref a_currentData.Cap);
            self.Tick.Apply(self.Stat.Tick, ref a_currentData.Tick);
            self.Provides.Apply(self.Stat.Provides, ref a_currentData.Provides);
            self.Cooldown.Apply(self.Stat.Cooldown, ref a_currentData.Cooldown);
            self.MaxApplyPercent.Apply(self.Stat.MaxApplyPercent, ref a_currentData.MaxApplyPercent);

            int cap = self.Stat.Cap;
            if (StatMod.Runtime.__f_m_modified(ref a_currentData.Cap))
                cap = Mathf.FloorToInt(DecimalInt.__f_m_rawValue(ref StatMod.Runtime.__f_m_value(ref a_currentData.Cap)) / 1000f);
            int start = Mathf.FloorToInt(cap * self.Stat.Starting);

            float value;
            switch (self.Starting.Mode) {
                case StatMod.EMode.Def:
                case StatMod.EMode.Mul: value = start; break;
                case StatMod.EMode.Set: value = cap; break;
                default: throw new ArgumentOutOfRangeException();
            }
            SetRuntimeRaw(ref a_currentData.Starting, Mathf.FloorToInt(value * self.Starting.Value * 1000f));
        }

        [Restores(ASD + "/RuntimeStatWeightData", "Calculate")]
        public static void RuntimeStatWeightData_Calculate(ref ActorStatDataSO.RuntimeStatWeightData self,
                ActorStatDataSO.StatWeightCollection a_collection, int a_seed) {
            ActorStatDataSO.StatWeightData[] rows = TableData<ActorStatDataSO.StatWeightData>.Get(a_collection.Data); // approx: see TableData
            for (int i = 0; i < rows.Length; i++) self.Calculate(rows[i], a_seed);
        }

        [Restores(ASD + "/RuntimeStatWeightData", "Calculate")]
        public static void RuntimeStatWeightData_Calculate(ref ActorStatDataSO.RuntimeStatWeightData self,
                ActorStatDataSO.StatWeightData a_data, int a_seed) {
            ref Dictionary<StatType, float> weights = ref ActorStatDataSO.RuntimeStatWeightData.__f_m_weights(ref self);
            if (weights == null) weights = new Dictionary<StatType, float>();
            Dictionary<StatType, float> target = weights;
            StatType stat = a_data.StatType;
            target[stat] = StatHelpers.CalculateStatWeight(a_data, a_seed);
        }

        [Restores(ASD + "/RuntimeStatWeightData", "GetWeight")]
        public static float RuntimeStatWeightData_GetWeight(ref ActorStatDataSO.RuntimeStatWeightData self, StatType a_type) {
            Dictionary<StatType, float> weights = ActorStatDataSO.RuntimeStatWeightData.__f_m_weights(ref self);
            if (weights != null && weights.TryGetValue(a_type, out float weight)) return weight;
            return a_type.DefaultWeight;
        }

        [Restores(ASD + "/RuntimeStatWeightData", "Calculate")]
        public static void RuntimeStatWeightData_Calculate(ref ActorStatDataSO.RuntimeStatWeightData self, StatType a_statType,
                float a_min, float a_max, AnimationCurve a_distribution, int a_seed) {
            ref Dictionary<StatType, float> weights = ref ActorStatDataSO.RuntimeStatWeightData.__f_m_weights(ref self);
            if (weights == null) weights = new Dictionary<StatType, float>();
            Dictionary<StatType, float> target = weights;
            target[a_statType] = StatHelpers.CalculateStatWeight(a_statType, a_min, a_max, a_distribution, a_seed);
        }

        // ================================================================ GlobalVars_Stats

        [Restores(GVS, "get_Instance")]
        public static GlobalVars_Stats GlobalVars_Stats_get_Instance() {
            if (GlobalVars_Stats.s_instance == null) GlobalVars_Stats.s_instance = GlobalVariableManager.Get<GlobalVars_Stats>();
            return GlobalVars_Stats.s_instance;
        }

        [Restores(GVS, "GetDesireStats")]
        public static StatType[] GlobalVars_Stats_GetDesireStats(int a_actorId) {
            if (!NPCArchetypeSO.TryGetArchetype(a_actorId, out NPCArchetypeSO archetype)) return GlobalVars_Stats.Instance.DesireStats;
            if (!archetype.CustomDesires.Override) return GlobalVars_Stats.Instance.DesireStats;
            return OverrideValue<StatType[]>.__f_m_value(ref archetype.CustomDesires);
        }

        [Restores(GVS, "GetDesireStats")]
        public static StatType[] GlobalVars_Stats_GetDesireStats(NPCArchetypeSO a_archetype) {
            if (!a_archetype.CustomDesires.Override) return GlobalVars_Stats.Instance.DesireStats;
            return OverrideValue<StatType[]>.__f_m_value(ref a_archetype.CustomDesires);
        }

        // Star value of the first mapping the stat value matches, -1 when none does.
        [Restores(GVS, "GetStarRatingForStat")]
        public static int GlobalVars_Stats_GetStarRatingForStat(int a_statVal) {
            GlobalVars_Stats.StatValueMappings[] mappings = GlobalVars_Stats.Instance.m_statValueMappings;
            for (int i = 0; i < mappings.Length; i++) {
                GlobalVars_Stats.StatValueMappings mapping = mappings[i];
                if (mapping.IsMatch(a_statVal)) return mapping.m_starValue;
            }
            return -1;
        }

        [Restores(GVS + "/StatValueMappings", "IsMatch")]
        public static bool StatValueMappings_IsMatch(ref GlobalVars_Stats.StatValueMappings self, int a_statVal) {
            int amount = DataSourceValue<int>.GetOrElse(self.Amount, int.MaxValue);
            if (amount == int.MaxValue) {
                Log.Error("ERROR: couldn't find StatValueCollection.Ref value", null);
                return false;
            }
            if (self.m_mapType == GlobalVars_Stats.ValueMapRule.WHEN_MORE_THAN_OR_EQUAL) return a_statVal >= amount;
            if (self.m_mapType == GlobalVars_Stats.ValueMapRule.WHEN_LESS_THAN_OR_EQUAL) return a_statVal <= amount;
            return false;
        }

        // ================================================================ StatCalculator

        [Restores(CALC, "AddValueOverTime")]
        public static void StatCalculator_AddValueOverTime(ref StatModule.Component a_component, int a_sourceActorId, CalendarTime a_time,
                StatValueCollection.ApplyValue a_applyValue, float a_deltaTime) {
            if (!a_applyValue.Amount.TryResolve(out DataSourceValue<int>.Data amount, true)) return;
            StatType stat = a_applyValue.Stat;
            int value = amount.Value;
            int current = a_component.GetRawStatValue(stat, false);
            int raw = Mathf.FloorToInt(value * 1000f);
            int change = Mathf.FloorToInt(raw * a_deltaTime);
            a_component.SetRawStatValue(a_sourceActorId, a_time, stat, change + current, out int _, true);
        }

        [Restores(CALC, "AddValueOverTime")]
        public static bool StatCalculator_AddValueOverTime(ref StatModule.Component a_component, int a_sourceActorId, CalendarTime a_time,
                StatType a_stat, int a_value, float a_deltaTime) {
            int current = a_component.GetRawStatValue(a_stat, false);
            int raw = Mathf.FloorToInt(a_value * 1000f);
            int change = Mathf.FloorToInt(raw * a_deltaTime);
            return a_component.SetRawStatValue(a_sourceActorId, a_time, a_stat, change + current, out int _, true);
        }

        // a_value is a raw amount per game minute.
        [Restores(CALC, "AddRawValueOverTime")]
        public static bool StatCalculator_AddRawValueOverTime(ref StatModule.Component a_component, int a_sourceActorId, CalendarTime a_time,
                StatType a_stat, int a_value, out int a_change, bool a_clamp) {
            int current = a_component.GetRawStatValue(a_stat, true);
            current += Mathf.FloorToInt(a_value * a_time.LastDeltaMinutes);
            return a_component.SetRawStatValue(a_sourceActorId, a_time, a_stat, current, out a_change, a_clamp);
        }

        [Restores(CALC, "CalculateOverTime")]
        public static int StatCalculator_CalculateOverTime(ref StatModule.Component a_component, CalendarTime a_time, StatType a_stat, int a_rawTick) {
            int current = a_component.GetRawStatValue(a_stat, true);
            return Mathf.FloorToInt(a_rawTick * a_time.LastDeltaMinutes) + current;
        }

        [Restores(CALC, "CalculateOverTime")]
        public static int StatCalculator_CalculateOverTime(int a_currentRawValue, CalendarTime a_time, int a_rawTick) =>
            Mathf.FloorToInt(a_rawTick * a_time.LastDeltaMinutes) + a_currentRawValue;

        [Restores(CALC, "AddValue")]
        public static int StatCalculator_AddValue(int a_currentDecimal, int a_value) => Mathf.FloorToInt(a_value * 1000f) + a_currentDecimal;

        [Restores(CALC, "AddRawValue")]
        public static int StatCalculator_AddRawValue(int a_currentDecimal, int a_rawValue) => a_currentDecimal + a_rawValue;

        [Restores(CALC, "AddValueOverTime")]
        public static int StatCalculator_AddValueOverTime(int a_currentDecimal, int a_value, float a_deltaTime) {
            int raw = Mathf.FloorToInt(a_value * 1000f);
            return Mathf.FloorToInt(raw * a_deltaTime) + a_currentDecimal;
        }

        [Restores(CALC, "AddRawValueOverTime")]
        public static int StatCalculator_AddRawValueOverTime(int a_currentDecimal, int a_value, float a_deltaTime) =>
            Mathf.FloorToInt(a_value * a_deltaTime) + a_currentDecimal;

        // ================================================================ StatValueCollection

        [Restores(SVC, "Apply")]
        public static void StatValueCollection_Apply(int a_target, List<StatValueCollection.ApplyValue> a_values, bool a_tally) {
            if (!StatModule.Component.Components.TryGet(a_target, out StatModule.Component stats)) return;
            bool changed = false;
            if (a_values == null) return;
            foreach (StatValueCollection.ApplyValue value in a_values)
                changed |= StatValueCollection.Apply(ref stats, value, a_tally);
            if (changed) StatModule.Components.Commit(stats, true);
        }

        // The tally only counts negative amounts (a desire being satisfied lowers its stat).
        [Restores(SVC, "Apply")]
        public static bool StatValueCollection_Apply(ref StatModule.Component a_statComp, StatValueCollection.ApplyValue a_value, bool a_tally) {
            if (!a_value.Amount.TryResolve(out DataSourceValue<int>.Data amount, true)) return false;
            StatType stat = a_value.Stat;
            if (stat == null) return false;
            a_statComp.AddValue(stat, amount.Value);
            if (a_tally & (amount.Value < 0)) a_statComp.IncreaseStatTally(stat);
            return true;
        }

        [Restores(SVC + "/ApplyValue", "Serialize")]
        public static void ApplyValue_Serialize(ref StatValueCollection.ApplyValue self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(SVC + "/ApplyValue", "SerializeChild")]
        public static void ApplyValue_SerializeChild(ref StatValueCollection.ApplyValue self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Stat, null);
            a_serializer.AddChildSerialize(14, ref self.Amount);
        }

        [Restores(SVC + "/ApplyValue", "SetDefaultValues")]
        public static void ApplyValue_SetDefaultValues(ref StatValueCollection.ApplyValue self) { }

        [Restores(SVC + "/Value", "get_Amount")]
        public static DataSource<DataSourceValue<int>.Data>.Ref Value_get_Amount(ref StatValueCollection.Value self) =>
            StatValueCollection.Value.__f_m_amount(ref self);

        [Restores(SVC + "/Value", "Serialize")]
        public static void Value_Serialize(ref StatValueCollection.Value self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(SVC + "/Value", "SerializeChild")]
        public static void Value_SerializeChild(ref StatValueCollection.Value self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref StatValueCollection.Value.__f_m_stat(ref self), null);
            a_serializer.AddChildSerialize(14, ref StatValueCollection.Value.__f_m_amount(ref self));
        }

        [Restores(SVC + "/Value", "SetDefaultValues")]
        public static void Value_SetDefaultValues(ref StatValueCollection.Value self) { }

        // ================================================================ StatType_Desire

        [Restores(DESIRE, ".ctor")]
        public static void StatType_Desire_Ctor(StatType_Desire self) {
            ExitCheckDefault check = new ExitCheckDefault();
            ExitCheckDefault.__f_m_threshold(check) = 0.5f;
            self.ExitChecks = new IExitCheck[] { check };
            self.Cap = 100;
            self.Tick = 1;
            self.MaxApplyPercent = 1f;
            self.DefaultWeight = 1f;
        }

        [Restores(DESIRE, "get_UnmetFeeling")]
        public static DataSource<DataSourceValue<FeelingsDataSource.Feeling>.Data>.Ref StatType_Desire_get_UnmetFeeling(StatType_Desire self) =>
            self.m_unmetFeeling;

        [Restores(DESIRE, "TryGetUnmetFeeling")]
        public static bool StatType_Desire_TryGetUnmetFeeling(StatType_Desire self, StatType a_stat,
                out DataSource<DataSourceValue<FeelingsDataSource.Feeling>.Data>.Ref a_feeling) {
            a_feeling = self.m_unmetFeeling;
            return true;
        }

        // Every exit check has to pass; the checks are asked about this desire, a_stat is unused.
        [Restores(DESIRE, "IsMet")]
        public static bool StatType_Desire_IsMet(StatType_Desire self, StatType a_stat, ref ExitScore a_score) {
            IExitCheck[] checks = self.ExitChecks;
            for (int i = 0; i < checks.Length; i++)
                if (!checks[i].PassesExitCheck(self, ref a_score)) return false;
            return true;
        }

        [Restores(DESIRE, "GetUnmetMoodChange")]
        public static float StatType_Desire_GetUnmetMoodChange(StatType_Desire self, NPCArchetypeSO a_archetype) {
            if (a_archetype.MoodOnUnmet.Override) {
                StatType_Desire.MoodValue[] values = OverrideValue<StatType_Desire.MoodValue[]>.__f_m_value(ref a_archetype.MoodOnUnmet);
                for (int i = 0; i < values.Length; i++) {
                    StatType_Desire.MoodValue value = values[i];
                    if (value.Stat == self) return value.Change;
                }
            }
            return self.m_moodChangeOnUnmet;
        }

        // ---------------------------------------------------------------- StatType_Desire.Desire

        [Restores(DESIRE + "/Desire", "IsDesired")]
        public static bool Desire_IsDesired(ref StatType_Desire.Desire self, int a_targetId, List<StatType> a_stats) {
            switch (StatType_Desire.Desire.__f_m_mode(ref self)) {
                case StatType_Desire.Desire.EMode.None:
                    return false;
                case StatType_Desire.Desire.EMode.Explicit: {
                    StatValueCollection.ApplyValue[] values = TableData<StatValueCollection.ApplyValue>.Get(self.ExplicitValues); // approx: see TableData
                    for (int i = 0; i < values.Length; i++)
                        if (a_stats.Contains(values[i].Stat)) return true;
                    return false;
                }
                case StatType_Desire.Desire.EMode.FromItem:
                    using (ThreadSafeListPool<StatValueCollection.ApplyValue>.Get(out List<StatValueCollection.ApplyValue> values)) {
                        self.GetValues(a_targetId, ref values);
                        foreach (StatValueCollection.ApplyValue value in values)
                            if (a_stats.Contains(value.Stat)) return true;
                    }
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // FromItem: the on-consume values of the first potential output item of the target whose item category resolves.
        [Restores(DESIRE + "/Desire", "GetValues")]
        public static void Desire_GetValues(ref StatType_Desire.Desire self, int a_targetId, ref List<StatValueCollection.ApplyValue> a_values) {
            switch (StatType_Desire.Desire.__f_m_mode(ref self)) {
                case StatType_Desire.Desire.EMode.None:
                    return;
                case StatType_Desire.Desire.EMode.Explicit: {
                    List<StatValueCollection.ApplyValue> target = a_values;
                    target.AddRange(TableData<StatValueCollection.ApplyValue>.Get(self.ExplicitValues)); // approx: see TableData
                    return;
                }
                case StatType_Desire.Desire.EMode.FromItem:
                    using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> outputs)) {
                        if (!InventoryModuleHelper.GetPotentialOutputs(a_targetId, ref outputs, true)) return;
                        foreach (ActorType output in outputs) {
                            if (!(output is ItemActorType item)) continue;
                            if (!item.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)) continue;
                            List<StatValueCollection.ApplyValue> target = a_values;
                            StatValueCollection.ApplyValue[] values = category.GetOnConsumeValues(item.Tier);
                            target.AddRange(values);
                            return;
                        }
                    }
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ StatConditionSO

        [Restores(SCSO, ".ctor")]
        public static void StatConditionSO_Ctor(StatConditionSO self) => self.Condition = new StatConditionSO.StatCondition();

        // LogicConditionElement.Evaluate(-1, a_target) of the root group, inlined natively.
        [Restores(SCSO, "Evaluate")]
        public static bool StatConditionSO_Evaluate(StatConditionSO self, int a_target) {
            StatConditionSO.StatConditionGroup group = self.Condition.Group;
            bool result = group.EvaluateInternal(-1, a_target);
            return group.Invert ? !result : result;
        }

        // The base constructor (INestedCollection: Group = new StatConditionGroup()) has already run.
        [Restores(SCSO + "/StatCondition", ".ctor")]
        public static void StatCondition_Ctor(StatConditionSO.StatCondition self) { }

        [Restores(SCG, ".ctor")]
        public static void StatConditionGroup_Ctor(StatConditionSO.StatConditionGroup self) =>
            StatConditionSO.StatConditionGroup.__f_m_elements(self) = new List<LogicConditionElement_Owner>();

        [Restores(SCG, "IndexOf")]
        public static int StatConditionGroup_IndexOf(StatConditionSO.StatConditionGroup self, INestedElement a_element) {
            if (a_element is LogicConditionElement_Owner element)
                return StatConditionSO.StatConditionGroup.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(),
                typeof(LogicConditionElement_Owner)));
        }

        [Restores(SCG, "CreateNew")]
        public static ConditionElement StatConditionGroup_CreateNew(StatConditionSO.StatConditionGroup self) {
            ConditionGroup group = new ConditionGroup();
            foreach (LogicConditionElement_Owner element in StatConditionSO.StatConditionGroup.__f_m_elements(self))
                ConditionGroup.__f_m_elements(group).Add(element.GetNew());
            return group;
        }

        [Restores(SCG, "EvaluateInternal")]
        public static bool StatConditionGroup_EvaluateInternal(StatConditionSO.StatConditionGroup self, int a_agent, int a_owner) =>
            LogicConditionGroup.EvaluateElements(a_agent, a_owner, StatConditionSO.StatConditionGroup.__f_m_elements(self), false);
    }
}
