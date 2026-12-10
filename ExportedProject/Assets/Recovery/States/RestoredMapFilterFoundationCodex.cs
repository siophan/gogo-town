using System.Collections.Generic;using Core.UI.Map;using Core.UI.Visuals.Buttons;using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredMapFilterFoundationCodex {
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton",".ctor")]
  public static void ToggleCtor(UIV_ToggleButton self)=>self.OnToggleChanged=new Callback<UIV_ToggleButton>();
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","OnReturnToPoolInternal")]
  public static void Return(UIV_ToggleButton self){self.__base_OnReturnToPoolInternal();self.OnToggleChanged.Clear();}
  [Restores("Core.UI.Map.UIV_MapFilters",".ctor")]
  public static void FiltersCtor(UIV_MapFilters self){self.m_toggleList=new List<UIV_ToggleButton>();self.m_filterList=new List<MapFiltersSO.Filter>();}
 }
}
