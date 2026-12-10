using Core.Actors.Modules;
using Core.Debugging;
using Core.Level.InitData;

namespace GGT.Recovery.States
{
    public static class RestoredAuthoredTransitionInitCodex
    {
        [Restores("Core.Level.InitData.TransitionInitData", "Apply")]
        public static void Apply(TransitionInitData self, int targetId)
        {
            if (TransitionModule.Component.Components.TryGet(targetId, out var transition))
            {
                transition.Set(self.LevelRef);
                transition.Commit(true);
                return;
            }
            Log.Error(string.Format("Attempting to set loot on an actor with no TransitionModule -> {0}", targetId), null);
        }
    }
}
