using UnityEngine;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUIScrollUpdateCodex {
 const string T="Core.UI.Components.UIC_ScrollToSelection";
 [Restores(T,"TryControllerScroll")]
 public static void Controller(UIC_ScrollToSelection self){
  var actions=self.OwnerPlayer.m_actions;
  if(self.m_cachedControllerScroll==null){var asset=self.OwnerPlayer.PlayerInput.actions;var action=DWC_Input.__f_m_UI_ControllerScroll(actions.InputActions);self.m_cachedControllerScroll=asset.FindAction(action.id);}
  Vector2 delta=self.m_cachedControllerScroll.ReadValue<Vector2>();
  if(!Mathf.Approximately(delta.sqrMagnitude,0f))self.Scroll(delta*self.m_rightStickScrollModifier);
 }
 [Restores(T,"DoUpdateInternal")]
 public static void Update(UIC_ScrollToSelection self,float a_deltaTime){
  if(self.m_enableRightStickScroll)self.TryControllerScroll();
  if(self.m_currentTarget){
   if(self.m_scrolling){self.m_scrollTime+=a_deltaTime;var scroll=self.ScrollRect;if(self.m_scrollTime>=self.m_scrollDuration){scroll.content.anchoredPosition=self.m_scrollTarget;self.m_scrolling=false;}else{var content=scroll.content;Vector2 start=content.anchoredPosition,target=self.m_scrollTarget;float factor=self.m_scrollCurve.Evaluate(self.m_scrollTime);content.anchoredPosition=Vector2.Lerp(start,target,factor);}}
   else if(self.m_pendingScroll&&self.ScrollRect.content.rect.height>1f){self.m_pendingScrollWaitTime--;if(self.m_pendingScrollWaitTime<=0){self.ScrollToItem(self.m_currentTarget.gameObject,false,false);self.m_pendingScroll=false;}}
  }
  self.m_justBecameActive=false;
 }
}}
