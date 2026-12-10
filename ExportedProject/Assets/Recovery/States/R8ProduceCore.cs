using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Collectables;
using Core.Common;
using Core.Debugging;
using Core.GameEvents.Collections;
using Core.KeyItems;
using Core.Produce;
using Core.Sim.Systems;
using Core.Utils;
using RNG;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Produce.*: the static IProduce spawn helpers (SpawnProduce x3, DoFlux, CanSpawnProduce), ProduceBase.CanProduceAny
    // and the GetProduce / AddWeights family of the produce definitions (isil-annotated IProduce.txt, ProduceBase.txt,
    // BonusProduce.txt, WeightedGroupProduce.txt, WeightedQuantityProduce*.txt, SingleProduceBase.txt + objdis).
    public static class R8ProduceCore {
        const string IP = "Core.Produce.IProduce";

        // ---------------- IProduce statics ----------------

        [Restores(IP, "SpawnProduce", IsStatic = true)]
        public static bool SpawnProduce(ProduceBase a_produce, int a_from, int a_to, int a_agent, int a_quantity,
            IProduce.EProduceFlux a_flux, bool a_spawnAsCollectableIfPossible) {
            bool result = false;
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> produced)) {
                a_produce.GetProduce(a_agent, ref produced, a_quantity);
                foreach (IProduce produce in produced)
                    result |= IProduce.SpawnProduce(produce, a_from, a_to, a_agent, 1, a_flux, a_spawnAsCollectableIfPossible, false);
            }
            return result;
        }

        [Restores(IP, "SpawnProduce", IsStatic = true)]
        public static bool SpawnProduce(ProduceBase a_produce, int a_from, int a_to, int a_agent, int a_quantity,
            ref List<IProduce> a_output, IProduce.EProduceFlux a_flux, bool a_spawnAsCollectableIfPossible) {
            bool result = false;
            a_produce.GetProduce(a_agent, ref a_output, a_quantity);
            foreach (IProduce produce in a_output)
                result |= IProduce.SpawnProduce(produce, a_from, a_to, a_agent, 1, a_flux, a_spawnAsCollectableIfPossible, false);
            return result;
        }

        [Restores(IP, "SpawnProduce", IsStatic = true)]
        public static bool SpawnProduce(IProduce a_produce, int a_from, int a_to, int a_agent, int a_quantity,
            IProduce.EProduceFlux a_flux, bool a_spawnAsCollectableIfPossible, bool a_autoCollect) {
            if (a_produce == null) return true;
            if (a_produce is IGameContent content && content.IsHiddenContent) return true;

            if (a_produce is WeightedQuantityProduce.ProduceItem item) {
                bool result = true;
                int count = a_quantity;
                int perSpawn;
                if (item.TryGroup) {
                    perSpawn = item.Quantity;
                } else {
                    count = a_quantity * item.Quantity;
                    perSpawn = item.QuantityPerItem > 0 ? item.QuantityPerItem : 1;
                }
                for (int i = 0; i < count; i++)
                    result &= IProduce.SpawnProduce((IProduce)item.Produce, a_from, a_to, a_agent, perSpawn, a_flux,
                        a_spawnAsCollectableIfPossible, false);
                return result;
            }

            ICollectable collectable;
            if (a_produce is KeyItem keyItem) {
                if (a_spawnAsCollectableIfPossible) {
                    collectable = (ICollectable)a_produce;
                    return SpawnCollectable(collectable, a_from, a_to, a_quantity, a_autoCollect);
                }
                UID guid = keyItem.GUID;
                int added = 0;
                // Inlined GameData_Inventory<KeyItem>.IsDiscovered(T): unique key items are only added once.
                if (!keyItem.IsUnique || !GameData_Inventory_KeyItem.Instance.IsDiscovered(guid)) {
                    GameData_Inventory_KeyItem.Instance.Add(a_to, true, keyItem, 1, false);
                    added = 1;
                }
                CollectableSystem.TriggerEvent(guid, a_to, added);
                return true;
            }

            if (a_produce is ItemActorType itemType && !a_spawnAsCollectableIfPossible) {
                for (int i = 0; i < a_quantity; i++) {
                    Actor instance = ItemActorType.CreateInstance(itemType, a_from);
                    bool canSpawn = IProduce.CanSpawnProduce(a_produce, a_to, false);
                    if (a_to > 0 && canSpawn) {
                        IProduce.DoFlux(a_flux, instance.Id, a_from, a_to);
                        StorageModule.Component.Add(a_to, instance.Id);
                    } else {
                        if (a_agent <= 0) return false;
                        PositionModule.Component positionC = PositionModule.Component.Components.Get(a_agent);
                        RotationModule.Component.Components.Get(a_agent); // read and discarded natively
                        IProduce.DoFlux(a_flux, instance.Id, a_from, a_agent);
                        PositionModule.Component.ShufflePosition(instance.Id,
                            PositionModule.Component.__f_m_levelPosition(ref positionC), 0.25f, 0.5f, true);
                        RotationModule.Component.RandomiseRotation(instance.Id);
                        GameEvent_ActorAction.Trigger("PICKUP_FAILED", a_agent, instance.Id, a_agent, 0);
                    }
                }
                return true;
            }

            collectable = a_produce as ICollectable;
            if (collectable != null) return SpawnCollectable(collectable, a_from, a_to, a_quantity, a_autoCollect);

            Log.Error((object)string.Format("Anthony, Please implement SpawnProduce for {0}", a_produce.GetType()), null);
            return false;
        }

        // Shared tail of SpawnProduce for collectables (native jumps into the same block from the KeyItem branch).
        static bool SpawnCollectable(ICollectable a_collectable, int a_from, int a_to, int a_quantity, bool a_autoCollect) {
            if (!a_autoCollect)
                CollectableSystem.CreateCollectableForType(a_from, a_collectable, a_quantity);
            else
                a_collectable.Collect(a_from, a_to, a_quantity, out int _, out UID _);
            return true;
        }

        [Restores(IP, "DoFlux", IsStatic = true)]
        public static void DoFlux(IProduce.EProduceFlux a_fluxOp, int a_actorId, int a_from, int a_to) {
            switch (a_fluxOp) {
                case IProduce.EProduceFlux.None:
                    return;
                case IProduce.EProduceFlux.ItemLaunch:
                    FluxOp_ItemLaunch.From(a_actorId, a_from, a_to, false);
                    return;
                case IProduce.EProduceFlux.ItemAppear:
                    FluxSystem.DoFlux(new FluxOp_ItemAppear(0f), a_actorId, false, false);
                    return;
                default:
                    throw new ArgumentOutOfRangeException("a_fluxOp", a_fluxOp, null);
            }
        }

        [Restores(IP, "CanSpawnProduce", IsStatic = true)]
        public static bool CanSpawnProduce(IProduce a_produce, int a_targetActor, bool a_spawnAsCollectableIfPossible) {
            if (a_produce is IGameContent content && content.IsHiddenContent) return false;
            if (a_produce is ItemActorType itemType && !a_spawnAsCollectableIfPossible) {
                if (!StorageModule.Component.Components.TryGet(a_targetActor, out StorageModule.Component storageC)) return false;
                return storageC.CanAdd(itemType, out StorageModule.Component.EAddStatus _, true);
            }
            return true;
        }

        // ---------------- ProduceBase ----------------

        [Restores("Core.Produce.ProduceBase", "CanProduceAny")]
        public static bool ProduceBase_CanProduceAny(ProduceBase self, int a_targetActor, bool a_spawnAsCollectableIfPossible) {
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs)) {
                self.GetAllPotentialOutputs(a_targetActor, ref outputs);
                foreach (IProduce produce in outputs)
                    if (IProduce.CanSpawnProduce(produce, a_targetActor, a_spawnAsCollectableIfPossible)) return true;
            }
            return false;
        }

        [Restores("Core.Produce.ProduceBase", ".ctor")]
        public static void ProduceBase_Ctor(ProduceBase self) { }

        // ---------------- BonusProduce ----------------

        [Restores("Core.Produce.BonusProduce", "GetProduce")]
        public static void Bonus_GetProduce(BonusProduce self, int a_agent, ref List<IProduce> a_outputs, int a_quantity) {
            if (self.m_produce != null) self.m_produce.GetProduce(a_agent, ref a_outputs, a_quantity);
            if (self.m_bonus == null) return;
            for (int i = 0; i < a_quantity; i++) {
                // Inlined RandomChance.GetTransitoryChance.
                if (Rando.transitory.Next(0, self.m_bonusChance.Chance) + 1 > self.m_bonusChance.Value) continue;
                ProduceBase bonus = self.m_bonus;
                int quantity = self.m_bonusQuantityPerRoll.RandomInRange(Rando.transitory);
                bonus.GetProduce(a_agent, ref a_outputs, quantity);
            }
        }

        [Restores("Core.Produce.BonusProduce", "AddWeights")]
        public static void Bonus_AddWeights(BonusProduce self, int a_agent, ref WeightedOptionTable<IProduce> a_weights) {
            if (self.m_produce != null) self.m_produce.AddWeights(a_agent, ref a_weights);
        }

        [Restores("Core.Produce.BonusProduce", ".ctor")]
        public static void Bonus_Ctor(BonusProduce self) { }

        // ---------------- SingleProduceBase ----------------

        [Restores("Core.Produce.SingleProduceBase", "AddWeights")]
        public static void Single_AddWeights(SingleProduceBase self, int a_agent, ref WeightedOptionTable<IProduce> a_weights) =>
            a_weights.AddOption(self.m_produce, 1);

        [Restores("Core.Produce.SingleProduceBase", ".ctor")]
        public static void Single_Ctor(SingleProduceBase self) { }

        // ---------------- WeightedGroupProduce ----------------

        [Restores("Core.Produce.WeightedGroupProduce", "GetProduce")]
        public static void Group_GetProduce(WeightedGroupProduce self, int a_agent, ref List<IProduce> a_output, int a_quantity) {
            if (self.m_produce == null) return;
            var table = new WeightedOptionTable<IProduce>();
            self.AddWeights(a_agent, ref table);
            if (table.Options.Count > 0) IProduce.RollProduce(a_output, a_quantity, table);
        }

        // Each group's own outputs are rolled into a scratch table and re-added scaled by the group weight
        // (CeilToInt(Weight * 1000 * normalized)). The scratch table is cleared per group, not per output.
        [Restores("Core.Produce.WeightedGroupProduce", "AddWeights")]
        public static void Group_AddWeights(WeightedGroupProduce self, int a_agent, ref WeightedOptionTable<IProduce> a_weights) {
            if (self.m_produce == null) return;
            var scratch = new WeightedOptionTable<IProduce>();
            WeightedGroupProduce.Produce[] groups = self.m_produce;
            for (int i = 0; i < groups.Length; i++) {
                WeightedGroupProduce.Produce group = groups[i];
                if (group.Weight == 0) continue;
                scratch.Clear();
                ProduceBase[] outputs = group.Output;
                for (int j = 0; j < outputs.Length; j++) {
                    outputs[j].AddWeights(a_agent, ref scratch);
                    foreach (WeightedOption<IProduce> option in scratch.Options) {
                        float normalized = scratch.GetNormalized(option.Weight);
                        a_weights.AddOption(option.Option, Mathf.CeilToInt((float)(group.Weight * 1000) * normalized));
                    }
                }
            }
        }

        [Restores("Core.Produce.WeightedGroupProduce", ".ctor")]
        public static void Group_Ctor(WeightedGroupProduce self) { }

        [Restores("Core.Produce.WeightedProduceBase", ".ctor")]
        public static void WeightedBase_Ctor(WeightedProduceBase self) { }

        // ---------------- WeightedQuantityProduce ----------------

        [Restores("Core.Produce.WeightedQuantityProduce", "GetProduce")]
        public static void Quantity_GetProduce(WeightedQuantityProduce self, int a_agent, ref List<IProduce> a_output, int a_quantity) {
            if (self.m_produce == null) return;
            var table = new WeightedOptionTable<IProduce>();
            self.AddWeights(a_agent, ref table);
            if (table.Options.Count > 0) IProduce.RollProduce(a_output, a_quantity, table);
        }

        // The ProduceItem wrapper itself is the option (SpawnProduce expands it into Quantity x Produce).
        [Restores("Core.Produce.WeightedQuantityProduce", "AddWeights")]
        public static void Quantity_AddWeights(WeightedQuantityProduce self, int a_agent, ref WeightedOptionTable<IProduce> a_weights) {
            if (self.m_produce == null) return;
            WeightedQuantityProduce.ProduceItem[] items = self.m_produce;
            for (int i = 0; i < items.Length; i++) {
                WeightedQuantityProduce.ProduceItem item = items[i];
                if (item.Weight != 0 && item.Produce is IProduce)
                    a_weights.AddOption(item, item.Weight);
            }
        }

        [Restores("Core.Produce.WeightedQuantityProduce", ".ctor")]
        public static void Quantity_Ctor(WeightedQuantityProduce self) { }

        const string PI = "Core.Produce.WeightedQuantityProduce/ProduceItem";

        [Restores(PI, "get_CastProduce")]
        public static IProduce ProduceItem_get_CastProduce(WeightedQuantityProduce.ProduceItem self) => (IProduce)self.Produce;

        [Restores(PI, "get_IsHiddenContent")]
        public static bool ProduceItem_get_IsHiddenContent(WeightedQuantityProduce.ProduceItem self) =>
            self.Produce is IProduce produce && produce.IsHiddenContent;

        // Inlined IProduce.CanProduce(IProduce) on the wrapped asset.
        [Restores(PI, "CanProduce")]
        public static bool ProduceItem_CanProduce(WeightedQuantityProduce.ProduceItem self) {
            if (!(self.Produce is IProduce produce)) return false;
            if (produce is IGameContent content && content.IsHiddenContent) return false;
            return produce.CanProduce();
        }
    }
}
