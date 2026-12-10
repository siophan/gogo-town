using System.Collections.Generic;
using Core.Actors;
using Core.UI.Map;
namespace GGT.Recovery.States {
    // Pure map icon selection. Native Filter.FindActorsInternal 0x180770630 walks backwards.
    // Missing actors are removed too; nonmatches remain. Existing result set is never cleared.
    // Native 0x18000B310 is List<int>.RemoveAt (method metadata 0x184D281B8), not swap removal.
    public static class RestoredMapActorScanCodex {
        const string FT="Core.UI.Map.MapFiltersSO/Filter";
        [Restores(FT,"FindActors")]
        public static void Find(MapFiltersSO.Filter self,ref List<int> a_potentialActors,ref HashSet<int> a_value) {
            if(self.ShowIcon||self.ShowIconOffscreen) self.FindActorsInternal(ref a_potentialActors,ref a_value);
        }
        [Restores(FT,"FindActorsInternal")]
        public static void Internal(MapFiltersSO.Filter self,ref List<int> a_potentialActors,ref HashSet<int> a_value) {
            for(int index=a_potentialActors.Count-1;index>=0;index--) {
                int id=a_potentialActors[index];
                if(ActorManager.Instance.m_actors.TryGetValue(id,out var actor)) {
                    if(!self.MatchesInternal(actor)) continue;
                    a_value.Add(id);
                }
                a_potentialActors.RemoveAt(index);
            }
        }
    }
}
