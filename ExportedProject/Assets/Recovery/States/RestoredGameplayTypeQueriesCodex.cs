namespace GGT.Recovery.States
{
    public static class RestoredGameplayTypeQueriesCodex
    {
        [Restores("Jailbreak.JailbreakElementCollection", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Jailbreak.JailbreakElementCollection self) => typeof(global::Jailbreak.JailbreakElementCollection.JailbreakElement);

        [Restores("Core.TownSettings.TownSettingElementCollection", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.TownSettings.TownSettingElementCollection self) => typeof(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement);

        [Restores("Core.Todo.TodoGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.Todo.TodoGroup self) => typeof(global::Core.Todo.TodoElementBase);

        [Restores("Core.TechTree.TechTreeRebuySO/Entry", "GetUniqueType")]
        public static System.Type GetUniqueType(global::Core.TechTree.TechTreeRebuySO.Entry self) => typeof(global::Core.TechTree.TechTreeRebuySO.Entry);

        [Restores("Core.Story.GameFlagCollection", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.Story.GameFlagCollection self) => typeof(global::Core.Story.GameFlagCollectionInstance);

        [Restores("Core.Stats.StatConditionSO/StatConditionGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.Stats.StatConditionSO.StatConditionGroup self) => typeof(global::Core.GameLogic.Logic.Conditions.LogicConditionElement_Owner);

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self) => typeof(global::Core.SpawnZoning.DynamicSpawnZoneComponent);

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self) => typeof(global::Core.SpawnZoning.SpawnZoneActorType.Component);

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self) => typeof(global::Core.SpawnZoning.SpawnZoneOutputComponent);

        [Restores("Core.Seeds.GrowPhasesSource", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.Seeds.GrowPhasesSource self) => typeof(global::Core.Seeds.GrowPhasesSource.Phase);

        [Restores("Core.Rumble.RumbleCollection", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.Rumble.RumbleCollection self) => typeof(global::Core.Rumble.RumbleCollection.RumbleOpData);

        [Restores("Core.ResearchTree.ResearchTreeSO/TreeEntry", "GetUniqueType")]
        public static System.Type GetUniqueType(global::Core.ResearchTree.ResearchTreeSO.TreeEntry self) => typeof(global::Core.ResearchTree.ResearchTreeSO.TreeEntry);

        [Restores("Core.Recipes.RecipeProgressComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Recipes.RecipeProgressComponent self) => typeof(global::Core.Recipes.RecipeProgressComponent);

        [Restores("Core.Level.LevelData/DataElement", "GetUniqueType")]
        public static System.Type GetUniqueType(global::Core.Level.LevelData.DataElement self) => typeof(global::Core.Level.LevelData);

        [Restores("Core.GameLogic.Queries.LogicQueryGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.GameLogic.Queries.LogicQueryGroup self) => typeof(global::Core.GameLogic.Queries.LogicQueryElement);

        [Restores("Core.GameLogic.Logic.Elements.LogicElementGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.GameLogic.Logic.Elements.LogicElementGroup self) => typeof(global::Core.GameLogic.Logic.Elements.LogicElementBase);

        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel", "get_ElementType")]
        public static System.Type GetElementType(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel self) => typeof(global::Core.GameLogic.Logic.Elements.LogicElementBase);

        [Restores("Core.GameLogic.Logic.Conditions.LogicConditionGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.GameLogic.Logic.Conditions.LogicConditionGroup self) => typeof(global::Core.GameLogic.Logic.Conditions.LogicConditionElement);

        [Restores("Core.Feelings.FeelingsDataSource", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.Feelings.FeelingsDataSource self) => typeof(global::Core.Feelings.FeelingsDataSource.Feeling);

        [Restores("Core.Equations.Elements.Groups.EquationGroup", "get_ElementType")]
        public static System.Type GetElementType(global::Core.Equations.Elements.Groups.EquationGroup self) => typeof(global::Core.Equations.Elements.EquationElementBase);

        [Restores("Core.Couriers.CourierComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Couriers.CourierComponent self) => typeof(global::Core.Couriers.CourierComponent);

        [Restores("Core.Calendar.Agenda.Events.AgendaEventActorComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Calendar.Agenda.Events.AgendaEventActorComponent self) => typeof(global::Core.Calendar.Agenda.Events.AgendaEventActorComponent);

        [Restores("Core.Bags.BaggedComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Bags.BaggedComponent self) => typeof(global::Core.Bags.BaggedComponent);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Types.ConstructionActorType.Component self) => typeof(global::Core.Actors.Types.ConstructionActorType.Component);

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Types.GrowChildActorType.Component self) => typeof(global::Core.Actors.Types.GrowChildActorType.Component);

        [Restores("Core.Actors.Types.PlayerActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Types.PlayerActorType.Component self) => typeof(global::Core.Actors.Types.PlayerActorType.Component);

        [Restores("Core.Actors.Treasure.AmbientTreasureComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Treasure.AmbientTreasureComponent self) => typeof(global::Core.Actors.Treasure.AmbientTreasureComponent);

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self) => typeof(global::Core.Actors.Treasure.TreasureProxyActorType.Component);

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Treasure.TreasureProxyData.Component self) => typeof(global::Core.Actors.Treasure.TreasureProxyData.Component);

        [Restores("Core.Actors.Modules.BlackboardComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Modules.BlackboardComponent self) => typeof(global::Core.Actors.Modules.BlackboardComponent);

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Modules.Spawning.SpawnedActorComponent self) => typeof(global::Core.Actors.Modules.Spawning.SpawnedActorComponent);

        [Restores("Core.Actors.Components.LimboComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Components.LimboComponent self) => typeof(global::Core.Actors.Components.LimboComponent);

        [Restores("Core.Actors.Components.PathingComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Components.PathingComponent self) => typeof(global::Core.Actors.Components.PathingComponent);

        [Restores("Core.Actors.Components.ReplenishComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Components.ReplenishComponent self) => typeof(global::Core.Actors.Components.ReplenishComponent);

        [Restores("Core.Actors.Components.TagsComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Components.TagsComponent self) => typeof(global::Core.Actors.Components.TagsComponent);

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self) => typeof(global::Core.Actors.ActionStage.ActionStageActorType.Component);

        [Restores("Core.Actors.ActionStage.Logic.LogicElementGroup_Stage", "get_ElementType")]
        public static System.Type GetElementType(global::Core.Actors.ActionStage.Logic.LogicElementGroup_Stage self) => typeof(global::Core.GameLogic.Logic.Elements.LogicElementBase);

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "get_SystemType")]
        public static System.Type GetSystemType(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self) => typeof(global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent);

        [Restores("Core.Actors.Actions.Positions.Collections.TriggerAngleCollection", "GetInstanceType")]
        public static System.Type GetInstanceType(global::Core.Actors.Actions.Positions.Collections.TriggerAngleCollection self) => typeof(global::Core.Common.Data.Types.IntDataInstance);

    }
}
