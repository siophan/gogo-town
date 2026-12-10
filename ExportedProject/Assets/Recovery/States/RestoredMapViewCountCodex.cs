using Core.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapViewCountCodex {
  [Restores("Core.Map.MapManager","get_MapDrawCount")]
  public static int Count(MapManager self)=>self.m_activeMapDrawCount;
  [Restores("Core.Map.MapManager","NotifyMapViewActive")]
  public static void Active(MapManager self)=>self.m_activeMapDrawCount=unchecked(self.m_activeMapDrawCount+1);
  // Native 0x1809A1DA0 decrements before checking the resulting sign; never clamps.
  [Restores("Core.Map.MapManager","NotifyMapViewRemoved")]
  public static void Removed(MapManager self){
   self.m_activeMapDrawCount=unchecked(self.m_activeMapDrawCount-1);
   if(self.m_activeMapDrawCount<0)Core.Debugging.Log.Error((object)"ERROR: unnaccounted map draw -- count < 0",null);
  }
 }
}
