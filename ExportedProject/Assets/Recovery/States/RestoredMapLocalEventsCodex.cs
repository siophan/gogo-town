using Core.Actors.Modules;
using Core.Level;
using Core.Maintenance;
using Core.Sim.Systems;
using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapLocalEventsCodex {
  // Native 0x180772BD0: only compare level, then write map-dirty. No signal gate.
  [Restores("Core.UI.Map.UIV_Map","EVENT_OnStateChange")]
  public static void StateChanged(UIV_Map self,LevelData.Level a_arg1,int a_arg2,MaintenanceSystem.MaintenanceCell a_arg3,MaintenanceState a_arg4){
   if(self.m_currentLevel==a_arg1)self.m_mapDirty=true;
  }
  // Native 0x180772BE0: level before renderer-null, then required collected set.
  [Restores("Core.UI.Map.UIV_Map","EVENT_UpdateActor")]
  public static void ActorUpdated(UIV_Map self,int a_arg1,PositionModule.Component.LevelPosition a_newPosition){
   if(a_newPosition.Level==self.m_currentLevel&&self.m_iconRenderer!=null&&self.m_iconRenderer.CollectedActors.Contains(a_arg1))self.m_mapDirty=true;
  }
  [Restores("Core.UI.Map.UIV_Map","SetTrackMode")]
  public static void SetTrackMode(UIV_Map self,UIV_Map.ETrackMode a_mode)=>self.m_trackMode=a_mode;
 }
}
