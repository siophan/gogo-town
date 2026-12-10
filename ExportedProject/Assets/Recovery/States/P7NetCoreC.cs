using System;
using Core.Actors;
using Core.Networking;

namespace GGT.Recovery.States {
    // par7 area "netcore": the static registration table of Core.Networking.NetworkingCore.
    public static class P7NetCoreC {
        // NetworkingCore..cctor (0x? native ~11.7k instructions): a registration table of the 71 serialized component types.
        // Native order: GameProtocolInitId, PlayerOnlyComps, DoNotSendOnCommit, SerializedComponentIds (0..70, from
        // <PrivateImplementationDetails> 354479C3..), boxed default components, component types, component collections.
        // PlayerOnlyComps / DoNotSendOnCommit both come from 2C4F0262.. = {40, 42, 41, 59, 69}.
        [Restores("Core.Networking.NetworkingCore", ".cctor")]
        public static void NetworkingCore_cctor() {
            // approx: public static readonly, written through reflection
            typeof(NetworkingCore).GetField("GameProtocolInitId").SetValue(null, -2);
            NetworkingCore.PlayerOnlyComps = new SerializedComponentId[] { SerializedComponentId.WidgetDataModule, SerializedComponentId.SeenDataModule, SerializedComponentId.MapFilterDataModule, SerializedComponentId.TodoPinModule, SerializedComponentId.AchievementModule };
            NetworkingCore.DoNotSendOnCommit = new SerializedComponentId[] { SerializedComponentId.WidgetDataModule, SerializedComponentId.SeenDataModule, SerializedComponentId.MapFilterDataModule, SerializedComponentId.TodoPinModule, SerializedComponentId.AchievementModule };
            NetworkingCore.SerializedComponentIds = new SerializedComponentId[] {
                SerializedComponentId.Construction,
                SerializedComponentId.Footprint,
                SerializedComponentId.Position,
                SerializedComponentId.Rotation,
                SerializedComponentId.Visual,
                SerializedComponentId.NpcDef,
                SerializedComponentId.Storage,
                SerializedComponentId.Movement,
                SerializedComponentId.Vehicle,
                SerializedComponentId.VehicleDriver,
                SerializedComponentId.ActionMap,
                SerializedComponentId.Planter,
                SerializedComponentId.Owner,
                SerializedComponentId.UserIcon,
                SerializedComponentId.RecipeInventory,
                SerializedComponentId.ItemInventory,
                SerializedComponentId.Fitout,
                SerializedComponentId.Tool,
                SerializedComponentId.PersonalItem,
                SerializedComponentId.Forage,
                SerializedComponentId.Stat,
                SerializedComponentId.ActionStage,
                SerializedComponentId.VisualTransformAttach,
                SerializedComponentId.ActorState,
                SerializedComponentId.Fishing,
                SerializedComponentId.Customisation,
                SerializedComponentId.DockModule,
                SerializedComponentId.Dialogue,
                SerializedComponentId.TraderModule,
                SerializedComponentId.TraderArea,
                SerializedComponentId.TraderStall,
                SerializedComponentId.StockDisplay,
                SerializedComponentId.Actor,
                SerializedComponentId.Player,
                SerializedComponentId.VehicleDock,
                SerializedComponentId.SpawnedActor,
                SerializedComponentId.Permissions,
                SerializedComponentId.ToolInteractor,
                SerializedComponentId.ToolStation,
                SerializedComponentId.RPSStageModule,
                SerializedComponentId.WidgetDataModule,
                SerializedComponentId.MapFilterDataModule,
                SerializedComponentId.SeenDataModule,
                SerializedComponentId.ImportDroneModule,
                SerializedComponentId.ZoneBlockerModule,
                SerializedComponentId.LootableModule,
                SerializedComponentId.TagsComponent,
                SerializedComponentId.TransitionModule,
                SerializedComponentId.HoldModule,
                SerializedComponentId.ZoneAnchorModule,
                SerializedComponentId.RecipeProgressComponent,
                SerializedComponentId.RemoteLogicModule,
                SerializedComponentId.Maintenance,
                SerializedComponentId.MaintenanceRepair,
                SerializedComponentId.BubbleMound,
                SerializedComponentId.FootprintCollisionModifier,
                SerializedComponentId.SpawnerModule,
                SerializedComponentId.GrowModule,
                SerializedComponentId.MiniExportModule,
                SerializedComponentId.TodoPinModule,
                SerializedComponentId.WetModule,
                SerializedComponentId.ProgressModule,
                SerializedComponentId.TreasureDisplayModule,
                SerializedComponentId.TreasureVariableRangeModule,
                SerializedComponentId.TreasureProxyActorType,
                SerializedComponentId.LimboComponent,
                SerializedComponentId.BagModule,
                SerializedComponentId.StinkReceiver,
                SerializedComponentId.BodyMod,
                SerializedComponentId.AchievementModule,
                SerializedComponentId.PestModule,
            };
            NetworkingCore.SerializedComponentsScratch = new IActorComponent[] {
                default(global::Core.Actors.Types.ConstructionActorType.Component), // 0
                default(global::Core.Actors.Modules.FootprintModule.Component), // 1
                default(global::Core.Actors.Modules.PositionModule.Component), // 2
                default(global::Core.Actors.Modules.RotationModule.Component), // 3
                default(global::Core.Actors.Modules.VisualModule.Component), // 4
                default(global::Core.Actors.Modules.NPCDefinitionModule.Component), // 5
                default(global::Core.Actors.Modules.Interaction.StorageModule.Component), // 6
                default(global::Core.Actors.Modules.MoveableModule.Component), // 7
                default(global::Core.Actors.Modules.VehicleModule.Component), // 8
                default(global::Core.Actors.Modules.VehicleDriverModule.Component), // 9
                default(global::Core.Actors.Modules.ActionMapModule.Component), // 10
                default(global::Core.Actors.Modules.PlanterModule.Component), // 11
                default(global::Core.Actors.Modules.OwnerModule.Component), // 12
                default(global::Core.UserIcons.UserIconModule.Component), // 13
                default(global::Core.Actors.Modules.InventoryModuleBase<global::Core.Recipes.Recipe>.Component), // 14
                default(global::Core.Actors.Modules.InventoryModuleBase<global::Core.Actors.Types.ItemActorType>.Component), // 15
                default(global::Core.Actors.Modules.FitoutModule.Component), // 16
                default(global::Core.Actors.Modules.ToolModule.Component), // 17
                default(global::Core.Actors.Modules.PersonalItemModule.Component), // 18
                default(global::Core.Actors.Modules.ForageModule.Component), // 19
                default(global::Core.Actors.Modules.StatModule.Component), // 20
                default(global::Core.Actors.ActionStage.ActionStageActorType.Component), // 21
                default(global::Core.Actors.Modules.VisualTransformAttachModule.Component), // 22
                default(global::Core.Actors.Modules.ActorStateModule.Component), // 23
                default(global::Core.Actors.Modules.FishingModule.Component), // 24
                default(global::Core.Actors.Components.CustomisationComponent), // 25
                default(global::Core.Actors.Dockable.DockModule.Component), // 26
                default(global::Core.Actors.Modules.DialogueModule.Component), // 27
                default(global::Core.Trader.TraderModule.Component), // 28
                default(global::Core.Trader.TraderAreaModule.Component), // 29
                default(global::Core.Trader.TraderStallModule.Component), // 30
                default(global::Core.Stock.StockDisplayModule.Component), // 31
                default(global::Core.Actors.Components.ActorComponent), // 32
                default(global::Core.Actors.Types.PlayerActorType.Component), // 33
                default(global::Core.Actors.Modules.VehicleDockModule.Component), // 34
                default(global::Core.Actors.Modules.Spawning.SpawnedActorComponent), // 35
                default(global::Core.Actors.Modules.PermissionsModule.Component), // 36
                default(global::Core.Actors.Modules.ToolInteractorModule.Component), // 37
                default(global::Core.Actors.Modules.ToolStationModule.Component), // 38
                default(global::Core.Actors.Modules.RPSStageModule.Component), // 39
                default(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component), // 40
                default(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component), // 41
                default(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component), // 42
                default(global::Core.ImportExport.ImportDroneModule.Component), // 43
                default(global::Core.Zones.ZoneBlockerModule.Component), // 44
                default(global::Core.Loot.LootableModule.Component), // 45
                default(global::Core.Actors.Components.TagsComponent), // 46
                default(global::Core.Actors.Modules.TransitionModule.Component), // 47
                default(global::Core.Actors.Modules.HoldModule.Component), // 48
                default(global::Core.Actors.Modules.ZoneAnchorModule.Component), // 49
                default(global::Core.Recipes.RecipeProgressComponent), // 50
                default(global::Core.Actors.Modules.RemoteLogicModule.Component), // 51
                default(global::Core.Actors.Modules.MaintenanceModule.Component), // 52
                default(global::Core.Actors.Modules.MaintenanceRepairModule.Component), // 53
                default(global::Core.Actors.Modules.BubbleMoundModule.Component), // 54
                default(global::Core.Actors.Modules.FootprintCollisionModifierModule.Component), // 55
                default(global::Core.Actors.Modules.Spawning.SpawnerModule.Component), // 56
                default(global::Core.Actors.Modules.GrowModule.Component), // 57
                default(global::Core.ImportExport.MiniExportModule.Component), // 58
                default(global::Core.Todo.TodoPinModule.Component), // 59
                default(global::Core.Actors.Modules.WetModule.Component), // 60
                default(global::Core.Actors.Modules.ProgressModule.Component), // 61
                default(global::Core.Actors.Treasure.TreasureDisplayModule.Component), // 62
                default(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component), // 63
                default(global::Core.Actors.Treasure.TreasureProxyActorType.Component), // 64
                default(global::Core.Actors.Components.LimboComponent), // 65
                default(global::Core.Bags.BagModule.Component), // 66
                default(global::Core.Actors.Modules.StinkReceiverModule.Component), // 67
                default(global::Core.NPC.BodyModModule.Component), // 68
                default(global::Core.Achievements.AchievementModule.Component), // 69
                default(global::Core.Actors.Modules.PestModule.Component), // 70
            };
            NetworkingCore.SerializedComponentTypes = new Type[] {
                typeof(global::Core.Actors.Types.ConstructionActorType.Component), // 0
                typeof(global::Core.Actors.Modules.FootprintModule.Component), // 1
                typeof(global::Core.Actors.Modules.PositionModule.Component), // 2
                typeof(global::Core.Actors.Modules.RotationModule.Component), // 3
                typeof(global::Core.Actors.Modules.VisualModule.Component), // 4
                typeof(global::Core.Actors.Modules.NPCDefinitionModule.Component), // 5
                typeof(global::Core.Actors.Modules.Interaction.StorageModule.Component), // 6
                typeof(global::Core.Actors.Modules.MoveableModule.Component), // 7
                typeof(global::Core.Actors.Modules.VehicleModule.Component), // 8
                typeof(global::Core.Actors.Modules.VehicleDriverModule.Component), // 9
                typeof(global::Core.Actors.Modules.ActionMapModule.Component), // 10
                typeof(global::Core.Actors.Modules.PlanterModule.Component), // 11
                typeof(global::Core.Actors.Modules.OwnerModule.Component), // 12
                typeof(global::Core.UserIcons.UserIconModule.Component), // 13
                typeof(global::Core.Actors.Modules.InventoryModuleBase<global::Core.Recipes.Recipe>.Component), // 14
                typeof(global::Core.Actors.Modules.InventoryModuleBase<global::Core.Actors.Types.ItemActorType>.Component), // 15
                typeof(global::Core.Actors.Modules.FitoutModule.Component), // 16
                typeof(global::Core.Actors.Modules.ToolModule.Component), // 17
                typeof(global::Core.Actors.Modules.PersonalItemModule.Component), // 18
                typeof(global::Core.Actors.Modules.ForageModule.Component), // 19
                typeof(global::Core.Actors.Modules.StatModule.Component), // 20
                typeof(global::Core.Actors.ActionStage.ActionStageActorType.Component), // 21
                typeof(global::Core.Actors.Modules.VisualTransformAttachModule.Component), // 22
                typeof(global::Core.Actors.Modules.ActorStateModule.Component), // 23
                typeof(global::Core.Actors.Modules.FishingModule.Component), // 24
                typeof(global::Core.Actors.Components.CustomisationComponent), // 25
                typeof(global::Core.Actors.Dockable.DockModule.Component), // 26
                typeof(global::Core.Actors.Modules.DialogueModule.Component), // 27
                typeof(global::Core.Trader.TraderModule.Component), // 28
                typeof(global::Core.Trader.TraderAreaModule.Component), // 29
                typeof(global::Core.Trader.TraderStallModule.Component), // 30
                typeof(global::Core.Stock.StockDisplayModule.Component), // 31
                typeof(global::Core.Actors.Components.ActorComponent), // 32
                typeof(global::Core.Actors.Types.PlayerActorType.Component), // 33
                typeof(global::Core.Actors.Modules.VehicleDockModule.Component), // 34
                typeof(global::Core.Actors.Modules.Spawning.SpawnedActorComponent), // 35
                typeof(global::Core.Actors.Modules.PermissionsModule.Component), // 36
                typeof(global::Core.Actors.Modules.ToolInteractorModule.Component), // 37
                typeof(global::Core.Actors.Modules.ToolStationModule.Component), // 38
                typeof(global::Core.Actors.Modules.RPSStageModule.Component), // 39
                typeof(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component), // 40
                typeof(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component), // 41
                typeof(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component), // 42
                typeof(global::Core.ImportExport.ImportDroneModule.Component), // 43
                typeof(global::Core.Zones.ZoneBlockerModule.Component), // 44
                typeof(global::Core.Loot.LootableModule.Component), // 45
                typeof(global::Core.Actors.Components.TagsComponent), // 46
                typeof(global::Core.Actors.Modules.TransitionModule.Component), // 47
                typeof(global::Core.Actors.Modules.HoldModule.Component), // 48
                typeof(global::Core.Actors.Modules.ZoneAnchorModule.Component), // 49
                typeof(global::Core.Recipes.RecipeProgressComponent), // 50
                typeof(global::Core.Actors.Modules.RemoteLogicModule.Component), // 51
                typeof(global::Core.Actors.Modules.MaintenanceModule.Component), // 52
                typeof(global::Core.Actors.Modules.MaintenanceRepairModule.Component), // 53
                typeof(global::Core.Actors.Modules.BubbleMoundModule.Component), // 54
                typeof(global::Core.Actors.Modules.FootprintCollisionModifierModule.Component), // 55
                typeof(global::Core.Actors.Modules.Spawning.SpawnerModule.Component), // 56
                typeof(global::Core.Actors.Modules.GrowModule.Component), // 57
                typeof(global::Core.ImportExport.MiniExportModule.Component), // 58
                typeof(global::Core.Todo.TodoPinModule.Component), // 59
                typeof(global::Core.Actors.Modules.WetModule.Component), // 60
                typeof(global::Core.Actors.Modules.ProgressModule.Component), // 61
                typeof(global::Core.Actors.Treasure.TreasureDisplayModule.Component), // 62
                typeof(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component), // 63
                typeof(global::Core.Actors.Treasure.TreasureProxyActorType.Component), // 64
                typeof(global::Core.Actors.Components.LimboComponent), // 65
                typeof(global::Core.Bags.BagModule.Component), // 66
                typeof(global::Core.Actors.Modules.StinkReceiverModule.Component), // 67
                typeof(global::Core.NPC.BodyModModule.Component), // 68
                typeof(global::Core.Achievements.AchievementModule.Component), // 69
                typeof(global::Core.Actors.Modules.PestModule.Component), // 70
            };
            NetworkingCore.SerializedComponentCollections = new IComponentCollection[] {
                global::Core.Actors.Types.ConstructionActorType.Component.Components, // 0
                global::Core.Actors.Modules.FootprintModule.Component.Components, // 1
                global::Core.Actors.Modules.PositionModule.Component.Components, // 2
                global::Core.Actors.Modules.RotationModule.Component.Components, // 3
                global::Core.Actors.Modules.VisualModule.Component.Components, // 4
                global::Core.Actors.Modules.NPCDefinitionModule.Component.Components, // 5
                global::Core.Actors.Modules.Interaction.StorageModule.Component.Components, // 6
                global::Core.Actors.Modules.MoveableModule.Component.Components, // 7
                global::Core.Actors.Modules.VehicleModule.Component.Components, // 8
                global::Core.Actors.Modules.VehicleDriverModule.Component.Components, // 9
                global::Core.Actors.Modules.ActionMapModule.Component.Components, // 10
                global::Core.Actors.Modules.PlanterModule.Component.Components, // 11
                global::Core.Actors.Modules.OwnerModule.Component.Components, // 12
                global::Core.UserIcons.UserIconModule.Component.Components, // 13
                global::Core.Actors.Modules.InventoryModuleBase<global::Core.Recipes.Recipe>.Component.Components, // 14
                global::Core.Actors.Modules.InventoryModuleBase<global::Core.Actors.Types.ItemActorType>.Component.Components, // 15
                global::Core.Actors.Modules.FitoutModule.Component.Components, // 16
                global::Core.Actors.Modules.ToolModule.Component.Components, // 17
                global::Core.Actors.Modules.PersonalItemModule.Component.Components, // 18
                global::Core.Actors.Modules.ForageModule.Component.Components, // 19
                global::Core.Actors.Modules.StatModule.Component.Components, // 20
                global::Core.Actors.ActionStage.ActionStageActorType.Component.Components, // 21
                global::Core.Actors.Modules.VisualTransformAttachModule.Component.Components, // 22
                global::Core.Actors.Modules.ActorStateModule.Component.Components, // 23
                global::Core.Actors.Modules.FishingModule.Component.Components, // 24
                global::Core.Actors.Components.CustomisationComponent.Components, // 25
                global::Core.Actors.Dockable.DockModule.Component.Components, // 26
                global::Core.Actors.Modules.DialogueModule.Component.Components, // 27
                global::Core.Trader.TraderModule.Component.Components, // 28
                global::Core.Trader.TraderAreaModule.Component.Components, // 29
                global::Core.Trader.TraderStallModule.Component.Components, // 30
                global::Core.Stock.StockDisplayModule.Component.Components, // 31
                global::Core.Actors.Components.ActorComponent.Components, // 32
                global::Core.Actors.Types.PlayerActorType.Component.Components, // 33
                global::Core.Actors.Modules.VehicleDockModule.Component.Components, // 34
                global::Core.Actors.Modules.Spawning.SpawnedActorComponent.Components, // 35
                global::Core.Actors.Modules.PermissionsModule.Component.Components, // 36
                global::Core.Actors.Modules.ToolInteractorModule.Component.Components, // 37
                global::Core.Actors.Modules.ToolStationModule.Component.Components, // 38
                global::Core.Actors.Modules.RPSStageModule.Component.Components, // 39
                global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component.Components, // 40
                global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component.Components, // 41
                global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component.Components, // 42
                global::Core.ImportExport.ImportDroneModule.Component.Components, // 43
                global::Core.Zones.ZoneBlockerModule.Component.Components, // 44
                global::Core.Loot.LootableModule.Component.Components, // 45
                global::Core.Actors.Components.TagsComponent.Components, // 46
                global::Core.Actors.Modules.TransitionModule.Component.Components, // 47
                global::Core.Actors.Modules.HoldModule.Component.Components, // 48
                global::Core.Actors.Modules.ZoneAnchorModule.Component.Components, // 49
                global::Core.Recipes.RecipeProgressComponent.Components, // 50
                global::Core.Actors.Modules.RemoteLogicModule.Component.Components, // 51
                global::Core.Actors.Modules.MaintenanceModule.Component.Components, // 52
                global::Core.Actors.Modules.MaintenanceRepairModule.Component.Components, // 53
                global::Core.Actors.Modules.BubbleMoundModule.Component.Components, // 54
                global::Core.Actors.Modules.FootprintCollisionModifierModule.Component.Components, // 55
                global::Core.Actors.Modules.Spawning.SpawnerModule.Component.Components, // 56
                global::Core.Actors.Modules.GrowModule.Component.Components, // 57
                global::Core.ImportExport.MiniExportModule.Component.Components, // 58
                global::Core.Todo.TodoPinModule.Component.Components, // 59
                global::Core.Actors.Modules.WetModule.Component.Components, // 60
                global::Core.Actors.Modules.ProgressModule.Component.Components, // 61
                global::Core.Actors.Treasure.TreasureDisplayModule.Component.Components, // 62
                global::Core.Actors.Treasure.TreasureVariableRangeModule.Component.Components, // 63
                global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components, // 64
                global::Core.Actors.Components.LimboComponent.Components, // 65
                global::Core.Bags.BagModule.Component.Components, // 66
                global::Core.Actors.Modules.StinkReceiverModule.Component.Components, // 67
                global::Core.NPC.BodyModModule.Component.Components, // 68
                global::Core.Achievements.AchievementModule.Component.Components, // 69
                global::Core.Actors.Modules.PestModule.Component.Components, // 70
            };
        }
    }
}
