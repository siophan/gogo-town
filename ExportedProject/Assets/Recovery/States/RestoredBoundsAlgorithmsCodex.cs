using UnityEngine;
using Core.Tools.Extensions;
namespace GGT.Recovery.States {
 public static class RestoredBoundsAlgorithmsCodex {
  const string T="Core.Tools.Extensions.BoundsExtensions";
  [Restores(T,"RotateBounds")]
  public static Bounds RotateAngles(Bounds bounds,int yRotation,int zRotation)=>BoundsExtensions.RotateBounds(bounds,Quaternion.Euler(0,yRotation,zRotation));
  [Restores(T,"RotateBounds")]
  public static Bounds Rotate(Bounds bounds,Quaternion rotation){
   var corners=BoundsExtensions.GetCorners(bounds);
   for(int i=0;i<corners.Length;i++)corners[i]=BoundsExtensions.RotatePointAroundPivot(corners[i],bounds.center,rotation);
   var result=new Bounds(corners[0],Vector3.zero);
   for(int i=1;i<corners.Length;i++)result.Encapsulate(corners[i]);
   return result;
  }
  [Restores(T,"GetCorners")]
  public static Vector3[] Corners(Bounds bounds){
   var c=bounds.center;var e=bounds.extents;
   return new[]{c+new Vector3(e.x,e.y,e.z),c+new Vector3(e.x,e.y,-e.z),c+new Vector3(e.x,-e.y,e.z),c+new Vector3(e.x,-e.y,-e.z),c+new Vector3(-e.x,e.y,e.z),c+new Vector3(-e.x,e.y,-e.z),c+new Vector3(-e.x,-e.y,e.z),c+new Vector3(-e.x,-e.y,-e.z)};
  }
  [Restores(T,"RotatePointAroundPivot")]
  public static Vector3 Point(Vector3 point,Vector3 pivot,Quaternion rotation)=>rotation*(point-pivot)+pivot;
  [Restores(T,"RectToBounds")]
  public static Bounds RectBounds(RectInt rect)=>new Bounds(new Vector3(rect.x+rect.width*0.5f,0,rect.y+rect.height*0.5f),new Vector3(rect.width,0,rect.height));
 }
}
