using Core.Actors.Modules;
using Core.Level;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapIconVisualUpdateCodex {
  [Restores("Core.UI.Map.UIV_MapIcon","UpdateVisual")]
  public static bool Update(UIV_MapIcon self,float a_zoomPercent,LevelData.Level a_currentLevel){
   if(self.m_target<=0)return false;
   var position=PositionModule.Components.Get(self.m_target);
   if(position.Level!=a_currentLevel)return false;
   var footprint=FootprintModule.Components.Get(self.m_target);
   if(self.m_cachedFootprintRotation!=footprint.LocalRotation){
    self.m_cachedFootprintRotation=footprint.LocalRotation;
    self.m_cachedFootprintCenter=footprint.GetFootprintCenter();
   }
   Vector3 center=position.GridWorldPosition+self.m_cachedFootprintCenter;
   self.m_targetContainer.anchoredPosition=new Vector2(center.x*self.m_map.m_scale,center.z*self.m_map.m_scale);
   float size=Mathf.Clamp(self.m_map.m_scale,20f,50f);
   if(!Mathf.Approximately(size,self.m_cachedSize)){
    self.m_targetContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size);
    self.m_targetContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size);
    self.m_cachedSize=size;
   }
   self.RefreshZoomLevel(a_zoomPercent);
   return self.ProcessOffscreen();
  }
 }
}
