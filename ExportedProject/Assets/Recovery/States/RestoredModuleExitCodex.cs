using Core.Managers;

namespace GGT.Recovery.States
{
    public static class RestoredModuleExitCodex
    {
        [Restores("Core.Managers.MonoManagerModule", "OnGameExit")]
        public static void OnGameExit(MonoManagerModule self)
        {
            self.OnGameExitInternal();
        }

        [Restores("Core.Managers.MonoManagerModule", "OnPostGameExit")]
        public static void OnPostGameExit(MonoManagerModule self)
        {
            self.OnPostGameExitInternal();
        }
    }
}
