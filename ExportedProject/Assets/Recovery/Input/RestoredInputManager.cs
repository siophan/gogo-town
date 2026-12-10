using System;
using System.Collections.Generic;
using Core.Debugging;
using Core.Input;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Player;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.InputSystem.Utilities;

namespace GGT.Recovery.Input {
    // Core.Input.InputManager, translated from native code (Recovery/isil-annotated/InputManager.txt).
    // Not restored: Print (debug dump of a device), RemoveBindingOverride.
    public static class RestoredInputManager {
        const OptionParamBase.EControlType RebindParams = (OptionParamBase.EControlType)3;

        static PlayerManager Players => SingletonManager<PlayerManager>.Instance;
        static PlayerWrapper_Local Primary => PlayerManager.__bf_LocalPrimaryPlayerWrapper(Players);

        [Restores("Core.Input.InputManager", ".cctor")]
        public static void Cctor() {
            InputManager.s_invertedBindings = new List<InputBinding> {
                new InputBinding { path = "<Gamepad>/buttonEast", overridePath = "<Gamepad>/buttonSouth" },
                new InputBinding { path = "<Gamepad>/buttonSouth", overridePath = "<Gamepad>/buttonEast" },
                new InputBinding { path = "*/{Submit}", groups = "Gamepad", overridePath = "<Gamepad>/buttonEast" },
                new InputBinding { path = "*/{Cancel}", groups = "Gamepad", overridePath = "<Gamepad>/buttonSouth" },
            };
        }

        [Restores("Core.Input.InputManager", ".ctor")]
        public static void Ctor(InputManager self) {
            self.m_compositeBindingLookup = new Dictionary<Guid, List<Guid>>();
            self.OnControllerChange = new Callback<ELocalPlayerId, InputManager.EControlType>();
            self.OnGlyphChange = new Callback<ELocalPlayerId>();
        }

        [Restores("Core.Input.InputManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(InputManager self) { }

        [Restores("Core.Input.InputManager", "OnDestroy")]
        public static void OnDestroy(InputManager self) {
            if (self.m_playerInputManager == null) return;
            self.m_playerInputManager.onPlayerJoined -= self.HandleOnPlayerJoined;
            self.m_playerInputManager.onPlayerLeft -= self.HandleOnLocalPlayerLeft;
        }

        [Restores("Core.Input.InputManager", "get_PlayerInputManager")]
        public static PlayerInputManager get_PlayerInputManager(InputManager self) => self.m_playerInputManager;

        [Restores("Core.Input.InputManager", "get_PrimaryPlayer")]
        public static PlayerWrapper_Local get_PrimaryPlayer(InputManager self) => Primary;

        [Restores("Core.Input.InputManager", "get_MouseModule")]
        public static MouseModule get_MouseModule(InputManager self) => InputManager.__bf_MouseModule(self);

        [Restores("Core.Input.InputManager", "set_MouseModule")]
        public static void set_MouseModule(InputManager self, MouseModule value) => InputManager.__bf_MouseModule(self) = value;

        [Restores("Core.Input.InputManager", "AddModulesInternal")]
        public static void AddModulesInternal(InputManager self) {
            InputManager.__bf_MouseModule(self) = new MouseModule();
            self.AddModule(InputManager.__bf_MouseModule(self));
            self.InitDefaultPlayer();
        }

        [Restores("Core.Input.InputManager", "InitDefaultPlayer")]
        public static void InitDefaultPlayer(InputManager self) {
            self.m_playerInputManager = self.GetComponent<PlayerInputManager>();
            self.m_playerInputManager.onPlayerJoined += self.HandleOnPlayerJoined;
            self.m_playerInputManager.onPlayerLeft += self.HandleOnLocalPlayerLeft;
            self.m_playerInputManager.JoinPlayer(0, -1, null, (InputDevice)null);
        }

        [Restores("Core.Input.InputManager", "TriggerControllerChange")]
        public static void TriggerControllerChange(InputManager self, ELocalPlayerId identifier, InputManager.EControlType controlType) => self.OnControllerChange.Invoke(identifier, controlType);

        [Restores("Core.Input.InputManager", "TriggerGlyphChange")]
        public static void TriggerGlyphChange(InputManager self, ELocalPlayerId identifier) => self.OnGlyphChange.Invoke(identifier);

        [Restores("Core.Input.InputManager", "OnPrimaryPlayerCreated")]
        public static void OnPrimaryPlayerCreated(InputManager self) {
            self.GenerateCompositeLookup();
            if (Primary != null) {
                self.DoInvertAB();
                GameOptions.RefreshAllOptions?.Invoke();
            }
            self.ApplyBindings();
        }

        [Restores("Core.Input.InputManager", "IsMouseActiveController")]
        public static bool IsMouseActiveController(InputManager self) {
            foreach (var id in Players.LocalPlayerIds)
                if (Players.m_localPlayers.TryGetValue(id, out var wrapper) && PlayerWrapper_Local.__bf_ActiveControllerType(wrapper) == InputManager.EControlType.MKB) return true;
            return false;
        }

        [Restores("Core.Input.InputManager", "PostInitInternal")]
        public static void PostInitInternal(InputManager self) {
            GameOptions.AddEventListener(EOptionsKeys.invert_ab, self.EVENT_OnInvertAB);
            GameOptions.AddEventListener(EOptionsKeys.clear_binds, self.EVENT_OnResetBinds);
        }

        [Restores("Core.Input.InputManager", "ApplyBinding")]
        public static void ApplyBinding(InputManager self, string json, InputActionReference reference) {
            foreach (var id in Players.LocalPlayerIds)
                if (Players.m_localPlayers.TryGetValue(id, out var wrapper)) wrapper.GetAction(reference).LoadBindingOverridesFromJson(json, true);
        }

        [Restores("Core.Input.InputManager", "ApplyBindingsForPlayer")]
        public static void ApplyBindingsForPlayer(InputManager self, PlayerWrapper_Local playerWrapperLocal) {
            foreach (var param in GameOptions.Options.GetParamsOfType(RebindParams)) {
                try {
                    if (!(param is OptionParam_RebindBase rebind)) continue;
                    var value = rebind.Value;
                    if (value == null || value.Length <= 0) continue;
                    playerWrapperLocal.GetAction(rebind.Action).LoadBindingOverridesFromJson(rebind.Value, true);
                } catch (Exception e) {
                    Log.Error(e.ToString(), null, null);
                    Debug.LogException(new Exception(string.Format("Unable to parse rebinds for {0}", ((OptionParam_RebindBase)param).Action)));
                }
            }
        }

        [Restores("Core.Input.InputManager", "ApplyBindings")]
        public static void ApplyBindings(InputManager self) {
            foreach (var param in GameOptions.Options.GetParamsOfType(RebindParams)) {
                var rebind = param as OptionParam_RebindBase;
                try {
                    if (rebind == null) continue;
                    var value = rebind.Value;
                    if (value == null || value.Length <= 0) continue;
                    rebind.Action.action.LoadBindingOverridesFromJson(rebind.Value, true);
                    foreach (var pair in Players.m_localPlayers) pair.Value.GetAction(rebind.Action).LoadBindingOverridesFromJson(rebind.Value, true);
                } catch (Exception e) {
                    Log.Error(e.ToString(), null, null);
                    Debug.LogException(new Exception(string.Format("Unable to parse rebinds for {0}", rebind.Action)));
                }
            }
        }

        [Restores("Core.Input.InputManager", "EVENT_OnResetBinds")]
        public static void EVENT_OnResetBinds(InputManager self, EOptionsKeys key) {
            foreach (var param in GameOptions.Options.GetParamsOfType(RebindParams)) {
                if (!(param is OptionParam_RebindBase rebind)) continue;
                var value = rebind.Value;
                if (value == null || value.Length <= 0) continue;
                foreach (var wrapper in Players.m_localPlayers.Values) wrapper.GetAction(rebind.Action).RemoveAllBindingOverrides();
                rebind.Action.action.RemoveAllBindingOverrides();
                rebind.Value = string.Empty;
            }
            self.DoInvertAB();
            GameOptions.Save();
        }

        [Restores("Core.Input.InputManager", "EVENT_OnInvertAB")]
        public static void EVENT_OnInvertAB(InputManager self, EOptionsKeys key) {
            if (Primary == null) return;
            self.DoInvertAB();
            GameOptions.RefreshAllOptions?.Invoke();
        }

        [Restores("Core.Input.InputManager", "DoInvertAB")]
        public static void DoInvertAB(InputManager self) {
            if (Primary == null) return;
            bool invert = GameOptions.Options.GetOption(EOptionsKeys.invert_ab, 0) == 1;
            foreach (var map in PlayerWrapper_Local.__bf_PlayerInput(Primary).actions.actionMaps)
                foreach (var action in map.actions)
                    foreach (var binding in InputManager.s_invertedBindings) self.Invert(action, binding, invert);
        }

        [Restores("Core.Input.InputManager", "Invert")]
        public static void Invert(InputManager self, InputAction action, InputBinding binding, bool invert) {
            if (invert) action.ApplyBindingOverride(binding);
            else action.RemoveBindingOverride(binding);
        }

        [Restores("Core.Input.InputManager", "GenerateCompositeLookup")]
        public static void GenerateCompositeLookup(InputManager self) {
            foreach (var map in PlayerWrapper_Local.__bf_PlayerInput(Primary).actions.actionMaps)
                foreach (var action in map.actions) {
                    var composite = Guid.Empty;
                    var parts = new List<Guid>();
                    foreach (var binding in action.bindings) {
                        if (binding.isComposite) {
                            if (composite != Guid.Empty) {
                                self.m_compositeBindingLookup.Add(composite, parts);
                                parts = new List<Guid>();
                            }
                            composite = binding.id;
                        } else if (binding.isPartOfComposite) parts.Add(binding.id);
                    }
                    if (composite != Guid.Empty) self.m_compositeBindingLookup.Add(composite, parts);
                }
        }

        [Restores("Core.Input.InputManager", "TryGetCompositeGuid")]
        public static bool TryGetCompositeGuid(InputManager self, Guid bindingGuid, out Guid guid) {
            foreach (var pair in self.m_compositeBindingLookup)
                if (pair.Value.Contains(bindingGuid)) { guid = pair.Key; return true; }
            guid = default;
            return false;
        }

        [Restores("Core.Input.InputManager", "GetCompositeForBinding")]
        public static string GetCompositeForBinding(InputManager self, Guid guid, out Guid compositeGuid) {
            compositeGuid = default;
            if (!self.TryGetCompositeGuid(guid, out compositeGuid)) return string.Empty;
            foreach (var binding in PlayerWrapper_Local.__bf_PlayerInput(Primary).actions.bindings)
                if (binding.id == compositeGuid) return binding.GetNameOfComposite();
            return string.Empty;
        }

        [Restores("Core.Input.InputManager", "GetCompositeChildGuid")]
        public static Guid GetCompositeChildGuid(InputManager self, Guid guid, int index) {
            if (!self.m_compositeBindingLookup.TryGetValue(guid, out var parts)) return Guid.Empty;
            if (index < 0 || index > parts.Count) return Guid.Empty;
            return parts[index];
        }

        [Restores("Core.Input.InputManager", "Hold")]
        public static void Hold(InputAction.CallbackContext context, ref bool value) {
            if (context.started) value = true;
            if (context.canceled) value = false;
        }

        [Restores("Core.Input.InputManager", "ClearBindingOverrides")]
        public static void ClearBindingOverrides(InputAction action, InputControlList<InputControl> controls) {
            foreach (var control in controls) {
                int index = action.GetBindingIndexForControl(control);
                if (index != -1) action.ApplyBindingOverride(index, "");
            }
        }

        [Restores("Core.Input.InputManager", "ClearBindingOverrides")]
        public static void ClearBindingOverrides(InputAction action, InputControlList<InputControl> controls, ref Dictionary<string, int> clearedBinds) {
            clearedBinds.Clear();
            foreach (var control in controls) {
                int index = action.GetBindingIndexForControl(control);
                if (index == -1) continue;
                clearedBinds.TryAdd(control.path, index);
                action.ApplyBindingOverride(index, "");
            }
        }

        [Restores("Core.Input.InputManager", "HandleOnLocalPlayerLeft")]
        public static void HandleOnLocalPlayerLeft(InputManager self, PlayerInput input) {
            var players = Players;
            if (players.TryGetWrapper(input, out PlayerWrapperBase wrapper)) players.DoRemovePlayer(wrapper, false);
        }

        [Restores("Core.Input.InputManager", "HandleOnPlayerJoined")]
        public static void HandleOnPlayerJoined(InputManager self, PlayerInput input) {
            var wrapper = input.GetComponent<PlayerWrapper_Local>();
            PlayerWrapper_Local.__bf_PlayerInput(wrapper) = input;
            Players.LocalPlayerCreated(wrapper);
        }

        [Restores("Core.Input.InputManager", "GetActiveDevices")]
        public static ReadOnlyArray<InputDevice> GetActiveDevices(InputManager self, ELocalPlayerId localId) {
            if (!Players.m_localPlayers.TryGetValue(localId, out var wrapper))
                throw new Exception(string.Format("Don't call GetActiveDevices on a non-local player: {0}", localId));
            return PlayerWrapper_Local.__bf_PlayerInput(wrapper).devices;
        }

        // Same test PlayerInputManager applies before letting an unpaired device join.
        [Restores("Core.Input.InputManager", "IsDeviceUsableWithPlayerActions")]
        public static bool IsDeviceUsableWithPlayerActions(InputDevice device) {
            var playerPrefab = SingletonManager<InputManager>.Instance.m_playerInputManager.playerPrefab;
            if (playerPrefab == null) return true;
            var playerInput = playerPrefab.GetComponentInChildren<PlayerInput>();
            if (playerInput == null) return true;
            var actions = playerInput.actions;
            if (actions == null) return true;
            if (actions.controlSchemes.Count > 0) {
                using (var unpaired = InputUser.GetUnpairedInputDevices())
                    return InputControlScheme.FindControlSchemeForDevices(unpaired, actions.controlSchemes, mustIncludeDevice: device) != null;
            }
            foreach (var map in actions.actionMaps)
                if (map.IsUsableWithDevice(device)) return true;
            return false;
        }

        [Restores("Core.Input.InputManager", "GetGlyphForText")]
        public static string GetGlyphForText(InputManager self, string key, ELocalPlayerId playerId) {
            if (Players.m_localPlayers.TryGetValue(playerId, out var wrapper)) return wrapper.m_glyphModule.GetGlyphForText(key);
            return key;
        }
    }
}
