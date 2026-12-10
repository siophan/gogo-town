using System.Collections.Generic;
using Core.Grids;
using Core.Map;
using Core.UI.Map;
using UnityEngine;
using MapDraw=Core.Map.MapManager.MapDrawResources;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 // Pure dirty-cell bookkeeping only; no render textures, buffers or draw dispatch are substituted.
 public static class RestoredMapResourceQueuesCodex {
  const string M="Core.Map.MapManager/MapDrawResources",P="Core.Map.MapManager/PlayerDrawResources";
  [Restores(M,".ctor")]
  public static void MapConstructor(MapDraw self){MapDraw.__f_m_dirtyCells(self)=new Queue<int>();MapDraw.__f_m_dirtyCellLookup(self)=new HashSet<int>();}
  [Restores(M,"CellChanged")]
  public static void MapChanged(MapDraw self,int a_cellIndex){if(MapDraw.__f_m_dirtyCellLookup(self).Add(a_cellIndex))MapDraw.__f_m_dirtyCells(self).Enqueue(a_cellIndex);}
  [Restores(M,"InvokeRedraw")]
  public static void MapRedraw(MapDraw self){
   MapDraw.__f_m_cellIDX(self)=0;
   MapDraw.__f_m_totalSubNum(self)=Grid2D<GridCell>.__f_m_cells(MapDraw.__f_m_grid(self)).Length;
   MapDraw.__f_m_dirtyCells(self).Clear();MapDraw.__f_m_dirtyCellLookup(self).Clear();
  }
  [Restores(P,".ctor")]
  public static void PlayerConstructor(PlayerDraw self)=>PlayerDraw.__f_m_cellCache(self)=new Dictionary<int,Vector4>();
  [Restores(P,"InvokeRedraw")]
  public static void PlayerRedraw(PlayerDraw self){
   PlayerDraw.__f_m_cellIDX(self)=0;
   PlayerDraw.__f_m_totalSubNum(self)=Grid2D<GridCell>.__f_m_cells(PlayerDraw.__f_m_grid(self)).Length;
   PlayerDraw.__f_m_needsAnotherPass(self)=false;
  }
  [Restores(P,"CellChanged")]
  public static void PlayerChanged(PlayerDraw self,GridManager.Grid a_grid,int a_cell){
   PlayerDraw.__f_m_cellCache(self).Remove(a_cell);
   if(a_cell<PlayerDraw.__f_m_cellIDX(self)||PlayerDraw.__f_m_cellIDX(self)>=PlayerDraw.__f_m_totalSubNum(self))PlayerDraw.__f_m_needsAnotherPass(self)=true;
  }
  [Restores(P,"FlushCellCache")]
  public static void Flush(PlayerDraw self)=>PlayerDraw.__f_m_cellCache(self).Clear();
  [Restores(P,"FilterChanged")]
  public static void FilterChanged(PlayerDraw self,MapFiltersSO.Filter a_filterChanged)=>self.FlushCellCache();
 }
}
