using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredMapOffscreenArrowCodex {
        const string AT="Core.UI.Map.UIV_MapOffscreenArrow";
        [Restores(AT,"get_Target")] public static int Target(UIV_MapOffscreenArrow self)=>self.m_target;
        [Restores(AT,"get_Filter")] public static MapFiltersSO.Filter Filter(UIV_MapOffscreenArrow self)=>self.m_filter;
        [Restores(AT,"Set")]
        public static void Set(UIV_MapOffscreenArrow self,int a_actorId,MapFiltersSO.Filter a_filter,Color a_colour) {
            self.m_target=a_actorId;self.m_filter=a_filter;
            foreach(var graphic in self.m_colourImages) graphic.color=a_colour;
        }
        [Restores(AT,"OnTakenFromPool")]
        public static void Take(UIV_MapOffscreenArrow self)=>self.m_group.alpha=1f;
        [Restores(AT,"OnReturnToPool")]
        public static void Return(UIV_MapOffscreenArrow self) {
            self.m_group.alpha=0f;self.m_target=-1;self.m_filter=null;
        }
        // Native uses own transform and parent rect, NOT m_container. World rotation setter
        // proven by ICALL string at0x183DE0C90. 0x1805749A0=sin,0x180570EA0=cos verified
        // from small-angle machine-code paths; shadow is (sin,cos)*( -3 ) at angle+PI/2.
        [Restores(AT,"UpdatePosition")]
        public static void Position(UIV_MapOffscreenArrow self,Vector2 a_targetPosition,Rect a_visibleArea) {
            a_visibleArea.xMin+=15f;a_visibleArea.yMin+=15f;
            a_visibleArea.xMax-=15f;a_visibleArea.yMax-=15f;
            float x=Mathf.Clamp(a_targetPosition.x,a_visibleArea.xMin,a_visibleArea.xMax);
            float y=Mathf.Clamp(a_targetPosition.y,a_visibleArea.yMin,a_visibleArea.yMax);
            var transform=(RectTransform)self.transform;
            var parent=(RectTransform)transform.parent;
            Rect parentRect=parent.rect;
            transform.anchoredPosition=new Vector2(x-parentRect.width*.5f,y-parentRect.height*.5f);
            float angle=Mathf.Atan2(a_targetPosition.y-y,a_targetPosition.x-x);
            self.m_headingContainer.rotation=Quaternion.Euler(0f,0f,angle*Mathf.Rad2Deg);
            float shadowAngle=angle+1.5707963705062866f;
            self.m_shadow.effectDistance=new Vector2(Mathf.Sin(shadowAngle)*-3f,Mathf.Cos(shadowAngle)*-3f);
        }
    }
}
