using Core.Events;
using Core.Managers.Common;
using Core.Transitions;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionRefreshCodex
    {
        [Restores("Core.Transitions.TransitionManager", "TryRefreshInternal")]
        public static void TryRefreshInternal(TransitionManager self, int transitionActor, int zoneId)
        {
            self.PrintLinks();
            self.RebuildLinkList();
        }

        [Restores("Core.Transitions.TransitionManager", "TryRefresh", IsStatic = true)]
        public static void TryRefresh(int transitionActor, int zoneId, bool isAdd)
        {
            if ((UnityEngine.Object)RuntimeDataManager.Instance == null)
            {
                return;
            }
            if (RuntimeDataManager.Instance.TryGetModule<TransitionManager>(out var manager))
            {
                manager.TryRefreshInternal(transitionActor, zoneId);
                GlobalEvents.OnZoneTransitionUpdated?.Invoke(transitionActor, zoneId, isAdd);
            }
        }
    }
}
