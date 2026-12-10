using System.Collections.Generic;
using Core.Common;
using Core.GameData.Data;
using Core.Player;
using Core.UI.Map;
using Core.Utils;
using MC=Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component;
namespace GGT.Recovery.States {
    // Native GameData_MapFilters / MapFilterDataModule.Component / MapFiltersSO / Filter.
    // Lookup fallback uses the ACTIVE collection's canonical filter StartingState; Toggle
    // instead falls back to the provided filter's StartingState, then commits before notifying.
    // Shared UIDCollectionBase.TryGetValue is restored independently and reused here.
    public static class RestoredMapFilterQueriesCodex {
        const string GD="Core.GameData.Data.GameData_MapFilters";
        const string CT="Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component";
        [Restores(GD,"IsActive")]
        public static bool IsActive(int a_playerId,MapFiltersSO.Filter a_filter) {
            var active=GameData_MapFilters.ActiveFilters;
            return active==null?a_filter.StartingState:active.GetFilterState(a_playerId,a_filter);
        }
        [Restores(GD,"GetFilterState")]
        public static bool GetFilterState(GameData_MapFilters self,int a_actorId,MapFiltersSO.Filter a_filter) {
            if(MC.Components.TryGet(a_actorId,out var component)) {
                var states=component.FilterStates;
                if(states!=null&&states.TryGetValue(a_filter.ID,out bool state))return state;
            }
            var collection=GameData_MapFilters.Filters;
            UID id=a_filter.ID;
            return collection.TryGetValue(id,out var found)&&found.StartingState;
        }
        [Restores(CT,"SetState")]
        public static void SetState(int a_actorId,UID a_filter,bool a_value) {
            if(!MC.Components.TryGet(a_actorId,out var component))return;
            ref var states=ref MC.__f_m_filterStates(ref component);
            if(states==null)states=new Dictionary<UID,bool>();
            states[a_filter]=a_value;
            component.Commit(true);
        }
        [Restores(CT,"ToggleFilterState")]
        public static void Toggle(int a_actorId,MapFiltersSO.Filter a_filter) {
            if(!MC.Components.TryGet(a_actorId,out var component))return;
            ref var states=ref MC.__f_m_filterStates(ref component);
            if(states==null)states=new Dictionary<UID,bool>();
            bool value=states.TryGetValue(a_filter.ID,out bool previous)?previous:a_filter.StartingState;
            value=!value;
            states[a_filter.ID]=value;
            component.Commit(true);
            if(PlayerManager.Instance.TryGetActorIdToLocalWrapper(a_actorId,out var wrapper))
                GameData_MapFilters.OnFilterChanged?.Invoke(wrapper.LocalId,a_filter,value);
        }
        [Restores("Core.UI.Map.MapFiltersSO","get_NumItems")]
        public static int NumItems(MapFiltersSO self)=>self.m_filters.Count;
        [Restores("Core.UI.Map.MapFiltersSO","GetItemAt")]
        public static IUIDCollectionData GetItemAt(MapFiltersSO self,int a_index)=>self.m_filters[a_index];
        [Restores("Core.UI.Map.MapFiltersSO/Filter","get_ID")]
        public static UID FilterID(MapFiltersSO.Filter self)=>self.m_uid;
    }
}
