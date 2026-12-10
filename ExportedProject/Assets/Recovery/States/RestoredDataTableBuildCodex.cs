using Core.UI.DataTable;
using Core.UI.Visuals;
using Core.Localization;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredDataTableBuildCodex {
        const string T="Core.UI.DataTable.UI_DataTable";
        [Restores(T,"Set")]
        public static void Set(UI_DataTable self,IDataTableSchema a_schema,IDataTableContents a_contents) {
            self.TryUnsubscribe();self.m_schema=a_schema;self.m_contents=a_contents;
            self.TrySubscribe();self.Populate();
        }
        [Restores(T,"CreateHeading")]
        public static UIV_Label Heading(UI_DataTable self,LocalizedString a_label) {
            var result=self.m_parent.CreatePooledChild(self.m_headingPrefab,self.m_headingContainer);
            self.m_headings.Add(result);result.Set(a_label);return result;
        }
        [Restores(T,"CreateRow")]
        public static UI_DataTableRow Row(UI_DataTable self,int a_index) {
            var result=self.m_parent.CreatePooledChild(self.m_rowPrefab,self.m_rowContainer);
            result.BuildRow(self,a_index);self.m_rows.Add(result);return result;
        }
        [Restores(T,"CreateElement")]
        public static UI_DataTableElement Element(UI_DataTable self,int a_index,RectTransform a_transform) {
            var prefab=self.m_prefabRegistry[a_index];
            return self.m_parent.CreatePooledChild(prefab,a_transform);
        }
        [Restores(T,"Populate")]
        public static void Populate(UI_DataTable self) {
            float width=self.RectTransform.rect.width/self.m_contents.Headings.Length;
            self.m_columnPositions.Clear();self.m_columnWidths.Clear();
            float x=0f;
            var headings=self.m_contents.Headings;
            foreach(var heading in headings) {
                var label=self.CreateHeading(heading);
                self.m_columnWidths.Add(width);self.m_columnPositions.Add(x);
                label.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
                label.RectTransform.anchoredPosition=new Vector2(x,0f);x+=width;
            }
            float y=0f-self.m_headingHeight;
            for(int index=0;index<self.m_contents.RowCount;index++) {
                var row=self.CreateRow(index);row.RectTransform.anchoredPosition=new Vector2(0f,y);
                y-=self.m_rowHeight;
            }
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Abs(y));
            self.TryCacheScrollRect();
        }
        [Restores("Core.UI.DataTable.UI_DataTableRow","BuildRow")]
        public static void BuildRow(UI_DataTableRow self,UI_DataTable a_table,int a_rowIndex) {
            self.m_alertBG.SetActive(false);
            bool even=(a_rowIndex&1)==0;self.m_rowBG.SetActive(even);self.m_altRowBG.SetActive(!even);
            for(int column=0;column<a_table.Schema.ColumnCount;column++) {
                var item=a_table.CreateElement(column,self.m_elementContainer);self.m_elements.Add(item);
                item.Populate(a_table,a_rowIndex,column);
                float x=a_table.GetColumnPosition(column);float width=a_table.GetColumnWidth(column);
                item.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
                item.RectTransform.anchoredPosition=new Vector2(x,0f);
            }
            self.SetAlertState(a_table.Schema.GetRowState(a_table.Contents,a_rowIndex));
        }
    }
}
