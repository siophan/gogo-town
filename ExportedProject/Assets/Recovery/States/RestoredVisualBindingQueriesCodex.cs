using Core.Common;
namespace GGT.Recovery.States {
 public static class RestoredVisualBindingQueriesCodex {
  [Restores("PerCameraDrawingOptions","SetVisible")]
  public static void Visible(PerCameraDrawingOptions self,bool visible){foreach(var renderer in self.m_hideShowRenderers)renderer.forceRenderingOff=!visible;}
  [Restores("VisTagTarget","GetTransformFromTag")]
  public static bool TagTarget(VisTagTarget self,Tag tag,out VisTagTarget.TagToTransform target){
   foreach(var entry in self.m_targets)if(entry.m_tag==tag&&entry.m_targetTransform){target=entry;return true;}
   target=null;return false;
  }
 }
}
