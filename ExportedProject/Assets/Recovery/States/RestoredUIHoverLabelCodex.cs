using Core.Localization;using Core.UI.Visuals;using DG.Tweening;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIHoverLabelCodex {
 const string T="Core.UI.Visuals.UIV_HoverLabel";
 [Restores(T,"Show")]public static void Show(UIV_HoverLabel self,LocalizedString text,RectTransform target,Vector2 offset){if(self.m_currentTarget==target&&self.m_text.Equals(text))return;self.m_visibilityContainer.alpha=1f;self.m_currentTarget=target;self.m_currentOffset=offset;self.m_text=text;self.Set(text);self.SetPosition();self.Animate();}
 [Restores(T,"Hide")]public static void Hide(UIV_HoverLabel self){self.m_currentTarget=null;self.m_visibilityContainer.alpha=0f;}
 [Restores(T,"TryHide")]public static void TryHide(UIV_HoverLabel self,RectTransform target){if(self.m_currentTarget==target)self.Hide();}
 [Restores(T,"SetPosition")]public static void Position(UIV_HoverLabel self){if(self.m_currentTarget)self.RectTransform.position=self.m_currentTarget.position+(Vector3)self.m_currentOffset;}
 [Restores(T,"Animate")]public static void Animate(UIV_HoverLabel self){self.RectTransform.DOComplete(false);var p=self.m_currentTarget.position+(Vector3)self.m_currentOffset;self.RectTransform.position=p-new Vector3(0f,10f,0f);self.RectTransform.localScale=new Vector3(.95f,.95f,.95f);self.RectTransform.DOMoveY(p.y,.3f,false).SetEase((Ease)27);self.RectTransform.DOScale(Vector3.one,.3f).SetEase((Ease)27);}
 [Restores(T,"DoLateUpdateInternal")]public static void Late(UIV_HoverLabel self,float delta){self.SetPosition();}
}}
