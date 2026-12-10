using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Seeds;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredSeedInventoryCodex {
        const string S = "Core.GameData.Data.GameData_Inventory_SeedType";
        [Restores(S,"GetCount")]
        public static int GetCount(GameData_Inventory_SeedType self, UID a_guid) {
            if (!GameData_Inventory<SeedType>.__f_m_entries(self).TryGetValue(a_guid,out var entry)) return 0;
            int count = entry.Count;
            return count > 0 || count == -1 ? -1 : 0;
        }
        [Restores(S,"IsReadyToDiscover")]
        public static bool IsReadyToDiscover(GameData_Inventory_SeedType self, SeedType a_object) {
            if (a_object.m_hideFromAutoDiscovery) return false;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType inventory)) return false;
            if (a_object.m_requiredToUnlock != null)
                foreach (var required in a_object.m_requiredToUnlock) if (!inventory.IsDiscovered(required)) return false;
            return true;
        }
    }
}
