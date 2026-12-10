using Core.Serialization;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredSerializationGeometryCodex {
  const string T="Core.Serialization.Serializer";
  [Restores(T,"AddVec3")]
  public static void Vec3(Serializer self,int version,ref Vector3 value,Vector3 fallback){
   self.AddInternalFloat(version,ref value.x,fallback.x);self.AddInternalFloat(version,ref value.y,fallback.y);self.AddInternalFloat(version,ref value.z,fallback.z);
  }
  [Restores(T,"AddQuaternion")]
  public static void QuaternionValue(Serializer self,int version,ref Quaternion value,Quaternion fallback){
   self.AddInternalFloat(version,ref value.x,fallback.x);self.AddInternalFloat(version,ref value.y,fallback.y);self.AddInternalFloat(version,ref value.z,fallback.z);self.AddInternalFloat(version,ref value.w,fallback.w);
   if(value.x==0f&&value.y==0f&&value.z==0f&&value.w==0f)value=Quaternion.identity;
  }
  [Restores(T,"AddVec2Int")]
  public static void Vec2Int(Serializer self,int version,ref Vector2Int value,Vector2Int fallback){
   int x=value.x,y=value.y;self.AddInt(version,ref x,fallback.x);self.AddInt(version,ref y,fallback.y);value=new Vector2Int(x,y);
  }
 }
}
