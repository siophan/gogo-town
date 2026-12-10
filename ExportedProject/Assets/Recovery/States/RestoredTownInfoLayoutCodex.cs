using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoLayoutCodex {
  const string T="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetRegistry";
  [Restores(T,"ActivateAndRefresh")]
  public static void Refresh(TownInfoWidgetRegistry self,IWidgetHolder a_item){if(!self.m_activeWidgets.TryGetValue(a_item,out var widgets))return;for(int index=0;index<widgets.Count;index++){var widget=widgets[index];widget.Refresh();widget.Activate(true);}}
  [Restores(T,"ActivateAndAlignWidgets")]
  public static bool Align(TownInfoWidgetRegistry self,IWidgetHolder a_item){if(!self.m_activeWidgets.TryGetValue(a_item,out var widgets))return false;float y=0f,spacing=0f;for(int index=0;index<widgets.Count;index++){var widget=widgets[index];widget.Refresh();widget.Activate(true);y-=spacing;widget.RectTransform.anchoredPosition=new Vector2(0f,y);y-=widget.Height;spacing=widget.Height==0f?0f:widget.Spacing;}a_item.WidgetContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Abs(y));return true;}
 }
}
