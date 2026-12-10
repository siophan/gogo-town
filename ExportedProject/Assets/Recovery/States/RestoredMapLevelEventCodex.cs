using System.Collections.Generic;using Core.Grids;using Core.Input.Wrapper;using Core.Level;using Core.Managers;using Core.Map;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapLevelEventCodex {
  [Restores("Core.Grids.GridManager/Grid","IsActiveGrid")]
  public static bool Active(GridManager.Grid self){foreach(var grid in SingletonManager<GridManager>.Instance.m_activeGrids.Values)if(object.ReferenceEquals(grid,self))return true;return false;}
  [Restores("Core.Map.MapManager","HandleOnLevelChanged")]
  public static void Changed(MapManager self,ELocalPlayerId a_playerId,LevelData.Level a_level){
   var player=self.GetPlayerDrawResources(a_playerId);var grid=SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
   PlayerDraw.__f_m_grid(player)=grid;player.FlushCellCache();player.InvokeRedraw();player.EnsureResources(false);
   if(self.m_gridMapDrawResources.Count>1){
    using(ThreadSafeListPool<GridManager.Grid>.Get(out List<GridManager.Grid> inactive)){
     foreach(var old in self.m_gridMapDrawResources.Keys)if(!old.IsActiveGrid())inactive.Add(old);
     foreach(var old in inactive){self.m_gridMapDrawResources[old].Dispose();self.m_gridMapDrawResources.Remove(old);}
    }
   }
   self.GetMapDrawResources(grid).InvokeRedraw();
  }
 }
}
