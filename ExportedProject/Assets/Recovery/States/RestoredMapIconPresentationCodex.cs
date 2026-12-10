using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
    // Native UI icon presentation leaves only. Sprite loader/network/zoom transitions are separate.
    public static class RestoredMapIconPresentationCodex {
        const string IT="Core.UI.Map.UIV_MapIcon";
        [Restores(IT,"get_Filter")] public static MapFiltersSO.Filter Filter(UIV_MapIcon self)=>self.m_filter;
        [Restores(IT,"get_DefaultSprite")]
        public static Sprite DefaultSprite(UIV_MapIcon self)=>self.m_defaultSprite?self.m_defaultSprite:self.m_colourImages[0].sprite;
        [Restores(IT,"Init")]
        public static void Init(UIV_MapIcon self) {
            self.m_offscreenCanvas=self.m_offscreenContainer.GetComponent<CanvasGroup>();
            self.m_targetCanvas=self.m_targetContainer.GetComponent<CanvasGroup>();
            self.m_initalised=true;
        }
        [Restores(IT,"EVENT_OnSpriteLoaded")]
        public static void SpriteLoaded(UIV_MapIcon self,Sprite a_obj) {
            self.m_spriteImage.enabled=true;
            self.m_spriteImage.sprite=a_obj;
        }
        [Restores(IT,"SetColour")]
        public static void Colour(UIV_MapIcon self,Color a_colour) {
            foreach(var graphic in self.m_colourImages) graphic.color=a_colour;
        }
        [Restores(IT,"WouldBeHiddenInFixedScale")]
        public static bool Hidden(float a_zoomPercent,MapFiltersSO.Filter a_filter)=>
            (int)a_filter.DistanceAbstraction==2&&a_zoomPercent<=.2f;
    }
}
