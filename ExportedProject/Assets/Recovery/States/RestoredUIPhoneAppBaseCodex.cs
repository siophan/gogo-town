using Core.Phone;using Core.UI;using Core.UI.Menus.Phone;using Core.UI.Menus.Phone.AppMenus;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredUIPhoneAppBaseCodex {
 [Restores("Core.UI.Menus.Phone.UIMenu_PhoneApp","get_Phone")]public static UIMenu_Phone Phone(UIMenu_PhoneApp self)=>self.m_parent as UIMenu_Phone;
 [Restores("Core.UI.Menus.Phone.UIMenu_PhoneApp",".ctor")]public static void Ctor(UIMenu_PhoneApp self){self.OnAppInitialised=new Callback<PhoneAppDef>();}
 [Restores("Core.UI.Menus.Phone.UIMenu_PhoneApp","Init")]public static void Init(UIMenu_PhoneApp self,PhoneAppDef a_appDefInfo){self.m_appDefInfo=a_appDefInfo;if(!self.m_common)self.m_common=self.GetComponent<UIC_PhoneApp_Common>();self.m_common.Init(self);self.OnAppInitialised?.Invoke(self.m_appDefInfo);}
 [Restores("Core.UI.Menus.Phone.UIMenu_PhoneApp","OnBack")]public static void Back(UIMenu_PhoneApp self){if(self.m_focus==UIBehaviour.EState.True){self.m_focus=UIBehaviour.EState.False;self.OnFocusClearedInternal();}self.DeregisterEvents();}
 [Restores("Core.UI.Menus.Phone.AppMenus.UIC_PhoneApp_Common","Init")]public static void Common(UIC_PhoneApp_Common self,UIMenu_PhoneApp a_phoneApp){self.m_phoneApp=a_phoneApp;self.m_bgImage.color=self.m_phoneApp.m_appDefInfo.AppColour;}
}}
