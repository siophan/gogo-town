using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace GGT.Recovery.States
{
    public static class RestoredInputCollectionCodex
    {
        [Restores("DWC_Input", "get_bindingMask")]
        public static InputBinding? GetBindingMask(DWC_Input self) => self.asset.bindingMask;

        [Restores("DWC_Input", "set_bindingMask")]
        public static void SetBindingMask(DWC_Input self, InputBinding? mask) => self.asset.bindingMask = mask;

        [Restores("DWC_Input", "get_devices")]
        public static ReadOnlyArray<InputDevice>? GetDevices(DWC_Input self) => self.asset.devices;

        [Restores("DWC_Input", "set_devices")]
        public static void SetDevices(DWC_Input self, ReadOnlyArray<InputDevice>? devices) => self.asset.devices = devices;

        [Restores("DWC_Input", "get_controlSchemes")]
        public static ReadOnlyArray<InputControlScheme> GetControlSchemes(DWC_Input self) => self.asset.controlSchemes;

        [Restores("DWC_Input", "Contains")]
        public static bool Contains(DWC_Input self, InputAction action) => self.asset.Contains(action);

        [Restores("DWC_Input", "GetEnumerator")]
        public static IEnumerator<InputAction> EnumerateActions(DWC_Input self) => self.asset.GetEnumerator();

        [Restores("DWC_Input", "System.Collections.IEnumerable.GetEnumerator")]
        public static IEnumerator EnumerateUntyped(DWC_Input self) => self.asset.GetEnumerator();

        [Restores("DWC_Input", "get_bindings")]
        public static IEnumerable<InputBinding> GetBindings(DWC_Input self) => self.asset.bindings;

        [Restores("DWC_Input", "FindAction")]
        public static InputAction FindAction(DWC_Input self, string nameOrId, bool throwIfNotFound) =>
            self.asset.FindAction(nameOrId, throwIfNotFound);

        [Restores("DWC_Input", "FindBinding")]
        public static int FindBinding(DWC_Input self, InputBinding bindingMask, out InputAction action) =>
            self.asset.FindBinding(bindingMask, out action);

        private static InputControlScheme Scheme(DWC_Input self, ref int index, string name)
        {
            if (index == -1)
                index = self.asset.FindControlSchemeIndex(name);
            return self.asset.controlSchemes[index];
        }

        [Restores("DWC_Input", "get_KeyboardMouseScheme")]
        public static InputControlScheme GetKeyboardMouseScheme(DWC_Input self) =>
            Scheme(self, ref DWC_Input.__f_m_KeyboardMouseSchemeIndex(self), "Keyboard&Mouse");

        [Restores("DWC_Input", "get_GamepadScheme")]
        public static InputControlScheme GetGamepadScheme(DWC_Input self) =>
            Scheme(self, ref DWC_Input.__f_m_GamepadSchemeIndex(self), "Gamepad");

        [Restores("DWC_Input", "get_TouchScheme")]
        public static InputControlScheme GetTouchScheme(DWC_Input self) =>
            Scheme(self, ref DWC_Input.__f_m_TouchSchemeIndex(self), "Touch");

        [Restores("DWC_Input", "get_JoystickScheme")]
        public static InputControlScheme GetJoystickScheme(DWC_Input self) =>
            Scheme(self, ref DWC_Input.__f_m_JoystickSchemeIndex(self), "Joystick");

        [Restores("DWC_Input", "get_XRScheme")]
        public static InputControlScheme GetXRScheme(DWC_Input self) =>
            Scheme(self, ref DWC_Input.__f_m_XRSchemeIndex(self), "XR");
    }
}
