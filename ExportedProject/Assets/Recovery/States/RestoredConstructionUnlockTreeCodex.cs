using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.Unlockables;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionUnlockTreeCodex
    {
        [Restores("Core.Unlockables.UnlockTreeSO", "GetAllLinkedUnlockables")]
        public static List<Unlockable> GetLinked(UnlockTreeSO.UnlockTree tree)
        {
            var linked = new List<Unlockable>();
            var rejected = new List<Unlockable>();
            var catalog = AssetManager.Instance.GetAssetsOfType<Unlockable>();
            foreach (var start in tree.StartingUnlocks)
                linked.Add(start);
            foreach (var unlock in catalog)
                UnlockTreeSO.WalkUnlock(unlock, ref linked, ref rejected);
            return linked;
        }

        [Restores("Core.Unlockables.UnlockTreeSO", "WalkUnlock")]
        public static void Walk(Unlockable unlock, ref List<Unlockable> linked, ref List<Unlockable> rejected)
        {
            if (linked.Contains(unlock) || rejected.Contains(unlock))
                return;
            if (UnlockTreeSO.LeadsTo0(unlock, linked))
                linked.Add(unlock);
            else
                rejected.Add(unlock);
            foreach (var requirement in unlock.Requirements)
                UnlockTreeSO.WalkUnlock(requirement, ref linked, ref rejected);
        }

        [Restores("Core.Unlockables.UnlockTreeSO", "LeadsTo0")]
        public static bool LeadsToStart(Unlockable unlock, List<Unlockable> linked)
        {
            while (linked == null || !linked.Contains(unlock))
            {
                var requirements = unlock.Requirements;
                if (requirements.Length == 0)
                    return false;
                unlock = requirements[0];
            }
            return true;
        }

        [Restores("Core.Unlockables.UnlockTreeSO", "CreateInstanceData")]
        public static UnlockTreeSO.Data CreateData(UnlockTreeSO source, UnlockTreeSO.Instance instance)
        {
            return new UnlockTreeSO.Data(instance);
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Data", ".ctor")]
        public static void InitData(UnlockTreeSO.Data data, SOInstance instance)
        {
            UnlockTreeSO.Data.__f_m_unlockedList(data) = new List<UID>();
            SOInstanceData.__bf_Instance(data) = instance;
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "IsUnlocked")]
        public static bool IsUnlocked(UnlockTreeSO.Data data, UID id) => data.UnlockedList.Contains(id);

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "AddUnlock")]
        public static bool AddUnlock(UnlockTreeSO.Data data, UID id)
        {
            var list = data.UnlockedList;
            if (list.Contains(id))
                return false;
            list.Add(id);
            return true;
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "RemoveUnlock")]
        public static bool RemoveUnlock(UnlockTreeSO.Data data, UID id) => data.UnlockedList.Remove(id);
    }
}
