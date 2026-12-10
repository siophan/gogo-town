using System.Linq;using Core.Grids;using Core.Level;using Core.Map;using Unity.Profiling;using UnityEngine;
using MapDraw=Core.Map.MapManager.MapDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapTerrainColourCodex {
  [Restores("Core.Map.MapManagerColours",".cctor")]
  public static void Static()=>MapManagerColours.p_getColour=new ProfilerMarker("MapManagerColours.GetColour");
  [Restores("Core.Map.MapManagerColours","GetColour")]
  public static Color Colour(MapManagerColours self,TerrainType a_cellTerrain){
   using(MapManagerColours.p_getColour.Auto()){
    foreach(var item in self.m_terrainOverrides)if(item.Types.Contains(a_cellTerrain))return item.Colour;
    return a_cellTerrain.m_debugColour;
   }
  }
  [Restores("Core.Map.MapManager/MapDrawResources","WriteCell")]
  public static void Write(MapDraw self,int a_batchIDX,GridCell a_cell,MapManagerColours a_mapCols){
   var colour=a_mapCols.GetColour(GridCell.__bf_Terrain(ref a_cell));
   var height=GridCell.__bf_Terrain(ref a_cell).m_heightBasis;
   MapDraw.__f_m_opMapDrawData(self)[a_batchIDX].destIndex=GridCell.__bf_Index(ref a_cell);
   MapDraw.__f_m_opMapDrawData(self)[a_batchIDX].cellCol=new Vector4(colour.r,colour.g,colour.b,height);
  }
 }
}
