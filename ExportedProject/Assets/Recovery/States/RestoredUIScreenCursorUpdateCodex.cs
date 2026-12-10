using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using Core.UI.Components;using Core.Input;using Core.Managers;using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorUpdateCodex {
 [Restores("Core.UI.Components.UIV_ScreenCursor","DoUpdateInternal")]
 public static void Update(UIV_ScreenCursor self,float a_deltaTime){
  if(self.m_panContainer){self.m_panArea=self.CacheArea();self.m_panOffset=(Vector2)self.m_panContainer.localPosition-self.m_panArea.position;}
  if(!SingletonManager<InputManager>.Instance)return;
  if(SingletonManager<TimeManager>.Instance.AppTime_Paused)return;
  var old=self.m_controllerType;self.m_controllerType=self.OwnerPlayer.ActiveControllerType;
  if(self.m_controllerType==(InputManager.EControlType)2){self.PairCursor();self.UpdateVirtualCursor(a_deltaTime);return;}
  if(old!=self.m_controllerType){var position=self.m_virtualMouse.position.ReadValue();InputState.Change(SingletonManager<InputManager>.Instance.MouseModule.SystemMouse.position,position);SingletonManager<InputManager>.Instance.MouseModule.SystemMouse.WarpCursorPosition(position);}
  var mousePosition=Mouse.current.position.ReadValue();InputState.Change(self.m_virtualMouse.position,mousePosition);self.UpdateVisualPosition(mousePosition);
  if(self.m_mode==UIV_ScreenCursor.EMode.Pan)self.DoMousePan(mousePosition);
 }
}}
