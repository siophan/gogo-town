using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCameraSolverBasicsCodex {
 [Restores("Core.Cameras.Solvers.FixedPositionCamera/Solver","Set")]
 public static void Set(FixedPositionCamera.Solver self,Vector3 position,Vector3 lookAt){FixedPositionCamera.Solver.__bf_CameraPosition(self)=position;FixedPositionCamera.Solver.__bf_LookAtPosition(self)=lookAt;}
 [Restores("Core.Cameras.Solvers.FixedPositionCamera/Solver","Tick")]
 public static void Tick(FixedPositionCamera.Solver self,float delta){CameraSolver.__bf_Position(self)=self.CameraPosition;CameraSolver.__bf_Rotation(self)=Quaternion.LookRotation(self.LookAtPosition-self.CameraPosition,Vector3.up);CameraSolver.__bf_FoV(self)=CameraSolver<FixedPositionCamera>.__bf_Preferences(self).FoV;FixedPositionCamera.Solver.__f_m_modifiedPosition(self)=self.Position;}
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","get_MoveSpeed")]
 public static float MoveSpeed(FreeCameraSolver self){var prefs=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self);return FreeCameraSolver.__f_m_fastSpeed(self)?prefs.SpeedMultiplier*prefs.MoveSpeed:prefs.MoveSpeed;}
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","get_LookSpeed")]
 public static float LookSpeed(FreeCameraSolver self)=>CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).LookSpeed;
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","get_HeightSpeed")]
 public static float HeightSpeed(FreeCameraSolver self){var prefs=CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self);return FreeCameraSolver.__f_m_fastSpeed(self)?prefs.SpeedMultiplier*prefs.HeightSpeed:prefs.HeightSpeed;}
}}
