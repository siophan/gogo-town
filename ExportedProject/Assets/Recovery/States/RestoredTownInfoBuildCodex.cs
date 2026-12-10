using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoBuildCodex {
  [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetRegistry","BuildOrRefreshWidgets")]
  public static bool Build(TownInfoWidgetRegistry self,IWidgetHolder a_item){if(self.m_activeWidgets.ContainsKey(a_item)){self.ActivateAndRefresh(a_item);return true;}a_item.Data.AddExtendedInfo(a_item,self);return self.ActivateAndAlignWidgets(a_item);}
 }
}
