using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using Core.UI.Components;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorMoveCodex {
 [Restores("Core.UI.Components.UIV_ScreenCursor","UpdateVirtualCursor")]
 public static void Update(UIV_ScreenCursor self,float a_deltaTime){
  var value=self.OwnerPlayer.GetAction(self.m_moveAxisReference).ReadValue<Vector2>();if(Mathf.Approximately(0,value.x)&&Mathf.Approximately(0,value.y))return;
  float scale=(self.m_cursorSpeed/1050f)*Screen.height;var delta=(value*scale)*a_deltaTime;var old=self.m_virtualMouse.position.ReadValue();var position=old+delta;
  if(self.m_bounds){var bounds=UIHelper.GetWorldRect(self.m_bounds);position.x=Mathf.Clamp(position.x,bounds.xMin,bounds.xMax);position.y=Mathf.Clamp(position.y,bounds.yMin,bounds.yMax);}
  if(self.m_mode==UIV_ScreenCursor.EMode.Pan){var bounds=UIHelper.GetWorldRect(self.m_panBounds);if(!bounds.Contains(position)){position=old;var local=self.m_panContainer.transform.localPosition;var target=self.m_panContainer.transform;var clamped=self.ClampPan(local-new Vector3(delta.x,delta.y,0));target.localPosition=clamped;delta=Vector2.zero;}}
  InputState.Change(self.m_virtualMouse.position,position);InputState.Change(self.m_virtualMouse.delta,delta);self.UpdateVisualPosition(position);
 }
}}
