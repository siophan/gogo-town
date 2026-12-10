using Core.UI.DataTable;
namespace GGT.Recovery.States {
    public static class RestoredDataTableAlertsCodex {
        const string D="Core.UI.DataTable.UI_DataTable";
        const string R="Core.UI.DataTable.UI_DataTableRow";
        [Restores(D,"TrySubscribe")]
        public static void Subscribe(UI_DataTable self) {
            if(self.m_contents!=null&&self.m_contents.OnAlertStateChanged!=null)
                self.m_contents.OnAlertStateChanged.AddListener(self.EVENT_OnAlertStateChanged);
        }
        [Restores(D,"TryUnsubscribe")]
        public static void Unsubscribe(UI_DataTable self) {
            if(self.m_contents!=null&&self.m_contents.OnAlertStateChanged!=null)
                self.m_contents.OnAlertStateChanged.RemoveListener(self.EVENT_OnAlertStateChanged);
        }
        [Restores(D,"EVENT_OnAlertStateChanged")]
        public static void Alert(UI_DataTable self,int a_row,bool a_isAlert) {
            if(a_row<0)return;
            if(a_row<self.m_rows.Count)self.m_rows[a_row].SetAlertState(a_isAlert);
        }
        [Restores(R,"SetAlertState")]
        public static void RowAlert(UI_DataTableRow self,bool a_isAlert)=>self.m_alertBG.SetActive(a_isAlert);
        [Restores(R,"Refresh")]
        public static void Refresh(UI_DataTableRow self,UI_DataTable a_table,int a_rowIndex) {
            // Native re-reads the mutable list after every element's Populate callback.
            for(int column=0;column<self.m_elements.Count;column++)self.m_elements[column].Populate(a_table,a_rowIndex,column);
        }
    }
}
