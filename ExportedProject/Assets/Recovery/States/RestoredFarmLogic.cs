using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Commands;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Logic.Conditions;
using Core.GameLogic.Logic.Elements;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Seeds;
using Core.Sim.Systems;
using Core.Assets;
using Core.Collectables;
using Core.Produce;
using Core.Types;
using UnityEngine;
using Core.Utils;

namespace GGT.Recovery.States {
    // Farm-plot logic: harvest / clear / replant / plant-last-seed elements and the farm conditions they use.
    // Native generic bodies are the LogicComponent instantiations (owner+0x2c = SourceActor = Owner,
    // owner+0x30 = AgentActor = Agent). "Owner" is the plot, "Agent" the farmer doing the work.
    // Native reaches the planter collection through CMD_EquipManagedItem_Planter.get_ComponentCollection() (called
    // without a receiver; it just returns PlanterModule.Component.Components), used directly here.
    public static class RestoredFarmLogic {
        const string LE = "Core.GameLogic.Logic.Elements.";

        static bool TryGetLastPlanted(out UID a_uid) {
            // LocalizationVariables.TryGet inlined: m_uidVariables.TryGetValue("LASTPLANTED").
            return LocalizationVariables.__f_m_uidVariables(LocalizationManager.Instance.m_globalVariables).TryGetValue(PlanterModule.GLOBALVAR_LASTPLANTED, out a_uid);
        }

        // Inlined UID validity test in PlantLastSeed.CanExecute (0x1812422a7): data present, two longs, both non-zero.
        static bool UidHasData(UID a_uid) {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && (ulong)data[1] > 0;
        }

        // ================================================================ GrowHarvest (0x181212130 / 0x1812131e0 / 0x180b5e870)

        [Restores(LE + "LogicElement_GrowHarvest", "CanExecute")]
        public static bool GrowHarvest_CanExecute<T>(LogicElement_GrowHarvest self, T a_owner) where T : ILogicOwner {
            if (!GrowModule.Component.Components.TryGet(a_owner.Owner, out GrowModule.Component growC)) return false;
            if (growC.NumSpawned - growC.NumHarvested <= 0) return false;
            if (!StorageModule.Component.Components.TryGet(a_owner.Agent, out StorageModule.Component storageC)) return false;
            foreach (var kv in growC.SpawnedActors) {
                GrowModule.Component.SpawnedItem item = kv.Value;
                if (item == null) continue;
                switch (item.Type) {
                    case GrowModule.Component.SpawnedItem.EType.Empty:
                    case GrowModule.Component.SpawnedItem.EType.Harvested:
                        continue;
                    case GrowModule.Component.SpawnedItem.EType.Spawned: {
                        // ActorManager.TryGetActor inlined; native dereferences the actor without a null check (NRE if missing).
                        ActorManager.Instance.m_actors.TryGetValue(item.Id, out Actor actor);
                        if (Actor.__f_m_actorType(actor) is ItemActorType itemType && storageC.CanAdd(itemType, out _, true)) return true;
                        continue;
                    }
                    case GrowModule.Component.SpawnedItem.EType.Invisible:
                        if (storageC.CanAdd(item.Item, out _, true)) return true;
                        continue;
                    default:
                        throw new System.ArgumentOutOfRangeException();
                }
            }
            return false;
        }

        [Restores(LE + "LogicElement_GrowHarvest", "Execute")]
        public static bool GrowHarvest_Execute<T>(LogicElement_GrowHarvest self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) { a_success = false; return true; }
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_owner.Owner);
            int index = self.FindFreeIndex(ref growC);
            if (index == -1) { a_success = false; return true; }

            GrowModule.Component.SpawnedItem item = growC.SpawnedActors[index];
            int itemId = item.Id;
            if (item.Type == GrowModule.Component.SpawnedItem.EType.Invisible)
                itemId = GrowSystem.SpawnItemAtNode(item.Item, ref growC, index).Id;

            FluxOp_ItemLaunch.From(itemId, a_owner.Owner, a_owner.Agent, true);
            a_success = StorageModule.Component.Add(a_owner.Agent, itemId);
            if (a_success) {
                growC.NumHarvested++;
                growC.SpawnedActors[index].SetHarvested();
                growC.Commit(true);
                GameEvent_ActorAction.Trigger("HARVEST_ITEM", a_owner.Agent, itemId, a_owner.Owner, 0);
                if (growC.GrowDef is SeedType seed) seed.OnHarvest(a_owner.Owner, a_owner.Agent);
            }
            return true;
        }

        // First spawned slot that is neither empty nor already harvested; -1 if none.
        [Restores(LE + "LogicElement_GrowHarvest", "FindFreeIndex")]
        public static int GrowHarvest_FindFreeIndex(LogicElement_GrowHarvest self, ref GrowModule.Component a_growC) {
            foreach (var kv in a_growC.SpawnedActors) {
                var type = kv.Value.Type;
                if (type == GrowModule.Component.SpawnedItem.EType.Empty || type == GrowModule.Component.SpawnedItem.EType.Harvested) continue;
                return kv.Key;
            }
            return -1;
        }

        // ================================================================ ClearGrowth (0x1811dc7d0 / 0x1811dcbd0)

        [Restores(LE + "LogicElement_ClearGrowth", "CanExecute")]
        public static bool ClearGrowth_CanExecute<T>(LogicElement_ClearGrowth self, T a_owner) where T : ILogicOwner =>
            GrowModule.Component.Components.TryGet(a_owner.Owner, out GrowModule.Component growC) && growC.State == GrowModule.Component.EState.Dead;

        // Clears a dead plant, keeping the grow def and leaving the plot Barren (ready for ReplantSeed).
        [Restores(LE + "LogicElement_ClearGrowth", "Execute")]
        public static bool ClearGrowth_Execute<T>(LogicElement_ClearGrowth self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (self.CanExecute(a_owner)) {
                GrowModule.Component.ClearGrowth(a_owner.Owner, true, GrowModule.Component.EState.Barren, true);
                a_success = true;
            } else {
                a_success = false;
            }
            return true;
        }

        // ================================================================ ReplantSeed (0x1812591c0 / 0x181259330)

        [Restores(LE + "LogicElement_ReplantSeed", "CanExecute")]
        public static bool ReplantSeed_CanExecute<T>(LogicElement_ReplantSeed self, T a_owner) where T : ILogicOwner =>
            Condition_CanReplant.Check(a_owner.Owner);

        [Restores(LE + "LogicElement_ReplantSeed", "Execute")]
        public static bool ReplantSeed_Execute<T>(LogicElement_ReplantSeed self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) { a_success = false; return true; }
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_owner.Owner);
            var old = growC.State;
            if (old != GrowModule.Component.EState.Ready) {
                growC.State = GrowModule.Component.EState.Ready;
                if (old == GrowModule.Component.EState.Empty || old == GrowModule.Component.EState.Barren)
                    growC.ChargesRemaining = growC.GrowDef.m_charges;
            }
            growC.Commit(true);
            a_success = true;
            return true;
        }

        // ================================================================ PlantLastSeed (0x181242010 / 0x181242a70)

        [Restores(LE + "LogicElement_PlantLastSeed", "CanExecute")]
        public static bool PlantLastSeed_CanExecute<T>(LogicElement_PlantLastSeed self, T a_owner) where T : ILogicOwner {
            if (!GrowModule.Component.Components.TryGet(a_owner.Owner, out GrowModule.Component growC)) return false;
            if (growC.State != GrowModule.Component.EState.Empty) return false;
            if (!PlanterModule.Component.Components.TryGet(a_owner.Owner, out PlanterModule.Component planterC)) return false;
            if (planterC.IsSlotManaged(0)) return false;
            if (!TryGetLastPlanted(out UID uid)) return false;
            if (!UidHasData(uid)) return false;
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory)) return false;
            return inventory.GetCount(uid) != 0;
        }

        // Plants the last seed the player picked into an empty plot. Does not take the seed from the inventory here.
        [Restores(LE + "LogicElement_PlantLastSeed", "Execute")]
        public static bool PlantLastSeed_Execute<T>(LogicElement_PlantLastSeed self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) { a_success = false; return true; }
            TryGetLastPlanted(out UID uid); // result ignored natively; uid stays default on a miss
            SeedType seed = AssetManager.GetAssetWithUID<SeedType>(uid);
            if (seed != null) {
                PlanterModule.Component planterC = PlanterModule.Component.Components.Get(a_owner.Owner);
                planterC.EquipItem(0, a_owner.Agent, seed);
                planterC.Commit(true);
                a_success = true;
            } else {
                a_success = false;
            }
            return true;
        }

        // ================================================================ Conditions

        [Restores("Core.GameLogic.Logic.Conditions.LogicCondition_IsPlantDead", "CreateNew")]
        public static ConditionElement LogicIsPlantDead_CreateNew(LogicCondition_IsPlantDead self) => new Condition_IsPlantDead();

        [Restores("Core.GameLogic.Logic.Conditions.LogicCondition_IsPlantDead", "EvaluateInternal")]
        public static bool LogicIsPlantDead_EvaluateInternal(LogicCondition_IsPlantDead self, int a_target) =>
            GrowModule.Component.Components.TryGetInParents(a_target, out GrowModule.Component growC, out _) && growC.State == GrowModule.Component.EState.Dead;

        [Restores("Core.Conditions.Logic.Condition_IsPlantDead", "EvaluateInternal")]
        public static bool IsPlantDead_EvaluateInternal(Condition_IsPlantDead self, int a_target, ConditionElement.StateData a_stateData) =>
            GrowModule.Component.Components.TryGetInParents(a_target, out GrowModule.Component growC, out _) && growC.State == GrowModule.Component.EState.Dead;

        [Restores("Core.Conditions.Logic.Condition_CanHarvestGrow", "EvaluateInternal")]
        public static bool CanHarvestGrow_EvaluateInternal(Condition_CanHarvestGrow self, int a_target, ConditionElement.StateData a_stateData) =>
            GrowModule.Component.Components.TryGet(a_target, out GrowModule.Component growC)
            && growC.State != GrowModule.Component.EState.Dead
            && growC.NumSpawned - growC.NumHarvested > 0;

        [Restores("Core.Conditions.Common.Condition_CanReplant", "EvaluateInternal")]
        public static bool CanReplant_EvaluateInternal(Condition_CanReplant self, ConditionElement.StateData a_stateData) =>
            Condition_CanReplant.Check(a_stateData.Owner);

        // Barren plot with no charges left whose seed is still equipped, and the player still owns that seed
        // (or infinite seeds is on).
        [Restores("Core.Conditions.Common.Condition_CanReplant", "Check")]
        public static bool CanReplant_Check(int a_ownerId) {
            if (!GrowModule.Component.Components.TryGet(a_ownerId, out GrowModule.Component growC)) return false;
            if (growC.ChargesRemaining != 0 || growC.State != GrowModule.Component.EState.Barren) return false;
            if (!(growC.GrowDef is SeedType seed)) return false;
            if (PlanterModule.Component.Components.TryGet(a_ownerId, out PlanterModule.Component planterC)
                && planterC.PlantedSeed == null) return false;
            if (DebugOptions.InfiniteSeeds) return true;
            // Native ignores TryGetData's result and dereferences the out value.
            GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            return inventory.GetCount(seed.GUID) != 0;
        }

        [Restores("Core.Conditions.Common.Condition_PlantIsEmpty", "EvaluateInternal")]
        public static bool PlantIsEmpty_EvaluateInternal(Condition_PlantIsEmpty self, ConditionElement.StateData a_stateData) =>
            Condition_PlantIsEmpty.Check(a_stateData.Owner);

        [Restores("Core.Conditions.Common.Condition_PlantIsEmpty", "Check")]
        public static bool PlantIsEmpty_Check(int a_ownerId) =>
            GrowModule.Component.Components.TryGet(a_ownerId, out GrowModule.Component growC) && growC.State == GrowModule.Component.EState.Empty;

        // ================================================================ Harvest side effects

        // Core.Seeds.SeedType::OnHarvest (0x1808e4080): a chance of bonus seeds (spawned as a collectable) and
        // m_onHarvestBonusAttempts rolls of the bonus produce. RandomChance / IntRange helpers are inlined natively;
        // the IntRange min/max swap is written back to the field as native does.
        [Restores("Core.Seeds.SeedType", "OnHarvest")]
        public static void SeedType_OnHarvest(SeedType self, int a_sourceActor, int a_agent) {
            Vector2Int seedChance = self.m_seedBonusChance;
            if (Rando.transitory.Next(0, seedChance.y) + 1 <= seedChance.x) {
                int quantity = Rando.transitory.Next(self.m_seedBonusQuantity.x, self.m_seedBonusQuantity.y);
                CollectableSystem.CreateCollectableForType(a_sourceActor, self, quantity);
            }
            if (self.m_onHarvestProduce == null) return;
            if (self.m_onHarvestBonusAttempts.Max < self.m_onHarvestBonusAttempts.Min) {
                int max = self.m_onHarvestBonusAttempts.Max;
                self.m_onHarvestBonusAttempts.Max = self.m_onHarvestBonusAttempts.Min;
                self.m_onHarvestBonusAttempts.Min = max;
            }
            int attempts = Rando.transitory.Next(self.m_onHarvestBonusAttempts.Min, self.m_onHarvestBonusAttempts.Max + 1);
            for (int i = 0; i < attempts; i++) {
                RandomChance chance = self.m_onHarvestBonusChance;
                if (Rando.transitory.Next(0, chance.Chance) + 1 <= chance.Value)
                    IProduce.SpawnProduce(self.m_onHarvestProduce, a_sourceActor, a_agent, a_agent, 1, IProduce.EProduceFlux.ItemLaunch, false);
            }
        }

        // Core.Debugging.DebugOptions::get_InfiniteSeeds (0x180bc6440), PlayerPrefBool.Value inlined.
        [Restores("Core.Debugging.DebugOptions", "get_InfiniteSeeds")]
        public static bool DebugOptions_InfiniteSeeds() => PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_infiniteSeeds());
    }
}
