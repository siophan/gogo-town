using Core.GameData;
using Core.GameData.Data;
using Core.Seeds;
using Core.UI.Visuals;

namespace GGT.Recovery.States
{
    public static class RestoredSeedBankAttachCodex
    {
        private const string TargetType = "Core.UI.Visuals.UIV_SeedBankAttach";

        [Restores(TargetType, "AddBinds")]
        public static void AddBinds(UIV_SeedBankAttach self)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            inventory.OnAdded.AddListener(self.HandleOnSeedAdded);
            inventory.OnDiscovered.AddListener(self.HandleOnSeedDiscovered);
            self.Refresh();
        }

        [Restores(TargetType, "RemoveBinds")]
        public static void RemoveBinds(UIV_SeedBankAttach self)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            inventory.OnAdded.RemoveListener(self.HandleOnSeedAdded);
            inventory.OnDiscovered.RemoveListener(self.HandleOnSeedDiscovered);
        }

        [Restores(TargetType, "HandleOnSeedDiscovered")]
        public static void SeedDiscovered(UIV_SeedBankAttach self, SeedType seed)
        {
            self.Refresh();
        }

        [Restores(TargetType, "HandleOnSeedAdded")]
        public static void SeedAdded(UIV_SeedBankAttach self, SeedType seed, int quantity)
        {
            self.Refresh();
        }

        [Restores(TargetType, "Refresh")]
        public static void Refresh(UIV_SeedBankAttach self)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            int ownerActorId = self.OwnerActorId;
            if (inventory.HasUnseen(ownerActorId))
            {
                self.Activate(true);
            }
            else
            {
                self.Deactivate(true);
            }
        }
    }
}
