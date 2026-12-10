using Core.Actors.Debugging;
using UnityEngine;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapPlayerReleaseCodex {
  const string Type="Core.Map.MapManager/PlayerDrawResources";
  // 0x1809A7170: dimensions first, two native ComputeBuffer.Dispose calls, CB, cache, RT.
  [Restores(Type,"Dispose")]
  public static void Dispose(PlayerDraw self){
   PlayerDraw.__f_currentWidth(self)=-1;PlayerDraw.__f_currentHeight(self)=-1;
   if(PlayerDraw.__f_m_computeDrawBufferData(self)!=null){
    PlayerDraw.__f_m_computeDrawBufferData(self).Dispose();
    PlayerDraw.__f_m_computeDrawBufferData(self).Dispose();
    PlayerDraw.__f_m_computeDrawBufferData(self)=null;
   }
   if(PlayerDraw.__f_m_overlayDrawCB(self)!=null){PlayerDraw.__f_m_overlayDrawCB(self).Dispose();PlayerDraw.__f_m_overlayDrawCB(self)=null;}
   self.FlushCellCache();self.ClearRT();
  }
  // 0x1809A7290: Unity-liveness gate intentionally retains an already-destroyed reference.
  [Restores(Type,"ClearRT")]
  public static void ClearRT(PlayerDraw self){
   if(PlayerDraw.__f_m_overlayRT(self)){
    GraphicsDebugWindow.UnregisterRT(PlayerDraw.__f_m_overlayRT(self));
    PlayerDraw.__f_m_overlayRT(self).Release();
    Object.Destroy(PlayerDraw.__f_m_overlayRT(self));
    PlayerDraw.__f_m_overlayRT(self)=null;
   }
  }
 }
}
