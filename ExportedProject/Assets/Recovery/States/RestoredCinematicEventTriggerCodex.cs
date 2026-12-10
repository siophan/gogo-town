using System;using System.Collections;using System.Collections.Generic;using Core.Cinematics;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCinematicEventTriggerCodex {
 [Restores("Core.Cinematics.CinematicEvent", "GetEvent")]
 public static ICinematicEvent Get(CinematicEvent self,CinematicController controller)=>self;
 [Restores("Core.Cinematics.CinematicEvent", "TriggerEvent")]
 public static bool Trigger(CinematicEvent self,CinematicController controller,bool wait,float delay){self.m_controller=controller;self.m_waitUntilEnded=wait;self.m_isDelayWaiting=wait&&delay>0;if(delay>0){self.StartCoroutine(self.IEDelayTrigger(delay));return false;}return self.InternalTriggerEvent();}
 [Restores("Core.Cinematics.CinematicEvent", "IEDelayTrigger")]
 public static IEnumerator Delay(CinematicEvent self,float delay)=>new NativeDelay(self,delay);
 // Preserve the original state machine's first-step subtraction, null yield and no-op disposal.
 // Only the original factory method is counted; this managed adapter adds no recovered-method count.
 sealed class NativeDelay:IEnumerator<object> {
  readonly CinematicEvent owner;float remaining;int state;
  public NativeDelay(CinematicEvent owner,float delay){this.owner=owner;remaining=delay;state=0;}
  public object Current=>null;
  public bool MoveNext(){if(state!=0&&state!=1)return false;state=-1;remaining-=Time.unscaledDeltaTime;if(remaining<=0){owner.m_isDelayWaiting=false;owner.InternalTriggerEvent();return false;}state=1;return true;}
  public void Dispose(){}
  public void Reset(){throw new NotSupportedException();}
 }
}}
