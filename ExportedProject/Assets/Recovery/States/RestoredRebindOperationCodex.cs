using System;
using Core.Input;
using Core.Localization;
using Core.UI.Menus.Rebind;
using Core.UI.PlayerModules;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using BindingOperation = UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation;

namespace GGT.Recovery.States
{
    public static class RestoredRebindOperationCodex
    {
        private const string Target = "Core.Input.RebindOperation";

        [Restores(Target, ".cctor")]
        public static void Initialize()
        {
            RebindOperation.OnBindComplete = new Callback();
        }

        [Restores(Target, "get_IsInProgress")]
        public static bool IsInProgress()
        {
            return RebindOperation.s_bindingOperation != null;
        }

        [Restores(Target, "get_CurrentAction")]
        public static InputAction CurrentAction()
        {
            return RebindOperation.s_bindingOperation == null
                ? null
                : RebindOperation.s_bindingOperation.action;
        }

        [Restores(Target, "get_CurrentBindIndex")]
        public static int CurrentBindIndex()
        {
            return RebindOperation.s_bindingIndex;
        }

        [Restores(Target, "StartBind")]
        public static bool StartForControlType(
            InputAction action,
            LocalizedString displayText,
            InputManager.EControlType controlType,
            int bindingIndex)
        {
            RebindOperation.DisplayText = displayText;
            if ((int)controlType == 1)
            {
                return RebindOperation.StartBind(action, displayText, "Keyboard&Mouse", bindingIndex);
            }
            if ((int)controlType == 2)
            {
                return RebindOperation.StartBind(action, displayText, "Gamepad", bindingIndex);
            }
            return false;
        }

        [Restores(Target, "StartBind")]
        public static bool StartForGroup(
            InputAction action,
            LocalizedString displayText,
            string group,
            int bindingIndex)
        {
            if (unchecked(Time.frameCount - RebindOperation.s_lastRebindOperation) < 5)
            {
                return false;
            }
            RebindOperation.DisplayText = displayText;
            if (RebindOperation.s_bindingOperation != null)
            {
                return false;
            }

            RebindOperation.Log(string.Format("Start Bind: {0} with group {1}", action, group));
            RebindOperation.s_wasEnabled = action.enabled;
            if (RebindOperation.s_wasEnabled)
            {
                action.Disable();
            }
            RebindOperation.s_currentBindAction = action;
            RebindOperation.s_bindingIndex = bindingIndex;
            RebindOperation.IsGamepad = group == "Gamepad";
            string cancelPath = RebindOperation.IsGamepad
                ? RebindOperation.GAMEPAD_CANCEL
                : RebindOperation.KEYBOARD_CANCEL;
            RebindOperation.s_bindingOperation = action.PerformInteractiveRebinding(bindingIndex)
                .WithBindingGroup(group)
                .WithCancelingThrough(cancelPath)
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Pointer>/delta")
                .WithControlsExcluding("<Gamepad>/leftStick/*")
                .WithControlsExcluding("<Gamepad>/rightStick/*");
            RebindOperation.s_bindingOperation.OnComplete(RebindOperation.EVENT_OnBindingComplete);
            RebindOperation.s_bindingOperation.OnCancel(RebindOperation.EVENT_OnBindingComplete);
            RebindOperation.s_bindingOperation.OnPotentialMatch(RebindOperation.EVENT_OnPotentialMatch);
            RebindOperation.s_bindingOperation = RebindOperation.s_bindingOperation.Start();
            IUIStack.OpenPrimary<UIMenu_Bind>(null);
            return true;
        }

        [Restores(Target, "EVENT_OnPotentialMatch")]
        public static void PotentialMatch(BindingOperation operation)
        {
            try
            {
                for (int index = operation.candidates.Count - 1; index >= 0; index--)
                {
                    InputControl candidate = operation.candidates[index];
                    if (!(candidate.device is Gamepad) && RebindOperation.IsGamepad
                        || candidate.device is Gamepad && !RebindOperation.IsGamepad
                        || candidate.path == RebindOperation.GAMEPAD_CANCEL
                        || candidate.path == RebindOperation.KEYBOARD_CANCEL)
                    {
                        operation.RemoveCandidate(candidate);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        [Restores(Target, "EVENT_OnBindingComplete")]
        public static void BindingComplete(BindingOperation operation)
        {
            RebindOperation.EndBind();
        }

        [Restores(Target, "Cancel")]
        public static void Cancel()
        {
            if (RebindOperation.s_bindingOperation == null)
            {
                return;
            }
            RebindOperation.s_bindingOperation.Cancel();
            IUIStack.ClosePrimary<UIMenu_Bind>();
        }

        [Restores(Target, "EndBind")]
        public static void EndBind()
        {
            IUIStack.ClosePrimary<UIMenu_Bind>();
            RebindOperation.s_bindingOperation.Dispose();
            RebindOperation.s_bindingOperation = null;
            if (RebindOperation.s_wasEnabled)
            {
                RebindOperation.s_currentBindAction.Enable();
            }
            RebindOperation.s_wasEnabled = false;
            RebindOperation.s_lastRebindOperation = Time.frameCount;
            RebindOperation.OnBindComplete?.Invoke();
            RebindOperation.OnBindComplete?.Clear();
        }
    }
}
