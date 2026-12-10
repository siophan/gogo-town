using System.Collections.Generic;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoElementsCodex {
  const string N="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetBase`1";
  [Restores(N,".ctor")]
  public static void Ctor<T>(TownInfoWidgetBase<T> self)where T:TIWElement=>self.m_elements=new List<T>();
  [Restores(N,"BeforeRefreshInternal")]
  public static void Before<T>(TownInfoWidgetBase<T> self)where T:TIWElement=>self.m_parent.ReturnAllChildren(self.m_prefab,ref self.m_elements);
  [Restores(N,"ReturnAllElements")]
  public static void Return<T>(TownInfoWidgetBase<T> self)where T:TIWElement=>self.m_parent.ReturnAllChildren(self.m_prefab,ref self.m_elements);
  [Restores(N,"OnReturnToPoolInternal")]
  public static void PoolReturn<T>(TownInfoWidgetBase<T> self)where T:TIWElement{self.__base_OnReturnToPoolInternal();self.m_parent.ReturnAllChildren(self.m_prefab,ref self.m_elements);}
  [Restores(N,"GetElement")]
  public static T Element<T>(TownInfoWidgetBase<T> self)where T:TIWElement{var result=self.m_parent.CreatePooledChild(self.m_prefab,self.RectTransform);self.m_elements.Add(result);return result;}
  [Restores(N,"AlignElements")]
  public static void Align<T>(TownInfoWidgetBase<T> self)where T:TIWElement{self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,0f);UILayoutHelper.AlignVertically(self.RectTransform,0f,0f,false,true);UILayoutHelper.FitContents(self.RectTransform,0f,true,false);}
 }
}
