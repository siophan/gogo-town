using System;
using System.Collections.Generic;
using Core.UI;
using Core.UI.Components;
using Core.UISelection;
using UnityEngine;
using UnityEngine.UI;
namespace GGT.Recovery.States {
 public static class RestoredUINavigationCodex {
  const string N="Core.UI.UINavigationHelper";const string A="Core.UI.Components.UIC_AutoSelectionBuilder";
  [Restores(A,".ctor")]
  public static void Construct(UIC_AutoSelectionBuilder self)=>self.m_selectableCache=new List<Selectable>();
  [Restores(A,"Build")]
  public static void AutoBuild(UIC_AutoSelectionBuilder self){if(self.m_allChildren){self.m_selectableCache.Clear();self.GetComponentsInChildren<Selectable>(false,self.m_selectableCache);UINavigationHelper.BuildInternal(self.m_ignoreVisibility,self.m_selectableCache);}else UINavigationHelper.BuildInternal(self.m_ignoreVisibility,self.m_selectables);}
  [Restores(N,"Build")]
  public static void BuildArray(bool a_ignoreVisibility,Selectable[] a_selectables)=>UINavigationHelper.BuildInternal(a_ignoreVisibility,a_selectables);
  [Restores(N,"Build")]
  public static void BuildList(bool a_ignoreVisibility,List<Selectable> a_selectables)=>UINavigationHelper.BuildInternal(a_ignoreVisibility,a_selectables);
  [Restores(N,"BuildInternal")]
  public static void Build(bool a_ignoreVisibility,IList<Selectable> a_selectables){for(int i=0;i<a_selectables.Count;i++)a_selectables[i].navigation=new Navigation{mode=Navigation.Mode.Explicit};for(int i=0;i<a_selectables.Count;i++){var navigation=a_selectables[i].navigation;if(a_selectables[i].isActiveAndEnabled|a_ignoreVisibility){navigation.selectOnUp=SelectableExtensions.FindSelectable(a_selectables[i],Vector3.up,a_selectables);navigation.selectOnDown=SelectableExtensions.FindSelectable(a_selectables[i],Vector3.down,a_selectables);navigation.selectOnLeft=SelectableExtensions.FindSelectable(a_selectables[i],Vector3.left,a_selectables);navigation.selectOnRight=SelectableExtensions.FindSelectable(a_selectables[i],Vector3.right,a_selectables);}a_selectables[i].navigation=navigation;}}
  [Restores(N,"HasDirection")]
  public static bool HasDirection(Selectable a_selectable,UINavigationHelper.EDirection a_direction,bool a_invertDirection){if(a_invertDirection)a_direction=UINavigationHelper.FlipDirection(a_direction);switch(a_direction){case UINavigationHelper.EDirection.Left:return a_selectable.navigation.selectOnLeft;case UINavigationHelper.EDirection.Right:return a_selectable.navigation.selectOnRight;case UINavigationHelper.EDirection.Up:return a_selectable.navigation.selectOnUp;case UINavigationHelper.EDirection.Down:return a_selectable.navigation.selectOnDown;default:throw new ArgumentOutOfRangeException("a_direction",a_direction,null);}}
  [Restores(N,"GetPointOnRectEdge")]
  public static Vector3 Edge(RectTransform rect,Vector2 dir){if(!rect)return Vector3.zero;if(dir!=Vector2.zero){float x=Mathf.Abs(dir.x),y=Mathf.Abs(dir.y);float largest=x>=y?x:y;dir.x/=largest;dir.y/=largest;}var center=rect.rect.center;var size=rect.rect.size;return new Vector3((dir.x*.5f)*size.x+center.x,(dir.y*.5f)*size.y+center.y,0f);}
  [Restores(N,"GetInDirection")]
  public static Selectable InDirection(int a_index,UINavigationHelper.EDirection a_direction,IList<Selectable> a_selectables){var origin=a_selectables[a_index];Vector3 direction;switch(a_direction){case UINavigationHelper.EDirection.Left:direction=Vector3.left;break;case UINavigationHelper.EDirection.Right:direction=Vector3.right;break;case UINavigationHelper.EDirection.Up:direction=Vector3.up;break;case UINavigationHelper.EDirection.Down:direction=Vector3.down;break;default:throw new ArgumentOutOfRangeException("a_direction",a_direction,null);}return SelectableExtensions.FindSelectable(origin,direction,a_selectables);}
 }
}
