using Core.UI.DataTable;
namespace GGT.Recovery.States {
    public static class RestoredDataTableClearCodex {
        [Restores("Core.UI.DataTable.UI_DataTableRow","Clear")]
        public static void RowClear(UI_DataTableRow self) {
            foreach(var element in self.m_elements)self.m_parent.ReturnPooledChild(element);
            self.m_elements.Clear();
        }
        [Restores("Core.UI.DataTable.UI_DataTable","Clear")]
        public static void TableClear(UI_DataTable self) {
            self.TryUnsubscribe();
            self.m_prefabRegistry.Clear();
            foreach(var row in self.m_rows) {
                row.Clear();self.m_parent.ReturnPooledChild(row);
            }
            self.m_rows.Clear();
            self.m_parent.ReturnAllChildren(self.m_headingPrefab,ref self.m_headings);
        }
    }
}
