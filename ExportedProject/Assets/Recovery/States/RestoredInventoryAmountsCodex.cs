using Core.Common;
using Core.GameData.Data;
namespace GGT.Recovery.States {
    public static class RestoredInventoryAmountsCodex {
        // GameData_Inventory`1.Add, 0x181751E20. Quantity is committed before callbacks.
        // OnAdded fires even for silent grants, zero amounts, and unchanged infinite stock.
        // Network payload precedes first-discovery callbacks; the virtual added hook is last.
        [Restores("Core.GameData.Data.GameData_Inventory`1", "Add")]
        public static void Add<T>(GameData_Inventory<T> self, int a_playerId, bool a_serialized, T a_object, int a_amount, bool a_silent) where T:ScriptableObjectWithGUID {
            if(GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object))return;
            bool created=self.TryCreateEntry(a_object,out var entry);
            entry.Add(a_serialized,a_amount);
            GameData_Inventory<T>.__f_m_entries(self)[a_object.GUID]=entry;
            self.OnAdded?.Invoke(a_object,a_amount);
            self.NetworkWrite_OnAdded(a_playerId,a_serialized,a_object,a_amount,a_silent);
            if(created)self.DiscoverInternal(a_playerId,a_object,a_silent);
            self.OnAddedInternal(a_object,a_amount,a_silent);
        }
    }
}
