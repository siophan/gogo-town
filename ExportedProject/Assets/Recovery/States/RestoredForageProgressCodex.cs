using Core.Actors.Modules;
using Component = Core.Actors.Modules.ForageModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredForageProgressCodex
    {
        [Restores("Core.Actors.Modules.ForageModule/Component", "get_CanForage")]
        public static bool CanForage(ref Component self) => self.Count < self.Total || self.Total == 0;

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_TotalForageProgress")]
        public static float TotalProgress(ref Component self) =>
            self.TotalForageTime / unchecked(self.CollectTime * self.Total);

        [Restores("Core.Actors.Modules.ForageModule/Component", "IncrementCurrentForageTime")]
        public static void IncrementTime(ref Component self, float amount)
        {
            float next = amount + self.CurrentForageTime;
            self.CurrentForageTime = next < 0f ? 0f : next > self.CollectTime ? self.CollectTime : next;
        }

        [Restores("Core.Actors.Modules.ForageModule/Component", "SetCurrentForageTime")]
        public static void SetTime(ref Component self, float value)
        {
            self.CurrentForageTime = self.CurrentForageTime > value ? self.CurrentForageTime : value;
            self.Commit(true);
        }

        [Restores("Core.Actors.Modules.ForageModule/Component", "UpdateReplenish")]
        public static void UpdateReplenish(ref Component self, int currentTime)
        {
            var source = self.Source;
            if ((int)ForageModule.__f_m_onEmptyBehaviour(source) != 2) return;
            if (ForageModule.__f_m_onlyReplenishIfEmpty(source) && CanForage(ref self)) return;
            if (currentTime < self.NextReplenishTime) return;
            if (self.NextReplenishTime > 0 && self.CurrentForageTime <= 0f)
                self.Replenish();
            self.Count = 0;
            self.NextReplenishTime = unchecked(currentTime + ForageModule.__f_m_replenishRate(self.Source));
            self.Commit(true);
        }
    }
}
