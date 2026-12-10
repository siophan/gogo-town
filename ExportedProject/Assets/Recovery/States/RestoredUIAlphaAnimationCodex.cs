using System;
using Core.UI.Components;
namespace GGT.Recovery.States {
 public static class RestoredUIAlphaAnimationCodex {
  const string T="Core.UI.Components.UIC_ImageAlphaAnimation";
  [Restores(T,"OnEnableInternal")]
  public static void Enable(UIC_ImageAlphaAnimation self) {
   if(self.m_activateOnEnable)self.Activate(true);
   float delay=self.m_delay;
   self.m_phase=delay>0f?UIC_ImageAlphaAnimation.EPhase.Delay:UIC_ImageAlphaAnimation.EPhase.Run;
   self.m_time=delay>0f?delay:self.m_duration;
   self.Evaluate(0f);
  }
  [Restores(T,"Evaluate")]
  public static void Evaluate(UIC_ImageAlphaAnimation self,float a_time) {var canvas=self.m_canvasGroup;float alpha=self.m_curve.Evaluate(a_time);canvas.alpha=alpha;}
  [Restores(T,"DoLateUpdateInternal")]
  public static void LateUpdate(UIC_ImageAlphaAnimation self,float a_deltaTime)=>Run(self,a_deltaTime);
  [Restores(T,"Run")]
  public static void Run(UIC_ImageAlphaAnimation self,float a_deltaTime) {
   float remaining=self.m_time-a_deltaTime;self.m_time=remaining;
   switch(self.m_phase) {
    case UIC_ImageAlphaAnimation.EPhase.Run:
     self.Evaluate(remaining/self.m_duration);
     if(self.m_time<0f){float next=self.m_time+self.m_pause;self.m_phase=UIC_ImageAlphaAnimation.EPhase.Pause;self.m_time=next;}
     return;
    case UIC_ImageAlphaAnimation.EPhase.Delay:
    case UIC_ImageAlphaAnimation.EPhase.Pause:
     if(remaining<0f){remaining=remaining+self.m_duration;self.m_phase=UIC_ImageAlphaAnimation.EPhase.Run;self.m_time=remaining;self.Evaluate(remaining/self.m_duration);}
     return;
    default:throw new ArgumentOutOfRangeException();
   }
  }
 }
}
