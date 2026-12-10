using Core.Actors;
using Core.Actors.Types;
using Core.GameData.Data;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredMapActorColourLookupCodex {
        // Native MapFiltersSO.TryGetActorColour: Prop-only, first matching active Actor filter.
        // Failed collection lookup zeros color, but retains zone classification independently.
        [Restores("Core.UI.Map.MapFiltersSO","TryGetActorColour")]
        public static bool ActorColour(MapFiltersSO self,int a_playerId,int a_actor,out Color a_color,out bool a_isZone) {
            a_color=default;a_isZone=false;
            if(!ActorManager.Instance.m_actors.TryGetValue(a_actor,out var actor)) return false;
            if(!(actor.ActorType is PropActorType)) return false;
            a_isZone=actor.ActorType is ZonedPropActorType;
            foreach(var filter in self.m_filters) {
                if(!filter.ShowMap||!GameData_MapFilters.IsActive(a_playerId,filter)||filter.MapFilterType!=MapFiltersSO.Filter.EMapFilterType.Actor) continue;
                if(filter.TryGetMapColour(actor,out a_color)) return true;
            }
            a_color=default;
            return false;
        }
    }
}
