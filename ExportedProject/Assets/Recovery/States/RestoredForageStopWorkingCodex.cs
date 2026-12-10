using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredForageStopWorkingCodex
    {
        [Restores("Core.Actors.Makers.MakerSystem", "SetWorkingState")]
        public static void SetWorkingState(int actorId, bool working)
        {
            if (!ActorStateModule.Component.Components.TryGet(actorId, out var state))
                return;

            if (working)
                state.States.Add(ActorStateModule.EState.Working);
            else
                state.States.Remove(ActorStateModule.EState.Working);

            // The original commits even when Add/Remove leaves the set unchanged.
            ActorStateModule.Components.Commit(state, true);
        }

        [Restores("Core.Sim.Systems.ForageSystem", "TryTerminateAutoForager")]
        public static bool TryTerminateAutoForager(ForageSystem self, ref AutoForagerModule.Component autoForager)
        {
            if (autoForager.State != AutoForagerModule.Component.EState.Processing)
                return false;

            autoForager.State = AutoForagerModule.Component.EState.Idle;
            autoForager.CurrentForageTarget = -1;
            MakerSystem.SetWorkingState(autoForager.ActorId, false);
            return true;
        }
    }
}
