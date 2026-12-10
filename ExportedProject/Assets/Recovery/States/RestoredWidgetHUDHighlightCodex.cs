using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.Widgets;using DG.Tweening;using UnityEngine;using UnityEngine.UI;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDHighlightCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor_Highlight";
 [Restores(T,"get_Selectable")]public static Selectable Selectable(UIV_WidgetHUDEditor_Highlight self)=>self.GetComponent<Selectable>();
 [Restores(T,"Clear")]public static void Clear(UIV_WidgetHUDEditor_Highlight self){self.m_backgroundImage.color=self.m_defaultColour;self.IsValid=false;if((int)self.Dock!=0)self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,self.WidgetHeight);self.m_scaleContainer.DOSizeDelta(new Vector2(-10,-10),.3f,false);}
 [Restores(T,"CanPlace")]public static void CanPlace(UIV_WidgetHUDEditor_Highlight self,bool allowed,int size){self.m_backgroundImage.color=allowed?self.m_validColour:self.m_invalidColour;if((int)self.Dock!=0)self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size*self.WidgetHeight);self.IsValid=allowed;self.m_scaleContainer.DOSizeDelta(new Vector2(10,10),.3f,false);}
 [Restores(T,"SetInventory")]public static void Inventory(UIV_WidgetHUDEditor_Highlight self){self.Clear();self.Index=-1;self.Dock=GameData_WidgetData.EDock.Invalid;}
 [Restores(T,"Set")]public static void Set(UIV_WidgetHUDEditor_Highlight self,GameData_WidgetData.EDock dock,int index){self.Clear();var scale=self.m_scaleContainer;self.Dock=dock;self.Index=index;scale.sizeDelta=new Vector2(-10,-10);}
 [Restores(T,"OnReturnToPoolInternal")]public static void Return(UIV_WidgetHUDEditor_Highlight self){self.__base_OnReturnToPoolInternal();self.m_scaleContainer.DOKill(false);self.m_scaleContainer.sizeDelta=new Vector2(-10,-10);}
 [Restores(T,"Hover")]public static void Hover(UIV_WidgetHUDEditor_Highlight self,bool hover)=>self.m_scaleContainer.DOSizeDelta(hover?new Vector2(10,10):new Vector2(-10,-10),.3f,false);
}}
