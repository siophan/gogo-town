using Core.Actors;
using Core.Networking;
using System.Collections.Generic;

namespace GGT.Recovery.States
{
    public static class RestoredComponentCleanupEntriesCodex
    {
        [Restores("Core.Calendar.Agenda.Events.AgendaEventActorComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Calendar.Agenda.Events.AgendaEventActorComponent self) =>
            ComponentCollection<global::Core.Calendar.Agenda.Events.AgendaEventActorComponent>.GetComponentsCopy(global::Core.Calendar.Agenda.Events.AgendaEventActorComponent.Components);

        [Restores("Core.Calendar.Agenda.Events.AgendaEventActorComponent", "Remove")]
        public static void Remove(ref global::Core.Calendar.Agenda.Events.AgendaEventActorComponent self, int actorId) =>
            global::Core.Calendar.Agenda.Events.AgendaEventActorComponent.Components.Remove(actorId, false);

        [Restores("Core.Calendar.Agenda.Events.AgendaEventActorComponent", ".cctor")]
        public static void InitializeCore_Calendar_Agenda_Events_AgendaEventActorComponent()
        {
            global::Core.Calendar.Agenda.Events.AgendaEventActorComponent.Components = new ComponentCollection<global::Core.Calendar.Agenda.Events.AgendaEventActorComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Bags.BaggedComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Bags.BaggedComponent self) =>
            ComponentCollection<global::Core.Bags.BaggedComponent>.GetComponentsCopy(global::Core.Bags.BaggedComponent.Components);

        [Restores("Core.Bags.BaggedComponent", "Remove")]
        public static void Remove(ref global::Core.Bags.BaggedComponent self, int actorId) =>
            global::Core.Bags.BaggedComponent.Components.Remove(actorId, false);

        [Restores("Core.Bags.BaggedComponent", ".cctor")]
        public static void InitializeCore_Bags_BaggedComponent()
        {
            global::Core.Bags.BaggedComponent.Components = new ComponentCollection<global::Core.Bags.BaggedComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Types.ConstructionActorType.Component self) =>
            ComponentCollection<global::Core.Actors.Types.ConstructionActorType.Component>.GetComponentsCopy(global::Core.Actors.Types.ConstructionActorType.Component.Components);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.Types.ConstructionActorType.Component self, int actorId) =>
            global::Core.Actors.Types.ConstructionActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", ".cctor")]
        public static void InitializeCore_Actors_Types_ConstructionActorType_Component()
        {
            global::Core.Actors.Types.ConstructionActorType.Component.Components = new ComponentCollection<global::Core.Actors.Types.ConstructionActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
            global::Core.Actors.Types.ConstructionActorType.Component.__f_s_animateBuildDuration() = 4;
        }

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Treasure.AmbientTreasureComponent self) =>
            ComponentCollection<global::Core.Actors.Treasure.AmbientTreasureComponent>.GetComponentsCopy(global::Core.Actors.Treasure.AmbientTreasureComponent.Components);

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Treasure.AmbientTreasureComponent self, int actorId) =>
            global::Core.Actors.Treasure.AmbientTreasureComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", ".cctor")]
        public static void InitializeCore_Actors_Treasure_AmbientTreasureComponent()
        {
            global::Core.Actors.Treasure.AmbientTreasureComponent.Components = new ComponentCollection<global::Core.Actors.Treasure.AmbientTreasureComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "IsValidComponent")]
        public static bool IsValid(ref global::Core.Actors.Treasure.TreasureProxyData.Component self) =>
            (object)self.Source != null;

        [Restores("Core.Actors.Modules.BlackboardComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Modules.BlackboardComponent self) =>
            ComponentCollection<global::Core.Actors.Modules.BlackboardComponent>.GetComponentsCopy(global::Core.Actors.Modules.BlackboardComponent.Components);

        [Restores("Core.Actors.Modules.BlackboardComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Modules.BlackboardComponent self, int actorId) =>
            global::Core.Actors.Modules.BlackboardComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Modules.BlackboardComponent", ".cctor")]
        public static void InitializeCore_Actors_Modules_BlackboardComponent()
        {
            global::Core.Actors.Modules.BlackboardComponent.Components = new ComponentCollection<global::Core.Actors.Modules.BlackboardComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Modules.Spawning.SpawnedActorComponent self) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnedActorComponent>.GetComponentsCopy(global::Core.Actors.Modules.Spawning.SpawnedActorComponent.Components);

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Modules.Spawning.SpawnedActorComponent self, int actorId) =>
            global::Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Components.ActorComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Components.ActorComponent self) =>
            ComponentCollection<global::Core.Actors.Components.ActorComponent>.GetComponentsCopy(global::Core.Actors.Components.ActorComponent.Components);

        // Owners of synthetic methods copied from IActorComponent before its native default was restored.
        public const string DefaultValidityOwners =
            "Core.Achievements.AchievementModule/Component|" +
            "Core.Actors.ActionStage.ActionStageActorType/Component|" +
            "Core.Actors.ActionStage.EmoteProviderModule/Component|" +
            "Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent|" +
            "Core.Actors.Components.ActorComponent|" +
            "Core.Actors.Components.InteractionComponent|" +
            "Core.Actors.Components.PathingComponent|" +
            "Core.Actors.Components.ReplenishComponent|" +
            "Core.Actors.Components.TagsComponent|" +
            "Core.Actors.Modules.BlackboardComponent|" +
            "Core.Actors.Modules.BubbleMoundModule/Component|" +
            "Core.Actors.Modules.EGOWalletModule/Component|" +
            "Core.Actors.Modules.FluxModule/Component|" +
            "Core.Actors.Modules.FootprintModule/Component|" +
            "Core.Actors.Modules.GhostingModule/Component|" +
            "Core.Actors.Modules.MaintenanceModule/Component|" +
            "Core.Actors.Modules.MaintenanceRepairModule/Component|" +
            "Core.Actors.Modules.OpenDoorModule/Component|" +
            "Core.Actors.Modules.PlayerLocationHistoryModule/Component|" +
            "Core.Actors.Modules.PositionModule/Component|" +
            "Core.Actors.Modules.RotationModule/Component|" +
            "Core.Actors.Modules.ScareWildlifeModule/Component|" +
            "Core.Actors.Modules.Spawning.SpawnHubModule/Component|" +
            "Core.Actors.Modules.Spawning.SpawnedActorComponent|" +
            "Core.Actors.Modules.Spawning.SpawnerModule/Component|" +
            "Core.Actors.Modules.StinkProviderModule/Component|" +
            "Core.Actors.Modules.StinkReceiverModule/Component|" +
            "Core.Actors.Modules.TransitionModule/Component|" +
            "Core.Actors.Modules.TutorialStateModule/Component|" +
            "Core.Actors.Modules.VehicleDockModule/Component|" +
            "Core.Actors.Modules.VehicleModule/Component|" +
            "Core.Actors.Modules.WalletModule/Component|" +
            "Core.Actors.Modules.WetModule/Component|" +
            "Core.Actors.Treasure.AmbientTreasureComponent|" +
            "Core.Actors.Treasure.TreasureProxyActorType/Component|" +
            "Core.Actors.Types.ConstructionActorType/Component|" +
            "Core.Actors.Types.GrowChildActorType/Component|" +
            "Core.Actors.Types.PlayerActorType/Component|" +
            "Core.Actors.Wander.WanderModule/Component|" +
            "Core.Bags.BaggedComponent|" +
            "Core.Calendar.Agenda.Events.AgendaEventActorComponent|" +
            "Core.Couriers.CourierComponent|" +
            "Core.Feelings.FeelingsModule/Component|" +
            "Core.NPC.BodyModModule/Component|" +
            "Core.NPC.NPCTraitModule/Component|" +
            "Core.Recipes.RecipeProgressComponent|" +
            "Core.Sim.Systems.RoutingSystem/Component|" +
            "Core.SpawnZoning.DynamicSpawnZoneComponent|" +
            "Core.SpawnZoning.SpawnZoneActorType/Component|" +
            "Core.SpawnZoning.SpawnZoneOutputComponent|" +
            "Core.Todo.TodoPinModule/Component";
    }
}
