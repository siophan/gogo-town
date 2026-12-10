using System;
using Core.Actors.Permissions;
using Core.Assets;
using Core.GameData;
using Core.GameData.Data;
using Core.Story;
using Core.Unlockables;
using Core.Unlockables.Types;

namespace GGT.Recovery.States
{
    public static class RestoredBuildingSlotUnlocksCodex
    {
        // Both native entry points check that the save system supplies the slot unlock data.
        // Neither entry point changes the data object.
        [Restores("Core.Unlockables.Types.UnlockableSlot", "Apply")]
        public static void ApplySlot(UnlockableSlot slot) => RequireSlotData();

        [Restores("Core.Unlockables.Types.UnlockableSlot", "Revert")]
        public static void RevertSlot(UnlockableSlot slot) => RequireSlotData();

        static void RequireSlotData()
        {
            if (!GameDataManager.Instance.TryGetData<GameData_SlotUnlocks>(out _))
                throw new Exception("Unable to find slot unlocks");
        }

        [Restores("Core.Actors.Permissions.OwnerSlotDef", "get_AreAllSlotsLocked")]
        public static bool AreAllSlotsLocked(OwnerSlotDef slot) =>
            slot.LockAllSlotsIfFlagSet && StoryManager.Instance.IsFlagActive(slot.LockAllSlotsFlag);

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "ApplyAll")]
        public static void ApplyAll(UnlockTreeSO.Instance instance)
        {
            for (int index = instance.InstanceData.UnlockedList.Count - 1; index >= 0; index--)
            {
                var unlock = AssetManager.GetAssetWithUID<Unlockable>(instance.InstanceData.UnlockedList[index]);
                if (unlock && UnlockTreeSO.LeadsTo0(unlock, null))
                    unlock.Apply();
            }
        }
    }
}
