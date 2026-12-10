using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Collectables;
using Core.Networking;
using Core.Serialization;
using Core.Types;
using Core.Utils;
using UnityEngine;
using MakerModule = Core.Actors.Makers.MakerModule;
using ManagedOutputModule = Core.Actors.Managed.ManagedOutputModule;
using ImportExportModule = Core.ImportExport.ImportExportModule;
using ImportDroneModule = Core.ImportExport.ImportDroneModule;
using MiniExportModule = Core.ImportExport.MiniExportModule;
using CourierClientModule = Core.Couriers.CourierClientModule;
using TraderModule = Core.Trader.TraderModule;
using TraderAreaModule = Core.Trader.TraderAreaModule;
using TraderStallModule = Core.Trader.TraderStallModule;
using StockDisplayModule = Core.Stock.StockDisplayModule;
using TreasureDisplayModule = Core.Actors.Treasure.TreasureDisplayModule;
using TreasureVariableRangeModule = Core.Actors.Treasure.TreasureVariableRangeModule;
using LootableModule = Core.Loot.LootableModule;

namespace GGT.Recovery.States {
    // Init path of the production / economy / tool actor modules (Maker, ManagedOutput, ImportExport,
    // ImportDrone, MiniExport, CourierClient, Trader*, StockDisplay, Treasure*, Lootable, Collectable,
    // Forage, AutoForager, Grow, Planter, Sprinkler, Fishing, Tool*, PipeTech, Fitout, RPSStage):
    // module .ctor/.cctor field initialisers, InitInternal (adds the module's ECS component), and the
    // IActorComponent collection plumbing of each module's Component, translated from native code.
    // Plumbing below the hand-written part is generated (same pattern as RotationModule.Component).
    public static class RestoredModulesProduction {
        // =====================================================================================
        // module constructors / static constructors
        // =====================================================================================
        [Restores("Core.Actors.Makers.MakerModule", ".ctor")]
        public static void MakerModule_Ctor(MakerModule self) {
            self.Name = "Maker";
            self.AddManageAction = true;
            self.AddStorageActions = true;
        }

        [Restores("Core.Actors.Managed.ManagedOutputModule", ".ctor")]
        public static void ManagedOutputModule_Ctor(ManagedOutputModule self) => self.Name = "Managed Output";

        [Restores("Core.ImportExport.ImportExportModule", ".ctor")]
        public static void ImportExportModule_Ctor(ImportExportModule self) => self.Name = "Import/Export Child";

        [Restores("Core.ImportExport.ImportDroneModule", ".ctor")]
        public static void ImportDroneModule_Ctor(ImportDroneModule self) => self.Name = "Import Drone";

        // MiniExportModule .ctor is a bare `ret` natively (no field initialisers): nothing to restore.

        [Restores("Core.Couriers.CourierClientModule", ".ctor")]
        public static void CourierClientModule_Ctor(CourierClientModule self) => self.Name = "Courier Client";

        [Restores("Core.Trader.TraderModule", ".ctor")]
        public static void TraderModule_Ctor(TraderModule self) => self.Name = "Trader";

        [Restores("Core.Trader.TraderAreaModule", ".ctor")]
        public static void TraderAreaModule_Ctor(TraderAreaModule self) => self.Name = "Trader Area";

        [Restores("Core.Trader.TraderStallModule", ".ctor")]
        public static void TraderStallModule_Ctor(TraderStallModule self) => self.Name = "Trader Stall";

        [Restores("Core.Stock.StockDisplayModule", ".ctor")]
        public static void StockDisplayModule_Ctor(StockDisplayModule self) => self.Name = "Stock Display";

        [Restores("Core.Actors.Treasure.TreasureDisplayModule", ".ctor")]
        public static void TreasureDisplayModule_Ctor(TreasureDisplayModule self) {
            self.Name = "Treasure Display";
            TreasureDisplayModule.__f_m_addManageAction(self) = true;
        }

        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule", ".ctor")]
        public static void TreasureVariableRangeModule_Ctor(TreasureVariableRangeModule self) {
            self.Name = "Treasure Variable";
            self.RarityCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f);
        }

        [Restores("Core.Loot.LootableModule", ".ctor")]
        public static void LootableModule_Ctor(LootableModule self) {
            self.Name = "Lootable";
            LootableModule.__f_m_addAction(self) = true;
        }

        [Restores("Core.Actors.Modules.CollectableModule", ".ctor")]
        public static void CollectableModule_Ctor(CollectableModule self) {
            self.Name = "Collectable";
            self.ExpireTime = -1;
        }

        [Restores("Core.Actors.Modules.ForageModule", ".ctor")]
        public static void ForageModule_Ctor(ForageModule self) {
            self.Name = "Forage";
            ForageModule.__f_m_addForageActions(self) = true;
            // native inlines new IntRange(1, 1); IntRange's .ctor is still a placeholder, so set the fields.
            ForageModule.__f_m_forageAttempts(self) = new IntRange { Min = 1, Max = 1 };
        }

        [Restores("Core.Actors.Modules.AutoForagerModule", ".ctor")]
        public static void AutoForagerModule_Ctor(AutoForagerModule self) => self.Name = "Auto Forager";

        [Restores("Core.Actors.Modules.GrowModule", ".ctor")]
        public static void GrowModule_Ctor(GrowModule self) => self.Name = "Grow";

        [Restores("Core.Actors.Modules.PlanterModule", ".ctor")]
        public static void PlanterModule_Ctor(PlanterModule self) => PlanterModule.__f_m_name(self) = "Planter";

        [Restores("Core.Actors.Modules.SprinklerModule", ".ctor")]
        public static void SprinklerModule_Ctor(SprinklerModule self) => self.Name = "Sprinkler";

        [Restores("Core.Actors.Modules.FishingModule", ".ctor")]
        public static void FishingModule_Ctor(FishingModule self) => self.Name = "Fishing";

        [Restores("Core.Actors.Modules.ToolModule", ".ctor")]
        public static void ToolModule_Ctor(ToolModule self) {
            self.Name = "Tool";
            self.BatteryChargeDuration = 10f;
            self.BatteryUseDuration = 10f;
        }

        [Restores("Core.Actors.Modules.ToolModule", ".cctor")]
        public static void ToolModule_Cctor() => ToolModule.DockCellOffset = new Vector3(0.5f, 0f, 0.5f);

        [Restores("Core.Actors.Modules.ToolStationModule", ".ctor")]
        public static void ToolStationModule_Ctor(ToolStationModule self) => self.Name = "Tool Station";

        [Restores("Core.Actors.Modules.ToolInteractorModule", ".ctor")]
        public static void ToolInteractorModule_Ctor(ToolInteractorModule self) => self.Name = "Tool Interactor";

        [Restores("Core.Actors.Modules.ToolInteractionModule", ".ctor")]
        public static void ToolInteractionModule_Ctor(ToolInteractionModule self) => self.Name = "Tool Interaction";

        [Restores("Core.Actors.Modules.PipeTechModule", ".ctor")]
        public static void PipeTechModule_Ctor(PipeTechModule self) {
            self.Name = "Pipe Tech";
            PipeTechModule.__f_m_maxSimPoints(self) = 32;
            PipeTechModule.__f_m_simPointIdealDistance(self) = 0.25f;
            PipeTechModule.__f_m_softAngleThreshold(self) = 35f;
            PipeTechModule.__f_m_softAngleSpeed(self) = 1f;
        }

        [Restores("Core.Actors.Modules.PipeTechModule", ".cctor")]
        public static void PipeTechModule_Cctor() {
            PipeTechModule.__f_m_runtimeMeshDict() = new Dictionary<int, Mesh>();
            PipeTechModule.__f_VERTICES_PER_POINT() = 4;
            PipeTechModule.__f_TRIANGLES_PER_POINT() = 4;
        }

        [Restores("Core.Actors.Modules.FitoutModule", ".ctor")]
        public static void FitoutModule_Ctor(FitoutModule self) => self.Name = "Fitout";

        [Restores("Core.Actors.Modules.RPSStageModule", ".ctor")]
        public static void RPSStageModule_Ctor(RPSStageModule self) => self.Name = "RPS Stage";

        [Restores("Core.Actors.Modules.RPSStageModule", ".cctor")]
        public static void RPSStageModule_Cctor() =>
            RPSStageModule.__f_s_beatLoops() = new Dictionary<int, Core.Audio.AudioManager.AudioEvent_Positional>();

        // =====================================================================================
        // InitInternal: each adds the module's component for the actor (no base call natively)
        // =====================================================================================
        [Restores("Core.Actors.Makers.MakerModule", "InitInternal")]
        public static void MakerModule_InitInternal(MakerModule self, Actor a_actor) =>
            MakerModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.Actors.Managed.ManagedOutputModule", "InitInternal")]
        public static void ManagedOutputModule_InitInternal(ManagedOutputModule self, Actor a_actor) =>
            ManagedOutputModule.Component.Components.Add(a_actor.Id, new ManagedOutputModule.Component { Source = self }, false, false);

        // Also makes sure the child actor has position, rotation and a single-cell footprint.
        [Restores("Core.ImportExport.ImportExportModule", "InitInternal")]
        public static void ImportExportModule_InitInternal(ImportExportModule self, Actor a_actor) {
            ImportExportModule.Component.Components.Add(a_actor.Id, new ImportExportModule.Component { Source = self }, false, false);
            if (!PositionModule.Component.Components.Has(a_actor.Id))
                PositionModule.Component.Components.Add(a_actor.Id, default, false, false);
            if (!RotationModule.Component.Components.Has(a_actor.Id)) {
                var rotation = new RotationModule.Component { Rotation = Quaternion.identity, LocalRotation = Quaternion.identity };
                RotationModule.Component.Components.Add(a_actor.Id, rotation, false, false);
            }
            if (!FootprintModule.Component.Components.Has(a_actor.Id)) {
                var footprint = new List<Vector2Int> { Vector2Int.zero };
                FootprintModule.Component.Components.Add(a_actor.Id, FootprintModule.Component.FromFootprint(footprint), false, false);
            }
        }

        [Restores("Core.ImportExport.ImportDroneModule", "InitInternal")]
        public static void ImportDroneModule_InitInternal(ImportDroneModule self, Actor a_actor) =>
            ImportDroneModule.Component.Components.Add(a_actor.Id, default, false, false);

        [Restores("Core.ImportExport.MiniExportModule", "InitInternal")]
        public static void MiniExportModule_InitInternal(MiniExportModule self, Actor a_actor) =>
            MiniExportModule.Component.Components.Add(a_actor.Id, new MiniExportModule.Component { Source = self }, false, false);

        [Restores("Core.Couriers.CourierClientModule", "InitInternal")]
        public static void CourierClientModule_InitInternal(CourierClientModule self, Actor a_actor) =>
            CourierClientModule.Component.Components.Add(a_actor.Id, new CourierClientModule.Component { Source = self }, false, false);

        [Restores("Core.Trader.TraderModule", "InitInternal")]
        public static void TraderModule_InitInternal(TraderModule self, Actor a_actor) =>
            TraderModule.Component.Components.Add(a_actor.Id, new TraderModule.Component { Source = self }, false, false);

        [Restores("Core.Trader.TraderAreaModule", "InitInternal")]
        public static void TraderAreaModule_InitInternal(TraderAreaModule self, Actor a_actor) =>
            TraderAreaModule.Component.Components.Add(a_actor.Id, new TraderAreaModule.Component { Source = self }, false, false);

        [Restores("Core.Trader.TraderStallModule", "InitInternal")]
        public static void TraderStallModule_InitInternal(TraderStallModule self, Actor a_actor) =>
            TraderStallModule.Component.Components.Add(a_actor.Id, new TraderStallModule.Component { Source = self }, false, false);

        [Restores("Core.Stock.StockDisplayModule", "InitInternal")]
        public static void StockDisplayModule_InitInternal(StockDisplayModule self, Actor a_actor) =>
            StockDisplayModule.Component.Components.Add(a_actor.Id, new StockDisplayModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Treasure.TreasureDisplayModule", "InitInternal")]
        public static void TreasureDisplayModule_InitInternal(TreasureDisplayModule self, Actor a_actor) {
            var component = new TreasureDisplayModule.Component { Source = self };
            component.Init();
            TreasureDisplayModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Treasure.TreasureDisplayModule", "OnDestroyedInternal")]
        public static void TreasureDisplayModule_OnDestroyedInternal(TreasureDisplayModule self, Actor a_actor) =>
            TreasureDisplayModule.Component.ReleaseAllTreasure(a_actor.Id);

        // Size is rolled from the actor id as seed, so it is stable per actor.
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule", "InitInternal")]
        public static void TreasureVariableRangeModule_InitInternal(TreasureVariableRangeModule self, Actor a_actor) {
            int size = TreasureVariableRangeModule.GetSize(a_actor.Id, self.Range, self.RarityCurve);
            var component = new TreasureVariableRangeModule.Component { Source = self, Size = size };
            TreasureVariableRangeModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule", "GetSize")]
        public static int TreasureVariableRangeModule_GetSize(int a_seed, IntRange a_sizeRange, AnimationCurve a_curve) {
            Rando rando = Rando.transitory;
            rando.Reinitialise(a_seed);   // native inlines the reseed (baseSeed, x = seed * 0xD523648A, y/z/w constants)
            return a_sizeRange.RandomInRange(rando, a_curve);
        }

        [Restores("Core.Loot.LootableModule", "InitInternal")]
        public static void LootableModule_InitInternal(LootableModule self, Actor a_actor) =>
            LootableModule.Component.Components.Add(a_actor.Id, new LootableModule.Component { Source = self }, false, false);

        // With an override item the component starts with that item; native copies the adjacent
        // OverrideQuantity/ExpireTime pair straight into Quantity/SpawnTime (one 8-byte move).
        [Restores("Core.Actors.Modules.CollectableModule", "InitInternal")]
        public static void CollectableModule_InitInternal(CollectableModule self, Actor a_actor) {
            var component = new CollectableModule.Component { Source = self };
            if (self.OverrideItem != null) {
                component.Item = self.OverrideItem as ICollectable;
                component.Quantity = self.OverrideQuantity;
                component.SpawnTime = self.ExpireTime;
            }
            CollectableModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.ForageModule", "InitInternal")]
        public static void ForageModule_InitInternal(ForageModule self, Actor a_actor) {
            var component = new ForageModule.Component { Source = self };
            component.Replenish();
            ForageModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.AutoForagerModule", "InitInternal")]
        public static void AutoForagerModule_InitInternal(AutoForagerModule self, Actor a_actor) =>
            AutoForagerModule.Component.Components.Add(a_actor.Id, new AutoForagerModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.GrowModule", "InitInternal")]
        public static void GrowModule_InitInternal(GrowModule self, Actor a_actor) =>
            GrowModule.Component.Components.Add(a_actor.Id, new GrowModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.PlanterModule", "InitInternal")]
        public static void PlanterModule_InitInternal(PlanterModule self, Actor a_actor) =>
            PlanterModule.Component.Components.Add(a_actor.Id, new PlanterModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.SprinklerModule", "InitInternal")]
        public static void SprinklerModule_InitInternal(SprinklerModule self, Actor a_actor) =>
            SprinklerModule.Component.Components.Add(a_actor.Id, new SprinklerModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.FishingModule", "InitInternal")]
        public static void FishingModule_InitInternal(FishingModule self, Actor a_actor) =>
            FishingModule.Component.Components.Add(a_actor.Id, new FishingModule.Component { Source = self }, false, false);

        // Tools start with a full battery reading (progress 1) in the FULL battery state.
        [Restores("Core.Actors.Modules.ToolModule", "InitInternal")]
        public static void ToolModule_InitInternal(ToolModule self, Actor a_actor) {
            var component = new ToolModule.Component {
                Source = self,
                BatteryProgress = 1f,
                BatteryState = ToolModule.BatteryState.FULL,
            };
            ToolModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.ToolStationModule", "InitInternal")]
        public static void ToolStationModule_InitInternal(ToolStationModule self, Actor a_actor) =>
            ToolStationModule.Component.Components.Add(a_actor.Id, new ToolStationModule.Component { Source = self }, false, false);

        // Component.ToolPermissions is left null natively (the module's list is not copied here).
        [Restores("Core.Actors.Modules.ToolInteractorModule", "InitInternal")]
        public static void ToolInteractorModule_InitInternal(ToolInteractorModule self, Actor a_actor) =>
            ToolInteractorModule.Component.Components.Add(a_actor.Id, new ToolInteractorModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.ToolInteractionModule", "InitInternal")]
        public static void ToolInteractionModule_InitInternal(ToolInteractionModule self, Actor a_actor) =>
            ToolInteractionModule.Component.Components.Add(a_actor.Id, new ToolInteractionModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.PipeTechModule", "InitInternal")]
        public static void PipeTechModule_InitInternal(PipeTechModule self, Actor a_actor) {
            var component = default(PipeTechModule.Component);
            component.InitPipeTechComponent(self);
            PipeTechModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        [Restores("Core.Actors.Modules.FitoutModule", "InitInternal")]
        public static void FitoutModule_InitInternal(FitoutModule self, Actor a_actor) =>
            FitoutModule.Component.Components.Add(a_actor.Id, new FitoutModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.RPSStageModule", "InitInternal")]
        public static void RPSStageModule_InitInternal(RPSStageModule self, Actor a_actor) =>
            RPSStageModule.Component.Components.Add(a_actor.Id, new RPSStageModule.Component { Source = self }, false, false);

        [Restores("Core.Actors.Modules.RPSStageModule", "OnDestroyedInternal")]
        public static void RPSStageModule_OnDestroyedInternal(RPSStageModule self, Actor a_actor) => self.DisableBeatLoop(a_actor.Id);

        // =====================================================================================
        // small component helpers InitInternal relies on
        // =====================================================================================
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Init")]
        public static void TreasureDisplay_Component_Init(ref TreasureDisplayModule.Component self) =>
            TreasureDisplayModule.Component.__f_m_managedSlots(ref self) = new Dictionary<int, int>();

        // Rolls the forage attempts and the collection time from the transitory rando.
        [Restores("Core.Actors.Modules.ForageModule/Component", "Replenish")]
        public static void Forage_Component_Replenish(ref ForageModule.Component self) {
            IntRange attempts = ForageModule.__f_m_forageAttempts(self.Source);
            self.Total = Rando.transitory.Next(attempts.Min, attempts.Max);
            self.CollectTime = Rando.transitory.Next(ForageModule.__f_m_minCollectionTime(self.Source), ForageModule.__f_m_maxCollectionTime(self.Source));
        }

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "InitPipeTechComponent")]
        public static void PipeTech_Component_InitPipeTechComponent(ref PipeTechModule.Component self, PipeTechModule a_parentModule) {
            PipeTechModule.Component.__f_m_parentModule(ref self) = a_parentModule;
            PipeTechModule.Component.__f_m_anchorActorAttachID(ref self) = -1;
            PipeTechModule.Component.__f_m_simPoints(ref self) = new PipeTechModule.Component.SimPoint[PipeTechModule.__f_m_maxSimPoints(a_parentModule)];
            PipeTechModule.Component.__f_m_simPointCount(ref self) = 0;
            float feederMinDist = PipeTechModule.__f_m_simPointIdealDistance(a_parentModule) * 2f;
            PipeTechModule.Component.__bf_feederMinDist(ref self) = feederMinDist;
            PipeTechModule.Component.__bf_SqFeederMinDist(ref self) = feederMinDist * feederMinDist;
            float optimiseMinDist = feederMinDist * 0.25f;
            PipeTechModule.Component.__bf_SqOptimiseMinDist(ref self) = optimiseMinDist * optimiseMinDist;
        }

        [Restores("Core.Actors.Modules.PipeTechModule/Component", ".cctor")]
        public static void PipeTech_Component_Cctor() {
            var collection = new ComponentCollection<PipeTechModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            PipeTechModule.Component.Components = collection;
            PipeTechModule.Component.__f_s_GravityConst() = Vector3.down * 9.81f;
        }

        [Restores("Core.Couriers.CourierClientModule/Component", "SetDefaultValues")]
        public static void CourierClient_Component_SetDefaultValues(ref CourierClientModule.Component self) =>
            self.ActiveOrders = new List<Core.Couriers.CourierOrder>();

        // Battery state from progress: <=0 EMPTY, <0.4 LOW, <0.95 MID, else FULL.
        [Restores("Core.Actors.Modules.ToolModule/Component", "SetDefaultValues")]
        public static void Tool_Component_SetDefaultValues(ref ToolModule.Component self) {
            float progress = self.BatteryProgress;
            if (progress <= 0f) self.BatteryState = ToolModule.BatteryState.EMPTY;
            else if (progress < 0.4f) self.BatteryState = ToolModule.BatteryState.LOW;
            else self.BatteryState = progress < 0.95f ? ToolModule.BatteryState.MID : ToolModule.BatteryState.FULL;
        }

        // =====================================================================================
        // generated: Component collection plumbing + module get_Components
        // =====================================================================================
        // ---- MakerModule.Component ----
        [Restores("Core.Actors.Makers.MakerModule/Component", ".cctor")]
        public static void MakerModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Makers.MakerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Makers.MakerModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Makers.MakerModule/Component", "get_SystemType")]
        public static Type MakerModule_C_SystemType(ref global::Core.Actors.Makers.MakerModule.Component self) => typeof(global::Core.Actors.Makers.MakerModule.Component);
        [Restores("Core.Actors.Makers.MakerModule/Component", "TryGet")]
        public static bool MakerModule_C_TryGet(ref global::Core.Actors.Makers.MakerModule.Component self, int a_actorId) => global::Core.Actors.Makers.MakerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Makers.MakerModule/Component", "Remove")]
        public static void MakerModule_C_Remove(ref global::Core.Actors.Makers.MakerModule.Component self, int a_actorId) => global::Core.Actors.Makers.MakerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Makers.MakerModule/Component", "Add")]
        public static void MakerModule_C_Add(ref global::Core.Actors.Makers.MakerModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Makers.MakerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Makers.MakerModule/Component", "Commit")]
        public static void MakerModule_C_Commit(ref global::Core.Actors.Makers.MakerModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Makers.MakerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Makers.MakerModule/Component", "TryGetInChildren")]
        public static bool MakerModule_C_TryGetInChildren(ref global::Core.Actors.Makers.MakerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Makers.MakerModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Makers.MakerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Makers.MakerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> MakerModule_C_GetComponentsCopy(ref global::Core.Actors.Makers.MakerModule.Component self) => ComponentCollection<global::Core.Actors.Makers.MakerModule.Component>.GetComponentsCopy(global::Core.Actors.Makers.MakerModule.Component.Components);
        [Restores("Core.Actors.Makers.MakerModule/Component", "WriteComponents")]
        public static void MakerModule_C_WriteComponents(ref global::Core.Actors.Makers.MakerModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Makers.MakerModule.Component>.WriteComponents(global::Core.Actors.Makers.MakerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Makers.MakerModule/Component", "SetComponents")]
        public static void MakerModule_C_SetComponents(ref global::Core.Actors.Makers.MakerModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Makers.MakerModule.Component>.SetComponents(global::Core.Actors.Makers.MakerModule.Component.Components, a_components);
        [Restores("Core.Actors.Makers.MakerModule/Component", "ClearComponents")]
        public static void MakerModule_C_ClearComponents(ref global::Core.Actors.Makers.MakerModule.Component self) => global::Core.Actors.Makers.MakerModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Makers.MakerModule/Component", "Dispose")]
        public static void MakerModule_C_Dispose(ref global::Core.Actors.Makers.MakerModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Makers.MakerModule/Component", "Serialize")]
        public static void MakerModule_C_Serialize(ref global::Core.Actors.Makers.MakerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Makers.MakerModule/Component", "SetDefaultValues")]
        public static void MakerModule_C_SetDefaultValues(ref global::Core.Actors.Makers.MakerModule.Component self) { }
        // native has no override: IActorComponent's default body returns true (compat stub returned false)
        [Restores("Core.Actors.Makers.MakerModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool MakerModule_C_IsValidComponent(ref global::Core.Actors.Makers.MakerModule.Component self) => true;

        [Restores("Core.Actors.Makers.MakerModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Makers.MakerModule.Component> MakerModule_Components() => global::Core.Actors.Makers.MakerModule.Component.Components;

        // ---- ManagedOutputModule.Component ----
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", ".cctor")]
        public static void ManagedOutputModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Managed.ManagedOutputModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Managed.ManagedOutputModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "get_SystemType")]
        public static Type ManagedOutputModule_C_SystemType(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) => typeof(global::Core.Actors.Managed.ManagedOutputModule.Component);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "TryGet")]
        public static bool ManagedOutputModule_C_TryGet(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, int a_actorId) => global::Core.Actors.Managed.ManagedOutputModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "Remove")]
        public static void ManagedOutputModule_C_Remove(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, int a_actorId) => global::Core.Actors.Managed.ManagedOutputModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "Add")]
        public static void ManagedOutputModule_C_Add(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Managed.ManagedOutputModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "Commit")]
        public static void ManagedOutputModule_C_Commit(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Managed.ManagedOutputModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "TryGetInChildren")]
        public static bool ManagedOutputModule_C_TryGetInChildren(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Managed.ManagedOutputModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Managed.ManagedOutputModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ManagedOutputModule_C_GetComponentsCopy(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) => ComponentCollection<global::Core.Actors.Managed.ManagedOutputModule.Component>.GetComponentsCopy(global::Core.Actors.Managed.ManagedOutputModule.Component.Components);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "WriteComponents")]
        public static void ManagedOutputModule_C_WriteComponents(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Managed.ManagedOutputModule.Component>.WriteComponents(global::Core.Actors.Managed.ManagedOutputModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "SetComponents")]
        public static void ManagedOutputModule_C_SetComponents(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Managed.ManagedOutputModule.Component>.SetComponents(global::Core.Actors.Managed.ManagedOutputModule.Component.Components, a_components);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "ClearComponents")]
        public static void ManagedOutputModule_C_ClearComponents(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) => global::Core.Actors.Managed.ManagedOutputModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "Dispose")]
        public static void ManagedOutputModule_C_Dispose(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "Serialize")]
        public static void ManagedOutputModule_C_Serialize(ref global::Core.Actors.Managed.ManagedOutputModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "SetDefaultValues")]
        public static void ManagedOutputModule_C_SetDefaultValues(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) { }
        [Restores("Core.Actors.Managed.ManagedOutputModule/Component", "IsValidComponent")]
        public static bool ManagedOutputModule_C_IsValidComponent(ref global::Core.Actors.Managed.ManagedOutputModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Managed.ManagedOutputModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Managed.ManagedOutputModule.Component> ManagedOutputModule_Components() => global::Core.Actors.Managed.ManagedOutputModule.Component.Components;

        // ---- ImportExportModule.Component ----
        [Restores("Core.ImportExport.ImportExportModule/Component", ".cctor")]
        public static void ImportExportModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.ImportExport.ImportExportModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.ImportExport.ImportExportModule.Component.Components = collection;
        }
        [Restores("Core.ImportExport.ImportExportModule/Component", "get_SystemType")]
        public static Type ImportExportModule_C_SystemType(ref global::Core.ImportExport.ImportExportModule.Component self) => typeof(global::Core.ImportExport.ImportExportModule.Component);
        [Restores("Core.ImportExport.ImportExportModule/Component", "TryGet")]
        public static bool ImportExportModule_C_TryGet(ref global::Core.ImportExport.ImportExportModule.Component self, int a_actorId) => global::Core.ImportExport.ImportExportModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.ImportExport.ImportExportModule/Component", "Remove")]
        public static void ImportExportModule_C_Remove(ref global::Core.ImportExport.ImportExportModule.Component self, int a_actorId) => global::Core.ImportExport.ImportExportModule.Component.Components.Remove(a_actorId);
        [Restores("Core.ImportExport.ImportExportModule/Component", "Add")]
        public static void ImportExportModule_C_Add(ref global::Core.ImportExport.ImportExportModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.ImportExport.ImportExportModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.ImportExport.ImportExportModule/Component", "Commit")]
        public static void ImportExportModule_C_Commit(ref global::Core.ImportExport.ImportExportModule.Component self, bool a_triggerChangeEvent) => global::Core.ImportExport.ImportExportModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.ImportExport.ImportExportModule/Component", "TryGetInChildren")]
        public static bool ImportExportModule_C_TryGetInChildren(ref global::Core.ImportExport.ImportExportModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.ImportExport.ImportExportModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.ImportExport.ImportExportModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.ImportExport.ImportExportModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ImportExportModule_C_GetComponentsCopy(ref global::Core.ImportExport.ImportExportModule.Component self) => ComponentCollection<global::Core.ImportExport.ImportExportModule.Component>.GetComponentsCopy(global::Core.ImportExport.ImportExportModule.Component.Components);
        [Restores("Core.ImportExport.ImportExportModule/Component", "WriteComponents")]
        public static void ImportExportModule_C_WriteComponents(ref global::Core.ImportExport.ImportExportModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.ImportExport.ImportExportModule.Component>.WriteComponents(global::Core.ImportExport.ImportExportModule.Component.Components, a_serializer, a_version);
        [Restores("Core.ImportExport.ImportExportModule/Component", "SetComponents")]
        public static void ImportExportModule_C_SetComponents(ref global::Core.ImportExport.ImportExportModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.ImportExport.ImportExportModule.Component>.SetComponents(global::Core.ImportExport.ImportExportModule.Component.Components, a_components);
        [Restores("Core.ImportExport.ImportExportModule/Component", "ClearComponents")]
        public static void ImportExportModule_C_ClearComponents(ref global::Core.ImportExport.ImportExportModule.Component self) => global::Core.ImportExport.ImportExportModule.Component.Components.ClearComponents();
        [Restores("Core.ImportExport.ImportExportModule/Component", "Dispose")]
        public static void ImportExportModule_C_Dispose(ref global::Core.ImportExport.ImportExportModule.Component self) => self.Commit(true);
        [Restores("Core.ImportExport.ImportExportModule/Component", "Serialize")]
        public static void ImportExportModule_C_Serialize(ref global::Core.ImportExport.ImportExportModule.Component self, Serializer a_serializer) { }
        [Restores("Core.ImportExport.ImportExportModule/Component", "SetDefaultValues")]
        public static void ImportExportModule_C_SetDefaultValues(ref global::Core.ImportExport.ImportExportModule.Component self) { }
        [Restores("Core.ImportExport.ImportExportModule/Component", "IsValidComponent")]
        public static bool ImportExportModule_C_IsValidComponent(ref global::Core.ImportExport.ImportExportModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.ImportExport.ImportExportModule", "get_Components")]
        public static ComponentCollection<global::Core.ImportExport.ImportExportModule.Component> ImportExportModule_Components() => global::Core.ImportExport.ImportExportModule.Component.Components;

        // ---- ImportDroneModule.Component ----
        [Restores("Core.ImportExport.ImportDroneModule/Component", ".cctor")]
        public static void ImportDroneModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.ImportExport.ImportDroneModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.ImportExport.ImportDroneModule.Component.Components = collection;
        }
        [Restores("Core.ImportExport.ImportDroneModule/Component", "get_SystemType")]
        public static Type ImportDroneModule_C_SystemType(ref global::Core.ImportExport.ImportDroneModule.Component self) => typeof(global::Core.ImportExport.ImportDroneModule.Component);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "TryGet")]
        public static bool ImportDroneModule_C_TryGet(ref global::Core.ImportExport.ImportDroneModule.Component self, int a_actorId) => global::Core.ImportExport.ImportDroneModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Remove")]
        public static void ImportDroneModule_C_Remove(ref global::Core.ImportExport.ImportDroneModule.Component self, int a_actorId) => global::Core.ImportExport.ImportDroneModule.Component.Components.Remove(a_actorId);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Add")]
        public static void ImportDroneModule_C_Add(ref global::Core.ImportExport.ImportDroneModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.ImportExport.ImportDroneModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Commit")]
        public static void ImportDroneModule_C_Commit(ref global::Core.ImportExport.ImportDroneModule.Component self, bool a_triggerChangeEvent) => global::Core.ImportExport.ImportDroneModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "TryGetInChildren")]
        public static bool ImportDroneModule_C_TryGetInChildren(ref global::Core.ImportExport.ImportDroneModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.ImportExport.ImportDroneModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.ImportExport.ImportDroneModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.ImportExport.ImportDroneModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ImportDroneModule_C_GetComponentsCopy(ref global::Core.ImportExport.ImportDroneModule.Component self) => ComponentCollection<global::Core.ImportExport.ImportDroneModule.Component>.GetComponentsCopy(global::Core.ImportExport.ImportDroneModule.Component.Components);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "WriteComponents")]
        public static void ImportDroneModule_C_WriteComponents(ref global::Core.ImportExport.ImportDroneModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.ImportExport.ImportDroneModule.Component>.WriteComponents(global::Core.ImportExport.ImportDroneModule.Component.Components, a_serializer, a_version);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "SetComponents")]
        public static void ImportDroneModule_C_SetComponents(ref global::Core.ImportExport.ImportDroneModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.ImportExport.ImportDroneModule.Component>.SetComponents(global::Core.ImportExport.ImportDroneModule.Component.Components, a_components);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "ClearComponents")]
        public static void ImportDroneModule_C_ClearComponents(ref global::Core.ImportExport.ImportDroneModule.Component self) => global::Core.ImportExport.ImportDroneModule.Component.Components.ClearComponents();
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Dispose")]
        public static void ImportDroneModule_C_Dispose(ref global::Core.ImportExport.ImportDroneModule.Component self) => self.Commit(true);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Serialize")]
        public static void ImportDroneModule_C_Serialize(ref global::Core.ImportExport.ImportDroneModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.ImportExport.ImportDroneModule/Component", "SetDefaultValues")]
        public static void ImportDroneModule_C_SetDefaultValues(ref global::Core.ImportExport.ImportDroneModule.Component self) { }
        // native has no override: IActorComponent's default body returns true (compat stub returned false)
        [Restores("Core.ImportExport.ImportDroneModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool ImportDroneModule_C_IsValidComponent(ref global::Core.ImportExport.ImportDroneModule.Component self) => true;

        [Restores("Core.ImportExport.ImportDroneModule", "get_Components")]
        public static ComponentCollection<global::Core.ImportExport.ImportDroneModule.Component> ImportDroneModule_Components() => global::Core.ImportExport.ImportDroneModule.Component.Components;

        // ---- MiniExportModule.Component ----
        [Restores("Core.ImportExport.MiniExportModule/Component", ".cctor")]
        public static void MiniExportModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.ImportExport.MiniExportModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.ImportExport.MiniExportModule.Component.Components = collection;
        }
        [Restores("Core.ImportExport.MiniExportModule/Component", "get_SystemType")]
        public static Type MiniExportModule_C_SystemType(ref global::Core.ImportExport.MiniExportModule.Component self) => typeof(global::Core.ImportExport.MiniExportModule.Component);
        [Restores("Core.ImportExport.MiniExportModule/Component", "TryGet")]
        public static bool MiniExportModule_C_TryGet(ref global::Core.ImportExport.MiniExportModule.Component self, int a_actorId) => global::Core.ImportExport.MiniExportModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.ImportExport.MiniExportModule/Component", "Remove")]
        public static void MiniExportModule_C_Remove(ref global::Core.ImportExport.MiniExportModule.Component self, int a_actorId) => global::Core.ImportExport.MiniExportModule.Component.Components.Remove(a_actorId);
        [Restores("Core.ImportExport.MiniExportModule/Component", "Add")]
        public static void MiniExportModule_C_Add(ref global::Core.ImportExport.MiniExportModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.ImportExport.MiniExportModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.ImportExport.MiniExportModule/Component", "Commit")]
        public static void MiniExportModule_C_Commit(ref global::Core.ImportExport.MiniExportModule.Component self, bool a_triggerChangeEvent) => global::Core.ImportExport.MiniExportModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.ImportExport.MiniExportModule/Component", "TryGetInChildren")]
        public static bool MiniExportModule_C_TryGetInChildren(ref global::Core.ImportExport.MiniExportModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.ImportExport.MiniExportModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.ImportExport.MiniExportModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.ImportExport.MiniExportModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> MiniExportModule_C_GetComponentsCopy(ref global::Core.ImportExport.MiniExportModule.Component self) => ComponentCollection<global::Core.ImportExport.MiniExportModule.Component>.GetComponentsCopy(global::Core.ImportExport.MiniExportModule.Component.Components);
        [Restores("Core.ImportExport.MiniExportModule/Component", "WriteComponents")]
        public static void MiniExportModule_C_WriteComponents(ref global::Core.ImportExport.MiniExportModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.ImportExport.MiniExportModule.Component>.WriteComponents(global::Core.ImportExport.MiniExportModule.Component.Components, a_serializer, a_version);
        [Restores("Core.ImportExport.MiniExportModule/Component", "SetComponents")]
        public static void MiniExportModule_C_SetComponents(ref global::Core.ImportExport.MiniExportModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.ImportExport.MiniExportModule.Component>.SetComponents(global::Core.ImportExport.MiniExportModule.Component.Components, a_components);
        [Restores("Core.ImportExport.MiniExportModule/Component", "ClearComponents")]
        public static void MiniExportModule_C_ClearComponents(ref global::Core.ImportExport.MiniExportModule.Component self) => global::Core.ImportExport.MiniExportModule.Component.Components.ClearComponents();
        [Restores("Core.ImportExport.MiniExportModule/Component", "Dispose")]
        public static void MiniExportModule_C_Dispose(ref global::Core.ImportExport.MiniExportModule.Component self) => self.Commit(true);
        [Restores("Core.ImportExport.MiniExportModule/Component", "Serialize")]
        public static void MiniExportModule_C_Serialize(ref global::Core.ImportExport.MiniExportModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.ImportExport.MiniExportModule/Component", "SetDefaultValues")]
        public static void MiniExportModule_C_SetDefaultValues(ref global::Core.ImportExport.MiniExportModule.Component self) { }
        [Restores("Core.ImportExport.MiniExportModule/Component", "IsValidComponent")]
        public static bool MiniExportModule_C_IsValidComponent(ref global::Core.ImportExport.MiniExportModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.ImportExport.MiniExportModule", "get_Components")]
        public static ComponentCollection<global::Core.ImportExport.MiniExportModule.Component> MiniExportModule_Components() => global::Core.ImportExport.MiniExportModule.Component.Components;

        // ---- CourierClientModule.Component ----
        [Restores("Core.Couriers.CourierClientModule/Component", ".cctor")]
        public static void CourierClientModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Couriers.CourierClientModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Couriers.CourierClientModule.Component.Components = collection;
        }
        [Restores("Core.Couriers.CourierClientModule/Component", "get_SystemType")]
        public static Type CourierClientModule_C_SystemType(ref global::Core.Couriers.CourierClientModule.Component self) => typeof(global::Core.Couriers.CourierClientModule.Component);
        [Restores("Core.Couriers.CourierClientModule/Component", "TryGet")]
        public static bool CourierClientModule_C_TryGet(ref global::Core.Couriers.CourierClientModule.Component self, int a_actorId) => global::Core.Couriers.CourierClientModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Couriers.CourierClientModule/Component", "Remove")]
        public static void CourierClientModule_C_Remove(ref global::Core.Couriers.CourierClientModule.Component self, int a_actorId) => global::Core.Couriers.CourierClientModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Couriers.CourierClientModule/Component", "Add")]
        public static void CourierClientModule_C_Add(ref global::Core.Couriers.CourierClientModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Couriers.CourierClientModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Couriers.CourierClientModule/Component", "Commit")]
        public static void CourierClientModule_C_Commit(ref global::Core.Couriers.CourierClientModule.Component self, bool a_triggerChangeEvent) => global::Core.Couriers.CourierClientModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Couriers.CourierClientModule/Component", "TryGetInChildren")]
        public static bool CourierClientModule_C_TryGetInChildren(ref global::Core.Couriers.CourierClientModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Couriers.CourierClientModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Couriers.CourierClientModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Couriers.CourierClientModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> CourierClientModule_C_GetComponentsCopy(ref global::Core.Couriers.CourierClientModule.Component self) => ComponentCollection<global::Core.Couriers.CourierClientModule.Component>.GetComponentsCopy(global::Core.Couriers.CourierClientModule.Component.Components);
        [Restores("Core.Couriers.CourierClientModule/Component", "WriteComponents")]
        public static void CourierClientModule_C_WriteComponents(ref global::Core.Couriers.CourierClientModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Couriers.CourierClientModule.Component>.WriteComponents(global::Core.Couriers.CourierClientModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Couriers.CourierClientModule/Component", "SetComponents")]
        public static void CourierClientModule_C_SetComponents(ref global::Core.Couriers.CourierClientModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Couriers.CourierClientModule.Component>.SetComponents(global::Core.Couriers.CourierClientModule.Component.Components, a_components);
        [Restores("Core.Couriers.CourierClientModule/Component", "ClearComponents")]
        public static void CourierClientModule_C_ClearComponents(ref global::Core.Couriers.CourierClientModule.Component self) => global::Core.Couriers.CourierClientModule.Component.Components.ClearComponents();
        [Restores("Core.Couriers.CourierClientModule/Component", "Dispose")]
        public static void CourierClientModule_C_Dispose(ref global::Core.Couriers.CourierClientModule.Component self) => self.Commit(true);
        [Restores("Core.Couriers.CourierClientModule/Component", "Serialize")]
        public static void CourierClientModule_C_Serialize(ref global::Core.Couriers.CourierClientModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Couriers.CourierClientModule/Component", "IsValidComponent")]
        public static bool CourierClientModule_C_IsValidComponent(ref global::Core.Couriers.CourierClientModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Couriers.CourierClientModule", "get_Components")]
        public static ComponentCollection<global::Core.Couriers.CourierClientModule.Component> CourierClientModule_Components() => global::Core.Couriers.CourierClientModule.Component.Components;

        // ---- TraderModule.Component ----
        [Restores("Core.Trader.TraderModule/Component", ".cctor")]
        public static void TraderModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Trader.TraderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Trader.TraderModule.Component.Components = collection;
        }
        [Restores("Core.Trader.TraderModule/Component", "get_SystemType")]
        public static Type TraderModule_C_SystemType(ref global::Core.Trader.TraderModule.Component self) => typeof(global::Core.Trader.TraderModule.Component);
        [Restores("Core.Trader.TraderModule/Component", "TryGet")]
        public static bool TraderModule_C_TryGet(ref global::Core.Trader.TraderModule.Component self, int a_actorId) => global::Core.Trader.TraderModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Trader.TraderModule/Component", "Remove")]
        public static void TraderModule_C_Remove(ref global::Core.Trader.TraderModule.Component self, int a_actorId) => global::Core.Trader.TraderModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Trader.TraderModule/Component", "Add")]
        public static void TraderModule_C_Add(ref global::Core.Trader.TraderModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Trader.TraderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Trader.TraderModule/Component", "Commit")]
        public static void TraderModule_C_Commit(ref global::Core.Trader.TraderModule.Component self, bool a_triggerChangeEvent) => global::Core.Trader.TraderModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Trader.TraderModule/Component", "TryGetInChildren")]
        public static bool TraderModule_C_TryGetInChildren(ref global::Core.Trader.TraderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Trader.TraderModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Trader.TraderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Trader.TraderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TraderModule_C_GetComponentsCopy(ref global::Core.Trader.TraderModule.Component self) => ComponentCollection<global::Core.Trader.TraderModule.Component>.GetComponentsCopy(global::Core.Trader.TraderModule.Component.Components);
        [Restores("Core.Trader.TraderModule/Component", "WriteComponents")]
        public static void TraderModule_C_WriteComponents(ref global::Core.Trader.TraderModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Trader.TraderModule.Component>.WriteComponents(global::Core.Trader.TraderModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Trader.TraderModule/Component", "SetComponents")]
        public static void TraderModule_C_SetComponents(ref global::Core.Trader.TraderModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Trader.TraderModule.Component>.SetComponents(global::Core.Trader.TraderModule.Component.Components, a_components);
        [Restores("Core.Trader.TraderModule/Component", "ClearComponents")]
        public static void TraderModule_C_ClearComponents(ref global::Core.Trader.TraderModule.Component self) => global::Core.Trader.TraderModule.Component.Components.ClearComponents();
        [Restores("Core.Trader.TraderModule/Component", "Dispose")]
        public static void TraderModule_C_Dispose(ref global::Core.Trader.TraderModule.Component self) => self.Commit(true);
        [Restores("Core.Trader.TraderModule/Component", "Serialize")]
        public static void TraderModule_C_Serialize(ref global::Core.Trader.TraderModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Trader.TraderModule/Component", "SetDefaultValues")]
        public static void TraderModule_C_SetDefaultValues(ref global::Core.Trader.TraderModule.Component self) { }
        [Restores("Core.Trader.TraderModule/Component", "IsValidComponent")]
        public static bool TraderModule_C_IsValidComponent(ref global::Core.Trader.TraderModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Trader.TraderModule", "get_Components")]
        public static ComponentCollection<global::Core.Trader.TraderModule.Component> TraderModule_Components() => global::Core.Trader.TraderModule.Component.Components;

        // ---- TraderAreaModule.Component ----
        [Restores("Core.Trader.TraderAreaModule/Component", ".cctor")]
        public static void TraderAreaModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Trader.TraderAreaModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Trader.TraderAreaModule.Component.Components = collection;
        }
        [Restores("Core.Trader.TraderAreaModule/Component", "get_SystemType")]
        public static Type TraderAreaModule_C_SystemType(ref global::Core.Trader.TraderAreaModule.Component self) => typeof(global::Core.Trader.TraderAreaModule.Component);
        [Restores("Core.Trader.TraderAreaModule/Component", "TryGet")]
        public static bool TraderAreaModule_C_TryGet(ref global::Core.Trader.TraderAreaModule.Component self, int a_actorId) => global::Core.Trader.TraderAreaModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Trader.TraderAreaModule/Component", "Remove")]
        public static void TraderAreaModule_C_Remove(ref global::Core.Trader.TraderAreaModule.Component self, int a_actorId) => global::Core.Trader.TraderAreaModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Trader.TraderAreaModule/Component", "Add")]
        public static void TraderAreaModule_C_Add(ref global::Core.Trader.TraderAreaModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Trader.TraderAreaModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Trader.TraderAreaModule/Component", "Commit")]
        public static void TraderAreaModule_C_Commit(ref global::Core.Trader.TraderAreaModule.Component self, bool a_triggerChangeEvent) => global::Core.Trader.TraderAreaModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Trader.TraderAreaModule/Component", "TryGetInChildren")]
        public static bool TraderAreaModule_C_TryGetInChildren(ref global::Core.Trader.TraderAreaModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Trader.TraderAreaModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Trader.TraderAreaModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Trader.TraderAreaModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TraderAreaModule_C_GetComponentsCopy(ref global::Core.Trader.TraderAreaModule.Component self) => ComponentCollection<global::Core.Trader.TraderAreaModule.Component>.GetComponentsCopy(global::Core.Trader.TraderAreaModule.Component.Components);
        [Restores("Core.Trader.TraderAreaModule/Component", "WriteComponents")]
        public static void TraderAreaModule_C_WriteComponents(ref global::Core.Trader.TraderAreaModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Trader.TraderAreaModule.Component>.WriteComponents(global::Core.Trader.TraderAreaModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Trader.TraderAreaModule/Component", "SetComponents")]
        public static void TraderAreaModule_C_SetComponents(ref global::Core.Trader.TraderAreaModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Trader.TraderAreaModule.Component>.SetComponents(global::Core.Trader.TraderAreaModule.Component.Components, a_components);
        [Restores("Core.Trader.TraderAreaModule/Component", "ClearComponents")]
        public static void TraderAreaModule_C_ClearComponents(ref global::Core.Trader.TraderAreaModule.Component self) => global::Core.Trader.TraderAreaModule.Component.Components.ClearComponents();
        [Restores("Core.Trader.TraderAreaModule/Component", "Dispose")]
        public static void TraderAreaModule_C_Dispose(ref global::Core.Trader.TraderAreaModule.Component self) => self.Commit(true);
        [Restores("Core.Trader.TraderAreaModule/Component", "Serialize")]
        public static void TraderAreaModule_C_Serialize(ref global::Core.Trader.TraderAreaModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Trader.TraderAreaModule/Component", "SetDefaultValues")]
        public static void TraderAreaModule_C_SetDefaultValues(ref global::Core.Trader.TraderAreaModule.Component self) { }
        [Restores("Core.Trader.TraderAreaModule/Component", "IsValidComponent")]
        public static bool TraderAreaModule_C_IsValidComponent(ref global::Core.Trader.TraderAreaModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Trader.TraderAreaModule", "get_Components")]
        public static ComponentCollection<global::Core.Trader.TraderAreaModule.Component> TraderAreaModule_Components() => global::Core.Trader.TraderAreaModule.Component.Components;

        // ---- TraderStallModule.Component ----
        [Restores("Core.Trader.TraderStallModule/Component", ".cctor")]
        public static void TraderStallModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Trader.TraderStallModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Trader.TraderStallModule.Component.Components = collection;
        }
        [Restores("Core.Trader.TraderStallModule/Component", "get_SystemType")]
        public static Type TraderStallModule_C_SystemType(ref global::Core.Trader.TraderStallModule.Component self) => typeof(global::Core.Trader.TraderStallModule.Component);
        [Restores("Core.Trader.TraderStallModule/Component", "TryGet")]
        public static bool TraderStallModule_C_TryGet(ref global::Core.Trader.TraderStallModule.Component self, int a_actorId) => global::Core.Trader.TraderStallModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Trader.TraderStallModule/Component", "Remove")]
        public static void TraderStallModule_C_Remove(ref global::Core.Trader.TraderStallModule.Component self, int a_actorId) => global::Core.Trader.TraderStallModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Trader.TraderStallModule/Component", "Add")]
        public static void TraderStallModule_C_Add(ref global::Core.Trader.TraderStallModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Trader.TraderStallModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Trader.TraderStallModule/Component", "Commit")]
        public static void TraderStallModule_C_Commit(ref global::Core.Trader.TraderStallModule.Component self, bool a_triggerChangeEvent) => global::Core.Trader.TraderStallModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Trader.TraderStallModule/Component", "TryGetInChildren")]
        public static bool TraderStallModule_C_TryGetInChildren(ref global::Core.Trader.TraderStallModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Trader.TraderStallModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Trader.TraderStallModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Trader.TraderStallModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TraderStallModule_C_GetComponentsCopy(ref global::Core.Trader.TraderStallModule.Component self) => ComponentCollection<global::Core.Trader.TraderStallModule.Component>.GetComponentsCopy(global::Core.Trader.TraderStallModule.Component.Components);
        [Restores("Core.Trader.TraderStallModule/Component", "WriteComponents")]
        public static void TraderStallModule_C_WriteComponents(ref global::Core.Trader.TraderStallModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Trader.TraderStallModule.Component>.WriteComponents(global::Core.Trader.TraderStallModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Trader.TraderStallModule/Component", "SetComponents")]
        public static void TraderStallModule_C_SetComponents(ref global::Core.Trader.TraderStallModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Trader.TraderStallModule.Component>.SetComponents(global::Core.Trader.TraderStallModule.Component.Components, a_components);
        [Restores("Core.Trader.TraderStallModule/Component", "ClearComponents")]
        public static void TraderStallModule_C_ClearComponents(ref global::Core.Trader.TraderStallModule.Component self) => global::Core.Trader.TraderStallModule.Component.Components.ClearComponents();
        [Restores("Core.Trader.TraderStallModule/Component", "Dispose")]
        public static void TraderStallModule_C_Dispose(ref global::Core.Trader.TraderStallModule.Component self) => self.Commit(true);
        [Restores("Core.Trader.TraderStallModule/Component", "Serialize")]
        public static void TraderStallModule_C_Serialize(ref global::Core.Trader.TraderStallModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Trader.TraderStallModule/Component", "SetDefaultValues")]
        public static void TraderStallModule_C_SetDefaultValues(ref global::Core.Trader.TraderStallModule.Component self) { }
        [Restores("Core.Trader.TraderStallModule/Component", "IsValidComponent")]
        public static bool TraderStallModule_C_IsValidComponent(ref global::Core.Trader.TraderStallModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Trader.TraderStallModule", "get_Components")]
        public static ComponentCollection<global::Core.Trader.TraderStallModule.Component> TraderStallModule_Components() => global::Core.Trader.TraderStallModule.Component.Components;

        // ---- StockDisplayModule.Component ----
        [Restores("Core.Stock.StockDisplayModule/Component", ".cctor")]
        public static void StockDisplayModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Stock.StockDisplayModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Stock.StockDisplayModule.Component.Components = collection;
        }
        [Restores("Core.Stock.StockDisplayModule/Component", "get_SystemType")]
        public static Type StockDisplayModule_C_SystemType(ref global::Core.Stock.StockDisplayModule.Component self) => typeof(global::Core.Stock.StockDisplayModule.Component);
        [Restores("Core.Stock.StockDisplayModule/Component", "TryGet")]
        public static bool StockDisplayModule_C_TryGet(ref global::Core.Stock.StockDisplayModule.Component self, int a_actorId) => global::Core.Stock.StockDisplayModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Stock.StockDisplayModule/Component", "Remove")]
        public static void StockDisplayModule_C_Remove(ref global::Core.Stock.StockDisplayModule.Component self, int a_actorId) => global::Core.Stock.StockDisplayModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Stock.StockDisplayModule/Component", "Add")]
        public static void StockDisplayModule_C_Add(ref global::Core.Stock.StockDisplayModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Stock.StockDisplayModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Stock.StockDisplayModule/Component", "Commit")]
        public static void StockDisplayModule_C_Commit(ref global::Core.Stock.StockDisplayModule.Component self, bool a_triggerChangeEvent) => global::Core.Stock.StockDisplayModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Stock.StockDisplayModule/Component", "TryGetInChildren")]
        public static bool StockDisplayModule_C_TryGetInChildren(ref global::Core.Stock.StockDisplayModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Stock.StockDisplayModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Stock.StockDisplayModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Stock.StockDisplayModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> StockDisplayModule_C_GetComponentsCopy(ref global::Core.Stock.StockDisplayModule.Component self) => ComponentCollection<global::Core.Stock.StockDisplayModule.Component>.GetComponentsCopy(global::Core.Stock.StockDisplayModule.Component.Components);
        [Restores("Core.Stock.StockDisplayModule/Component", "WriteComponents")]
        public static void StockDisplayModule_C_WriteComponents(ref global::Core.Stock.StockDisplayModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Stock.StockDisplayModule.Component>.WriteComponents(global::Core.Stock.StockDisplayModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Stock.StockDisplayModule/Component", "SetComponents")]
        public static void StockDisplayModule_C_SetComponents(ref global::Core.Stock.StockDisplayModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Stock.StockDisplayModule.Component>.SetComponents(global::Core.Stock.StockDisplayModule.Component.Components, a_components);
        [Restores("Core.Stock.StockDisplayModule/Component", "ClearComponents")]
        public static void StockDisplayModule_C_ClearComponents(ref global::Core.Stock.StockDisplayModule.Component self) => global::Core.Stock.StockDisplayModule.Component.Components.ClearComponents();
        [Restores("Core.Stock.StockDisplayModule/Component", "Dispose")]
        public static void StockDisplayModule_C_Dispose(ref global::Core.Stock.StockDisplayModule.Component self) => self.Commit(true);
        [Restores("Core.Stock.StockDisplayModule/Component", "Serialize")]
        public static void StockDisplayModule_C_Serialize(ref global::Core.Stock.StockDisplayModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Stock.StockDisplayModule/Component", "SetDefaultValues")]
        public static void StockDisplayModule_C_SetDefaultValues(ref global::Core.Stock.StockDisplayModule.Component self) { }
        [Restores("Core.Stock.StockDisplayModule/Component", "IsValidComponent")]
        public static bool StockDisplayModule_C_IsValidComponent(ref global::Core.Stock.StockDisplayModule.Component self) => true;

        [Restores("Core.Stock.StockDisplayModule", "get_Components")]
        public static ComponentCollection<global::Core.Stock.StockDisplayModule.Component> StockDisplayModule_Components() => global::Core.Stock.StockDisplayModule.Component.Components;

        // ---- TreasureDisplayModule.Component ----
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", ".cctor")]
        public static void TreasureDisplayModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Treasure.TreasureDisplayModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "get_SystemType")]
        public static Type TreasureDisplayModule_C_SystemType(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => typeof(global::Core.Actors.Treasure.TreasureDisplayModule.Component);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "TryGet")]
        public static bool TreasureDisplayModule_C_TryGet(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, int a_actorId) => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Remove")]
        public static void TreasureDisplayModule_C_Remove(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, int a_actorId) => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Add")]
        public static void TreasureDisplayModule_C_Add(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Commit")]
        public static void TreasureDisplayModule_C_Commit(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "TryGetInChildren")]
        public static bool TreasureDisplayModule_C_TryGetInChildren(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Treasure.TreasureDisplayModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TreasureDisplayModule_C_GetComponentsCopy(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => ComponentCollection<global::Core.Actors.Treasure.TreasureDisplayModule.Component>.GetComponentsCopy(global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "WriteComponents")]
        public static void TreasureDisplayModule_C_WriteComponents(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Treasure.TreasureDisplayModule.Component>.WriteComponents(global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "SetComponents")]
        public static void TreasureDisplayModule_C_SetComponents(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Treasure.TreasureDisplayModule.Component>.SetComponents(global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components, a_components);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "ClearComponents")]
        public static void TreasureDisplayModule_C_ClearComponents(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Dispose")]
        public static void TreasureDisplayModule_C_Dispose(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "Serialize")]
        public static void TreasureDisplayModule_C_Serialize(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "SetDefaultValues")]
        public static void TreasureDisplayModule_C_SetDefaultValues(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) { }
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "IsValidComponent")]
        public static bool TreasureDisplayModule_C_IsValidComponent(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Treasure.TreasureDisplayModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Treasure.TreasureDisplayModule.Component> TreasureDisplayModule_Components() => global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components;

        // ---- TreasureVariableRangeModule.Component ----
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", ".cctor")]
        public static void TreasureVariableRangeModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Treasure.TreasureVariableRangeModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "get_SystemType")]
        public static Type TreasureVariableRangeModule_C_SystemType(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) => typeof(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "TryGet")]
        public static bool TreasureVariableRangeModule_C_TryGet(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, int a_actorId) => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "Remove")]
        public static void TreasureVariableRangeModule_C_Remove(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, int a_actorId) => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "Add")]
        public static void TreasureVariableRangeModule_C_Add(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "Commit")]
        public static void TreasureVariableRangeModule_C_Commit(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "TryGetInChildren")]
        public static bool TreasureVariableRangeModule_C_TryGetInChildren(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Treasure.TreasureVariableRangeModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> TreasureVariableRangeModule_C_GetComponentsCopy(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) => ComponentCollection<global::Core.Actors.Treasure.TreasureVariableRangeModule.Component>.GetComponentsCopy(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "WriteComponents")]
        public static void TreasureVariableRangeModule_C_WriteComponents(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Treasure.TreasureVariableRangeModule.Component>.WriteComponents(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "SetComponents")]
        public static void TreasureVariableRangeModule_C_SetComponents(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Treasure.TreasureVariableRangeModule.Component>.SetComponents(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components, a_components);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "ClearComponents")]
        public static void TreasureVariableRangeModule_C_ClearComponents(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "Dispose")]
        public static void TreasureVariableRangeModule_C_Dispose(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "Serialize")]
        public static void TreasureVariableRangeModule_C_Serialize(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "SetDefaultValues")]
        public static void TreasureVariableRangeModule_C_SetDefaultValues(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) { }
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule/Component", "IsValidComponent")]
        public static bool TreasureVariableRangeModule_C_IsValidComponent(ref global::Core.Actors.Treasure.TreasureVariableRangeModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Treasure.TreasureVariableRangeModule.Component> TreasureVariableRangeModule_Components() => global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components;

        // ---- LootableModule.Component ----
        [Restores("Core.Loot.LootableModule/Component", ".cctor")]
        public static void LootableModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Loot.LootableModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Loot.LootableModule.Component.Components = collection;
        }
        [Restores("Core.Loot.LootableModule/Component", "get_SystemType")]
        public static Type LootableModule_C_SystemType(ref global::Core.Loot.LootableModule.Component self) => typeof(global::Core.Loot.LootableModule.Component);
        [Restores("Core.Loot.LootableModule/Component", "TryGet")]
        public static bool LootableModule_C_TryGet(ref global::Core.Loot.LootableModule.Component self, int a_actorId) => global::Core.Loot.LootableModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Loot.LootableModule/Component", "Remove")]
        public static void LootableModule_C_Remove(ref global::Core.Loot.LootableModule.Component self, int a_actorId) => global::Core.Loot.LootableModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Loot.LootableModule/Component", "Add")]
        public static void LootableModule_C_Add(ref global::Core.Loot.LootableModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Loot.LootableModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Loot.LootableModule/Component", "Commit")]
        public static void LootableModule_C_Commit(ref global::Core.Loot.LootableModule.Component self, bool a_triggerChangeEvent) => global::Core.Loot.LootableModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Loot.LootableModule/Component", "TryGetInChildren")]
        public static bool LootableModule_C_TryGetInChildren(ref global::Core.Loot.LootableModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Loot.LootableModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Loot.LootableModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Loot.LootableModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> LootableModule_C_GetComponentsCopy(ref global::Core.Loot.LootableModule.Component self) => ComponentCollection<global::Core.Loot.LootableModule.Component>.GetComponentsCopy(global::Core.Loot.LootableModule.Component.Components);
        [Restores("Core.Loot.LootableModule/Component", "WriteComponents")]
        public static void LootableModule_C_WriteComponents(ref global::Core.Loot.LootableModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Loot.LootableModule.Component>.WriteComponents(global::Core.Loot.LootableModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Loot.LootableModule/Component", "SetComponents")]
        public static void LootableModule_C_SetComponents(ref global::Core.Loot.LootableModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Loot.LootableModule.Component>.SetComponents(global::Core.Loot.LootableModule.Component.Components, a_components);
        [Restores("Core.Loot.LootableModule/Component", "ClearComponents")]
        public static void LootableModule_C_ClearComponents(ref global::Core.Loot.LootableModule.Component self) => global::Core.Loot.LootableModule.Component.Components.ClearComponents();
        [Restores("Core.Loot.LootableModule/Component", "Dispose")]
        public static void LootableModule_C_Dispose(ref global::Core.Loot.LootableModule.Component self) => self.Commit(true);
        [Restores("Core.Loot.LootableModule/Component", "Serialize")]
        public static void LootableModule_C_Serialize(ref global::Core.Loot.LootableModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Loot.LootableModule/Component", "SetDefaultValues")]
        public static void LootableModule_C_SetDefaultValues(ref global::Core.Loot.LootableModule.Component self) { }
        [Restores("Core.Loot.LootableModule/Component", "IsValidComponent")]
        public static bool LootableModule_C_IsValidComponent(ref global::Core.Loot.LootableModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Loot.LootableModule", "get_Components")]
        public static ComponentCollection<global::Core.Loot.LootableModule.Component> LootableModule_Components() => global::Core.Loot.LootableModule.Component.Components;

        // ---- CollectableModule.Component ----
        [Restores("Core.Actors.Modules.CollectableModule/Component", ".cctor")]
        public static void CollectableModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.CollectableModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.CollectableModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.CollectableModule/Component", "get_SystemType")]
        public static Type CollectableModule_C_SystemType(ref global::Core.Actors.Modules.CollectableModule.Component self) => typeof(global::Core.Actors.Modules.CollectableModule.Component);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "TryGet")]
        public static bool CollectableModule_C_TryGet(ref global::Core.Actors.Modules.CollectableModule.Component self, int a_actorId) => global::Core.Actors.Modules.CollectableModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "Remove")]
        public static void CollectableModule_C_Remove(ref global::Core.Actors.Modules.CollectableModule.Component self, int a_actorId) => global::Core.Actors.Modules.CollectableModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "Add")]
        public static void CollectableModule_C_Add(ref global::Core.Actors.Modules.CollectableModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.CollectableModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "Commit")]
        public static void CollectableModule_C_Commit(ref global::Core.Actors.Modules.CollectableModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.CollectableModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "TryGetInChildren")]
        public static bool CollectableModule_C_TryGetInChildren(ref global::Core.Actors.Modules.CollectableModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.CollectableModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.CollectableModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.CollectableModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> CollectableModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.CollectableModule.Component self) => ComponentCollection<global::Core.Actors.Modules.CollectableModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.CollectableModule.Component.Components);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "WriteComponents")]
        public static void CollectableModule_C_WriteComponents(ref global::Core.Actors.Modules.CollectableModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.CollectableModule.Component>.WriteComponents(global::Core.Actors.Modules.CollectableModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "SetComponents")]
        public static void CollectableModule_C_SetComponents(ref global::Core.Actors.Modules.CollectableModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.CollectableModule.Component>.SetComponents(global::Core.Actors.Modules.CollectableModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "ClearComponents")]
        public static void CollectableModule_C_ClearComponents(ref global::Core.Actors.Modules.CollectableModule.Component self) => global::Core.Actors.Modules.CollectableModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.CollectableModule/Component", "Dispose")]
        public static void CollectableModule_C_Dispose(ref global::Core.Actors.Modules.CollectableModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "Serialize")]
        public static void CollectableModule_C_Serialize(ref global::Core.Actors.Modules.CollectableModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.CollectableModule/Component", "SetDefaultValues")]
        public static void CollectableModule_C_SetDefaultValues(ref global::Core.Actors.Modules.CollectableModule.Component self) { }
        [Restores("Core.Actors.Modules.CollectableModule/Component", "IsValidComponent")]
        public static bool CollectableModule_C_IsValidComponent(ref global::Core.Actors.Modules.CollectableModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.CollectableModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.CollectableModule.Component> CollectableModule_Components() => global::Core.Actors.Modules.CollectableModule.Component.Components;

        // ---- ForageModule.Component ----
        [Restores("Core.Actors.Modules.ForageModule/Component", ".cctor")]
        public static void ForageModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ForageModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ForageModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ForageModule/Component", "get_SystemType")]
        public static Type ForageModule_C_SystemType(ref global::Core.Actors.Modules.ForageModule.Component self) => typeof(global::Core.Actors.Modules.ForageModule.Component);
        [Restores("Core.Actors.Modules.ForageModule/Component", "TryGet")]
        public static bool ForageModule_C_TryGet(ref global::Core.Actors.Modules.ForageModule.Component self, int a_actorId) => global::Core.Actors.Modules.ForageModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ForageModule/Component", "Remove")]
        public static void ForageModule_C_Remove(ref global::Core.Actors.Modules.ForageModule.Component self, int a_actorId) => global::Core.Actors.Modules.ForageModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ForageModule/Component", "Add")]
        public static void ForageModule_C_Add(ref global::Core.Actors.Modules.ForageModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.ForageModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ForageModule/Component", "Commit")]
        public static void ForageModule_C_Commit(ref global::Core.Actors.Modules.ForageModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.ForageModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ForageModule/Component", "TryGetInChildren")]
        public static bool ForageModule_C_TryGetInChildren(ref global::Core.Actors.Modules.ForageModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ForageModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ForageModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ForageModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ForageModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.ForageModule.Component self) => ComponentCollection<global::Core.Actors.Modules.ForageModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ForageModule.Component.Components);
        [Restores("Core.Actors.Modules.ForageModule/Component", "WriteComponents")]
        public static void ForageModule_C_WriteComponents(ref global::Core.Actors.Modules.ForageModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.ForageModule.Component>.WriteComponents(global::Core.Actors.Modules.ForageModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ForageModule/Component", "SetComponents")]
        public static void ForageModule_C_SetComponents(ref global::Core.Actors.Modules.ForageModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.ForageModule.Component>.SetComponents(global::Core.Actors.Modules.ForageModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ForageModule/Component", "ClearComponents")]
        public static void ForageModule_C_ClearComponents(ref global::Core.Actors.Modules.ForageModule.Component self) => global::Core.Actors.Modules.ForageModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ForageModule/Component", "Dispose")]
        public static void ForageModule_C_Dispose(ref global::Core.Actors.Modules.ForageModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ForageModule/Component", "Serialize")]
        public static void ForageModule_C_Serialize(ref global::Core.Actors.Modules.ForageModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ForageModule/Component", "SetDefaultValues")]
        public static void ForageModule_C_SetDefaultValues(ref global::Core.Actors.Modules.ForageModule.Component self) { }
        [Restores("Core.Actors.Modules.ForageModule/Component", "IsValidComponent")]
        public static bool ForageModule_C_IsValidComponent(ref global::Core.Actors.Modules.ForageModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ForageModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ForageModule.Component> ForageModule_Components() => global::Core.Actors.Modules.ForageModule.Component.Components;

        // ---- AutoForagerModule.Component ----
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", ".cctor")]
        public static void AutoForagerModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.AutoForagerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.AutoForagerModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "get_SystemType")]
        public static Type AutoForagerModule_C_SystemType(ref global::Core.Actors.Modules.AutoForagerModule.Component self) => typeof(global::Core.Actors.Modules.AutoForagerModule.Component);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "TryGet")]
        public static bool AutoForagerModule_C_TryGet(ref global::Core.Actors.Modules.AutoForagerModule.Component self, int a_actorId) => global::Core.Actors.Modules.AutoForagerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "Remove")]
        public static void AutoForagerModule_C_Remove(ref global::Core.Actors.Modules.AutoForagerModule.Component self, int a_actorId) => global::Core.Actors.Modules.AutoForagerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "Add")]
        public static void AutoForagerModule_C_Add(ref global::Core.Actors.Modules.AutoForagerModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.AutoForagerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "Commit")]
        public static void AutoForagerModule_C_Commit(ref global::Core.Actors.Modules.AutoForagerModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.AutoForagerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "TryGetInChildren")]
        public static bool AutoForagerModule_C_TryGetInChildren(ref global::Core.Actors.Modules.AutoForagerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.AutoForagerModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.AutoForagerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> AutoForagerModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.AutoForagerModule.Component self) => ComponentCollection<global::Core.Actors.Modules.AutoForagerModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.AutoForagerModule.Component.Components);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "WriteComponents")]
        public static void AutoForagerModule_C_WriteComponents(ref global::Core.Actors.Modules.AutoForagerModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.AutoForagerModule.Component>.WriteComponents(global::Core.Actors.Modules.AutoForagerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "SetComponents")]
        public static void AutoForagerModule_C_SetComponents(ref global::Core.Actors.Modules.AutoForagerModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.AutoForagerModule.Component>.SetComponents(global::Core.Actors.Modules.AutoForagerModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "ClearComponents")]
        public static void AutoForagerModule_C_ClearComponents(ref global::Core.Actors.Modules.AutoForagerModule.Component self) => global::Core.Actors.Modules.AutoForagerModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "Dispose")]
        public static void AutoForagerModule_C_Dispose(ref global::Core.Actors.Modules.AutoForagerModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "Serialize")]
        public static void AutoForagerModule_C_Serialize(ref global::Core.Actors.Modules.AutoForagerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "SetDefaultValues")]
        public static void AutoForagerModule_C_SetDefaultValues(ref global::Core.Actors.Modules.AutoForagerModule.Component self) { }
        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "IsValidComponent")]
        public static bool AutoForagerModule_C_IsValidComponent(ref global::Core.Actors.Modules.AutoForagerModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.AutoForagerModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.AutoForagerModule.Component> AutoForagerModule_Components() => global::Core.Actors.Modules.AutoForagerModule.Component.Components;

        // ---- GrowModule.Component ----
        [Restores("Core.Actors.Modules.GrowModule/Component", ".cctor")]
        public static void GrowModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.GrowModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.GrowModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.GrowModule/Component", "get_SystemType")]
        public static Type GrowModule_C_SystemType(ref global::Core.Actors.Modules.GrowModule.Component self) => typeof(global::Core.Actors.Modules.GrowModule.Component);
        [Restores("Core.Actors.Modules.GrowModule/Component", "TryGet")]
        public static bool GrowModule_C_TryGet(ref global::Core.Actors.Modules.GrowModule.Component self, int a_actorId) => global::Core.Actors.Modules.GrowModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.GrowModule/Component", "Remove")]
        public static void GrowModule_C_Remove(ref global::Core.Actors.Modules.GrowModule.Component self, int a_actorId) => global::Core.Actors.Modules.GrowModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.GrowModule/Component", "Add")]
        public static void GrowModule_C_Add(ref global::Core.Actors.Modules.GrowModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.GrowModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.GrowModule/Component", "Commit")]
        public static void GrowModule_C_Commit(ref global::Core.Actors.Modules.GrowModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.GrowModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.GrowModule/Component", "TryGetInChildren")]
        public static bool GrowModule_C_TryGetInChildren(ref global::Core.Actors.Modules.GrowModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.GrowModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.GrowModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.GrowModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GrowModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.GrowModule.Component self) => ComponentCollection<global::Core.Actors.Modules.GrowModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.GrowModule.Component.Components);
        [Restores("Core.Actors.Modules.GrowModule/Component", "WriteComponents")]
        public static void GrowModule_C_WriteComponents(ref global::Core.Actors.Modules.GrowModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.GrowModule.Component>.WriteComponents(global::Core.Actors.Modules.GrowModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.GrowModule/Component", "SetComponents")]
        public static void GrowModule_C_SetComponents(ref global::Core.Actors.Modules.GrowModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.GrowModule.Component>.SetComponents(global::Core.Actors.Modules.GrowModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.GrowModule/Component", "ClearComponents")]
        public static void GrowModule_C_ClearComponents(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.GrowModule/Component", "Dispose")]
        public static void GrowModule_C_Dispose(ref global::Core.Actors.Modules.GrowModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.GrowModule/Component", "Serialize")]
        public static void GrowModule_C_Serialize(ref global::Core.Actors.Modules.GrowModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.GrowModule/Component", "SetDefaultValues")]
        public static void GrowModule_C_SetDefaultValues(ref global::Core.Actors.Modules.GrowModule.Component self) { }
        [Restores("Core.Actors.Modules.GrowModule/Component", "IsValidComponent")]
        public static bool GrowModule_C_IsValidComponent(ref global::Core.Actors.Modules.GrowModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.GrowModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.GrowModule.Component> GrowModule_Components() => global::Core.Actors.Modules.GrowModule.Component.Components;

        // ---- PlanterModule.Component ----
        [Restores("Core.Actors.Modules.PlanterModule/Component", ".cctor")]
        public static void PlanterModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.PlanterModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.PlanterModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.PlanterModule/Component", "get_SystemType")]
        public static Type PlanterModule_C_SystemType(ref global::Core.Actors.Modules.PlanterModule.Component self) => typeof(global::Core.Actors.Modules.PlanterModule.Component);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "TryGet")]
        public static bool PlanterModule_C_TryGet(ref global::Core.Actors.Modules.PlanterModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlanterModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "Remove")]
        public static void PlanterModule_C_Remove(ref global::Core.Actors.Modules.PlanterModule.Component self, int a_actorId) => global::Core.Actors.Modules.PlanterModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "Add")]
        public static void PlanterModule_C_Add(ref global::Core.Actors.Modules.PlanterModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.PlanterModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "Commit")]
        public static void PlanterModule_C_Commit(ref global::Core.Actors.Modules.PlanterModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.PlanterModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "TryGetInChildren")]
        public static bool PlanterModule_C_TryGetInChildren(ref global::Core.Actors.Modules.PlanterModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PlanterModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PlanterModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.PlanterModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PlanterModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.PlanterModule.Component self) => ComponentCollection<global::Core.Actors.Modules.PlanterModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PlanterModule.Component.Components);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "WriteComponents")]
        public static void PlanterModule_C_WriteComponents(ref global::Core.Actors.Modules.PlanterModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.PlanterModule.Component>.WriteComponents(global::Core.Actors.Modules.PlanterModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "SetComponents")]
        public static void PlanterModule_C_SetComponents(ref global::Core.Actors.Modules.PlanterModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.PlanterModule.Component>.SetComponents(global::Core.Actors.Modules.PlanterModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "ClearComponents")]
        public static void PlanterModule_C_ClearComponents(ref global::Core.Actors.Modules.PlanterModule.Component self) => global::Core.Actors.Modules.PlanterModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.PlanterModule/Component", "Dispose")]
        public static void PlanterModule_C_Dispose(ref global::Core.Actors.Modules.PlanterModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "Serialize")]
        public static void PlanterModule_C_Serialize(ref global::Core.Actors.Modules.PlanterModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.PlanterModule/Component", "SetDefaultValues")]
        public static void PlanterModule_C_SetDefaultValues(ref global::Core.Actors.Modules.PlanterModule.Component self) { }
        [Restores("Core.Actors.Modules.PlanterModule/Component", "IsValidComponent")]
        public static bool PlanterModule_C_IsValidComponent(ref global::Core.Actors.Modules.PlanterModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.PlanterModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PlanterModule.Component> PlanterModule_Components() => global::Core.Actors.Modules.PlanterModule.Component.Components;

        // ---- SprinklerModule.Component ----
        [Restores("Core.Actors.Modules.SprinklerModule/Component", ".cctor")]
        public static void SprinklerModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.SprinklerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.SprinklerModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "get_SystemType")]
        public static Type SprinklerModule_C_SystemType(ref global::Core.Actors.Modules.SprinklerModule.Component self) => typeof(global::Core.Actors.Modules.SprinklerModule.Component);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "TryGet")]
        public static bool SprinklerModule_C_TryGet(ref global::Core.Actors.Modules.SprinklerModule.Component self, int a_actorId) => global::Core.Actors.Modules.SprinklerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "Remove")]
        public static void SprinklerModule_C_Remove(ref global::Core.Actors.Modules.SprinklerModule.Component self, int a_actorId) => global::Core.Actors.Modules.SprinklerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "Add")]
        public static void SprinklerModule_C_Add(ref global::Core.Actors.Modules.SprinklerModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.SprinklerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "Commit")]
        public static void SprinklerModule_C_Commit(ref global::Core.Actors.Modules.SprinklerModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.SprinklerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "TryGetInChildren")]
        public static bool SprinklerModule_C_TryGetInChildren(ref global::Core.Actors.Modules.SprinklerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.SprinklerModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.SprinklerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> SprinklerModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.SprinklerModule.Component self) => ComponentCollection<global::Core.Actors.Modules.SprinklerModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.SprinklerModule.Component.Components);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "WriteComponents")]
        public static void SprinklerModule_C_WriteComponents(ref global::Core.Actors.Modules.SprinklerModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.SprinklerModule.Component>.WriteComponents(global::Core.Actors.Modules.SprinklerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "SetComponents")]
        public static void SprinklerModule_C_SetComponents(ref global::Core.Actors.Modules.SprinklerModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.SprinklerModule.Component>.SetComponents(global::Core.Actors.Modules.SprinklerModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "ClearComponents")]
        public static void SprinklerModule_C_ClearComponents(ref global::Core.Actors.Modules.SprinklerModule.Component self) => global::Core.Actors.Modules.SprinklerModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "Dispose")]
        public static void SprinklerModule_C_Dispose(ref global::Core.Actors.Modules.SprinklerModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "Serialize")]
        public static void SprinklerModule_C_Serialize(ref global::Core.Actors.Modules.SprinklerModule.Component self, Serializer a_serializer) { }
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "SetDefaultValues")]
        public static void SprinklerModule_C_SetDefaultValues(ref global::Core.Actors.Modules.SprinklerModule.Component self) { }
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "IsValidComponent")]
        public static bool SprinklerModule_C_IsValidComponent(ref global::Core.Actors.Modules.SprinklerModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.SprinklerModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.SprinklerModule.Component> SprinklerModule_Components() => global::Core.Actors.Modules.SprinklerModule.Component.Components;

        // ---- FishingModule.Component ----
        [Restores("Core.Actors.Modules.FishingModule/Component", ".cctor")]
        public static void FishingModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.FishingModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.FishingModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.FishingModule/Component", "get_SystemType")]
        public static Type FishingModule_C_SystemType(ref global::Core.Actors.Modules.FishingModule.Component self) => typeof(global::Core.Actors.Modules.FishingModule.Component);
        [Restores("Core.Actors.Modules.FishingModule/Component", "TryGet")]
        public static bool FishingModule_C_TryGet(ref global::Core.Actors.Modules.FishingModule.Component self, int a_actorId) => global::Core.Actors.Modules.FishingModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.FishingModule/Component", "Remove")]
        public static void FishingModule_C_Remove(ref global::Core.Actors.Modules.FishingModule.Component self, int a_actorId) => global::Core.Actors.Modules.FishingModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.FishingModule/Component", "Add")]
        public static void FishingModule_C_Add(ref global::Core.Actors.Modules.FishingModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.FishingModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.FishingModule/Component", "Commit")]
        public static void FishingModule_C_Commit(ref global::Core.Actors.Modules.FishingModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.FishingModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.FishingModule/Component", "TryGetInChildren")]
        public static bool FishingModule_C_TryGetInChildren(ref global::Core.Actors.Modules.FishingModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.FishingModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.FishingModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.FishingModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> FishingModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.FishingModule.Component self) => ComponentCollection<global::Core.Actors.Modules.FishingModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.FishingModule.Component.Components);
        [Restores("Core.Actors.Modules.FishingModule/Component", "WriteComponents")]
        public static void FishingModule_C_WriteComponents(ref global::Core.Actors.Modules.FishingModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.FishingModule.Component>.WriteComponents(global::Core.Actors.Modules.FishingModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.FishingModule/Component", "SetComponents")]
        public static void FishingModule_C_SetComponents(ref global::Core.Actors.Modules.FishingModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.FishingModule.Component>.SetComponents(global::Core.Actors.Modules.FishingModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.FishingModule/Component", "ClearComponents")]
        public static void FishingModule_C_ClearComponents(ref global::Core.Actors.Modules.FishingModule.Component self) => global::Core.Actors.Modules.FishingModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.FishingModule/Component", "Dispose")]
        public static void FishingModule_C_Dispose(ref global::Core.Actors.Modules.FishingModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.FishingModule/Component", "Serialize")]
        public static void FishingModule_C_Serialize(ref global::Core.Actors.Modules.FishingModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.FishingModule/Component", "SetDefaultValues")]
        public static void FishingModule_C_SetDefaultValues(ref global::Core.Actors.Modules.FishingModule.Component self) { }
        [Restores("Core.Actors.Modules.FishingModule/Component", "IsValidComponent")]
        public static bool FishingModule_C_IsValidComponent(ref global::Core.Actors.Modules.FishingModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.FishingModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.FishingModule.Component> FishingModule_Components() => global::Core.Actors.Modules.FishingModule.Component.Components;

        // ---- ToolModule.Component ----
        [Restores("Core.Actors.Modules.ToolModule/Component", ".cctor")]
        public static void ToolModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ToolModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ToolModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ToolModule/Component", "get_SystemType")]
        public static Type ToolModule_C_SystemType(ref global::Core.Actors.Modules.ToolModule.Component self) => typeof(global::Core.Actors.Modules.ToolModule.Component);
        [Restores("Core.Actors.Modules.ToolModule/Component", "TryGet")]
        public static bool ToolModule_C_TryGet(ref global::Core.Actors.Modules.ToolModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ToolModule/Component", "Remove")]
        public static void ToolModule_C_Remove(ref global::Core.Actors.Modules.ToolModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ToolModule/Component", "Add")]
        public static void ToolModule_C_Add(ref global::Core.Actors.Modules.ToolModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.ToolModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ToolModule/Component", "Commit")]
        public static void ToolModule_C_Commit(ref global::Core.Actors.Modules.ToolModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.ToolModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ToolModule/Component", "TryGetInChildren")]
        public static bool ToolModule_C_TryGetInChildren(ref global::Core.Actors.Modules.ToolModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ToolModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ToolModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ToolModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ToolModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.ToolModule.Component self) => ComponentCollection<global::Core.Actors.Modules.ToolModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ToolModule.Component.Components);
        [Restores("Core.Actors.Modules.ToolModule/Component", "WriteComponents")]
        public static void ToolModule_C_WriteComponents(ref global::Core.Actors.Modules.ToolModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.ToolModule.Component>.WriteComponents(global::Core.Actors.Modules.ToolModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ToolModule/Component", "SetComponents")]
        public static void ToolModule_C_SetComponents(ref global::Core.Actors.Modules.ToolModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.ToolModule.Component>.SetComponents(global::Core.Actors.Modules.ToolModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ToolModule/Component", "ClearComponents")]
        public static void ToolModule_C_ClearComponents(ref global::Core.Actors.Modules.ToolModule.Component self) => global::Core.Actors.Modules.ToolModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ToolModule/Component", "Dispose")]
        public static void ToolModule_C_Dispose(ref global::Core.Actors.Modules.ToolModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ToolModule/Component", "Serialize")]
        public static void ToolModule_C_Serialize(ref global::Core.Actors.Modules.ToolModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ToolModule/Component", "IsValidComponent")]
        public static bool ToolModule_C_IsValidComponent(ref global::Core.Actors.Modules.ToolModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ToolModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ToolModule.Component> ToolModule_Components() => global::Core.Actors.Modules.ToolModule.Component.Components;

        // ---- ToolStationModule.Component ----
        [Restores("Core.Actors.Modules.ToolStationModule/Component", ".cctor")]
        public static void ToolStationModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ToolStationModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ToolStationModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "get_SystemType")]
        public static Type ToolStationModule_C_SystemType(ref global::Core.Actors.Modules.ToolStationModule.Component self) => typeof(global::Core.Actors.Modules.ToolStationModule.Component);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "TryGet")]
        public static bool ToolStationModule_C_TryGet(ref global::Core.Actors.Modules.ToolStationModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolStationModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "Remove")]
        public static void ToolStationModule_C_Remove(ref global::Core.Actors.Modules.ToolStationModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolStationModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "Add")]
        public static void ToolStationModule_C_Add(ref global::Core.Actors.Modules.ToolStationModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.ToolStationModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "Commit")]
        public static void ToolStationModule_C_Commit(ref global::Core.Actors.Modules.ToolStationModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.ToolStationModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "TryGetInChildren")]
        public static bool ToolStationModule_C_TryGetInChildren(ref global::Core.Actors.Modules.ToolStationModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ToolStationModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ToolStationModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ToolStationModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.ToolStationModule.Component self) => ComponentCollection<global::Core.Actors.Modules.ToolStationModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ToolStationModule.Component.Components);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "WriteComponents")]
        public static void ToolStationModule_C_WriteComponents(ref global::Core.Actors.Modules.ToolStationModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.ToolStationModule.Component>.WriteComponents(global::Core.Actors.Modules.ToolStationModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "SetComponents")]
        public static void ToolStationModule_C_SetComponents(ref global::Core.Actors.Modules.ToolStationModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.ToolStationModule.Component>.SetComponents(global::Core.Actors.Modules.ToolStationModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "ClearComponents")]
        public static void ToolStationModule_C_ClearComponents(ref global::Core.Actors.Modules.ToolStationModule.Component self) => global::Core.Actors.Modules.ToolStationModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "Dispose")]
        public static void ToolStationModule_C_Dispose(ref global::Core.Actors.Modules.ToolStationModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "Serialize")]
        public static void ToolStationModule_C_Serialize(ref global::Core.Actors.Modules.ToolStationModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "SetDefaultValues")]
        public static void ToolStationModule_C_SetDefaultValues(ref global::Core.Actors.Modules.ToolStationModule.Component self) { }
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "IsValidComponent")]
        public static bool ToolStationModule_C_IsValidComponent(ref global::Core.Actors.Modules.ToolStationModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ToolStationModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ToolStationModule.Component> ToolStationModule_Components() => global::Core.Actors.Modules.ToolStationModule.Component.Components;

        // ---- ToolInteractorModule.Component ----
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", ".cctor")]
        public static void ToolInteractorModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ToolInteractorModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ToolInteractorModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "get_SystemType")]
        public static Type ToolInteractorModule_C_SystemType(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) => typeof(global::Core.Actors.Modules.ToolInteractorModule.Component);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "TryGet")]
        public static bool ToolInteractorModule_C_TryGet(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolInteractorModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "Remove")]
        public static void ToolInteractorModule_C_Remove(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolInteractorModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "Add")]
        public static void ToolInteractorModule_C_Add(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.ToolInteractorModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "Commit")]
        public static void ToolInteractorModule_C_Commit(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.ToolInteractorModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "TryGetInChildren")]
        public static bool ToolInteractorModule_C_TryGetInChildren(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ToolInteractorModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ToolInteractorModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ToolInteractorModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) => ComponentCollection<global::Core.Actors.Modules.ToolInteractorModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ToolInteractorModule.Component.Components);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "WriteComponents")]
        public static void ToolInteractorModule_C_WriteComponents(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.ToolInteractorModule.Component>.WriteComponents(global::Core.Actors.Modules.ToolInteractorModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "SetComponents")]
        public static void ToolInteractorModule_C_SetComponents(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.ToolInteractorModule.Component>.SetComponents(global::Core.Actors.Modules.ToolInteractorModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "ClearComponents")]
        public static void ToolInteractorModule_C_ClearComponents(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) => global::Core.Actors.Modules.ToolInteractorModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "Dispose")]
        public static void ToolInteractorModule_C_Dispose(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "Serialize")]
        public static void ToolInteractorModule_C_Serialize(ref global::Core.Actors.Modules.ToolInteractorModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "SetDefaultValues")]
        public static void ToolInteractorModule_C_SetDefaultValues(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) { }
        [Restores("Core.Actors.Modules.ToolInteractorModule/Component", "IsValidComponent")]
        public static bool ToolInteractorModule_C_IsValidComponent(ref global::Core.Actors.Modules.ToolInteractorModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ToolInteractorModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ToolInteractorModule.Component> ToolInteractorModule_Components() => global::Core.Actors.Modules.ToolInteractorModule.Component.Components;

        // ---- ToolInteractionModule.Component ----
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", ".cctor")]
        public static void ToolInteractionModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.ToolInteractionModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.ToolInteractionModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "get_SystemType")]
        public static Type ToolInteractionModule_C_SystemType(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) => typeof(global::Core.Actors.Modules.ToolInteractionModule.Component);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "TryGet")]
        public static bool ToolInteractionModule_C_TryGet(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolInteractionModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "Remove")]
        public static void ToolInteractionModule_C_Remove(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, int a_actorId) => global::Core.Actors.Modules.ToolInteractionModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "Add")]
        public static void ToolInteractionModule_C_Add(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.ToolInteractionModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "Commit")]
        public static void ToolInteractionModule_C_Commit(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.ToolInteractionModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "TryGetInChildren")]
        public static bool ToolInteractionModule_C_TryGetInChildren(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.ToolInteractionModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.ToolInteractionModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ToolInteractionModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) => ComponentCollection<global::Core.Actors.Modules.ToolInteractionModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.ToolInteractionModule.Component.Components);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "WriteComponents")]
        public static void ToolInteractionModule_C_WriteComponents(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.ToolInteractionModule.Component>.WriteComponents(global::Core.Actors.Modules.ToolInteractionModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "SetComponents")]
        public static void ToolInteractionModule_C_SetComponents(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.ToolInteractionModule.Component>.SetComponents(global::Core.Actors.Modules.ToolInteractionModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "ClearComponents")]
        public static void ToolInteractionModule_C_ClearComponents(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) => global::Core.Actors.Modules.ToolInteractionModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "Dispose")]
        public static void ToolInteractionModule_C_Dispose(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "Serialize")]
        public static void ToolInteractionModule_C_Serialize(ref global::Core.Actors.Modules.ToolInteractionModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "SetDefaultValues")]
        public static void ToolInteractionModule_C_SetDefaultValues(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) { }
        [Restores("Core.Actors.Modules.ToolInteractionModule/Component", "IsValidComponent")]
        public static bool ToolInteractionModule_C_IsValidComponent(ref global::Core.Actors.Modules.ToolInteractionModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.ToolInteractionModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.ToolInteractionModule.Component> ToolInteractionModule_Components() => global::Core.Actors.Modules.ToolInteractionModule.Component.Components;

        // ---- PipeTechModule.Component ----
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "get_SystemType")]
        public static Type PipeTechModule_C_SystemType(ref global::Core.Actors.Modules.PipeTechModule.Component self) => typeof(global::Core.Actors.Modules.PipeTechModule.Component);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "TryGet")]
        public static bool PipeTechModule_C_TryGet(ref global::Core.Actors.Modules.PipeTechModule.Component self, int a_actorId) => global::Core.Actors.Modules.PipeTechModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Remove")]
        public static void PipeTechModule_C_Remove(ref global::Core.Actors.Modules.PipeTechModule.Component self, int a_actorId) => global::Core.Actors.Modules.PipeTechModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Add")]
        public static void PipeTechModule_C_Add(ref global::Core.Actors.Modules.PipeTechModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.PipeTechModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Commit")]
        public static void PipeTechModule_C_Commit(ref global::Core.Actors.Modules.PipeTechModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.PipeTechModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "TryGetInChildren")]
        public static bool PipeTechModule_C_TryGetInChildren(ref global::Core.Actors.Modules.PipeTechModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.PipeTechModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.PipeTechModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> PipeTechModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.PipeTechModule.Component self) => ComponentCollection<global::Core.Actors.Modules.PipeTechModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.PipeTechModule.Component.Components);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "WriteComponents")]
        public static void PipeTechModule_C_WriteComponents(ref global::Core.Actors.Modules.PipeTechModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.PipeTechModule.Component>.WriteComponents(global::Core.Actors.Modules.PipeTechModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "SetComponents")]
        public static void PipeTechModule_C_SetComponents(ref global::Core.Actors.Modules.PipeTechModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.PipeTechModule.Component>.SetComponents(global::Core.Actors.Modules.PipeTechModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "ClearComponents")]
        public static void PipeTechModule_C_ClearComponents(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Dispose")]
        public static void PipeTechModule_C_Dispose(ref global::Core.Actors.Modules.PipeTechModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Serialize")]
        public static void PipeTechModule_C_Serialize(ref global::Core.Actors.Modules.PipeTechModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // native has no override: IActorComponent's default body returns true (compat stub returned false)
        [Restores("Core.Actors.Modules.PipeTechModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool PipeTechModule_C_IsValidComponent(ref global::Core.Actors.Modules.PipeTechModule.Component self) => true;

        [Restores("Core.Actors.Modules.PipeTechModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.PipeTechModule.Component> PipeTechModule_Components() => global::Core.Actors.Modules.PipeTechModule.Component.Components;

        // ---- FitoutModule.Component ----
        [Restores("Core.Actors.Modules.FitoutModule/Component", ".cctor")]
        public static void FitoutModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.FitoutModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.FitoutModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.FitoutModule/Component", "get_SystemType")]
        public static Type FitoutModule_C_SystemType(ref global::Core.Actors.Modules.FitoutModule.Component self) => typeof(global::Core.Actors.Modules.FitoutModule.Component);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "TryGet")]
        public static bool FitoutModule_C_TryGet(ref global::Core.Actors.Modules.FitoutModule.Component self, int a_actorId) => global::Core.Actors.Modules.FitoutModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "Remove")]
        public static void FitoutModule_C_Remove(ref global::Core.Actors.Modules.FitoutModule.Component self, int a_actorId) => global::Core.Actors.Modules.FitoutModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "Add")]
        public static void FitoutModule_C_Add(ref global::Core.Actors.Modules.FitoutModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.FitoutModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "Commit")]
        public static void FitoutModule_C_Commit(ref global::Core.Actors.Modules.FitoutModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.FitoutModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "TryGetInChildren")]
        public static bool FitoutModule_C_TryGetInChildren(ref global::Core.Actors.Modules.FitoutModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.FitoutModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.FitoutModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.FitoutModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> FitoutModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.FitoutModule.Component self) => ComponentCollection<global::Core.Actors.Modules.FitoutModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.FitoutModule.Component.Components);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "WriteComponents")]
        public static void FitoutModule_C_WriteComponents(ref global::Core.Actors.Modules.FitoutModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.FitoutModule.Component>.WriteComponents(global::Core.Actors.Modules.FitoutModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "SetComponents")]
        public static void FitoutModule_C_SetComponents(ref global::Core.Actors.Modules.FitoutModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.FitoutModule.Component>.SetComponents(global::Core.Actors.Modules.FitoutModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "ClearComponents")]
        public static void FitoutModule_C_ClearComponents(ref global::Core.Actors.Modules.FitoutModule.Component self) => global::Core.Actors.Modules.FitoutModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.FitoutModule/Component", "Dispose")]
        public static void FitoutModule_C_Dispose(ref global::Core.Actors.Modules.FitoutModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "Serialize")]
        public static void FitoutModule_C_Serialize(ref global::Core.Actors.Modules.FitoutModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.FitoutModule/Component", "SetDefaultValues")]
        public static void FitoutModule_C_SetDefaultValues(ref global::Core.Actors.Modules.FitoutModule.Component self) { }
        [Restores("Core.Actors.Modules.FitoutModule/Component", "IsValidComponent")]
        public static bool FitoutModule_C_IsValidComponent(ref global::Core.Actors.Modules.FitoutModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.FitoutModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.FitoutModule.Component> FitoutModule_Components() => global::Core.Actors.Modules.FitoutModule.Component.Components;

        // ---- RPSStageModule.Component ----
        [Restores("Core.Actors.Modules.RPSStageModule/Component", ".cctor")]
        public static void RPSStageModule_C_Cctor() {
            var collection = new ComponentCollection<global::Core.Actors.Modules.RPSStageModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            global::Core.Actors.Modules.RPSStageModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "get_SystemType")]
        public static Type RPSStageModule_C_SystemType(ref global::Core.Actors.Modules.RPSStageModule.Component self) => typeof(global::Core.Actors.Modules.RPSStageModule.Component);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "TryGet")]
        public static bool RPSStageModule_C_TryGet(ref global::Core.Actors.Modules.RPSStageModule.Component self, int a_actorId) => global::Core.Actors.Modules.RPSStageModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "Remove")]
        public static void RPSStageModule_C_Remove(ref global::Core.Actors.Modules.RPSStageModule.Component self, int a_actorId) => global::Core.Actors.Modules.RPSStageModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "Add")]
        public static void RPSStageModule_C_Add(ref global::Core.Actors.Modules.RPSStageModule.Component self, int a_actorId, bool a_replaceIfExists) => global::Core.Actors.Modules.RPSStageModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "Commit")]
        public static void RPSStageModule_C_Commit(ref global::Core.Actors.Modules.RPSStageModule.Component self, bool a_triggerChangeEvent) => global::Core.Actors.Modules.RPSStageModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "TryGetInChildren")]
        public static bool RPSStageModule_C_TryGetInChildren(ref global::Core.Actors.Modules.RPSStageModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = global::Core.Actors.Modules.RPSStageModule.Component.Components.TryGetInChildren(a_parentId, out global::Core.Actors.Modules.RPSStageModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> RPSStageModule_C_GetComponentsCopy(ref global::Core.Actors.Modules.RPSStageModule.Component self) => ComponentCollection<global::Core.Actors.Modules.RPSStageModule.Component>.GetComponentsCopy(global::Core.Actors.Modules.RPSStageModule.Component.Components);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "WriteComponents")]
        public static void RPSStageModule_C_WriteComponents(ref global::Core.Actors.Modules.RPSStageModule.Component self, Serializer a_serializer, int a_version) => ComponentCollection<global::Core.Actors.Modules.RPSStageModule.Component>.WriteComponents(global::Core.Actors.Modules.RPSStageModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "SetComponents")]
        public static void RPSStageModule_C_SetComponents(ref global::Core.Actors.Modules.RPSStageModule.Component self, Dictionary<int, IActorComponent> a_components) => ComponentCollection<global::Core.Actors.Modules.RPSStageModule.Component>.SetComponents(global::Core.Actors.Modules.RPSStageModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "ClearComponents")]
        public static void RPSStageModule_C_ClearComponents(ref global::Core.Actors.Modules.RPSStageModule.Component self) => global::Core.Actors.Modules.RPSStageModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "Dispose")]
        public static void RPSStageModule_C_Dispose(ref global::Core.Actors.Modules.RPSStageModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "Serialize")]
        public static void RPSStageModule_C_Serialize(ref global::Core.Actors.Modules.RPSStageModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "SetDefaultValues")]
        public static void RPSStageModule_C_SetDefaultValues(ref global::Core.Actors.Modules.RPSStageModule.Component self) { }
        [Restores("Core.Actors.Modules.RPSStageModule/Component", "IsValidComponent")]
        public static bool RPSStageModule_C_IsValidComponent(ref global::Core.Actors.Modules.RPSStageModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.RPSStageModule", "get_Components")]
        public static ComponentCollection<global::Core.Actors.Modules.RPSStageModule.Component> RPSStageModule_Components() => global::Core.Actors.Modules.RPSStageModule.Component.Components;
    }
}
