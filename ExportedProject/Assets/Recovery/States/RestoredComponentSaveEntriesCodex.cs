using Core.Actors;
using Core.Serialization;
using System.Collections.Generic;

namespace GGT.Recovery.States
{
    public static class RestoredComponentSaveEntriesCodex
    {
        [Restores("Core.Recipes.RecipeProgressComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Recipes.RecipeProgressComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Recipes.RecipeProgressComponent>.WriteComponents(global::Core.Recipes.RecipeProgressComponent.Components, serializer, version);

        [Restores("Core.Couriers.CourierComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Couriers.CourierComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Couriers.CourierComponent>.WriteComponents(global::Core.Couriers.CourierComponent.Components, serializer, version);

        [Restores("Core.Actors.Modules.BlackboardComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Modules.BlackboardComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Modules.BlackboardComponent>.WriteComponents(global::Core.Actors.Modules.BlackboardComponent.Components, serializer, version);

        [Restores("Core.Actors.Components.ActorComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Components.ActorComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Components.ActorComponent>.WriteComponents(global::Core.Actors.Components.ActorComponent.Components, serializer, version);

        [Restores("Core.Actors.Components.ReplenishComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Components.ReplenishComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Components.ReplenishComponent>.WriteComponents(global::Core.Actors.Components.ReplenishComponent.Components, serializer, version);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Types.ConstructionActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Types.ConstructionActorType.Component>.WriteComponents(global::Core.Actors.Types.ConstructionActorType.Component.Components, serializer, version);

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Modules.Spawning.SpawnedActorComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnedActorComponent>.WriteComponents(global::Core.Actors.Modules.Spawning.SpawnedActorComponent.Components, serializer, version);

        [Restores("Core.Actors.Components.TagsComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Components.TagsComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Components.TagsComponent>.WriteComponents(global::Core.Actors.Components.TagsComponent.Components, serializer, version);

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Types.GrowChildActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Types.GrowChildActorType.Component>.WriteComponents(global::Core.Actors.Types.GrowChildActorType.Component.Components, serializer, version);

        [Restores("Core.Bags.BaggedComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Bags.BaggedComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Bags.BaggedComponent>.WriteComponents(global::Core.Bags.BaggedComponent.Components, serializer, version);

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.ActionStage.ActionStageActorType.Component>.WriteComponents(global::Core.Actors.ActionStage.ActionStageActorType.Component.Components, serializer, version);

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent>.WriteComponents(global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components, serializer, version);

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneActorType.Component>.WriteComponents(global::Core.SpawnZoning.SpawnZoneActorType.Component.Components, serializer, version);

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.SpawnZoning.DynamicSpawnZoneComponent>.WriteComponents(global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components, serializer, version);

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneOutputComponent>.WriteComponents(global::Core.SpawnZoning.SpawnZoneOutputComponent.Components, serializer, version);

        [Restores("Core.Actors.Components.LimboComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Components.LimboComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Components.LimboComponent>.WriteComponents(global::Core.Actors.Components.LimboComponent.Components, serializer, version);

        [Restores("Core.Actors.Types.PlayerActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Types.PlayerActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Types.PlayerActorType.Component>.WriteComponents(global::Core.Actors.Types.PlayerActorType.Component.Components, serializer, version);

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyActorType.Component>.WriteComponents(global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components, serializer, version);

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Treasure.AmbientTreasureComponent self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Treasure.AmbientTreasureComponent>.WriteComponents(global::Core.Actors.Treasure.AmbientTreasureComponent.Components, serializer, version);

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "WriteComponents")]
        public static void WriteComponents(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, Serializer serializer, int version) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyData.Component>.WriteComponents(global::Core.Actors.Treasure.TreasureProxyData.Component.Components, serializer, version);

        [Restores("Core.Actors.Modules.BlackboardComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Modules.BlackboardComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Modules.BlackboardComponent>.SetComponents(global::Core.Actors.Modules.BlackboardComponent.Components, components);

        [Restores("Core.Actors.Components.ActorComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Components.ActorComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Components.ActorComponent>.SetComponents(global::Core.Actors.Components.ActorComponent.Components, components);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Types.ConstructionActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Types.ConstructionActorType.Component>.SetComponents(global::Core.Actors.Types.ConstructionActorType.Component.Components, components);

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Modules.Spawning.SpawnedActorComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Modules.Spawning.SpawnedActorComponent>.SetComponents(global::Core.Actors.Modules.Spawning.SpawnedActorComponent.Components, components);

        [Restores("Core.Bags.BaggedComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Bags.BaggedComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Bags.BaggedComponent>.SetComponents(global::Core.Bags.BaggedComponent.Components, components);

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Treasure.AmbientTreasureComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Treasure.AmbientTreasureComponent>.SetComponents(global::Core.Actors.Treasure.AmbientTreasureComponent.Components, components);

    }
}
