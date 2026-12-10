using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Makers;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Attributes;
using Core.GameData;
using Core.InputOutput;
using Core.Level;
using Core.Managers;
using Core.Produce;
using Core.Recipes;
using Core.Seeds;
using Core.Stats;
using Core.Tools.Extensions;
using Core.Trader;
using Core.Utils;
using UnityEngine;
using DataSource = Core.InputOutput.InputOutputSO.DataSource;
using IOInstance = Core.InputOutput.InputOutputSO.Instance;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // IOSummary (ISIL Core/InputOutput/IOSummary.txt): what one actor consumes (DesiredInputQuantities, with a per-item
    // multiplier when the actor is an inventory) and what it can produce (OutputPotential, scaled by OutputModifiers).
    // InputOutputData keeps one summary per actor and rebuilds it whenever the actor's inventory / storage changes.
    // DesirePropInfoData (DesirePropInfoData.txt): which props of the primary level serve which desire stat.
    public static class RestoredIOSummary {
        const string SU = "Core.InputOutput.IOSummary";
        const string DP = "Core.InputOutput.DesirePropInfoData";

        static Dictionary<int, Actor> Actors => SingletonManager<ActorManager>.Instance.m_actors;

        // ---------------- trivial bodies (native: bare return / base ctor only) ----------------
        [Restores("Core.InputOutput.InputOutputData/IOData", ".ctor")]
        public static void IOData_Ctor(InputOutputData.IOData self) { }

        [Restores("Core.InputOutput.InputOutputSO", ".ctor")]
        public static void InputOutputSO_Ctor(InputOutputSO self) { }

        [Restores("Core.InputOutput.InputOutputSO/DataSource", "DoLateUpdateInternal")]
        public static void DataSource_DoLateUpdateInternal(DataSource self) { }

        // ---------------- IOSummary ----------------
        [Restores(SU, ".cctor")]
        public static void Summary_Cctor() {
            IOSummary.__f_s_storageCache() = new Dictionary<ItemActorType, int>();
        }

        [Restores(SU, ".ctor")]
        public static void Summary_Ctor(IOSummary self) {
            self.DesiredInputQuantities = new Dictionary<ItemActorType, int>();
            self.DesiredInputMultipliers = new Dictionary<ItemActorType, int>();
            self.OutputPotential = new Dictionary<ItemActorType, int>();
            self.OutputModifiers = new Dictionary<ItemActorType, int>();
        }

        [Restores(SU, "get_IsValid")]
        public static bool Summary_IsValid(IOSummary self) =>
            self.DesiredInputQuantities.Count > 0 || self.OutputPotential.Count > 0;

        // Debug text: "<actor>[ (Inventory)] <quantity>[ x <multiplier>]".
        [Restores(SU, "GetInputString")]
        public static string Summary_GetInputString(IOSummary self, ItemActorType a_item) {
            if (!Actors.TryGetValue(self.Actor, out Actor actor))
                return string.Format("No Actor with id {0}", self.Actor);
            string multiplier = self.IsInventory
                ? string.Format(" x {0}", self.DesiredInputMultipliers.GetValueOrDefault(a_item, 0))
                : "";
            if (multiplier == null) multiplier = "";
            object[] args = new object[4];
            args[0] = actor.ToString();
            args[1] = self.IsInventory ? " (Inventory)" : "";
            args[2] = self.DesiredInputQuantities.GetValueOrDefault(a_item, 0);
            args[3] = multiplier;
            return string.Format("{0}{1} {2}{3}", args);
        }

        // a_rawValue = quantity per craft; a_value = that times the multiplier (how many crafts the output storage can
        // still hold) when this summary is an inventory and the caller asked for it.
        [Restores(SU, "TryGetDesiredInput")]
        public static bool Summary_TryGetDesiredInput(IOSummary self, ItemActorType a_item, out int a_value, out int a_rawValue,
                bool a_addMultiplierIfInventory) {
            a_rawValue = 0;
            a_value = 0;
            if (!self.DesiredInputQuantities.TryGetValue(a_item, out int quantity)) return false;
            a_rawValue = quantity;
            if (self.IsInventory && a_addMultiplierIfInventory)
                quantity *= self.DesiredInputMultipliers.GetValueOrDefault(a_item, 1);
            a_value = quantity;
            return true;
        }

        [Restores(SU, "TryBuild")]
        public static void Summary_TryBuild(IOSummary self, int a_actorId) {
            self.Actor = a_actorId;
            self.Rebuild(null);
        }

        // With a data source: first take this actor out of the input locations of everything it asked for, then
        // rebuild all four tables from the actor's modules. Native inlines TryBuildForage and TryBuildProducer here.
        [Restores(SU, "Rebuild")]
        public static void Summary_Rebuild(IOSummary self, InputOutputData a_inputOutputData) {
            if (a_inputOutputData != null) {
                foreach (ItemActorType item in self.DesiredInputQuantities.Keys) {
                    if (a_inputOutputData.InputLocations.TryGetValue(item, out HashSet<int> locations))
                        locations.Remove(self.Actor);
                }
            }
            self.DesiredInputMultipliers.Clear();
            self.DesiredInputQuantities.Clear();
            self.OutputPotential.Clear();
            self.OutputModifiers.Clear();
            self.TryBuildRecipeInventory();
            self.TryBuildItemInventory();
            self.TryBuildForage();
            self.TryBuildGrow();
            self.TryBuildProducer();
            self.TryBuildAutoForager();
            self.TryBuildOutputModifiers();
            self.TryBuildInputModifiers();
        }

        // Actors with a managed input (and a storage in their children) want one of every item that storage allows.
        [Restores(SU, "TryBuildInputModifiers")]
        public static void Summary_TryBuildInputModifiers(IOSummary self) {
            if (!Actors.TryGetValue(self.Actor, out Actor actor)) return;
            ManagedInputModule module = Actor.__f_m_actorType(actor).GetModule<ManagedInputModule>();
            if (module == null) return;
            if (!StorageC.Components.TryGetInChildren(self.Actor, out StorageC storage, out int _)) return;
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> items)) {
                storage.TryGetAllowedItems(ref items, out bool _, true);
                foreach (ItemActorType item in items) self.DesiredInputQuantities.AddTally(item, 1);
            }
        }

        // The managed output value (the player's slider in the Manage menu) becomes the modifier of every item this
        // actor handles. A maker is not an inventory for this purpose: its outputs get the modifier, not its inputs.
        [Restores(SU, "TryBuildOutputModifiers")]
        public static void Summary_TryBuildOutputModifiers(IOSummary self) {
            if (!ManagedOutputModule.Component.Components.TryGet(self.Actor, out ManagedOutputModule.Component output)) return;
            if (!(output.Source.OutputData != null)) return;
            int value = output.Source.OutputData.GetValue(output.ActorId, ref output.Data);
            if (self.IsInventory) {
                if (MakerModule.Component.Components.Has(self.Actor)) self.IsInventory = false;
                if (self.IsInventory) {
                    foreach (KeyValuePair<ItemActorType, int> pair in self.DesiredInputQuantities)
                        self.OutputModifiers[pair.Key] = value;
                    return;
                }
            }
            foreach (KeyValuePair<ItemActorType, int> pair in self.OutputPotential)
                self.OutputModifiers[pair.Key] = value;
        }

        // Recipe slots: every ingredient is a desired input and every recipe output a potential output. The multiplier
        // of an ingredient is how many outputs still fit into the output storage (scaled by DemandFillPercent).
        [Restores(SU, "TryBuildRecipeInventory")]
        public static void Summary_TryBuildRecipeInventory(IOSummary self) {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(self.Actor, out InventoryModuleBase<Recipe>.Component inventory)) return;
            Dictionary<int, Recipe> slots = InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory);
            if (slots == null) return;
            RecipeInventoryModule module = (RecipeInventoryModule)inventory.Source;
            self.IsInventory = true;
            Actor outputStorage = inventory.GetOutputStorage();
            if (!StorageC.Components.TryGet(Actor.__f_m_id(outputStorage), out StorageC storage)) return;
            Dictionary<ItemActorType, int> cache = IOSummary.__f_s_storageCache();
            cache.Clear();
            foreach (KeyValuePair<int, Recipe> slot in slots) {
                Recipe recipe = slot.Value;
                if (!(recipe != null)) continue;
                if (!(recipe.m_output is ItemActorType outputItem)) continue;
                ItemSizeModule size = outputItem.GetModule<ItemSizeModule>();
                if (size == null) continue;
                int fit = storage.StoredItems.GetLazyEmptyFitCount(ItemSizeModule.__f_m_itemSize(size).m_itemSize);
                IOSummary.__f_s_storageCache().AddTally(outputItem, Mathf.FloorToInt(fit * module.DemandFillPercent));
            }
            foreach (KeyValuePair<int, Recipe> slot in slots) {
                Recipe recipe = slot.Value;
                if (!(recipe != null)) continue;
                ItemActorType outputItem = recipe.m_output as ItemActorType;
                Recipe.Ingredient[] inputs = recipe.m_inputs;
                for (int i = 0; i < inputs.Length; i++) {
                    Recipe.Ingredient input = inputs[i];
                    if (outputItem != null && IOSummary.__f_s_storageCache().TryGetValue(outputItem, out int canFit))
                        self.DesiredInputMultipliers.AddMax(input.Item, canFit);
                    self.DesiredInputQuantities.AddTally(input.Item, input.Quantity);
                }
                if (outputItem != null) self.OutputPotential.AddTally(outputItem, recipe.m_quantity);
            }
        }

        // Item slots (shop shelves and the like): one of each slotted item, restocked two at a time.
        [Restores(SU, "TryBuildItemInventory")]
        public static void Summary_TryBuildItemInventory(IOSummary self) {
            if (!InventoryModuleBase<ItemActorType>.Components.TryGet(self.Actor, out InventoryModuleBase<ItemActorType>.Component inventory)) return;
            self.IsInventory = true;
            foreach (KeyValuePair<int, ItemActorType> slot in InventoryModuleBase<ItemActorType>.Component.__f_m_slots(ref inventory)) {
                ItemActorType item = slot.Value;
                if (!(item != null)) continue;
                self.DesiredInputQuantities.AddTally(item, 1);
                self.DesiredInputMultipliers.AddMax(item, 2);
            }
        }

        // A forage spot yields its minimum amount per forage; nothing while it is used up (Count reached Total).
        [Restores(SU, "TryBuildForage")]
        public static void Summary_TryBuildForage(IOSummary self) {
            if (!ForageModule.Component.Components.TryGet(self.Actor, out ForageModule.Component forage)) return;
            ForageModule source = forage.Source;
            ProduceBase produce = ForageModule.__f_m_forageProduce(source);
            int quantity = (forage.Count < forage.Total || forage.Total == 0) ? ForageModule.__f_m_amountPerForage(source).Min : 0;
            self.TryAddProduce(produce, quantity);
        }

        [Restores(SU, "TryBuildGrow")]
        public static void Summary_TryBuildGrow(IOSummary self) {
            if (!GrowModule.Component.Components.TryGet(self.Actor, out GrowModule.Component grow)) return;
            GrowDefSO def = grow.GrowDef;
            if (!(def != null)) return;
            self.TryAddProduce(grow.GrowDef.m_produce, grow.GrowDef.m_quantity);
        }

        [Restores(SU, "TryBuildProducer")]
        public static void Summary_TryBuildProducer(IOSummary self) {
            if (!Actors.TryGetValue(self.Actor, out Actor actor)) return;
            ProducerModule producer = Actor.__f_m_actorType(actor).GetModule<ProducerModule>();
            if (producer == null) return;
            self.TryAddProduce(ProducerModule.__f_m_produce(producer), 1);
        }

        // Every item the produce can ever yield counts a_quantity towards the output potential.
        [Restores(SU, "TryAddProduce")]
        public static void Summary_TryAddProduce(IOSummary self, ProduceBase a_produceBase, int a_quantity) {
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs)) {
                a_produceBase.GetAllPotentialOutputs(-1, ref outputs);
                foreach (IProduce produce in outputs) {
                    if (produce is ItemActorType item) self.OutputPotential.AddTally(item, a_quantity);
                }
            }
        }

        // An auto forager (crab pot, ...) can output whatever the props its terrain rules require can be foraged for.
        [Restores(SU, "TryBuildAutoForager")]
        public static void Summary_TryBuildAutoForager(IOSummary self) {
            if (!Actors.TryGetValue(self.Actor, out Actor actor)) return;
            if (!(Actor.__f_m_actorType(actor) is PropActorType prop)) return;
            if (prop.GetModule<AutoForagerModule>() == null) return;
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> required)) {
                foreach (FootprintModule.FootprintData<PropActorType.CellTerrainRule> rule in prop.TerrainRules) {
                    if (rule.Data.RequiredActorType != null) required.Add(rule.Data.RequiredActorType);
                }
                foreach (ActorType type in required) {
                    ForageModule forage = type.GetModule<ForageModule>();
                    if (forage == null) return; // native leaves at the first required prop without a forage module
                    self.TryAddProduce(ForageModule.__f_m_forageProduce(forage), 1);
                }
            }
        }

        // Back to the pool: the multiplier and modifier tables are left as they are (Rebuild clears all four).
        [Restores(SU, "OnRelease")]
        public static void Summary_OnRelease(IOSummary self) {
            self.Actor = -1;
            self.DesiredInputQuantities.Clear();
            self.OutputPotential.Clear();
        }

        [Restores(SU, "CloneFrom")]
        public static void Summary_CloneFrom(IOSummary self, IOSummary a_summary) {
            self.DesiredInputQuantities = a_summary.DesiredInputQuantities.Clone(null);
            self.DesiredInputMultipliers = a_summary.DesiredInputMultipliers.Clone(null);
            self.OutputPotential = a_summary.OutputPotential.Clone(null);
            self.OutputModifiers = a_summary.OutputModifiers.Clone(null);
            self.IsInventory = a_summary.IsInventory;
        }

        // ---------------- DesirePropInfoData ----------------
        // Placeholder constructors chain to the base with default args, so redo the DataSource work here.
        [Restores(DP, ".ctor")]
        public static void Desire_Ctor(DesirePropInfoData self, IOInstance a_parent) {
            DesirePropInfoData.__f_m_actorTypeToDesire(self) = new Dictionary<ActorType, StatType_Desire>();
            DesirePropInfoData.__f_m_desireToProps(self) = new Dictionary<StatType_Desire, HashSet<int>>();
            DesirePropInfoData.__f_m_propsToDesire(self) = new Dictionary<int, StatType_Desire>();
            self.OnDesirePropsChanged = new Callback();
            DataSource.__bf_TimeBetweenUpdates(self) = 1f;
            DataSource.__bf_Parent(self) = a_parent;
        }

        // a_clear is not used natively.
        [Restores(DP, "BuildAll")]
        public static void Desire_BuildAll(DesirePropInfoData self, bool a_clear) {
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> props)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType<PropActorType>(ref props);
                foreach (Actor actor in props) self.TryAddProp(Actor.__f_m_id(actor), Actor.__f_m_actorType(actor) as PropActorType);
            }
        }

        // m_actorTypeToDesire is kept (it only caches which prop type serves which desire).
        [Restores(DP, "Dispose")]
        public static void Desire_Dispose(DesirePropInfoData self) {
            DesirePropInfoData.__f_m_desireToProps(self).Clear();
            DesirePropInfoData.__f_m_propsToDesire(self).Clear();
            self.OnDesirePropsChanged.Clear();
        }

        [Restores(DP, "RegisterEvents")]
        public static void Desire_RegisterEvents(DesirePropInfoData self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(self.EVENT_OnActorDestroyed);
        }

        [Restores(DP, "DeregisterEvents")]
        public static void Desire_DeregisterEvents(DesirePropInfoData self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(self.EVENT_OnActorDestroyed);
        }

        [Restores(DP, "OnActorCreated")]
        public static void Desire_OnActorCreated(DesirePropInfoData self, int a_actorId) {
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (Actor.__f_m_actorType(actor) is PropActorType prop) self.TryAddProp(a_actorId, prop);
        }

        // Removal is driven by ActorManager.OnActorDestroyed (below), not by the data source callback.
        [Restores(DP, "OnActorDestroyed")]
        public static void Desire_OnActorDestroyed(DesirePropInfoData self, int a_actorId) { }

        // No OnDesirePropsChanged here: native only raises it when a prop is registered.
        [Restores(DP, "EVENT_OnActorDestroyed")]
        public static void Desire_EVENT_OnActorDestroyed(DesirePropInfoData self, int a_arg1, ActorType a_arg2) {
            if (!(a_arg2 is PropActorType)) return;
            if (!DesirePropInfoData.__f_m_propsToDesire(self).TryGetValue(a_arg1, out StatType_Desire desire)) return;
            if (DesirePropInfoData.__f_m_desireToProps(self).TryGetValue(desire, out HashSet<int> props)) props.Remove(a_arg1);
            DesirePropInfoData.__f_m_propsToDesire(self).Remove(a_arg1);
        }

        [Restores(DP, "GetDesireProps")]
        public static void Desire_GetDesireProps(DesirePropInfoData self, ref List<int> a_actorIds) {
            Dictionary<int, StatType_Desire>.KeyCollection keys = DesirePropInfoData.__f_m_propsToDesire(self).Keys;
            a_actorIds.AddRange(keys);
        }

        [Restores(DP, "GetTally")]
        public static int Desire_GetTally(DesirePropInfoData self, StatType_Desire a_desire) {
            if (!DesirePropInfoData.__f_m_desireToProps(self).TryGetValue(a_desire, out HashSet<int> props)) return 0;
            return props.Count;
        }

        // Only props of the primary level count. Trader stalls and makers never serve a desire themselves; otherwise
        // the desire comes from the prop's inventory module, or from the first action that completes one.
        // Native inlines both AddInventory overloads and AddActions here.
        [Restores(DP, "TryAddProp")]
        public static void Desire_TryAddProp(DesirePropInfoData self, int a_actorId, PropActorType a_propActorType) {
            if (DesirePropInfoData.__f_m_propsToDesire(self).ContainsKey(a_actorId)) return;
            if (PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component position)) {
                GameModeData.Instance mode = SingletonManager<GameDataManager>.Instance.m_worldInstanceData;
                int level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position)).LevelIndex;
                if (GameModeData.Instance.__f_m_primaryLevelData(mode).LevelIndex != level) return;
            }
            if (DesirePropInfoData.__f_m_actorTypeToDesire(self).TryGetValue(a_propActorType, out StatType_Desire known)) {
                self.RegisterDesire(a_actorId, known);
                return;
            }
            if (a_propActorType.GetModule<TraderStallModule>() != null) return;
            if (a_propActorType.GetModule<MakerModule>() != null) return;
            ItemInventoryModule itemInventory = a_propActorType.GetModule<ItemInventoryModule>();
            if (itemInventory != null) {
                self.AddInventory(a_actorId, a_propActorType, itemInventory);
                return;
            }
            RecipeInventoryModule recipeInventory = a_propActorType.GetModule<RecipeInventoryModule>();
            if (recipeInventory != null) {
                self.AddInventory(a_actorId, a_propActorType, recipeInventory);
                return;
            }
            ActionsModule actions = a_propActorType.GetModule<ActionsModule>();
            if (actions == null) return;
            self.AddActions(a_actorId, a_propActorType, actions);
        }

        [Restores(DP, "AddInventory")]
        public static void Desire_AddItemInventory(DesirePropInfoData self, int a_actorId, PropActorType a_propActorType,
                ItemInventoryModule a_itemInventory) {
            StatType_Desire desire = a_itemInventory.GetDominantDesire();
            if (!(desire != null)) return;
            DesirePropInfoData.__f_m_actorTypeToDesire(self).Add(a_propActorType, desire);
            self.RegisterDesire(a_actorId, desire);
        }

        [Restores(DP, "AddInventory")]
        public static void Desire_AddRecipeInventory(DesirePropInfoData self, int a_actorId, PropActorType a_propActorType,
                RecipeInventoryModule a_recipeInventory) {
            StatType_Desire desire = a_recipeInventory.GetDominantDesire();
            if (!(desire != null)) return;
            DesirePropInfoData.__f_m_actorTypeToDesire(self).Add(a_propActorType, desire);
            self.RegisterDesire(a_actorId, desire);
        }

        // approx: Table<T>.m_data is private in DWC.Core.Attributes.dll (not publicized) and its Data getter is a stub
        // there, so the field native reads directly (+0x10) is read by reflection.
        static readonly FieldInfo s_applyValueTableData =
            typeof(Table<StatValueCollection.ApplyValue>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        // The first desire stat among the explicit on-complete values of the prop's actions is the prop's desire.
        [Restores(DP, "AddActions")]
        public static void Desire_AddActions(DesirePropInfoData self, int a_actorId, PropActorType a_propActorType, ActionsModule a_actions) {
            ActionsModule.ActionDefinition[] definitions = ActionsModule.__f_m_actions(a_actions);
            for (int i = 0; i < definitions.Length; i++) {
                ActionsModule.ActionDefinition definition = definitions[i];
                if (StatType_Desire.Desire.__f_m_mode(ref definition.OnCompleteDesire) != StatType_Desire.Desire.EMode.Explicit) continue;
                Table<StatValueCollection.ApplyValue> table = definition.OnCompleteDesire.ExplicitValues;
                if (table == null) throw new NullReferenceException();
                StatValueCollection.ApplyValue[] values = (StatValueCollection.ApplyValue[])s_applyValueTableData.GetValue(table); // approx: see above
                for (int j = 0; j < values.Length; j++) {
                    if (!(values[j].Stat is StatType_Desire desire)) continue;
                    DesirePropInfoData.__f_m_actorTypeToDesire(self).Add(a_propActorType, desire);
                    self.RegisterDesire(a_actorId, desire);
                    return;
                }
            }
        }

        [Restores(DP, "RegisterDesire")]
        public static void Desire_RegisterDesire(DesirePropInfoData self, int a_actorId, StatType_Desire a_desire) {
            DesirePropInfoData.__f_m_propsToDesire(self).TryAdd(a_actorId, a_desire);
            DesirePropInfoData.__f_m_desireToProps(self).TryAdd(a_desire, new HashSet<int>());
            DesirePropInfoData.__f_m_desireToProps(self)[a_desire].Add(a_actorId);
            self.OnDesirePropsChanged?.Invoke();
        }

        // ---------------- leaves outside the area (COMMON rule 4) ----------------
        // OutputSO.GetValue (ISIL OutputSO.txt): the managed output slider mapped onto OutputRange; 0 while the actor
        // is inactive (when DisableAtZero), OutputDefault while the player has not set a value.
        [Restores("Core.Actors.Managed.OutputSO", "GetValue")]
        public static int OutputSO_GetValue(OutputSO self, int a_actorId, ref OutputSO.OutputData a_data) {
            if (self.DisableAtZero) {
                ActorComponent actor = ActorComponent.Components.Get(a_actorId);
                if (!actor.IsActive) return 0;
            }
            if (!a_data.HasValue) return self.OutputDefault;
            return Mathf.FloorToInt((self.OutputRange.Max - self.OutputRange.Min) * a_data.Value + self.OutputRange.Min);
        }

        // ActorManager.GetActorsOfType<T>(ref List<Actor>) (ISIL ActorManager.txt): every actor whose type inherits T.
        [Restores("Core.Actors.ActorManager", "GetActorsOfType")]
        public static void ActorManager_GetActorsOfType<T>(ActorManager self, ref List<Actor> a_actorCache) {
            foreach (Actor actor in self.m_actors.Values) {
                if (Actor.__f_m_actorType(actor).GetType().InheritsFrom(typeof(T))) a_actorCache.Add(actor);
            }
        }
    }
}
