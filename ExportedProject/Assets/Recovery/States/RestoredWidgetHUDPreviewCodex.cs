using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.Utils;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.UI;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDPreviewCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor_Preview";
 [Restores(T,".ctor")]public static void Init(UIV_WidgetHUDEditor_Preview self){self.OnStartDrag=new Callback<UIV_WidgetHUDEditor_Preview,Vector2>();self.OnStopDrag=new Callback<UIV_WidgetHUDEditor_Preview>();self.OnSubmitted=new Callback<UIV_WidgetHUDEditor_Preview>();}
 [Restores(T,"get_IsLocked")]public static bool Locked(UIV_WidgetHUDEditor_Preview self)=>!self.Data.CanDelete&&!self.Data.CanMove;
 [Restores(T,"get_Selectable")]public static Selectable Selectable(UIV_WidgetHUDEditor_Preview self)=>self.GetComponent<Selectable>();
 [Restores(T,"get_Editor")]public static UIV_WidgetHUDEditor Editor(UIV_WidgetHUDEditor_Preview self)=>self.m_base as UIV_WidgetHUDEditor;
 [Restores(T,"SetColour")]public static void Colour(UIV_WidgetHUDEditor_Preview self){self.m_backgroundImage.color=self.m_defaultColour;if(self.IsLocked)self.m_backgroundImage.color=self.m_lockedColour;else if(!self.Data.CanDelete)self.m_backgroundImage.color=self.m_noDeleteColour;}
 [Restores(T,"StartDrag")]public static void Start(UIV_WidgetHUDEditor_Preview self)=>self.m_backgroundImage.color=self.m_highlightedColour;
 [Restores(T,"StopDrag")]public static void Stop(UIV_WidgetHUDEditor_Preview self)=>self.SetColour();
 [Restores(T,"OnSubmit")]public static void Submit(UIV_WidgetHUDEditor_Preview self,BaseEventData data)=>self.OnSubmitted?.Invoke(self);
 [Restores(T,"OnReturnToPoolInternal")]public static void Return(UIV_WidgetHUDEditor_Preview self){self.__base_OnReturnToPoolInternal();self.IsPreview=false;self.OnStartDrag.Clear();self.OnStopDrag.Clear();self.OnSubmitted.Clear();}
}}
