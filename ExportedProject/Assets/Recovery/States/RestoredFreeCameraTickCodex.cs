using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredFreeCameraTickCodex {
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","Tick")]
 public static void Tick(FreeCameraSolver self,float delta){
  self.ProcessInput(delta);
  float movement=self.MoveSpeed*delta,look=delta*self.LookSpeed,height=self.HeightSpeed*delta;
  FreeCameraSolver.__f_rotationX(self)=FreeCameraSolver.__f_rotationX(self)+look*FreeCameraSolver.__f_m_lookInput(self).x;
  float pitch=FreeCameraSolver.__f_rotationY(self)+look*FreeCameraSolver.__f_m_lookInput(self).y;
  if(pitch< -90f)pitch=-90f;else if(pitch>90f)pitch=90f;
  FreeCameraSolver.__f_rotationY(self)=pitch;
  CameraSolver.__bf_Rotation(self)=Quaternion.AngleAxis(FreeCameraSolver.__f_rotationX(self),Vector3.up)*Quaternion.AngleAxis(pitch,Vector3.left);
  var transform=self.Source.Camera.transform;
  var position=self.Position;var forward=transform.forward;var right=transform.right;
  CameraSolver.__bf_Position(self)=position+forward*FreeCameraSolver.__f_m_moveInput(self).y*movement+right*FreeCameraSolver.__f_m_moveInput(self).x*movement+Vector3.up*FreeCameraSolver.__f_m_heightInput(self)*height;
  CameraSolver.__bf_FoV(self)=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).FOV;
 }
}}
