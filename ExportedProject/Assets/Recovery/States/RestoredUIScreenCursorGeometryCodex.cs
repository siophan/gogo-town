using UnityEngine;using Core.UI.Components;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorGeometryCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,"SetClampMode")]
 public static void ClampMode(UIV_ScreenCursor self){self.m_mode=UIV_ScreenCursor.EMode.Clamp;}
 [Restores(T,"SetPanMode")]
 public static void PanMode(UIV_ScreenCursor self,Rect a_totalArea,RectTransform a_panContainer,RectTransform a_panScreenSize,RectTransform a_defaultTarget){
  self.m_mode=UIV_ScreenCursor.EMode.Pan;self.m_panContainer=a_panContainer;self.m_panArea=a_totalArea;
  self.m_panScreenSize=a_panScreenSize.rect;
  var position=self.m_panContainer.localPosition;self.m_panOffset=new Vector2(position.x-self.m_panArea.x,position.y-self.m_panArea.y);
  if(a_defaultTarget)self.JumpViewTo(a_defaultTarget);
 }
 [Restores(T,"ClampPan")]
 public static Vector3 Clamp(UIV_ScreenCursor self,Vector3 a_position){
  var bounds=UIHelper.GetWorldRect(self.m_bounds);var area=self.m_panArea;
  float x=area.x-(self.m_panOffset.x-(a_position.x-area.x));
  float y=area.y-(self.m_panOffset.y-(a_position.y-area.y));
  var delta=Vector3.zero;
  if(x>bounds.xMin)delta.x=bounds.xMin-x;else if(bounds.xMax>x+area.width)delta.x=bounds.xMax-(x+area.width);
  if(y>bounds.yMin)delta.y=bounds.yMin-y;else if(bounds.yMax>y+area.height)delta.y=bounds.yMax-(y+area.height);
  return a_position+delta;
 }
 [Restores(T,"SetPanPosition")]
 public static void Position(UIV_ScreenCursor self,Vector3 a_position){var target=self.m_panContainer.transform;var clamped=self.ClampPan(a_position);target.localPosition=clamped;}
 [Restores(T,"JumpViewTo")]
 public static void Jump(UIV_ScreenCursor self,RectTransform a_transform){
  var position=Vector3.zero-a_transform.localPosition;position+=new Vector3(self.m_panScreenSize.width*.5f,self.m_panScreenSize.height*.5f,0);
  var target=self.m_panContainer.transform;var clamped=self.ClampPan(position);target.localPosition=clamped;
 }
 [Restores(T,"UpdateVisualPosition")]
 public static void Visual(UIV_ScreenCursor self,Vector2 a_mousePosition){Vector3 world=Vector3.zero;RectTransformUtility.ScreenPointToWorldPointInRectangle(self.transform.parent as RectTransform,a_mousePosition,null,out world);self.transform.position=new Vector3(world.x,world.y,0);}
}}
