using Core.GameData.Data;using Core.Grids;using Core.Input.Wrapper;using Core.Managers;using Core.Map;using Core.Player;
namespace GGT.Recovery.States {public static class RestoredMapManagerLifecycleCodex {
 const string T="Core.Map.MapManager";
 [Restores(T,"OnGamePreStart")]
 public static void PreStart(MapManager self,bool a_isNewGame){
  self.__base_OnGamePreStart(a_isNewGame);self.m_filters=GameData_MapFilters.Filters;self.m_mapDrawKernelID=-1;self.m_overlayDrawKernelID=-1;
  if(self.m_mapDrawCS){if(self.m_mapDrawCS.HasKernel("CSMapDraw"))self.m_mapDrawKernelID=self.m_mapDrawCS.FindKernel("CSMapDraw");if(self.m_mapDrawCS.HasKernel("CSOverlayDraw"))self.m_overlayDrawKernelID=self.m_mapDrawCS.FindKernel("CSOverlayDraw");}
  SingletonManager<GridManager>.Instance.OnCellUpdated.AddListener(self.HandleOnCellUpdated);
  SingletonManager<GridManager>.Instance.OnLevelChanged.AddListener(self.HandleOnLevelChanged);
  SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.AddListener(self.HandleOnLocalPlayerJoined);
  SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.AddListener(self.HandleOnLocalPlayerLeft);
  foreach(var pair in SingletonManager<GridManager>.Instance.ActiveGrids)self.GetMapDrawResources(pair.Value);
  foreach(var player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors)self.GetPlayerDrawResources(player.LocalId);
 }
 [Restores(T,"OnGameExitInternal")]
 public static void Exit(MapManager self){
  self.ClearAllResources();
  SingletonManager<GridManager>.Instance.OnCellUpdated.RemoveListener(self.HandleOnCellUpdated);
  SingletonManager<GridManager>.Instance.OnLevelChanged.RemoveListener(self.HandleOnLevelChanged);
  SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.RemoveListener(self.HandleOnLocalPlayerJoined);
  SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.RemoveListener(self.HandleOnLocalPlayerLeft);
 }
 [Restores(T,"HandleOnLocalPlayerJoined")]
 public static void Joined(MapManager self,ELocalPlayerId a_localPlayerId)=>self.GetPlayerDrawResources(a_localPlayerId);
}}
