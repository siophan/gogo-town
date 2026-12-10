using Core.Rumble;
namespace GGT.Recovery.States {
 public static class RestoredRumbleEnvelopeCodex {
  [Restores("Core.Rumble.RumbleController/RumbleOperation",".ctor")]
  public static void Construct(RumbleController.RumbleOperation self,float timeIn,float timeOut,float frequency,float amplitude){self.timeIn=timeIn;self.timeOut=timeOut;self.frequency=frequency;self.amplitude=amplitude;self.life=timeIn+timeOut;}
  // Native comiss zero,remaining / jae terminates only ordered <=0; unordered follows calculation.
  // Native comiss remaining,out / jbe means unordered chooses the division branch, as does !(remaining>out).
  [Restores("Core.Rumble.RumbleController/RumbleOperation","UpdateAndSum")]
  public static bool Sum(RumbleController.RumbleOperation self,ref float frequency,ref float amplitude,float dt){
   self.life-=dt;
   if(self.life<=0f)return true;
   float weight;
   if(self.life>self.timeOut)weight=1f-(self.life-self.timeOut)/self.timeIn;
   else weight=self.life/self.timeOut;
   frequency+=weight*self.frequency;
   amplitude+=weight*self.amplitude;
   return false;
  }
 }
}
