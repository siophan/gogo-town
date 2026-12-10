using Core.Cameras;using Core.Cameras.Solvers;using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCinematicCameraProxyLifecycleCodex {
 [Restores("Core.Cinematics.CinematicEvent_CameraProxy", ".cctor")]
 public static void StaticInit(){CinematicEvent_CameraProxy.s_cineCameraRefString="CINE";}
 [Restores("Core.Cinematics.CinematicEvent_CameraProxy", ".ctor")]
 public static void Init(CinematicEvent_CameraProxy self){self.m_transitionIn=CameraTransition.EaseInOut_1;}
 [Restores("Core.Cinematics.CinematicEvent_CameraProxy", "Tick")]
 public static bool Tick(CinematicEvent_CameraProxy self,float delta)=>!self.m_isDelayWaiting;
 [Restores("Core.Cinematics.CinematicEvent_CameraProxy", "InternalTriggerEvent")]
 public static bool Trigger(CinematicEvent_CameraProxy self){var solver=CameraManager.Instance.PrimaryCamera.Solver;var id=CinematicEvent_CameraProxy.s_cineCameraRefString;if(solver.ActiveSolverId!=id&&PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(id,out var target))solver.PushSolver(target,self.m_transitionIn);var cine=solver.ActiveSolver as CineCameraSolver;if(cine!=null)cine.SetCameraProxy(self);else Core.Debugging.Log.Error("Error: couldn't set cine camera",null);return !self.m_waitUntilEnded&&!self.m_isDelayWaiting;}
 [Restores("Core.Cinematics.CinematicEvent_CameraProxy", "RemoveAnyCineProxyCamera")]
 public static void Remove(CameraTransition transition){var solver=CameraManager.Instance.PrimaryCamera.Solver;var id=CinematicEvent_CameraProxy.s_cineCameraRefString;if(PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(id,out var target))solver.PopSolver(target,transition);}
}}
