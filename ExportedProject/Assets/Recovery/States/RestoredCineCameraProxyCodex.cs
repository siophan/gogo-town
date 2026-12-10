using Core.Cameras;using Core.Cameras.Solvers;using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCineCameraProxyCodex {
 [Restores("Core.Cameras.Solvers.CineCameraSolver","SetCameraProxy")]
 public static void Set(CineCameraSolver self,CinematicEvent_CameraProxy proxy){CineCameraSolver.__f_m_activeProxy(self)=proxy;self.UpdateFromProxy();}
 [Restores("Core.Cameras.Solvers.CineCameraSolver","Tick")]
 public static void Tick(CineCameraSolver self,float delta){self.UpdateFromProxy();}
 [Restores("Core.Cameras.Solvers.CineCameraSolver","UpdateFromProxy")]
 public static void Update(CineCameraSolver self){
  if(!CineCameraSolver.__f_m_activeProxy(self))return;
  CameraSolver.__bf_Position(self)=CineCameraSolver.__f_m_activeProxy(self).m_cameraRef.transform.position;
  CameraSolver.__bf_Rotation(self)=CineCameraSolver.__f_m_activeProxy(self).m_cameraRef.transform.rotation;
  CameraSolver.__bf_FoV(self)=CineCameraSolver.__f_m_activeProxy(self).m_cameraRef.fieldOfView;
 }
 [Restores("Core.Cameras.Solvers.CineCameraSolver","GetActiveListenerType")]
 public static CameraPreferences.AudioListenerType Listener(CineCameraSolver self)=>CameraSolver<CineCameraPreferences>.__bf_Preferences(self).audioListenerType;
}}
