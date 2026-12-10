using System.Collections.Generic;using Core.UI.Map;
namespace GGT.Recovery.States {public static class RestoredMapFinalQueriesCodex {
 const string T="Core.UI.Map.UIV_Map";
 [Restores(T,"get_ActiveCells")]public static HashSet<int> Active(UIV_Map self)=>self.m_activeCells;
 [Restores(T,"get_NewCells")]public static HashSet<int> New(UIV_Map self)=>self.m_newCells;
 [Restores(T,"WouldBeHiddenInFixedScale")]public static bool Hidden(float a_zoomPercent,MapFiltersSO.Filter a_filter)=>(int)a_filter.DistanceAbstraction==2&&a_zoomPercent<=.2f;
}}
