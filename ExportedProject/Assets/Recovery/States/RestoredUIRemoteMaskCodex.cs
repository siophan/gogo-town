using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using Core.UI.Components;
namespace GGT.Recovery.States {
public static class RestoredUIRemoteMaskCodex {
 const string T="Core.UI.Components.UIC_RemoteMask";
 [Restores(T,"IsRaycastLocationValid")]
 public static bool Raycast(UIC_RemoteMask self,Vector2 sp,Camera eventCamera){return !self.isActiveAndEnabled || RectTransformUtility.RectangleContainsScreenPoint(self.rectTransform,sp,eventCamera);}
 [Restores(T,"OnDisable")]
 public static void Disable(UIC_RemoteMask self){
  self.__base_OnDisable();
  if(self.graphic){self.graphic.SetMaterialDirty();self.graphic.canvasRenderer.hasPopInstruction=false;self.graphic.canvasRenderer.popMaterialCount=0;if(self.graphic is MaskableGraphic && ((MaskableGraphic)self.graphic).isMaskingGraphic)((MaskableGraphic)self.graphic).isMaskingGraphic=false;}
  StencilMaterial.Remove(self.m_maskMaterial);self.m_maskMaterial=null;
  StencilMaterial.Remove(self.m_unmaskMaterial);self.m_unmaskMaterial=null;
  MaskUtilities.NotifyStencilStateChanged(self);
 }
 [Restores(T,"GetModifiedMaterial")]
 public static Material Material(UIC_RemoteMask self,Material baseMaterial){
  if(!self.m_target || !self.MaskEnabled())return baseMaterial;
  var root=MaskUtilities.FindRootSortOverrideCanvas(self.m_target);
  int depth=MaskUtilities.GetStencilDepth(self.m_target,root);
  if(depth>=8)return baseMaterial;
  int bit=1<<depth;
  Material mask,unmask;
  var color=self.m_show?ColorWriteMask.All:0;
  if(bit==1){
   mask=StencilMaterial.Add(baseMaterial,1,StencilOp.Replace,CompareFunction.Always,color);
   StencilMaterial.Remove(self.m_maskMaterial);self.m_maskMaterial=mask;
   unmask=StencilMaterial.Add(baseMaterial,1,StencilOp.Zero,CompareFunction.Always,0);
  }else{
   mask=StencilMaterial.Add(baseMaterial,(bit-1)|bit,StencilOp.Replace,CompareFunction.Equal,color,bit-1,(bit-1)|bit);
   StencilMaterial.Remove(self.m_maskMaterial);self.m_maskMaterial=mask;
   self.graphic.canvasRenderer.hasPopInstruction=true;
   unmask=StencilMaterial.Add(baseMaterial,bit-1,StencilOp.Replace,CompareFunction.Equal,0,bit-1,(bit-1)|bit);
  }
  StencilMaterial.Remove(self.m_unmaskMaterial);self.m_unmaskMaterial=unmask;
  self.graphic.canvasRenderer.popMaterialCount=1;
  self.graphic.canvasRenderer.SetPopMaterial(self.m_unmaskMaterial,0);
  return self.m_maskMaterial;
 }
}}
