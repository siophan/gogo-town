using Core.Common;
using Core.GameData.Data;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredInventorySelectionCodex {
        // Native Discover tail-calls AddEntry, retaining its duplicate and discovery callbacks.
        [Restores("Core.GameData.Data.GameData_Inventory`1", "Discover")]
        public static void Discover<T>(GameData_Inventory<T> self, int a_playerId, T a_object, bool a_silent) where T:ScriptableObjectWithGUID {
            self.AddEntry(a_playerId,a_object,a_silent);
        }
        [Restores("Core.GameData.Data.GameData_Inventory`1", "GetRandomDiscoveredElement")]
        public static UID Random<T>(GameData_Inventory<T> self) where T:ScriptableObjectWithGUID {
            return Rando.transitory.TryGetRandomElement(GameData_Inventory<T>.__f_m_entries(self).Keys,out UID value) ? value : UID.Invalid;
        }
    }
}
