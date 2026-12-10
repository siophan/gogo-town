using Core.UI.Menus.Phone.AppMenus.Widgets;using WC=Core.Actors.Modules.PlayerModules.WidgetDataModule.Component;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDEditorMoveCodex {
 [Restores("Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor","Move")]public static void Move(UIV_WidgetHUDEditor self,UIV_WidgetHUDEditor_Preview visual,UIV_WidgetHUDEditor_Highlight target){if((int)target.Dock!=0){WC.AddOrUpdateWidget(self.OwnerActorId,visual.Data,target.Dock,target.Index);if(visual.IsPreview){self.m_parent.ReturnPooledChild(self.m_previewEditorPrefab,visual);self.m_inventoryItems.Remove(visual);}}else{WC.RemoveWidget(self.OwnerActorId,visual.Data);if(visual.IsPreview)visual.RectTransform.SetParent(self.m_inventoryTransform,true);}}
}}
