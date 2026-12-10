using System;
using Core.UI.DataTable;
namespace GGT.Recovery.States {
    public static class RestoredDataTableLookupCodex {
        const string D="Core.UI.DataTable.UI_DataTable";
        [Restores(D,"GetColumnWidth")]
        public static float Width(UI_DataTable self,int a_columnIndex)=>self.m_columnWidths[a_columnIndex];
        [Restores(D,"GetColumnPosition")]
        public static float Position(UI_DataTable self,int a_columnIndex)=>self.m_columnPositions[a_columnIndex];
        [Restores(D,"RegisterPrefabType")]
        public static void Register<T>(UI_DataTable self,int a_index) where T:UI_DataTableElement {
            foreach(var prefab in self.m_elementPrefabs)if(prefab is T typed){self.m_prefabRegistry.Add(a_index,typed);return;}
            throw new Exception(string.Format("Unable to find registered element type of {0} for {1}",typeof(T),a_index));
        }
    }
}
