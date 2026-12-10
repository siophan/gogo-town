using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
    // Native ColourUtils pure HSV transforms. All HSVToRGB calls use hdr:true and produce alpha1.
    // PE constants: 0x184807F40=.5, 0x184807E98=.2, 0x184807FEC=.9,
    // 0x184807EB0=.25, 0x184808090=1.25. Percent and ModAlpha inputs are not clamped.
    public static class RestoredColourMathCodex {
        const string CT="Core.Utils.ColourUtils";
        [Restores(CT,"GetContrastingColour")]
        public static Color Contrast(Color a_colour) {
            Color.RGBToHSV(a_colour,out float h,out float s,out float v);
            return Color.HSVToRGB(h,s,v>.5f?.2f:.9f,true);
        }
        [Restores(CT,"Darken")]
        public static Color Darken(Color a_colour,float a_percent) {
            Color.RGBToHSV(a_colour,out float h,out float s,out float v);
            return Color.HSVToRGB(h,s,v*(1f-a_percent),true);
        }
        [Restores(CT,"Lighten")]
        public static Color Lighten(Color a_colour,float a_percent) {
            Color.RGBToHSV(a_colour,out float h,out float s,out float v);
            return Color.HSVToRGB(h,s,v*(a_percent+1f),true);
        }
        [Restores(CT,"Desaturate")]
        public static Color Desaturate(Color a_colour) {
            Color.RGBToHSV(a_colour,out float h,out _,out float v);
            return Color.HSVToRGB(h,0f,v,true);
        }
        [Restores(CT,"TextColour")]
        public static Color Text(Color a_colour) {
            Color.RGBToHSV(a_colour,out float h,out float s,out float v);
            float scale=v>.25f?.25f:1.25f;
            return Color.HSVToRGB(h,s*scale,v*scale,true);
        }
        [Restores(CT,"ModAlpha")]
        public static Color Alpha(Color a_categoryColour,float a_alpha) {a_categoryColour.a=a_alpha;return a_categoryColour;}
        [Restores(CT,"FromSeed")]
        public static Color Seed(int a_seed)=>ColourUtils.GetRandomHSVColour(a_seed,0f,1f,.5f,.5f,.5f,.5f);
    }
}
