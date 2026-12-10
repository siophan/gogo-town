using System.Collections.Generic;
using Core.UI.DataTable;
using Core.UI.Visuals;
namespace GGT.Recovery.States {
    public static class RestoredDataTableRefreshCodex {
        const string D="Core.UI.DataTable.UI_DataTable",R="Core.UI.DataTable.UI_DataTableRow";
        [Restores(D,"Refresh")]
        public static void Refresh(UI_DataTable self) {
            for(int row=0;row<self.m_rows.Count;row++)self.m_rows[row].Refresh(self,row);
        }
        [Restores(D,".ctor")]
        public static void TableCtor(UI_DataTable self) {
            self.m_columnPositions=new List<float>();
            self.m_columnWidths=new List<float>();
            self.m_headings=new List<UIV_Label>();
            self.m_rows=new List<UI_DataTableRow>();
            self.m_prefabRegistry=new Dictionary<int,UI_DataTableElement>();
        }
        [Restores(R,".ctor")]
        public static void RowCtor(UI_DataTableRow self)=>self.m_elements=new List<UI_DataTableElement>();
    }
}
