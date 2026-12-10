using Core.Managers;using Core.Map;using Core.Player;
namespace GGT.Recovery.States {public static class RestoredMapManagerLateUpdateCodex {
 [Restores("Core.Map.MapManager","DoLateUpdate")]
 public static void LateUpdate(MapManager self,float a_deltaTime){
  self.__base_DoLateUpdate(a_deltaTime);if(self.m_activeMapDrawCount<=0)return;
  using(MapManager.p_iterativeMapUpdateMarker.Auto()){
   foreach(var resource in self.m_gridMapDrawResources.Values)resource.IterativeUpdateMaps(self.m_mapDrawCS,self.m_mapDrawKernelID);
   foreach(var player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors)
    if(!object.ReferenceEquals(player.m_cameraModule,null))self.GetPlayerDrawResources(player.LocalId).IterativeUpdateFilter(self.m_mapDrawCS,self.m_overlayDrawKernelID);
  }
 }
}}
