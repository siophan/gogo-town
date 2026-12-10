using Core.GameData;using Core.UI.Menus.Phone.AppMenus.Widgets;using Core.UI.Visuals;using Core.Widgets;using Core.Input.Wrapper;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDPreviewDataCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor_Preview";
 [Restores(T,"Set")]public static void Set(UIV_WidgetHUDEditor_Preview self,UIV_WidgetHUDBase hud,WidgetHUDDef def){self.m_base=hud;self.m_data=def;self.IsPreview=true;self.OnDataSetInternal();}
 [Restores(T,"OnDataSetInternal")]public static void DataSet(UIV_WidgetHUDEditor_Preview self){self.m_label.Set(self.Data.WidgetName,ELocalPlayerId.None);self.m_noDeleteVisual.SetActive(!self.Data.CanDelete);self.m_noMoveVisual.SetActive(!self.Data.CanMove);self.SetColour();self.m_defaultLines.SetActive(true);self.m_panLines.SetActive(false);bool found=GameDataManager.Instance.TryGetData<GameData_WidgetData>(out var data);if(data==null){self.m_notifyCount.Set(false);return;}var notifiable=(UIV_NotifyCount.INotifiable<WidgetHUDDef>)data;if(found&&self.IsLocked)notifiable.MarkAsSeen(self.OwnerActorId,self.Data);self.m_notifyCount.Set(found&&!notifiable.IsSeen(self.OwnerActorId,self.Data));}
}}
