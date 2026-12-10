using Core.Actors;
using Core.Networking;
using System.Collections.Generic;

namespace GGT.Recovery.States
{
    public static class RestoredComponentRegistriesCodex
    {
        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", ".cctor")]
        public static void InitializeCore_Actors_ActionStage_ActionStageActorType_Component()
        {
            global::Core.Actors.ActionStage.ActionStageActorType.Component.Components = new ComponentCollection<global::Core.Actors.ActionStage.ActionStageActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self) =>
            global::Core.Actors.ActionStage.ActionStageActorType.Component.Components.ClearComponents();

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self) =>
            ComponentCollection<global::Core.Actors.ActionStage.ActionStageActorType.Component>.GetComponentsCopy(global::Core.Actors.ActionStage.ActionStageActorType.Component.Components);

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self, int actorId) =>
            global::Core.Actors.ActionStage.ActionStageActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.ActionStage.ActionStageActorType.Component>.SetComponents(global::Core.Actors.ActionStage.ActionStageActorType.Component.Components, components);

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", ".cctor")]
        public static void InitializeCore_Actors_Actions_Scheduling_Components_IndustryWorkComponent()
        {
            global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components = new ComponentCollection<global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self) =>
            global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components.ClearComponents();

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self) =>
            ComponentCollection<global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent>.GetComponentsCopy(global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components);

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self, int actorId) =>
            global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent>.SetComponents(global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components, components);

        [Restores("Core.Actors.Components.LimboComponent", ".cctor")]
        public static void InitializeCore_Actors_Components_LimboComponent()
        {
            global::Core.Actors.Components.LimboComponent.Components = new ComponentCollection<global::Core.Actors.Components.LimboComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Components.LimboComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Components.LimboComponent self) =>
            global::Core.Actors.Components.LimboComponent.Components.ClearComponents();

        [Restores("Core.Actors.Components.LimboComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Components.LimboComponent self) =>
            ComponentCollection<global::Core.Actors.Components.LimboComponent>.GetComponentsCopy(global::Core.Actors.Components.LimboComponent.Components);

        [Restores("Core.Actors.Components.LimboComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Components.LimboComponent self, int actorId) =>
            global::Core.Actors.Components.LimboComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Components.LimboComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Components.LimboComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Components.LimboComponent>.SetComponents(global::Core.Actors.Components.LimboComponent.Components, components);

        [Restores("Core.Actors.Components.ReplenishComponent", ".cctor")]
        public static void InitializeCore_Actors_Components_ReplenishComponent()
        {
            global::Core.Actors.Components.ReplenishComponent.Components = new ComponentCollection<global::Core.Actors.Components.ReplenishComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Components.ReplenishComponent self) =>
            global::Core.Actors.Components.ReplenishComponent.Components.ClearComponents();

        [Restores("Core.Actors.Components.ReplenishComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Components.ReplenishComponent self) =>
            ComponentCollection<global::Core.Actors.Components.ReplenishComponent>.GetComponentsCopy(global::Core.Actors.Components.ReplenishComponent.Components);

        [Restores("Core.Actors.Components.ReplenishComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Components.ReplenishComponent self, int actorId) =>
            global::Core.Actors.Components.ReplenishComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Components.ReplenishComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Components.ReplenishComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Components.ReplenishComponent>.SetComponents(global::Core.Actors.Components.ReplenishComponent.Components, components);

        [Restores("Core.Actors.Components.TagsComponent", ".cctor")]
        public static void InitializeCore_Actors_Components_TagsComponent()
        {
            global::Core.Actors.Components.TagsComponent.Components = new ComponentCollection<global::Core.Actors.Components.TagsComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Components.TagsComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Components.TagsComponent self) =>
            global::Core.Actors.Components.TagsComponent.Components.ClearComponents();

        [Restores("Core.Actors.Components.TagsComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Components.TagsComponent self) =>
            ComponentCollection<global::Core.Actors.Components.TagsComponent>.GetComponentsCopy(global::Core.Actors.Components.TagsComponent.Components);

        [Restores("Core.Actors.Components.TagsComponent", "Remove")]
        public static void Remove(ref global::Core.Actors.Components.TagsComponent self, int actorId) =>
            global::Core.Actors.Components.TagsComponent.Components.Remove(actorId, false);

        [Restores("Core.Actors.Components.TagsComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Components.TagsComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Components.TagsComponent>.SetComponents(global::Core.Actors.Components.TagsComponent.Components, components);

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", ".cctor")]
        public static void InitializeCore_Actors_Treasure_TreasureProxyActorType_Component()
        {
            global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components = new ComponentCollection<global::Core.Actors.Treasure.TreasureProxyActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self) =>
            global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components.ClearComponents();

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyActorType.Component>.GetComponentsCopy(global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components);

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self, int actorId) =>
            global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyActorType.Component>.SetComponents(global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components, components);

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", ".cctor")]
        public static void InitializeCore_Actors_Treasure_TreasureProxyData_Component()
        {
            global::Core.Actors.Treasure.TreasureProxyData.Component.Components = new ComponentCollection<global::Core.Actors.Treasure.TreasureProxyData.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Treasure.TreasureProxyData.Component self) =>
            global::Core.Actors.Treasure.TreasureProxyData.Component.Components.ClearComponents();

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Treasure.TreasureProxyData.Component self) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyData.Component>.GetComponentsCopy(global::Core.Actors.Treasure.TreasureProxyData.Component.Components);

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, int actorId) =>
            global::Core.Actors.Treasure.TreasureProxyData.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Treasure.TreasureProxyData.Component>.SetComponents(global::Core.Actors.Treasure.TreasureProxyData.Component.Components, components);

        [Restores("Core.Actors.Types.GrowChildActorType/Component", ".cctor")]
        public static void InitializeCore_Actors_Types_GrowChildActorType_Component()
        {
            global::Core.Actors.Types.GrowChildActorType.Component.Components = new ComponentCollection<global::Core.Actors.Types.GrowChildActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Types.GrowChildActorType.Component self) =>
            global::Core.Actors.Types.GrowChildActorType.Component.Components.ClearComponents();

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Types.GrowChildActorType.Component self) =>
            ComponentCollection<global::Core.Actors.Types.GrowChildActorType.Component>.GetComponentsCopy(global::Core.Actors.Types.GrowChildActorType.Component.Components);

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.Types.GrowChildActorType.Component self, int actorId) =>
            global::Core.Actors.Types.GrowChildActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Types.GrowChildActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Types.GrowChildActorType.Component>.SetComponents(global::Core.Actors.Types.GrowChildActorType.Component.Components, components);

        [Restores("Core.Actors.Types.PlayerActorType/Component", ".cctor")]
        public static void InitializeCore_Actors_Types_PlayerActorType_Component()
        {
            global::Core.Actors.Types.PlayerActorType.Component.Components = new ComponentCollection<global::Core.Actors.Types.PlayerActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Actors.Types.PlayerActorType/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Actors.Types.PlayerActorType.Component self) =>
            global::Core.Actors.Types.PlayerActorType.Component.Components.ClearComponents();

        [Restores("Core.Actors.Types.PlayerActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Actors.Types.PlayerActorType.Component self) =>
            ComponentCollection<global::Core.Actors.Types.PlayerActorType.Component>.GetComponentsCopy(global::Core.Actors.Types.PlayerActorType.Component.Components);

        [Restores("Core.Actors.Types.PlayerActorType/Component", "Remove")]
        public static void Remove(ref global::Core.Actors.Types.PlayerActorType.Component self, int actorId) =>
            global::Core.Actors.Types.PlayerActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.Actors.Types.PlayerActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.Actors.Types.PlayerActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Actors.Types.PlayerActorType.Component>.SetComponents(global::Core.Actors.Types.PlayerActorType.Component.Components, components);

        [Restores("Core.Couriers.CourierComponent", ".cctor")]
        public static void InitializeCore_Couriers_CourierComponent()
        {
            global::Core.Couriers.CourierComponent.Components = new ComponentCollection<global::Core.Couriers.CourierComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Couriers.CourierComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Couriers.CourierComponent self) =>
            global::Core.Couriers.CourierComponent.Components.ClearComponents();

        [Restores("Core.Couriers.CourierComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Couriers.CourierComponent self) =>
            ComponentCollection<global::Core.Couriers.CourierComponent>.GetComponentsCopy(global::Core.Couriers.CourierComponent.Components);

        [Restores("Core.Couriers.CourierComponent", "Remove")]
        public static void Remove(ref global::Core.Couriers.CourierComponent self, int actorId) =>
            global::Core.Couriers.CourierComponent.Components.Remove(actorId, false);

        [Restores("Core.Couriers.CourierComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Couriers.CourierComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Couriers.CourierComponent>.SetComponents(global::Core.Couriers.CourierComponent.Components, components);

        [Restores("Core.Recipes.RecipeProgressComponent", ".cctor")]
        public static void InitializeCore_Recipes_RecipeProgressComponent()
        {
            global::Core.Recipes.RecipeProgressComponent.Components = new ComponentCollection<global::Core.Recipes.RecipeProgressComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.Recipes.RecipeProgressComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.Recipes.RecipeProgressComponent self) =>
            global::Core.Recipes.RecipeProgressComponent.Components.ClearComponents();

        [Restores("Core.Recipes.RecipeProgressComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.Recipes.RecipeProgressComponent self) =>
            ComponentCollection<global::Core.Recipes.RecipeProgressComponent>.GetComponentsCopy(global::Core.Recipes.RecipeProgressComponent.Components);

        [Restores("Core.Recipes.RecipeProgressComponent", "Remove")]
        public static void Remove(ref global::Core.Recipes.RecipeProgressComponent self, int actorId) =>
            global::Core.Recipes.RecipeProgressComponent.Components.Remove(actorId, false);

        [Restores("Core.Recipes.RecipeProgressComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.Recipes.RecipeProgressComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.Recipes.RecipeProgressComponent>.SetComponents(global::Core.Recipes.RecipeProgressComponent.Components, components);

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", ".cctor")]
        public static void InitializeCore_SpawnZoning_DynamicSpawnZoneComponent()
        {
            global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components = new ComponentCollection<global::Core.SpawnZoning.DynamicSpawnZoneComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self) =>
            global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.ClearComponents();

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self) =>
            ComponentCollection<global::Core.SpawnZoning.DynamicSpawnZoneComponent>.GetComponentsCopy(global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components);

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "Remove")]
        public static void Remove(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, int actorId) =>
            global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.Remove(actorId, false);

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.SpawnZoning.DynamicSpawnZoneComponent>.SetComponents(global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components, components);

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", ".cctor")]
        public static void InitializeCore_SpawnZoning_SpawnZoneActorType_Component()
        {
            global::Core.SpawnZoning.SpawnZoneActorType.Component.Components = new ComponentCollection<global::Core.SpawnZoning.SpawnZoneActorType.Component> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "ClearComponents")]
        public static void ClearComponents(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self) =>
            global::Core.SpawnZoning.SpawnZoneActorType.Component.Components.ClearComponents();

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneActorType.Component>.GetComponentsCopy(global::Core.SpawnZoning.SpawnZoneActorType.Component.Components);

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "Remove")]
        public static void Remove(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self, int actorId) =>
            global::Core.SpawnZoning.SpawnZoneActorType.Component.Components.Remove(actorId, false);

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "SetComponents")]
        public static void SetComponents(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneActorType.Component>.SetComponents(global::Core.SpawnZoning.SpawnZoneActorType.Component.Components, components);

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", ".cctor")]
        public static void InitializeCore_SpawnZoning_SpawnZoneOutputComponent()
        {
            global::Core.SpawnZoning.SpawnZoneOutputComponent.Components = new ComponentCollection<global::Core.SpawnZoning.SpawnZoneOutputComponent> { SerializedComponentId = (SerializedComponentId)(-1) };
        }

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "ClearComponents")]
        public static void ClearComponents(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self) =>
            global::Core.SpawnZoning.SpawnZoneOutputComponent.Components.ClearComponents();

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> GetComponentsCopy(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneOutputComponent>.GetComponentsCopy(global::Core.SpawnZoning.SpawnZoneOutputComponent.Components);

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "Remove")]
        public static void Remove(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self, int actorId) =>
            global::Core.SpawnZoning.SpawnZoneOutputComponent.Components.Remove(actorId, false);

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "SetComponents")]
        public static void SetComponents(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<global::Core.SpawnZoning.SpawnZoneOutputComponent>.SetComponents(global::Core.SpawnZoning.SpawnZoneOutputComponent.Components, components);

    }
}
