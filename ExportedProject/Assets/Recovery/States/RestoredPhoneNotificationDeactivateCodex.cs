using Core.UI.Menus.Phone;
namespace GGT.Recovery.States {public static class RestoredPhoneNotificationDeactivateCodex {
 // Native 0x1806B3240: inlined UIV_NotificationsBase.OnDeactivateInternal then Clear.
 [Restores("Core.UI.Menus.Phone.UIV_PhoneNotifications","OnDeactivateInternal")]
 public static void Deactivate(UIV_PhoneNotifications self,bool save){self.__base_OnDeactivateInternal(save);self.Clear();}
}}
