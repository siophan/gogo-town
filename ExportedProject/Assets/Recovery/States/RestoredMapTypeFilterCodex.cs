using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Tools.Extensions;
using Core.UI.Map.IconFilters;
namespace GGT.Recovery.States {
    // Native TypeFilter.Excludes / MatchesInternal. Both caches retain answers across edits;
    // empty config arrays bypass cache. Null actor/exclude list/type/TypeRef keep native failures.
    public static class RestoredMapTypeFilterCodex {
        const string FT="Core.UI.Map.IconFilters.TypeFilter";
        [Restores(FT,"Excludes")]
        public static bool Excludes(TypeFilter self,Type a_type) {
            if(self.m_excluding==null||self.m_excluding.Length==0) return false;
            if(self.m_excludeCache==null) self.m_excludeCache=new Dictionary<Type,bool>();
            if(self.m_excludeCache.TryGetValue(a_type,out bool result)) return result;
            foreach(var item in self.m_excluding)
                if(a_type.InheritsFrom(item.Type)) {result=true;break;}
            self.m_excludeCache[a_type]=result;
            return result;
        }
        [Restores(FT,"MatchesInternal")]
        public static bool Matches(TypeFilter self,Actor a_actor) {
            // Native reads actor.ActorType before dereferencing the serialized exclude list.
            var actorType=a_actor.ActorType;
            if(self.m_excludeActorTypes.Contains(actorType)) return false;
            var type=actorType.GetType();
            if(self.Excludes(type)) return false;
            if(self.m_types==null||self.m_types.Length==0) return false;
            if(self.m_typeMatchCache==null) self.m_typeMatchCache=new Dictionary<Type,bool>();
            if(self.m_typeMatchCache.TryGetValue(type,out bool result)) return result;
            foreach(var item in self.m_types)
                if(type.InheritsFrom(item.Type)) {result=true;break;}
            self.m_typeMatchCache[type]=result;
            return result;
        }
    }
}
