using System.Collections.Generic;
using Core.Common;
using Core.Input.Modules;
using Core.Managers;
using Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Input {
    // Core.Input.Modules.MouseModule (cursor lock / visibility), translated from native code
    // (Recovery/isil-annotated/MouseModule.txt).
    public static class RestoredMouseModule {
        [Restores("Core.Input.Modules.MouseModule", "OnGameExitInternal")]
        public static void OnGameExitInternal(MouseModule self) { }

        [Restores("Core.Input.Modules.MouseModule", "Init")]
        public static void Init(MouseModule self) {
            self.ForceShowCursor = new StateHandler<bool>(false, self.GetShowCursor);
            self.ForceShowCursor.OnChanged.AddListener(self.OnForceCursorChange);
            self.TrySetSystemMouse();
        }

        [Restores("Core.Input.Modules.MouseModule", "get_IsMouseVisible")]
        public static bool get_IsMouseVisible(MouseModule self) {
            if (self.ForceShowCursor.GetValue()) return true;
            if (self.m_mouseIdle) return false;
            return !self.IsCursorLocked;
        }

        [Restores("Core.Input.Modules.MouseModule", "get_IsCursorLocked")]
        public static bool get_IsCursorLocked(MouseModule self) {
            if (SingletonManager<UIManager>.Instance != null) return !SingletonManager<UIManager>.Instance.HasMouseInteraction;
            return true;
        }

        // First native (not remote) Mouse device, if any.
        [Restores("Core.Input.Modules.MouseModule", "TrySetSystemMouse")]
        public static void TrySetSystemMouse(MouseModule self) {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++) {
                var device = devices[i];
                if (device.native && device is Mouse mouse) { self.SystemMouse = mouse; return; }
            }
        }

        [Restores("Core.Input.Modules.MouseModule", "OnForceCursorChange")]
        public static void OnForceCursorChange(MouseModule self, bool value) => self.RefreshCursor();

        [Restores("Core.Input.Modules.MouseModule", "GetShowCursor")]
        public static bool GetShowCursor(MouseModule self, IEnumerable<bool> values) {
            foreach (bool value in values)
                if (value) return true;
            return false;
        }

        [Restores("Core.Input.Modules.MouseModule", "RefreshCursor")]
        public static void RefreshCursor(MouseModule self) {
            bool locked = self.IsCursorLocked;
            var mode = self.ForceShowCursor.GetValue() ? CursorLockMode.None : (locked ? CursorLockMode.Locked : CursorLockMode.None);
            if (Cursor.lockState != mode) Cursor.lockState = mode;
            bool visible;
            if (self.m_enabled) visible = self.IsMouseVisible || Cursor.lockState == CursorLockMode.None;
            else visible = self.ForceShowCursor.GetValue();
            if (Cursor.visible != visible) Cursor.visible = visible;
        }

        [Restores("Core.Input.Modules.MouseModule", "Enable")]
        public static void Enable(MouseModule self) {
            self.m_mouseIdleTime = 0f;
            self.m_enabled = true;
            self.RefreshCursor();
        }

        [Restores("Core.Input.Modules.MouseModule", "Disable")]
        public static void Disable(MouseModule self) {
            self.m_enabled = false;
            self.RefreshCursor();
        }

        [Restores("Core.Input.Modules.MouseModule", "DoUnscaledUpdate")]
        public static void DoUnscaledUpdate(MouseModule self, float deltaTime, float unscaledDeltaTime) {
            self.UpdateFocus();
            if (self.m_enabled) self.UpdateMouseInputType(unscaledDeltaTime);
        }

        [Restores("Core.Input.Modules.MouseModule", "UpdateFocus")]
        public static void UpdateFocus(MouseModule self) {
            bool focused = Application.isFocused;
            if (focused == self.m_focused) return;
            self.m_focused = focused;
            self.UpdateMouseState();
        }

        [Restores("Core.Input.Modules.MouseModule", "UpdateMouseState")]
        public static void UpdateMouseState(MouseModule self) {
            if (self.m_focused) { self.RefreshCursor(); return; }
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        [Restores("Core.Input.Modules.MouseModule", "UpdateMouseInputType")]
        public static void UpdateMouseInputType(MouseModule self, float delta) {
            self.m_mouseIdleTime += delta;
            if (self.MouseMoved()) self.m_mouseIdleTime = 0f;
            self.m_mouseIdle = self.m_mouseIdleTime > MouseModule.MOUSE_IDLE_TIME;
            self.RefreshCursor();
        }

        [Restores("Core.Input.Modules.MouseModule", "MouseMoved")]
        public static bool MouseMoved(MouseModule self) {
            if (!self.m_enabled) return false;
            if (self.SystemMouse.leftButton.wasPressedThisFrame) return true;
            return self.SystemMouse.delta.ReadValue() != Vector2.zero;
        }
    }
}
