using Core.Rumble;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredRumbleDataValuesCodex {
  [Restores("Core.Rumble.RumbleCollection/RumbleOpData",".ctor")]
  public static void Construct(RumbleCollection.RumbleOpData self){self.TimeIn=1f;self.TimeOut=1f;self.LowFrequency=1f;self.HighFrequency=1f;}
  [Restores("Core.Rumble.RumbleController","GetSwitchRumbleValues")]
  public static void Values(RumbleController self,float frequency,float amplitude,out float lowAmplitude,out float lowFrequency,out float highAmplitude,out float highFrequency){
   if(Mathf.Approximately(frequency,0f)&&Mathf.Approximately(amplitude,0f)){lowAmplitude=0f;lowFrequency=0f;highAmplitude=0f;highFrequency=0f;return;}
   // Preserve native multiplication order and output store order (refs may alias).
   float low=(self.SwitchRumble_FreqMod*0.05f)*(frequency*200f);
   float high=(frequency*400f)*(self.SwitchRumble_AmpMod*0.05f);
   float lowAmp=1f-amplitude;
   lowFrequency=low;highFrequency=high;lowAmplitude=lowAmp;highAmplitude=amplitude;
  }
 }
}
