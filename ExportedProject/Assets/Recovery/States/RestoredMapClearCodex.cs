using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapClearCodex {
  // UIV_Map.ClearAll 0x1807732A0. The icon cache is invalidated, not cleared;
  // loaded sprites and newly changed cells intentionally survive this operation.
  [Restores("Core.UI.Map.UIV_Map","ClearAll")]
  public static void Clear(UIV_Map self){
   self.m_arrowPool.ReturnAll();self.m_activeArrows.Clear();self.m_activeCells.Clear();self.m_offscreenActors.Clear();self.m_interpStates.Clear();
   self.m_offscreenDirty=true;self.m_iconCacheDirty=true;self.m_iconRenderer.ClearFrame();
  }
 }
}
