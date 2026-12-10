using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Player;

namespace GGT.Recovery.States
{
    public static class RestoredAchievementLocalQueriesCodex
    {
        private const string ComponentType = "Core.Achievements.AchievementModule/Component";

        [Restores(ComponentType, "get_CompletedAchievements")]
        public static HashSet<AchievementSO> Completed(ref AchievementModule.Component self)
        {
            return AchievementModule.Component.__f_m_hasAchievement(ref self);
        }

        [Restores(ComponentType, "HasUnlocked", IsStatic = true)]
        public static bool Has(int player, AchievementSO stat)
        {
            var collection = AchievementModule.Component.Components;
            if (collection == null)
            {
                throw new NullReferenceException();
            }

            // Native TryGet reads the static store without lazily replacing a null dictionary.
            var store = ComponentCollection<AchievementModule.Component>.__f_s_actorIdToComponent();
            if (!store.TryGetValue(player, out var component))
            {
                return false;
            }

            var completed = AchievementModule.Component.__f_m_hasAchievement(ref component);
            return completed != null && completed.Contains(stat);
        }

        [Restores(ComponentType, "HasMetCapLocally", IsStatic = true)]
        public static bool Cap(AchievementSO stat, int index, int target)
        {
            int total = 0;
            foreach (var wrapper in PlayerManager.Instance.ActiveLocalActors)
            {
                var collection = AchievementModule.Component.Components;
                int actor = wrapper.ActorId;
                if (collection == null)
                {
                    throw new NullReferenceException();
                }

                var store = ComponentCollection<AchievementModule.Component>.__f_s_actorIdToComponent();
                if (!store.TryGetValue(actor, out var component))
                {
                    continue;
                }

                var progress = AchievementModule.Component.__f_m_achievementProgress(ref component);
                if (progress == null ||
                    !progress.TryGetValue(stat, out var values) ||
                    values == null ||
                    index >= values.Count)
                {
                    continue;
                }

                total = unchecked(total + values[index]);
                if (total >= target)
                {
                    return true;
                }
            }

            return total >= target;
        }

        [Restores(ComponentType, "IsUnlockedLocally", IsStatic = true)]
        public static bool Local(AchievementSO stat)
        {
            for (int index = 0; index < stat.StatUnlocks.Length; index++)
            {
                int target = stat.StatUnlocks[index].Count;
                if (!AchievementModule.Component.HasMetCapLocally(stat, index, target))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
