using Core.UI.DataTable.Elements;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredDataTableIconCodex {
        [Restores("Core.UI.DataTable.Elements.UI_DataTableElement_Icon","PopulateInternal")]
        public static void Populate(UI_DataTableElement_Icon self) {
            var table=self.m_table;
            var value=table.Schema.GetColumnValue<AssetReferenceSprite>(table.Contents,self.m_row,self.m_column);
            self.m_commonIcon.SetSprite(value);
        }
    }
}
