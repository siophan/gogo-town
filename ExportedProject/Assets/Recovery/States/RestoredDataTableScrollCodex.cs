using Core.UI;
using Core.UI.DataTable;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;
namespace GGT.Recovery.States {
    public static class RestoredDataTableScrollCodex {
        const string T="Core.UI.DataTable.UI_DataTable";
        [Restores(T,"OnReturnToPoolInternal")]
        public static void Return(UI_DataTable self) {
            self.m_desiredActiveState=UIBehaviour.EState.None;
            self.TryUnsubscribe();
            self.m_schema=null;self.m_contents=null;
        }
        [Restores(T,"TryCacheScrollRect")]
        public static void Cache(UI_DataTable self)=>self.m_scrollRect=self.gameObject.GetComponentInParent<ScrollRect>();
        [Restores(T,"TryStickyHeader")]
        public static void Sticky(UI_DataTable self) {
            if(!self.m_scrollRect)return;
            var viewport=UIHelper.GetWorldRect(self.m_scrollRect.viewport);
            var table=UIHelper.GetWorldRect(self.RectTransform);
            float top=viewport.y+viewport.height;
            if(top-(table.y+table.height)<0f&&top-table.y>0f) {
                float y=self.RectTransform.InverseTransformPoint(new Vector3(0f,top,0f)).y;
                self.m_headingContainer.anchoredPosition=new Vector2(0f,y);
            } else self.m_headingContainer.anchoredPosition=Vector2.zero;
        }
        [Restores(T,"DoLateUpdateInternal")]
        public static void Late(UI_DataTable self,float a_deltaTime)=>self.TryStickyHeader();
    }
}
