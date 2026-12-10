using Core.UI.Menus.Splash;using Core.UI.Visuals;using DG.Tweening;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUILoadSpinnerCodex {
 [Restores("Core.UI.Menus.Splash.UILoadSpinner","OnEnable")]public static void Enable(UILoadSpinner self){self.m_angle=0;self.m_group.alpha=0;var fade = self.m_group.DOFade(1f,.5f);
#if UNITY_EDITOR
     // An offline exit can destroy the loading screen while the spinner is still fading in.
     fade.SetLink(self.gameObject, LinkBehaviour.KillOnDestroy);
#endif
}
 [Restores("Core.UI.Menus.Splash.UILoadSpinner","OnDisable")]public static void Disable(UILoadSpinner self){self.m_angle=0;self.m_group.alpha=0;}
 [Restores("Core.UI.Menus.Splash.UILoadSpinner","Update")]public static void Update(UILoadSpinner self){self.m_angle+=Time.unscaledDeltaTime*self.m_rotateRate;self.m_rotationPivot.localRotation=Quaternion.Euler(0,0,self.m_angle);}
 [Restores("Core.UI.Visuals.UIV_Progress","Set")]public static void Progress(UIV_Progress self,float a_value){self.m_fillImage.fillAmount=a_value;}
}}
