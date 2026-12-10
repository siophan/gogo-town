using Core.GameData.Data;using Core.Grids;using Core.Sim.Systems;using Core.UI.Map;using Core.UI.Map.IconFilters;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredMapCellColourCodex {
 [Restores("Core.UI.Map.MapFiltersSO","TryGetCellColour")]
 public static bool Collection(MapFiltersSO self,int a_playerId,GridManager.Grid a_grid,GridCell a_cell,out Color a_color){a_color=default;foreach(var filter in self.m_filters){if(!filter.ShowMap||!GameData_MapFilters.IsActive(a_playerId,filter)||(int)filter.MapFilterType!=1)continue;if(filter.TryGetMapColour(a_grid,a_cell,out a_color))return true;}a_color=default;return false;}
 [Restores("Core.UI.Map.MapFiltersSO/Filter","TryGetMapColour")]
 public static bool Filter(MapFiltersSO.Filter self,GridManager.Grid a_grid,GridCell a_cell,out Color a_colour){if(self.ShowMap)return self.TryGetMapColourInternal(a_grid,a_cell,out a_colour);a_colour=default;return false;}
 [Restores("Core.UI.Map.IconFilters.MaintenanceFilter","get_MapFilterType")]
 public static MapFiltersSO.Filter.EMapFilterType Type(MaintenanceFilter self)=>(MapFiltersSO.Filter.EMapFilterType)1;
 [Restores("Core.UI.Map.IconFilters.MaintenanceFilter","TryGetMapColourInternal")]
 public static bool Maintenance(MaintenanceFilter self,GridManager.Grid a_grid,GridCell a_cell,out Color a_colour){a_colour=self.GetMapColourForBufferWrite(-1);var data=MaintenanceSystem.Instance.Data as MaintenanceSystem.InstData;if(data==null)return false;var dirty=MaintenanceSystem.InstData.__f_m_dirtyCells(data);if(dirty!=null&&dirty.TryGetValue(a_grid.Level,out var cells)&&cells.Contains(a_cell.Index))return true;if(IMaintenanceSystem.Get!=null)return (int)IMaintenanceSystem.Get.GetMaintenanceCellState(a_grid,a_cell.Index)==2;return false;}
}}
