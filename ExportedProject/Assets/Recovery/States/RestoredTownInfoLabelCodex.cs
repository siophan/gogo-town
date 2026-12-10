using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.Localization;
using Core.Input.Wrapper;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoLabelCodex {
  const string T="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Label";
  [Restores(T,"SetWarning")]
  public static void Warning(TIW_Label self,LocalizedString a_string){var containers=self.m_warningContainers;foreach(var item in containers)item.SetActive(true);self.m_localizedString=a_string;}
  [Restores(T,"Set")]
  public static void Set(TIW_Label self,LocalizedString a_string){var containers=self.m_warningContainers;foreach(var item in containers)item.SetActive(false);self.m_localizedString=a_string;}
  [Restores(T,"RefreshInternal")]
  public static void Refresh(TIW_Label self)=>self.m_textComponent.Set(self.m_localizedString,ELocalPlayerId.None);
 }
}
