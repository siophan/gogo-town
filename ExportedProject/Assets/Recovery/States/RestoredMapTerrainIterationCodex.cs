using Core.Grids;using Core.Managers;using Core.Map;using UnityEngine;
using MapDraw=Core.Map.MapManager.MapDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapTerrainIterationCodex {
  // Native0x1809A58F0: full scan and dirty queue are separate per-call branches.
  [Restores("Core.Map.MapManager/MapDrawResources","IterativeUpdateMaps")]
  public static void Iterate(MapDraw self,ComputeShader a_computeShaderRef,int a_mapDrawKernelID){
   int count=0;var colours=SingletonManager<MapManager>.Instance.m_colours;
   if(MapDraw.__f_m_cellIDX(self)>=MapDraw.__f_m_totalSubNum(self)){
    if(MapDraw.__f_m_dirtyCells(self).Count<=0)return;
    while(count<MapManager.s_drawMax&&MapDraw.__f_m_dirtyCells(self).Count>0){
     int index=MapDraw.__f_m_dirtyCells(self).Dequeue();MapDraw.__f_m_dirtyCellLookup(self).Remove(index);
     if(index<0)continue;
     if(index>=Grid2D<GridCell>.__f_m_cells(MapDraw.__f_m_grid(self)).Length)continue;
     self.WriteCell(count,Grid2D<GridCell>.__f_m_cells(MapDraw.__f_m_grid(self))[index],colours);count++;
    }
   }else{
    while(count<MapManager.s_drawMax&&MapDraw.__f_m_cellIDX(self)<MapDraw.__f_m_totalSubNum(self)){
     self.WriteCell(count,Grid2D<GridCell>.__f_m_cells(MapDraw.__f_m_grid(self))[MapDraw.__f_m_cellIDX(self)],colours);count++;MapDraw.__f_m_cellIDX(self)++;
    }
   }
   if(count<=0)return;
   MapDraw.__f_m_mapDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_gridWidth,MapDraw.__f_currentWidth(self));
   MapDraw.__f_m_mapDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_gridHeight,MapDraw.__f_currentHeight(self));
   MapDraw.__f_m_mapDrawCB(self).SetComputeTextureParam(a_computeShaderRef,a_mapDrawKernelID,MapManager.s_SV_WriteMapTexture,MapDraw.__f_m_mapRT(self));
   MapDraw.__f_m_computeDrawBufferData(self).SetData(MapDraw.__f_m_opMapDrawData(self),0,0,count);
   MapDraw.__f_m_mapDrawCB(self).SetComputeBufferParam(a_computeShaderRef,a_mapDrawKernelID,MapManager.s_SV_mapDrawBuffer,MapDraw.__f_m_computeDrawBufferData(self));
   MapDraw.__f_m_mapDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_DrawNum,count);
   MapDraw.__f_m_mapDrawCB(self).DispatchCompute(a_computeShaderRef,a_mapDrawKernelID,unchecked(count+63)/64,1,1);
   Graphics.ExecuteCommandBuffer(MapDraw.__f_m_mapDrawCB(self));MapDraw.__f_m_mapDrawCB(self).Clear();
  }
 }
}
