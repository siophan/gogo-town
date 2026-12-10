using Core.Managers;using Core.Map;using Core.UI.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRefreshImageCodex {
  [Restores("Core.UI.Map.UIV_Map",".cctor")]
  public static void Static()=>UIV_Map.s_SV_scaleBias=Shader.PropertyToID("_ScaleBias");
  [Restores("Core.UI.Map.UIV_Map","RefreshMapImage")]
  public static void Refresh(UIV_Map self){
   if(!SingletonManager<MapManager>.Instance||!self.m_hasSignal)return;
   var manager=SingletonManager<MapManager>.Instance;var id=self.OwnerPlayerId;
   if(!manager.GetMapRenderTextures(id,out var map,out var overlay))return;
   self.m_rawImage.texture=map;self.m_rawImage.SetNativeSize();
   self.m_rawImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,map.width*self.m_scale);
   self.m_rawImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,map.height*self.m_scale);
   self.m_offscreenArrowContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,map.width*self.m_scale);
   self.m_offscreenArrowContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,map.height*self.m_scale);
   self.m_overlayImage.texture=overlay;self.m_overlayImage.SetNativeSize();
   self.m_overlayImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,overlay.width*self.m_scale);
   self.m_overlayImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,overlay.height*self.m_scale);
   var material=self.m_opOverlayMaterial;var property=UIV_Map.s_SV_scaleBias;material.SetVector(property,new Vector4(map.width,map.height,0,0));
   self.m_cellOverlay.material=self.m_opOverlayMaterial;self.m_cellOverlay.SetMaterialDirty();self.RefreshIconImage();
  }
 }
}
