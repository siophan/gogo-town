using System;using UnityEngine;using Core.UI.Visuals;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUINotifyCountCodex {
 const string T="Core.UI.Visuals.UIV_NotifyCount";
 [Restores(T,"GetXY")]
 public static Vector2 XY(UIV_NotifyCount.EVertical a_vertical,UIV_NotifyCount.EHorizontal a_horizontal){
  float x,y;switch(a_horizontal){case UIV_NotifyCount.EHorizontal.Left:x=0;break;case UIV_NotifyCount.EHorizontal.Middle:x=.5f;break;case UIV_NotifyCount.EHorizontal.Right:x=1;break;default:throw new ArgumentOutOfRangeException("a_vertical",a_vertical,null);}
  switch(a_vertical){case UIV_NotifyCount.EVertical.Top:y=1;break;case UIV_NotifyCount.EVertical.Middle:y=.5f;break;case UIV_NotifyCount.EVertical.Bottom:y=0;break;default:throw new ArgumentOutOfRangeException("a_vertical",a_vertical,null);}return new Vector2(x,y);
 }
 [Restores(T,"Attach")]
 public static void AttachBool(UIV_NotifyCount self,UIV_NotifyCount.EVertical a_vertical,UIV_NotifyCount.EHorizontal a_horizontal,RectTransform a_transform,bool a_active){self.Attach(UIV_NotifyCount.GetXY(a_vertical,a_horizontal),a_transform,a_active);}
 [Restores(T,"Attach")]
 public static void AttachBool(UIV_NotifyCount self,Vector2 a_anchor,RectTransform a_transform,bool a_active){self.RectTransform.SetParent(a_transform,false);self.RectTransform.anchorMax=a_anchor;self.RectTransform.anchorMin=a_anchor;self.Set(a_active);}
 [Restores(T,"Set")]
 public static void SetBool(UIV_NotifyCount self,bool a_active){
  if(self.m_optionalSetImage){self.m_optionalSetImage.gameObject.SetActive(a_active);self.m_label.text="";}else self.m_label.text=a_active?"!":"";
  if(a_active)self.Activate(true);else self.Deactivate(true);self.HasCount=false;
 }
 [Restores(T,"Attach")]
 public static void AttachCount(UIV_NotifyCount self,UIV_NotifyCount.EVertical a_vertical,UIV_NotifyCount.EHorizontal a_horizontal,RectTransform a_transform,int a_count){var anchor=UIV_NotifyCount.GetXY(a_vertical,a_horizontal);self.RectTransform.SetParent(a_transform,false);self.RectTransform.anchorMax=anchor;self.RectTransform.anchorMin=anchor;self.Set(a_count);}
 [Restores(T,"Attach")]
 public static void AttachCount(UIV_NotifyCount self,Vector2 a_anchor,RectTransform a_transform,int a_count){self.RectTransform.SetParent(a_transform,false);self.RectTransform.anchorMax=a_anchor;self.RectTransform.anchorMin=a_anchor;self.Set(a_count);}
 [Restores(T,"Set")]
 public static void SetCount(UIV_NotifyCount self,int a_count){if(self.m_optionalSetImage)self.m_optionalSetImage.gameObject.SetActive(false);self.m_label.text=a_count.ToString();if(self.ShowIfZero||a_count>0)self.Activate(true);else self.Deactivate(true);self.HasCount=true;}
 [Restores("Core.UI.Components.UIV_SelectableItemCount","SetQuantity")]
 public static void Quantity(UIV_SelectableItemCount self,int a_quantity){self.m_quantity=a_quantity;self.m_count.Set(a_quantity);self.m_imageCanvas.alpha=self.m_quantity==0?.5f:1f;}
}}
