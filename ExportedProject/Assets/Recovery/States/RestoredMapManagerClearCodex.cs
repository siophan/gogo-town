using Core.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapManagerClearCodex {
  [Restores("Core.Map.MapManager","ClearAllResources")]
  public static void Clear(MapManager self){foreach(var value in self.m_gridMapDrawResources.Values)value.Dispose();self.m_gridMapDrawResources.Clear();foreach(var value in self.m_playerDrawResources.Values)value.Dispose();self.m_playerDrawResources.Clear();}
  [Restores("Core.Map.MapManager","DisposeOnQuitInternal")]
  public static void Quit(MapManager self)=>self.ClearAllResources();
 }
}
