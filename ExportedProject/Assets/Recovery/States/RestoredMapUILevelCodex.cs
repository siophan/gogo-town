using Core.Grids;using Core.Level;using Core.Managers;using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapUILevelCodex {
  [Restores("Core.UI.Map.UIV_Map","SetCurrentLevel")]
  public static void Set(UIV_Map self,LevelData.Level a_level){
   self.m_currentLevel=a_level;self.m_currentGrid=SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
   self.m_hasSignal=SingletonManager<GridManager>.Instance.TryGetLevelData(a_level,out var data)&&data.m_hasMap;
   self.m_noSignalContainer.gameObject.SetActive(!self.m_hasSignal);self.m_rawImage.gameObject.SetActive(self.m_hasSignal);self.m_iconImage.gameObject.SetActive(self.m_hasSignal);
   self.RefreshMapImage();self.ClearAll();
  }
 }
}
