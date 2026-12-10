using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredForageRuntimeRoutingCodex
    {
        [Restores("Core.Sim.Systems.ForageSystem", "ProcessForageModule")]
        public static void ProcessForageModule(ForageSystem self, int actorId, int currentTime)
        {
            var forage = ForageModule.Component.Components.Get(actorId);
            forage.UpdateReplenish(currentTime);
        }

        [Restores("Core.Sim.Systems.ForageSystem", "IsFull")]
        public static bool IsFull(ref AutoForagerModule.Component autoForager)
        {
            var output = autoForager.Source.StorageOut.GetActor(autoForager.ActorId);
            return StorageModule.Component.Components.TryGet(output.Id, out var storage) && storage.IsFull;
        }
    }
}
