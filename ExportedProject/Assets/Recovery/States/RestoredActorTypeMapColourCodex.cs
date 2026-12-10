using Core.Actors;
using Core.Actors.Modules;
using Core.UI.Map.IconFilters;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredActorTypeMapColourCodex {
        // Native 0x18077CF90. Initial buffer color is written even if MatchesInternal rejects.
        // A matching actor's ColourModule overrides the ENTIRE color, including its original alpha.
        // HasModule<ColourModule> metadata 0x184D27D60 is inlined GetModule call 0x180FF0D50.
        [Restores("Core.UI.Map.IconFilters.ActorTypeFilter","TryGetMapColourInternal")]
        public static bool Colour(ActorTypeFilter self,Actor a_actor,out Color a_colour) {
            a_colour=self.GetMapColourForBufferWrite(a_actor.Id);
            if(!self.MatchesInternal(a_actor)) return false;
            var module=a_actor.ActorType.GetModule<ColourModule>();
            if(module!=null) a_colour=module.Colour;
            return true;
        }
    }
}
