using Core.Actors.Modules;
using Core.UI.Map;
using Core.UserIcons;
using UnityEngine;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
 public static class RestoredMapIconZoomCodex {
  const string T="Core.UI.Map.UIV_MapIcon";
  [Restores(T,".ctor")] public static void Ctor(UIV_MapIcon self){self.m_cachedFootprintRotation=-1;self.m_cachedSize=-1;}
  // Existing AddressableLoad uses the exported Editor resource adapter. This restores the
  // native UI control flow, not the missing original platform Addressables catalog.
  [Restores(T,"LoadAddressableImage")]
  public static void Load(UIV_MapIcon self){
   AssetReferenceSprite reference;
   if(UserIconModule.Components.Has(self.m_target)) reference=UserIconModule.GetIcon(self.m_target);
   else {
    reference=IconModule.GetIconOrElse(self.m_target,null);
    if(reference==null||!reference.RuntimeKeyIsValid()){self.m_iconLoaded=true;return;}
   }
   self.m_spriteImage.enabled=false;
   self.m_spriteLoader.Load(reference);
   self.m_spriteImage.color=Color.white;
   self.m_iconLoaded=true;
  }
  [Restores(T,"SetFar")]
  public static void Far(UIV_MapIcon self,float a_speed){
   SetAlphas(self,(int)self.m_filter.DistanceAbstraction==2?0f:1f,0f,a_speed);
  }
  [Restores(T,"SetClose")]
  public static void Close(UIV_MapIcon self,float a_speed){
   bool use=self.m_filter.TryUseIconModule;
   SetAlphas(self,use?0f:1f,use?1f:0f,a_speed);
   if(self.m_filter.TryUseIconModule&&!self.m_iconLoaded)self.LoadAddressableImage();
  }
  static void SetAlphas(UIV_MapIcon self,float distance,float sprite,float speed){
   if(speed>0f){self.m_distanceImage.CrossFadeAlpha(distance,speed,true);self.m_spriteImage.CrossFadeAlpha(sprite,speed,true);}
   else {
    // Native reads both colors before the first write: a missing sprite does not alter distance.
    Color d=self.m_distanceImage.color;Color s=self.m_spriteImage.color;
    d.a=distance;s.a=sprite;self.m_distanceImage.color=d;self.m_spriteImage.color=s;
   }
  }
  [Restores(T,"SetCurrentZoomLevel")]
  public static void Current(UIV_MapIcon self,float a_percent){
   if((int)self.m_filter.DistanceAbstraction==1){self.SetClose(0);return;}
   if(a_percent<=.2f)self.SetFar(0);else self.SetClose(0);
   self.m_lastZoom=a_percent;
  }
  [Restores(T,"RefreshZoomLevel")]
  public static void Refresh(UIV_MapIcon self,float a_percent){
   if((int)self.m_filter.DistanceAbstraction==1)return;
   if(self.m_lastZoom>a_percent&&a_percent<=.2f)self.SetFar(0);
   else if(a_percent>self.m_lastZoom&&a_percent>.2f)self.SetClose(0);
   self.m_lastZoom=a_percent;
  }
 }
}
