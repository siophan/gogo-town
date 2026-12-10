using Core.Grids;using Core.Input.Wrapper;using Core.Managers;using Core.Map;using Core.Player;using Core.UI.Map;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapPlayerRegistryCodex {
  const string Type="Core.Map.MapManager";
  [Restores(Type,"GetPlayerDrawResources")]
  public static PlayerDraw Get(MapManager self,ELocalPlayerId a_localPlayerId){
   if(self.m_playerDrawResources.TryGetValue(a_localPlayerId,out var value))return value;
   value=new PlayerDraw();var grid=SingletonManager<GridManager>.Instance.GetActiveGrid(a_localPlayerId);
   var wrapper=SingletonManager<PlayerManager>.Instance.GetLocalWrapper(a_localPlayerId);
   value.Init(grid,PlayerWrapperBase.__bf_ActorId(wrapper));self.m_playerDrawResources.Add(a_localPlayerId,value);return value;
  }
  [Restores(Type,"GetMapDimensions")]
  public static void Dimensions(MapManager self,ELocalPlayerId a_localPlayerId,out int w,out int h){var value=self.GetPlayerDrawResources(a_localPlayerId);w=PlayerDraw.__f_currentWidth(value);h=PlayerDraw.__f_currentHeight(value);}
  [Restores(Type,"HandleOnLocalPlayerLeft")]
  public static void Left(MapManager self,ELocalPlayerId a_localPlayerId){if(self.m_playerDrawResources.TryGetValue(a_localPlayerId,out var value)){value.Dispose();self.m_playerDrawResources.Remove(a_localPlayerId);}}
  [Restores(Type,"RedrawPlayerFilters")]
  public static void Redraw(MapManager self,ELocalPlayerId a_localPlayerId,bool a_forceRebuild,MapFiltersSO.Filter a_filterChanged){
   var value=self.GetPlayerDrawResources(a_localPlayerId);
   if(a_filterChanged!=null)value.FlushCellCache();
   if(a_forceRebuild){value.FlushCellCache();value.EnsureResources(true);}
   if(a_forceRebuild||a_filterChanged!=null)value.InvokeRedraw();
  }
 }
}
