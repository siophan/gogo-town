using System;
using System.Collections.Generic;
using Core.Input;
using Core.Input.SteamInput;
using Core.Options;
using Steamworks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/{InputGlyphDef,InputLayoutAttribute,InputManager,InputRebindHelper,InvertableComposite,
    // UIModule,BaseSlothSteamController,SlothSteamController,SlothArrayHelpers}.txt.
    public static class R10InputCore
    {
        const string NS = "Core.Input.";

        // ---------------------------------------------------------------- InputGlyphDef / InputLayoutAttribute

        [Restores(NS + "InputGlyphDef", ".cctor")]
        public static void GlyphDef_cctor()
        {
            InputGlyphDef.s_glyphCache = new Dictionary<InputGlyphDef, Dictionary<string, Sprite>>();
        }

        [Restores(NS + "InputLayoutAttribute", ".ctor")]
        public static void LayoutAttribute_ctor(InputLayoutAttribute self, string a_layoutType)
        {
            InputLayoutAttribute.__bf_LayoutType(self) = a_layoutType;
        }

        // ---------------------------------------------------------------- InputManager

        [Restores(NS + "InputManager", "Print")]
        public static string InputManager_Print(InputDevice a_device)
        {
            object[] args = new object[8]; // approx: device getters below are inlined field reads in native
            args[0] = a_device;
            args[1] = a_device.deviceId;
            args[2] = a_device.name;
            args[3] = a_device.native;
            args[4] = a_device.synthetic;
            args[5] = a_device.remote;
            args[6] = a_device.layout;
            args[7] = a_device.description;
            // approx: inlined String.Format(string, params object[]) (new ParamsArray(args) + String.FormatHelper, mscorlib private)
            return string.Format("[{0} : id:{1} name:{2}, native:{3}, Synthetic:{4}, Remote:{5}, Layout:{6}, description:{7}]", args);
        }

        [Restores(NS + "InputManager", "RemoveBindingOverride")]
        public static void InputManager_RemoveBindingOverride(InputAction a_action, InputControlList<InputControl> a_controls,
            Dictionary<string, int> a_clearedBinds)
        {
            foreach (InputControl control in a_controls)
            {
                int bindingIndex;
                if (a_clearedBinds.TryGetValue(control.path, out bindingIndex))
                    a_action.RemoveBindingOverride(bindingIndex); // approx: inlined InputActionRebindingExtensions.RemoveBindingOverride(action, int)
            }
        }

        // ---------------------------------------------------------------- InputRebindHelper

        [Restores(NS + "InputRebindHelper", "BeginRebind")]
        public static void RebindHelper_BeginRebind(PlayerInput a_input, InputActionReference a_reference)
        {
            InputActionAsset asset = a_input.actions; // approx: inlined PlayerInput.actions
            Guid id = a_reference.action.id; // approx: inlined InputAction.id (GenerateId + new Guid)
            asset.FindAction(id)
                .PerformInteractiveRebinding(-1)
                .WithControlsExcluding("Mouse")
                .OnMatchWaitForAnother(0.1f) // approx: inlined (m_WaitSecondsAfterMatch = 0.1f)
                .Start();
        }

        // ---------------------------------------------------------------- InvertableComposite

        [Restores(NS + "InvertableComposite", "ReadValue")]
        public static float Invertable_ReadValue(InvertableComposite self, ref InputBindingCompositeContext context)
        {
            if (GameOptions.Options.GetOption(EOptionsKeys.invert_ab, 0) == 1)
                return context.ReadValue<float>(self.invertedControl);
            return context.ReadValue<float>(self.defaultControl);
        }

        [Restores(NS + "InvertableComposite", "EvaluateMagnitude")]
        public static float Invertable_EvaluateMagnitude(InvertableComposite self, ref InputBindingCompositeContext context)
        {
            return self.ReadValue(ref context); // native: tail call through vtable +472 of this = slot 10 = InvertableComposite.ReadValue (typeinfo.sh)
        }

        [Restores(NS + "InvertableComposite", ".cctor")]
        public static void Invertable_cctor()
        {
            InputSystem.RegisterBindingComposite<InvertableComposite>("Invertable"); // approx: inlined RegisterBindingComposite<T>(name) (= RegisterBindingComposite(typeof(T), name))
        }

        // ---------------------------------------------------------------- UIModule

        [Restores(NS + "UIModule", "Process")]
        public static void UIModule_Process(UIModule self)
        {
            self.__base_Process();
        }

        // ---------------------------------------------------------------- SteamInput

        [Restores(NS + "SteamInput.BaseSlothSteamController", "get_deviceMatcher")]
        public static InputDeviceMatcher BaseSloth_get_deviceMatcher()
        {
            return new InputDeviceMatcher().WithInterface("Steam", true); // native: zero-initialised stack struct, literal "Steam", true
        }

        [Restores(NS + "SteamInput.BaseSlothSteamController", "RuntimeInitializeOnLoad")]
        public static void BaseSloth_RuntimeInitializeOnLoad()
        {
            // native inlines get_deviceMatcher
            InputDeviceMatcher? matcher = new InputDeviceMatcher().WithInterface("Steam", true);
            InputSystem.RegisterLayout<BaseSlothSteamController>(null, matcher);
        }

        [Restores(NS + "SteamInput.SlothSteamController", "GetControllerType")]
        public static SlothSteamController SlothSteam_GetControllerType(ESteamInputType a_inputType)
        {
            // native: (uint)a_inputType <= 14 (cmp 0xe; ja), then == 15 || == 255, else out of range. Members 0..14 are exactly
            // the cases below (ESteamInputType has one member per value 0..15 and 255), so the case list is equivalent.
            switch (a_inputType)
            {
                case ESteamInputType.k_ESteamInputType_Unknown:
                case ESteamInputType.k_ESteamInputType_SteamController:
                case ESteamInputType.k_ESteamInputType_XBox360Controller:
                case ESteamInputType.k_ESteamInputType_XBoxOneController:
                case ESteamInputType.k_ESteamInputType_GenericGamepad:
                case ESteamInputType.k_ESteamInputType_PS4Controller:
                case ESteamInputType.k_ESteamInputType_AppleMFiController:
                case ESteamInputType.k_ESteamInputType_AndroidController:
                case ESteamInputType.k_ESteamInputType_SwitchJoyConPair:
                case ESteamInputType.k_ESteamInputType_SwitchJoyConSingle:
                case ESteamInputType.k_ESteamInputType_SwitchProController:
                case ESteamInputType.k_ESteamInputType_MobileTouch:
                case ESteamInputType.k_ESteamInputType_PS3Controller:
                case ESteamInputType.k_ESteamInputType_PS5Controller:
                case ESteamInputType.k_ESteamInputType_SteamDeckController:
                    return new BaseSlothSteamController();
                case ESteamInputType.k_ESteamInputType_Count:
                case ESteamInputType.k_ESteamInputType_MaximumPossibleValue:
                    throw new Exception(string.Format("Invalid input {0}", a_inputType));
                default:
                    throw new ArgumentOutOfRangeException("a_inputType", a_inputType, null);
            }
        }

        [Restores(NS + "SteamInput.SlothArrayHelpers", "AppendWithCapacity")]
        public static int SlothArray_AppendWithCapacity<TValue>(ref TValue[] array, ref int count, TValue value, int capacityIncrement)
        {
            if (array == null)
            {
                array = new TValue[capacityIncrement];
                array[0] = value;
                count++;
                return 0;
            }
            int capacity = array.Length;
            if (capacity == count)
                Array.Resize(ref array, capacity + capacityIncrement); // approx: unverified, method rgctx slot +24 called with (ref array, Length + capacityIncrement) assumed to be Array.Resize<TValue> (same signature and body as UnityEngine.InputSystem.Utilities.ArrayHelpers.AppendWithCapacity)
            int index = count;
            array[index] = value;
            count++;
            return index;
        }

        [Restores(NS + "SteamInput.SlothArrayHelpers", "EraseAtByMovingTail")]
        public static void SlothArray_EraseAtByMovingTail<TValue>(TValue[] array, ref int count, int index)
        {
            if (index != count - 1)
                array[index] = array[count - 1];
            if (count >= 1)
                array[count - 1] = default(TValue);
            count--;
        }
    }
}
