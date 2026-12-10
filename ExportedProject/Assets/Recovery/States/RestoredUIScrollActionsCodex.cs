using UnityEngine;using UnityEngine.UI;using UnityEngine.EventSystems;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUIScrollActionsCodex {
 const string T="Core.UI.Components.UIC_ScrollToSelection";
 [Restores(T,".ctor")]
 public static void Construct(UIC_ScrollToSelection self){self.m_autoScroll=true;self.m_scrollDuration=.1f;self.m_scrollCurve=AnimationCurve.EaseInOut(0f,0f,1f,1f);self.m_rightStickScrollModifier=1f;}
 [Restores(T,"Awake")]
 public static void Awake(UIC_ScrollToSelection self)=>self.ScrollRect=self.GetComponent<ScrollRect>();
 [Restores(T,"Scroll")]
 public static void Scroll(UIC_ScrollToSelection self,Vector2 a_scrollDelta){if(self.m_scrolling||self.m_pendingScroll)return;var data=new PointerEventData(null);data.scrollDelta=a_scrollDelta;self.ScrollRect.OnScroll(data);}
 [Restores(T,"ScrollToItem")]
 public static void ToItem(UIC_ScrollToSelection self,GameObject a_obj,bool a_snap,bool a_scrollToTop){
  self.m_currentTarget=a_obj.transform as RectTransform;Vector2 target;bool change=a_scrollToTop?UIC_ScrollToSelection.ScrollToItemTop(self.m_direction,a_obj,self.ScrollRect,out target):UIC_ScrollToSelection.ScrollToItem(self.m_direction,a_obj,self.ScrollRect,out target);
  if(change){if(!a_snap){self.m_scrollTarget=target;self.m_scrolling=true;self.m_scrollTime=0f;return;}self.ScrollRect.content.anchoredPosition=target;}
  self.m_scrolling=false;
 }
}}
