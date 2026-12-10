using Core.Grids;using Core.Map;using UnityEngine;using PD=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {public static class RestoredMapPlayerIterationCodex {
 [Restores("Core.Map.MapManager/PlayerDrawResources","IterativeUpdateFilter")]
 public static void Iterate(PD self,ComputeShader a_computeShaderRef,int a_overlayDrawKernelID){
  if(PD.__f_m_cellIDX(self)>=PD.__f_m_totalSubNum(self)){if(!PD.__f_m_needsAnotherPass(self))return;PD.__f_m_needsAnotherPass(self)=false;PD.__f_m_cellIDX(self)=0;}
  int written=0,scanned=0;
  while(written<MapManager.s_drawMax&&PD.__f_m_cellIDX(self)<PD.__f_m_totalSubNum(self)){
   var cell=Grid2D<GridCell>.__f_m_cells(PD.__f_m_grid(self))[PD.__f_m_cellIDX(self)];
   if(self.GetColourAtCell(cell,out var colour)){
    PD.__f_m_opOverlayDrawData(self)[written].destIndex=cell.Index;
    PD.__f_m_opOverlayDrawData(self)[written].actorCol=colour;written++;
   }
   scanned++;if(scanned>=MapManager.s_drawMax)break;
   PD.__f_m_cellIDX(self)++;
  }
  if(written<=0)return;
  PD.__f_m_overlayDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_gridWidth,PD.__f_currentWidth(self));
  PD.__f_m_overlayDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_gridHeight,PD.__f_currentHeight(self));
  PD.__f_m_overlayDrawCB(self).SetComputeTextureParam(a_computeShaderRef,a_overlayDrawKernelID,MapManager.s_SV_WriteOverlayTexture,PD.__f_m_overlayRT(self));
  PD.__f_m_computeDrawBufferData(self).SetData(PD.__f_m_opOverlayDrawData(self),0,0,written);
  PD.__f_m_overlayDrawCB(self).SetComputeBufferParam(a_computeShaderRef,a_overlayDrawKernelID,MapManager.s_SV_overlayDrawBuffer,PD.__f_m_computeDrawBufferData(self));
  PD.__f_m_overlayDrawCB(self).SetComputeIntParam(a_computeShaderRef,MapManager.s_SV_DrawNum,written);
  PD.__f_m_overlayDrawCB(self).DispatchCompute(a_computeShaderRef,a_overlayDrawKernelID,unchecked(written+63)/64,1,1);
  Graphics.ExecuteCommandBuffer(PD.__f_m_overlayDrawCB(self));PD.__f_m_overlayDrawCB(self).Clear();
 }
}}
