using Core.Actors;
using Core.Actors.Makers;
using Core.Sim.Systems;
using Unity.Profiling;

namespace GGT.Recovery.States
{
    public static class RestoredMakerSchedulingRuntimeCodex
    {
        private const string Type = "Core.Actors.Makers.MakerSystem";

        [Restores(Type, ".ctor")]
        public static void Construct(MakerSystem self)
        {
            // The exported constructor retains SimSystem(null). Its native string
            // argument changes these two fields; other base initializers already run.
            SimSystem.__bf_Id(self) = "Maker";
            self.ProfileMarker = new ProfilerMarker("Maker System");
        }

        [Restores(Type, "TickInternal")]
        public static void Tick(MakerSystem self)
        {
            self.Data.ActorCache.Clear();
            MakerModule.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache)
            {
                // Original branch exits the whole tick at the first disabled actor.
                if (!DisabledActors.CanProcessActions(actorId, false))
                    return;
                self.UpdateMaker(actorId);
            }
        }
    }
}
