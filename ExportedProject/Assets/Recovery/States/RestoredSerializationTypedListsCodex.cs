using System;
using System.Collections.Generic;
using Core.Common;
using Core.Serialization;
namespace GGT.Recovery.States {
 public static class RestoredSerializationTypedListsCodex {
  [Restores("Core.Serialization.Serializer","AddListInt")]
  public static void IntList(Serializer self,int version,ref List<int> value,List<int> fallback){
   if(!self.IsReading){var write=self.WriteEncodedInt;if(value==null){self.WriteEncodedInt(-1);return;}int count=value.Count;self.WriteEncodedInt(count);for(int i=0;i<count;i++)write(value[i]);return;}
   var read=self.ReadEncodedInt;var ignoredWrite=self.WriteEncodedInt;
   if(self.Version<version){value=fallback;return;}
   int length=self.ReadEncodedInt();if(length==-1){value=null;return;}
   var result=new List<int>(length);for(int i=0;i<length;i++)result.Add(read());value=result;
  }
  // Native stores these two delegates in SerializationExtensions.SOSerializeCache<T>.
  // Reuse typed helper caches without claiming its separate readonly fields are restored.
  static class Cache<T>where T:ScriptableObjectWithGUID {
   internal static readonly Func<Serializer,int,T> Read=(s,v)=>SerializationExtensions.ReadSO<T>(s,v,null);
   internal static readonly Action<T,int,Serializer> Write=(item,v,s)=>SerializationExtensions.WriteSO(s,v,item);
  }
  [Restores("Core.Serialization.SerializationExtensions","AddListSO")]
  public static void Assets<T>(Serializer self,int version,ref List<T> value,List<T> fallback)where T:ScriptableObjectWithGUID=>self.AddList(version,ref value,fallback,Cache<T>.Read,Cache<T>.Write);
 }
}
