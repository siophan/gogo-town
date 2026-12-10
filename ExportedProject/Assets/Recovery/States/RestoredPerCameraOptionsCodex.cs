using Core.Cameras;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredPerCameraOptionsCodex {
  [Restores("PerCameraDrawingOptions","OnPerCameraBegin")]
  public static void Begin(PerCameraDrawingOptions self,PlayerCamera camera){
   bool bound=false;
   if(!self.m_ignoreBoundState){
    bound=self.m_playerCameraBinds.ContainsKey(camera.Source.ActorId);
    if(bound){var validate=self.m_playerCameraBinds[camera.Source.ActorId];if(validate!=null)bound=validate(camera);}
   }
   self.UpdateCameraState(camera,bound);
  }
  [Restores("PerCameraDrawingOptions","UpdateCameraState")]
  public static void State(PerCameraDrawingOptions self,PlayerCamera camera,bool bound){
   foreach(var renderer in self.m_hideShowRenderers)renderer.forceRenderingOff=!bound;
   if(!bound&&!self.m_ignoreBoundState)return;
   switch(self.m_attachToCameraMode){
    case PerCameraDrawingOptions.PosAttachToCameraType.XYZ_ViewingCameraPosition:
     self.transform.position=camera.Solver.Position+Vector3.Scale(camera.ViewingCameraForward,self.m_directionalWSPush);break;
    case PerCameraDrawingOptions.PosAttachToCameraType.XZ_ViewingCameraPosition:
     var position=camera.Solver.Position;position.y=0f;
     self.transform.position=position+Vector3.Scale(camera.ViewingCameraForward,self.m_directionalWSPush);break;
    case PerCameraDrawingOptions.PosAttachToCameraType.ViewingCameraTarget:
     self.transform.position=camera.ViewingCameraTargetPosition+Vector3.Scale(camera.ViewingCameraForward,self.m_directionalWSPush);break;
   }
   if(self.m_lookAtCamera)self.transform.rotation=Quaternion.LookRotation(camera.Camera.transform.forward,Vector3.up)*Quaternion.Euler(self.m_lookAtCameraPostRotationOffset);
  }
 }
}
