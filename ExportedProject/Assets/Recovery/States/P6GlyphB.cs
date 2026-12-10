using System;
using Core.GameData;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Options.ParamTypes;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par6, area "glyph" (part B): debug IMGUI of Core.Options.ParamTypes and Core.GameData.
    // Translated from the native code (Ghidra pseudocode cross-checked with ISIL; float constants read with pe_read.py).
    public static class P6GlyphB {
        // Native: GUILayout.Label("Not Implemented").
        [Restores("Core.GameData.GameData", "DrawDebug")]
        public static void GameData_DrawDebug(GameData self, float a_width) {
            GUILayout.Label("Not Implemented", Array.Empty<GUILayoutOption>());
        }

        // Native: a button with the display text; the result is ignored.
        [Restores("Core.Options.ParamTypes.OptionParam_Action", "DrawGUI")]
        public static void OptionParam_Action_DrawGUI(OptionParam_Action self, OptionParamBase.BoolDelegate a_joystickTest) {
            GUILayout.Button(self.DisplayText.GetTranslation(ELocalPlayerId.None), Array.Empty<GUILayoutOption>());
        }

        // Native: toggle; the value flips when the toggle changed or the joystick test fires.
        [Restores("Core.Options.ParamTypes.OptionParam_Bool", "DrawGUI")]
        public static void OptionParam_Bool_DrawGUI(OptionParam_Bool self, OptionParamBase.BoolDelegate joystickTest) {
            bool toggled = GUILayout.Toggle(self.Value, self.DisplayText.GetTranslation(ELocalPlayerId.None), Array.Empty<GUILayoutOption>());
            bool joystick = joystickTest();
            if ((toggled != self.Value) | joystick) {
                self.Value = !self.Value;
            }
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Float", "DrawGUI")]
        public static void OptionParam_Float_DrawGUI(OptionParam_Float self, OptionParamBase.BoolDelegate joystickTest) {
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label(self.DisplayText.GetTranslation(ELocalPlayerId.None), new GUILayoutOption[] { GUILayout.Width(100f) });
            GUI.enabled = self.Value > 0f;
            if (GUILayout.Button("-", new GUILayoutOption[] { GUILayout.Width(30f) }) || joystickTest()) {
                self.Value = self.Value - 0.05f;
            }
            GUILayout.Label(self.Value.ToString(), new GUILayoutOption[] { GUILayout.Width(100f) });
            GUI.enabled = self.Value < 1f;
            if (GUILayout.Button("+", new GUILayoutOption[] { GUILayout.Width(30f) }) || joystickTest()) {
                self.Value = self.Value + 0.05f;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal(); // native: inlined GUILayoutUtility.EndLayoutGroup()
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Int", "DrawGUI")]
        public static void OptionParam_Int_DrawGUI(OptionParam_Int self, OptionParamBase.BoolDelegate joystickTest) {
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label(self.DisplayText.GetTranslation(ELocalPlayerId.None), new GUILayoutOption[] { GUILayout.Width(100f) });
            if (GUILayout.Button("-", new GUILayoutOption[] { GUILayout.Width(50f) }) || joystickTest()) {
                self.Value = self.Value - 1;
            }
            GUILayout.Label(self.Value.ToString(), new GUILayoutOption[] { GUILayout.Width(100f) });
            if (GUILayout.Button("+", new GUILayoutOption[] { GUILayout.Width(50f) }) || joystickTest()) {
                self.Value = self.Value + 1;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal(); // native: inlined GUILayoutUtility.EndLayoutGroup()
        }

        [Restores("Core.Options.ParamTypes.OptionParam_IntLabels", "DrawGUI")]
        public static void OptionParam_IntLabels_DrawGUI(OptionParam_IntLabels self, OptionParamBase.BoolDelegate joystickTest) {
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label(self.DisplayText.GetTranslation(ELocalPlayerId.None), new GUILayoutOption[] { GUILayout.Width(100f) });
            if (GUILayout.Button("-", new GUILayoutOption[] { GUILayout.Width(50f) }) || joystickTest()) {
                self.Value = self.Value - 1;
            }
            string number = self.Value.ToString();
            LocalizedString[] labels = self.Labels;
            string text = number + " " + labels[self.Value].GetTranslation(ELocalPlayerId.None);
            GUILayout.Label(text, new GUILayoutOption[] { GUILayout.Width(100f) });
            if (GUILayout.Button("+", new GUILayoutOption[] { GUILayout.Width(50f) }) || joystickTest()) {
                self.Value = self.Value + 1;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal(); // native: inlined GUILayoutUtility.EndLayoutGroup()
        }
    }
}
