using System.Collections.Generic;
using Core.Common;
using Core.UI.Inventory.Modes;
using Core.Utils;

namespace GGT.Recovery.Menus {
    // InventoryMode<T> (ISIL InventoryMode`1.txt): +0x30 CurrentItem, +0x38 m_list. Plus InventoryMode_Move .ctor.
    public static class R8InvRestModeT {
        const string M = "Core.UI.Inventory.Modes.InventoryMode`1";

        [Restores(M, "get_NumItems")]
        public static int get_NumItems<T>(InventoryMode<T> self) where T : ScriptableObjectWithGUID => self.m_list.Count;

        [Restores(M, "get_List")]
        public static List<T> get_List<T>(InventoryMode<T> self) where T : ScriptableObjectWithGUID => self.m_list;

        [Restores(M, "GetCurrentUID")]
        public static UID GetCurrentUID<T>(InventoryMode<T> self) where T : ScriptableObjectWithGUID {
            if (self.CurrentItem != null) return self.CurrentItem.GUID;
            return UID.Invalid;
        }

        [Restores(M, "SetCurrentFromUID")]
        public static void SetCurrentFromUID<T>(InventoryMode<T> self, UID a_uid) where T : ScriptableObjectWithGUID {
            foreach (T item in self.m_list) {
                if (item.GUID == a_uid) {
                    self.CurrentItem = item;
                    break;
                }
            }
        }

        [Restores(M, "SetCurrentIndexInternal")]
        public static void SetCurrentIndexInternal<T>(InventoryMode<T> self, int a_index, bool a_silent) where T : ScriptableObjectWithGUID {
            if (a_index < 0 || a_index >= self.m_list.Count) {
                self.CurrentItem = null;
                return;
            }
            self.CurrentItem = self.m_list[a_index];
        }

        [Restores(M, "GetIndexForCurrent")]
        public static int GetIndexForCurrent<T>(InventoryMode<T> self) where T : ScriptableObjectWithGUID => self.m_list.IndexOf(self.CurrentItem);

        [Restores(M, ".ctor")]
        public static void Ctor<T>(InventoryMode<T> self) where T : ScriptableObjectWithGUID {
            self.m_list = new List<T>();
        }

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Move", ".ctor")]
        public static void Move_Ctor(InventoryMode_Move self) {
            // native body is empty (ret)
        }
    }
}
