using Core.Phone;using Core.UI.Menus.Phone;using Core.UI.Menus.Phone.AppMenus;
namespace GGT.Recovery.States {public static class RestoredUIPhoneAppColourCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.UIC_AppColour";
 [Restores(T,"CreateInternal")]public static void Create(UIC_AppColour self){if(self.m_parent is UIMenu_PhoneApp app){if(app.AppDef)self.SetColour();else app.OnAppInitialised.AddListener(self.EVENT_OnAppSet);}}
 [Restores(T,"EVENT_OnAppSet")]public static void Changed(UIC_AppColour self,PhoneAppDef a_obj){self.m_image.color=a_obj.AppTileColour;}
 [Restores(T,"SetColour")]public static void Set(UIC_AppColour self){if(self.m_parent is UIMenu_PhoneApp app&&app.AppDef){app.OnAppInitialised.RemoveListener(self.EVENT_OnAppSet);self.m_image.color=app.AppDef.AppTileColour;}}
}}
