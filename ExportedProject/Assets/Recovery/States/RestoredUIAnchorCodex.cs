using System;
using Core.Common;
using Core.UI.Components;
using UnityEngine;
using UnityEngine.UI;
using A=Core.UI.Components.UIC_AnchorToTransform;
namespace GGT.Recovery.States {
 public static class RestoredUIAnchorCodex {
  const string T="Core.UI.Components.UIC_AnchorToTransform";
  [Restores(T+"/HorizontalAnchor","get_Target")]
  public static RectTransform HorizontalTarget(ref A.HorizontalAnchor self)=>self.TargetTransform;
  [Restores(T+"/VerticalAnchor","get_Target")]
  public static RectTransform VerticalTarget(ref A.VerticalAnchor self)=>self.TargetTransform;
  [Restores(T+"/HorizontalAnchor","get_AnchorPos")]
  public static float HorizontalPosition(ref A.HorizontalAnchor self){switch(self.TargetSide){case A.EHorizontalSide.Left:return self.TargetTransform.anchorMin.x;case A.EHorizontalSide.Right:return self.TargetTransform.anchorMax.x;default:throw new ArgumentOutOfRangeException();}}
  [Restores(T+"/VerticalAnchor","get_AnchorPos")]
  public static float VerticalPosition(ref A.VerticalAnchor self){switch(self.TargetSide){case A.EVerticalSide.Top:return self.TargetTransform.anchorMin.y;case A.EVerticalSide.Bottom:return self.TargetTransform.anchorMax.y;default:throw new ArgumentOutOfRangeException();}}
  [Restores(T,"OnEnableInternal")]
  public static void Enable(A self){if(self.m_activateOnEnable)self.Activate(true);self.SetDirty();}
  [Restores(T,"OnDisableInternal")]
  public static void Disable(A self){if(self.m_deactivateOnDisable)self.Deactivate(true);LayoutRebuilder.MarkLayoutForRebuild(self.RectTransform);}
  [Restores(T,"Update")]
  public static void Update(A self){if(!Application.isPlaying)self.SetDirty();}
  [Restores(T,"SetDirty")]
  public static void Dirty(A self){if(self.LeftAnchor.Override)self.Process(A.ESide.Left,OverrideValue<A.HorizontalAnchor>.__f_m_value(ref self.LeftAnchor));if(self.RightAnchor.Override)self.Process(A.ESide.Right,OverrideValue<A.HorizontalAnchor>.__f_m_value(ref self.RightAnchor));if(self.TopAnchor.Override)self.Process(A.ESide.Top,OverrideValue<A.VerticalAnchor>.__f_m_value(ref self.TopAnchor));if(self.BottomAnchor.Override)self.Process(A.ESide.Bottom,OverrideValue<A.VerticalAnchor>.__f_m_value(ref self.BottomAnchor));}
  [Restores(T,"Process")]
  public static void Process(A self,A.ESide a_side,A.IAnchor a_anchor){if(!a_anchor.Target)return;var min=self.RectTransform.anchorMin;var max=self.RectTransform.anchorMax;switch(a_side){case A.ESide.Left:min.x=a_anchor.AnchorPos;break;case A.ESide.Right:max.x=a_anchor.AnchorPos;break;case A.ESide.Top:min.y=a_anchor.AnchorPos;break;case A.ESide.Bottom:max.y=a_anchor.AnchorPos;break;default:throw new ArgumentOutOfRangeException("a_side",a_side,null);}self.RectTransform.anchorMin=min;self.RectTransform.anchorMax=max;}
 }
}
