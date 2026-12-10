using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Managers.Common;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GGT.Recovery.Input {
    // Core.Input.Wrapper.PlayerInputActions: per-player action listeners and dispatch, translated
    // from native code (Recovery/isil-annotated/PlayerInputActions.txt).
    // Not restored: OnCreated (it only runs `InputActions = new DWC_Input()`, and the generated
    // DWC_Input constructor with its embedded action JSON is still supplied by the Editor adapter),
    // GetActiveBindCountForControl.
    public static class RestoredPlayerInputActions {
        static InputActionAsset Actions(PlayerInputActions self) => PlayerWrapper_Local.__bf_PlayerInput(self.LocalSource).actions;

        [Restores("Core.Input.Wrapper.PlayerInputActions", ".ctor")]
        public static void Ctor(PlayerInputActions self) => self.m_callbacks = new Dictionary<Guid, List<PlayerInputActions.CallbackDetails>>();

        [Restores("Core.Input.Wrapper.PlayerInputActions", "get_InputActions")]
        public static DWC_Input get_InputActions(PlayerInputActions self) => PlayerInputActions.__bf_InputActions(self);

        [Restores("Core.Input.Wrapper.PlayerInputActions", "set_InputActions")]
        public static void set_InputActions(PlayerInputActions self, DWC_Input value) => PlayerInputActions.__bf_InputActions(self) = value;

        [Restores("Core.Input.Wrapper.PlayerInputActions", "OnDisposed")]
        public static void OnDisposed(PlayerInputActions self, bool isQuitting) {
            if (PlayerInputActions.__bf_InputActions(self) == null) return;
            Object.Destroy(DWC_Input.__bf_asset(PlayerInputActions.__bf_InputActions(self)));   // DWC_Input.Dispose()
            PlayerInputActions.__bf_InputActions(self) = null;
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions", "OnCleanInternal")]
        public static void OnCleanInternal(PlayerInputActions self) { }

        [Restores("Core.Input.Wrapper.PlayerInputActions/CallbackDetails", ".ctor")]
        public static void DetailsCtor(ref PlayerInputActions.CallbackDetails self, PlayerInputActions.InputDelegate callback, PlayerInputActions.EEventType type) {
            self.Callback = callback;
            self.TypeFlags = type;
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions/CallbackDetails", "IsEvent")]
        public static bool IsEvent(ref PlayerInputActions.CallbackDetails self, InputAction.CallbackContext context) {
            switch (context.phase) {
                case InputActionPhase.Disabled:
                case InputActionPhase.Waiting: return false;
                case InputActionPhase.Started: return (self.TypeFlags & PlayerInputActions.EEventType.STARTED) != 0;
                case InputActionPhase.Performed: return (self.TypeFlags & PlayerInputActions.EEventType.PERFORMED) != 0;
                case InputActionPhase.Canceled: return (self.TypeFlags & PlayerInputActions.EEventType.CANCELLED) != 0;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // The first listener that returns true consumes the input.
        [Restores("Core.Input.Wrapper.PlayerInputActions", "HandleOnActionTriggered")]
        public static void HandleOnActionTriggered(PlayerInputActions self, InputAction.CallbackContext context) {
            var input = self.LocalSource.m_inputModule;
            if (PlayerWrapperInputModule.__bf_IsBlocked(input)) return;
            var current = input.Data.Action;
            if (!self.m_callbacks.TryGetValue(context.action.id, out var list)) return;
            foreach (var details in list) {
                var d = details;
                if (d.TypeFlags != PlayerInputActions.EEventType.ANY && !IsEvent(ref d, context)) continue;
                if (!d.Callback(context)) continue;
                self.LocalSource.m_inputModule.Data.LastInstanceWithInput = current;
                return;
            }
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions", "GetAction")]
        public static InputAction GetAction(PlayerInputActions self, InputAction action) => Actions(self).FindAction(action.id);

        // Returns true only when it had to enable the player's copy of the action.
        [Restores("Core.Input.Wrapper.PlayerInputActions", "AddEventListener")]
        public static bool AddEventListener(PlayerInputActions self, InputAction action, PlayerInputActions.InputDelegate callback, PlayerInputActions.EEventType type, bool enable) {
            self.m_callbacks.TryGetValue(action.id, out var list);
            if (list == null) self.m_callbacks[action.id] = new List<PlayerInputActions.CallbackDetails>();
            self.m_callbacks[action.id].Add(new PlayerInputActions.CallbackDetails { Callback = callback, TypeFlags = type });
            if (!enable) return false;
            var local = Actions(self).FindAction(action.id);
            if (local.enabled) return false;
            local.Enable();
            return true;
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions", "RemoveEventListener")]
        public static void RemoveEventListener(PlayerInputActions self, InputAction action, PlayerInputActions.InputDelegate callback, PlayerInputActions.EEventType type, bool disable) {
            if (GameManager.__bf_IsQuitting()) return;
            if (!self.m_callbacks.TryGetValue(action.id, out var list)) return;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].Callback == callback && list[i].TypeFlags == type) list.RemoveAt(i);
            if (list.Count != 0) return;
            self.m_callbacks.Remove(action.id);
            if (!disable) return;
            PlayerWrapper_Local.__bf_PlayerInput((PlayerWrapper_Local)PlayerWrapperModule.__bf_Source(self)).actions.FindAction(action.id).Disable();
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions", "EnableMap")]
        public static void EnableMap(PlayerInputActions self, Guid id) {
            var map = Actions(self).FindActionMap(id);
            if (map == null) throw new Exception(string.Format("Unable to find action map with id : {0}", id));
            map.Enable();
        }

        [Restores("Core.Input.Wrapper.PlayerInputActions", "DisableMap")]
        public static void DisableMap(PlayerInputActions self, Guid id) {
            var map = Actions(self).FindActionMap(id);
            if (map == null) throw new Exception(string.Format("Unable to find action map with id : {0}", id));
            map.Disable();
        }
    }
}
