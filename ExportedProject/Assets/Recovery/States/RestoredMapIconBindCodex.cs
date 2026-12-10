using System;
using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapIconBindCodex {
  [Restores("Core.UI.Map.UIV_MapIcon","Set")]
  public static void Set(UIV_MapIcon self,UIV_Map a_map,int a_actorId,MapFiltersSO.Filter a_filter,float a_zoomPercent){
   if(!self.m_initalised)self.Init();
   if(self.m_colourImages.Length==0)return;
   if(!self.m_defaultSprite)self.m_defaultSprite=self.m_colourImages[0].sprite;
   self.m_iconLoaded=true;self.m_cachedSize=-1;self.m_cachedFootprintRotation=-1;
   self.m_map=a_map;self.m_target=a_actorId;self.m_filter=a_filter;
   self.TryShowPing();
   self.SetColour(a_filter.GetIconColour(a_actorId));
   self.m_spriteImage.sprite=!a_filter.TryUseIconModule&&a_filter.IconSprite?a_filter.IconSprite:self.m_defaultSprite;
   self.m_iconLoaded=false;
   switch((int)self.m_filter.DistanceAbstraction){
    case 0:self.m_distanceImage.sprite=a_filter.IconSprite?a_filter.IconSprite:self.m_defaultSprite;break;
    case 1:if(self.m_filter.TryUseIconModule)self.LoadAddressableImage();break;
    case 2:break;
    default:throw new ArgumentOutOfRangeException();
   }
   self.m_showOffscreen=a_filter.ShowIconOffscreen;
   self.m_offscreenCanvas.alpha=0;self.m_targetCanvas.alpha=1;
   self.m_lastZoom=a_zoomPercent;self.SetCurrentZoomLevel(a_zoomPercent);
   self.UpdateVisual(self.m_lastZoom,a_map.m_currentLevel);
  }
 }
}
