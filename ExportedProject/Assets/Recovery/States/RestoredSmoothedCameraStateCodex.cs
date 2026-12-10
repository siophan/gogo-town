using Core.Cameras.Solvers;using Core.Level;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredSmoothedCameraStateCodex {
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","SetOrbit")]
 public static float Orbit(SmoothedLookAtCameraPreferences.Solver self,float value){SmoothedLookAtCameraPreferences.Solver.__f_m_orbit(self)=value;return value;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","CopyInternal")]
 public static void Copy(SmoothedLookAtCameraPreferences.Solver self,CameraSolver source){SmoothedLookAtCameraPreferences.Solver.__f_m_previousPosition(self)=source.Position;SmoothedLookAtCameraPreferences.Solver.__f_m_previousRotation(self)=source.Rotation;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","ResetInternal")]
 public static void Reset(SmoothedLookAtCameraPreferences.Solver self){SmoothedLookAtCameraPreferences.Solver.__f_m_currentTarget(self)=default;SmoothedLookAtCameraPreferences.Solver.__f_m_isBlending(self)=false;SmoothedLookAtCameraPreferences.Solver.__f_m_blendTime(self)=0;SmoothedLookAtCameraPreferences.Solver.__f_m_previousPosition(self)=Vector3.zero;SmoothedLookAtCameraPreferences.Solver.__f_m_previousRotation(self)=Quaternion.identity;SmoothedLookAtCameraPreferences.Solver.__f_m_orbit(self)=CameraSolver<SmoothedLookAtCameraPreferences>.__bf_Preferences(self).Orbit;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","OnLevelChanged")]
 public static void Level(SmoothedLookAtCameraPreferences.Solver self,LevelData.Level level){self.Reset();}
}}
