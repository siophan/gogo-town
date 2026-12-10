using System;
using System.Collections.Generic;
using System.Linq;
using Core.Debugging;
using Core.Input;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace GGT.Recovery.Input {
    // Input glyph system (prompt key icons / keyboard key names), translated from native code
    // (Recovery/isil-annotated/Glyph/*.txt). Adapter: glyph defs load synchronously through ExportedAssets
    // because the export has no working Addressables catalog (native uses Addressables.LoadAssetAsync).
    public static class RestoredInputGlyphModule {
        const string Gamepad = "<Gamepad>", Mouse_ = "<Mouse>", Keyboard_ = "<Keyboard>";

        [Restores("Core.Input.Modules.InputGlyphModule", "Init")]
        public static void Init(InputGlyphModule self) => InputGlyphModule.Instance = self;

        [Restores("Core.Input.Modules.InputGlyphModule", "get_Fallback")]
        public static InputGlyphDef.Ref get_Fallback(InputGlyphModule self) => self.m_fallback;

        [Restores("Core.Input.Modules.InputGlyphModule", "get_InputGlyphs")]
        public static InputGlyphDef.Ref[] get_InputGlyphs(InputGlyphModule self) => self.m_inputGlyphs;

        [Restores("Core.Input.Modules.InputGlyphModule", "GetLayout")]
        public static string GetLayout(InputDevice a_device) => a_device.layout ?? string.Empty;

        [Restores("Core.Input.Modules.InputGlyphModule", "GetInputSprite")]
        public static Sprite GetInputSprite(InputGlyphModule self, InputDevice a_device) {
            if (a_device is Mouse) return self.m_mkbIcon;
            var layout = GetLayout(a_device);
            if (self.m_inputIcons == null) return null;
            foreach (var icon in self.m_inputIcons)
                foreach (var candidate in icon.Layouts)
                    if (InputSystem.IsFirstLayoutBasedOnSecond(layout, candidate)) return icon.Icon;
            return self.m_defaultIcon;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "TryGetKBPrompt")]
        public static bool TryGetKBPrompt(InputGlyphModule self, InputAction a_action, out string a_value) {
            a_value = string.Empty;
            if (a_action == null || a_action.controls.Count == 0) return false;
            foreach (var control in a_action.controls) {
                if (!(control.device is Keyboard)) continue;
                a_value = control.displayName;
                return true;
            }
            return false;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetKBPrompt")]
        public static string GetKBPrompt(InputGlyphModule self, InputActionReference a_reference) {
            if (!a_reference) return null;
            self.TryGetKBPrompt(a_reference.action, out var value);
            return value;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetKBPrompt")]
        public static string GetKBPrompt(InputGlyphModule self, PlayerWrapper_Local a_player, InputActionReference a_reference) {
            if (!a_reference) return null;
            return self.TryGetKBPrompt(ResolveAction(a_player, a_reference), out var value) ? value : string.Empty;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "TryGetBinding")]
        public static bool TryGetBinding(InputGlyphModule self, Guid a_guid, InputActionReference a_reference, out InputBinding a_binding) {
            foreach (var binding in a_reference.action.bindings) {
                if (binding.id != a_guid) continue;
                a_binding = binding;
                return true;
            }
            a_binding = default;
            return false;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetGlyph")]
        public static Sprite GetGlyph(PlayerWrapper_Local a_player, InputActionReference a_reference) {
            if (!a_reference) return null;
            var action = ResolveAction(a_player, a_reference);
            return InputGlyphModule.GetGlyph(a_player.m_glyphModule.ActiveGlyphs, a_player.LocalId, action);
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetGlyph")]
        public static Sprite GetGlyph(InputGlyphDef a_glyphDef, ELocalPlayerId a_localId, InputAction a_action) {
            if (a_action == null || a_action.bindings.Count == 0) return null;
            foreach (var control in a_action.controls) {
                var sprite = InputGlyphModule.GetGlyph(a_glyphDef, a_localId, control.path);
                if (sprite) return sprite;
            }
            return null;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetGlyph")]
        public static Sprite GetGlyph(InputGlyphDef a_glyphDef, ELocalPlayerId a_localId, string a_path) {
            if (!a_glyphDef) return null;
            // Inlined InputManager.GetActiveDevices(a_localId).
            if (!PlayerManager.Instance.m_localPlayers.TryGetValue(a_localId, out var player))
                throw new Exception(string.Format("Don't call GetActiveDevices on a non-local player: {0}", a_localId));
            var devices = player.PlayerInput.devices;
            if (devices.Count == 0) return null;
            var path = a_path.Substring(1, a_path.Length - 1);
            path = path.Substring(path.IndexOf('/'));
            foreach (var device in devices) {
                var sprite = a_glyphDef.GetSprite(device.layout ?? string.Empty, path);
                if (sprite) return sprite;
            }
            return null;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetGlyph")]
        public static Sprite GetGlyph(InputGlyphDef a_glyphDef, InputAction a_action) {
            if (a_action == null) return null;
            foreach (var binding in a_action.bindings) {
                var path = binding.path;
                if (a_glyphDef is GamepadGlyphDef && !path.StartsWith(Gamepad)) continue;
                if (a_glyphDef is MouseGlyphDef && !path.StartsWith(Mouse_)) continue;
                var sprite = a_glyphDef.GetSprite(string.Empty, path);
                if (sprite) return sprite;
            }
            return null;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "GetGlyphForControl")]
        public static bool GetGlyphForControl(InputGlyphModule self, InputDevice a_activeDevice, out InputGlyphDef.Ref a_ref) {
            if (self.m_inputGlyphs != null) {
                var layout = GetLayout(a_activeDevice);
                foreach (var glyph in self.m_inputGlyphs) {
                    if (!glyph.Layouts.Contains(layout)) continue;
                    a_ref = glyph;
                    return true;
                }
            }
            a_ref = default;
            return false;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "HasGlyph")]
        public static bool HasGlyph(InputGlyphDef a_def, InputManager.EControlType a_controlType, InputBinding a_binding) {
            if (a_controlType == InputManager.EControlType.MKB) return true;
            var path = a_binding.overridePath ?? a_binding.path;
            if (string.IsNullOrEmpty(path)) return false;
            return a_def.GetSprite(string.Empty, path.Substring(path.IndexOf('/') + 1)) != null;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "SetGlyph")]
        public static RectTransform SetGlyph(InputGlyphDef a_def, InputManager.EControlType a_controlType, InputAction a_action, InputBinding a_binding,
            ref Image a_sprite, ref RectTransform a_keyboardContainer, ref TextMeshProUGUI a_keyboardPrompt, out bool a_hasSprite, out bool a_hasKeyboard) {
            var path = a_binding.overridePath ?? a_binding.path;
            bool isKeyboard = path.StartsWith(Keyboard_);
            int slash = path.IndexOf('/');
            a_sprite.sprite = isKeyboard ? null : a_def.GetSprite(string.Empty, path.Substring(slash + 1));
            bool isMouse = a_sprite.sprite && path.StartsWith(Mouse_);
            var rect = a_sprite.rectTransform;
            a_hasKeyboard = false;
            if (a_controlType == InputManager.EControlType.MKB && !isMouse) {
                rect = a_keyboardContainer;
                a_keyboardPrompt.text = a_binding.ToDisplayString(out _, out _, default, Keyboard.current);
                a_hasKeyboard = true;
            }
            ApplyVisibility(a_sprite, a_keyboardContainer, a_hasKeyboard, out a_hasSprite);
            return rect;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "SetGlyph")]
        public static RectTransform SetGlyph(InputGlyphDef a_def, InputManager.EControlType a_controlType, InputAction a_action,
            ref Image a_sprite, ref RectTransform a_keyboardContainer, ref TextMeshProUGUI a_keyboardPrompt, out bool a_hasSprite, out bool a_hasKeyboard) {
            a_sprite.sprite = InputGlyphModule.GetGlyph(a_def, a_action);
            var rect = a_sprite.rectTransform;
            a_hasKeyboard = false;
            if (a_controlType == InputManager.EControlType.MKB && InputGlyphModule.Instance.TryGetKBPrompt(a_action, out var value)) {
                rect = a_keyboardContainer;
                a_keyboardPrompt.text = value;
                a_hasKeyboard = true;
            }
            ApplyVisibility(a_sprite, a_keyboardContainer, a_hasKeyboard, out a_hasSprite);
            return rect;
        }

        [Restores("Core.Input.Modules.InputGlyphModule", "SetGlyph")]
        public static RectTransform SetGlyph(PlayerWrapper_Local a_wrapperLocal, InputActionReference a_action,
            ref Image a_sprite, ref RectTransform a_keyboardContainer, ref TextMeshProUGUI a_keyboardPrompt, out bool a_hasSprite, out bool a_hasKeyboard) {
            InputAction action = null;
            if (a_action) {
                action = ResolveAction(a_wrapperLocal, a_action);
                a_sprite.sprite = InputGlyphModule.GetGlyph(a_wrapperLocal.m_glyphModule.ActiveGlyphs, a_wrapperLocal.LocalId, action);
            } else {
                a_sprite.sprite = null;
            }
            var rect = a_sprite.rectTransform;
            a_hasKeyboard = false;
            if (a_wrapperLocal.ActiveControllerType == InputManager.EControlType.MKB
                && InputGlyphModule.Instance.TryGetKBPrompt(action, out var value)) {
                rect = a_keyboardContainer;
                a_keyboardPrompt.text = value;
                a_hasKeyboard = true;
            }
            ApplyVisibility(a_sprite, a_keyboardContainer, a_hasKeyboard, out a_hasSprite);
            return rect;
        }

        // The player's own copy of the referenced action (native: PlayerInput.actions.FindAction(new Guid(action.m_Id))).
        static InputAction ResolveAction(PlayerWrapper_Local a_player, InputActionReference a_reference) {
            var asset = a_player.PlayerInput.actions;
            var action = a_reference.action;
            return asset.FindAction(action.id);
        }

        // Shared tail of the SetGlyph overloads.
        static void ApplyVisibility(Image a_sprite, RectTransform a_keyboardContainer, bool a_hasKeyboard, out bool a_hasSprite) {
            a_hasSprite = a_sprite.sprite != null;
            a_sprite.gameObject.SetActive(a_hasSprite);
            a_keyboardContainer.gameObject.SetActive(a_hasKeyboard);
            a_sprite.enabled = a_sprite.sprite != null;
        }
    }

    public static class RestoredInputGlyphDef {
        [Restores("Core.Input.InputGlyphDef", "get_Glyphs")]
        public static List<InputGlyphDef.GlyphDef> get_Glyphs(InputGlyphDef self) => self.m_list;

        [Restores("Core.Input.InputGlyphDef", "GetSprite")]
        public static Sprite GetSprite(InputGlyphDef self, string a_layout, string a_path) {
            // Adapter: the static constructor that creates s_glyphCache is not restored.
            var cache = InputGlyphDef.s_glyphCache ??= new Dictionary<InputGlyphDef, Dictionary<string, Sprite>>();
            if (cache.TryGetValue(self, out var perDef) && perDef.TryGetValue(a_path, out var cached)) return cached;
            var sprite = self.GetSpriteFromPath(a_layout, a_path);
            if (sprite) {
                cache.TryAdd(self, new Dictionary<string, Sprite>());
                cache[self][a_path] = sprite;
            }
            return sprite;
        }

        [Restores("Core.Input.InputGlyphDef", "GetSpriteFromPath")]
        public static Sprite GetSpriteFromPath(InputGlyphDef self, string a_layout, string a_path) {
            if (self.m_list == null) return null;
            foreach (var glyph in self.m_list)
                if (glyph.ControlPath != null && glyph.ControlPath.EndsWith(a_path)) return glyph.Sprite;
            if (a_path == null) return null;
            var name = a_path.Substring(a_path.LastIndexOf('/') + 1);
            foreach (var glyph in self.m_list)
                if (glyph.ControlName == name) return glyph.Sprite;
            return null;
        }
    }

    public static class RestoredPlayerWrapperGlyphModule {
        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "HandleOnControlsChange")]
        public static void HandleOnControlsChange(PlayerWrapperGlyphModule self, InputManager.EControlType a_type) => self.RefreshGlyphs();

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "RefreshGlyphs")]
        public static void RefreshGlyphs(PlayerWrapperGlyphModule self) {
            var player = self.LocalSource;
            if (player == null || !player.PlayerInput) return;
            var devices = player.PlayerInput.devices;
            if (devices.Count == 0) return;
            var module = InputGlyphModule.Instance;
            if (!module.GetGlyphForControl(devices[0], out var glyphRef)) glyphRef = module.m_fallback;
            if (!glyphRef.Layouts.Contains(self.ActiveGlyphRef)) self.SetActiveGlyph(glyphRef);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "SetActiveGlyph")]
        public static void SetActiveGlyph(PlayerWrapperGlyphModule self, InputGlyphDef.Ref a_ref) {
            self.ActiveGlyphRef = a_ref.Layouts[0];
            self.OnGlyphsLoaded(LoadDef(a_ref, "Unable to load glyphs"));
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "OnGlyphsLoaded")]
        public static void OnGlyphsLoaded(PlayerWrapperGlyphModule self, AsyncOperationHandle<InputGlyphDef> a_obj) {
            if (a_obj.Status != AsyncOperationStatus.Succeeded) throw new Exception("Unable to load glyphs");
            self.OnGlyphsLoaded(a_obj.Result);
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "OnGlyphsLoaded")]
        public static void OnGlyphsLoaded(PlayerWrapperGlyphModule self, InputGlyphDef a_obj) {
            self.ActiveGlyphs = a_obj;
            if (a_obj is MouseGlyphDef) self.m_mkbDef = a_obj;
            else if (a_obj is GamepadGlyphDef) self.m_lastControllerDef = a_obj;
            if (self.Source is PlayerWrapper_Local local) {
                var input = InputManager.Instance;
                if (input && input.OnGlyphChange != null) input.OnGlyphChange.Invoke(local.LocalId);
            }
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "GetGlyphForText")]
        public static string GetGlyphForText(PlayerWrapperGlyphModule self, string a_key) {
            var player = self.LocalSource;
            var action = player.PlayerInput.actions.FindAction(a_key);
            if (action == null) Log.Error("Unable to find action " + a_key);
            var sprite = InputGlyphModule.GetGlyph(self.ActiveGlyphs, player.LocalId, action);
            if (sprite) return "<sprite name=\"" + sprite.name + "\">";
            if (player.ActiveControllerType == InputManager.EControlType.MKB
                && InputGlyphModule.Instance.TryGetKBPrompt(action, out var value))
                return "<style=\"input\">" + value + "</style>";
            return a_key;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "GetMKBDef")]
        public static InputGlyphDef GetMKBDef(PlayerWrapperGlyphModule self) {
            if (self.m_mkbDef) return self.m_mkbDef;
            if (!InputGlyphModule.Instance.GetGlyphForControl(Mouse.current, out var glyphRef)) throw new Exception("Unable to load mouse glyphs...");
            self.m_mkbDef = LoadDef(glyphRef, "Unable to load mouse glyphs...");
            return self.m_mkbDef;
        }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "GetLastControllerDef")]
        public static InputGlyphDef GetLastControllerDef(PlayerWrapperGlyphModule self) {
            if (self.m_lastControllerDef) return self.m_lastControllerDef;
            self.m_lastControllerDef = LoadDef(InputGlyphModule.Instance.m_fallback, "Unable to load fallback glyphs...");
            return self.m_lastControllerDef;
        }

        // Adapter for Addressables.LoadAssetAsync<InputGlyphDef>(ref.AssetReference).WaitForCompletion().
        static InputGlyphDef LoadDef(InputGlyphDef.Ref a_ref, string a_error) {
            try { return ExportedAssets.Load<InputGlyphDef>(a_ref.AssetReference); }
            catch (Exception e) { throw new Exception(a_error, e); }
        }
    }
}
