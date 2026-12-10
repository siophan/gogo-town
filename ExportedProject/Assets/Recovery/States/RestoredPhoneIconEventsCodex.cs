using Core.UI.Menus.Phone;
using Core.UI.Selectables;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneIconEventsCodex
    {
        const string T = "Core.UI.Menus.Phone.UIV_PhoneAppIcon";
        [Restores(T, ".ctor")]
        public static void Ctor(UIV_PhoneAppIcon self) => self.OnSubmitted = new Callback<UIV_PhoneAppIcon>();
        [Restores(T, "RegisterEventsInternal")]
        public static void Register(UIV_PhoneAppIcon self) => self.m_appButton.OnSubmitted.AddListener(self.OnButtonSubmitted);
        [Restores(T, "DeregisterEventsInternal")]
        public static void Deregister(UIV_PhoneAppIcon self) => self.m_appButton.OnSubmitted.RemoveListener(self.OnButtonSubmitted);
        [Restores(T, "OnButtonSubmitted")]
        public static void Submit(UIV_PhoneAppIcon self, UIS_Button button) => self.OnSubmitted?.Invoke(self);
    }
}
