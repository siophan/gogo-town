using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.UISelection;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDSelectionSetupCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor";
 [Restores(T,"TrySetupSelectionGroups")]public static void Setup(UIV_WidgetHUDEditor self){if(self.m_registered)return;self.m_registered=true;if(self.m_selectionGroup==null)self.m_selectionGroup=new UISelectionGroupList<UIV_WidgetHUDEditor_Preview>(self.OwnerPlayerId,false,false);self.m_selectionGroup.RegisterEvents(true);if(self.m_dragTargetGroup==null)self.m_dragTargetGroup=new UISelectionGroupList<UIV_WidgetHUDEditor_Highlight>(self.OwnerPlayerId,false,false);self.m_dragTargetGroup.RegisterEvents(true);self.m_dragTargetGroup.OnSelectionChanged.AddListener(self.EVENT_OnDragSelectionChanged);}
 [Restores(T,"ResumeWidgetSelection")]public static void Resume(UIV_WidgetHUDEditor self){foreach(var item in self.m_selectionGroup.Group){if(item.Data==self.m_lastMovedWidget){self.m_selectionGroup.ResumeSelection(item.gameObject);return;}}self.m_selectionGroup.ResumeSelection();}
}}
