using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.InputSystem.Users;using Core.UI.Components;using Core.UI;using Core.Input;using Core.Managers;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorInitCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,"OnActivateInternal")]
 public static void Activate(UIV_ScreenCursor self,bool a_saveDesiredState){if(a_saveDesiredState)self.m_desiredActiveState=UIBehaviour.EState.True;self.InitialiseCursor();}
 [Restores(T,"PairCursor")]
 public static void Pair(UIV_ScreenCursor self){if(InputUser.FindUserPairedToDevice(self.m_virtualMouse).HasValue)return;if(SingletonManager<InputManager>.Instance)InputUser.PerformPairingWithDevice(self.m_virtualMouse,self.OwnerPlayer.PlayerInput.user);}
 [Restores(T,"InitialiseCursor")]
 public static void Initialize(UIV_ScreenCursor self){
  var position=RectTransformUtility.WorldToScreenPoint(null,self.RectTransform.parent.position);Mouse.current.WarpCursorPosition(position);
  if(self.m_virtualMouse!=null){if(self.m_virtualMouse.added){if(!self.m_virtualMouse.enabled)InputSystem.EnableDevice(self.m_virtualMouse);}else InputSystem.AddDevice(self.m_virtualMouse);}else self.m_virtualMouse=InputSystem.AddDevice<Mouse>("VirtualMouse");
  InputState.Change<Vector2>(self.m_virtualMouse.position,position);self.PairCursor();self.UpdateVisualPosition(self.m_virtualMouse.position.ReadValue());self.m_controllerType=self.OwnerPlayer.ActiveControllerType;
 }
}}
