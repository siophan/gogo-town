using Core.Managers;using Core.Map;using Core.UI.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapViewControlsCodex {
  [Restores("Core.UI.Map.UIV_Map","ZoomIn")]
  public static void In(UIV_Map self,float a_amount){self.m_scale=Mathf.Clamp(a_amount+self.m_scale,10f,100f);if(self.m_fixedScale)self.m_iconCacheDirty=true;self.RefreshMapImage();self.Reposition(0);}
  [Restores("Core.UI.Map.UIV_Map","ZoomOut")]
  public static void Out(UIV_Map self,float a_amount){self.m_scale=Mathf.Clamp(self.m_scale-a_amount,10f,100f);if(self.m_fixedScale)self.m_iconCacheDirty=true;self.RefreshMapImage();self.Reposition(0);}
  [Restores("Core.UI.Map.UIV_Map","SetScale")]
  public static void Scale(UIV_Map self,float a_scale){self.m_scale=Mathf.Clamp(a_scale,10f,100f);if(self.m_fixedScale)self.m_iconCacheDirty=true;self.RefreshMapImage();self.Reposition(0);}
  [Restores("Core.UI.Map.UIV_Map","DoUpdateInternal")]
  public static void Update(UIV_Map self,float a_deltaTime){
   if(!self.m_hasSignal)return;self.m_visibleAreaDirty=true;self.Reposition(a_deltaTime);
   if(self.m_mapDirty){var manager=SingletonManager<MapManager>.Instance;var id=self.OwnerPlayerId;manager.GetPlayerDrawResources(id);self.RefreshMapImage();self.m_mapDirty=false;}
  }
 }
}
