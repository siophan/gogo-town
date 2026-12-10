using UnityEngine;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredSpringValuesCodex {
  const string S="Core.Utils.SpringHelper",F=S+"/SpringFloat",V=S+"/SpringVector3";
  [Restores(S,"EvalAnalyticSpring")]
  public static void Evaluate(ref float current,ref float velocity,float target,float damping,float frequency,float delta){
   if(delta<=0)return;
   float displacement=target-current;
   float damp=damping*delta;damp*=frequency;damp+=1f;
   float h=frequency*frequency;h*=delta;
   float hh=h*delta;
   float nextVelocity=displacement*h+velocity;
   float nextCurrent=delta*velocity+damp*current;
   float inverse=1f/(hh+damp);
   nextCurrent+=hh*target;
   nextCurrent*=inverse;nextVelocity=inverse*nextVelocity;
   current=nextCurrent;velocity=nextVelocity;
  }
  [Restores(F,".ctor")]
  public static void FloatCtor(SpringHelper.SpringFloat self,float starting,float damping,float frequency){SpringHelper.SpringFloat.__f_currentVal(self)=starting;SpringHelper.SpringFloat.__f_velocity(self)=0;SpringHelper.SpringFloat.__f_damping(self)=damping;SpringHelper.SpringFloat.__f_frequency(self)=frequency;}
  [Restores(F,"UpdateSettings")]
  public static void FloatSettings(SpringHelper.SpringFloat self,float damping,float frequency){SpringHelper.SpringFloat.__f_damping(self)=damping;SpringHelper.SpringFloat.__f_frequency(self)=frequency;}
  [Restores(F,"SetCurrentVal")]
  public static void FloatSet(SpringHelper.SpringFloat self,float value,bool clearVelocity){SpringHelper.SpringFloat.__f_currentVal(self)=value;if(clearVelocity)SpringHelper.SpringFloat.__f_velocity(self)=0;}
  [Restores(F,"SimulateSpring")]
  public static float FloatSim(SpringHelper.SpringFloat self,float delta,float target){SpringHelper.EvalAnalyticSpring(ref SpringHelper.SpringFloat.__f_currentVal(self),ref SpringHelper.SpringFloat.__f_velocity(self),target,SpringHelper.SpringFloat.__f_damping(self),SpringHelper.SpringFloat.__f_frequency(self),delta);return SpringHelper.SpringFloat.__f_currentVal(self);}
  [Restores(V,".ctor")]
  public static void VectorCtorScalar(SpringHelper.SpringVector3 self,Vector3 starting,float damping,float frequency){SpringHelper.SpringVector3.__f_currentVal(self)=starting;SpringHelper.SpringVector3.__f_velocity(self)=Vector3.zero;SpringHelper.SpringVector3.__f_damping(self)=Vector3.one*damping;SpringHelper.SpringVector3.__f_frequency(self)=Vector3.one*frequency;}
  [Restores(V,".ctor")]
  public static void VectorCtor(SpringHelper.SpringVector3 self,Vector3 starting,Vector3 damping,Vector3 frequency){SpringHelper.SpringVector3.__f_currentVal(self)=starting;SpringHelper.SpringVector3.__f_velocity(self)=Vector3.zero;SpringHelper.SpringVector3.__f_damping(self)=damping;SpringHelper.SpringVector3.__f_frequency(self)=frequency;}
  [Restores(V,"UpdateSettings")]
  public static void VectorSettingsScalar(SpringHelper.SpringVector3 self,float damping,float frequency){SpringHelper.SpringVector3.__f_damping(self)=Vector3.one*damping;SpringHelper.SpringVector3.__f_frequency(self)=Vector3.one*frequency;}
  [Restores(V,"UpdateSettings")]
  public static void VectorSettings(SpringHelper.SpringVector3 self,Vector3 damping,Vector3 frequency){SpringHelper.SpringVector3.__f_damping(self)=damping;SpringHelper.SpringVector3.__f_frequency(self)=frequency;}
  [Restores(V,"SetCurrentVal")]
  public static void VectorSet(SpringHelper.SpringVector3 self,Vector3 value,bool clearVelocity){SpringHelper.SpringVector3.__f_currentVal(self)=value;if(clearVelocity)SpringHelper.SpringVector3.__f_velocity(self)=Vector3.zero;}
  [Restores(V,"SimulateSpring")]
  public static Vector3 VectorSim(SpringHelper.SpringVector3 self,float delta,Vector3 target){
   ref var c=ref SpringHelper.SpringVector3.__f_currentVal(self);ref var v=ref SpringHelper.SpringVector3.__f_velocity(self);
   var d=SpringHelper.SpringVector3.__f_damping(self);var f=SpringHelper.SpringVector3.__f_frequency(self);
   SpringHelper.EvalAnalyticSpring(ref c.x,ref v.x,target.x,d.x,f.x,delta);
   SpringHelper.EvalAnalyticSpring(ref c.y,ref v.y,target.y,d.y,f.y,delta);
   SpringHelper.EvalAnalyticSpring(ref c.z,ref v.z,target.z,d.z,f.z,delta);return c;
  }
  [Restores(V,"GetCurrentVal")]
  public static Vector3 VectorValue(SpringHelper.SpringVector3 self)=>SpringHelper.SpringVector3.__f_currentVal(self);
  [Restores(V,"GetCurrentVelocity")]
  public static Vector3 VectorVelocity(SpringHelper.SpringVector3 self)=>SpringHelper.SpringVector3.__f_velocity(self);
 }
}
