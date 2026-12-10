using Core.Cameras;using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredLookAtBasicsCodex {
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","SetOrbit")]
 public static float Orbit(LookAtCameraSolver self,float value){LookAtCameraSolver.__f_m_orbit(self)=value;return value;}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","GetActiveListenerType")]
 public static CameraPreferences.AudioListenerType Listener(LookAtCameraSolver self)=>CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).audioListenerType;
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","GetCameraClearColor")]
 public static Color Clear(LookAtCameraSolver self)=>CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).cameraClearColor;
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","OnActivateInternal")]
 public static void Activate(LookAtCameraSolver self){if(!CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).AllowInput)return;CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).MoveAction.Enable();CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).ZoomAction.Enable();}
 [Restores("Core.Cameras.Solvers.LookAtCameraSolver","OnDeactivateInternal")]
 public static void Deactivate(LookAtCameraSolver self){if(!CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).AllowInput)return;CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).MoveAction.Disable();CameraSolver<LookAtCameraPreferences>.__bf_Preferences(self).ZoomAction.Disable();}
}}
