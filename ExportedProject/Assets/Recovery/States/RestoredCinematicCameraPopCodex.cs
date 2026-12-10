using Core.Cameras;using Core.Cameras.Solvers;using Core.Cinematics;using Core.Cinematics.Events;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCinematicCameraPopCodex {
 [Restores("Core.Cinematics.Events.CE_PopCamera",".ctor")]
 public static void Init(CE_PopCamera self){CE_PopCamera.__f_m_transition(self)=CameraTransition.Cut;}
 [Restores("Core.Cinematics.Events.CE_PopCamera",".ctor")]
 public static void Init(CE_PopCamera self,string id){CE_PopCamera.__f_m_transition(self)=CameraTransition.Cut;CE_PopCamera.__f_m_cameraType(self)=id;}
 [Restores("Core.Cinematics.Events.CE_PopCamera/Instance","TickInternal")]
 public static bool Tick(CE_PopCamera.Instance self,float delta){var follow=CameraManager.Instance.PrimaryCamera.Solver.ActiveSolver as IActorFollowCamera;return follow==null||!follow.CameraTarget.IsChangingLevel;}
 [Restores("Core.Cinematics.Events.CE_PopCamera/Instance","InternalTriggerEvent")]
 public static bool Trigger(CE_PopCamera.Instance self){var transition=CE_PopCamera.__f_m_transition(self.Source);var solver=CameraManager.Instance.PrimaryCamera.Solver;if(CE_PopCamera.__f_m_useYawThreshold(self.Source)&&solver.Stack.Count>=2&&solver.Stack[solver.Stack.Count-2] is OrbitCameraPreferences.Solver orbit&&Mathf.Abs(Mathf.DeltaAngle(Quaternion.identity.eulerAngles.y,orbit.Rotation.eulerAngles.y))>90)transition=CameraTransition.Cut;solver.TryPopSolver(CE_PopCamera.__f_m_cameraType(self.Source),transition);var follow=solver.ActiveSolver as IActorFollowCamera;if(follow!=null&&follow.CameraTarget.IsChangingLevel)return false;return !self.WaitUntilEventEnded;}
 [Restores("Core.Cinematics.CinematicEvent_PopCamera","GetEventInternal")]
 public static ICinematicEvent Get(CinematicEvent_PopCamera self,CinematicController controller)=>new CE_PopCamera(self.m_cameraType).GetEvent(controller);
}}
