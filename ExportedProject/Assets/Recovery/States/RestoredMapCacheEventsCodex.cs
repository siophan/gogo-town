using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.UI.Map;
namespace GGT.Recovery.States {
 // Native map cache events only; no actor creation/destruction or gameplay actions are executed.
 public static class RestoredMapCacheEventsCodex {
  [Restores("Core.UI.Map.UIV_Map","EVENT_OnActorCreated")]
  public static void Created(UIV_Map self,Actor a_actor){
   if(!self.m_hasSignal||!self.IsValidActorType(a_actor.ActorType))return;
   if(!PositionModule.Components.TryGet(a_actor.Id,out var position)||position.Level!=self.m_currentLevel)return;
   self.TryAddToIconCache(a_actor.Id);self.m_offscreenDirty=true;self.m_mapDirty=true;
  }
  [Restores("Core.UI.Map.UIV_Map","EVENT_HandleOnActorDestroyed")]
  public static void Destroyed(UIV_Map self,int a_actorId){
   if(!self.m_hasSignal)return;
   self.m_iconRenderer?.ReleaseSpriteLoader(a_actorId);
   self.m_offscreenActors.Remove(a_actorId);self.m_iconCache.Remove(a_actorId);self.m_interpStates.Remove(a_actorId);
   if(self.m_activeArrows.TryGetValue(a_actorId,out var arrow)){self.m_arrowPool.Return(arrow);self.m_activeArrows.Remove(a_actorId);}
   self.m_mapDirty=true;
  }
  [Restores("Core.UI.Map.UIV_Map","EVENT_HandleOnActorLevelChanged")]
  public static void ChangedLevel(UIV_Map self,int a_actorId,GridManager.Grid a_from,GridManager.Grid a_to){
   if(!self.m_hasSignal||!self.IsValidActorType(a_actorId))return;
   if(a_from.Level==self.m_currentLevel){
    self.m_iconCache.Remove(a_actorId);self.m_iconRenderer?.ReleaseSpriteLoader(a_actorId);
    self.m_offscreenActors.Remove(a_actorId);self.m_interpStates.Remove(a_actorId);
    if(self.m_activeArrows.TryGetValue(a_actorId,out var arrow)){self.m_arrowPool.Return(arrow);self.m_activeArrows.Remove(a_actorId);}
    self.m_mapDirty=true;
   }
   if(a_to.Level==self.m_currentLevel){self.TryAddToIconCache(a_actorId);self.m_offscreenDirty=true;self.m_mapDirty=true;}
  }
 }
}
