using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.Conditions;
using Core.Common.UIDValidation;
using Core.Grids;
using Core.Level;
using Core.Maintenance;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.SpawnZoning;
using Core.SpawnZoning.Rules;
using Core.Tools.Extensions;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.SpawnZoning.SpawnZoneData, SpawnZoneTimingRule, the three spawn zone components and Core.SpawnZoning.Rules.*,
    // translated from isil-annotated (DoSpawn from the objdis output: the ISIL loses the float/LevelPosition work).
    public static class R8SpawnZoneData {
        const string D = "Core.SpawnZoning.SpawnZoneData";
        const string TR = "Core.SpawnZoning.SpawnZoneTimingRule";
        const string OC = "Core.SpawnZoning.SpawnZoneOutputComponent";
        const string AC = "Core.SpawnZoning.SpawnZoneActorType/Component";
        const string AT = "Core.SpawnZoning.SpawnZoneActorType";
        const string DC = "Core.SpawnZoning.DynamicSpawnZoneComponent";
        const string RC = "Core.SpawnZoning.Rules.SpawnZoneRuleCollection";
        const string RCD = "Core.SpawnZoning.Rules.SpawnZoneRuleCollection/Data";
        const string RCG = "Core.SpawnZoning.Rules.SpawnZoneRuleCollection/RuleGroup";
        const string RCR = "Core.SpawnZoning.Rules.SpawnZoneRuleCollection/RuntimeData";
        const string RS = "Core.SpawnZoning.Rules.SpawnZoneRulesSO";
        const string RSR = "Core.SpawnZoning.Rules.SpawnZoneRulesSO/Rule";

        // ---------------------------------------------------------------- SpawnZoneData

        [Restores(D, ".ctor")]
        public static void Data_Ctor(SpawnZoneData self) { }

        [Restores(D, ".cctor")]
        public static void Data_Cctor() {
            SpawnZoneData.__f_s_createActor() = new ProfilerMarker("SpawnActor");
            SpawnZoneData.__f_s_checkRuleCells() = new ProfilerMarker("CheckRuleCells");
        }

        [Restores(D, "get_IsValid")]
        public static bool Data_IsValid(SpawnZoneData self) {
            if (self.Disabled || self.Timing == null || self.SpawnTable == null) return false;
            return self.SpawnTable.NumOptions != 0; // inlined get_NumOptions
        }

        [Restores(D, "DoSpawn")]
        public static void DoSpawn(SpawnZoneData self, ref SpawnZoneCache a_cache, ref DynamicSpawnZoneComponent a_spawnZoneC, int a_currentMinute, ref CalendarTime a_time) {
            UID id = SpawnZoneData.__f_m_uid(self);
            if (!a_cache.RuleCells.TryGetValue(id, out HashSet<int> ruleCells)) return;
            if (!a_cache.PotentialCells.TryGetValue(id, out HashSet<int> potentialCells)) return;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_cache.Level.LevelIndex];
            if (grid == null) return;
            using (ThreadSafeListPool<GridCell>.Get(out List<GridCell> cells))
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> actorPool))
            using (ThreadSafeDictionaryPool<ActorType, int>.Get(out Dictionary<ActorType, int> tally)) {
                self.SpawnTable.GetOptions(ref actorPool);
                int maxTotal;
                if (self.TotalFillPercent == 0f) maxTotal = 1;
                else maxTotal = Mathf.CeilToInt(potentialCells.Count * self.TotalFillPercent);
                if (self.TotalQuantityPerRuleCells.Override) {
                    int cap = OverrideValue<int>.__f_m_value(ref self.TotalQuantityPerRuleCells);
                    if (maxTotal >= cap) maxTotal = cap;
                }
                int spawned = 0;
                using (SpawnZoneData.__f_s_checkRuleCells().Auto()) {
                    foreach (int index in potentialCells) {
                        if (!grid.TryGetCellAtIndex(index, out GridCell cell)) continue;
                        if (self.HasSpawned(a_spawnZoneC.ActorId, a_currentMinute, cell, actorPool, ref tally)) {
                            spawned++;
                            continue;
                        }
                        if (!ruleCells.Contains(index)) continue;
                        if (!SpawnZoneData.CanSpawnInCell(ref cell)) continue;
                        cells.Add(cell);
                    }
                }
                if (cells.Count == 0) return;
                if (maxTotal - spawned <= 0) return;
                int count = 1;
                if (self.FillPercentPerSpawn != 0f) count = Mathf.CeilToInt(maxTotal * self.FillPercentPerSpawn);
                if (count >= cells.Count) count = cells.Count;
                if (self.MaxQuantityPerSpawn.Override) {
                    int cap = OverrideValue<int>.__f_m_value(ref self.MaxQuantityPerSpawn);
                    if (count < cap) cap = count;
                    count = cap;
                }
                if (count <= 0) return;
                var rando = new System.Random();
                for (int i = 0; i < count; i++) {
                    int cellIndex = rando.Next(0, cells.Count);
                    GridCell cell = cells[cellIndex];
                    if (!self.TryRoll(rando, actorPool, tally, out ActorType type)) continue;
                    if (!(type is PropActorType) && !cell.IsEmptyCell(true)) continue;
                    var proxy = new PotentialActorProxy(type, 0, new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid)), -1);
                    if (!ActorUtils.CanPlaceActorInCell(ref proxy, cell, false, false, -1, null)) continue;
                    // inlined DictionaryExtensions.AddTally(type, 1)
                    tally.TryAdd(type, 0);
                    tally[type] = tally[type] + 1;
                    cells.RemoveAt(cellIndex);
                    LevelPosition spawnPos = new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid));
                    using (SpawnZoneData.__f_s_createActor().Auto()) {
                        // Inlined ActorManager.CreateActorWithPosition(type, spawnPos) with its default arguments.
                        Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(type, spawnPos);
                        var output = new SpawnZoneOutputComponent {
                            SpawnZoneId = a_spawnZoneC.ActorId,
                            SpawnTimeInMinutes = a_currentMinute,
                            DataRef = SpawnZoneData.__f_m_uid(self),
                        };
                        SpawnZoneOutputComponent.Components.Add(Actor.__f_m_id(actor), output, false, false);
                    }
                }
            }
        }

        [Restores(D, "TryRoll")]
        public static bool TryRoll(SpawnZoneData self, System.Random a_rando, HashSet<ActorType> a_values, Dictionary<ActorType, int> a_actorTally, out ActorType a_result) {
            int total = a_actorTally.TallyTotal(true);
            if (!self.TreatSpawnTableAsDistribution || total == 0) return self.SpawnTable.TryRoll(a_rando, out a_result);
            using (ThreadSafeDictionaryPool<ActorType, float>.Get(out Dictionary<ActorType, float> ratios)) {
                float min = float.MaxValue;
                foreach (ActorType type in a_values) {
                    float weight = self.SpawnTable.GetNormalizedWeight(type);
                    int tally = CollectionExtensions.GetValueOrDefault(a_actorTally, type);
                    float ratio = (float)tally / (float)total / weight;
                    ratios.Add(type, ratio);
                    min = Math.Min(min, ratio);
                }
                using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> candidates)) {
                    foreach (KeyValuePair<ActorType, float> kv in ratios) {
                        if (min < kv.Value) continue;
                        candidates.Add(kv.Key);
                    }
                    if (candidates.Count == 0) {
                        a_result = null;
                        return false;
                    }
                    a_result = candidates[a_rando.Next(0, candidates.Count)];
                    return true;
                }
            }
        }

        [Restores(D, "CanSpawnInCell")]
        public static bool CanSpawnInCell(ref GridCell a_cell) {
            foreach (int actorId in a_cell.Actors) {
                if (MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintC)
                    && maintC.MaintenanceInfo.State == MaintenanceState.DAMAGED) return false;
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                ActorType type = Actor.__f_m_actorType(actor);
                if (type is ZonedPropActorType) continue;
                if (!(type is PropActorType) && !(type is ConstructionActorType) && !(type is VehicleActorType)) return false;
                if (Actor.__f_m_actorType(actor).Is(EActorTag.CanBuildOn)) continue;
                // inlined ActorUtils check: vegetation / blat-on-construction actors that nothing is using
                if (!Actor.__f_m_actorType(actor).IsAny(EActorTag.Vegetation, EActorTag.BlatOnConstruction)) return false;
                if (!ActionsModule.Component.Components.TryGet(Actor.__f_m_id(actor), out ActionsModule.Component actionsC)) continue;
                if (actionsC.CurrentActiveActors == null || actionsC.CurrentActiveActors.Count <= 0) continue;
                return false;
            }
            return true;
        }

        [Restores(D, "HasSpawned", IsStatic = true)]
        public static bool HasSpawnedStatic(GridCell a_grid, List<ActorType> a_actorPool) {
            foreach (int actorId in a_grid.Actors) {
                if (a_actorPool.Contains(SingletonManager<ActorManager>.Instance.GetActorType(actorId))) return true;
            }
            return false;
        }

        [Restores(D, "HasSpawned", IsStatic = false)]
        public static bool HasSpawned(SpawnZoneData self, int a_spawnZoneId, int a_currentMinute, GridCell a_grid, HashSet<ActorType> a_actorPool, ref Dictionary<ActorType, int> a_tally) {
            bool result = false;
            foreach (int actorId in a_grid.Actors) {
                ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                if (!a_actorPool.Contains(type)) continue;
                result = true;
                a_tally.AddTally(type, 1);
                if (SpawnZoneOutputComponent.Components.Has(actorId)) continue;
                if (!SpawnZoneData.__f_m_addMissingComponents(self)) continue;
                var output = new SpawnZoneOutputComponent {
                    SpawnZoneId = a_spawnZoneId,
                    SpawnTimeInMinutes = a_currentMinute,
                    DataRef = SpawnZoneData.__f_m_uid(self),
                };
                SpawnZoneOutputComponent.Components.Add(actorId, output, false, false);
            }
            return result;
        }

        // ---------------------------------------------------------------- SpawnZoneTimingRule

        [Restores(TR, "IsTimeForSpawn", IsStatic = false)]
        public static bool IsTimeForSpawnMinutes(SpawnZoneTimingRule self, int a_nextSpawnMinute, int a_currentMinute, ref CalendarTime a_time) {
            if (a_nextSpawnMinute > a_currentMinute) return false;
            return self.IsTimeForSpawn(ref a_time);
        }

        [Restores(TR, "IsTimeForSpawn", IsStatic = false)]
        public static bool IsTimeForSpawn(SpawnZoneTimingRule self, ref CalendarTime a_time) {
            TimeWindow[] windows = SpawnZoneTimingRule.__f_m_spawnTimes(self);
            if (windows != null) {
                bool inWindow = false;
                foreach (TimeWindow window in windows) {
                    // inlined TimeWindow.IsInTimeWindow(CalendarData, CalendarTime)
                    if (window.IsInTimeWindow(SingletonManager<CalendarManager>.Instance.m_data, a_time)) {
                        inWindow = true;
                        break;
                    }
                }
                if (!inWindow && windows.Length != 0) return false;
            }
            ConditionSO condition = SpawnZoneTimingRule.__f_m_condition(self);
            if (condition == null) return true;
            // inlined ConditionSO.Evaluate(CalendarTime, CalendarData)
            return condition.Evaluate(a_time, SingletonManager<CalendarManager>.Instance.m_data);
        }

        // ---------------------------------------------------------------- SpawnZoneOutputComponent

        [Restores(OC, "Add")]
        public static void Out_Add(ref SpawnZoneOutputComponent self, int a_actorId, bool a_replaceIfExists) =>
            SpawnZoneOutputComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(OC, "Commit")]
        public static void Out_Commit(ref SpawnZoneOutputComponent self, bool a_triggerChangeEvent) =>
            SpawnZoneOutputComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(OC, "TryGetInChildren")]
        public static bool Out_TryGetInChildren(ref SpawnZoneOutputComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = SpawnZoneOutputComponent.Components.TryGetInChildren(a_parentId, out SpawnZoneOutputComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(OC, "Dispose")]
        public static void Out_Dispose(ref SpawnZoneOutputComponent self) => self.Commit(true);

        [Restores(OC, "Serialize")]
        public static void Out_Serialize(ref SpawnZoneOutputComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(OC, "SerializeChild")]
        public static void Out_SerializeChild(ref SpawnZoneOutputComponent self, Serializer a_serializer) {
            a_serializer.AddInt(37, ref self.SpawnZoneId);
            a_serializer.AddInt(37, ref self.SpawnTimeInMinutes);
            self.DataRef.AddSerialize(a_serializer, 37);
        }

        [Restores(OC, "SetDefaultValues")]
        public static void Out_SetDefaultValues(ref SpawnZoneOutputComponent self) { }

        [Restores(OC, "ResolveRuleData")]
        public static bool Out_ResolveRuleData(ref SpawnZoneOutputComponent self, out SpawnZoneData a_data) {
            a_data = null;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out RuntimeSpawnZoneData runtime)) return false;
            // inlined RuntimeSpawnZoneData.get_Rules + Data.TryGetSpawnZoneData
            return SpawnZoneRuleCollection.Data.__f_m_dataLookup(RuntimeSpawnZoneData.__f_m_rules(runtime)).TryGetValue(self.DataRef, out a_data);
        }

        // ---------------------------------------------------------------- SpawnZoneActorType (+Component)

        [Restores(AT, ".ctor")]
        public static void ActorType_Ctor(SpawnZoneActorType self) { }

        [Restores(AC, "Add")]
        public static void AT_Add(ref SpawnZoneActorType.Component self, int a_actorId, bool a_replaceIfExists) =>
            SpawnZoneActorType.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(AC, "Commit")]
        public static void AT_Commit(ref SpawnZoneActorType.Component self, bool a_triggerChangeEvent) =>
            SpawnZoneActorType.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores(AC, "TryGetInChildren")]
        public static bool AT_TryGetInChildren(ref SpawnZoneActorType.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = SpawnZoneActorType.Component.Components.TryGetInChildren(a_parentId, out SpawnZoneActorType.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(AC, "Dispose")]
        public static void AT_Dispose(ref SpawnZoneActorType.Component self) => self.Commit(true);

        [Restores(AC, "Serialize")]
        public static void AT_Serialize(ref SpawnZoneActorType.Component self, Serializer a_serializer) { }

        [Restores(AC, "SerializeChild")]
        public static void AT_SerializeChild(ref SpawnZoneActorType.Component self, Serializer a_serializer) { }

        [Restores(AC, "SetDefaultValues")]
        public static void AT_SetDefaultValues(ref SpawnZoneActorType.Component self) { }

        // ---------------------------------------------------------------- DynamicSpawnZoneComponent

        [Restores(DC, "Serialize")]
        public static void Dyn_Serialize(ref DynamicSpawnZoneComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(DC, "SerializeChild")]
        public static void Dyn_SerializeChild(ref DynamicSpawnZoneComponent self, Serializer a_serializer) =>
            a_serializer.AddTallyDictionary(30, ref self.NextSpawnMinute, new Dictionary<UID, int>());

        [Restores(DC, "SetDefaultValues")]
        public static void Dyn_SetDefaultValues(ref DynamicSpawnZoneComponent self) { }

        // ---------------------------------------------------------------- Rules.SpawnZoneRuleCollection (+Data, RuleGroup, RuntimeData)

        [Restores(RC, ".ctor")]
        public static void RC_Ctor(SpawnZoneRuleCollection self) { }

        [Restores(RC, "GetRuntimeData")]
        public static SpawnZoneRuleCollection.Data RC_GetRuntimeData(SpawnZoneRuleCollection self) {
            var data = new SpawnZoneRuleCollection.Data();
            data.Build(self);
            return data;
        }

        [Restores(RCG, ".ctor")]
        public static void RCG_Ctor(SpawnZoneRuleCollection.RuleGroup self) { }

        [Restores(RCD, ".ctor")]
        public static void RCD_Ctor(SpawnZoneRuleCollection.Data self) { }

        [Restores(RCD, "get_PropTypes")]
        public static Dictionary<PropActorType, SpawnZoneRuleCollection.RuntimeData>.KeyCollection RCD_PropTypes(SpawnZoneRuleCollection.Data self) =>
            SpawnZoneRuleCollection.Data.__f_m_data(self).Keys;

        [Restores(RCD, "Build")]
        public static void RCD_Build(SpawnZoneRuleCollection.Data self, SpawnZoneRuleCollection a_collection) {
            var data = new Dictionary<PropActorType, SpawnZoneRuleCollection.RuntimeData>();
            SpawnZoneRuleCollection.Data.__f_m_data(self) = data;
            var lookup = new Dictionary<UID, SpawnZoneData>();
            SpawnZoneRuleCollection.Data.__f_m_dataLookup(self) = lookup;
            foreach (SpawnZoneRuleCollection.RuleGroup group in a_collection.Groups) {
                foreach (SpawnZoneRulesSO rules in group.Rules) {
                    foreach (SpawnZoneRulesSO.Rule rule in rules.Rules) {
                        foreach (PropActorType source in rule.Sources) {
                            if (!SpawnZoneRuleCollection.Data.__f_m_data(self).TryGetValue(source, out SpawnZoneRuleCollection.RuntimeData runtime)) {
                                runtime = new SpawnZoneRuleCollection.RuntimeData(source);
                                SpawnZoneRuleCollection.Data.__f_m_data(self)[source] = runtime;
                            }
                            UID level = group.Level != null ? group.Level.GUID : UID.Invalid;
                            runtime.TryAdd(level, rule.Data);
                        }
                        foreach (SpawnZoneData zoneData in rule.Data)
                            SpawnZoneRuleCollection.Data.__f_m_dataLookup(self)[SpawnZoneData.__f_m_uid(zoneData)] = zoneData;
                    }
                }
            }
        }

        [Restores(RCD, "TryGetSpawnZoneData")]
        public static bool RCD_TryGetSpawnZoneData(SpawnZoneRuleCollection.Data self, UID a_id, out SpawnZoneData a_data) =>
            SpawnZoneRuleCollection.Data.__f_m_dataLookup(self).TryGetValue(a_id, out a_data);

        [Restores(RCD, "TryGetRulesForActor")]
        public static bool RCD_TryGetRulesForActor(SpawnZoneRuleCollection.Data self, int a_actorId, ref List<SpawnZoneData> a_data) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!(Actor.__f_m_actorType(actor) is PropActorType propType)) return false;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            if (!SpawnZoneRuleCollection.Data.__f_m_data(self).TryGetValue(propType, out SpawnZoneRuleCollection.RuntimeData runtime)) return false;
            UID level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)).GetGUIDSlow();
            return runtime.GetDataForLevel(level, ref a_data); // inlined natively (same body)
        }

        [Restores(RCR, ".ctor")]
        public static void RCR_Ctor(SpawnZoneRuleCollection.RuntimeData self, PropActorType a_propType) => self.Source = a_propType;

        [Restores(RCR, "GetDataForLevel")]
        public static bool RCR_GetDataForLevel(SpawnZoneRuleCollection.RuntimeData self, UID a_level, ref List<SpawnZoneData> a_data) {
            bool result = false;
            if (self.GlobalData != null && self.GlobalData.Count > 0) {
                a_data.AddUnique(self.GlobalData);
                result = true;
            }
            if (self.LevelData != null && self.LevelData.TryGetValue(a_level, out HashSet<SpawnZoneData> levelData)) {
                a_data.AddUnique(levelData);
                if (levelData.Count > 0) result = true;
            }
            return result;
        }

        [Restores(RCR, "TryAdd")]
        public static void RCR_TryAdd(SpawnZoneRuleCollection.RuntimeData self, UID a_groupLevel, SpawnZoneData[] a_ruleData) {
            HashSet<SpawnZoneData> target;
            if (a_groupLevel.IsValid()) { // inlined
                if (self.LevelData == null) self.LevelData = new Dictionary<UID, HashSet<SpawnZoneData>>();
                if (!self.LevelData.TryGetValue(a_groupLevel, out target)) {
                    target = new HashSet<SpawnZoneData>();
                    self.LevelData[a_groupLevel] = target;
                }
            } else {
                if (self.GlobalData == null) self.GlobalData = new HashSet<SpawnZoneData>();
                target = self.GlobalData;
            }
            // inlined ListExtensions.AddAll(HashSet, T[])
            if (a_ruleData == null) return;
            foreach (SpawnZoneData data in a_ruleData) target.Add(data);
        }

        // ---------------------------------------------------------------- Rules.SpawnZoneRulesSO (+Rule)

        [Restores(RS, ".ctor")]
        public static void RS_Ctor(SpawnZoneRulesSO self) { }

        [Restores(RS, "OnBeforeSerializeInternal")]
        public static void RS_OnBeforeSerializeInternal(SpawnZoneRulesSO self, bool a_isNewOrDupe) { }

        [Restores(RS, "get_UIDValidatorCount")]
        public static int RS_UIDValidatorCount(SpawnZoneRulesSO self) => self.Rules.Length + 1;

        [Restores(RS, "UIDSourceCount")]
        public static int RS_UIDSourceCount(SpawnZoneRulesSO self, int a_validatorIndex) {
            if (a_validatorIndex == 0) return self.Rules.Length;
            return self.Rules[a_validatorIndex - 1].Data.Length;
        }

        [Restores(RS, "GetUIDSourceAt")]
        public static IUIDSource RS_GetUIDSourceAt(SpawnZoneRulesSO self, int a_validatorIndex, int a_index) {
            if (a_validatorIndex == 0) return self.Rules[a_index];
            return self.Rules[a_validatorIndex - 1].Data[a_index];
        }

        [Restores(RS, "SetUIDSourceAt")]
        public static void RS_SetUIDSourceAt(SpawnZoneRulesSO self, int a_validatorIndex, int a_index, UID a_uid) {
            if (a_validatorIndex == 0) {
                self.Rules[a_index].Id = a_uid;
                return;
            }
            SpawnZoneData.__f_m_uid(self.Rules[a_validatorIndex - 1].Data[a_index]) = a_uid;
        }

        [Restores(RSR, ".ctor")]
        public static void RSR_Ctor(SpawnZoneRulesSO.Rule self) { }

        [Restores(RSR, "UIDSourceCount")]
        public static int RSR_UIDSourceCount(SpawnZoneRulesSO.Rule self, int a_validatorIndex) => self.Data.Length;

        [Restores(RSR, "GetUIDSourceAt")]
        public static IUIDSource RSR_GetUIDSourceAt(SpawnZoneRulesSO.Rule self, int a_validatorIndex, int a_index) => self.Data[a_index];

        [Restores(RSR, "SetUIDSourceAt")]
        public static void RSR_SetUIDSourceAt(SpawnZoneRulesSO.Rule self, int a_validatorIndex, int a_index, UID a_uid) =>
            SpawnZoneData.__f_m_uid(self.Data[a_index]) = a_uid;

        [Restores(RSR, "RegenerateName")]
        public static void RSR_RegenerateName(SpawnZoneRulesSO.Rule self) {
            self.Name = "";
            for (int i = 0; i < self.Sources.Length; i++) {
                PropActorType source = self.Sources[i];
                if (!source) continue;
                if (self.Name.Length > 0) self.Name = self.Name + ", ";
                self.Name = self.Name + source.name;
            }
            self.Name = self.Name + string.Format(" ({0} Rules)", self.Data.Length);
        }
    }
}
