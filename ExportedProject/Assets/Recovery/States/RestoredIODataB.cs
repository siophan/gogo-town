using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.GameData;
using Core.InputOutput;
using Core.Managers;
using Core.Pooling;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.Utils;
using Unity.Profiling;
using RecipeInvC = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;
using ItemInvC = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;

namespace GGT.Recovery.States {
    // Second half of Core.InputOutput.InputOutputData (ISIL InputOutputData.txt): the demand / location / total queries used by
    // industry scheduling and the town info screens, plus the change events that keep the per-actor summaries current.
    public static class RestoredIODataB {
        const string T = "Core.InputOutput.InputOutputData";

        [Restores(T, ".cctor")]
        public static void Cctor() {
            InputOutputData.OnDesiresUpdated = new Callback<InputOutputData>();
            InputOutputData.__f_s_MARKER_CalculateDesires() = new ProfilerMarker("InputOutputData.CalculateDesires");
            InputOutputData.__f_s_MARKER_getTotalWorkerQuantity() = new ProfilerMarker("StorageInfoData.GetTotalWorkerQuantity");
            InputOutputData.__f_s_getIndustryOutputCount() = new ProfilerMarker("InputOutputData.GetIndustryOutputCount");
        }

        // ---- current demand ----

        [Restores(T, "GetCurrentDemand")]
        public static float GetCurrentDemand(ItemActorType a_item) {
            if (SingletonManager<GameDataManager>.s_instance && SingletonManager<GameDataManager>.Instance.m_inputOutput != null)
                return InputOutputData.GetCurrentDemand(
                    InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput), a_item);
            return 0f;
        }

        [Restores(T, "GetCurrentDemand")]
        public static int GetCurrentDemand(InputOutputData a_data, ItemActorType a_item) {
            int demand = a_data.Need.GetValueOrDefault(a_item, 0);
            if (a_data.Desires.TryGetValue(a_item, out Dictionary<ItemActorType, int> desires)) {
                foreach (KeyValuePair<ItemActorType, int> kv in desires) {
                    int missing = kv.Value - a_data.Stored.GetValueOrDefault(kv.Key, 0);
                    if (missing <= 0) missing = 0;
                    demand += missing;
                }
            }
            demand -= a_data.Stored.GetValueOrDefault(a_item, 0);
            if (demand <= 0) demand = 0;
            return demand;
        }

        [Restores(T, "GetCurrentDemand")]
        public static int GetCurrentDemand(ItemActorType a_item, HashSet<int> a_storage) {
            if (SingletonManager<GameDataManager>.s_instance && SingletonManager<GameDataManager>.Instance.m_inputOutput != null)
                return InputOutputData.GetCurrentDemand(
                    InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput), a_item, a_storage);
            return 0;
        }

        [Restores(T, "GetCurrentDemand")]
        public static int GetCurrentDemand(InputOutputData a_data, ItemActorType a_item, HashSet<int> a_storage) {
            int stored = 0;
            bool known = InputOutputSO.Instance.__f_m_storageData(a_data.Parent).ItemToStorageCache
                .TryGetValue(a_item, out HashSet<int> itemStorage);
            int need = a_data.Need.GetValueOrDefault(a_item, 0);
            if (!known) return need;
            foreach (int storageId in a_storage) {
                if (!itemStorage.Contains(storageId)) continue;
                stored += StorageModule.Component.GetStoredQuantity(storageId, a_item);
                if (stored > need) return 0;
            }
            return need - stored;
        }

        [Restores(T, "IsEndChainLocation")]
        public static bool IsEndChainLocation(int a_actorId) {
            if (InventoryModuleHelper.TryGetRecipeInventory(a_actorId, out RecipeInvC _)
                || InventoryModuleHelper.TryGetItemInventory(a_actorId, out ItemInvC _))
                return !MakerModule.Components.Has(a_actorId);
            return false;
        }

        // ---- known items / construction and maintenance requirements ----

        [Restores(T, "GetKnownItems")]
        public static void GetKnownItems(InputOutputData self, ref HashSet<ItemActorType> a_value) {
            foreach (IOSummary summary in self.Summaries.Values) {
                ListExtensions.AddAllKeys(a_value, summary.OutputPotential);
                ListExtensions.AddAllKeys(a_value, summary.DesiredInputQuantities);
            }
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in self.ConstructionSummary)
                ListExtensions.AddAllKeys(a_value, kv.Value);
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in self.MaintenanceSummary)
                ListExtensions.AddAllKeys(a_value, kv.Value);
        }

        [Restores(T, "IsRequired")]
        public static bool IsRequired(InputOutputData self, ItemActorType a_item, Dictionary<int, Dictionary<ItemActorType, int>> a_dictionary) {
            foreach (Dictionary<ItemActorType, int> items in a_dictionary.Values)
                if (items.TryGetValue(a_item, out int quantity) && quantity > 0) return true;
            return false;
        }

        [Restores(T, "GetConstructionLocations")]
        public static void GetConstructionLocations(InputOutputData self, ItemActorType a_item, ref List<int> a_locations) {
            self.GetLocations(a_item, self.ConstructionSummary, ref a_locations);
        }

        [Restores(T, "GetMaintenanceLocations")]
        public static void GetMaintenanceLocations(InputOutputData self, ItemActorType a_item, ref List<int> a_locations) {
            self.GetLocations(a_item, self.MaintenanceSummary, ref a_locations);
        }

        [Restores(T, "GetLocations")]
        public static void GetLocations(InputOutputData self, ItemActorType a_item, Dictionary<int, Dictionary<ItemActorType, int>> a_dictionary,
            ref List<int> a_locations) {
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in a_dictionary)
                if (kv.Value.TryGetValue(a_item, out int quantity) && quantity > 0) a_locations.Add(kv.Key);
        }

        [Restores(T, "GetConstructionTotal")]
        public static int GetConstructionTotal(InputOutputData self, ItemActorType a_item) {
            return InputOutputData.GetTotal(a_item, self.ConstructionSummary);
        }

        [Restores(T, "GetMaintenanceTotal")]
        public static int GetMaintenanceTotal(InputOutputData self, ItemActorType a_item) {
            return InputOutputData.GetTotal(a_item, self.MaintenanceSummary);
        }

        [Restores(T, "GetTotal")]
        public static int GetTotal(ItemActorType a_item, Dictionary<int, Dictionary<ItemActorType, int>> a_dictionary) {
            int total = 0;
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in a_dictionary)
                total += InputOutputData.GetTotal(a_item, kv.Value);
            return total;
        }

        [Restores(T, "GetTotal")]
        public static int GetTotal(ItemActorType a_item, Dictionary<ItemActorType, int> a_dictionary) {
            return a_dictionary.TryGetValue(a_item, out int quantity) ? quantity : 0;
        }

        // ---- inputs / outputs over all summaries ----

        [Restores(T, "GetInputQuantity")]
        public static int GetInputQuantity(InputOutputData self, ItemActorType a_item) {
            int total = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                IOSummary summary = kv.Value;
                if (!summary.IsInventory) continue;
                if (summary.TryGetDesiredInput(a_item, out int value, out int _, true)) total += value;
            }
            total += InputOutputData.GetTotal(a_item, self.ConstructionSummary);
            return InputOutputData.GetTotal(a_item, self.MaintenanceSummary) + total;
        }

        [Restores(T, "GetRawDesiredInput")]
        public static int GetRawDesiredInput(InputOutputData self, ItemActorType a_item) {
            int total = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                IOSummary summary = kv.Value;
                if (!summary.IsInventory) continue;
                if (summary.TryGetDesiredInput(a_item, out int _, out int rawValue, true)) total += rawValue;
            }
            total += InputOutputData.GetTotal(a_item, self.ConstructionSummary);
            return InputOutputData.GetTotal(a_item, self.MaintenanceSummary) + total;
        }

        [Restores(T, "GetSummariesWithInput")]
        public static void GetSummariesWithInput(InputOutputData self, ItemActorType a_item, ref List<IOSummary> a_summariesList, out int a_quantity) {
            a_quantity = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                IOSummary summary = kv.Value;
                if (!summary.DesiredInputQuantities.TryGetValue(a_item, out int quantity)) continue;
                if (!summary.IsInventory) quantity *= summary.DesiredInputMultipliers.GetValueOrDefault(a_item, 1);
                a_summariesList.Add(kv.Value);
                a_quantity += quantity;
            }
        }

        [Restores(T, "GetSummariesWithOutput")]
        public static void GetSummariesWithOutput(InputOutputData self, ItemActorType a_item, ref List<IOSummary> a_summariesList, out int a_quantity) {
            a_quantity = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                if (!kv.Value.OutputPotential.TryGetValue(a_item, out int quantity)) continue;
                a_summariesList.Add(kv.Value);
                a_quantity += quantity;
            }
        }

        [Restores(T, "GetInputCount")]
        public static int GetInputCount(InputOutputData self, ItemActorType a_item) {
            int total = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                IOSummary summary = kv.Value;
                if (!summary.DesiredInputQuantities.TryGetValue(a_item, out int quantity)) continue;
                if (!summary.IsInventory) quantity *= summary.DesiredInputMultipliers.GetValueOrDefault(a_item, 1);
                total += quantity;
            }
            return total;
        }

        [Restores(T, "GetRawInputCount")]
        public static int GetRawInputCount(InputOutputData self, ItemActorType a_item, int a_specificActor) {
            if (self.Summaries.TryGetValue(a_specificActor, out IOSummary summary)
                && summary.TryGetDesiredInput(a_item, out int _, out int rawValue, true))
                return rawValue;
            return 0;
        }

        [Restores(T, "GetOutputCount")]
        public static int GetOutputCount(InputOutputData self, ItemActorType a_item) {
            int total = 0;
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries)
                if (kv.Value.OutputPotential.TryGetValue(a_item, out int quantity)) total += quantity;
            return total;
        }

        [Restores(T, "GetIndustryOutputCount")]
        public static int GetIndustryOutputCount(InputOutputData self, ItemActorType a_item) {
            int count = 0;
            using (InputOutputData.__f_s_getIndustryOutputCount().Auto()) {
                foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                    if (!kv.Value.OutputPotential.TryGetValue(a_item, out int quantity) || quantity <= 0) continue;
                    if (IndustryResourceData.IsIndustryManagedActor(kv.Key, a_item)) count++;
                }
            }
            return count;
        }

        [Restores(T, "DoesActorOutput")]
        public static bool DoesActorOutput(InputOutputData self, int a_action, ItemActorType a_item) {
            if (self.Summaries.TryGetValue(a_action, out IOSummary summary)) return summary.OutputPotential.ContainsKey(a_item);
            return false;
        }

        // ---- change events ----

        [Restores(T, "EVENT_OnManagedOutputChanged")]
        public static void EVENT_OnManagedOutputChanged(InputOutputData self, int a_actorId) {
            self.EVENT_OnInventoryChanged(a_actorId);
        }

        [Restores(T, "EVENT_OnInventoryChanged")]
        public static void EVENT_OnInventoryChanged(InputOutputData self, int a_actorId) {
            HashSet<int> processed = InputOutputData.__f_m_processedActors(self);
            if (!processed.Contains(a_actorId) && self.TryAddActor(a_actorId)) {
                InputOutputData.__f_m_processedActors(self).Add(a_actorId);
                InputOutputData.__f_m_desiresDirty(self) = true;
                return;
            }
            if (self.Summaries.TryGetValue(a_actorId, out IOSummary summary)) {
                summary.Rebuild(self);
                if (!summary.IsValid) {
                    if (self.TryRemoveSummary(a_actorId)) {
                        InputOutputData.__f_m_processedActors(self).Remove(a_actorId);
                        self.TryRemoveSummaryChildren(a_actorId);
                    }
                    InputOutputData.__f_m_desiresDirty(self) = true;
                    return;
                }
                self.RemoveSummaryData(a_actorId, summary);
                self.TryAddSummaryData(a_actorId, summary);
            }
            if (InventoryModuleBase<Recipe>.Components.TryGet(a_actorId, out RecipeInvC inventoryC)) {
                foreach (KeyValuePair<Recipe, HashSet<int>> kv in self.RecipeList) kv.Value.Remove(a_actorId);
                // ManagedSlots getter (inlined by native: returns m_slots)
                if (RecipeInvC.__f_m_slots(ref inventoryC) != null) {
                    foreach (KeyValuePair<int, Recipe> kv in RecipeInvC.__f_m_slots(ref inventoryC)) {
                        Recipe recipe = kv.Value;
                        if (!recipe) continue;
                        self.RecipeList.TryAdd(recipe, new HashSet<int>());
                        self.RecipeList[recipe].Add(a_actorId);
                    }
                }
            }
            InputOutputData.__f_m_desiresDirty(self) = true;
        }

        [Restores(T, "EVENT_OnPlanterChanged")]
        public static void EVENT_OnPlanterChanged(InputOutputData self, int a_actorId) {
            self.TryUpdateActor(a_actorId);
        }

        [Restores(T, "EVENT_OnForageChanged")]
        public static void EVENT_OnForageChanged(InputOutputData self, int a_actorId) {
            self.TryUpdateActor(a_actorId);
        }

        [Restores(T, "EVENT_OnConstructionChanged")]
        public static void EVENT_OnConstructionChanged(InputOutputData self, int a_actorId) {
            self.TryUpdateActor(a_actorId);
        }

        [Restores(T, "EVENT_OnStorageChanged")]
        public static void EVENT_OnStorageChanged(InputOutputData self, int a_actorId) {
            InputOutputData.__f_m_desiresDirty(self) = true;
        }
        // ---- debug consistency check (clone, rebuild, compare; no caller in the shipped game) ----

        [Restores(T, "GetClone")]
        public static InputOutputData GetClone(InputOutputData self) {
            InputOutputData clone = new InputOutputData(self.Parent);
            InputOutputData.__f_m_processedActors(clone) = HashSetExtensions.Clone(InputOutputData.__f_m_processedActors(self));
            clone.Summaries = new Dictionary<int, IOSummary>();
            foreach (KeyValuePair<int, IOSummary> kv in self.Summaries) {
                IOSummary summary = GenericObjectPool<IOSummary>.Get();
                summary.CloneFrom(kv.Value);
                clone.Summaries.Add(kv.Key, summary);
            }
            clone.RecipeList = DictionaryExtensions.CloneDictionaryHashset(self.RecipeList);
            clone.InventoryInputToSourceMap = DictionaryExtensions.Clone(self.InventoryInputToSourceMap, null);
            clone.BaseLevelDemand = DictionaryExtensions.Clone(self.BaseLevelDemand, null);
            clone.InputLocations = DictionaryExtensions.CloneDictionaryHashset(self.InputLocations);
            clone.MaintenanceSummary = DictionaryExtensions.CloneNested(self.MaintenanceSummary, null);
            clone.ConstructionSummary = DictionaryExtensions.CloneNested(self.ConstructionSummary, null);
            return clone;
        }

        [Restores(T, "Compare")]
        public static void Compare(InputOutputData self, InputOutputData a_newData) {
            using (ThreadSafeListPool<int>.Get(out List<int> added))
            using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                if (ListExtensions.GetChanges(InputOutputData.__f_m_processedActors(self), InputOutputData.__f_m_processedActors(a_newData),
                        ref added, ref removed))
                    throw new Exception("InputOutput: Processed Actors has Changed: (added " + string.Join(", ", added)
                        + "), (removed " + string.Join(", ", removed) + ")");
                self.CompareChanges("BaseLevelDemand", self.BaseLevelDemand, a_newData.BaseLevelDemand);
                self.CompareChanges("InventoryInputToSourceMap", self.InventoryInputToSourceMap, a_newData.InventoryInputToSourceMap);
                self.CompareHashsetChanges("InputLocations", self.InputLocations, a_newData.InputLocations);
                self.CompareHashsetChanges("RecipeList", self.RecipeList, a_newData.RecipeList);
                self.CompareDictionaryChanges("MaintenanceSummary", self.MaintenanceSummary, a_newData.MaintenanceSummary);
                self.CompareDictionaryChanges("ConstructionSummary", self.ConstructionSummary, a_newData.ConstructionSummary);
            }
        }

        // Note for all three comparers: the "extra key" loop walks a_new and looks the key up in a_new again (native does exactly
        // that, so it can never fire).
        [Restores(T, "CompareDictionaryChanges")]
        public static void CompareDictionaryChanges(InputOutputData self, string a_title,
            Dictionary<int, Dictionary<ItemActorType, int>> a_old, Dictionary<int, Dictionary<ItemActorType, int>> a_new) {
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in a_old) {
                if (!a_new.TryGetValue(kv.Key, out Dictionary<ItemActorType, int> newValue))
                    throw new Exception(string.Format("InputOutput: {0} New is missing key: {1}", a_title, kv.Key));
                self.CompareChanges(string.Format("{0} : {1}", a_title, kv.Key), kv.Value, newValue);
            }
            foreach (KeyValuePair<int, Dictionary<ItemActorType, int>> kv in a_new) {
                if (!a_new.TryGetValue(kv.Key, out Dictionary<ItemActorType, int> _))
                    throw new Exception(string.Format("InputOutput: {0} New has an extra key : {1}", a_title, kv.Key));
            }
        }

        [Restores(T, "CompareChanges")]
        public static void CompareChanges<TKey, TValue>(InputOutputData self, string a_title, Dictionary<TKey, TValue> a_old,
            Dictionary<TKey, TValue> a_new) {
            foreach (KeyValuePair<TKey, TValue> kv in a_old) {
                if (!a_new.TryGetValue(kv.Key, out TValue newValue))
                    throw new Exception(string.Format("InputOutput: {0} New is missing key: {1}", a_title, kv.Key));
                if (!newValue.Equals(kv.Value))
                    throw new Exception(string.Format("InputOutput: {0} New has {1} for {2}, when should be {3}",
                        new object[] { a_title, newValue, kv.Key, kv.Value }));
            }
            foreach (KeyValuePair<TKey, TValue> kv in a_new) {
                if (!a_new.TryGetValue(kv.Key, out TValue _))
                    throw new Exception(string.Format("InputOutput: {0} New has an extra key : {1}", a_title, kv.Key));
            }
        }

        [Restores(T, "CompareHashsetChanges")]
        public static void CompareHashsetChanges<TKey, TValue>(InputOutputData self, string a_title, Dictionary<TKey, HashSet<TValue>> a_old,
            Dictionary<TKey, HashSet<TValue>> a_new) {
            using (ThreadSafeListPool<TValue>.Get(out List<TValue> added))
            using (ThreadSafeListPool<TValue>.Get(out List<TValue> removed)) {
                foreach (KeyValuePair<TKey, HashSet<TValue>> kv in a_old) {
                    if (!a_new.TryGetValue(kv.Key, out HashSet<TValue> newValue))
                        throw new Exception(string.Format("InputOutput: {0} New is missing key: {1}", a_title, kv.Key));
                    if (ListExtensions.GetChanges(newValue, kv.Value, ref added, ref removed))
                        throw new Exception("InputOutput: " + a_title + " Has Changes.  Added: " + string.Join(", ", added)
                            + " Removed: " + string.Join(", ", removed));
                }
                foreach (KeyValuePair<TKey, HashSet<TValue>> kv in a_new) {
                    if (!a_new.TryGetValue(kv.Key, out HashSet<TValue> _))
                        throw new Exception(string.Format("InputOutput: {0} New has an extra key : {1}", a_title, kv.Key));
                }
            }
        }
    }
}
