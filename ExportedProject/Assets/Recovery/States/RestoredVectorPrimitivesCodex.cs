using System;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredVectorPrimitivesCodex {
  const string V="Core.Tools.Extensions.Vector2Extensions",I="Core.Tools.Extensions.Vector2IntExtensions",Q="Core.Tools.Extensions.QuaternionExtensions";
  static int NativeInt(double v)=>double.IsNaN(v)||v>=2147483648d||v< -2147483648d?int.MinValue:(int)v;
  [Restores(V,"ToXZVec3")]
  public static Vector3 ToXZ(Vector2 v)=>new Vector3(v.x,0,v.y);
  [Restores(V,"FloorToInt")]
  public static Vector2Int Floor(Vector2 v)=>new Vector2Int(NativeInt(Math.Floor(v.x)),NativeInt(Math.Floor(v.y)));
  [Restores(V,"RoundToInt")]
  public static Vector2Int Round(Vector2 v)=>new Vector2Int(NativeInt(Math.Round(v.x,MidpointRounding.ToEven)),NativeInt(Math.Round(v.y,MidpointRounding.ToEven)));
  [Restores(V,"Clamp")]
  public static Vector2 Clamp(Vector2 v,Vector2 min,Vector2 max)=>new Vector2(Mathf.Clamp(v.x,min.x,max.x),Mathf.Clamp(v.y,min.y,max.y));
  [Restores(V,"IsBasically")]
  public static bool Basically(Vector2 a,Vector2 b)=>!(Math.Abs(a.x-b.x)>0.01f||Math.Abs(a.y-b.y)>0.01f);
  [Restores(I,"ToXZVec3")]
  public static Vector3 IntXZ(Vector2Int v)=>new Vector3(v.x,0,v.y);
  [Restores(I,"ToXY")]
  public static Vector3 IntXY(Vector2Int v)=>new Vector3(v.x,v.y,0);
  [Restores(I,"Contains")]
  public static bool Contains(Vector2Int cell,Vector2 point)=>point.x>=(float)cell.x&&point.x<=(float)unchecked(cell.x+1)&&point.y>=(float)cell.y&&point.y<=(float)unchecked(cell.y+1);
  [Restores("Core.Tools.Extensions.Vector3IntExtensions","ToVec3")]
  public static Vector3 Int3(Vector3Int v)=>new Vector3(v.x,v.y,v.z);
  [Restores("Core.Tools.Extensions.FloatExtensions","Clamp01")]
  public static float Clamp01(float v)=>Mathf.Clamp01(v);
  [Restores(Q,"IsNearIdentity")]
  public static bool Identity(Quaternion q,float threshold)=>Math.Abs(Quaternion.Dot(q,Quaternion.identity))>threshold;
  [Restores(Q,"IsNearEqual")]
  public static bool Equal(Quaternion q,Quaternion other,float threshold)=>Math.Abs(Quaternion.Dot(q,other))>threshold;
 }
}
