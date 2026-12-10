using System;
using Core.UI;
using Core.UI.Menus.Phone;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneNavCodex
    {
        const string T = "Core.UI.Menus.Phone.UIV_PhoneNav";
        static bool Active(UIVisualButton button) => button.m_active == UIBehaviour.ETransitioningState.FalseToTrue || button.m_active == UIBehaviour.ETransitioningState.True;
        [Restores(T, ".ctor")]
        public static void Ctor(UIV_PhoneNav self) => self.OnButtonPressed = new Callback<UIV_PhoneNav.EButton>();
        [Restores(T, "get_AnyActive")]
        public static bool Any(UIV_PhoneNav self) => Active(self.m_leftButton) || Active(self.m_centreButton) || Active(self.m_rightButton);
        [Restores(T, "CreateInternal")]
        public static void Create(UIV_PhoneNav self)
        {
            self.__base_CreateInternal();
            self.m_leftButton.OnSubmitted.AddListener(self.OnSubmit);
            self.m_centreButton.OnSubmitted.AddListener(self.OnSubmit);
            self.m_rightButton.OnSubmitted.AddListener(self.OnSubmit);
        }
        [Restores(T, "GetButton")]
        public static UIVisualButton Get(UIV_PhoneNav self, UIV_PhoneNav.EButton button)
        {
            switch(button)
            {
                case UIV_PhoneNav.EButton.Left: return self.m_leftButton;
                case UIV_PhoneNav.EButton.Centre: return self.m_centreButton;
                case UIV_PhoneNav.EButton.Right: return self.m_rightButton;
                default: throw new ArgumentOutOfRangeException("a_button", button, null);
            }
        }
        [Restores(T, "IsButtonDown")]
        public static bool Down(UIV_PhoneNav self, UIV_PhoneNav.EButton button) => self.GetButton(button).Button.IsDown;
        [Restores(T, "OnSubmit")]
        public static void Submit(UIV_PhoneNav self, UIVisualButton button)
        {
            // Native uses Unity object equality (including null/destroyed), in this priority order.
            if (button == self.m_leftButton) self.OnButtonPressed?.Invoke(UIV_PhoneNav.EButton.Left);
            else if (button == self.m_centreButton) self.OnButtonPressed?.Invoke(UIV_PhoneNav.EButton.Centre);
            else if (button == self.m_rightButton) self.OnButtonPressed?.Invoke(UIV_PhoneNav.EButton.Right);
        }
        [Restores(T, "Toggle")]
        public static void Toggle(UIV_PhoneNav self, UIV_PhoneNav.EButton button, bool show)
        {
            if (show) self.GetButton(button).Activate(true);
            else self.GetButton(button).Deactivate(true);
            if (self.AnyActive) self.Activate(true);
            else self.Deactivate(true);
        }
    }
}
