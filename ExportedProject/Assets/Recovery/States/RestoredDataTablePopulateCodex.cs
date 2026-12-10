using Core.Input.Wrapper;
using Core.Localization;
using Core.UI.DataTable;
using Core.UI.DataTable.Elements;
namespace GGT.Recovery.States {
    public static class RestoredDataTablePopulateCodex {
        [Restores("Core.UI.DataTable.UI_DataTableElement","Populate")]
        public static void Populate(UI_DataTableElement self,UI_DataTable a_table,int a_row,int a_column) {
            self.m_table=a_table;self.m_row=a_row;self.m_column=a_column;
            self.m_updateOverTime=a_table.Schema.ShouldUpdateOverTime(a_column,out self.m_lastUpdateTime);
            self.PopulateInternal();
        }
        [Restores("Core.UI.DataTable.Elements.UI_DataTableElement_String","PopulateInternal")]
        public static void Text(UI_DataTableElement_String self) {
            var table=self.m_table;
            string value=table.Schema.GetColumnValue<string>(table.Contents,self.m_row,self.m_column);
            self.m_label.text=value;
        }
        [Restores("Core.UI.DataTable.Elements.UI_DataTableElement_LocalizedString","PopulateInternal")]
        public static void Localized(UI_DataTableElement_LocalizedString self) {
            var table=self.m_table;
            var value=table.Schema.GetColumnValue<LocalizedString>(table.Contents,self.m_row,self.m_column);
            self.m_label.Set(value,ELocalPlayerId.None);
        }
    }
}
