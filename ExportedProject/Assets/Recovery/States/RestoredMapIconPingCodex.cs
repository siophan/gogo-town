using Core.UI.Map;
using DG.Tweening;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapIconPingCodex {
  const string T="Core.UI.Map.UIV_MapIcon";
  [Restores(T,"OnPingComplete")]
  public static void Complete(UIV_MapIcon self){var c=self.m_ping.color;c.a=0;self.m_ping.color=c;self.m_ping.rectTransform.localScale=Vector3.zero;}
  [Restores(T,"BeginPing")]
  public static void Begin(UIV_MapIcon self){
   if(self.m_pingSequence!=null&&self.m_pingSequence.IsPlaying()){
    if(!self.m_ping.gameObject.activeSelf)self.m_ping.gameObject.SetActive(true);
    return;
   }
   self.OnPingComplete();self.m_ping.gameObject.SetActive(true);
   self.m_pingSequence=DOTween.Sequence();
   self.m_pingSequence.Insert(0,self.m_ping.DOFade(1,1));
   self.m_pingSequence.Insert(1,self.m_ping.DOFade(0,2));
   self.m_pingSequence.Insert(0,self.m_ping.rectTransform.DOScale(1,3));
   self.m_pingSequence.AppendInterval(.5f);
   self.m_pingSequence.SetLoops(-1);
   self.m_pingSequence.OnComplete(self.OnPingComplete);
   self.m_pingSequence.Play();
  }
  [Restores(T,"TryShowPing")]
  public static void Try(UIV_MapIcon self){
   if((int)self.m_map.m_trackMode==0&&self.m_target==self.m_map.OwnerActorId){self.HidePing();return;}
   if(self.m_target>=1&&self.m_target<=4)self.BeginPing();else self.HidePing();
  }
 }
}
