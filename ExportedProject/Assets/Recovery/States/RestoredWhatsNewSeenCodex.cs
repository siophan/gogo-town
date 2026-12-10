using Core.UI.Menus.WhatsNew;

namespace GGT.Recovery.States
{
    public static class RestoredWhatsNewSeenCodex
    {
        private const string Data = "Core.UI.Menus.WhatsNew.WhatsNewSO";
        private const string State = "Core.UI.Menus.WhatsNew.WhatsNewSO/SeenState";

        [Restores(Data, ".cctor")]
        public static void Initialize()
        {
            WhatsNewSO.s_seenThisRun = new WhatsNewSO.SeenState();
            WhatsNewSO.s_seen = new WhatsNewSO.SeenState();
            WhatsNewSO.FileName = "whatsnew.txt";
        }

        [Restores(State, "Add")]
        public static bool Add(WhatsNewSO.SeenState self, string name)
        {
            if (self.Seen.Contains(name))
            {
                return false;
            }
            self.Seen.Add(name);
            return true;
        }

        [Restores(State, "Remove")]
        public static bool Remove(WhatsNewSO.SeenState self, string name)
        {
            return self.Seen.Remove(name);
        }

        [Restores(Data, "get_IsSeen")]
        public static bool IsSeen(WhatsNewSO self)
        {
            return WhatsNewSO.s_seen.Seen.Contains(self.m_threadSafeName);
        }

        [Restores(Data, "set_IsSeen")]
        public static void SetSeen(WhatsNewSO self, bool value)
        {
            bool persistentChanged;
            if (value)
            {
                WhatsNewSO.s_seenThisRun.Add(self.m_threadSafeName);
                persistentChanged = WhatsNewSO.s_seen.Add(self.m_threadSafeName);
            }
            else
            {
                WhatsNewSO.s_seenThisRun.Remove(self.m_threadSafeName);
                persistentChanged = WhatsNewSO.s_seen.Remove(self.m_threadSafeName);
            }
            WhatsNewSO.s_isDirty |= persistentChanged;
        }

        [Restores(Data, "ShouldDisplay")]
        public static bool ShouldDisplay(WhatsNewSO self, bool isNew, bool isClient)
        {
            if (WhatsNewSO.s_seenThisRun.Seen.Contains(self.m_threadSafeName))
            {
                return false;
            }
            if (isClient && !self.m_showForClientPlayers)
            {
                return false;
            }
            if (isNew && self.m_showEveryNewGame && !isClient)
            {
                return true;
            }
            return !self.IsSeen;
        }
    }
}
