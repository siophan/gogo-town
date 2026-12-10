using System;
using System.Collections.Generic;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Networking;
using Core.Player;
using Core.Utils;
using Core.Widgets;
using WidgetComponent=Core.Actors.Modules.PlayerModules.WidgetDataModule.Component;
using MapComponent=Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component;
using SeenComponent=Core.Actors.Modules.PlayerModules.SeenDataModule.Component;
using WidgetDataType=Core.Widgets.GameData_WidgetData;
namespace GGT.Recovery.States {
    // Native WidgetDataModule.Component / GameData_WidgetData / MapFilterDataModule.Component /
    // GameData_MapFilters. The loaded-widget path runs only when legacyDataPort is set; repeated
    // legacy loads append, and map migration fills missing keys without replacing existing values.
    // Negative positions/zero widths are not newly clamped: native only checks end capacity and occupancy.
    public static class RestoredPlayerPreferencesCodex {
        const string W="Core.Widgets.GameData_WidgetData";
        const string WC="Core.Actors.Modules.PlayerModules.WidgetDataModule/Component";
        const string MC="Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component";
        [Restores("Core.GameData.Data.GameData_MapFilters","InitializeLoadedPlayer")]
        public static void MapLoad(GameData_MapFilters self,int a_actorId) {
            if(GameData_MapFilters.__f_m_legacyUpdate(self)&&a_actorId==1)
                MapComponent.SetStates(1,GameData_MapFilters.__f_m_filterStates(self));
        }
        [Restores(MC,"SetStates")]
        public static void MapSetStates(int a_actorId,Dictionary<UID,bool> a_filterStates) {
            if(!MapComponent.Components.TryGet(a_actorId,out var component))return;
            ref var states=ref MapComponent.__f_m_filterStates(ref component);
            bool changed=false;
            if(states==null){states=new Dictionary<UID,bool>();changed=true;}
            foreach(var pair in a_filterStates) {
                if(states.ContainsKey(pair.Key))continue;
                states.Add(pair.Key,pair.Value);changed=true;
            }
            if(changed)component.Commit(true);
        }
        [Restores(W,"InitializeNewPlayer")]
        public static void NewPlayer(WidgetDataType self,int a_actorId) {
            foreach(var def in WidgetDataType.__f_m_startingData(self).DefaultWidgets)
                WidgetComponent.TryAddWidget(a_actorId,def);
            if(PlayerManager.Instance.IsRemotePlayer(a_actorId))
                ServerManager.Instance.UpdatedComps.Add(((long)a_actorId<<32)|40L);
        }
        [Restores("Core.Player.PlayerManager","IsRemotePlayer")]
        public static bool IsRemotePlayer(PlayerManager self,int a_playerId)=>
            self.m_players.TryGetValue(a_playerId,out var player)&&player is PlayerWrapper_Remote;
        [Restores(W,"InitializeLoadedPlayer")]
        public static void LoadedPlayer(WidgetDataType self,int a_actorId) {
            if(!WidgetDataType.__f_m_legacyDataPort(self))return;
            WidgetComponent.DoLegacyPort(a_actorId,WidgetDataType.__f_m_widgets_old(self));
            var oldSeen=WidgetDataType.__f_m_seenWidgets_old(self);
            if(oldSeen!=null&&SeenComponent.Components.TryGet(a_actorId,out var seen)&&seen.BulkAdd(oldSeen))
                seen.Commit(true);
            foreach(var def in WidgetDataType.__f_m_startingData(self).DefaultWidgets)
                WidgetComponent.TryAddWidget(a_actorId,def);
        }
        [Restores(WC,"DoLegacyPort")]
        public static void LegacyWidgets(int a_actorId,List<WidgetDataType.Def> a_widgets) {
            if(!WidgetComponent.Components.TryGet(a_actorId,out var component))return;
            ref var widgets=ref WidgetComponent.__f_m_widgets(ref component);
            if(widgets==null)widgets=new List<WidgetDataType.Def>();
            widgets.AddRange(a_widgets);
            component.Commit(true);
        }
        [Restores(WC,"TryAddWidget")]
        public static void TryAddWidget(int a_actorId,WidgetDataType.Def a_def) {
            if(!WidgetComponent.Components.TryGet(a_actorId,out var component))return;
            if(component.IsWidgetActive(a_def.Data,out _))return;
            if(!WidgetComponent.CanPlace(ref component,a_def))return;
            WidgetComponent.AddOrUpdateWidget(ref component,a_def.Data,a_def.Dock,a_def.Position);
            component.Commit(true);
        }
        [Restores(WC,"IsWidgetActive")]
        public static bool IsWidgetActive(ref WidgetComponent self,WidgetHUDDef a_def,out WidgetDataType.Def a_data) {
            var widgets=WidgetComponent.__f_m_widgets(ref self);
            if(widgets!=null)foreach(var widget in widgets) {
                if(widget.Data==a_def){a_data=widget;return true;}
            }
            a_data=null;return false;
        }
        [Restores(WC,"CanPlace")]
        public static bool CanPlace(ref WidgetComponent a_component,WidgetDataType.Def a_def) {
            int capacity=WidgetDataType.GetDockSize(a_def.Dock);
            if(unchecked(a_def.Data.Size+a_def.Position)>capacity)return false;
            int last=unchecked(a_def.Position-1+a_def.Data.Size);
            for(int i=a_def.Position;i<=last;i=unchecked(i+1))
                if(!a_component.IsFree(a_def.Dock,i,a_def.Data))return false;
            return true;
        }
        [Restores(WC,"IsFree")]
        public static bool IsFree(ref WidgetComponent self,WidgetDataType.EDock a_targetDock,int a_position,WidgetHUDDef a_toIgnore) {
            var widgets=WidgetComponent.__f_m_widgets(ref self);
            if(widgets!=null)foreach(var widget in widgets) {
                if(widget.Dock!=a_targetDock||widget.Data==a_toIgnore)continue;
                int size=widget.Data.Size;
                if(a_position>=widget.Position&&a_position<=unchecked(widget.Position-1+size))return false;
            }
            return true;
        }
        [Restores(WC,"AddOrUpdateWidget")]
        public static void AddOrUpdateWidget(ref WidgetComponent a_component,WidgetHUDDef a_def,WidgetDataType.EDock a_dock,int a_position) {
            ref var widgets=ref WidgetComponent.__f_m_widgets(ref a_component);
            if(widgets==null)widgets=new List<WidgetDataType.Def>();
            for(int i=0;i<widgets.Count;i++) {
                var widget=widgets[i];
                if(widget.Data!=a_def)continue;
                widget.Dock=a_dock;widget.Position=a_position;return;
            }
            widgets.Add(new WidgetDataType.Def{Data=a_def,Dock=a_dock,Position=a_position});
        }
        [Restores(W,"GetDockSize")]
        public static int GetDockSize(WidgetDataType.EDock a_dock) {
            switch(a_dock) {
                case WidgetDataType.EDock.Invalid:return 0;
                case WidgetDataType.EDock.Left:case WidgetDataType.EDock.Right:return 12;
                case WidgetDataType.EDock.TopCentre:case WidgetDataType.EDock.BottomCentre:return 2;
                default:throw new ArgumentOutOfRangeException("a_dock",a_dock,null);
            }
        }
    }
}
