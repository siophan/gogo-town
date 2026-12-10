using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredSeededColoursCodex {
        // Native 0x180B8FA90 uses a fresh seeded Rando and HSVToRGB(..., hdr:true).
        // RandomFromUID0x180B8FC00 hashes both 64-bit halves; null/wrong length hashes0.
        // PE constants: 0x184807F40=.5f, 0x184807F60=.6f, 0x184807F8C=.7f.
        [Restores("Core.Utils.ColourUtils","GetRandomHSVColour")]
        public static Color HSV(int a_hash,float a_Hmin,float a_Hmax,float a_Smin,float a_Smax,float a_Vmin,float a_Vmax) {
            var random=new Rando(a_hash);
            return Color.HSVToRGB(random.NextFloat(a_Hmin,a_Hmax),random.NextFloat(a_Smin,a_Smax),random.NextFloat(a_Vmin,a_Vmax),true);
        }
        [Restores("Core.Utils.ColourUtils","RandomFromUID")]
        public static Color UIDColour(UID a_uid)=>ColourUtils.GetRandomHSVColour(a_uid.GetHashCode(),0f,1f,.5f,.5f,.6f,.7f);
    }
}
