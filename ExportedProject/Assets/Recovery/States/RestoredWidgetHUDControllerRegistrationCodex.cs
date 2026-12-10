using Core.Input.Wrapper;using Core.UI.Menus.Phone.AppMenus.Widgets;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDControllerRegistrationCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor";
 [Restores(T,"set_ControllerEditMode")]public static void Mode(UIV_WidgetHUDEditor self,bool value){if(self.m_controllerEditMode==value)return;self.m_controllerEditMode=value;if(value){self.m_controllerPrompts.Activate(true);self.RegisterControllerEvents();}else{self.m_controllerPrompts.Deactivate(true);self.DeregisterControllerEvents();}}
 [Restores(T,"RegisterControllerEvents")]public static void Register(UIV_WidgetHUDEditor self){var actions=self.OwnerPlayer.m_actions;var submit=DWC_Input.__f_m_UI_Submit(actions.InputActions);actions.AddEventListener(submit,self.INPUT_OnSubmit,(PlayerInputActions.EEventType)0,false);}
 [Restores(T,"DeregisterControllerEvents")]public static void Deregister(UIV_WidgetHUDEditor self){var actions=self.OwnerPlayer.m_actions;var submit=DWC_Input.__f_m_UI_Submit(actions.InputActions);actions.RemoveEventListener(submit,self.INPUT_OnSubmit,(PlayerInputActions.EEventType)0,false);}
}}
