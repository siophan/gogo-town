using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Debugging;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par7, area "utils" (part A): Core.Utils.GUIStyleHelper, GUIHelper, GUILayoutHelper (IMGUI helpers) and ValidationHelper.
    // Translated from Ghidra pseudocode / ISIL / objdis of the native code.
    public static class P7UtilsA {
        const string GSH = "Core.Utils.GUIStyleHelper";
        const string GH = "Core.Utils.GUIHelper";
        const string GLH = "Core.Utils.GUILayoutHelper";
        const string VH = "Core.Utils.ValidationHelper";

        // ---------------------------------------------------------------- GUIStyleHelper

        [Restores(GSH, ".cctor")]
        public static void GUIStyleHelper_cctor() {
            // approx: static readonly fields written by reflection (the helper is not the type's own static constructor)
            Type t = typeof(GUIStyleHelper);
            t.GetField("COLOUR_WHITE_ALPHA", BindingFlags.Public | BindingFlags.Static).SetValue(null, new Color(1f, 1f, 1f, 0.2f));
            t.GetField("COLOUR_ALTERNATE_ROW", BindingFlags.Public | BindingFlags.Static).SetValue(null, new Color(0f, 0f, 0f, 0.2f));
            t.GetField("COLOUR_RED", BindingFlags.Public | BindingFlags.Static).SetValue(null, new Color(0.87f, 0.27f, 0.33f, 1f));
            t.GetField("COLOUR_RED_ALPHA", BindingFlags.Public | BindingFlags.Static).SetValue(null, new Color(0.87f, 0.27f, 0.33f, 0.15f));
        }

        [Restores(GSH, "get_NoPadding")]
        public static GUIStyle GUIStyleHelper_get_NoPadding() {
            if (GUIStyleHelper.__f_m_noPadding() == null) {
                GUIStyleHelper.__f_m_noPadding() = new GUIStyle((GUIStyle)"Box");
                GUIStyleHelper.__f_m_noPadding().border = new RectOffset(0, 0, 0, 0);
                GUIStyleHelper.__f_m_noPadding().padding = new RectOffset(0, 0, 0, 0);
                GUIStyleHelper.__f_m_noPadding().margin = new RectOffset(0, 0, 0, 0);
            }
            return GUIStyleHelper.__f_m_noPadding();
        }

        [Restores(GSH, "GetStyle")]
        public static GUIStyle GUIStyleHelper_GetStyle(string a_style) {
            GUIStyleHelper.CreateStyles();
            switch (a_style) {
                case "Label": return GUIStyleHelper.__f_Style_Label();
                case "Label_Right": return GUIStyleHelper.__f_Style_Label_Right();
                case "LargeLabel": return GUIStyleHelper.__f_Style_LargeLabel();
                case "CentreLabel": return GUIStyleHelper.__f_Style_CentreLabel();
                case "Button": return GUIStyleHelper.__f_Style_Button();
                case "ButtonNoBG": return GUIStyleHelper.__f_Style_ButtonNoBG();
                case "Toggle": return GUIStyleHelper.__f_Style_Toggle();
                case "Box": return GUIStyleHelper.__f_Style_Box();
                case "SolidBox": return GUIStyleHelper.__f_Style_Solid_Box();
                case "SolidBoxBlack": return GUIStyleHelper.__f_Style_Solid_BoxBlack();
                case "Header": return GUIStyleHelper.__f_Style_Header();
                case "SubHeader": return GUIStyleHelper.__f_Style_SubHeader();
                case "Foldout": return GUIStyleHelper.__f_Style_Foldout();
                case "ToolbarButton": return GUIStyleHelper.__f_Style_ToolbarButton();
                case "VerticalLine": return GUIStyleHelper.__f_Style_VerticalLine();
                case "HorizontalLine": return GUIStyleHelper.__f_Style_HorizontalLine();
                case "Popup": return GUIStyleHelper.__f_Style_Popup();
            }
            Log.Error((object)("No style " + a_style + " registered, make sure you add it to GUIStyleHelper.GetStyle"), null);
            return null;
        }

        [Restores(GSH, "GetHorizontalRects")]
        public static Rect[] GUIStyleHelper_GetHorizontalRects(Rect a_startingRect, float a_padding, float[] a_percentages) {
            int n = a_percentages.Length;
            float width = a_startingRect.width - n * a_padding;
            if (n > 1) width -= a_padding;
            Rect[] rects = new Rect[n];
            float x = a_startingRect.x;
            for (int i = 0; i < a_percentages.Length; i++) {
                rects[i] = new Rect(x, a_startingRect.y, width * a_percentages[i], a_startingRect.height);
                x = a_padding + rects[i].width + x;
            }
            return rects;
        }

        static void NewSolidTexture(ref Texture2D a_tex, Color a_colour) {
            a_tex = new Texture2D(1, 1);
            a_tex.SetPixel(0, 0, a_colour);
            a_tex.Apply();
            a_tex.wrapMode = TextureWrapMode.Repeat;
        }

        [Restores(GSH, "CreateStyles")]
        public static void GUIStyleHelper_CreateStyles() {
            if (GUIStyleHelper.__f_WhiteBox() == null) {
                NewSolidTexture(ref GUIStyleHelper.__f_WhiteBox(), new Color(1f, 1f, 1f, 1f));
                GUIStyleHelper.__f_Style_HorizontalLine() = null;
                GUIStyleHelper.__f_Style_Solid_Box() = null;
            }
            if (GUIStyleHelper.__f_BlackBox() == null) {
                NewSolidTexture(ref GUIStyleHelper.__f_BlackBox(), new Color(0f, 0f, 0f, 1f));
                GUIStyleHelper.__f_Style_Solid_BoxBlack() = null;
            }
            if (GUIStyleHelper.__f_ClearBox() == null) {
                NewSolidTexture(ref GUIStyleHelper.__f_ClearBox(), new Color(1f, 1f, 1f, 0f));
                GUIStyleHelper.__f_Style_ButtonNoBG() = null;
            }
            if (GUIStyleHelper.__f_Style_Label() == null) {
                GUIStyleHelper.__f_Style_Label() = new GUIStyle((GUIStyle)"Label");
                GUIStyle s = GUIStyleHelper.__f_Style_Label();
                s.richText = true;
                GUIStyleHelper.__f_Style_Label().normal.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Label().hover.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Label().fontSize = 10;
                GUIStyleHelper.__f_Style_Label().wordWrap = true;
            }
            if (GUIStyleHelper.__f_Style_Label_Right() == null) {
                GUIStyleHelper.__f_Style_Label_Right() = new GUIStyle((GUIStyle)"Label");
                GUIStyleHelper.__f_Style_Label_Right().richText = true;
                GUIStyleHelper.__f_Style_Label_Right().normal.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Label_Right().hover.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Label_Right().fontSize = 10;
                GUIStyleHelper.__f_Style_Label_Right().wordWrap = true;
                GUIStyleHelper.__f_Style_Label_Right().alignment = TextAnchor.MiddleRight;
            }
            if (GUIStyleHelper.__f_Style_LargeLabel() == null) {
                GUIStyleHelper.__f_Style_LargeLabel() = new GUIStyle((GUIStyle)"Label");
                GUIStyleHelper.__f_Style_LargeLabel().richText = true;
                GUIStyleHelper.__f_Style_LargeLabel().normal.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_LargeLabel().hover.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_LargeLabel().wordWrap = true;
            }
            if (GUIStyleHelper.__f_Style_Button() == null) {
                GUIStyleHelper.__f_Style_Button() = new GUIStyle((GUIStyle)"Button");
            }
            if (GUIStyleHelper.__f_Style_ButtonNoBG() == null) {
                GUIStyleHelper.__f_Style_ButtonNoBG() = new GUIStyle((GUIStyle)"Button");
                GUIStyleHelper.__f_Style_ButtonNoBG().normal.background = GUIStyleHelper.__f_ClearBox();
            }
            if (GUIStyleHelper.__f_Style_Toggle() == null) {
                GUIStyleHelper.__f_Style_Toggle() = new GUIStyle(GUIStyleHelper.__f_Style_Label());
            }
            if (GUIStyleHelper.__f_Style_CentreLabel() == null) {
                GUIStyleHelper.__f_Style_CentreLabel() = new GUIStyle(GUIStyleHelper.__f_Style_Label());
                GUIStyleHelper.__f_Style_CentreLabel().alignment = TextAnchor.MiddleCenter;
            }
            if (GUIStyleHelper.__f_Style_Foldout() == null) {
                GUIStyleHelper.__f_Style_Foldout() = new GUIStyle((GUIStyle)"FoldoutHeader");
                GUIStyleHelper.__f_Style_Foldout().alignment = TextAnchor.MiddleCenter;
                GUIStyleHelper.__f_Style_Foldout().fixedHeight = 25f;
            }
            if (GUIStyleHelper.__f_Style_Box() == null) {
                GUIStyleHelper.__f_Style_Box() = new GUIStyle((GUIStyle)"Box");
                GUIStyleHelper.__f_Style_Box().alignment = TextAnchor.MiddleCenter;
                GUIStyleHelper.__f_Style_Box().richText = true;
                GUIStyleHelper.__f_Style_Box().normal.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Box().hover.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_Box().fontSize = 10;
                GUIStyleHelper.__f_Style_Box().wordWrap = true;
            }
            if (GUIStyleHelper.__f_Style_Solid_Box() == null) {
                GUIStyleHelper.__f_Style_Solid_Box() = new GUIStyle(GUIStyleHelper.__f_Style_Box());
                GUIStyleHelper.__f_Style_Solid_Box().normal.background = GUIStyleHelper.__f_WhiteBox();
                GUIStyleHelper.__f_Style_Solid_Box().hover.background = GUIStyleHelper.__f_WhiteBox();
            }
            if (GUIStyleHelper.__f_Style_Solid_BoxBlack() == null) {
                GUIStyleHelper.__f_Style_Solid_BoxBlack() = new GUIStyle(GUIStyleHelper.__f_Style_Box());
                GUIStyleHelper.__f_Style_Solid_BoxBlack().normal.background = GUIStyleHelper.__f_BlackBox();
                GUIStyleHelper.__f_Style_Solid_BoxBlack().hover.background = GUIStyleHelper.__f_BlackBox();
            }
            if (GUIStyleHelper.__f_Style_Header() == null) {
                GUIStyleHelper.__f_Style_Header() = new GUIStyle(GUIStyleHelper.__f_Style_Label());
                GUIStyleHelper.__f_Style_Header().fixedHeight = 25f;
            }
            if (GUIStyleHelper.__f_Style_SubHeader() == null) {
                GUIStyleHelper.__f_Style_SubHeader() = new GUIStyle(GUIStyleHelper.__f_Style_Box());
                GUIStyleHelper.__f_Style_SubHeader().fixedHeight = 25f;
                GUIStyleHelper.__f_Style_SubHeader().alignment = TextAnchor.MiddleCenter;
            }
            if (GUIStyleHelper.__f_Style_ToolbarButton() == null) {
                GUIStyleHelper.__f_Style_ToolbarButton() = new GUIStyle((GUIStyle)"ToolbarButton");
                GUIStyleHelper.__f_Style_ToolbarButton().fontSize = 12;
                GUIStyleHelper.__f_Style_ToolbarButton().alignment = TextAnchor.MiddleLeft;
                GUIStyleHelper.__f_Style_ToolbarButton().normal.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_ToolbarButton().hover.textColor = new Color(1f, 1f, 1f, 1f);
                GUIStyleHelper.__f_Style_ToolbarButton().padding = new RectOffset(2, 2, 2, 2);
                GUIStyleHelper.__f_Style_ToolbarButton().clipping = TextClipping.Clip;
                GUIStyleHelper.__f_Style_ToolbarButton().fixedHeight = 20f;
            }
            if (GUIStyleHelper.__f_Style_HorizontalLine() == null) {
                GUIStyleHelper.__f_Style_HorizontalLine() = new GUIStyle();
                GUIStyleHelper.__f_Style_HorizontalLine().normal.background = GUIStyleHelper.__f_WhiteBox();
                GUIStyleHelper.__f_Style_HorizontalLine().hover.background = GUIStyleHelper.__f_WhiteBox();
                GUIStyleHelper.__f_Style_HorizontalLine().margin = new RectOffset(0, 0, 4, 4);
                GUIStyleHelper.__f_Style_HorizontalLine().fixedHeight = 1f;
            }
            if (GUIStyleHelper.__f_Style_Popup() == null) {
                GUIStyleHelper.__f_Style_Popup() = new GUIStyle((GUIStyle)"MiniPopup");
            }
            if (GUIStyleHelper.__f_Style_VerticalLine() != null) return;
            GUIStyleHelper.__f_Style_VerticalLine() = new GUIStyle();
            GUIStyleHelper.__f_Style_VerticalLine().normal.background = GUIStyleHelper.__f_WhiteBox();
            GUIStyleHelper.__f_Style_VerticalLine().hover.background = GUIStyleHelper.__f_WhiteBox();
            GUIStyleHelper.__f_Style_VerticalLine().margin = new RectOffset(4, 4, 0, 0);
            GUIStyleHelper.__f_Style_VerticalLine().fixedWidth = 1f;
        }

        [Restores(GSH, "SetSolidColours")]
        public static void GUIStyleHelper_SetSolidColours(GUIStyle a_style, Color a_normal, Color a_hover, Color a_focused, Color a_active) {
            GUIStyleState state = a_style.normal;
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, a_normal);
            tex.Apply();
            state.background = tex;
            state = a_style.hover;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, a_hover);
            tex.Apply();
            state.background = tex;
            state = a_style.focused;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, a_focused);
            tex.Apply();
            state.background = tex;
            state = a_style.active;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, a_active);
            tex.Apply();
            state.background = tex;
        }

        [Restores(GSH, "GetSolidColour")]
        public static Texture2D GUIStyleHelper_GetSolidColour(Color a_colour) {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, a_colour);
            tex.Apply();
            return tex;
        }

        // ---------------------------------------------------------------- GUIHelper

        [Restores(GH, "DrawVerticalLine")]
        public static void GUIHelper_DrawVerticalLine(Rect a_rect, Color a_colour) {
            Color saved = GUI.color;
            GUI.color = a_colour;
            GUI.Box(a_rect, GUIContent.none, GUIStyleHelper.GetStyle("VerticalLine"));
            GUI.color = saved;
        }

        [Restores(GH, "DrawHorizontalLine")]
        public static void GUIHelper_DrawHorizontalLine(Rect a_rect, Color a_colour) {
            Color saved = GUI.color;
            GUI.color = a_colour;
            GUI.Box(a_rect, GUIContent.none, GUIStyleHelper.GetStyle("HorizontalLine"));
            GUI.color = saved;
        }

        [Restores(GH, "Label")]
        public static void GUIHelper_Label(Rect a_rect, GUIContent a_content) {
            GUIStyle style = GUIStyleHelper.GetStyle("Label");
            GUI.Label(a_rect, a_content, style);
        }

        [Restores(GH, "Label")]
        public static void GUIHelper_Label(Rect a_rect, string a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("Label");
            GUI.Label(a_rect, a_label, style);
        }

        [Restores(GH, "GetLabelRect")]
        public static Rect GUIHelper_GetLabelRect(Rect a_rect, string a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("Label");
            Vector2 size = style.CalcSize(new GUIContent(a_label));
            return new Rect(a_rect.x, a_rect.y, size.x, size.y);
        }

        [Restores(GH, "CentreLabel")]
        public static void GUIHelper_CentreLabel(Rect a_rect, string a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("CentreLabel");
            GUI.Label(a_rect, a_label, style);
        }

        [Restores(GH, "Button")]
        public static bool GUIHelper_Button(Rect a_rect, string a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("Button");
            return GUI.Button(a_rect, a_label, style);
        }

        [Restores(GH, "Button")]
        public static bool GUIHelper_Button(Rect a_rect, GUIContent a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("Button");
            return GUI.Button(a_rect, a_label, style);
        }

        [Restores(GH, "Toggle")]
        public static bool GUIHelper_Toggle(Rect a_rect, bool a_value, string a_label) {
            GUIStyle style = GUIStyleHelper.GetStyle("Toggle");
            return GUI.Toggle(a_rect, a_value, a_label, style);
        }

        [Restores(GH, "ColouredBox")]
        public static void GUIHelper_ColouredBox(Rect a_rect, Color a_colour) {
            Color saved = GUI.backgroundColor;
            GUI.backgroundColor = a_colour;
            GUI.Box(a_rect, GUIContent.none, GUIStyleHelper.GetStyle("SolidBox"));
            GUI.backgroundColor = saved;
        }

        [Restores(GH, "LabelWithBox")]
        public static Vector2 GUIHelper_LabelWithBox(Vector2 a_position, string a_label, Color a_colour) {
            GUIStyle style = GUIStyleHelper.GetStyle("CentreLabel");
            Vector2 size = style.CalcSize(new GUIContent(a_label));
            Rect rect = new Rect(a_position.x - size.x * 0.5f, a_position.y, size.x, size.y);
            GUIHelper.ColouredBox(rect, a_colour);
            GUI.Label(rect, a_label, style);
            return size;
        }

        [Restores(GH, "CentreVertical")]
        public static void GUIHelper_CentreVertical(ref Rect a_rect, float a_height) {
            a_rect.y = (a_rect.height * 0.5f + a_rect.y) - a_height * 0.5f;
            a_rect.height = a_height;
        }

        [Restores(GH, "GetHorizontalRects")]
        public static Rect[] GUIHelper_GetHorizontalRects(Rect a_fullRect, float a_padding, float[] a_sizes) {
            float remaining = a_fullRect.width - (a_sizes.Length + 1) * a_padding;
            Rect[] rects = new Rect[a_sizes.Length];
            float fixedTotal = 0f;
            int fixedCount = 0;
            for (int i = 0; i < a_sizes.Length; i++) {
                float s = a_sizes[i];
                if (!(0f >= s)) fixedTotal += s;
                if (!(0f >= s)) fixedCount++;
            }
            float flexible = (remaining - fixedTotal) / (a_sizes.Length - fixedCount);
            float y = a_fullRect.y;
            float h = a_fullRect.height;
            float x = a_padding + a_fullRect.x;
            for (int i = 0; i < a_sizes.Length; i++) {
                float w = a_sizes[i];
                if (0f >= w) w = flexible;
                rects[i] = new Rect(x, y, w, h);
                x = a_padding + rects[i].width + x;
            }
            return rects;
        }

        [Restores(GH, "GetVerticalRects")]
        public static Rect[] GUIHelper_GetVerticalRects(Rect a_fullRect, float a_padding, float[] a_sizes) {
            float remaining = a_fullRect.height - (a_sizes.Length + 1) * a_padding;
            Rect[] rects = new Rect[a_sizes.Length];
            float fixedTotal = 0f;
            int fixedCount = 0;
            for (int i = 0; i < a_sizes.Length; i++) {
                float s = a_sizes[i];
                if (!(0f >= s)) fixedTotal += s;
                if (!(0f >= s)) fixedCount++;
            }
            float flexible = (remaining - fixedTotal) / (a_sizes.Length - fixedCount);
            float x = a_fullRect.x;
            float w = a_fullRect.width;
            float y = a_padding + a_fullRect.y;
            for (int i = 0; i < a_sizes.Length; i++) {
                float h = a_sizes[i];
                if (0f >= h) h = flexible;
                rects[i] = new Rect(x, y, w, h);
                y = a_padding + rects[i].height + y;
            }
            return rects;
        }

        [Restores(GH, "ShrinkRect")]
        public static void GUIHelper_ShrinkRect(ref Rect a_rect, float a_size) {
            a_rect.x = a_size + a_rect.x;
            a_rect.y = a_size + a_rect.y;
            a_rect.width = a_rect.width - (a_size + a_size);
            a_rect.height = a_rect.height - (a_size + a_size);
        }

        [Restores(GH, "EditorSafePopup")]
        public static Enum GUIHelper_EditorSafePopup(Rect a_rect, Enum a_enum) {
            GUIHelper.ColouredBox(a_rect, GUIStyleHelper.COLOUR_ALTERNATE_ROW);
            GUI.Label(a_rect, a_enum.ToString());
            return a_enum;
        }

        [Restores(GH, "IntSlider")]
        public static int GUIHelper_IntSlider(string a_title, int a_value, int a_min, int a_max) {
            return a_value;
        }

        [Restores(GH, "VerticalButton")]
        public static bool GUIHelper_VerticalButton(ref Rect a_position, string a_defName) {
            bool pressed = GUI.Button(a_position, a_defName);
            a_position.y = a_position.height + a_position.y;
            return pressed;
        }

        [Restores(GH, "GUILayoutDrawFoldout")]
        public static bool GUIHelper_GUILayoutDrawFoldout(string a_title, ref bool a_isExpanded) {
            Color saved = GUI.color;
            GUILayout.BeginVertical((GUIStyle)"box");
            GUILayout.BeginHorizontal();
            GUI.color = new Color(1f, 1f, 1f, 1f);
            string arrow = a_isExpanded ? "▼" : "▶";
            if (GUILayout.Button(arrow, (GUIStyle)"SubHeader", GUILayout.Width(16f)) || GUILayout.Button(a_title, (GUIStyle)"SubHeader")) {
                a_isExpanded = !a_isExpanded;
            }
            GUILayout.EndHorizontal();
            GUI.color = new Color(1f, 1f, 1f, 1f);
            GUILayout.Box(GUIContent.none, GUIStyleHelper.GetStyle("HorizontalLine"));
            GUILayout.EndVertical();
            GUI.color = saved;
            return a_isExpanded;
        }

        // ---------------------------------------------------------------- GUILayoutHelper

        [Restores(GLH, "CentreLabel")]
        public static void GUILayoutHelper_CentreLabel(string text) {
            GUILayout.Label(text, GUIStyleHelper.GetStyle("CentreLabel"));
        }

        [Restores(GLH, "Label")]
        public static void GUILayoutHelper_Label(string text) {
            GUILayout.Label(text, GUIStyleHelper.GetStyle("Label"));
        }

        [Restores(GLH, "LargeLabel")]
        public static void GUILayoutHelper_LargeLabel(string text) {
            GUILayout.Label(text, GUIStyleHelper.GetStyle("LargeLabel"));
        }

        [Restores(GLH, "Box")]
        public static void GUILayoutHelper_Box(string text) {
            GUILayout.Box(text, GUIStyleHelper.GetStyle("Box"));
        }

        [Restores(GLH, "Button")]
        public static bool GUILayoutHelper_Button(GUIContent a_content, GUIStyle a_style, GUILayoutOption[] a_options) {
            return GUILayout.Button(a_content, a_style, a_options);
        }

        [Restores(GLH, "Button")]
        public static bool GUILayoutHelper_Button(string a_text, GUIStyle a_style, GUILayoutOption[] a_options) {
            return GUILayout.Button(a_text, a_style, a_options);
        }

        [Restores(GLH, "Button")]
        public static bool GUILayoutHelper_Button(string a_text, GUILayoutOption[] a_options) {
            return GUILayout.Button(a_text, a_options);
        }

        [Restores(GLH, "Toggle")]
        public static bool GUILayoutHelper_Toggle(bool a_value, GUIContent a_content, GUIStyle a_style, GUILayoutOption[] a_options) {
            return GUILayout.Toggle(a_value, a_content, a_style, a_options);
        }

        [Restores(GLH, "Toggle")]
        public static bool GUILayoutHelper_Toggle(bool a_value, string a_text, GUIStyle a_style, GUILayoutOption[] a_options) {
            return GUILayout.Toggle(a_value, a_text, a_style, a_options);
        }

        [Restores(GLH, "Toggle")]
        public static bool GUILayoutHelper_Toggle(bool a_value, string a_text, GUILayoutOption[] a_options) {
            return GUILayout.Toggle(a_value, a_text, a_options);
        }

        [Restores(GLH, "ToggleButton")]
        public static bool GUILayoutHelper_ToggleButton(bool a_value, string a_text) {
            string label = a_value ? string.Concat("[", a_text, "]") : string.Concat("", a_text, "");
            if (GUILayout.Button(label)) return !a_value;
            return a_value;
        }

        [Restores(GLH, "HorizontalLine")]
        public static void GUILayoutHelper_HorizontalLine() {
            GUILayoutHelper.HorizontalLine(new Color(1f, 1f, 1f, 0.25f));
        }

        [Restores(GLH, "HorizontalLine")]
        public static void GUILayoutHelper_HorizontalLine(Color a_color) {
            GUILayout.Space(5f);
            Color saved = GUI.color;
            GUI.color = a_color;
            float width = Screen.width;
            Rect rect = GUILayoutUtility.GetRect(0f, width, 1f, 1f, GUIStyle.none);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
            GUILayout.Space(5f);
        }

        [Restores(GLH, "PrefToggle")]
        public static bool GUILayoutHelper_PrefToggle(string a_key, string a_name) {
            int value = PlayerPrefs.GetInt(a_key, 0);
            bool isOn = value == 1;
            string label = value == 1 ? string.Concat("[", a_name, "]") : string.Concat("", a_name, "");
            if (GUILayout.Button(label)) {
                bool newValue = value != 1;
                if (newValue != isOn) PlayerPrefs.SetInt(a_key, newValue ? 1 : 0);
                return newValue;
            }
            return isOn;
        }

        // ---------------------------------------------------------------- ValidationHelper

        [Restores(VH, ".cctor")]
        public static void ValidationHelper_cctor() {
            ValidationHelper.s_UIDScratch = new List<UID>();
        }

        [Restores(VH, "ValidateGUIDS")]
        public static bool ValidationHelper_ValidateGUIDS(int a_length, ValidationHelper.GetGUIDDelegate a_getGUID, ValidationHelper.SetGUIDDelegate a_setGUID) {
            bool changed = false;
            List<int> used = new List<int>();
            for (int i = 0; i < a_length; i++) {
                int guid = a_getGUID(i);
                if (guid == 0) {
                    guid = Guid.NewGuid().GetHashCode();
                    a_setGUID(i, guid);
                    changed = true;
                }
                while (used.Contains(guid)) {
                    guid = Guid.NewGuid().GetHashCode();
                    a_setGUID(i, guid);
                    changed = true;
                }
                used.Add(guid);
            }
            return changed;
        }

        [Restores(VH, "ValidateGUID")]
        public static bool ValidationHelper_ValidateGUID(ref int a_guid, ref List<int> a_usedGuids) {
            bool changed = false;
            if (a_guid == 0) {
                changed = true;
                a_guid = Guid.NewGuid().GetHashCode();
            }
            while (a_usedGuids.Contains(a_guid)) {
                changed = true;
                a_guid = Guid.NewGuid().GetHashCode();
            }
            a_usedGuids.Add(a_guid);
            return changed;
        }

        [Restores(VH, "ValidateUIDS")]
        public static bool ValidationHelper_ValidateUIDS(int a_length, ValidationHelper.GetUIDDelegate a_getGUID, ValidationHelper.SetUIDDelegate a_setGUID) {
            bool changed = false;
            List<UID> used = new List<UID>();
            for (int i = 0; i < a_length; i++) {
                UID uid = a_getGUID(i);
                if (!uid.IsValid()) { // approx: inlined UID.IsValid
                    uid = UID.Create();
                    a_setGUID(i, uid);
                    changed = true;
                }
                while (used.Contains(uid)) {
                    uid = UID.Create();
                    a_setGUID(i, uid);
                    changed = true;
                }
                used.Add(uid);
            }
            return changed;
        }

        [Restores(VH, "ValidateUIDS")]
        public static bool ValidationHelper_ValidateUIDS(ref List<UID> a_exclusiveList, int a_length, ValidationHelper.GetUIDDelegate a_get, ValidationHelper.SetUIDDelegate a_set) {
            bool changed = false;
            for (int i = 0; i < a_length; i++) {
                UID uid = a_get(i);
                if (ValidationHelper.ValidateUID(ref a_exclusiveList, ref uid)) {
                    a_set(i, uid);
                    changed = true;
                }
            }
            return changed;
        }

        [Restores(VH, "ValidateUID")]
        public static bool ValidationHelper_ValidateUID(ref List<UID> a_exclusiveList, ref UID a_uid) {
            bool changed = false;
            if (!a_uid.IsValid()) { // approx: inlined UID.IsValid
                a_uid = UID.Create();
                changed = true;
            }
            while (a_exclusiveList.Contains(a_uid)) {
                a_uid = UID.Create();
                changed = true;
            }
            a_exclusiveList.Add(a_uid);
            return changed;
        }
    }
}
