using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapIconOffscreenCodex {
  [Restores("Core.UI.Map.UIV_MapIcon","ProcessOffscreen")]
  public static bool Process(UIV_MapIcon self){
   Vector2 target=self.m_targetContainer.anchoredPosition;
   if(self.m_map.VisibleArea.Contains(target)){
    self.TryShowPing();self.m_offscreenCanvas.alpha=0;self.m_targetCanvas.alpha=1;return true;
   }
   if(!self.m_showOffscreen)return false;
   self.m_offscreenCanvas.alpha=1;self.m_targetCanvas.alpha=0;
   Rect rect=self.m_map.VisibleArea;
   self.m_offscreenContainer.anchoredPosition=new Vector2(Mathf.Clamp(target.x,rect.xMin+15,rect.xMax-15),Mathf.Clamp(target.y,rect.yMin+15,rect.yMax-15));
   Vector2 delta=target-self.m_offscreenContainer.anchoredPosition;
   float angle=Mathf.Atan2(delta.y,delta.x);
   self.m_offscreenHeadingContainer.rotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
   float shadowAngle=angle+Mathf.PI*.5f;
   self.m_offscreenShadow.effectDistance=new Vector2(Mathf.Sin(shadowAngle),Mathf.Cos(shadowAngle))*-3f;
   self.HidePing();return true;
  }
 }
}
