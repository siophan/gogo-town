using System;using UnityEngine;using UnityEngine.UI;using Core.UI.Components;
namespace GGT.Recovery.States { public static class RestoredUIScrollGeometryCodex {
 const string T="Core.UI.Components.UIC_ScrollToSelection";
 [Restores(T,"IsFullyVisible")]
 public static bool Visible(UIC_ScrollToSelection.EDirection a_direction,GameObject a_target,ScrollRect a_scrollRect){
  var target=a_target.transform as RectTransform;
  switch(a_direction){
   case UIC_ScrollToSelection.EDirection.Vertical:{float start=Mathf.Floor(a_scrollRect.content.anchoredPosition.y);float y=a_scrollRect.content.anchoredPosition.y;float height=a_scrollRect.viewport.rect.height;float top=-target.offsetMax.y;float bottom=target.offsetMin.y;return top>=start&&Mathf.Ceil(height+y)>=Mathf.Abs(bottom);}
   case UIC_ScrollToSelection.EDirection.Horizontal:{float start=Mathf.Abs(a_scrollRect.content.anchoredPosition.x);float end=Mathf.Ceil(a_scrollRect.viewport.rect.width+start);var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(a_scrollRect.content,target);float min=bounds.center.x-bounds.extents.x,max=bounds.center.x+bounds.extents.x;return min>=start&&end>=max;}
   default:throw new ArgumentOutOfRangeException("a_direction",a_direction,null);
  }
 }
 [Restores(T,"ScrollToItem")]
 public static bool ToItem(UIC_ScrollToSelection.EDirection a_direction,GameObject a_target,ScrollRect a_scrollRect,out Vector2 a_scrollTarget){
  if(UIC_ScrollToSelection.IsFullyVisible(a_direction,a_target,a_scrollRect)){a_scrollTarget=Vector2.zero;return false;}
  var target=a_target.transform as RectTransform;
  switch(a_direction){
   case UIC_ScrollToSelection.EDirection.Vertical:{float start=Mathf.Floor(a_scrollRect.content.anchoredPosition.y);float y=a_scrollRect.content.anchoredPosition.y;float height=a_scrollRect.viewport.rect.height;float top=-target.offsetMax.y;float bottom=target.offsetMin.y;a_scrollTarget=new Vector2(a_scrollRect.content.anchoredPosition.x,0f);if(start>top)a_scrollTarget.y=top;else{float latestY=a_scrollRect.content.anchoredPosition.y;a_scrollTarget.y=(Mathf.Abs(bottom)-Mathf.Ceil(height+y))+latestY;}return true;}
   case UIC_ScrollToSelection.EDirection.Horizontal:{float start=Mathf.Floor(a_scrollRect.content.anchoredPosition.x);_=a_scrollRect.content.anchoredPosition;_=a_scrollRect.viewport.rect;var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(a_scrollRect.content,target);float min=bounds.center.x-bounds.extents.x,max=bounds.center.x+bounds.extents.x;float left=-min;a_scrollTarget=new Vector2(0f,a_scrollRect.content.anchoredPosition.y);a_scrollTarget.x=left>start?left:(-max)+a_scrollRect.viewport.rect.width;return true;}
   default:throw new ArgumentOutOfRangeException("a_direction",a_direction,null);
  }
 }
 [Restores(T,"ScrollToItemTop")]
 public static bool ToTop(UIC_ScrollToSelection.EDirection a_direction,GameObject a_target,ScrollRect a_scrollRect,out Vector2 a_scrollTarget){
  var target=a_target.transform as RectTransform;
  switch(a_direction){
   case UIC_ScrollToSelection.EDirection.Vertical:{float x=a_scrollRect.content.anchoredPosition.x;float top=-target.offsetMax.y;a_scrollTarget=new Vector2(x,top);return true;}
   case UIC_ScrollToSelection.EDirection.Horizontal:{var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(a_scrollRect.content,target);float min=bounds.center.x-bounds.extents.x;float y=a_scrollRect.content.anchoredPosition.y;a_scrollTarget=new Vector2(-min,y);return true;}
   default:throw new ArgumentOutOfRangeException("a_direction",a_direction,null);
  }
 }
}}
