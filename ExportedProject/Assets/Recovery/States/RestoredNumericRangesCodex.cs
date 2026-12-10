using System;
using System.Collections.Generic;
using Core.Common;
using Core.Types;
using Core.Serialization;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredNumericRangesCodex {
  const string I="Core.Types.IntRange",F="Core.Types.FloatRange",C="Core.Common.CurveSO";
  // x86 cvttss2si returns the integer-indefinite value on NaN/overflow.
  static int NativeInt(float value)=>float.IsNaN(value)||value>=2147483648f||value< -2147483648f?int.MinValue:(int)value;
  [Restores(I,"get_Scope")]public static int Scope(ref IntRange self)=>unchecked(self.Max-self.Min);
  [Restores(I,".ctor")]public static void Ctor(ref IntRange self,int min,int max){self.Min=min;self.Max=max;self.Validate();}
  [Restores(I,"Validate")]public static void Validate(ref IntRange self){if(self.Max<self.Min){int old=self.Min;self.Min=self.Max;self.Max=old;}}
  [Restores(I,"InRange")]public static bool Contains(ref IntRange self,int value){self.Validate();return value>=self.Min&&value<=self.Max;}
  [Restores(I,"Evaluate")]public static float Evaluate(ref IntRange self,float percent){self.Validate();return (float)self.Min+(float)unchecked(self.Max-self.Min)*percent;}
  [Restores(I,"Evaluate")]public static float EvaluateCurve(ref IntRange self,AnimationCurve curve,float percent)=>self.Evaluate(curve.Evaluate(percent));
  [Restores(I,"Evaluate")]public static int EvaluateIndex(ref IntRange self,int index,int count){if(index==0)return self.Min;if(index>=unchecked(count-1))return self.Max;return NativeInt(self.Evaluate((float)index/(float)count));}
  [Restores(I,"Distribute")]public static List<int> Distribute(ref IntRange self,int count){var result=new List<int>();for(int i=0;i<count;i++)result.Add(NativeInt(self.Evaluate((float)i/(float)unchecked(count-1))));return result;}
  [Restores(I,"Distribute")]public static List<int> DistributeCurve(ref IntRange self,int count,AnimationCurve curve){var result=new List<int>();for(int i=0;i<count;i++)result.Add(NativeInt(self.Evaluate(curve,(float)i/(float)unchecked(count-1))));return result;}
  [Restores(I,"Serialize")]public static void IntSerialize(ref IntRange self,Serializer serializer)=>serializer.SerializeStruct(ref self);
  [Restores(I,"SerializeChild")]public static void IntChild(ref IntRange self,Serializer serializer){serializer.AddInt(14,ref self.Min,0);serializer.AddInt(14,ref self.Max,0);}
  [Restores(F,"Clamp")]public static float Clamp(ref FloatRange self,float value)=>Math.Clamp(value,self.Min,self.Max);
  [Restores(F,"Clamp")]public static float ClampFlag(ref FloatRange self,float value,out bool clamped){float result=self.Clamp(value);clamped=!Mathf.Approximately(result,value);return result;}
  [Restores(F,"Serialize")]public static void FloatSerialize(ref FloatRange self,Serializer serializer)=>serializer.SerializeStruct(ref self);
  [Restores(F,"SerializeChild")]public static void FloatChild(ref FloatRange self,Serializer serializer){serializer.AddFloat(14,ref self.Min,0);serializer.AddFloat(14,ref self.Max,0);}
 }
}
