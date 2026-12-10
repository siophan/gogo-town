using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.Widgets;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDMountCodex {
 [Restores("Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUD","AddWidgetToDock")]
 public static void Add(UIV_WidgetHUD self,GameData_WidgetData.Def def,UIV_WidgetHUDDock dock){
  if(def.Data.WidgetPrefab==null||!def.Data.WidgetPrefab.RuntimeKeyIsValid())return;
  self.m_pendingWidgets.Add(def.Data);
  var operation=WidgetHUDExportResourceAdapterCodex.Instantiate(def.Data.WidgetPrefab,dock.RectTransform);
  operation.Completed+=result=>{if(!result.Result)return;var item=result.Result.GetComponent<UIV_WidgetHUDItem>();var widget=new UIV_WidgetHUDBase.Widget{Data=def,VisualInstance=item};self.m_pendingWidgets.Remove(def.Data);self.m_activeWidgets.Add(widget);item.Set(self,def);self.m_parent.CreateNewChild(item,true);self.m_dirty=true;};
 }
}}
