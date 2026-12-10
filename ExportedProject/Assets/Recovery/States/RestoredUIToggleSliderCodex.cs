using Core.UI.Visuals.Buttons;using Core.Utils;using DG.Tweening;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIToggleSliderCodex {
 const string T="Core.UI.Visuals.Buttons.UIV_ToggleSliderButton";
 [Restores(T,".ctor")]public static void Init(UIV_ToggleSliderButton self){self.OnToggleChanged=new Callback<UIV_ToggleSliderButton>();}
 [Restores(T,"CreateInternal")]public static void Create(UIV_ToggleSliderButton self){self.__base_CreateInternal();self.SetToggle(self.IsOn,false);}
 [Restores(T,"OnReturnToPoolInternal")]public static void Return(UIV_ToggleSliderButton self){self.__base_OnReturnToPoolInternal();self.OnToggleChanged.Clear();}
 [Restores(T,"INPUT_OnSubmitInternal")]public static void Submit(UIV_ToggleSliderButton self){self.SetToggle(!self.IsOn,true);}
 [Restores(T,"SetToggle")]public static void Set(UIV_ToggleSliderButton self,bool on,bool trigger){self.IsOn=on;if(trigger){self.m_onLabel.DOFade(on?1f:0f,.3f);self.m_offLabel.DOFade(self.IsOn?0f:1f,.3f);Color colour;if(!(self.IsOn?self.m_onColour:self.m_offColour).TryGetValue(out colour))colour=Color.white;self.m_tintedImage.DOColor(colour,.3f);self.m_slider.DOAnchorPosX(self.IsOn?self.m_sliderContainer.rect.width-self.m_slider.rect.width:0f,.3f,false);self.OnToggleChanged?.Invoke(self);}else{self.m_onLabel.alpha=on?1f:0f;self.m_offLabel.alpha=self.IsOn?0f:1f;Color colour;if(!(self.IsOn?self.m_onColour:self.m_offColour).TryGetValue(out colour))colour=Color.white;self.m_tintedImage.color=colour;self.m_slider.anchoredPosition=new Vector2(self.IsOn?self.m_sliderContainer.rect.width-self.m_slider.rect.width:0f,0f);}}
}}
