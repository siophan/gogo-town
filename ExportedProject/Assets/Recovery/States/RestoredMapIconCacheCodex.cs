using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 // Native UIV_Map.RebuildIconCache 0x1807745C0; TryAddToIconCache 0x180774BD0.
 // CurrentGrid is only a gate: enumeration reads GridManager.m_indexToGrid[currentLevel].
 public static class RestoredMapIconCacheCodex {
  [Restores("Core.UI.Map.UIV_Map","RebuildIconCache")]
  public static void Rebuild(UIV_Map self){
   self.m_iconCache.Clear();
   if(self.m_currentGrid==null)return;
   var actors=ActorManager.Instance;
   foreach(var id in GridManager.Instance.m_indexToGrid[(int)self.m_currentLevel].Actors)
    if(actors.m_actors.TryGetValue(id,out var actor))AddMatched(self,id,actor);
  }
  [Restores("Core.UI.Map.UIV_Map","TryAddToIconCache")]
  public static void Add(UIV_Map self,int a_actorId){
   if(ActorManager.Instance.m_actors.TryGetValue(a_actorId,out var actor))AddMatched(self,a_actorId,actor);
  }
  static void AddMatched(UIV_Map self,int id,Actor actor){
   if(!self.IsValidActorType(actor.ActorType)||!self.TryMatchFilter(id,actor,true,out var filter))return;
   var offset=Vector2.zero;
   if(FootprintModule.Components.TryGet(id,out var footprint)&&footprint.Source!=null&&footprint.Source.GridFootprint!=null){
    var center=footprint.GetFootprintCenter();offset=new Vector2(center.x,center.z);
   }
   var cache=self.m_iconCache;
   var moveable=MoveableModule.Components.Has(id)||MoveableModule.Components.HasInParent(id);
   cache[id]=new UIV_Map.CachedActorIcon{Filter=filter,FootprintOffset=offset,IsMoveable=moveable};
  }
 }
}
