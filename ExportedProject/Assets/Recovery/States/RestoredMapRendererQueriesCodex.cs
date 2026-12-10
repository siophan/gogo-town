using System.Collections.Generic;using Core.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererQueriesCodex {
  [Restores("Core.Map.MapIconRTRenderer","get_Texture")]
  public static RenderTexture Texture(MapIconRTRenderer self)=>MapIconRTRenderer.__f_m_iconRT(self);
  [Restores("Core.Map.MapIconRTRenderer","get_CollectedActors")]
  public static HashSet<int> CollectedActors(MapIconRTRenderer self)=>MapIconRTRenderer.__f_m_collectedActors(self);
 }
}
