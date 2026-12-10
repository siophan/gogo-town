using Core.Common;
using Core.Options;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsWaitCodex
    {
        [Restores("Core.Options.GameOptions", "AddWait")]
        public static void AddWait(ref StateHandler.HandleId handle)
        {
            GameOptions.Waiting.Set(ref handle, true);
        }

        [Restores("Core.Options.GameOptions", "RemoveWait")]
        public static void RemoveWait(ref StateHandler.HandleId handle)
        {
            GameOptions.Waiting.Set(ref handle, false);
        }
    }
}
