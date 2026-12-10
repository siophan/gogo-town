// Native reference covariance: exact mov pointer, ret; native field offsets and runtime identity verified.
namespace GGT.Recovery.States {
 public static class RestoredNativeReferenceCovarianceCodex {
  // mov rax,[rcx+98h]; ret; field Core.UI.Selectables.UIS_Selectable
  [Restores("Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile","get_Selectable")]
  public static global::UnityEngine.UI.Selectable Read00(global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile self)=>self.@m_tileSelectable;
  // mov rax,[rcx+50h]; ret; field Core.UI.PlayerModules.UIStackPlayerModule_Remote
  [Restores("Core.Input.Wrapper.PlayerWrapper_Remote","get_UIStack")]
  public static global::Core.UI.PlayerModules.IUIStack Read01(global::Core.Input.Wrapper.PlayerWrapper_Remote self)=>self.@m_uiStack;
  // mov rax,[rcx+30h]; ret; field System.String[]
  [Restores("Core.Localization.Libraries.DynamicStringLibrary","get_Strings")]
  public static global::System.String[] Read02(global::Core.Localization.Libraries.DynamicStringLibrary self)=>self.@m_strings;
 }
}
