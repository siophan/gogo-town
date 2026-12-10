using Core.UI.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapViewDisposeCodex {
  [Restores("Core.UI.Map.UIV_Map","DisposeInternal")]
  public static void Dispose(UIV_Map self){self.DeregisterTransition();if(self.m_iconRenderer!=null){self.m_iconRenderer.Dispose();self.m_iconRenderer=null;}if(self.m_opOverlayMaterial){Object.Destroy(self.m_opOverlayMaterial);self.m_opOverlayMaterial=null;}}
 }
}
