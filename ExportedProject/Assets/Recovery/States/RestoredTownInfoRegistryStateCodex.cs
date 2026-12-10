using System.Collections.Generic;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoRegistryStateCodex {
  const string T="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetRegistry";
  [Restores(T,".ctor")]
  public static void Ctor(TownInfoWidgetRegistry self)=>self.m_activeWidgets=new Dictionary<IWidgetHolder,List<TownInfoWidgetBase>>();
  [Restores(T,"AddWidget")]
  public static TWidget Add<TWidget>(TownInfoWidgetRegistry self,IWidgetHolder a_holder)where TWidget:TownInfoWidgetBase {var result=self.CreateWidget<TWidget>(a_holder);self.m_activeWidgets.TryAdd(a_holder,new List<TownInfoWidgetBase>());self.m_activeWidgets[a_holder].Add(result);return result;}
  [Restores(T,"DeactivateWidgets")]
  public static void Deactivate(TownInfoWidgetRegistry self,IWidgetHolder a_item){if(self.m_activeWidgets.TryGetValue(a_item,out var widgets))foreach(var widget in widgets)widget.Deactivate(true);}
  [Restores(T,"ClearWidgets")]
  public static void Clear(TownInfoWidgetRegistry self,IWidgetHolder a_item){if(self.m_activeWidgets.TryGetValue(a_item,out var widgets))foreach(var widget in widgets)self.ReturnWidget(widget);self.m_activeWidgets.Remove(a_item);}
 }
}
