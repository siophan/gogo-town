using System.Collections.Generic;
using Core.Assets;
using Core.GameData;
using Core.GameData.Data;
using Core.Produce;
using Core.Seeds;
using Core.Utils;
using RNG;

namespace GGT.Recovery.States
{
    public static class RestoredSeedProduceRuntimeCodex
    {
        private const string Type = "Core.Produce.SeedProduce";

        [Restores(Type, ".ctor")]
        public static void Construct(SeedProduce self)
        {
            self.s_cache = new List<SeedType>();
        }

        [Restores(Type, "AddWeights")]
        public static void AddWeights(SeedProduce self, int agent, ref WeightedOptionTable<IProduce> weights)
        {
            self.s_cache.Clear();
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
                return;
            inventory.GetEntries(ref self.s_cache);
            foreach (var seed in self.s_cache)
            {
                if (inventory.IsReadyToDiscover(seed))
                    weights.AddOption(seed, 1);
                else if (inventory.IsDiscovered(seed))
                    weights.AddOption(seed, 2);
            }
        }

        [Restores(Type, "GetAvailableToDiscover")]
        public static int Available(ref List<SeedType> results)
        {
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
                return 0;
            foreach (var seed in AssetManager.Instance.GetAssetsOfType<SeedType>())
                if (inventory.IsReadyToDiscover(seed))
                    results.Add(seed);
            return results.Count;
        }

        [Restores(Type, "GetRandomlyDiscoveredSeed")]
        public static SeedType RandomDiscovered()
        {
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
                return null;
            UID id = inventory.GetRandomDiscoveredElement();
            return id.IsValid() ? AssetManager.GetAssetWithUID<SeedType>(id) : null;
        }

        [Restores(Type, "GetProduce")]
        public static void Produce(SeedProduce self, int agent, ref List<IProduce> outputs, int quantity)
        {
            self.s_cache.Clear();
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_SeedType inventory))
                return;
            bool available = SeedProduce.GetAvailableToDiscover(ref self.s_cache) > 0;
            for (int index = 0; index < quantity; index++)
            {
                if (available && (unchecked(Rando.transitory.Next(0, self.m_discoverNewChance.Chance) + 1)
                    <= self.m_discoverNewChance.Value || inventory.Discovered == 0))
                {
                    Rando.transitory.TryGetRandomElement(self.s_cache, out SeedType seed);
                    outputs.Add(seed);
                    self.s_cache.Clear();
                    // Both append calls are present in the native body. They are not a clear/refill pair.
                    SeedProduce.GetAvailableToDiscover(ref self.s_cache);
                    available = SeedProduce.GetAvailableToDiscover(ref self.s_cache) > 0;
                }
                else
                {
                    outputs.Add(SeedProduce.GetRandomlyDiscoveredSeed());
                }
            }
        }
    }
}
