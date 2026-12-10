using Core.Serialization;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredSerializationColourVectorCodex {
  [Restores("Core.Serialization.Serializer","AddColor32")]
  public static void Colour(Serializer self,int version,ref Color32 value,Color32 fallback){self.AddByte(version,ref value.r,fallback.r);self.AddByte(version,ref value.g,fallback.g);self.AddByte(version,ref value.b,fallback.b);self.AddByte(version,ref value.a,fallback.a);}
  [Restores("Core.Serialization.Serializer","AddVec2")]
  public static void Vec2(Serializer self,int version,ref Vector2 value,Vector2 fallback){self.AddFloat(version,ref value.x,fallback.x);self.AddFloat(version,ref value.y,fallback.y);}
 }
}
