using System.Collections.Generic;
using Core.Actors.Modules.PlayerModules;
using Core.Feelings;
using Core.GameData;
using Core.Utils;
using Core.Widgets;
using FeelingsDataType=Core.Feelings.GameData_Feelings;
using WidgetDataType=Core.Widgets.GameData_WidgetData;
namespace GGT.Recovery.States {
    // Native sources: Core/Feelings/GameData_Feelings.txt .ctor and Core/Widgets/GameData_WidgetData.txt.
    // Feelings initialization creates containers only: no DailyStats calculations/rewards/work actions.
    // Widget starting data preserves the native pooled actor-list enumeration (unused afterward),
    // then unions both arrays into the existing starting set. Neither isNewGame nor legacy flag gates it.
    // Null/mismatched starting object returns; matching null arrays/null Def entries throw naturally.
    public static class RestoredGameDataUIInitCodex {
        const string FeelingsType="Core.Feelings.GameData_Feelings";
        const string WidgetType="Core.Widgets.GameData_WidgetData";
        [Restores(FeelingsType,".ctor")]
        public static void FeelingsCtor(FeelingsDataType self) {
            FeelingsDataType.__f_m_lodgeTime(self)=new Dictionary<int,double>();
            FeelingsDataType.__f_m_feelingHistory(self)=new Dictionary<int,List<FeelingHistory>>();
            FeelingsDataType.__f_m_dailyStats(self)=new Dictionary<int,DailyStats>();
            self.OnFeelingsUpdated=new Callback<int,int,FeelingHistory>();
            self.OnDailyStatsChanged=new Callback<int>();
        }
        [Restores(WidgetType,".ctor")]
        public static void WidgetCtor(WidgetDataType self) {
            WidgetDataType.__f_m_startingWidgets(self)=new HashSet<WidgetHUDDef>();
            WidgetDataType.__f_m_widgetsFromStories(self)=new HashSet<WidgetHUDDef>();
            WidgetDataType.__f_m_allAvailableWidgets(self)=new HashSet<WidgetHUDDef>();
            WidgetDataType.__f_m_widgets_old(self)=new List<WidgetDataType.Def>();
            WidgetDataType.__f_m_seenWidgets_old(self)=new List<UID>();
        }
        [Restores(WidgetType,"GetStartingData")]
        public static GameData.IStartingData WidgetStarting()=>default(WidgetDataType.StartingData);
        [Restores(WidgetType,"get_AvailableWidgets")]
        public static HashSet<WidgetHUDDef> Available(WidgetDataType self)=>WidgetDataType.__f_m_allAvailableWidgets(self);
        [Restores(WidgetType,"InitStartingDataInternal")]
        public static void WidgetInit(WidgetDataType self,bool a_isNewGame,GameData.IStartingData a_data) {
            if(!(a_data is WidgetDataType.StartingData starting))return;
            WidgetDataType.__f_m_startingData(self)=starting;
            using(ThreadSafeListPool<int>.Get(out List<int> actors)) {
                WidgetDataModule.Components.GetActors(actors);
                foreach(var entry in starting.DefaultWidgets)WidgetDataType.__f_m_startingWidgets(self).Add(entry.Data);
                foreach(var widget in starting.AvailableWidgets)WidgetDataType.__f_m_startingWidgets(self).Add(widget);
            }
        }
    }
}
