using System.Collections.Generic;
using Core.Colours;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.UI.Map;
using Core.Utils;
using F=Core.GameData.Data.GameData_MapFilters;
using P=Core.Colours.GameData_ColourPaletteHistory;
namespace GGT.Recovery.States {
    // Evidence: IsilDump/DWC.Core/Core/GameData/Data/GameData_MapFilters.txt and
    // Core/Colours/GameData_ColourPaletteHistory.txt. Existing ActiveFilters field accessors and
    // ColourPalette value equality are reused, not rebound. No actor/player migration is invented.
    // Native AddToHistory compares Count >= 50 then removes exactly one head element, so a
    // normally built history retains at most 49 entries (cmp 0x32 / jl at 0x180CAEA2B vicinity).
    // Starting palette data is merged on both new and loaded worlds and preserves existing order.
    public static class RestoredGameDataPreferencesCodex {
        const string FiltersType="Core.GameData.Data.GameData_MapFilters";
        const string PaletteType="Core.Colours.GameData_ColourPaletteHistory";
        [Restores(FiltersType,".ctor")]
        public static void FilterCtor(F self)=>F.__f_m_filterStates(self)=new Dictionary<UID,bool>();
        [Restores(FiltersType,".cctor")]
        public static void FilterStaticCtor()=>F.OnFilterChanged=new Callback<ELocalPlayerId,MapFiltersSO.Filter,bool>();
        [Restores(FiltersType,"GetStartingData")]
        public static GameData.IStartingData FilterStarting()=>default(F.StartingData);
        [Restores(FiltersType,"InitStartingDataInternal")]
        public static void FilterInit(F self,bool a_isNewGame,GameData.IStartingData a_data) {
            if(a_data is F.StartingData data){F.ActiveFilters=self;F.__f_m_filterData(self)=data.Filters;}
        }
        [Restores(FiltersType,"OnGameExit")]
        public static void FilterExit(F self){self.__base_OnGameExit();F.ActiveFilters=null;}
        [Restores(FiltersType,"get_Filters")]
        public static MapFiltersSO Filters()=>F.ActiveFilters==null?null:F.__f_m_filterData(F.ActiveFilters);
        [Restores(PaletteType,".ctor")]
        public static void PaletteCtor(P self)=>self.PaletteHistory=new List<ColourPalette>();
        [Restores(PaletteType,"GetStartingData")]
        public static GameData.IStartingData PaletteStarting()=>default(P.StartingData);
        [Restores(PaletteType,"InitStartingDataInternal")]
        public static void PaletteInit(P self,bool a_isNewGame,GameData.IStartingData a_data) {
            if(a_data is P.StartingData data)
                foreach(var palette in data.StartingColours.m_colourPalettes)self.AddToHistory(palette,false);
        }
        [Restores(PaletteType,"AddToHistory")]
        public static void Add(P self,ColourPalette a_palette,bool a_moveIfExisting) {
            int index=self.PaletteHistory.IndexOf(a_palette);
            if(index>=0){if(!a_moveIfExisting)return;self.PaletteHistory.RemoveAt(index);}
            self.PaletteHistory.Add(a_palette);
            if(self.PaletteHistory.Count>=50)self.PaletteHistory.RemoveAt(0);
        }
        [Restores(PaletteType,"Replace")]
        public static void Replace(P self,ColourPalette a_oldPalette,ColourPalette a_newPalette) {
            int index=self.PaletteHistory.IndexOf(a_oldPalette);
            if(index!=-1)self.PaletteHistory[index]=a_newPalette;
        }
    }
}
