using Core.Input.Wrapper;using Core.Managers;using Core.Map;using Core.UI.Map;
namespace GGT.Recovery.States {public static class RestoredMapFilterEventCodex {
 [Restores("Core.UI.Map.UIV_Map","EVENT_OnFilterChanged")]
 public static void Changed(UIV_Map self,ELocalPlayerId a_player,MapFiltersSO.Filter a_filter,bool a_state){
  if(self.OwnerPlayerId!=a_player)return;
  if(a_filter.ShowMap){var manager=SingletonManager<MapManager>.Instance;var resource=manager.GetPlayerDrawResources(self.OwnerPlayerId);resource.FlushCellCache();resource.InvokeRedraw();self.RefreshMapImage();}
  self.m_mapDirty=true;self.m_offscreenDirty=true;self.m_iconCacheDirty=true;
 }
}}
