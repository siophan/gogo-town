using System.Collections.Generic;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapManagerFactoryCodex {
  [Restores("Core.Map.MapManager",".ctor")]
  public static void Constructor(MapManager self){
   self.m_gridMapDrawResources=new Dictionary<GridManager.Grid,MapManager.MapDrawResources>();
   self.m_playerDrawResources=new Dictionary<ELocalPlayerId,MapManager.PlayerDrawResources>();
  }
  [Restores("Core.Map.MapManager","CreateIconRenderer")]
  public static MapIconRTRenderer Create(MapManager self){
   var renderer=new MapIconRTRenderer();renderer.Init(self.m_iconQuadMatPrefab,self.m_defaultIconSprite,self.m_pingSprite,"Map Icons");return renderer;
  }
 }
}
