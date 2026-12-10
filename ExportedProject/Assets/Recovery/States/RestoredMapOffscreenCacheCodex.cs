using System.Collections.Generic;
using Core.GameData.Data;
using Core.Player;
using Core.UI.Map;
namespace GGT.Recovery.States {
 // UIV_Map.get_MapFilters 0x180770D20; RebuildOffscreenActorSet 0x180777E80.
 // Native candidate pool contains eligible PlayerManager.ActiveActorIds; filters may query more actors.
 public static class RestoredMapOffscreenCacheCodex {
  [Restores("Core.UI.Map.UIV_Map","get_MapFilters")]
  public static MapFiltersSO Filters(UIV_Map self)=>GameData_MapFilters.Filters;
  [Restores("Core.UI.Map.UIV_Map","RebuildOffscreenActorSet")]
  public static void Rebuild(UIV_Map self){
   self.m_offscreenActors.Clear();
   if(self.m_currentGrid==null)return;
   using(ThreadSafeListPool<int>.Get(out List<int> candidates)){
    foreach(var id in PlayerManager.Instance.ActiveActorIds)if(self.IsValidActorType(id))candidates.Add(id);
    if(GameData_MapFilters.Filters.PlayerFilter.ShowIconOffscreen)
     foreach(var id in candidates)if(id>=1&&id<=4)self.m_offscreenActors[id]=self.MapFilters.PlayerFilter;
    foreach(var filter in GameData_MapFilters.Filters.m_filters){
     if(!GameData_MapFilters.IsActive(self.OwnerActorId,filter)||!filter.ShowIconOffscreen)continue;
     using(ThreadSafeHashSetPool<int>.Get(out HashSet<int> matches)){
      filter.FindActors(ref candidates,ref matches);
      foreach(var id in matches)self.m_offscreenActors.TryAdd(id,filter);
     }
    }
   }
  }
 }
}
