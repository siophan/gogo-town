using Core.Grids;using UnityEngine;using Terrain=Core.Map.MapManager.MapDrawResources;using Player=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {public static class RestoredMapResourceAccessCodex {
 const string T="Core.Map.MapManager/MapDrawResources",P="Core.Map.MapManager/PlayerDrawResources";
 [Restores(T,"get_MapRenderTexture")]public static RenderTexture TerrainRT(Terrain self)=>Terrain.__f_m_mapRT(self);
 [Restores(T,"get_CurrentWidth")]public static int TerrainWidth(Terrain self)=>Terrain.__f_currentWidth(self);
 [Restores(T,"get_CurrentHeight")]public static int TerrainHeight(Terrain self)=>Terrain.__f_currentHeight(self);
 [Restores(T,"get_GridRef")]public static GridManager.Grid TerrainGrid(Terrain self)=>Terrain.__f_m_grid(self);
 [Restores(P,"get_OverlayRenderTexture")]public static RenderTexture PlayerRT(Player self)=>Player.__f_m_overlayRT(self);
 [Restores(P,"get_CurrentWidth")]public static int PlayerWidth(Player self)=>Player.__f_currentWidth(self);
 [Restores(P,"get_CurrentHeight")]public static int PlayerHeight(Player self)=>Player.__f_currentHeight(self);
 [Restores(P,"get_GridRef")]public static GridManager.Grid PlayerGrid(Player self)=>Player.__f_m_grid(self);
 [Restores(P,"SetGrid")]public static void SetGrid(Player self,GridManager.Grid a_grid){Player.__f_m_grid(self)=a_grid;self.FlushCellCache();self.InvokeRedraw();self.EnsureResources(false);}
}}
