using Core.Actors;using Core.Grids;using Core.Managers;using Core.Map;using UnityEngine;
using PD=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {public static class RestoredMapOverlayColourCodex {
 [Restores("Core.Map.MapManager","CalculateOverlayColour")]
 public static Vector4 Calculate(MapManager self,int a_playerId,GridManager.Grid a_grid,GridCell a_cell){using(MapManager.p_calculateCellColour.Auto()){if(self.m_filters.TryGetCellColour(a_playerId,a_grid,a_cell,out var colour))return colour;Vector4 zoneColour=MapManager.s_emptyVal;bool hasZone=false;foreach(var actor in a_cell.Actors){if(!self.m_filters.TryGetActorColour(a_playerId,actor,out colour,out var isZone)||!DisabledActors.CanShowVisual(actor))continue;if(!isZone)return colour;if(!hasZone){zoneColour=colour;hasZone=true;}}return hasZone?zoneColour:MapManager.s_emptyVal;}}
 [Restores("Core.Map.MapManager/PlayerDrawResources","GetColourAtCell")]
 public static bool Get(PD self,GridCell a_cell,out Vector4 a_outVal){using(PD.__f_p_getActorColour().Auto()){if(PD.__f_m_cellCache(self).TryGetValue(a_cell.Index,out a_outVal))return false;a_outVal=default;var value=SingletonManager<MapManager>.Instance.CalculateOverlayColour(PD.__f_m_playerId(self),PD.__f_m_grid(self),a_cell);PD.__f_m_cellCache(self).Add(a_cell.Index,value);a_outVal=value;return true;}}
}}
