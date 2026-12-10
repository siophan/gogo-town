using System;using Core.UI.Alignment;using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.Widgets;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDItemCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDItem";
 [Restores(T,"get_Def")]public static GameData_WidgetData.Def Def(UIV_WidgetHUDItem self)=>self.m_def;
 [Restores(T,"get_Data")]public static WidgetHUDDef Data(UIV_WidgetHUDItem self)=>self.m_def.Data;
 [Restores(T,"Set")]public static void Set(UIV_WidgetHUDItem self,UIV_WidgetHUDBase owner,GameData_WidgetData.Def def){
  self.m_base=owner;self.m_def=def;
  if(self.m_leftContainer)self.m_leftContainer.SetActive((int)def.Dock==1);
  if(self.m_rightContainer)self.m_rightContainer.SetActive((int)def.Dock==4);
  if(self.m_centreContainer)self.m_centreContainer.SetActive((int)def.Dock==2||(int)def.Dock==3);
  foreach(var go in self.m_alignables){if(!go.TryGetComponent<IAlignable>(out var alignable))return;var vertical=IAlignable.EVertical.Middle;if(def.Position==0)vertical=IAlignable.EVertical.Top;else if(unchecked(def.Data.Size+def.Position)>=owner.ContainerDivisions)vertical=IAlignable.EVertical.Bottom;if(self.m_useTopOrBottomInsteadOfMiddle&&vertical==IAlignable.EVertical.Middle)vertical=IAlignable.EVertical.Top;switch((int)def.Dock){case 0:break;case 1:alignable.Align(IAlignable.EHorizontal.Left,vertical);break;case 2:alignable.Align(IAlignable.EHorizontal.Centre,IAlignable.EVertical.Top);break;case 3:alignable.Align(IAlignable.EHorizontal.Centre,IAlignable.EVertical.Bottom);break;case 4:alignable.Align(IAlignable.EHorizontal.Right,vertical);break;default:throw new ArgumentOutOfRangeException();}}
  foreach(var rect in self.m_anchorsToSet){switch((int)def.Dock){case 0:break;case 1:rect.pivot=new Vector2(0,rect.pivot.y);rect.anchorMin=new Vector2(0,rect.anchorMin.y);rect.anchorMax=new Vector2(0,rect.anchorMax.y);break;case 2:rect.pivot=new Vector2(.5f,1);rect.anchorMin=new Vector2(.5f,1);rect.anchorMax=new Vector2(.5f,1);break;case 3:rect.pivot=new Vector2(.5f,0);rect.anchorMin=new Vector2(.5f,0);rect.anchorMax=new Vector2(.5f,0);break;case 4:rect.pivot=new Vector2(1,rect.pivot.y);rect.anchorMin=new Vector2(1,rect.anchorMin.y);rect.anchorMax=new Vector2(1,rect.anchorMax.y);break;default:throw new ArgumentOutOfRangeException();}}
  self.OnDataSetInternal();
 }
}}
