using System;
using Core.Types;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredInterpolatedValuesCodex {
  const string I="Core.Types.InterpolatedValue`1",F="Core.Types.InterpolatedFloat";
  [Restores(I,"get_Target")]public static T Target<T>(InterpolatedValue<T> self)=>InterpolatedValue<T>.__f_m_target(self);
  [Restores(I,".ctor")]public static void Ctor<T>(InterpolatedValue<T> self,T value)=>Clear(self,value);
  [Restores(I,"Clear")]public static void Clear<T>(InterpolatedValue<T> self,T value){InterpolatedValue<T>.__f_m_startValue(self)=value;InterpolatedValue<T>.__f_m_target(self)=value;self.Value=value;InterpolatedValue<T>.__f_m_complete(self)=true;}
  [Restores(I,"Set")]public static void Set<T>(InterpolatedValue<T> self,T target,CurveHelper.CurveType curve,float duration){InterpolatedValue<T>.__f_m_startValue(self)=self.Value;InterpolatedValue<T>.__f_m_target(self)=target;InterpolatedValue<T>.__f_m_duration(self)=duration;InterpolatedValue<T>.__f_m_curveType(self)=curve;InterpolatedValue<T>.__f_m_time(self)=0;InterpolatedValue<T>.__f_m_complete(self)=false;}
  [Restores(I,"DoUpdate")]public static void Update<T>(InterpolatedValue<T> self,float delta){
   if(InterpolatedValue<T>.__f_m_complete(self))return;
   // Native adds delta first; NaN follows the interpolation branch, not completion.
   float time=delta+InterpolatedValue<T>.__f_m_time(self);InterpolatedValue<T>.__f_m_time(self)=time;
   float percent=time/InterpolatedValue<T>.__f_m_duration(self);
   if(percent>=1){self.Value=InterpolatedValue<T>.__f_m_target(self);InterpolatedValue<T>.__f_m_complete(self)=true;}
   else self.Value=self.Interpolate(CurveHelper.CurveByType(percent,InterpolatedValue<T>.__f_m_curveType(self)));
  }
  [Restores(F,".ctor")]public static void FloatCtor(InterpolatedFloat self,float value)=>Clear<float>(self,value);
  [Restores(F,"Interpolate")]public static float Interpolate(InterpolatedFloat self,float percent){if(percent<0)percent=0;else if(percent>1)percent=1;float start=InterpolatedValue<float>.__f_m_startValue(self);return start+(InterpolatedValue<float>.__f_m_target(self)-start)*percent;}
  [Restores("Core.Utils.CurveHelper","CurveByType")]public static float Curve(float x,CurveHelper.CurveType type){
   switch((int)type){
    case 1:return (3f-(x+x))*(x*x);
    case 2:return -(MathF.Sqrt(1f-x*x)-1f);
    case 3:{float shifted=x-1f;return MathF.Sqrt(1f-shifted*shifted);}
    case 4:return MathF.Sin(((x-0.075f)*6.2831855f)/0.3f)*MathF.Pow(2f,x*-10f)+1f;
    default:return x;
   }
  }
 }
}
