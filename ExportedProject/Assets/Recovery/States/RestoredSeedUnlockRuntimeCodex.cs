using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Seeds;
using Core.Unlockables.Types;

namespace GGT.Recovery.States
{
    public static class RestoredSeedUnlockRuntimeCodex
    {
        [Restores("Core.Unlockables.Types.UnlockableSeed", "GetInventory")]
        public static GameData_Inventory<SeedType> Inventory(UnlockableSeed self)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            return inventory;
        }

        [Restores("Core.Unlockables.Types.UnlockableInventoryItem`1", "Apply")]
        public static void Apply<T>(UnlockableInventoryItem<T> self) where T : ScriptableObjectWithGUID
        {
            var inventory = self.GetInventory();
            foreach (var item in self.m_items)
                inventory.Add(-1, false, item, 1, false);
        }

        [Restores("Core.Unlockables.Types.UnlockableInventoryItem`1", "Revert")]
        public static void Revert<T>(UnlockableInventoryItem<T> self) where T : ScriptableObjectWithGUID
        {
            var inventory = self.GetInventory();
            foreach (var item in self.m_items)
                inventory.Remove(false, item, 1);
        }
    }
}
