using Core.Input.Wrapper;using Core.Level;using Core.Managers;using Core.Map;using Core.UI;using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapViewEventsCodex {
  [Restores("Core.UI.Map.UIV_Map","EVENT_HandleOnLevelChanged")]
  public static void LevelChanged(UIV_Map self,ELocalPlayerId a_playerId,LevelData.Level a_obj){if(a_playerId==self.OwnerPlayerId)self.SetCurrentLevel(a_obj);}
  [Restores("Core.UI.Map.UIV_Map","OnDeactivateInternal")]
  public static void Deactivate(UIV_Map self,bool a_saveDesiredState){
   if(a_saveDesiredState&&self.m_desiredActiveState!=UIBehaviour.EState.None)self.m_desiredActiveState=UIBehaviour.EState.False;
   self.m_arrowPool.ReturnAll();self.m_activeArrows.Clear();self.m_currentGrid=null;self.m_activeCells.Clear();self.m_newCells.Clear();
   if(self.m_iconRenderer!=null)self.m_iconRenderer.ClearFrame();if(self.m_iconRenderer!=null)self.m_iconRenderer.ClearSpriteCache();
   SingletonManager<MapManager>.Instance.NotifyMapViewRemoved();
  }
 }
}
