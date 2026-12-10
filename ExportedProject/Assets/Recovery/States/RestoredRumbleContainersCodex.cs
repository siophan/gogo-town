using Core.Rumble;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredRumbleContainersCodex {
  [Restores("Core.Rumble.RumbleController","SetMotorSpeedOverride")]
  public static void Set(RumbleController self,float low,float high,int frames){RumbleController.__f_m_summedFrequency(self)=low;RumbleController.__f_m_summedAmplitude(self)=high;RumbleController.__f_m_overrideSetMotorsFrameCount(self)=frames;}
  [Restores("Core.Rumble.RumbleController","HasMotorSpeedOverride")]
  public static bool Has(RumbleController self)=>RumbleController.__f_m_overrideSetMotorsFrameCount(self)!=0;
  [Restores("Core.Rumble.RumbleController","ClearMotorSpeedOverride")]
  public static void Clear(RumbleController self){RumbleController.__f_m_overrideSetMotorsFrameCount(self)=0;}
  [Restores("Core.Rumble.RumbleController","AddRumble")]
  public static void Add(RumbleController self,float timeIn,float timeOut,float low,float high){
   // comiss epsilon,low / jb includes unordered; NaN is retained, no clamping.
   if(low<=Mathf.Epsilon&&high<=Mathf.Epsilon)return;
   RumbleController.__f_m_rumbleOps(self).Add(new RumbleController.RumbleOperation(timeIn,timeOut,low,high));
  }
  [Restores("Core.Rumble.RumbleController","AddRumble")]
  public static void AddData(RumbleController self,ref RumbleCollection.RumbleOpData data){self.AddRumble(data.TimeIn,data.TimeOut,data.LowFrequency,data.HighFrequency);}
 }
}
