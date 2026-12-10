using Core.Grids;using Core.Input.Wrapper;using Core.Map;using UnityEngine;
using MapDraw=Core.Map.MapManager.MapDrawResources;using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapTerrainRegistryCodex {
  const string Type="Core.Map.MapManager";
  [Restores(Type,"GetMapDrawResources")]
  public static MapDraw Get(MapManager self,GridManager.Grid a_gridRef){
   if(self.m_gridMapDrawResources.TryGetValue(a_gridRef,out var value))return value;
   value=new MapDraw();value.Init(a_gridRef);self.m_gridMapDrawResources.Add(a_gridRef,value);return value;
  }
  [Restores(Type,"RedrawMap")]
  public static void Redraw(MapManager self,GridManager.Grid a_gridRef,bool a_forceRebuild){var value=self.GetMapDrawResources(a_gridRef);if(a_forceRebuild)value.EnsureResources(true);value.InvokeRedraw();}
  [Restores(Type,"GetMapRenderTextures")]
  public static bool Textures(MapManager self,ELocalPlayerId a_localPlayerId,out Texture a_mapTex,out Texture a_overlayTex){
   if(self.m_playerDrawResources.TryGetValue(a_localPlayerId,out var player)&&self.m_gridMapDrawResources.TryGetValue(PlayerDraw.__f_m_grid(player),out var map)){
    a_mapTex=MapDraw.__f_m_mapRT(map);a_overlayTex=PlayerDraw.__f_m_overlayRT(player);return true;
   }
   a_mapTex=null;a_overlayTex=null;return false;
  }
 }
}
