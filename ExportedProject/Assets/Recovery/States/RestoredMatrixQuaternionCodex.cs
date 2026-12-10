using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMatrixQuaternionCodex {
  const string T="Core.Utils.BaseExtensions";
  [Restores(T,"MatrixLerp")]
  public static Matrix4x4 Lerp(Matrix4x4 source,Matrix4x4 target,float alpha){var result=new Matrix4x4();float t=alpha<0?0:alpha>1?1:alpha;for(int i=0;i<16;i++)result[i]=source[i]+(target[i]-source[i])*t;return result;}
  [Restores(T,"GetPerspectiveProjection")]
  public static Matrix4x4 Perspective(float left,float right,float bottom,float top,float near,float far){var result=new Matrix4x4();result.m00=(near+near)/(right-left);result.m02=(left+right)/(right-left);result.m11=(near+near)/(top-bottom);result.m12=(bottom+top)/(top-bottom);result.m22=-(near+far)/(far-near);result.m23=-((far+far)*near)/(far-near);result.m32=-1f;return result;}
  [Restores(T,"Append")]
  public static Quaternion Append(Quaternion source,Quaternion quaternion)=>quaternion*source;
  [Restores(T,"FromToRotation")]
  public static Quaternion FromTo(Quaternion source,Quaternion target)=>Quaternion.Inverse(source)*target;
  [Restores(T,"Scale")]
  public static Quaternion Scale(Quaternion source,float scale)=>Quaternion.SlerpUnclamped(Quaternion.identity,source,scale);
 }
}
