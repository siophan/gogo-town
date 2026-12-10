using Core.Actors;
using Core.Player;
using Core.UI.Map.IconFilters;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
    // PlayerFilter.GetIconColour 0x18077D530: positive target indexes BaseColour at id-1;
    // overflow uses a NEW seeded Rando (not global/transitory), nonpositive targets use base icon rule.
    // ColourUtils.GetRandomColour(int,float,float) 0x180B8F950 inlines three NextFloat steps.
    // PE constants 0x184808048=1f and 0x184807E40=2^-31 confirmed from GameAssembly.dll.
    public static class RestoredPlayerMapColourCodex {
        const string PT="Core.UI.Map.IconFilters.PlayerFilter";
        [Restores(PT,"MatchesInternal")]
        public static bool Matches(PlayerFilter self,Actor a_actor) {
            int id=a_actor.Id;
            return id>=1 && id<=4;
        }
        [Restores(PT,"GetIconColour")]
        public static Color Icon(PlayerFilter self,int a_target) {
            if(a_target<=0) return self.__base_GetIconColour(a_target);
            var colours=PlayerManager.Instance.m_playerColourData.Colours;
            int index=a_target-1;
            return index<colours.Length?colours[index].BaseColour:ColourUtils.GetRandomColour(index,0f,1f);
        }
        [Restores("Core.Utils.ColourUtils","GetRandomColour")]
        public static Color SeededColour(int a_hash,float a_min,float a_max) {
            var random=new Rando(a_hash);
            return new Color(random.NextFloat(a_min,a_max),random.NextFloat(a_min,a_max),random.NextFloat(a_min,a_max),1f);
        }
    }
}
