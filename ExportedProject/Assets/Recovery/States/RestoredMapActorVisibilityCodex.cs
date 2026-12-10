using Core.Actors;using Core.Actors.Components;using Core.GameData.Data;using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapActorVisibilityCodex {
  [Restores("Core.Actors.DisabledActors","IsActorComponentActive")]
  public static bool ActorActive(int a_actorId)=>ActorComponent.Components.TryGet(a_actorId,out var component)&&component.IsActive;
  [Restores("Core.Actors.DisabledActors","CanShowVisual")]
  public static bool CanShowVisual(int a_actorId)=>DisabledActors.IsActorComponentActive(a_actorId)&&DisabledActors.IsVisualModuleActive(a_actorId);
  [Restores("Core.UI.Map.UIV_Map","TryMatchFilter")]
  public static bool Match(UIV_Map self,int a_actorId,Actor a_actor,bool a_isInRect,out MapFiltersSO.Filter a_matchedFilter){
   a_matchedFilter=null;
   if(a_actorId>=1&&a_actorId<=4){a_matchedFilter=GameData_MapFilters.Filters.PlayerFilter;return true;}
   if(!DisabledActors.CanShowVisual(a_actorId))return false;
   foreach(var filter in GameData_MapFilters.Filters.m_filters){
    if(!GameData_MapFilters.IsActive(self.OwnerActorId,filter)||!filter.ShowIcon||(!filter.ShowIconOffscreen&&!a_isInRect)||!filter.Matches(a_isInRect,a_actor))continue;
    if(self.m_fixedScale&&(int)filter.DistanceAbstraction==2&&(self.m_scale-10f)/90f<=.2f)continue;
    a_matchedFilter=filter;return true;
   }
   return false;
  }
 }
}
