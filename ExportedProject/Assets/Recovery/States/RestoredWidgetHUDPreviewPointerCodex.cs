using Core.GameData;using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.UI.Visuals;using Core.Widgets;using UnityEngine.EventSystems;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDPreviewPointerCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor_Preview";
 [Restores(T,"Hover")]public static void Hover(UIV_WidgetHUDEditor_Preview self,bool set){if(self.Editor.MouseEditMode)return;if(set&&self.m_notifyCount.Active){if(GameDataManager.Instance.TryGetData<GameData_WidgetData>(out var data)&&data!=null){((UIV_NotifyCount.INotifiable<WidgetHUDDef>)data).MarkAsSeen(self.OwnerActorId,self.Data);self.m_notifyCount.Set(false);}}if(self.Data.CanMove||self.Data.CanDelete){self.m_defaultLines.SetActive(!set);self.m_panLines.SetActive(set);}}
 [Restores(T,"OnPointerDown")]public static void Down(UIV_WidgetHUDEditor_Preview self,PointerEventData data){if(self.Data.CanMove||self.Data.CanDelete)self.OnStartDrag?.Invoke(self,data.position);}
 [Restores(T,"OnPointerUp")]public static void Up(UIV_WidgetHUDEditor_Preview self,PointerEventData data){if(self.Data.CanMove||self.Data.CanDelete)self.OnStopDrag?.Invoke(self);}
 [Restores(T,"OnPointerEnter")]public static void Enter(UIV_WidgetHUDEditor_Preview self,PointerEventData data)=>self.Hover(true);
 [Restores(T,"OnPointerExit")]public static void Exit(UIV_WidgetHUDEditor_Preview self,PointerEventData data)=>self.Hover(false);
 [Restores(T,"OnSelect")]public static void Select(UIV_WidgetHUDEditor_Preview self,BaseEventData data)=>self.Hover(true);
 [Restores(T,"OnDeselect")]public static void Deselect(UIV_WidgetHUDEditor_Preview self,BaseEventData data)=>self.Hover(false);
}}
