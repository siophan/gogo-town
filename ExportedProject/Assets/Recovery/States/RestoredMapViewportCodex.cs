using Core.UI.Map;
using Core.Level;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapViewportCodex {
  const string T="Core.UI.Map.UIV_Map";
  [Restores(T,"get_Scale")] public static float Scale(UIV_Map self)=>self.m_scale;
  [Restores(T,"get_CellSize")] public static float CellSize(UIV_Map self)=>self.m_scale;
  // Native ICALL 0x183DE09A0 is Transform.get_position, not localPosition/anchoredPosition.
  [Restores(T,"get_CurrentUIPosition")] public static Vector2 UIPosition(UIV_Map self)=>self.m_rawImage.rectTransform.position;
  [Restores(T,"get_CurrentPosition")] public static Vector2 Position(UIV_Map self)=>self.m_currentPosition;
  [Restores(T,"get_CurrentLevel")] public static LevelData.Level Level(UIV_Map self)=>self.m_currentLevel;
  [Restores(T,"get_TrackMode")] public static UIV_Map.ETrackMode Mode(UIV_Map self)=>self.m_trackMode;
  [Restores(T,"get_MapZoomPercent")] public static float Zoom(UIV_Map self)=>(self.m_scale-10f)/90f;
  [Restores(T,"get_VisibleArea")]
  public static Rect Visible(UIV_Map self){
   if(self.m_visibleAreaDirty){
    Vector2 offset=self.m_rawImage.rectTransform.anchoredPosition*-1f;
    Rect rect=self.RectTransform.rect;
    self.m_visibleAreaDirty=false;
    self.m_visibleArea=new Rect(offset.x-rect.width*.5f,offset.y-rect.height*.5f,rect.width+1f,rect.height+1f);
   }
   return self.m_visibleArea;
  }
 }
}
