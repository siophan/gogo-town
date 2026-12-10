using Core.UI;
using Core.UI.DataTable;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredDataTableVisibilityCodex {
        [Restores("Core.Utils.UIHelper","IsVisible")]
        public static bool Visible(UIVisualBase a_visual) {
            // Native calls virtual Stack three times; it uses Canvas.pixelRect, not a camera projection.
            if(a_visual.Stack==null||!a_visual.Stack.m_canvas)return false;
            var bounds=UIHelper.GetWorldRect(a_visual.RectTransform);
            var viewport=a_visual.Stack.m_canvas.pixelRect;
            return bounds.xMax>viewport.xMin&&bounds.xMin<viewport.xMax&&bounds.yMax>viewport.yMin&&bounds.yMin<viewport.yMax;
        }
        [Restores("Core.Utils.UIHelper","IsVisibleInWorldRect")]
        public static bool InRect(UIVisualBase a_visual,Rect a_transformToCheck) {
            var bounds=UIHelper.GetWorldRect(a_visual.RectTransform);
            return bounds.xMax>a_transformToCheck.xMin&&bounds.xMin<a_transformToCheck.xMax&&bounds.yMax>a_transformToCheck.yMin&&bounds.yMin<a_transformToCheck.yMax;
        }
        [Restores("Core.UI.DataTable.UI_DataTableElement","DoLateUpdateInternal")]
        public static void Tick(UI_DataTableElement self,float a_deltaTime) {
            if(!self.m_updateOverTime||!self.IsActive()||!UIHelper.IsVisible(self))return;
            self.m_lastUpdateTime-=a_deltaTime;
            if(self.m_lastUpdateTime<=0f){self.m_lastUpdateTime=5f;self.PopulateInternal();}
        }
    }
}
