using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Seeds;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States
{
    public static class RestoredSeedTypeRuntimeCodex
    {
        private const string Type = "Core.Seeds.SeedType";

        [Restores(Type, ".ctor")]
        public static void Construct(SeedType self)
        {
            self.m_seedBonusChance = new Vector2Int(1, 3);
            self.m_seedBonusQuantity = new Vector2Int(1, 2);
            self.m_charges = 1;
        }

        [Restores(Type, "IsReadyToDiscover")]
        public static bool Ready(SeedType self)
        {
            if (self.m_hideFromAutoDiscovery)
                return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
                return false;
            if (self.m_requiredToUnlock != null)
            {
                foreach (var required in self.m_requiredToUnlock)
                    if (!inventory.IsDiscovered(required))
                        return false;
            }
            return true;
        }

        [Restores(Type, "CanProduce")]
        public static bool CanProduce(SeedType self)
        {
            return SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType inventory)
                && !inventory.IsDiscovered(self);
        }

        [Restores(Type, "OnDiscovered")]
        public static void Discovered(SeedType self, int discoveredBy)
        {
            GameData_Inventory_Recipes.Discover(self.UnlockRecipesOnDiscovery, false);
        }

        [Restores(Type, "Core.Collectables.ICollectable.Collect")]
        public static void Collect(SeedType self, int sourceActor, int targetActor, int quantity,
            out int actualQuantity, out UID uid)
        {
            // The original ignores both actor arguments and the TryGetData bool.
            // The output values are assigned only after the inventory call completes.
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType inventory);
            inventory.Add(-1, true, self, quantity, true);
            actualQuantity = quantity;
            uid = self.GUID;
        }

        [Restores(Type, "Core.Collectables.ICollectable.TryGetSprite")]
        public static bool TrySprite(SeedType self, out AssetReferenceSprite sprite)
        {
            sprite = self.m_icon;
            return sprite != null;
        }
    }
}
