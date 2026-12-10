using Core.Actors;
using Core.Actors.Types;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
    // Filter native UI dispatch, not actor scanning or NPC behavior. ShowIcon/ShowIconOffscreen
    // gate virtual classification. Actor map query rejects ItemActorType, EmitActorType and tag7
    // before virtual color selection. The base internal query writes color BEFORE classifying.
    public static class RestoredMapFilterDispatchCodex {
        const string FT="Core.UI.Map.MapFiltersSO/Filter";
        [Restores(FT,"Matches")]
        public static bool Matches(MapFiltersSO.Filter self,bool a_isInRect,Actor a_actor)=>
            (a_isInRect?self.ShowIcon:self.ShowIconOffscreen)&&self.MatchesInternal(a_actor);
        [Restores(FT,"TryGetMapColourInternal")]
        public static bool Internal(MapFiltersSO.Filter self,Actor a_actor,out Color a_colour) {
            a_colour=self.GetMapColourForBufferWrite(a_actor.Id);
            return self.MatchesInternal(a_actor);
        }
        [Restores(FT,"TryGetMapColour")]
        public static bool ActorColour(MapFiltersSO.Filter self,Actor a_actor,out Color a_colour) {
            a_colour=default;
            if(!self.ShowMap) return false;
            var type=a_actor.ActorType;
            // Force the same null-ActorType failure before the native type checks.
            if(ReferenceEquals(type,null)) throw new System.NullReferenceException();
            if(type is ItemActorType || type is EmitActorType || type.Is(EActorTag.Vegetation)) return false;
            return self.TryGetMapColourInternal(a_actor,out a_colour);
        }
    }
}
