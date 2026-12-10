using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Makers;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.InputOutput;
using Core.Lookups;
using Core.Managers;
using Core.Pooling;
using Core.Recipes;
using Core.Tools.Extensions;
using RecipeInvC = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;
using ItemInvC = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Core.InputOutput.InputOutputData, first half (ISIL InputOutputData.txt): construction / teardown, the per-actor
    // summary bookkeeping (IOSummary per maker / inventory, maintenance and construction ingredient tallies) and the
    // desire calculation (Need / RawNeed / Desires / ContributingDesires / Stored) behind industry scheduling.
    // The query half (GetCurrentDemand, GetKnownItems, GetTotal, EVENT_* handlers, debug dumps) lives in RestoredIODataB.
    public static class RestoredIODataA {
        const string T = "Core.InputOutput.InputOutputData";

        // ---- construction / teardown ----

        [Restores(T, ".ctor")]
        public static void Ctor(InputOutputData self, InputOutputSO.Instance a_parent) {
            InputOutputData.__f_m_processedActors(self) = new HashSet<int>();
            self.BaseLevelDemand = new Dictionary<ItemActorType, int>();
            self.Summaries = new Dictionary<int, IOSummary>();
            self.ModifierTotals = new Dictionary<ItemActorType, float>();
            self.InventoryInputToSourceMap = new Dictionary<int, int>();
            self.InputLocations = new Dictionary<ItemActorType, HashSet<int>>();
            self.OutputLocations = new Dictionary<ItemActorType, HashSet<int>>();
            self.RecipeList = new Dictionary<Recipe, HashSet<int>>();
            self.MaintenanceSummary = new Dictionary<int, Dictionary<ItemActorType, int>>();
            self.ConstructionSummary = new Dictionary<int, Dictionary<ItemActorType, int>>();
            self.Desires = new Dictionary<ItemActorType, Dictionary<ItemActorType, int>>();
            self.ContributingDesires = new Dictionary<ItemActorType, Dictionary<ItemActorType, int>>();
            self.Need = new Dictionary<ItemActorType, int>();
            self.RawNeed = new Dictionary<ItemActorType, int>();
            self.Stored = new Dictionary<ItemActorType, int>();
            // inlined DataSource..ctor(a_parent)
            InputOutputSO.DataSource.__bf_TimeBetweenUpdates(self) = 1f;
            InputOutputSO.DataSource.__bf_Parent(self) = a_parent;
        }

        [Restores(T, "Dispose")]
        public static void Dispose(InputOutputData self) {
            self.BaseLevelDemand.Clear();
            Clear(self);
        }

        [Restores(T, "Clear")]
        public static void Clear(InputOutputData self) {
            InputOutputData.__f_m_processedActors(self).Clear();
            foreach (IOSummary summary in self.Summaries.Values) GenericObjectPool<IOSummary>.Return(summary);
            self.Summaries.Clear();
            self.RecipeList.Clear();
            self.InventoryInputToSourceMap.Clear();
            self.InputLocations.Clear();
            self.OutputLocations.Clear();
            self.MaintenanceSummary.Clear();
            self.ConstructionSummary.Clear();
            self.Desires.Clear();
            self.ContributingDesires.Clear();
            self.Need.Clear();
            self.RawNeed.Clear();
            self.Stored.Clear();
        }

        [Restores(T, "BuildAll")]
        public static void BuildAll(InputOutputData self, bool a_clear) {
            if (a_clear) Clear(self);
            foreach (int actorId in SingletonManager<ActorManager>.Instance.m_actors.Keys) TryUpdateActor(self, actorId);
            CalculateDesires(self);
        }

        [Restores(T, "RegisterEvents")]
        public static void RegisterEvents(InputOutputData self) {
            ComponentManager.Instance.Events.AddEventListener<RecipeInvC>(new EventDelegate(self.EVENT_OnInventoryChanged));
            ComponentManager.Instance.Events.AddEventListener<ItemInvC>(new EventDelegate(self.EVENT_OnInventoryChanged));
            ComponentManager.Instance.Events.AddEventListener<ConstructionActorType.Component>(new EventDelegate(self.EVENT_OnConstructionChanged));
            ComponentManager.Instance.Events.AddEventListener<PlanterModule.Component>(new EventDelegate(self.EVENT_OnPlanterChanged));
            ComponentManager.Instance.Events.AddEventListener<StorageC>(new EventDelegate(self.EVENT_OnStorageChanged));
            ComponentManager.Instance.Events.AddEventListener<ManagedOutputModule.Component>(new EventDelegate(self.EVENT_OnManagedOutputChanged));
        }

        [Restores(T, "DeregisterEvents")]
        public static void DeregisterEvents(InputOutputData self) {
            ComponentManager.Instance.Events.RemoveEventListener<RecipeInvC>(new EventDelegate(self.EVENT_OnInventoryChanged));
            ComponentManager.Instance.Events.RemoveEventListener<ItemInvC>(new EventDelegate(self.EVENT_OnInventoryChanged));
            ComponentManager.Instance.Events.RemoveEventListener<ConstructionActorType.Component>(new EventDelegate(self.EVENT_OnConstructionChanged));
            ComponentManager.Instance.Events.RemoveEventListener<PlanterModule.Component>(new EventDelegate(self.EVENT_OnPlanterChanged));
            ComponentManager.Instance.Events.RemoveEventListener<StorageC>(new EventDelegate(self.EVENT_OnStorageChanged));
            ComponentManager.Instance.Events.RemoveEventListener<ManagedOutputModule.Component>(new EventDelegate(self.EVENT_OnManagedOutputChanged));
        }

        // ---- DataSource callbacks ----

        [Restores(T, "OnActorCreated")]
        public static void OnActorCreated(InputOutputData self, int a_actorId) {
            if (!TryAddActor(self, a_actorId)) return;
            InputOutputData.__f_m_processedActors(self).Add(a_actorId);
            InputOutputData.__f_m_desiresDirty(self) = true;
        }

        [Restores(T, "OnActorDestroyed")]
        public static void OnActorDestroyed(InputOutputData self, int a_actorId) {
            if (!TryRemoveActor(self, a_actorId)) return;
            InputOutputData.__f_m_processedActors(self).Remove(a_actorId);
            InputOutputData.__f_m_desiresDirty(self) = true;
        }

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(InputOutputData self) {
            if (InputOutputData.__f_m_desiresDirty(self)) CalculateDesires(self);
        }

        // ---- known actors ----

        [Restores(T, "IsKnownActor")]
        public static bool IsKnownActor(InputOutputData self, int a_actorId) {
            return InputOutputData.__f_m_processedActors(self).Contains(a_actorId);
        }

        [Restores(T, "CheckKnownActor")]
        public static bool CheckKnownActor(InputOutputData self, int a_actorId) {
            return self.Summaries.ContainsKey(a_actorId)
                || self.MaintenanceSummary.ContainsKey(a_actorId)
                || self.ConstructionSummary.ContainsKey(a_actorId);
        }

        [Restores(T, "TryAddActor")]
        public static bool TryAddActor(InputOutputData self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            ActorType type = Actor.__f_m_actorType(actor);
            if (!(type is PropActorType) && !(type is AgentActorType) && !(type is ConstructionActorType)) return false;
            if (MaintenanceRepairModule.Component.Components.TryGet(a_actorId, out MaintenanceRepairModule.Component maintC)) {
                AddMaint(self, maintC);
                return true;
            }
            if (ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component constructionC)) {
                AddConstruction(self, constructionC);
                return true;
            }
            if (!IsValidActor(self, a_actorId)) return false;
            return TryCreateData(self, a_actorId);
        }

        [Restores(T, "TryRemoveActor")]
        public static bool TryRemoveActor(InputOutputData self, int a_actorId) {
            if (self.MaintenanceSummary.ContainsKey(a_actorId)) {
                self.MaintenanceSummary.Remove(a_actorId);
                return true;
            }
            if (self.ConstructionSummary.ContainsKey(a_actorId)) {
                self.ConstructionSummary.Remove(a_actorId);
                return true;
            }
            if (TryRemoveSummary(self, a_actorId)) return true;
            if (self.InventoryInputToSourceMap.ContainsKey(a_actorId)) {
                self.InventoryInputToSourceMap.Remove(a_actorId);
                return true;
            }
            return false;
        }

        [Restores(T, "TryUpdateActor")]
        public static void TryUpdateActor(InputOutputData self, int a_actorId) {
            if (InputOutputData.__f_m_processedActors(self).Contains(a_actorId)) {
                if (self.MaintenanceSummary.TryGetValue(a_actorId, out Dictionary<ItemActorType, int> maint)) {
                    if (!GetMaintenanceSummary(self, a_actorId, ref maint)) return;
                    self.MaintenanceSummary[a_actorId] = maint;
                } else if (self.ConstructionSummary.TryGetValue(a_actorId, out Dictionary<ItemActorType, int> construction)) {
                    if (GetConstructionSummary(self, a_actorId, ref construction)) {
                        self.ConstructionSummary[a_actorId] = construction;
                    } else {
                        self.ConstructionSummary.Remove(a_actorId);
                        if (!CheckKnownActor(self, a_actorId)) {
                            InputOutputData.__f_m_processedActors(self).Remove(a_actorId);
                            InputOutputData.__f_m_desiresDirty(self) = true;
                        }
                        return;
                    }
                } else if (self.Summaries.TryGetValue(a_actorId, out IOSummary summary)) {
                    summary.Rebuild(self);
                } else {
                    return;
                }
            } else if (!TryAddActor(self, a_actorId)) {
                return;
            }
            InputOutputData.__f_m_processedActors(self).Add(a_actorId);
            InputOutputData.__f_m_desiresDirty(self) = true;
        }

        [Restores(T, "IsValidActor")]
        public static bool IsValidActor(InputOutputData self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (InventoryModuleBase<Recipe>.Components.Has(a_actorId)) return true;
            if (InventoryModuleBase<ItemActorType>.Components.Has(a_actorId)) return true;
            if (MakerModule.Component.Components.Has(a_actorId)) return true;
            if (ForageModule.Component.Components.Has(a_actorId)) return true;
            if (GrowModule.Component.Components.Has(a_actorId)) return true;
            if (AutoForagerModule.Component.Components.Has(a_actorId)) return true;
            if (Actor.__f_m_actorType(actor).HasModule(typeof(ManagedInputModule))) return true;
            return Actor.__f_m_actorType(actor).HasModule(typeof(ProducerModule));
        }

        [Restores(T, "TryCreateData")]
        public static bool TryCreateData(InputOutputData self, int a_actorId) {
            GenericObjectPool<IOSummary>.Get(out IOSummary summary);
            summary.Actor = a_actorId;
            summary.Rebuild(null);
            // inlined IOSummary.IsValid
            if (summary.DesiredInputQuantities.Count > 0 || summary.OutputPotential.Count > 0) {
                self.Summaries.Add(a_actorId, summary);
                TryAddSummaryData(self, a_actorId, summary);
                return true;
            }
            GenericObjectPool<IOSummary>.Return(summary);
            return false;
        }

        // ---- summaries ----

        [Restores(T, "TryAddSummaryData")]
        public static void TryAddSummaryData(InputOutputData self, int a_actorId, IOSummary a_summary) {
            foreach (ItemActorType item in a_summary.DesiredInputQuantities.Keys) {
                self.InputLocations.TryAdd(item, new HashSet<int>());
                self.InputLocations[item].Add(a_actorId);
            }
            if (!InventoryModuleBase<Recipe>.Components.TryGet(a_actorId, out RecipeInvC inventoryC)) return;
            Dictionary<int, Recipe> slots = RecipeInvC.__f_m_slots(ref inventoryC);
            if (slots != null) {
                foreach (KeyValuePair<int, Recipe> slot in slots) {
                    Recipe recipe = slot.Value;
                    if (recipe == null) continue;
                    self.RecipeList.TryAdd(recipe, new HashSet<int>());
                    self.RecipeList[recipe].Add(a_actorId);
                }
            }
            self.InventoryInputToSourceMap.Add(InventoryModuleHelper.GetInputStorage(a_actorId), a_actorId);
        }

        [Restores(T, "RemoveSummaryData")]
        public static void RemoveSummaryData(InputOutputData self, int a_actorId, IOSummary a_summary) {
            foreach (KeyValuePair<ItemActorType, HashSet<int>> pair in self.InputLocations) pair.Value.Remove(a_actorId);
            CleanHashSetDictionary(self, self.InputLocations);
            foreach (KeyValuePair<Recipe, HashSet<int>> pair in self.RecipeList) pair.Value.Remove(a_actorId);
            CleanHashSetDictionary(self, self.RecipeList);
            RemoveInventoryInput(self, a_actorId);
        }

        [Restores(T, "RemoveInventoryInput")]
        public static void RemoveInventoryInput(InputOutputData self, int a_actorId) {
            self.InventoryInputToSourceMap.Remove(a_actorId);
            using (ThreadSafeListPool<int>.Get(out List<int> keys)) {
                foreach (KeyValuePair<int, int> pair in self.InventoryInputToSourceMap)
                    if (pair.Value == a_actorId) keys.Add(pair.Key);
                foreach (int key in keys) self.InventoryInputToSourceMap.Remove(key);
            }
        }

        [Restores(T, "TryRemoveSummary")]
        public static bool TryRemoveSummary(InputOutputData self, int a_actorId) {
            if (!self.Summaries.TryGetValue(a_actorId, out IOSummary summary)) return false;
            RemoveSummaryData(self, a_actorId, summary);
            GenericObjectPool<IOSummary>.Return(summary);
            self.Summaries.Remove(a_actorId);
            return true;
        }

        [Restores(T, "CleanHashSetDictionary")]
        public static void CleanHashSetDictionary<TKey>(InputOutputData self, Dictionary<TKey, HashSet<int>> a_dictionary) {
            using (ThreadSafeListPool<TKey>.Get(out List<TKey> keys)) {
                keys.AddRange(a_dictionary.Keys);
                foreach (TKey key in keys)
                    if (a_dictionary.TryGetValue(key, out HashSet<int> set) && set.Count == 0) a_dictionary.Remove(key);
            }
        }

        [Restores(T, "TryRemoveSummaryChildren")]
        public static void TryRemoveSummaryChildren(InputOutputData self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            foreach (int child in Actor.__f_m_children(actor))
                if (self.InventoryInputToSourceMap.Remove(child)) InputOutputData.__f_m_processedActors(self).Remove(child);
        }

        [Restores(T, "UpdateModifiers")]
        public static void UpdateModifiers(InputOutputData self, ItemActorType a_item) {
            self.ModifierTotals.Remove(a_item);
            int total = 0, count = 0, zeroCount = 0;
            bool allZero = true;
            foreach (int actorId in ManagedOutputModule.Component.Components.Actors.Keys) {
                if (!self.Summaries.TryGetValue(actorId, out IOSummary summary)) continue;
                if (summary.OutputModifiers == null) continue;
                if (!summary.OutputModifiers.TryGetValue(a_item, out int modifier)) continue;
                if (modifier == 0) {
                    zeroCount++;
                } else {
                    allZero = false;
                    total += modifier;
                    count++;
                }
            }
            if (count > 0) self.ModifierTotals[a_item] = (float)total / (float)count;
            else if (allZero && zeroCount > 0) self.ModifierTotals[a_item] = 0f;
        }

        // ---- maintenance / construction tallies ----

        [Restores(T, "AddMaint")]
        public static void AddMaint(InputOutputData self, MaintenanceRepairModule.Component a_maintC) {
            if (self.MaintenanceSummary.ContainsKey(a_maintC.ActorId)) return;
            Dictionary<ItemActorType, int> data = new Dictionary<ItemActorType, int>();
            GetMaintenanceSummary(self, a_maintC.ActorId, ref data);
            self.MaintenanceSummary.Add(a_maintC.ActorId, data);
        }

        [Restores(T, "GetMaintenanceSummary")]
        public static bool GetMaintenanceSummary(InputOutputData self, int a_actorId, ref Dictionary<ItemActorType, int> a_data) {
            if (!MaintenanceRepairModule.Component.Components.TryGet(a_actorId, out MaintenanceRepairModule.Component repairC)) return false;
            a_data.Clear();
            MaintenanceRepairModule.Ingredient[] ingredients;
            if (repairC.ActorToRepairId > 0
                && MaintenanceModule.Component.Components.TryGet(repairC.ActorToRepairId, out MaintenanceModule.Component maintC)
                && maintC.Source.RepairIngredients != null && maintC.Source.RepairIngredients.Length > 0)
                ingredients = maintC.Source.RepairIngredients;
            else
                ingredients = repairC.Source.Ingredients;
            for (int i = 0; i < ingredients.Length; i++) a_data.AddTally(ingredients[i].Item, ingredients[i].Quantity);
            return true;
        }

        [Restores(T, "RemoveMaint")]
        public static void RemoveMaint(InputOutputData self, int a_actorId) {
            self.MaintenanceSummary.Remove(a_actorId);
        }

        [Restores(T, "AddConstruction")]
        public static void AddConstruction(InputOutputData self, ConstructionActorType.Component a_constructionC) {
            if (self.ConstructionSummary.ContainsKey(a_constructionC.ActorId)) return;
            Dictionary<ItemActorType, int> data = new Dictionary<ItemActorType, int>();
            GetConstructionSummary(self, a_constructionC.ActorId, ref data);
            self.ConstructionSummary.Add(a_constructionC.ActorId, data);
        }

        [Restores(T, "GetConstructionSummary")]
        public static bool GetConstructionSummary(InputOutputData self, int a_actorId, ref Dictionary<ItemActorType, int> a_data) {
            if (!ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component constructionC)) return false;
            if (constructionC.State != ConstructionActorType.Component.EState.CollectResources) return false;
            a_data.Clear();
            Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) a_data.AddTally(cost[i].Item, cost[i].Quantity);
            return true;
        }

        [Restores(T, "RemoveConstruction")]
        public static void RemoveConstruction(InputOutputData self, int a_actorId) {
            self.ConstructionSummary.Remove(a_actorId);
        }

        // ---- desires ----

        [Restores(T, "ModifyArtificialDemand")]
        public static void ModifyArtificialDemand(InputOutputData self, ItemActorType a_item, int a_amount) {
            self.BaseLevelDemand.TryAdd(a_item, 0);
            Dictionary<ItemActorType, int> demand = self.BaseLevelDemand;
            demand[a_item] = demand[a_item] + a_amount;
            CalculateDesires(self);
        }

        [Restores(T, "MarkDesiresAsDirty")]
        public static void MarkDesiresAsDirty(InputOutputData self) {
            InputOutputData.__f_m_desiresDirty(self) = true;
        }

        [Restores(T, "CalculateDesires")]
        public static void CalculateDesires(InputOutputData self) {
            InputOutputData.__f_m_desiresDirty(self) = false;
            using (InputOutputData.__f_s_MARKER_CalculateDesires().Auto()) {
                self.ModifierTotals.Clear();
                self.Need.Clear();
                self.RawNeed.Clear();
                self.Desires.Clear();
                self.ContributingDesires.Clear();
                self.Stored.Clear();
                using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> items)) {
                    self.GetKnownItems(ref items);
                    foreach (ItemActorType item in items) {
                        int need = CalculateNeed(self, item, out int rawNeed);
                        self.Need[item] = need;
                        self.RawNeed[item] = rawNeed;
                        if (need != 0) AddDesireFrom(self, item, need);
                    }
                    foreach (ItemActorType item in self.Need.Keys) {
                        Dictionary<ItemActorType, int> stored = self.Stored;
                        stored[item] = GetTotalWorkerQuantity(self, item);
                    }
                }
            }
            InputOutputData.OnDesiresUpdated?.Invoke(self);
        }

        [Restores(T, "AddDesireFrom")]
        public static void AddDesireFrom(InputOutputData self, ItemActorType a_type, int a_need) {
            DataLookup_Recipe lookup = SingletonManager<DataLookupManager>.Instance.Get<DataLookup_Recipe>();
            if (!lookup.RecipesWithOutput.TryGetValue(a_type, out List<Recipe> recipes)) return;
            foreach (Recipe recipe in recipes) {
                Recipe.Ingredient[] inputs = recipe.m_inputs;
                for (int i = 0; i < inputs.Length; i++) {
                    Recipe.Ingredient ingredient = inputs[i];
                    ItemActorType item = ingredient.Item;
                    self.Desires.TryAdd(item, new Dictionary<ItemActorType, int>());
                    self.Desires[item].TryAdd(a_type, 0);
                    int amount = ingredient.Quantity * a_need;
                    self.Desires[item][a_type] = amount;
                    self.ContributingDesires.TryAdd(a_type, new Dictionary<ItemActorType, int>());
                    self.ContributingDesires[a_type].TryAdd(item, 0);
                    Dictionary<ItemActorType, int> contributing = self.ContributingDesires[a_type];
                    contributing[item] = contributing[item] + amount;
                    AddDesireFrom(self, item, amount);
                }
            }
        }

        [Restores(T, "CalculateNeed")]
        public static int CalculateNeed(InputOutputData self, ItemActorType a_item, out int a_rawNeed) {
            int need = InputOutputData.GetTotal(a_item, self.ConstructionSummary) + InputOutputData.GetTotal(a_item, self.MaintenanceSummary);
            a_rawNeed = need;
            if (self.InputLocations.TryGetValue(a_item, out HashSet<int> locations)) {
                foreach (int location in locations) {
                    if (!self.Summaries.TryGetValue(location, out IOSummary summary)) continue;
                    if (!summary.TryGetDesiredInput(a_item, out int value, out int rawValue, true)) continue;
                    a_rawNeed += rawValue;
                    need += value;
                }
            }
            if (self.BaseLevelDemand.TryGetValue(a_item, out int baseDemand)) {
                need += baseDemand;
                a_rawNeed += baseDemand;
            }
            UpdateModifiers(self, a_item);
            if (self.ModifierTotals.TryGetValue(a_item, out float modifier) && modifier > 1f && need == 0) need = 1;
            return need;
        }

        [Restores(T, "GetTotalWorkerQuantity")]
        public static int GetTotalWorkerQuantity(InputOutputData self, ItemActorType a_item) {
            StorageInfoData storageData = InputOutputSO.Instance.__f_m_storageData(self.Parent);
            using (InputOutputData.__f_s_MARKER_getTotalWorkerQuantity().Auto()) {
                int total = 0;
                if (storageData.ItemToStorageCache.TryGetValue(a_item, out HashSet<int> storages)) {
                    foreach (int storageId in storages) {
                        if (!storageData.WorkerStorage.Contains(storageId)) continue;
                        if (!StorageC.Components.TryGet(storageId, out StorageC storageC)) continue;
                        int quantity = storageC.StoredItems.GetQuantity(a_item);
                        int cap = GetRequiredStorageCap(self, storageId, a_item);
                        total += quantity < cap ? quantity : cap;
                    }
                }
                return total;
            }
        }

        [Restores(T, "GetRequiredStorageCap")]
        public static int GetRequiredStorageCap(InputOutputData self, int a_storageId, ItemActorType a_type) {
            if (self.InventoryInputToSourceMap.TryGetValue(a_storageId, out int source)
                && self.Summaries.TryGetValue(source, out IOSummary summary)
                && summary.TryGetDesiredInput(a_type, out int value, out int _, true))
                return value;
            return int.MaxValue;
        }
    }
}
