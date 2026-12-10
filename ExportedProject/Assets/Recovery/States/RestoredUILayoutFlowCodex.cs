using Core.UI;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredUILayoutFlowCodex {
  const string T="Core.UI.UILayoutHelper";
  [Restores(T,"AlignVertically")]
  public static Vector2 Vertical(RectTransform a_container,float a_itemSpacing,float a_padding,bool a_setHorizontalSize,bool a_setVerticalSize){var size=Vector2.zero;var position=new Vector2(0f+a_padding,0f-a_padding);int count=a_container.childCount;for(int index=0;index<count;index++){var child=a_container.GetChild(index);if(!child.gameObject.activeSelf)continue;var rect=child as RectTransform;if(!rect)continue;rect.anchoredPosition=position;var bounds=rect.rect;position.y-=bounds.height+a_itemSpacing;size.x=Mathf.Max(size.x,(a_padding+a_padding)+bounds.width);size.y=Mathf.Abs(position.y);}size.y=(size.y-a_itemSpacing)+a_padding;if(position.y==0f)size=Vector2.zero;if(a_setVerticalSize)a_container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);if(a_setHorizontalSize)a_container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);return size;}
  [Restores(T,"AlignHorizontally")]
  public static Vector2 Horizontal(RectTransform a_container,float a_itemSpacing,float a_padding,bool a_setHorizontalSize,bool a_setVerticalSize){var size=Vector2.zero;var position=new Vector2(0f+a_padding,0f-a_padding);int count=a_container.childCount;for(int index=0;index<count;index++){var child=a_container.GetChild(index);if(!child.gameObject.activeSelf)continue;var rect=child as RectTransform;if(!rect)continue;rect.anchoredPosition=position;var bounds=rect.rect;position.x+=bounds.width+a_itemSpacing;size.y=Mathf.Max(size.y,(a_padding+a_padding)+bounds.height);size.x=Mathf.Abs(position.x);}size.x=(size.x-a_itemSpacing)+a_padding;if(position.x==0f)size=Vector2.zero;if(a_setVerticalSize)a_container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);if(a_setHorizontalSize)a_container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);return size;}
  [Restores(T,"FitContents")]
  public static void Orders(UILayoutHelper.SizeParams[] a_sizeOrders){if(a_sizeOrders==null)return;foreach(var order in a_sizeOrders){if(order.AlignContentsVertically)UILayoutHelper.AlignVertically(order.Target,order.AlignmentSpacing,order.AlignmentPadding,false,true);if(order.AlignContentsHorizontally)UILayoutHelper.AlignHorizontally(order.Target,order.AlignmentSpacing,order.AlignmentPadding,true,false);if(order.FitHorizontal||order.FitVertical)UILayoutHelper.FitContents(order.Target,order.FitPadding,order.FitVertical,order.FitHorizontal);}}
 }
}
