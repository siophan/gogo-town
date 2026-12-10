using System;using System.Collections.Generic;using Core.Phone;using Core.UI.Menus.Phone;
namespace GGT.Recovery.States {public static class RestoredUIPhoneQueriesCodex {
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone",".ctor")]public static void Ctor(UIMenu_Phone self){self.m_phoneApps=new List<UIV_PhoneAppIcon>();self.m_appManagement=new AppManagement();}
 [Restores("Core.Phone.PhoneAppDef","get_MenuType")]public static Type MenuType(PhoneAppDef self)=>self.m_menuRef.Type;
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_ActiveApp")]public static UIMenu_PhoneApp Active(UIMenu_Phone self){var top=self.Stack.GetFirstChild(self.m_layer);return top?top as UIMenu_PhoneApp:null;}
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","HasApp")]public static bool Has(UIMenu_Phone self,PhoneAppDef a_app){foreach(var app in self.m_phoneApps)if(app.Def==a_app)return true;return false;}
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","JumpToApp")]public static void Jump(UIMenu_Phone self,Type a_app){foreach(var icon in self.m_phoneApps)if(icon.Def.MenuType==a_app){self.m_launchAppDef=icon.Def;return;}}
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","IsRotating")]public static bool Rotating(UIMenu_Phone self){foreach(var transition in self.m_toLandscapeTransition)if(transition.IsTransitioning)return true;return false;}
}}
