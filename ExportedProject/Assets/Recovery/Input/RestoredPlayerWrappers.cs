using System;
using System.Collections.Generic;
using Core.Cameras;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.States;
using Core.UI;
using Core.UI.Menus.Pause;
using Core.UI.PlayerModules;
using Core.UISelection;
using Core.Utils;
using Core.Input;
using Core.Input.Wrapper;
using Core.Rumble;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using Object = UnityEngine.Object;

namespace GGT.Recovery.Input {
    // Core.Input.Wrapper player-wrapper lifecycle, translated from native code
    // (Recovery/isil-annotated/PlayerWrapperBase.txt, PlayerWrapper_Local.txt, PlayerWrapperModule.txt,
    //  InputActionReferenceExtensions.txt, MPEventSystem.txt).
    // Module OnCreated bodies that are not restored yet still come from the Editor adapters
    // (PlayerInputActions -> DWC_Input construction, PlayerWrapperInputModule).
    public static class RestoredPlayerWrappers {
        // --- PlayerWrapperModule -------------------------------------------------------
        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "Dispose")]
        public static void ModuleDispose(PlayerWrapperModule self, bool isQuitting) => self.OnDisposed(isQuitting);

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "Clean")]
        public static void ModuleClean(PlayerWrapperModule self) => self.OnCleanInternal();

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "GetDebugString")]
        public static string ModuleGetDebugString(PlayerWrapperModule self) => self.ToString();

        // --- PlayerWrapperBase ---------------------------------------------------------
        [Restores("Core.Input.Wrapper.PlayerWrapperBase", ".ctor")]
        public static void WrapperCtor(PlayerWrapperBase self) => PlayerWrapperBase.__bf_ActorId(self) = -1;

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "get_IsDisposed")]
        public static bool get_IsDisposed(PlayerWrapperBase self) => self.m_disposed;

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "PostInit")]
        public static void PostInit(PlayerWrapperBase self) {
            self.PostInitInternal();
            self.OnPlayerResolved?.Invoke();
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "Dispose")]
        public static void Dispose(PlayerWrapperBase self, bool isQuitting) {
            if (self.m_disposed) return;
            self.m_disposed = true;
            self.DisposeInternalBeforeModules(isQuitting);
            if (self.m_modules != null)
                foreach (var module in self.m_modules) {
                    if (module is PlayerInputActions) continue;   // disposed last, in DisposeInternalAfterModules
                    module.OnDisposed(isQuitting);
                }
            self.DisposeInternalAfterModules(isQuitting);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "Clean")]
        public static void Clean(PlayerWrapperBase self) { foreach (var module in self.m_modules) module.OnCleanInternal(); }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "OnGameReady")]
        public static void OnGameReady(PlayerWrapperBase self) { foreach (var module in self.m_modules) module.OnGameReady(); }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "SetPlayerId")]
        public static void SetPlayerId(PlayerWrapperBase self, int playerId) {
            PlayerWrapperBase.__bf_ActorId(self) = playerId;
            foreach (var module in self.m_modules) module.OnPlayerIdSet();
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "AddCommonModules")]
        public static void AddCommonModules(PlayerWrapperBase self) {
            self.m_identity = new PlayerWrapperIdentityModule();
            self.m_modules.Add(self.m_identity);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "GetModule")]
        public static T GetModule<T>(PlayerWrapperBase self) where T : PlayerWrapperModule {
            foreach (var module in self.m_modules) if (module is T typed) return typed;
            throw new Exception(string.Format("Unable to find module of type {0}", typeof(T)));
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "Update")]
        public static void Update(PlayerWrapperBase self) => self.DoUpdateInternal();

        // --- PlayerWrapper_Local -------------------------------------------------------
        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_EventSystem")]
        public static MultiplayerEventSystem get_EventSystem(PlayerWrapper_Local self) => self.m_eventSystem;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_EnviroModule")]
        public static Core.Cameras.PlayerEnviro get_EnviroModule(PlayerWrapper_Local self) => self.m_enviroModule;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_Rumble")]
        public static RumbleController get_Rumble(PlayerWrapper_Local self) => self.m_rumble;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_ChatModule")]
        public static PlayerChatModule get_ChatModule(PlayerWrapper_Local self) => self.m_chatModule;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "SetLocalId")]
        public static void SetLocalId(PlayerWrapper_Local self, ELocalPlayerId id) => PlayerWrapper_Local.__bf_LocalId(self) = id;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "SetInput")]
        public static void SetInput(PlayerWrapper_Local self, PlayerInput playerInput) => PlayerWrapper_Local.__bf_PlayerInput(self) = playerInput;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "CheckInit")]
        public static void CheckInit(PlayerWrapper_Local self) {
            if (!PlayerWrapper_Local.__bf_PlayerInput(self)) throw new Exception("PlayerInput must be set before calling Init");
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "DisposeInternalAfterModules")]
        public static void DisposeInternalAfterModules(PlayerWrapper_Local self, bool isQuitting) {
            if (self.m_actions != null) self.m_actions.OnDisposed(isQuitting);
            if (isQuitting) Object.Destroy(self.m_UIInputModule);   // native: test dil,dil / je → only when quitting
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "DoUpdateInternal")]
        public static void DoUpdateInternal(PlayerWrapper_Local self) { if (self.m_rumble != null) self.m_rumble.Update(Time.deltaTime); }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "GetActiveDevices")]
        public static ReadOnlyArray<InputDevice> GetActiveDevices(PlayerWrapper_Local self) => PlayerWrapper_Local.__bf_PlayerInput(self).devices;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "GetGamePad")]
        public static Gamepad GetGamePad(PlayerWrapper_Local self) => PlayerWrapper_Local.__bf_LastDevice(self) as Gamepad;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "ToString")]
        public static string ToString(PlayerWrapper_Local self) => string.Format("Local: {0}", PlayerWrapper_Local.__bf_LocalId(self));

        // --- helpers -------------------------------------------------------------------
        [Restores("Core.Input.InputActionReferenceExtensions", "AddEventListener")]
        public static void AddEventListener(InputActionReference reference, PlayerWrapper_Local wrapper, PlayerInputActions.InputDelegate callback) =>
            wrapper.m_actions.AddEventListener(reference.action, callback, PlayerInputActions.EEventType.ANY, false);

        [Restores("Core.Input.InputActionReferenceExtensions", "RemoveEventListener")]
        public static void RemoveEventListener(InputActionReference reference, PlayerWrapper_Local wrapper, PlayerInputActions.InputDelegate callback) =>
            wrapper.m_actions.RemoveEventListener(reference.action, callback, PlayerInputActions.EEventType.ANY, false);

        [Restores("Core.Input.MPEventSystem", "IsChildOf")]
        public static bool IsChildOf(MPEventSystem self, GameObject obj) =>
            obj && self.playerRoot ? obj.transform.IsChildOf(self.playerRoot.transform) : false;

        // --- initialisation chain ------------------------------------------------------
        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "Create")]
        public static void ModuleCreate(PlayerWrapperModule self, PlayerWrapperBase source) {
            PlayerWrapperModule.__bf_Source(self) = source;
            self.OnCreated();
            // Recovery deviation: RuntimeManager is not booted yet in this project, so a missing
            // instance is read as "not Ready" (the native code would dereference it).
            var runtime = SingletonManager<RuntimeManager>.Instance;
            if (runtime != null && RuntimeManager.__bf_RuntimeState(runtime) == RuntimeManager.ERuntimeState.Ready) self.OnGameReady();
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "get_ActorId")]
        public static int ModuleGetActorId(PlayerWrapperModule self) => PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self));

        [Restores("Core.Input.Wrapper.PlayerWrapperModule_Local", "get_LocalSource")]
        public static PlayerWrapper_Local ModuleGetLocalSource(PlayerWrapperModule_Local self) => PlayerWrapperModule.__bf_Source(self) as PlayerWrapper_Local;

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "get_Modules")]
        public static List<PlayerWrapperModule> get_Modules(PlayerWrapperBase self) => self.m_modules;

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "get_Identity")]
        public static PlayerWrapperIdentityModule get_Identity(PlayerWrapperBase self) => self.m_identity;

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "Init")]
        public static void Init(PlayerWrapperBase self) {
            self.OnPlayerResolved = new Callback();
            self.CheckInit();
            self.InitModules();
            self.OnInitInternal();
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "InitModules")]
        public static void InitModules(PlayerWrapperBase self) {
            self.m_modules = new List<PlayerWrapperModule>();
            self.m_identity = new PlayerWrapperIdentityModule();
            self.m_modules.Add(self.m_identity);
            self.AddModules();
            foreach (var module in self.m_modules) module.Create(self);
        }

        // Module constructors are inlined in the native AddModules; PlayerInputActions and
        // PlayerCamera are the only ones with field initialisers (restored as .ctor below).
        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "AddModules")]
        public static void AddModules(PlayerWrapper_Local self) {
            self.m_actions = new PlayerInputActions();
            self.m_modules.Add(self.m_actions);
            self.m_glyphModule = new PlayerWrapperGlyphModule();
            self.m_modules.Add(self.m_glyphModule);
            self.m_inputModule = new PlayerWrapperInputModule();
            self.m_modules.Add(self.m_inputModule);
            self.m_cameraModule = new PlayerCamera();
            self.m_modules.Add(self.m_cameraModule);
            self.m_enviroModule = new PlayerEnviro();
            self.m_modules.Add(self.m_enviroModule);
            self.m_uiStack = new UIStackPlayerModule_Local();
            self.m_modules.Add(self.m_uiStack);
            self.m_chatModule = new PlayerChatModule();
            self.m_modules.Add(self.m_chatModule);
        }

        [Restores("Core.Cameras.PlayerCamera", ".ctor")]
        public static void PlayerCameraCtor(PlayerCamera self) => PlayerCamera.__f_m_flatCameraRight(self) = Vector3.right;

        [Restores("Core.Rumble.RumbleController", ".ctor")]
        public static void RumbleControllerCtor(RumbleController self, ELocalPlayerId playerId) {
            RumbleController.__f_m_rumbleOps(self) = new List<RumbleController.RumbleOperation>();
            RumbleController.__f_m_stopwatch(self) = new System.Diagnostics.Stopwatch();
            RumbleController.__f_m_playerId(self) = playerId;
            self.SwitchRumble_FreqMod = 10;
            self.SwitchRumble_AmpMod = 5;
            self.Switch_LowFreqMultiplier = 200;
            self.Switch_HighFreqMultiplier = 400;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_Actions")]
        public static PlayerInputActions get_Actions(PlayerWrapper_Local self) => self.m_actions;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_GlyphModule")]
        public static PlayerWrapperGlyphModule get_GlyphModule(PlayerWrapper_Local self) => self.m_glyphModule;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_InputModule")]
        public static PlayerWrapperInputModule get_InputModule(PlayerWrapper_Local self) => self.m_inputModule;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_CameraModule")]
        public static PlayerCamera get_CameraModule(PlayerWrapper_Local self) => self.m_cameraModule;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_UIStack")]
        public static IUIStack get_UIStack(PlayerWrapper_Local self) => self.m_uiStack;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "get_LocalStack")]
        public static UIStackPlayerModule_Local get_LocalStack(PlayerWrapper_Local self) => self.m_uiStack;

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "OnInitInternal")]
        public static void OnInitInternal(PlayerWrapper_Local self) {
            var input = PlayerWrapper_Local.__bf_PlayerInput(self);
            input.onControlsChanged += self.HandleOnControlsChange;
            input.onActionTriggered += self.HandleOnActionTriggered;
            self.HandleOnControlsChange(input);
            self.m_rumble = new RumbleController(PlayerWrapper_Local.__bf_LocalId(self));
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "PostInitInternal")]
        public static void PostInitInternal(PlayerWrapper_Local self) {
            var localId = PlayerWrapper_Local.__bf_LocalId(self);
            var ui = SingletonManager<UIManager>.Instance;
            self.m_eventSystem = self.GetComponent<MPEventSystem>();
            self.gameObject.AddComponent<InputSystemUIInputModule>();
            if (localId != 0) self.m_eventSystem.playerRoot = ui.m_playerStacks[localId].m_canvas.gameObject;
            else self.m_eventSystem.playerRoot = ui.m_primaryContainer.gameObject;
            self.m_UIInputModule = self.GetComponent<InputSystemUIInputModule>();
            self.m_UIInputModule.actionsAsset = DWC_Input.__bf_asset(PlayerInputActions.__bf_InputActions(self.m_actions));
            PlayerWrapper_Local.__bf_PlayerInput(self).uiInputModule = self.m_UIInputModule;
            SingletonManager<SelectionManager>.Instance.AddPlayer(localId);
            // NOT RESTORED: for a secondary local player outside network state 2 the native code
            // also fills that player's PlayerActorType.Component (platform user + default
            // permissions) and commits it. Secondary players cannot join in this recovery yet.
            if (localId != 0) Debug.LogWarning("[Recovery] PlayerWrapper_Local.PostInitInternal: secondary-player actor setup is not restored.");
            self.m_actions.AddEventListener(SingletonManager<PlayerManager>.Instance.m_pauseGameRef?.action, self.INPUT_TryPause, PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "DisposeInternalBeforeModules")]
        public static void DisposeInternalBeforeModules(PlayerWrapper_Local self, bool isQuitting) {
            var localId = PlayerWrapper_Local.__bf_LocalId(self);
            var ui = SingletonManager<UIManager>.Instance;
            if (ui != null && ui.m_playerStacks.TryGetValue(localId, out var stack)) {
                stack.Dispose();
                ui.m_playerStacks.Remove(localId);
            }
            var selection = SingletonManager<SelectionManager>.Instance;
            if (selection != null && selection.m_playerSelection.TryGetValue(localId, out var playerSelection)) {
                playerSelection.Dispose();
                selection.m_playerSelection.Remove(localId);
            }
            var input = PlayerWrapper_Local.__bf_PlayerInput(self);
            input.onControlsChanged -= self.HandleOnControlsChange;
            input.onActionTriggered -= self.HandleOnActionTriggered;
            if (self.m_actions != null)
                self.m_actions.RemoveEventListener(SingletonManager<PlayerManager>.Instance.m_pauseGameRef?.action, self.INPUT_TryPause, PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "HandleOnActionTriggered")]
        public static void HandleOnActionTriggered(PlayerWrapper_Local self, InputAction.CallbackContext context) {
            var phase = context.phase;
            if (phase != InputActionPhase.Started && phase != InputActionPhase.Performed && phase != InputActionPhase.Canceled) return;
            PlayerWrapper_Local.__bf_LastDevice(self) = context.control.device;
            self.m_actions.HandleOnActionTriggered(context);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "PlayerOwnsMouse")]
        public static bool PlayerOwnsMouse(PlayerWrapper_Local self) {
            foreach (var device in PlayerWrapper_Local.__bf_PlayerInput(self).devices)
                if (device is Mouse) return true;
            return false;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "HandleOnControlsChange")]
        public static void HandleOnControlsChange(PlayerWrapper_Local self, PlayerInput input) {
            string scheme = input.currentControlScheme;
            if (scheme != self.m_currentControlScheme) self.OnControlSchemeChange(scheme);
            var type = PlayerWrapper_Local.__bf_ActiveControllerType(self);
            foreach (var module in self.m_modules)
                if (module is PlayerWrapperModule_Local local) local.HandleOnControlsChange(type);
            SingletonManager<InputManager>.Instance.OnControllerChange?.Invoke(PlayerWrapper_Local.__bf_LocalId(self), type);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "OnControlSchemeChange")]
        public static void OnControlSchemeChange(PlayerWrapper_Local self, string controlScheme) {
            if (self.m_rumble != null) self.m_rumble.Stop();
            self.m_currentControlScheme = controlScheme;
            var input = SingletonManager<InputManager>.Instance;
            if (controlScheme == InputManager.MKB_GROUP) {
                PlayerWrapper_Local.__bf_ActiveControllerType(self) = InputManager.EControlType.MKB;
                if (self.PlayerOwnsMouse()) input.MouseModule.Enable();
            } else if (controlScheme == InputManager.GAMEPAD_GROUP) {
                PlayerWrapper_Local.__bf_ActiveControllerType(self) = InputManager.EControlType.Controller;
                if (!input.IsMouseActiveController()) input.MouseModule.Disable();
            } else PlayerWrapper_Local.__bf_ActiveControllerType(self) = InputManager.EControlType.Unknown;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "GetAction")]
        public static InputAction GetAction(PlayerWrapper_Local self, InputActionReference reference) {
            var actions = PlayerWrapper_Local.__bf_PlayerInput(self).actions;
            return actions.FindAction(reference.action.id);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "GetAction")]
        public static InputAction GetAction(PlayerWrapper_Local self, Guid id) => PlayerWrapper_Local.__bf_PlayerInput(self).actions.FindAction(id);

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "OwnsControl")]
        public static bool OwnsControl(PlayerWrapper_Local self, InputControl control) {
            foreach (var device in PlayerWrapper_Local.__bf_PlayerInput(self).devices)
                if (device == control.device) return true;
            return false;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapper_Local", "INPUT_TryPause")]
        public static bool INPUT_TryPause(PlayerWrapper_Local self, InputAction.CallbackContext context) {
            if (!context.performed) return false;
            var stateMachine = GameManager.__bf_StateMachine(SingletonManager<GameManager>.Instance);
            if (!(MonoStateMachine.__bf_CurrentState(stateMachine) is GameState_Run)) return false;
            var localId = PlayerWrapper_Local.__bf_LocalId(self);
            var ui = SingletonManager<UIManager>.Instance;
            if (!ui.CanPlayerPause(localId)) return false;
            if (localId != 0) {
                ui.Open<UIMenu_PauseMP>(null, localId);
                return true;
            }
            GameManager.__bf_StateMachine(SingletonManager<GameManager>.Instance).SetState<GameState_Pause>();
            return true;
        }
    }
}
