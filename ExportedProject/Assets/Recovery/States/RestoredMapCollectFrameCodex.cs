using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Player;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 // Native map collection orchestration. Tracked pool chain verified with real Unity instances.
 public static class RestoredMapCollectFrameCodex {
  [Restores("Core.UI.Map.UIV_Map","CollectAndRenderIcons")]
  public static void CollectFrame(UIV_Map self,RectInt a_visibleArea){
   self.m_iconRenderer.ClearFrame();
   if(self.m_iconCacheDirty){self.RebuildIconCache();self.m_iconCacheDirty=false;}
   float zoom=(self.m_scale-10f)/90f;
   var positions=PositionModule.Components;
   foreach(var pair in self.m_iconCache){
    var cached=pair.Value;Vector2 gridPos;
    if(cached.IsMoveable){
     if(self.TickInterpState(pair.Key,out gridPos)){
      if(!positions.TryGet(pair.Key,out var position))continue;
      var world=position.GridWorldPosition;
      gridPos=self.UpdateInterpState(pair.Key,new Vector2(world.x+cached.FootprintOffset.x,world.z+cached.FootprintOffset.y));
     }
    }else{
     if(!positions.TryGet(pair.Key,out var position))continue;
     var world=position.GridWorldPosition;gridPos=new Vector2(world.x+cached.FootprintOffset.x,world.z+cached.FootprintOffset.y);
    }
    self.m_iconRenderer.CollectIcon(pair.Key,cached.Filter,gridPos,zoom);
   }
   self.CollectOffscreenActors(a_visibleArea);
   var renderer=self.m_iconRenderer;var position2=self.m_currentPosition;var scale=self.m_scale;
   var rect=self.RectTransform.rect;renderer.Submit(position2,scale,new Vector2(rect.width,rect.height));
   self.RefreshIconImage();
  }
  [Restores("Core.UI.Map.UIV_Map","CollectOffscreenActors")]
  public static void Offscreen(UIV_Map self,RectInt a_visibleArea){
   if(self.m_offscreenDirty){self.RebuildOffscreenActorSet();self.m_offscreenDirty=false;}
   using(ThreadSafeHashSetPool<int>.Get(out HashSet<int> stale)){
    foreach(var pair in self.m_activeArrows)stale.Add(pair.Key);
    foreach(var pair in self.m_offscreenActors){
     if(!self.TryGetActorGridPosition(pair.Key,out var gridPos))continue;
     var scaled=gridPos*self.m_scale;
     if(!self.IsOnScreen(scaled)){
      stale.Remove(pair.Key);
      if(!self.m_activeArrows.TryGetValue(pair.Key,out var arrow)){
       arrow=self.m_arrowPool.Get(self.m_offscreenArrowContainer);
       var colour=pair.Key>=1&&pair.Key<=4?PlayerManager.Instance.GetCoopColor(pair.Key):pair.Value.GetIconColour(pair.Key);
       arrow.Set(pair.Key,pair.Value,colour);self.m_activeArrows[pair.Key]=arrow;
      }
      arrow.UpdatePosition(scaled,self.VisibleArea);
     }else{
      if(self.m_activeArrows.TryGetValue(pair.Key,out var arrow)){self.m_arrowPool.Return(arrow);self.m_activeArrows.Remove(pair.Key);}
      stale.Remove(pair.Key);
     }
     if(!self.m_iconRenderer.CollectedActors.Contains(pair.Key))self.m_iconRenderer.CollectIcon(pair.Key,pair.Value,gridPos,(self.m_scale-10f)/90f);
    }
    foreach(var id in stale)if(self.m_activeArrows.TryGetValue(id,out var arrow)){self.m_arrowPool.Return(arrow);self.m_activeArrows.Remove(id);}
   }
  }
 }
}
