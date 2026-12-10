using Core.Actors.Modules.PlayerModules;using Core.UI.Map;using Core.UI.Visuals.Buttons;
namespace GGT.Recovery.States {
 public static class RestoredMapFilterSubmitCodex {
  [Restores("Core.UI.Map.UIV_MapFilters","EVENT_OnSubmitted")]
  public static void Submitted(UIV_MapFilters self,UIV_ButtonWrapper a_obj){var toggle=a_obj as UIV_ToggleButton;if(!toggle)return;int index=self.m_toggleList.IndexOf(toggle);if(index<0)return;var filter=self.m_filterList[index];MapFilterDataModule.Component.ToggleFilterState(self.OwnerActorId,filter);self.m_filtersChanged=true;}
 }
}
