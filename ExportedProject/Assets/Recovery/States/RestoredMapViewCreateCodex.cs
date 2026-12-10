using Core.Managers;using Core.Map;using Core.UI.Map;using Thunderlib.Pooling;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapViewCreateCodex {
  [Restores("Core.UI.Map.UIV_Map","CreateInternal")]
  public static void Create(UIV_Map self){
   self.__base_CreateInternal();self.m_arrowPool=new TrackedPrefabPool<UIV_MapOffscreenArrow>(self.m_offscreenArrowPrefab,self.m_offscreenArrowContainer);self.m_arrowPool.DisableOnReturn=false;
   self.m_opOverlayMaterial=new Material(self.m_cellOverlay.material);self.m_iconRenderer=SingletonManager<MapManager>.Instance.CreateIconRenderer();self.SetScale(self.m_scale);
   if(self.m_filters){var renderer=self.m_iconRenderer;var sprite=renderer.GetIconSprite(-1,self.MapFilters.PlayerFilter);var panel=self.m_filters;var filters=self.MapFilters;panel.Build(filters,sprite);}
  }
 }
}
