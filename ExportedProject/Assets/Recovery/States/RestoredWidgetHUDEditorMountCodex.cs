using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.Widgets;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDEditorMountCodex {
 [Restores("Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor","AddWidgetToDock")]
 public static void Add(UIV_WidgetHUDEditor self,GameData_WidgetData.Def def,UIV_WidgetHUDDock dock){var parent=self.m_parent;var prefab=self.m_previewEditorPrefab;var rect=dock.RectTransform;var preview=parent.CreatePooledChild(prefab,rect);((UIV_WidgetHUDItem)preview).Set(self,def);var widget=new UIV_WidgetHUDBase.Widget{VisualInstance=preview,Data=def};preview.OnStartDrag.AddListener(self.OnStartDrag);preview.OnStopDrag.AddListener(self.OnStopDrag);preview.OnSubmitted.AddListener(self.OnSubmitted);self.m_activeWidgets.Add(widget);}
}}
