using Core.Managers;
using Core.Managers.Common;
using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredAutosaveTimerCodex
    {
        // Native 0x1808E6F20 promotes both float operands before subtracting.
        // The PE double at 0x184808240 is 300.0; ordered strict comparison.
        [Restores("Core.Saving.LoadSaveManager", "AutoSavePassesTimerMetric")]
        public static bool Passes(LoadSaveManager self)
        {
            double current = TimeManager.__bf_AppTime_Last(SingletonManager<TimeManager>.Instance);
            return current - (double)self.m_lastAutosaveTime > 300.0;
        }
    }
}
