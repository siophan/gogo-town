using Core.Cameras.Solvers;
namespace GGT.Recovery.States {public static class RestoredFreeCameraCopyCodex {
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","CopyInternal")]
 public static void Copy(FreeCameraSolver self,CameraSolver source){
  FreeCameraSolver.__f_rotationX(self)=source.Rotation.eulerAngles.y;
  FreeCameraSolver.__f_rotationY(self)=-source.Rotation.eulerAngles.x;
  FreeCameraSolver.__f_rotationR(self)=source.Rotation.eulerAngles.z;
  float y=FreeCameraSolver.__f_rotationY(self);if(y< -90f)y+=360f;else if(y>90f)y=360f-y;FreeCameraSolver.__f_rotationY(self)=y;
  float r=FreeCameraSolver.__f_rotationR(self);if(r< -360f)r+=360f;else if(r>360f)r=360f-r;FreeCameraSolver.__f_rotationR(self)=r;
 }
}}
