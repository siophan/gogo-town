using System;using Core.Input.Wrapper;using Core.UI.Menus.Phone.AppMenus;using Core.UI.Menus.Phone.AppMenus.Widgets;using UnityEngine;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredPhoneWidgetAppCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Widgets";
 [Restores(T,"TryBack")]public static bool Back(UIMenu_PhoneApp_Widgets self){if(self.m_editor.ControllerEditMode||self.m_editor.MouseEditMode){self.m_editor.CancelEdit(true);return false;}return true;}
 [Restores(T,"RegisterEventsInternal")]public static void Register(UIMenu_PhoneApp_Widgets self){self.__base_RegisterEventsInternal();var actions=self.OwnerPlayer.m_actions;actions.AddEventListener(DWC_Input.__f_m_UI_Navigate(actions.InputActions),self.INPUT_OnMove,(PlayerInputActions.EEventType)0,false);}
 [Restores(T,"DeregisterEventsInternal")]public static void Deregister(UIMenu_PhoneApp_Widgets self){self.__base_DeregisterEventsInternal();var actions=self.OwnerPlayer.m_actions;actions.RemoveEventListener(DWC_Input.__f_m_UI_Navigate(actions.InputActions),self.INPUT_OnMove,(PlayerInputActions.EEventType)0,false);}
 [Restores(T,"INPUT_OnMove")]public static bool Input(UIMenu_PhoneApp_Widgets self,InputAction.CallbackContext context){if(!context.performed)return false;var editor=self.m_editor;var value=context.ReadValue<Vector2>();editor.INPUT_OnMove(value);return true;}
 [Restores("Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor","INPUT_OnMove")]public static void EditorInput(UIV_WidgetHUDEditor self,Vector2 value){if(ReferenceEquals(self.OwnerPlayer,null))throw new NullReferenceException();}
}}
