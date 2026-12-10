using System;
using Core.Serialization;
using Unity.Collections.LowLevel.Unsafe;
namespace GGT.Recovery.States {
 public static class RestoredSerializationEnumsCodex {
  [Restores("Core.Serialization.Serializer","AddEnum")]
  public static void EnumValue<T>(Serializer self,int version,ref T value,T fallback)where T:Enum,IConvertible{
   if(!self.IsReading)self.WriteEncodedIntInternal(UnsafeUtility.As<T,int>(ref value));
   else if(self.Version<version)value=fallback;
   else{int decoded=self.ReadEncodedIntInternal();value=UnsafeUtility.As<int,T>(ref decoded);}
  }
  [Restores("Core.Serialization.Serializer","AddFlags")]
  public static void Flags<T>(Serializer self,int version,ref T value,T fallback)where T:Enum,IConvertible{
   if(!self.IsReading)self.BinaryWriter.Write(value.ToUInt32(null));
   else if(self.Version<version)value=fallback;
   else value=(T)(object)self.BinaryReader.ReadUInt32();
  }
 }
}
