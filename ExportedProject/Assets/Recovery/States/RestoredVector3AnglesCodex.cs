using System;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredVector3AnglesCodex {
  const string T="Core.Tools.Extensions.Vector3Extensions";
  [Restores(T,"RotateXZ")]
  public static Vector3 RotateXZ(Vector3 v,int angle){float radians=angle*0.0174532924f;float c=MathF.Cos(radians),s=MathF.Sin(radians);return new Vector3(v.x*c-v.z*s,v.y,v.z*c+v.x*s);}
  [Restores(T,"SignedAngle")]
  public static float SignedAngle(Vector2 v1,Vector2 v2){v1=v1.normalized;v2=v2.normalized;float dot=v2.y*v1.y+v2.x*v1.x;float angle=MathF.Acos(Mathf.Max(-1f,Mathf.Min(1f,dot)));float cross=(-v1.y)*v2.x+v2.y*v1.x;return cross>=0?angle:-angle;}
  [Restores(T,"Rotate")]
  public static Vector2 Rotate(Vector2 v,float theta){float c=MathF.Cos(theta),s=MathF.Sin(theta);return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);}
  [Restores(T,"RotateAroundPoint2D")]
  public static Vector3 Around2D(Vector3 point,Vector2 pivot,int rotation){float radians=rotation*0.0174532924f;float s=MathF.Sin(radians),c=MathF.Cos(radians);float x=point.x-pivot.x,z=point.z-pivot.y;return new Vector3(x*c+z*s+pivot.x,point.y,(-x)*s+z*c+pivot.y);}
  [Restores(T,"RotatePointAroundPivot")]
  public static Vector3 Around3D(Vector3 point,Vector3 pivot,Vector3 angles)=>Quaternion.Euler(angles)*(point-pivot)+pivot;
  [Restores(T,"Vector3ToQuaternion")]
  public static Quaternion ToQuaternion(Vector3 x)=>Quaternion.FromToRotation(Vector3.forward,x);
 }
}
