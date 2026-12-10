using Core.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererCleanupCodex {
  const string T="Core.Map.MapIconRTRenderer";
  [Restores(T,"ClearFrame")]
  public static void ClearFrame(MapIconRTRenderer self){
   foreach(var entries in MapIconRTRenderer.__f_m_iconBatches(self).Values)entries.Clear();
   MapIconRTRenderer.__f_m_playerEntries(self).Clear();MapIconRTRenderer.__f_m_collectedActors(self).Clear();
  }
  [Restores(T,"ReleaseSpriteLoader")]
  public static void Release(MapIconRTRenderer self,int a_actorId){
   if(MapIconRTRenderer.__f_m_spriteLoaders(self).TryGetValue(a_actorId,out var loader)){
    loader.ReleaseBound(false);MapIconRTRenderer.__f_m_spriteLoaders(self).Remove(a_actorId);
   }
   MapIconRTRenderer.__f_m_loadedSprites(self).Remove(a_actorId);
  }
  [Restores(T,"ClearSpriteCache")]
  public static void ClearSpriteCache(MapIconRTRenderer self){
   foreach(var loader in MapIconRTRenderer.__f_m_spriteLoaders(self).Values)loader.ReleaseBound(false);
   MapIconRTRenderer.__f_m_spriteLoaders(self).Clear();MapIconRTRenderer.__f_m_loadedSprites(self).Clear();MapIconRTRenderer.__f_m_iconBatches(self).Clear();
  }
 }
}
