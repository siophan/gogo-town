using System;
using Core.Serialization;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredSerializationQuantisedCodex {
  const string T="Core.Serialization.Serializer";
  // Native Mathf.RoundToInt: Math.Round(ties-even) followed by x86 cvttsd2si.
  static int RoundedInt(float value){double d=Math.Round((double)value);return double.IsNaN(d)||d>=2147483648d||d< -2147483648d?int.MinValue:(int)d;}
  [Restores(T,"AddFloatQuantised")]
  public static void Float(Serializer self,int version,ref float value,float fallback){
   if(!self.IsReading){
    int encoded=RoundedInt(value*100f);if(encoded<short.MinValue)encoded=short.MinValue;else if(encoded>short.MaxValue)encoded=short.MaxValue;
    if(encoded==short.MinValue||encoded==short.MaxValue){self.BinaryWriter.Write(short.MaxValue);self.BinaryWriter.Write(value);}else self.BinaryWriter.Write((short)encoded);
   }else{
    if(self.Version<version){value=fallback;return;}
    short encoded=self.BinaryReader.ReadInt16();
    // Native reads Int32 and NUMERICALLY converts it to float for the escape path.
    // This unusual wire asymmetry is deliberate; do not replace with ReadSingle.
    value=encoded==short.MaxValue?(float)self.BinaryReader.ReadInt32():encoded/100f;
   }
  }
  [Restores(T,"AddVec3Quantised")]
  public static void Vec3(Serializer self,int version,ref Vector3 value,Vector3 fallback){self.AddFloatQuantised(version,ref value.x,fallback.x);self.AddFloatQuantised(version,ref value.y,fallback.y);self.AddFloatQuantised(version,ref value.z,fallback.z);}
  [Restores(T,"AddQuaternionQuantised")]
  public static void QuaternionValue(Serializer self,int version,ref Quaternion value,Quaternion fallback){self.AddFloatQuantised(version,ref value.x,fallback.x);self.AddFloatQuantised(version,ref value.y,fallback.y);self.AddFloatQuantised(version,ref value.z,fallback.z);self.AddFloatQuantised(version,ref value.w,fallback.w);}
 }
}
