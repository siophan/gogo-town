using Core.UI;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredUILayoutGeometryCodex {
  const string T="Core.UI.UILayoutHelper";
  [Restores(T,"AlignBelow")]
  public static void Below(RectTransform a_align,RectTransform a_target,float a_padding){var current=a_align.anchoredPosition;var target=a_target.anchoredPosition;float height=a_target.rect.height;a_align.anchoredPosition=new Vector2(current.x,target.y-height-a_padding);}
  [Restores(T,"MatchSize")]
  public static void Match(RectTransform a_rectTransform,RectTransform a_tabContainer){float width=a_tabContainer.rect.width;a_rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);float height=a_tabContainer.rect.height;a_rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);}
  [Restores(T,"FitContents")]
  public static void Fit(RectTransform a_transform,float a_padding,bool a_vertical,bool a_horizontal){float width=0f,height=0f;int count=a_transform.childCount;for(int index=0;index<count;index++){var child=a_transform.GetChild(index);if(!child.gameObject.activeSelf)continue;var rect=child as RectTransform;if(!rect)continue;float right=rect.anchoredPosition.x+rect.rect.width;float bottom=Mathf.Abs(rect.anchoredPosition.y)+rect.rect.height;width=Mathf.Max(width,right);height=Mathf.Max(height,bottom);}width=(a_padding+a_padding)+width;height=(a_padding+a_padding)+height;if(a_vertical)a_transform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);if(a_horizontal)a_transform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);}
 }
}
