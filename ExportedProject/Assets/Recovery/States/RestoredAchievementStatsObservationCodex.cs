using System;
using Core.Achievements;
using Core.Common;
using Core.Utils;
using UnityObject = UnityEngine.Object;

namespace GGT.Recovery.States
{
    public static class RestoredAchievementStatsObservationCodex
    {
        private const string StatsType = "AchievementStats";

        [Restores(StatsType, "GetCount")]
        public static int Count(AchievementStats self, string name, ScriptableObjectWithGUID target)
        {
            if (!Enum.TryParse(name, false, out AchievementStatUnlock.ECode code))
            {
                return 0;
            }

            return self.GetCount(code, target);
        }

        [Restores(StatsType, "GetCount")]
        public static int Count(AchievementStats self, AchievementStatUnlock.ECode code, ScriptableObjectWithGUID target)
        {
            var stats = AchievementStats.__f_m_actorTypeStats(self);
            if (!stats.TryGetValue(code, out var values))
            {
                return 0;
            }

            if ((UnityObject)target != null)
            {
                return values.TryGetValue(target, out int value) ? value : 0;
            }

            int total = 0;
            foreach (var pair in values)
            {
                total = unchecked(total + pair.Value);
            }

            return total;
        }

        [Restores(StatsType, "AddListener")]
        public static void Add(AchievementStats self, AchievementStatUnlock.ECode code, Action<AchievementStatUnlock.ECode> listener)
        {
            if (code == AchievementStatUnlock.ECode.NONE)
            {
                return;
            }

            if (!AchievementStats.__f_m_listeners(self).TryGetValue(code, out var callback))
            {
                callback = new Callback<AchievementStatUnlock.ECode>();
                AchievementStats.__f_m_listeners(self).Add(code, callback);
            }

            callback.AddListener(listener);
        }

        [Restores(StatsType, "RemoveListener")]
        public static void Remove(AchievementStats self, AchievementStatUnlock.ECode code, Action<AchievementStatUnlock.ECode> listener)
        {
            if (code == AchievementStatUnlock.ECode.NONE)
            {
                return;
            }

            if (!AchievementStats.__f_m_listeners(self).TryGetValue(code, out var callback))
            {
                return;
            }

            callback.RemoveListener(listener);
            if (callback.ListenerCount == 0)
            {
                AchievementStats.__f_m_listeners(self).Remove(code);
            }
        }
    }
}
