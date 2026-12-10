using Core.Actors.Types;
using Core.Actors.Modules.Interaction;
using Core.Couriers;
using Core.Actors;
using Core.Sim.Systems;
using Construction = Core.Actors.Types.ConstructionActorType.Component;

namespace GGT.Recovery.States
{
    // ConstructionSystem native resource phase. Collection lookups intentionally preserve
    // their original out values even when no matching storage is found.
    public static class RestoredConstructionResourcesRuntimeCodex
    {
        private const string Type = "Core.Sim.Systems.ConstructionSystem";

        [Restores(Type, "AreAllResourcesAdded")]
        public static bool AreAllResourcesAdded(ConstructionSystem self, Construction construction)
        {
            StorageModule.Component.Components.TryGetInChildren(construction.ActorId, out var storage, out int storageActor);
            foreach (var ingredient in construction.ConstructionCost)
            {
                if (storage.StoredItems.GetQuantity(ingredient.Item) < ingredient.Quantity)
                    return false;
            }
            return true;
        }

        [Restores(Type, "OnAllResourcesAdded")]
        public static void OnAllResourcesAdded(ConstructionSystem self, ref Construction construction)
        {
            construction.State = Construction.EState.BenchesComplete;
        }

        [Restores(Type, "ConsumeResources")]
        public static void ConsumeResources(ConstructionSystem self, ref Construction construction)
        {
            StorageModule.Component.Components.TryGetInChildren(construction.ActorId, out var storage, out int storageActor);
            StorageModule.Component.ConsumeAll(storageActor);
            self.DisableConstructionStorage(ref construction);
        }

        [Restores(Type, "CaptureConstructionStorage")]
        public static void CaptureConstructionStorage(ConstructionSystem self, ref Construction construction)
        {
            StorageModule.Component.Components.TryGetInChildren(construction.ActorId, out var storage, out int storageActor);
            construction.StorageActor = storageActor;
        }

        [Restores(Type, "DisableConstructionStorage")]
        public static void DisableConstructionStorage(ConstructionSystem self, ref Construction construction)
        {
            ActorManager.Instance.DestroyActor(construction.StorageActor, false);
            construction.StorageActor = -1;
            if (CourierClientModule.Component.Components.TryGet(construction.ActorId, out var client))
            {
                client.DisableOrders = true;
                client.CancelAllOrders(false);
                CourierClientModule.Component.Components.Commit(client, true);
            }
        }
    }
}
