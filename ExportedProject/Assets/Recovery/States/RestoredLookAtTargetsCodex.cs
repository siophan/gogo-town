using Core.Cameras;using Core.Cameras.Solvers;using Core.Actors.Modules;using Core.Input.Wrapper;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredLookAtTargetsCodex {
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IActorFollowCamera.set_CurrentTargetPosition")]
 public static void Target(LookAtCameraSolver self,Vector3 value){LookAtCameraSolver.__f_m_inputOffset(self)=Vector3.zero;LookAtCameraSolver.__f_m_worldTarget(self)=value;LookAtCameraSolver.__f_m_prevTargetPos(self)=value;}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IActorFollowCamera.get_OwnerPlayerId")]
 public static ELocalPlayerId Owner(LookAtCameraSolver self)=>PlayerWrapper_Local.__bf_LocalId(self.Source.LocalSource);
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","get_IsBlending")]
 public static bool Blending(LookAtCameraSolver self)=>LookAtCameraSolver.__bf_IsBlending(self);
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","set_IsBlending")]
 public static void Blending(LookAtCameraSolver self,bool value){LookAtCameraSolver.__bf_IsBlending(self)=value;}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.get_CustomTransition")]
 public static CameraTransition Transition(LookAtCameraSolver self)=>LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_CustomTransition(self);
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.set_CustomTransition")]
 public static void Transition(LookAtCameraSolver self,CameraTransition value){LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_CustomTransition(self)=value;}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","SetEntityTarget")]
 public static void Entity(LookAtCameraSolver self,int id,bool snap){if(snap)self.ResetInternal();LookAtCameraSolver.__f_m_mode(self)=(LookAtCameraSolver.EMode)2;self.CameraTarget.SetEntityTarget(id,snap);}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","SetWorldTarget")]
 public static void World(LookAtCameraSolver self,PositionModule.Component.LevelPosition target,bool snap){LookAtCameraSolver.__f_m_mode(self)=(LookAtCameraSolver.EMode)1;self.CameraTarget.SetWorldTarget(target,snap);}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","CopyInternal")]
 public static void Copy(LookAtCameraSolver self,CameraSolver source){if((int)LookAtCameraSolver.__f_m_mode(self)==0){LookAtCameraSolver.__f_m_inputOffset(self)=Vector3.zero;var world=self.Position+Vector3.back*CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).Distance;world+=Vector3.up*CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).Height;LookAtCameraSolver.__f_m_worldTarget(self)=world;world+=CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).Offset;LookAtCameraSolver.__f_m_worldTarget(self)=world;LookAtCameraSolver.__f_m_prevTargetPos(self)=world;LookAtCameraSolver.__f_m_smoothedTargetPos(self)=world;}if(source is LookAtCameraSolver look)LookAtCameraSolver.__f_m_prevTargetPos(self)=LookAtCameraSolver.__f_m_prevTargetPos(look);else if(source is LookAtGroupSolverPreferences.Solver group)LookAtCameraSolver.__f_m_prevTargetPos(self)=LookAtGroupSolverPreferences.Solver.__f_m_prevTargetPos(group);else if(source is OrbitCameraPreferences.Solver orbit)LookAtCameraSolver.__f_m_prevTargetPos(self)=OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(orbit);if(source is IActorFollowCamera follow){var target=self.CameraTarget;var other=follow.CameraTarget;CameraTargetHolder.__f_m_mode(target)=CameraTargetHolder.__f_m_mode(other);CameraTargetHolder.__f_m_actorTarget(target)=CameraTargetHolder.__f_m_actorTarget(other);CameraTargetHolder.__f_m_worldTarget(target)=CameraTargetHolder.__f_m_worldTarget(other);}}
}}
