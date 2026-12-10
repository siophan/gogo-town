using UnityEngine;using UnityEngine.InputSystem;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorMouseCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,".ctor")]
 public static void Constructor(UIV_ScreenCursor self){self.m_cursorSpeed=1000f;}
 [Restores(T,"Tap")]
 public static void Tap(UIV_ScreenCursor self,bool a_down){self.transform.localScale=a_down?Vector3.one*.9f:Vector3.one;self.TapInternal(a_down);}
 [Restores(T,"DoMousePan")]
 public static void Pan(UIV_ScreenCursor self,Vector2 a_mousePosition){
  if(!self.m_mouseDown&&Mouse.current.leftButton.isPressed){self.m_startPos=self.m_panContainer.transform.localPosition;self.m_mouseMoveStart=new Vector3(a_mousePosition.x,a_mousePosition.y,0);self.m_mouseDown=true;}
  if(self.m_mouseDown&&!Mouse.current.leftButton.isPressed)self.m_mouseDown=false;
  if(self.m_mouseDown){var desired=self.m_startPos-(self.m_mouseMoveStart-new Vector3(a_mousePosition.x,a_mousePosition.y,0));var target=self.m_panContainer.transform;var clamped=self.ClampPan(desired);target.localPosition=clamped;}
 }
}}
