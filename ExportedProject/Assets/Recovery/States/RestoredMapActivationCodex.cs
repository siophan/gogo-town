using Core.Actors.Modules;using Core.Managers;using Core.Map;using Core.UI;using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapActivationCodex {
  [Restores("Core.UI.Map.UIV_Map","OnActivateInternal")]
  public static void Activate(UIV_Map self,bool a_saveDesiredState){
   if(a_saveDesiredState)self.m_desiredActiveState=UIBehaviour.EState.True;
   if(self.m_filters)self.m_filters.RefreshFilters();
   var positions=PositionModule.Components;var actor=self.OwnerActorId;var position=positions.Get(actor);self.SetCurrentLevel(position.Level);
   self.m_prevRect=default;self.Reposition(0);SingletonManager<MapManager>.Instance.NotifyMapViewActive();
  }
 }
}
