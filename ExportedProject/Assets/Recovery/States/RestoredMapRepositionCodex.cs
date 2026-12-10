using System.Collections.Generic;using Core.Actors.Modules;using Core.Grids;using Core.Managers;using Core.UI.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRepositionCodex {
  // Native0x180776600 does not consume a_deltaTime. Position precedes visible-cell pool mutation and icon submission.
  [Restores("Core.UI.Map.UIV_Map","Reposition")]
  public static void Reposition(UIV_Map self,float a_deltaTime){
   if((int)self.m_trackMode!=0)self.ClampPosition();
   else{var positions=PositionModule.Components;var actor=self.OwnerActorId;var position=positions.Get(actor);var world=position.GridWorldPosition;self.m_currentPosition=new Vector2(world.x,world.z);}
   float scale=self.m_scale;var offset=new Vector2(-(scale*self.m_currentPosition.x),-(self.m_currentPosition.y*scale));
   self.m_rawImage.rectTransform.anchoredPosition=offset;self.m_offscreenArrowContainer.anchoredPosition=offset;
   var visible=self.GetVisibleWorldArea();
   if(visible!=self.m_prevRect){
    var manager=SingletonManager<GridManager>.Instance;var id=self.OwnerPlayerId;var grid=manager[id];
    using(ThreadSafeHashSetPool<int>.Get(out HashSet<int> cells)){
     int width=grid.Width,height=grid.Height;int x0=Mathf.Max(visible.x,0),y0=Mathf.Max(visible.y,0),x1=Mathf.Min(unchecked(visible.x+visible.width),width),y1=Mathf.Min(unchecked(visible.y+visible.height),height);
     for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)cells.Add(unchecked(y*width+x));
     self.m_newCells.Clear();if(self.m_activeCells.Count>0)UIV_Map.GetNew(self.m_activeCells,cells,ref self.m_newCells);else self.m_newCells.UnionWith(cells);
     self.m_activeCells.Clear();self.m_activeCells.UnionWith(cells);self.m_prevRect=visible;self.m_visibleAreaDirty=true;self.m_offscreenDirty=true;
    }
   }
   self.CollectAndRenderIcons(visible);
  }
 }
}
