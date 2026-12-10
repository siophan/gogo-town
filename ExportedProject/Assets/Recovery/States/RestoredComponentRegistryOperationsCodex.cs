using Core.Actors;

namespace GGT.Recovery.States
{
    public static class RestoredComponentRegistryOperationsCodex
    {
        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "TryGet")]
        public static bool TryGet(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, int id)
        {
            return global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "Add")]
        public static void Add(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, int id, bool replace)
        {
            global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.Add(id, self, replace, false);
        }

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "Commit")]
        public static void Commit(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, bool notify)
        {
            global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.Commit(self, notify);
        }

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "TryGetInChildren")]
        public static bool TryGetInChildren(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self, int parent, out IActorComponent value, out int id)
        {
            bool found = global::Core.SpawnZoning.DynamicSpawnZoneComponent.Components.TryGetInChildren(parent, out global::Core.SpawnZoning.DynamicSpawnZoneComponent child, out id);
            value = child;
            return found;
        }

        [Restores("Core.SpawnZoning.DynamicSpawnZoneComponent", "Dispose")]
        public static void Dispose(ref global::Core.SpawnZoning.DynamicSpawnZoneComponent self)
        {
            self.Commit(true);
        }

        [Restores("Core.SpawnZoning.SpawnZoneActorType/Component", "TryGet")]
        public static bool TryGet(ref global::Core.SpawnZoning.SpawnZoneActorType.Component self, int id)
        {
            return global::Core.SpawnZoning.SpawnZoneActorType.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.SpawnZoning.SpawnZoneOutputComponent", "TryGet")]
        public static bool TryGet(ref global::Core.SpawnZoning.SpawnZoneOutputComponent self, int id)
        {
            return global::Core.SpawnZoning.SpawnZoneOutputComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Recipes.RecipeProgressComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Recipes.RecipeProgressComponent self, int id)
        {
            return global::Core.Recipes.RecipeProgressComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Couriers.CourierComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Couriers.CourierComponent self, int id)
        {
            return global::Core.Couriers.CourierComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Couriers.CourierComponent", "Add")]
        public static void Add(ref global::Core.Couriers.CourierComponent self, int id, bool replace)
        {
            global::Core.Couriers.CourierComponent.Components.Add(id, self, replace, false);
        }

        [Restores("Core.Couriers.CourierComponent", "Commit")]
        public static void Commit(ref global::Core.Couriers.CourierComponent self, bool notify)
        {
            global::Core.Couriers.CourierComponent.Components.Commit(self, notify);
        }

        [Restores("Core.Couriers.CourierComponent", "TryGetInChildren")]
        public static bool TryGetInChildren(ref global::Core.Couriers.CourierComponent self, int parent, out IActorComponent value, out int id)
        {
            bool found = global::Core.Couriers.CourierComponent.Components.TryGetInChildren(parent, out global::Core.Couriers.CourierComponent child, out id);
            value = child;
            return found;
        }

        [Restores("Core.Couriers.CourierComponent", "Dispose")]
        public static void Dispose(ref global::Core.Couriers.CourierComponent self)
        {
            self.Commit(true);
        }

        [Restores("Core.Actors.Types.GrowChildActorType/Component", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Types.GrowChildActorType.Component self, int id)
        {
            return global::Core.Actors.Types.GrowChildActorType.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Types.PlayerActorType/Component", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Types.PlayerActorType.Component self, int id)
        {
            return global::Core.Actors.Types.PlayerActorType.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Treasure.TreasureProxyActorType/Component", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Treasure.TreasureProxyActorType.Component self, int id)
        {
            return global::Core.Actors.Treasure.TreasureProxyActorType.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, int id)
        {
            return global::Core.Actors.Treasure.TreasureProxyData.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "Add")]
        public static void Add(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, int id, bool replace)
        {
            global::Core.Actors.Treasure.TreasureProxyData.Component.Components.Add(id, self, replace, false);
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "Commit")]
        public static void Commit(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, bool notify)
        {
            global::Core.Actors.Treasure.TreasureProxyData.Component.Components.Commit(self, notify);
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "TryGetInChildren")]
        public static bool TryGetInChildren(ref global::Core.Actors.Treasure.TreasureProxyData.Component self, int parent, out IActorComponent value, out int id)
        {
            bool found = global::Core.Actors.Treasure.TreasureProxyData.Component.Components.TryGetInChildren(parent, out global::Core.Actors.Treasure.TreasureProxyData.Component child, out id);
            value = child;
            return found;
        }

        [Restores("Core.Actors.Treasure.TreasureProxyData/Component", "Dispose")]
        public static void Dispose(ref global::Core.Actors.Treasure.TreasureProxyData.Component self)
        {
            self.Commit(true);
        }

        [Restores("Core.Actors.Components.LimboComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Components.LimboComponent self, int id)
        {
            return global::Core.Actors.Components.LimboComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Components.ReplenishComponent self, int id)
        {
            return global::Core.Actors.Components.ReplenishComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "Add")]
        public static void Add(ref global::Core.Actors.Components.ReplenishComponent self, int id, bool replace)
        {
            global::Core.Actors.Components.ReplenishComponent.Components.Add(id, self, replace, false);
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "Commit")]
        public static void Commit(ref global::Core.Actors.Components.ReplenishComponent self, bool notify)
        {
            global::Core.Actors.Components.ReplenishComponent.Components.Commit(self, notify);
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "TryGetInChildren")]
        public static bool TryGetInChildren(ref global::Core.Actors.Components.ReplenishComponent self, int parent, out IActorComponent value, out int id)
        {
            bool found = global::Core.Actors.Components.ReplenishComponent.Components.TryGetInChildren(parent, out global::Core.Actors.Components.ReplenishComponent child, out id);
            value = child;
            return found;
        }

        [Restores("Core.Actors.Components.ReplenishComponent", "Dispose")]
        public static void Dispose(ref global::Core.Actors.Components.ReplenishComponent self)
        {
            self.Commit(true);
        }

        [Restores("Core.Actors.Components.TagsComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Components.TagsComponent self, int id)
        {
            return global::Core.Actors.Components.TagsComponent.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Components.TagsComponent", "Add")]
        public static void Add(ref global::Core.Actors.Components.TagsComponent self, int id, bool replace)
        {
            global::Core.Actors.Components.TagsComponent.Components.Add(id, self, replace, false);
        }

        [Restores("Core.Actors.Components.TagsComponent", "Commit")]
        public static void Commit(ref global::Core.Actors.Components.TagsComponent self, bool notify)
        {
            global::Core.Actors.Components.TagsComponent.Components.Commit(self, notify);
        }

        [Restores("Core.Actors.Components.TagsComponent", "TryGetInChildren")]
        public static bool TryGetInChildren(ref global::Core.Actors.Components.TagsComponent self, int parent, out IActorComponent value, out int id)
        {
            bool found = global::Core.Actors.Components.TagsComponent.Components.TryGetInChildren(parent, out global::Core.Actors.Components.TagsComponent child, out id);
            value = child;
            return found;
        }

        [Restores("Core.Actors.Components.TagsComponent", "Dispose")]
        public static void Dispose(ref global::Core.Actors.Components.TagsComponent self)
        {
            self.Commit(true);
        }

        [Restores("Core.Actors.ActionStage.ActionStageActorType/Component", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.ActionStage.ActionStageActorType.Component self, int id)
        {
            return global::Core.Actors.ActionStage.ActionStageActorType.Component.Components.TryGet(id, out self);
        }

        [Restores("Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent", "TryGet")]
        public static bool TryGet(ref global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent self, int id)
        {
            return global::Core.Actors.Actions.Scheduling.Components.IndustryWorkComponent.Components.TryGet(id, out self);
        }

    }
}
