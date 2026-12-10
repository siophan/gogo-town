using Core.GameData;
using Core.GameData.Data;
using Core.Seeds;
using Core.UI.Visuals;

namespace GGT.Recovery.States
{
    public static class RestoredSeedDiscoveryCodex
    {
        private const string TargetType = "Core.UI.Visuals.UIV_SeedDiscovery";

        [Restores(TargetType, "CreateInternal")]
        public static void Create(UIV_SeedDiscovery self)
        {
            UI.RestoredUIVisualBase.CreateInternal(self);
            if (self.m_disable)
            {
                return;
            }

            if (GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
            {
                inventory.OnDiscovered.AddListener(self.OnSeedEvent);
                inventory.OnAdded.AddListener(self.OnSeedEvent);
                self.Refresh();
            }
        }

        [Restores(TargetType, "DisposeInternal")]
        public static void Dispose(UIV_SeedDiscovery self)
        {
            if (self.m_disable)
            {
                return;
            }

            if (GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
            {
                inventory.OnDiscovered.RemoveListener(self.OnSeedEvent);
                inventory.OnAdded.RemoveListener(self.OnSeedEvent);
            }
        }

        [Restores(TargetType, "OnSeedEvent")]
        public static void SeedAdded(UIV_SeedDiscovery self, SeedType seed, int quantity)
        {
            self.Refresh();
        }

        [Restores(TargetType, "OnSeedEvent")]
        public static void SeedDiscovered(UIV_SeedDiscovery self, SeedType seed)
        {
            self.Refresh();
        }

        [Restores(TargetType, "Refresh")]
        public static void Refresh(UIV_SeedDiscovery self)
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
