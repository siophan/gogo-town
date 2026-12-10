using System;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoRegistryCodex {
  const string T="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetRegistry";
  [Restores(T,"GetPrefabForType")]
  public static TWidget Prefab<TWidget>(TownInfoWidgetRegistry self)where TWidget:TownInfoWidgetBase {var prefabs=self.m_widgets;foreach(var prefab in prefabs){if(prefab is TWidget typed)return typed;}throw new Exception(string.Format("No registered prefab for type {0}",typeof(TWidget)));}
  [Restores(T,"CreateWidget")]
  public static TWidget Create<TWidget>(TownInfoWidgetRegistry self,IWidgetHolder a_widgetHolder)where TWidget:TownInfoWidgetBase {var prefab=self.GetPrefabForType<TWidget>();var parent=self.m_parent;var container=a_widgetHolder.WidgetContainer;return parent.CreatePooledChild(prefab,container);}
  [Restores(T,"ReturnWidget")]
  public static void Return(TownInfoWidgetRegistry self,TownInfoWidgetBase a_widget)=>self.m_parent.ReturnPooledChild(a_widget);
 }
}
