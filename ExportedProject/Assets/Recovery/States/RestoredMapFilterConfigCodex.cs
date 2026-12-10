using System;
using System.Collections.Generic;
using Core.Common;
using Core.UI.Map;
using Core.Utils;
namespace GGT.Recovery.States {
    // Native MapFiltersSO / nested Filter: actual list access, name/UID properties, and
    // two shader encoding values. No map actor matching, story, or simulation rules here.
    public static class RestoredMapFilterConfigCodex {
        const string FT="Core.UI.Map.MapFiltersSO/Filter";
        [Restores("Core.UI.Map.MapFiltersSO","get_Values")]
        public static List<MapFiltersSO.Filter> Values(MapFiltersSO self)=>self.m_filters;
        [Restores("Core.UI.Map.MapFiltersSO","SetItemAt")]
        public static void SetItem(MapFiltersSO self,int a_index,IUIDCollectionData a_collectionData) {
            var values=self.m_filters;
            // Native checks list null before the explicit cast and then checks the index.
            if(values==null)throw new NullReferenceException();
            values[a_index]=(MapFiltersSO.Filter)a_collectionData;
        }
        [Restores(FT,"set_ID")]
        public static void SetID(MapFiltersSO.Filter self,UID value)=>self.m_uid=value;
        [Restores(FT,"get_DebugName")]
        public static string DebugName(MapFiltersSO.Filter self)=>self.Name;
        [Restores(FT,".cctor")]
        public static void InitializeMasks()=>MapFiltersSO.Filter.s_visTypeToBitMask=new[]{0.5f,1f};
        [Restores(FT,"VisTypeToBitMask")]
        public static float VisualMask(MapFiltersSO.Filter self,MapFiltersSO.Filter.VisColorType a_visType)=>MapFiltersSO.Filter.s_visTypeToBitMask[(int)a_visType];
    }
}
