using Core.Addressable;
using Core.UI.Map;
using DG.Tweening;
namespace GGT.Recovery.States {
 public static class RestoredMapIconPoolCodex {
  const string T="Core.UI.Map.UIV_MapIcon";
  [Restores(T,"OnTakenFromPool")]
  public static void Take(UIV_MapIcon self){
   self.m_group.alpha=1;
   if(self.m_spriteLoader==null)self.m_spriteLoader=new SpriteLoader();
   self.m_spriteLoader.OnLoadComplete.AddListener(self.EVENT_OnSpriteLoaded);
  }
  [Restores(T,"OnReturnToPool")]
  public static void Return(UIV_MapIcon self){
   self.m_group.alpha=0;self.m_map=null;self.m_target=-1;
   self.m_offscreenCanvas.alpha=0;self.m_targetCanvas.alpha=0;
   self.HidePing();
   if(self.m_spriteLoader!=null){self.m_spriteLoader.ReleaseBound(false);self.m_spriteLoader.OnLoadComplete.RemoveListener(self.EVENT_OnSpriteLoaded);}
  }
  [Restores(T,"HidePing")]
  public static void Hide(UIV_MapIcon self){
   self.m_ping.gameObject.SetActive(false);
   // Native inlines IsPlaying (including DOTween invalid-tween warning) then Complete(false).
   if(self.m_pingSequence!=null&&self.m_pingSequence.IsPlaying())self.m_pingSequence.Complete(false);
  }
 }
}
