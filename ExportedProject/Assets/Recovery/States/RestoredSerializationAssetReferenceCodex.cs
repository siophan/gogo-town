using System.Globalization;
using Core.Serialization;
using Core.Utils;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
 public static class RestoredSerializationAssetReferenceCodex {
  [Restores("Core.Serialization.SerializationExtensions","AddAssetReference")]
  public static void AssetReferenceValue(Serializer self,int version,ref AssetReference value){
   if(self.IsReading){UID uid=default;uid.AddSerialize(self,version);value=uid.IsValid()?new AssetReference(uid.ToString()):null;return;}
   long a=0,b=0;string guid=value?.AssetGUID;
   if(guid!=null&&guid.Length==32){a=long.Parse(guid.Substring(0,16),NumberStyles.HexNumber);b=long.Parse(guid.Substring(16),NumberStyles.HexNumber);}
   self.AddLong(version,ref a,0);self.AddLong(version,ref b,0);
  }
 }
}
