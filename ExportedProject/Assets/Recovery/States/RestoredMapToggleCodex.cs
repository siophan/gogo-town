using Core.GameData.Data;using Core.UI.Map;using Core.UI.Visuals.Buttons;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapToggleCodex {
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","SetToggle")]
  public static void Toggle(UIV_ToggleButton self,bool a_isOn,bool a_triggerEvent){self.m_isOn=a_isOn;if(self.m_offContainer)self.m_offContainer.SetActive(!self.m_isOn);if(self.m_onContainer)self.m_onContainer.SetActive(self.m_isOn);if(a_triggerEvent)self.OnToggleChanged?.Invoke(self);}
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","INPUT_OnSubmitInternal")]
  public static void Submit(UIV_ToggleButton self)=>self.SetToggle(!self.m_isOn,true);
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","SetColour")]
  public static void Colour(UIV_ToggleButton self,Color a_filterMapColour){var images=self.m_tintImages;foreach(var image in images)image.color=a_filterMapColour;}
  [Restores("Core.UI.Map.UIV_MapFilters","RefreshFilters")]
  public static void Refresh(UIV_MapFilters self){var active=GameData_MapFilters.ActiveFilters;for(int i=0;i<self.m_filterList.Count;i++){var toggle=self.m_toggleList[i];var filter=self.m_filterList[i];var actor=self.OwnerActorId;var state=active.GetFilterState(actor,filter);toggle.SetToggle(state,true);}}
 }
}
