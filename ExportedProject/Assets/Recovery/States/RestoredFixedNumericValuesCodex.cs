using System;
using Core.Types;
using Core.Serialization;
namespace GGT.Recovery.States {
 public static class RestoredFixedNumericValuesCodex {
  const string L="Core.Types.FixedSizeList`1",D="Core.Types.DecimalInt",F="Core.Types.FloatModifier";
  [Restores(L,"get_FixedSize")]public static int Size<T>(FixedSizeList<T> self)=>FixedSizeList<T>.__f_m_size(self);
  [Restores(L,".ctor")]public static void ListCtor<T>(FixedSizeList<T> self,int size)=>FixedSizeList<T>.__f_m_size(self)=size;
  [Restores(L,"AddFixed")]public static void Add<T>(FixedSizeList<T> self,T value){self.Add(value);while(self.Count>self.FixedSize)self.RemoveAt(0);}
  [Restores(F,"Modify")]public static float Modify(ref FloatModifier self,float value){switch((int)self.Mode){case 0:return self.Value;case 1:return value*self.Value;default:throw new ArgumentOutOfRangeException();}}
  // Native helper0x1805A68A0: float->double, floor, cvttsd2si (integer-indefinite for overflow/NaN).
  static int FloorNative(float value){double floor=Math.Floor((double)value);return double.IsNaN(floor)||floor>=2147483648d||floor< -2147483648d?int.MinValue:(int)floor;}
  [Restores(D,"get_RawValue")]public static int Raw(ref DecimalInt self)=>DecimalInt.__f_m_rawValue(ref self);
  [Restores(D,"get_Value")]public static int Value(ref DecimalInt self)=>FloorNative((float)DecimalInt.__f_m_rawValue(ref self)/1000f);
  [Restores(D,".ctor")]public static void DecimalCtor(ref DecimalInt self,float value)=>DecimalInt.__f_m_rawValue(ref self)=FloorNative(value*1000f);
  [Restores(D,"SetValue")]public static void SetFloat(ref DecimalInt self,float value)=>DecimalInt.__f_m_rawValue(ref self)=FloorNative(value*1000f);
  [Restores(D,"SetValue")]public static void SetInt(ref DecimalInt self,int value)=>DecimalInt.__f_m_rawValue(ref self)=FloorNative((float)value*1000f);
  [Restores(D,"SetRawValue")]public static void SetRaw(ref DecimalInt self,int value)=>DecimalInt.__f_m_rawValue(ref self)=value;
  [Restores(D,"ToRaw")]public static int ToRaw(float value)=>FloorNative(value*1000f);
  [Restores(D,"FromRaw")]public static int FromRaw(int value)=>FloorNative((float)value/1000f);
  [Restores(D,"Serialize")]public static void Serialize(ref DecimalInt self,Serializer serializer)=>serializer.SerializeStruct(ref self);
  [Restores(D,"SerializeChild")]public static void Child(ref DecimalInt self,Serializer serializer)=>serializer.AddInt(14,ref DecimalInt.__f_m_rawValue(ref self),0);
 }
}
