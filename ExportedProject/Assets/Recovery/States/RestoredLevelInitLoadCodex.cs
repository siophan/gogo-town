using Core.Level.InitData;

namespace GGT.Recovery.States
{
    public static class RestoredLevelInitLoadCodex
    {
        // The original ApplyOnLoad tail-calls virtual Apply (vtable slot +0x178).
        // Cold loading deliberately does not repeat the separate PreApply creation phase.
        [Restores("Core.Level.InitData.LevelInitData", "ApplyOnLoad")]
        public static void ApplyOnLoad(LevelInitData self, int targetId)
        {
            self.Apply(targetId);
        }
    }
}
