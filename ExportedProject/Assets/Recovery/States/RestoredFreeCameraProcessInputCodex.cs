using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredFreeCameraProcessInputCodex {
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","ProcessInput")]
 public static void Process(FreeCameraSolver self,float delta){
  FreeCameraSolver.__f_m_moveInput(self)=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).MoveAction.ReadValue<Vector2>();
  FreeCameraSolver.__f_m_lookInput(self)=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).LookAction.ReadValue<Vector2>();
  FreeCameraSolver.__f_m_heightInput(self)=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).HeightAction.ReadValue<float>();
  FreeCameraSolver.__f_m_fastSpeed(self)=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).FastSpeedAction.IsPressed();
 }
}}
