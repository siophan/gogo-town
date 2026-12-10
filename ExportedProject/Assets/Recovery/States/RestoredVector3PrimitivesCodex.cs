using System;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredVector3PrimitivesCodex {
  const string T="Core.Tools.Extensions.Vector3Extensions";
  static int FloorInt(float v){double f=Math.Floor(v);return double.IsNaN(f)||f>=2147483648d||f< -2147483648d?int.MinValue:(int)f;}
  // Native 1800066C0: half-even special case, otherwise FLOAT +/- .5 then floor/ceil.
  static float NativeRound(float v){
   double integral=Math.Truncate((double)v),fraction=(double)v-integral;
   if(v>=0){if(fraction==.5d)return (float)integral+(((long)integral&1)!=0?1f:0f);return MathF.Floor(v+.5f);}
   if(fraction==-.5d)return (float)integral-(((long)integral&1)!=0?1f:0f);return MathF.Ceiling(v-.5f);
  }
  [Restores(T,"IsBasically")]
  public static bool Basically(Vector3 a,Vector3 b,bool ignoreY,float range)=>!(Math.Abs(a.x-b.x)>range||(!ignoreY&&Math.Abs(a.y-b.y)>range)||Math.Abs(a.z-b.z)>range);
  [Restores(T,"ToTopDownVec3")]
  public static Vector3 Top3(Vector3 v)=>new Vector3(v.x,0,v.z);
  [Restores(T,"ToTopDown")]
  public static Vector2 Top2(Vector3 v)=>new Vector2(v.x,v.z);
  [Restores(T,"ToXY")]
  public static Vector2 XY(Vector3 v)=>new Vector2(v.x,v.y);
  [Restores(T,"FloorToTopDownInt")]
  public static Vector2Int Floor(Vector3 v)=>new Vector2Int(FloorInt(v.x),FloorInt(v.z));
  [Restores(T,"ToXZVec3")]
  public static Vector3 XZ3(Vector3 v)=>new Vector3(v.x,0,v.z);
  [Restores(T,"Snap")]
  public static Vector3 Snap(Vector3 v,float increment)=>new Vector3(NativeRound(v.x/increment)*increment,NativeRound(v.y/increment)*increment,NativeRound(v.z/increment)*increment);
  [Restores(T,"IsCloseToZero")]
  public static bool Close(Vector3 v,float epsilon)=>v.x*v.x+v.y*v.y+v.z*v.z<epsilon;
  [Restores(T,"ScaleToVec3")]
  public static Vector3 Scale(Vector3Int v,float scale)=>new Vector3(v.x*scale,v.y*scale,v.z*scale);
  [Restores(T,"XYToVector3")]
  public static Vector3 FromXY(Vector2 v)=>new Vector3(v.x,0,v.y);
  [Restores(T,"XYToVector3XY")]
  public static Vector3 FromXYPlane(Vector2 v)=>new Vector3(v.x,v.y,0);
  [Restores(T,"sqrXZMagnitude")]
  public static float Sqr(Vector3 v)=>v.x*v.x+v.z*v.z;
  [Restores(T,"XZMagnitude")]
  public static float Magnitude(Vector3 v)=>MathF.Sqrt(v.x*v.x+v.z*v.z);
  [Restores(T,"XZ")]
  public static Vector3 XZ(Vector3 v)=>new Vector3(v.x,0,v.z);
  [Restores(T,"MultiplyV3")]
  public static Vector3 Multiply(Vector3 v,Vector3 mul)=>new Vector3(v.x*mul.x,v.y*mul.y,v.z*mul.z);
  [Restores(T,"XZToVector2")]
  public static Vector2 XZ2(Vector3 v)=>new Vector2(v.x,v.z);
  [Restores(T,"XYToVector2")]
  public static Vector2 XY2(Vector3 v)=>new Vector2(v.x,v.y);
 }
}
