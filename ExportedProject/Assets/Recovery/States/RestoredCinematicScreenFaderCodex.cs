using System;using Core.Cinematics;using Core.UI.Menus.OverlayFX;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCinematicScreenFaderCodex {
 [Restores("Core.Cinematics.CinematicEvent_ScreenFader",".ctor")]
 public static void Init(CinematicEvent_ScreenFader self){self.m_fadeTime=1;self.m_explicitFadeColor=Color.black;}
 [Restores("Core.Cinematics.CinematicEvent_ScreenFader","InternalTriggerEvent")]
 public static bool Trigger(CinematicEvent_ScreenFader self){int kind=(int)self.m_fadeType;switch(kind){case 0:case 1:{var overlay=UIMenu_OverlayFX.Instance;float time=self.m_fadeTime;overlay.m_fadeImage.color=kind==1?Color.black:self.m_explicitFadeColor;var fade=overlay.m_fade;fade.m_inDelayOverride=0;fade.m_inOverride=time;fade.Activate(true);break;}case 2:{var overlay=UIMenu_OverlayFX.Instance;float time=self.m_fadeTime;var fade=overlay.m_fade;fade.m_inOverride=0;fade.m_inDelayOverride=0;fade.Activate(true);fade=overlay.m_fade;fade.m_outOverride=time;fade.m_outDelayOverride=0;fade.Deactivate(true);break;}default:throw new ArgumentOutOfRangeException();}return false;}
 [Restores("Core.Cinematics.CinematicEvent_ScreenFader","Tick")]
 public static bool Tick(CinematicEvent_ScreenFader self,float delta){if(!self.m_isDelayWaiting)return true;int state=(int)UIMenu_OverlayFX.Instance.m_fade.m_active;return state!=2&&state!=3;}
}}
