using Core.Cameras.Solvers;using UnityEngine;using Target=Core.Cameras.Solvers.SmoothedLookAtCameraPreferences.Solver.Target;
namespace GGT.Recovery.States {public static class RestoredSmoothedCameraTargetsCodex {
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver/Target",".ctor")]
 public static void WorldCtor(ref Target self,Vector3 world){self=default;self.WorldTarget=world;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver/Target",".ctor")]
 public static void ActorCtor(ref Target self,int id,bool centre){self=default;self.ActorTarget=id;self.UseCentreBounds=centre;Target.__f_m_mode(ref self)=(Target.EMode)1;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","SetWorldTarget")]
 public static void World(SmoothedLookAtCameraPreferences.Solver self,Vector3 world,bool snap){SmoothedLookAtCameraPreferences.Solver.__f_m_previousPosition(self)=self.Position;SmoothedLookAtCameraPreferences.Solver.__f_m_previousRotation(self)=self.Rotation;SmoothedLookAtCameraPreferences.Solver.__f_m_currentTarget(self)=new Target(world);SmoothedLookAtCameraPreferences.Solver.__f_m_blendTime(self)=0;SmoothedLookAtCameraPreferences.Solver.__f_m_isBlending(self)=!snap;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","SetEntityTarget")]
 public static void Actor(SmoothedLookAtCameraPreferences.Solver self,int id,bool centre,bool snap){SmoothedLookAtCameraPreferences.Solver.__f_m_previousPosition(self)=self.Position;SmoothedLookAtCameraPreferences.Solver.__f_m_previousRotation(self)=self.Rotation;SmoothedLookAtCameraPreferences.Solver.__f_m_currentTarget(self)=new Target(id,centre);SmoothedLookAtCameraPreferences.Solver.__f_m_blendTime(self)=0;SmoothedLookAtCameraPreferences.Solver.__f_m_isBlending(self)=!snap;}
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","GetCameraClearColor")]
 public static Color Clear(SmoothedLookAtCameraPreferences.Solver self)=>CameraSolver<SmoothedLookAtCameraPreferences>.__bf_Preferences(self).cameraClearColor;
 [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences/Solver","GetCameraInfo")]
 public static void Info(SmoothedLookAtCameraPreferences.Solver self,Vector3 target,out Vector3 position,out Quaternion rotation){var direction=Quaternion.Euler(0,SmoothedLookAtCameraPreferences.Solver.__f_m_orbit(self),0)*Vector3.back;var pos=target-direction*CameraSolver<SmoothedLookAtCameraPreferences>.__bf_Preferences(self).Distance;pos-=Vector3.up*CameraSolver<SmoothedLookAtCameraPreferences>.__bf_Preferences(self).Height;position=pos;rotation=Quaternion.LookRotation(target-position,Vector3.up);position+=CameraSolver<SmoothedLookAtCameraPreferences>.__bf_Preferences(self).Offset;}
}}
