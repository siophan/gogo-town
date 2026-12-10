using Core.Actors;
using Core.Transitions.Subways;
using Core.UI.Map;
using UnityEngine;
using CC=Core.Actors.Modules.ColourModule.Component;
namespace GGT.Recovery.States {
    // Native MapFiltersSO.Filter color display methods; actor matching/selection is excluded.
    // ColourModule.Source.Colour(+0x20) wins; absent component may fall back to an actor's
    // SubwayModule.LineDef.Colour(+0x38). Buffer alpha stores visual-mask value; UI keeps alpha.
    public static class RestoredMapFilterColoursCodex {
        const string FT="Core.UI.Map.MapFiltersSO/Filter";
        [Restores(FT,"TryGetColourOverride")]
        public static bool TryOverride(MapFiltersSO.Filter self,int a_targetId,out Color a_colour) {
            if(CC.Components.TryGet(a_targetId,out var component)) {
                a_colour=component.Source.Colour;
                return true;
            }
            if(ActorManager.Instance.m_actors.TryGetValue(a_targetId,out var actor)) {
                var subway=actor.ActorType.GetModule<SubwayModule>();
                if(subway!=null&&subway.LineDef) {
                    a_colour=subway.LineDef.Colour;
                    return true;
                }
            }
            a_colour=default;
            return false;
        }
        [Restores(FT,"GetMapColour")]
        public static Color MapColour(MapFiltersSO.Filter self,int a_target)=>
            self.TryUseColorModuleForMapColour&&self.TryGetColourOverride(a_target,out var colour)?colour:self.m_mapColour;
        [Restores(FT,"GetIconColour")]
        public static Color IconColour(MapFiltersSO.Filter self,int a_target)=>
            self.TryUseColorModuleForIconColour&&self.TryGetColourOverride(a_target,out var colour)?colour:self.m_iconColour;
        [Restores(FT,"GetMapColourForBufferWrite")]
        public static Color BufferColour(MapFiltersSO.Filter self,int a_actorId) {
            Color colour=self.GetMapColour(a_actorId);
            colour.a=self.VisTypeToBitMask(self.VisualType);
            return colour;
        }
        [Restores(FT,"GetMapColourForUI")]
        public static Color UIColor(MapFiltersSO.Filter self,int a_actorId)=>self.GetMapColour(a_actorId);
    }
}
