using Core.Actors;
using Core.UI.Map.IconFilters;
namespace GGT.Recovery.States {
    // Pure map classification. Native ActorTypeFilter+0x78 is allowed ActorType[];
    // ComponentFilter+0x78 is TypeRef[] whose resolved types must ALL be in actor+0x70.
    // Null/empty actor-type allowlist rejects; null/empty component requirements accepts.
    // Native compares ActorType assets using UnityEngine.Object equality, including destroyed assets.
    public static class RestoredMapClassificationCodex {
        [Restores("Core.UI.Map.IconFilters.ActorTypeFilter","MatchesInternal")]
        public static bool ActorTypeMatches(ActorTypeFilter self,Actor a_actor) {
            if(self.m_actors==null||self.m_actors.Length==0) return false;
            for(int i=0;i<self.m_actors.Length;i++)
                if(self.m_actors[i]==a_actor.ActorType) return true;
            return false;
        }
        [Restores("Core.UI.Map.IconFilters.ComponentFilter","MatchesInternal")]
        public static bool ComponentMatches(ComponentFilter self,Actor a_actor) {
            var types=self.m_types;
            if(types==null||types.Length==0) return true;
            foreach(var item in types) {
                var type=item.Type;
                if(!a_actor.ComponentTypes.Contains(type)) return false;
            }
            return true;
        }
    }
}
