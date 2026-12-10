using Core.Grids;using Core.Level;using Core.Managers;using Core.Map;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapCellEventCodex {
  [Restores("Core.Map.MapManager","HandleOnCellUpdated")]
  public static void Cell(MapManager self,LevelData.Level a_level,int a_cell){
   var grid=SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
   if(grid!=null&&self.m_gridMapDrawResources.TryGetValue(grid,out var map))map.CellChanged(a_cell);
   foreach(var player in self.m_playerDrawResources.Values)if(object.ReferenceEquals(PlayerDraw.__f_m_grid(player),grid))player.CellChanged(grid,a_cell);
  }
 }
}
