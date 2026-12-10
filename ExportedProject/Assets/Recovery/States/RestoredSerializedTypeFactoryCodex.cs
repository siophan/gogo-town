using System;
using System.Reflection;
using Core.Types;

namespace GGT.Recovery.States
{
    public static class RestoredSerializedTypeFactoryCodex
    {
        [Restores("Core.Types.TypeFactory", ".cctor")]
        public static void InitializeTypes()
        {
            var types = new Type[]
            {
                typeof(global::Core.Recipes.RecipeProgressComponent), // 0
                typeof(global::Core.Couriers.CourierComponent), // 1
                typeof(global::Core.Actors.Modules.BlackboardComponent), // 2
                typeof(global::Core.Actors.Components.ActorComponent), // 3
                typeof(global::Core.Actors.Components.LogicComponent), // 4
                typeof(global::Core.Actors.Components.PathingComponent), // 5
                typeof(global::Core.Actors.Components.ReplenishComponent), // 6
                typeof(global::Core.Couriers.CourierClientModule.Component), // 7
                typeof(global::Core.Actors.Types.ConstructionActorType.Component), // 8
                typeof(global::Core.Actors.Schedules.ActorSchedule.Component), // 9
                typeof(global::Core.Actors.Modules.ActionMapModule.Component), // 10
                typeof(global::Core.Actors.Modules.ActionsModule.Component), // 11
                typeof(global::Core.Actors.Modules.ActorEventModule.Component), // 12
                typeof(global::Core.Actors.Modules.ActorStateModule.Component), // 13
                typeof(global::Core.Actors.Modules.AnimationModule.Component), // 14
                typeof(global::Core.Actors.Modules.ColourModule.Component), // 15
                typeof(global::Core.Actors.Modules.FluxModule.Component), // 16
                typeof(global::Core.Actors.Modules.FootprintModule.Component), // 17
                typeof(global::Core.Actors.Modules.GarageModule.Component), // 18
                typeof(global::Core.Actors.Modules.HoldModule.Component), // 19
                typeof(global::Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component), // 20
                typeof(global::Core.Actors.Modules.ItemSizeModule.Component), // 21
                typeof(global::Core.Actors.Modules.ManagerModule.Component), // 22
                typeof(global::Core.Actors.Modules.MoveableModule.Component), // 23
                typeof(global::Core.Actors.Modules.NPCDefinitionModule.Component), // 24
                typeof(global::Core.Actors.Modules.ObstacleModule.Component), // 25
                typeof(global::Core.Actors.Modules.OwnerModule.Component), // 26
                typeof(global::Core.Actors.Modules.PathCollisionModule.Component), // 27
                typeof(global::Core.Actors.Modules.PermissionsModule.Component), // 28
                typeof(global::Core.Actors.Modules.PipeTechModule.Component), // 29
                typeof(global::Core.Actors.Modules.PlanterModule.Component), // 30
                typeof(global::Core.Actors.Modules.PositionModule.Component), // 31
                typeof(global::Core.Actors.Modules.RotationModule.Component), // 32
                typeof(global::Core.Actors.Modules.ScareWildlifeModule.Component), // 33
                typeof(global::Core.Actors.Modules.ScheduleModule.Component), // 34
                typeof(global::Core.Actors.Modules.SpawnZoneModule.Component), // 35
                typeof(global::Core.Actors.Modules.StatModule.Component), // 36
                typeof(global::Core.Actors.Modules.ToolInteractionModule.Component), // 37
                typeof(global::Core.Actors.Modules.ToolInteractorModule.Component), // 38
                typeof(global::Core.Actors.Modules.ToolModule.Component), // 39
                typeof(global::Core.Actors.Modules.ToolStationModule.Component), // 40
                typeof(global::Core.Actors.Modules.TransitionModule.Component), // 41
                typeof(global::Core.Actors.Modules.VehicleDriverModule.Component), // 42
                typeof(global::Core.Actors.Modules.VehicleModule.Component), // 43
                typeof(global::Core.Actors.Modules.VisBlockerModule.Component), // 44
                typeof(global::Core.Actors.Modules.VisualModule.Component), // 45
                typeof(global::Core.Actors.Modules.WalletModule.Component), // 46
                typeof(global::Core.Actors.Modules.WildlifeActorModule.Component), // 47
                typeof(global::Core.Actors.Modules.ZoneModule.Component), // 48
                typeof(global::Core.Actors.Modules.Interaction.StorageModule.Component), // 49
                typeof(global::Core.Actors.Modules.ActionMapProviderModule.Component), // 50
                typeof(global::Core.Actors.Modules.IconModule.Component), // 51
                typeof(global::Core.Actors.Modules.FitoutModule.Component), // 52
                typeof(global::Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component), // 53
                typeof(global::Core.Actors.GridEmit.GridEmitModuleProvider.Component), // 54
                typeof(global::Core.Actors.Modules.ActorEventProxyProviderModule.Component), // 55
                typeof(global::Core.Sim.Systems.RoutingSystem.Component), // 56
                typeof(global::Core.Actors.Modules.AudioEventModule.Component), // 57
                typeof(global::Core.Actors.Modules.DialogueModule.Component), // 58
                typeof(global::Core.Reactions.ReactionsModule.Component), // 59
                typeof(global::Core.Actors.Modules.ItemModule.Component), // 60
                typeof(global::Core.Bags.BagModule.Component), // 61
                typeof(global::Core.Actors.Modules.ClothingModule.Component), // 62
                typeof(global::Core.Actors.Modules.FishingModule.Component), // 63
                typeof(global::Core.Actors.Modules.Spawning.SpawnHubModule.Component), // 64
                typeof(global::Core.Actors.Modules.Spawning.SpawnerModule.Component), // 65
                typeof(global::Core.Actors.Modules.Spawning.SpawnedActorComponent), // 66
                typeof(global::Core.Calendar.Agenda.Events.AgendaEventActorComponent), // 67
                typeof(global::Core.Actors.Modules.ActionTargetModule.Component), // 68
                typeof(global::Core.Actors.Components.TagsComponent), // 69
                typeof(global::Core.Actors.Modules.ForageModule.Component), // 70
                typeof(global::Core.Actors.Modules.OpenDoorModule.Component), // 71
                typeof(global::Core.Actors.Modules.GarbageBinModule.Component), // 72
                typeof(global::Core.Actors.Components.InteractionComponent), // 73
                typeof(global::Core.Actors.Modules.GrowModule.Component), // 74
                typeof(global::Core.Actors.Types.GrowChildActorType.Component), // 75
                typeof(global::Core.ImportExport.ImportExportModule.Component), // 76
                typeof(global::Core.Actors.Modules.CollectableModule.Component), // 77
                typeof(global::Core.Bags.BaggedComponent), // 78
                typeof(global::Core.Actors.Modules.SpeedBoostModule.Component), // 79
                typeof(global::Core.Actors.Wander.WanderModule.Component), // 80
                typeof(global::Core.Feelings.FeelingsModule.Component), // 81
                typeof(global::Core.Actors.Makers.MakerModule.Component), // 82
                typeof(global::Core.Actors.Modules.AutoForagerModule.Component), // 83
                typeof(global::Core.Actors.Modules.MaintenanceModule.Component), // 84
                typeof(global::Core.Actors.Modules.MaintenanceRepairModule.Component), // 85
                typeof(global::Core.Actors.Modules.BubbleMoundModule.Component), // 86
                typeof(global::Core.Actors.Modules.VisualTransformAttachModule.Component), // 87
                typeof(global::Core.Actors.ActionStage.ActionStageActorType.Component), // 88
                typeof(global::Core.Actors.ActionStage.EmoteProviderModule.Component), // 89
                typeof(global::Core.Actors.Modules.RPSStageModule.Component), // 90
                typeof(global::Core.Actors.Components.CustomisationComponent), // 91
                typeof(global::Core.Loot.LootableModule.Component), // 92
                typeof(global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent), // 93
                typeof(global::Core.Spawning.SpawnableTargetModule.Component), // 94
                typeof(global::Core.NPC.NPCTraitModule.Component), // 95
                typeof(global::Core.Actors.Modules.SpawnZoneModule.Component), // 96
                typeof(global::Core.Actors.Modules.GhostingModule.Component), // 97
                typeof(global::Core.SpawnZoning.SpawnZoneActorType.Component), // 98
                typeof(global::Core.Actors.Modules.ForceVisualVisibleModule.Component), // 99
                typeof(global::Core.Actors.Managed.ManagedOutputModule.Component), // 100
                typeof(global::Core.ImportExport.MiniExportModule.Component), // 101
                typeof(global::Core.UserIcons.UserIconModule.Component), // 102
                typeof(global::Core.Zones.ZoneBlockerModule.Component), // 103
                typeof(global::Core.SpawnZoning.DynamicSpawnZoneComponent), // 104
                typeof(global::Core.Actors.Modules.VehicleDockModule.Component), // 105
                typeof(global::Core.Actors.Modules.ZoneAnchorModule.Component), // 106
                typeof(global::Core.SpawnZoning.SpawnZoneOutputComponent), // 107
                typeof(global::Core.Trader.TraderAreaModule.Component), // 108
                typeof(global::Core.Trader.TraderStallModule.Component), // 109
                typeof(global::Core.Trader.TraderModule.Component), // 110
                typeof(global::Core.Stock.StockDisplayModule.Component), // 111
                typeof(global::Core.Actors.Dockable.DockModule.Component), // 112
                typeof(global::Core.Actors.Modules.PersonalItemModule.Component), // 113
                typeof(global::Core.Actors.Components.LimboComponent), // 114
                typeof(global::Core.NPC.BodyModModule.Component), // 115
                typeof(global::Core.Actors.Types.PlayerActorType.Component), // 116
                typeof(global::Core.Actors.Modules.PlayerModules.WidgetDataModule.Component), // 117
                typeof(global::Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component), // 118
                typeof(global::Core.Actors.Modules.PlayerModules.SeenDataModule.Component), // 119
                typeof(global::Core.ImportExport.ImportDroneModule.Component), // 120
                typeof(global::Core.Actors.Modules.RemoteLogicModule.Component), // 121
                typeof(global::Core.Actors.Modules.FootprintCollisionModifierModule.Component), // 122
                typeof(global::Core.Todo.TodoPinModule.Component), // 123
                typeof(global::Core.Actors.Modules.EGOWalletModule.Component), // 124
                typeof(global::Core.Actors.Modules.WetModule.Component), // 125
                typeof(global::Core.Actors.Modules.ProgressModule.Component), // 126
                typeof(global::Core.Actors.Treasure.TreasureDisplayModule.Component), // 127
                typeof(global::Core.Actors.Treasure.TreasureVariableRangeModule.Component), // 128
                typeof(global::Core.Actors.Treasure.TreasureProxyActorType.Component), // 129
                typeof(global::Core.Actors.Treasure.AmbientTreasureComponent), // 130
                typeof(global::Core.Actors.Treasure.TreasureProxyData.Component), // 131
                typeof(global::Core.Actors.Modules.StinkProviderModule.Component), // 132
                typeof(global::Core.Actors.Modules.StinkReceiverModule.Component), // 133
                typeof(global::Core.Actors.Modules.TutorialStateModule.Component), // 134
                typeof(global::Core.Actors.Modules.PestModule.Component), // 135
                typeof(global::Core.Actors.Modules.SprinklerModule.Component), // 136
                typeof(global::Core.Achievements.AchievementModule.Component), // 137
                typeof(global::Core.Actors.Modules.PlayerLocationHistoryModule.Component), // 138
            };
            typeof(TypeFactory).GetField("SerializedTypes", BindingFlags.Public | BindingFlags.Static)
                .SetValue(null, types);
        }

        [Restores("Core.Types.TypeFactory", "GetIdForType")]
        public static int GetIdForType(Type type)
        {
            if (ReferenceEquals(type, null))
            {
                throw new SystemException("Unable to get id for null type");
            }

            Type[] types = TypeFactory.SerializedTypes;
            if (types != null)
            {
                for (int index = 0; index < types.Length; index++)
                {
                    if (!ReferenceEquals(types[index], null) && types[index].Equals((object)type))
                    {
                        return index;
                    }
                }
            }
            throw new Exception(string.Format("No serialized type id found for {0}", type));
        }

        [Restores("Core.Types.TypeFactory", "GetTypeForId")]
        public static Type GetTypeForId(int id)
        {
            // The native check is strictly greater; equality reaches the array access.
            if (id < 0 || id > TypeFactory.SerializedTypes.Length)
            {
                throw new Exception(string.Format("Id out of bounds exception, no type found with id {0}", id));
            }
            return TypeFactory.SerializedTypes[id];
        }

        [Restores("Core.Types.TypeFactory", "GetTypeInstance")]
        public static T GetTypeInstance<T>(int typeId)
        {
            Type type = TypeFactory.GetTypeForId(typeId);
            object instance = Activator.CreateInstance(type, false);
            if (instance is T value)
            {
                return value;
            }
            throw new Exception(string.Format("Type {0} is not of expected type {1}", type, typeof(T)));
        }
    }
}
