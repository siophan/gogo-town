using Core.UI;using Core.UI.Map;using Core.UI.Visuals.Buttons;using Core.UISelection;
namespace GGT.Recovery.States {
 public static class RestoredMapFilterSelectionCodex {
  [Restores("Core.UI.Map.UIV_MapFilters","CreateInternal")]
  public static void Create(UIV_MapFilters self){self.__base_CreateInternal();if(self.m_selectionGroup==null){var id=self.OwnerPlayerId;var container=self.m_toggleContainer;self.m_selectionGroup=new UISelectionGroup<UIV_ToggleButton>(id,container,false,null);}}
  [Restores("Core.UI.Map.UIV_MapFilters","RegisterEventsInternal")]
  public static void Register(UIV_MapFilters self)=>self.m_selectionGroup.RegisterEvents(true);
  [Restores("Core.UI.Map.UIV_MapFilters","DeregisterEventsInternal")]
  public static void Deregister(UIV_MapFilters self)=>self.m_selectionGroup.DeregisterEvents();
  [Restores("Core.UI.Map.UIV_MapFilters","OnActivateInternal")]
  public static void Activate(UIV_MapFilters self,bool a_saveDesiredState){if(a_saveDesiredState)self.m_desiredActiveState=UIBehaviour.EState.True;self.m_selectionGroup.ResumeSelection();}
 }
}
