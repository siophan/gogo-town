using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredCameraProjectionQueriesCodex {
  const string T="Core.Utils.BaseExtensions";
  [Restores(T,"GetPerspectiveProjection")]
  public static Matrix4x4 Projection(Camera camera)=>BaseExtensions.GetPerspectiveProjection(camera,0f,0f);
  [Restores(T,"GetPerspectiveProjection")]
  public static Matrix4x4 ProjectionOffset(Camera camera,float offsetX,float offsetY){
   if(!camera)return Matrix4x4.identity;
   float halfY=Mathf.Tan(camera.fieldOfView*.008726646192371845f);float halfX=camera.aspect*halfY;
   float shiftX=(2f/camera.pixelWidth)*halfX*offsetX;int height=camera.pixelHeight;
   float far=camera.farClipPlane;float near=camera.nearClipPlane;
   float shiftY=(2f/height)*halfY*offsetY;
   return BaseExtensions.GetPerspectiveProjection((shiftX-halfX)*near,(shiftX+halfX)*near,(shiftY-halfY)*near,(shiftY+halfY)*near,near,far);
  }
  [Restores(T,"GetPerspectiveProjectionCornerRay")]
  public static Vector4 Corner(Camera camera)=>BaseExtensions.GetPerspectiveProjectionCornerRay(camera,0f,0f);
  [Restores(T,"GetPerspectiveProjectionCornerRay")]
  public static Vector4 CornerOffset(Camera camera,float offsetX,float offsetY){
   if(!camera)return Vector4.zero;
   float halfY=Mathf.Tan(camera.fieldOfView*.008726646192371845f);float halfX=camera.aspect*halfY;
   float shiftX=(2f/camera.pixelWidth)*halfX*offsetX;int height=camera.pixelHeight;
   float shiftY=(2f/height)*halfY*offsetY;return new Vector4(halfX,halfY,shiftX,shiftY);
  }
 }
}
